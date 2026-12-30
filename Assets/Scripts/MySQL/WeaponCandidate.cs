using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MySqlConnector;

/// <summary>
/// 从数据库获取武器配置
/// </summary>
internal sealed class WeaponCandidate
{
    internal string Name;       // 武器名称
    internal bool Auto;         // 是否为自动武器
    internal float Range;       // 游戏内射程
    internal float Interval;    // 当前模式的射击间隔（秒）
    internal float Magazine;    // 弹匣容量
    internal float HipSpread;   // 静止腰射相对基础准星的扩散倍率
    internal float AimSpread;   // 瞄准扩散半径
    internal float BodyDamage;  // 身体命中伤害
    internal float HeadDamage;  // 头部命中伤害
    internal float Recoil;      // 单发最大后坐力
    internal float Recovery;    // 后坐力恢复速度
    internal float AimingFieldOfView; // 瞄准时的视野大小（瞄具倍率）
    internal float BulletForce; // 子弹初速度
    internal float AimingRecoilMultiplier; // 开镜后同时影响垂直和水平后坐力的倍率，越小越容易压枪

    /// <summary>从武器配置表异步读取候选项</summary>
    internal static async Task<List<WeaponCandidate>> LoadAsync()
    {
        const string sql = @"SELECT weapon_name, IS_AUTORIFLE, `range`, IF(IS_AUTORIFLE, originRate, semiRate),
            bulletMag, GREATEST(0, spreadMultiplier), GREATEST(0, aimingSpreadFactor), bodyDamage,
            headDamage, maxRecoilPerShot, recoverySpeed, aimingFieldOfView, bulletForce, aimingRecoilMultiplier FROM weapon_system.weapon_config ORDER BY weapon_name";
        var result = new List<WeaponCandidate>();
        using var connection = new MySqlConnection(WeaponDatabaseSettings.ConnectionString);
        await connection.OpenAsync().ConfigureAwait(false);
        using var command = new MySqlCommand(sql, connection);
        using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
        float Number(int index) => Convert.ToSingle(reader.GetValue(index));
        while (await reader.ReadAsync().ConfigureAwait(false))
        {
            result.Add(new WeaponCandidate
            {
                Name = reader.GetString(0), Auto = reader.GetBoolean(1), Range = Number(2),
                Interval = Number(3), Magazine = Number(4), HipSpread = Number(5),
                AimSpread = Number(6), BodyDamage = Number(7), HeadDamage = Number(8),
                Recoil = Number(9), Recovery = Number(10), AimingFieldOfView = Number(11), BulletForce = Number(12),
                AimingRecoilMultiplier = Number(13)
            });
        }
        return result;
    }
}

internal static class WeaponDatabaseSettings
{
    /// <summary>优先读取环境变量，编辑器未配置时沿用武器同步工具的本地连接。</summary>
    internal static string ConnectionString
    {
        get
        {
            string value = Environment.GetEnvironmentVariable("WEAPON_DB_CONNECTION");
            if (!string.IsNullOrWhiteSpace(value)) return value;
#if UNITY_EDITOR
            return WeaponConfigDatabaseSync.DefaultConnectionString;
#else
            throw new InvalidOperationException("未配置环境变量 WEAPON_DB_CONNECTION。");
#endif
        }
    }
}
