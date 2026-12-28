-- 武器自适应推荐系统：基础数据表（MySQL 8.0+）
-- 只负责保存配置和统计结果；统计与推荐由 Unity C# 脚本完成。
--
-- weapon_config 的玩法字段与 Unity 中武器 Prefab 的序列化字段一一对应：
--   * Weapon_AutomaticGun（Assets/Scripts/Weapon/Weapon_AutomaticGun.cs）
--   * RecoilController（Assets/Scripts/Weapon/RecoilController.cs）
--   * CrosshairController.spreadMultiplier（Assets/Scripts/Weapon/CrosshairController.cs）
-- 列名沿用 Unity 字段名，便于直接对照；音频、动画、键位、引用的 Prefab 等表现资源不存入配置表。

CREATE DATABASE IF NOT EXISTS `weapon_system`
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_0900_ai_ci;

USE `weapon_system`;

-- 一、武器配置表：每行是一把可用武器
CREATE TABLE IF NOT EXISTS `weapon_config` (
  `weapon_id`               BIGINT UNSIGNED   NOT NULL AUTO_INCREMENT COMMENT '武器唯一ID（数据库自增）',
  `weapon_name`             VARCHAR(64)       NOT NULL                COMMENT '武器名称，与Unity武器Prefab文件名一致',

  -- Weapon_AutomaticGun：基础战斗属性
  `IS_AUTORIFLE`            TINYINT UNSIGNED  NOT NULL DEFAULT 1      COMMENT 'Unity IS_AUTORIFLE：是否允许全自动（1允许/0不允许），允许时可按键切换全自动或半自动',
  `range`                   DECIMAL(10,2)     NOT NULL                COMMENT 'Unity range：射程（米），命中射线的最大检测距离',
  `originRate`              DECIMAL(10,4)     NOT NULL                COMMENT 'Unity originRate：全自动初始射击间隔（秒/发），射速=1/originRate',
  `semiRate`                DECIMAL(10,4)     NOT NULL                COMMENT 'Unity semiRate：半自动射击间隔（秒/发），半自动射速上限=1/semiRate',
  `aimingSpreadFactor`      DECIMAL(10,3)     NOT NULL                COMMENT 'Unity aimingSpreadFactor：瞄准时的射击误差参数，数值越大弹道越分散',
  `bulletForce`             DECIMAL(10,2)     NOT NULL                COMMENT 'Unity bulletForce：子弹初速度（Unity单位/秒）；脚本中直接乘到子弹线速度上',
  `bulletMag`               SMALLINT UNSIGNED NOT NULL                COMMENT 'Unity bulletMag：弹匣容量（发）',
  `bodyDamage`              INT UNSIGNED      NOT NULL DEFAULT 50     COMMENT 'Unity bodyDamage：命中身体时扣除的生命值',
  `headDamage`              INT UNSIGNED      NOT NULL DEFAULT 100    COMMENT 'Unity headDamage：命中头部时扣除的生命值',
  `normalFieldOfView`       DECIMAL(8,2)      NOT NULL                COMMENT 'Unity normalFieldOfView：腰射默认视野大小',
  `aimingFieldOfView`       DECIMAL(8,2)      NOT NULL                COMMENT 'Unity aimingFieldOfView：瞄准时的视野大小，越小放大倍率越高',
  `fieldOfViewSmoothTime`   DECIMAL(8,4)      NOT NULL                COMMENT 'Unity fieldOfViewSmoothTime：腰射与瞄准切换时视野过渡的平滑时间（秒）',

  -- CrosshairController：腰射扩散倍率（与上面的 aimingSpreadFactor 共同影响弹道）
  `spreadMultiplier`        DECIMAL(10,3)     NOT NULL                COMMENT 'Unity CrosshairController.spreadMultiplier：腰射时的准星扩散倍率',

  -- RecoilController：连射后坐力曲线
  `lowRecoilShotCount`      SMALLINT UNSIGNED NOT NULL                COMMENT 'Unity lowRecoilShotCount：连射前几发使用较小的固定后坐力',
  `lowRecoilPerShot`        DECIMAL(10,3)     NOT NULL                COMMENT 'Unity lowRecoilPerShot：前几发每发的垂直后坐力（角度）',
  `maxRecoilPerShot`        DECIMAL(10,3)     NOT NULL                COMMENT 'Unity maxRecoilPerShot：递增阶段单发垂直后坐力的上限（角度）',
  `recoilIncreasePerShot`   DECIMAL(10,3)     NOT NULL                COMMENT 'Unity recoilIncreasePerShot：超出前几发后，每多连射一发垂直后坐力的增加量',
  `horizontalRandomMaxAngle` DECIMAL(10,3)    NOT NULL                COMMENT 'Unity horizontalRandomMaxAngle：固定偏移用完后，每发随机水平偏移的最大绝对角度',
  `aimingRecoilMultiplier`  DECIMAL(10,3)     NOT NULL                COMMENT 'Unity aimingRecoilMultiplier：开镜射击时垂直与水平后坐力的倍率',
  `recoverySpeed`           DECIMAL(10,2)     NOT NULL                COMMENT 'Unity recoverySpeed：停火后后坐力每秒回落的角度',

  `created_at`              DATETIME(3)       NOT NULL DEFAULT CURRENT_TIMESTAMP(3) COMMENT '创建时间',
  `updated_at`              DATETIME(3)       NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3) COMMENT '最后修改时间',
  PRIMARY KEY (`weapon_id`),
  UNIQUE KEY `uq_weapon_config_name` (`weapon_name`),
  CONSTRAINT `chk_weapon_config_is_autorifle` CHECK (`IS_AUTORIFLE` IN (0, 1)),
  CONSTRAINT `chk_weapon_config_range` CHECK (`range` > 0),
  CONSTRAINT `chk_weapon_config_fire_interval` CHECK (`originRate` > 0 AND `semiRate` > 0 AND `semiRate` >= `originRate`),
  CONSTRAINT `chk_weapon_config_aiming_spread` CHECK (`aimingSpreadFactor` >= 0 AND `spreadMultiplier` >= 0),
  CONSTRAINT `chk_weapon_config_bullet` CHECK (`bulletForce` > 0 AND `bulletMag` > 0),
  CONSTRAINT `chk_weapon_config_fov` CHECK (`normalFieldOfView` > 0 AND `normalFieldOfView` <= 179 AND `aimingFieldOfView` > 0 AND `aimingFieldOfView` <= 179 AND `fieldOfViewSmoothTime` >= 0),
  CONSTRAINT `chk_weapon_config_recoil` CHECK (`lowRecoilPerShot` >= 0 AND `maxRecoilPerShot` >= `lowRecoilPerShot` AND `recoilIncreasePerShot` >= 0 AND `horizontalRandomMaxAngle` >= 0 AND `aimingRecoilMultiplier` >= 0 AND `recoverySpeed` >= 0)
) ENGINE=InnoDB
  DEFAULT CHARSET=utf8mb4
  COLLATE=utf8mb4_0900_ai_ci
  COMMENT='武器配置表（字段对应Unity武器Prefab）';

-- 二、玩家每局统计表：每名玩家每局一行，由 Unity 计算并写入
CREATE TABLE IF NOT EXISTS `player_match_stats` (
  `stat_id`                 BIGINT UNSIGNED   NOT NULL AUTO_INCREMENT COMMENT '统计记录ID',
  `player_id`               VARCHAR(64)       NOT NULL                COMMENT '玩家标识（如本地玩家ID或GUID）',
  `match_id`                VARCHAR(64)       NOT NULL                COMMENT '对局标识（Unity生成的GUID）',
  `settled_at`              DATETIME(3)       NOT NULL DEFAULT CURRENT_TIMESTAMP(3) COMMENT '结算时间（建议统一使用UTC）',
  `weapon_id`               BIGINT UNSIGNED   NOT NULL                COMMENT '本局使用的武器，关联weapon_config',

  -- 命中统计：一发霰弹多颗弹丸只记一发开火，任意弹丸命中即记一发命中
  `shots_fired`             INT UNSIGNED      NOT NULL DEFAULT 0      COMMENT '有效开火发数',
  `shots_hit`               INT UNSIGNED      NOT NULL DEFAULT 0      COMMENT '命中发数',
  `hit_rate`                DECIMAL(6,5)      NOT NULL DEFAULT 0.00000 COMMENT '命中率=shots_hit/shots_fired，范围0~1；未开火记0',

  -- 命中距离统计：本局没有任何命中时平均距离和中位距离为NULL
  `avg_hit_distance_m`      DECIMAL(9,3)      NULL     DEFAULT NULL   COMMENT '平均命中距离（米，枪口到命中点）',
  `median_hit_distance_m`   DECIMAL(9,3)      NULL     DEFAULT NULL   COMMENT '中位命中距离（米）',
  `near_hit_count`          INT UNSIGNED      NOT NULL DEFAULT 0      COMMENT '近距离命中发数',
  `medium_hit_count`        INT UNSIGNED      NOT NULL DEFAULT 0      COMMENT '中距离命中发数',
  `far_hit_count`           INT UNSIGNED      NOT NULL DEFAULT 0      COMMENT '远距离命中发数（中远距离=中距离+远距离）',

  -- 连射统计：连射切分的间隔阈值由Unity按武器类型统一设定
  `burst_count`             INT UNSIGNED      NOT NULL DEFAULT 0      COMMENT '连射轮数',
  `avg_burst_shots`         DECIMAL(8,2)      NOT NULL DEFAULT 0.00   COMMENT '平均每轮连射发数',
  `max_burst_shots`         INT UNSIGNED      NOT NULL DEFAULT 0      COMMENT '最长一轮连射的发数',
  `avg_burst_duration_ms`   DECIMAL(12,2)     NOT NULL DEFAULT 0.00   COMMENT '平均每轮连射持续时长（毫秒）',

  -- 可选的补充风格指标：暂不采集时保持NULL，可与0区分
  `ads_time_ratio`          DECIMAL(6,5)      NULL     DEFAULT NULL   COMMENT '开镜时间占比，范围0~1；未采集为NULL',
  `moving_fire_count`       INT UNSIGNED      NULL     DEFAULT NULL   COMMENT '移动中开火次数；未采集为NULL',
  `headshot_count`          INT UNSIGNED      NULL     DEFAULT NULL   COMMENT '爆头命中发数；未采集为NULL',

  PRIMARY KEY (`stat_id`),
  UNIQUE KEY `uq_pms_player_match` (`player_id`, `match_id`),
  KEY `idx_pms_player_settled` (`player_id`, `settled_at`),
  KEY `idx_pms_weapon` (`weapon_id`),
  CONSTRAINT `fk_pms_weapon` FOREIGN KEY (`weapon_id`) REFERENCES `weapon_config` (`weapon_id`)
    ON DELETE RESTRICT ON UPDATE RESTRICT,
  CONSTRAINT `chk_pms_hits`        CHECK (`shots_hit` <= `shots_fired`),
  CONSTRAINT `chk_pms_hit_rate`    CHECK (`hit_rate` >= 0 AND `hit_rate` <= 1),
  CONSTRAINT `chk_pms_distances`   CHECK ((`avg_hit_distance_m` IS NULL OR `avg_hit_distance_m` >= 0) AND (`median_hit_distance_m` IS NULL OR `median_hit_distance_m` >= 0)),
  CONSTRAINT `chk_pms_distance_bins` CHECK (`near_hit_count` + `medium_hit_count` + `far_hit_count` <= `shots_hit`),
  CONSTRAINT `chk_pms_burst`       CHECK (`avg_burst_shots` >= 0 AND (`burst_count` > 0 OR (`avg_burst_shots` = 0 AND `max_burst_shots` = 0 AND `avg_burst_duration_ms` = 0))),
  CONSTRAINT `chk_pms_ads`         CHECK (`ads_time_ratio` IS NULL OR (`ads_time_ratio` >= 0 AND `ads_time_ratio` <= 1)),
  CONSTRAINT `chk_pms_moving`      CHECK (`moving_fire_count` IS NULL OR `moving_fire_count` <= `shots_fired`),
  CONSTRAINT `chk_pms_headshot`    CHECK (`headshot_count` IS NULL OR `headshot_count` <= `shots_hit`)
) ENGINE=InnoDB
  DEFAULT CHARSET=utf8mb4
  COLLATE=utf8mb4_0900_ai_ci
  COMMENT='玩家每局行为统计表';

-- 三、写入三把 Unity 武器 Prefab 的当前属性
-- 数据来源（2026-12-28 读取的序列化值）：
--   Assets/Prefabs/Weapons/AK47.prefab
--   Assets/Prefabs/Weapons/AR_W.prefab
--   Assets/Prefabs/Weapons/AR_X.prefab
-- 以 weapon_name 为唯一键：首次执行插入，之后重复执行会用下面的值更新已有配置，不会影响 player_match_stats。
INSERT INTO `weapon_config` (
  `weapon_name`,
  `IS_AUTORIFLE`, `range`, `originRate`, `semiRate`,
  `aimingSpreadFactor`, `bulletForce`, `bulletMag`, `bodyDamage`, `headDamage`,
  `normalFieldOfView`, `aimingFieldOfView`, `fieldOfViewSmoothTime`, `spreadMultiplier`,
  `lowRecoilShotCount`, `lowRecoilPerShot`, `maxRecoilPerShot`, `recoilIncreasePerShot`,
  `horizontalRandomMaxAngle`, `aimingRecoilMultiplier`, `recoverySpeed`
) VALUES
  ('AK47', 1, 300.00, 0.1200, 0.2000, 4.000, 150.00, 30, 50, 100, 60.00, 40.00, 0.1000, 1.100,
   3, 0.700, 1.500, 0.200, 0.400, 1.000, 8.00),
  ('AR_W', 1, 400.00, 0.1500, 0.2500, 2.000, 200.00, 25, 50, 100, 60.00, 30.00, 0.1000, 1.100,
   4, 0.600, 1.000, 0.150, 0.200, 1.000, 8.00),
  ('AR_X', 1, 300.00, 0.1200, 0.2000, 2.000, 200.00, 25, 50, 100, 60.00, 40.00, 0.1000, 1.000,
   3, 0.600, 1.200, 0.150, 0.300, 1.000, 8.00)
AS incoming
ON DUPLICATE KEY UPDATE
  `IS_AUTORIFLE` = incoming.`IS_AUTORIFLE`,
  `range` = incoming.`range`,
  `originRate` = incoming.`originRate`,
  `semiRate` = incoming.`semiRate`,
  `aimingSpreadFactor` = incoming.`aimingSpreadFactor`,
  `bulletForce` = incoming.`bulletForce`,
  `bulletMag` = incoming.`bulletMag`,
  `bodyDamage` = incoming.`bodyDamage`,
  `headDamage` = incoming.`headDamage`,
  `normalFieldOfView` = incoming.`normalFieldOfView`,
  `aimingFieldOfView` = incoming.`aimingFieldOfView`,
  `fieldOfViewSmoothTime` = incoming.`fieldOfViewSmoothTime`,
  `spreadMultiplier` = incoming.`spreadMultiplier`,
  `lowRecoilShotCount` = incoming.`lowRecoilShotCount`,
  `lowRecoilPerShot` = incoming.`lowRecoilPerShot`,
  `maxRecoilPerShot` = incoming.`maxRecoilPerShot`,
  `recoilIncreasePerShot` = incoming.`recoilIncreasePerShot`,
  `horizontalRandomMaxAngle` = incoming.`horizontalRandomMaxAngle`,
  `aimingRecoilMultiplier` = incoming.`aimingRecoilMultiplier`,
  `recoverySpeed` = incoming.`recoverySpeed`;
