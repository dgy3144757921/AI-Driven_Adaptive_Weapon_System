#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using MySqlConnector;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 编辑器工具：扫描武器 Prefab 上各组件的实际序列化属性，批量插入或更新 weapon_config。
/// 菜单入口：Tools > Weapon System > Sync Weapon Config to MySQL
/// </summary>
public static class WeaponConfigDatabaseSync
{
    private const string MenuPath = "Tools/Weapon System/Sync Weapon Config to MySQL";
    private const string WeaponPrefabFolder = "Assets/Prefabs/Weapons";
    private const string ConnectionStringEnvironmentVariable = "WEAPON_DB_CONNECTION";

    // 本机开发环境默认连接；可通过环境变量 WEAPON_DB_CONNECTION 覆盖，发布版本不要把数据库密码打进客户端。
    private const string DefaultConnectionString =
        "Server=127.0.0.1;Port=3306;Database=weapon_system;" +
        "User ID=weapon_app;Password=Weapon_App_2026_ChangeMe;" +
        "SslMode=None;ConnectionTimeout=5;DefaultCommandTimeout=5;";

    private const string UpsertSql = @"
INSERT INTO `weapon_config` (
  `weapon_name`,
  `IS_AUTORIFLE`, `range`, `originRate`, `semiRate`,
  `aimingSpreadFactor`, `bulletForce`, `bulletMag`, `bodyDamage`, `headDamage`,
  `normalFieldOfView`, `aimingFieldOfView`, `fieldOfViewSmoothTime`, `spreadMultiplier`,
  `lowRecoilShotCount`, `lowRecoilPerShot`, `maxRecoilPerShot`, `recoilIncreasePerShot`,
  `horizontalRandomMaxAngle`, `aimingRecoilMultiplier`, `recoverySpeed`
) VALUES (
  @weapon_name,
  @IS_AUTORIFLE, @range, @originRate, @semiRate,
  @aimingSpreadFactor, @bulletForce, @bulletMag, @bodyDamage, @headDamage,
  @normalFieldOfView, @aimingFieldOfView, @fieldOfViewSmoothTime, @spreadMultiplier,
  @lowRecoilShotCount, @lowRecoilPerShot, @maxRecoilPerShot, @recoilIncreasePerShot,
  @horizontalRandomMaxAngle, @aimingRecoilMultiplier, @recoverySpeed
) AS incoming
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
  `recoverySpeed` = incoming.`recoverySpeed`;";

    private sealed class WeaponConfigRow
    {
        public string WeaponName;
        public int IsAutoRifle;
        public decimal Range;
        public decimal OriginRate;
        public decimal SemiRate;
        public decimal AimingSpreadFactor;
        public decimal BulletForce;
        public int BulletMag;
        public int BodyDamage;
        public int HeadDamage;
        public decimal NormalFieldOfView;
        public decimal AimingFieldOfView;
        public decimal FieldOfViewSmoothTime;
        public decimal SpreadMultiplier;
        public int LowRecoilShotCount;
        public decimal LowRecoilPerShot;
        public decimal MaxRecoilPerShot;
        public decimal RecoilIncreasePerShot;
        public decimal HorizontalRandomMaxAngle;
        public decimal AimingRecoilMultiplier;
        public decimal RecoverySpeed;
    }

    [MenuItem(MenuPath)]
    private static void SyncFromMenu()
    {
        try
        {
            int count = SyncAllToDatabase();
            EditorUtility.DisplayDialog(
                "Weapon Config Sync",
                $"同步成功：已写入或更新 {count} 把武器的配置。\n详细结果请看 Console。",
                "确定");
        }
        catch (Exception exception)
        {
            Debug.LogError("[WeaponConfigSync] 同步失败，数据库未发生部分写入：" + exception);
            EditorUtility.DisplayDialog(
                "Weapon Config Sync",
                "同步失败，已回滚，详细原因请看 Console。\n\n" + exception.Message,
                "确定");
        }
    }

    /// <summary>读取武器 Prefab 并在同一事务中写入数据库，返回同步的武器数量。</summary>
    public static int SyncAllToDatabase()
    {
        List<WeaponConfigRow> rows = CollectRowsFromPrefabs();
        if (rows.Count == 0)
        {
            throw new InvalidOperationException("在 " + WeaponPrefabFolder + " 下没有找到带 Weapon_AutomaticGun 的 Prefab。");
        }

        string connectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = DefaultConnectionString;
        }

        using (MySqlConnection connection = new MySqlConnection(connectionString))
        {
            connection.Open();
            using (MySqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    using (MySqlCommand command = new MySqlCommand(UpsertSql, connection, transaction))
                    {
                        AddParameters(command);
                        foreach (WeaponConfigRow row in rows)
                        {
                            BindParameters(command, row);
                            command.ExecuteNonQuery();
                            Debug.Log($"[WeaponConfigSync] {row.WeaponName}：射程 {row.Range}，身体伤害 {row.BodyDamage}，头部伤害 {row.HeadDamage}，弹匣 {row.BulletMag}");
                        }
                    }

                    transaction.Commit();
                }
                catch
                {
                    try
                    {
                        transaction.Rollback();
                    }
                    catch
                    {
                        // 保留原始异常；提交失败时由连接释放回滚。
                    }

                    throw;
                }
            }
        }

        Debug.Log($"[WeaponConfigSync] 同步完成，共写入或更新 {rows.Count} 把武器，表 weapon_system.weapon_config 已是最新。");
        return rows.Count;
    }

    private static List<WeaponConfigRow> CollectRowsFromPrefabs()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { WeaponPrefabFolder });
        List<string> paths = new List<string>();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.IsNullOrEmpty(path))
            {
                paths.Add(path);
            }
        }

        paths.Sort(StringComparer.Ordinal);

        List<WeaponConfigRow> rows = new List<WeaponConfigRow>();
        HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string path in paths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                continue;
            }

            Weapon_AutomaticGun weapon = prefab.GetComponent<Weapon_AutomaticGun>();
            if (weapon == null)
            {
                Debug.LogWarning("[WeaponConfigSync] 跳过没有 Weapon_AutomaticGun 的 Prefab：" + path);
                continue;
            }

            RecoilController recoil = prefab.GetComponent<RecoilController>();
            if (recoil == null)
            {
                throw new InvalidOperationException(path + " 缺少 RecoilController，无法读取后坐力配置。");
            }

            CrosshairController crosshair = prefab.GetComponent<CrosshairController>();
            if (crosshair == null)
            {
                throw new InvalidOperationException(path + " 缺少 CrosshairController，无法读取 spreadMultiplier。");
            }

            if (!names.Add(prefab.name))
            {
                throw new InvalidOperationException("发现同名武器 Prefab：" + prefab.name + "。weapon_config 以 weapon_name 为唯一键，请先让武器名称唯一。");
            }

            rows.Add(new WeaponConfigRow
            {
                WeaponName = prefab.name,
                IsAutoRifle = weapon.IS_AUTORIFLE ? 1 : 0,
                Range = Round(weapon.range, 2),
                OriginRate = Round(weapon.originRate, 4),
                SemiRate = Round(weapon.semiRate, 4),
                AimingSpreadFactor = Round(weapon.aimingSpreadFactor, 3),
                BulletForce = Round(weapon.bulletForce, 2),
                BulletMag = weapon.bulletMag,
                BodyDamage = weapon.bodyDamage,
                HeadDamage = weapon.headDamage,
                NormalFieldOfView = Round(weapon.normalFieldOfView, 2),
                AimingFieldOfView = Round(weapon.aimingFieldOfView, 2),
                FieldOfViewSmoothTime = Round(weapon.fieldOfViewSmoothTime, 4),
                SpreadMultiplier = Round(crosshair.spreadMultiplier, 3),
                LowRecoilShotCount = recoil.lowRecoilShotCount,
                LowRecoilPerShot = Round(recoil.lowRecoilPerShot, 3),
                MaxRecoilPerShot = Round(recoil.maxRecoilPerShot, 3),
                RecoilIncreasePerShot = Round(recoil.recoilIncreasePerShot, 3),
                HorizontalRandomMaxAngle = Round(recoil.horizontalRandomMaxAngle, 3),
                AimingRecoilMultiplier = Round(recoil.aimingRecoilMultiplier, 3),
                RecoverySpeed = Round(recoil.recoverySpeed, 2)
            });
        }

        return rows;
    }

    private static decimal Round(float value, int decimals)
    {
        return Math.Round((decimal)value, decimals, MidpointRounding.AwayFromZero);
    }

    private static void AddParameters(MySqlCommand command)
    {
        command.Parameters.Add("@weapon_name", MySqlDbType.VarChar);
        command.Parameters.AddWithValue("@IS_AUTORIFLE", 0);
        command.Parameters.AddWithValue("@range", 0m);
        command.Parameters.AddWithValue("@originRate", 0m);
        command.Parameters.AddWithValue("@semiRate", 0m);
        command.Parameters.AddWithValue("@aimingSpreadFactor", 0m);
        command.Parameters.AddWithValue("@bulletForce", 0m);
        command.Parameters.AddWithValue("@bulletMag", 0);
        command.Parameters.AddWithValue("@bodyDamage", 0);
        command.Parameters.AddWithValue("@headDamage", 0);
        command.Parameters.AddWithValue("@normalFieldOfView", 0m);
        command.Parameters.AddWithValue("@aimingFieldOfView", 0m);
        command.Parameters.AddWithValue("@fieldOfViewSmoothTime", 0m);
        command.Parameters.AddWithValue("@spreadMultiplier", 0m);
        command.Parameters.AddWithValue("@lowRecoilShotCount", 0);
        command.Parameters.AddWithValue("@lowRecoilPerShot", 0m);
        command.Parameters.AddWithValue("@maxRecoilPerShot", 0m);
        command.Parameters.AddWithValue("@recoilIncreasePerShot", 0m);
        command.Parameters.AddWithValue("@horizontalRandomMaxAngle", 0m);
        command.Parameters.AddWithValue("@aimingRecoilMultiplier", 0m);
        command.Parameters.AddWithValue("@recoverySpeed", 0m);
    }

    private static void BindParameters(MySqlCommand command, WeaponConfigRow row)
    {
        MySqlParameterCollection p = command.Parameters;
        p["@weapon_name"].Value = row.WeaponName;
        p["@IS_AUTORIFLE"].Value = row.IsAutoRifle;
        p["@range"].Value = row.Range;
        p["@originRate"].Value = row.OriginRate;
        p["@semiRate"].Value = row.SemiRate;
        p["@aimingSpreadFactor"].Value = row.AimingSpreadFactor;
        p["@bulletForce"].Value = row.BulletForce;
        p["@bulletMag"].Value = row.BulletMag;
        p["@bodyDamage"].Value = row.BodyDamage;
        p["@headDamage"].Value = row.HeadDamage;
        p["@normalFieldOfView"].Value = row.NormalFieldOfView;
        p["@aimingFieldOfView"].Value = row.AimingFieldOfView;
        p["@fieldOfViewSmoothTime"].Value = row.FieldOfViewSmoothTime;
        p["@spreadMultiplier"].Value = row.SpreadMultiplier;
        p["@lowRecoilShotCount"].Value = row.LowRecoilShotCount;
        p["@lowRecoilPerShot"].Value = row.LowRecoilPerShot;
        p["@maxRecoilPerShot"].Value = row.MaxRecoilPerShot;
        p["@recoilIncreasePerShot"].Value = row.RecoilIncreasePerShot;
        p["@horizontalRandomMaxAngle"].Value = row.HorizontalRandomMaxAngle;
        p["@aimingRecoilMultiplier"].Value = row.AimingRecoilMultiplier;
        p["@recoverySpeed"].Value = row.RecoverySpeed;
    }
}
#endif
