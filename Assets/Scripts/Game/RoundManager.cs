using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 回合类型
/// </summary>
public enum RoundKind
{
    ShootingPractice,
    ActualCombat
}

/// <summary>
/// 回合结束原因
/// </summary>
public enum RoundEndReason
{
    /// <summary>玩家在 ShootingRange 点击“结束练习”，正常完成练习回合并进入正式战斗</summary>
    CompletedPractice,

    /// <summary>玩家点击“重新游戏”，当前回合作废，当前场景会重新载入并开始新的回合</summary>
    Restarted,
    /// <summary> 玩家点击“重新练习”，回到靶场开始新回合 </summary>
    RestartPractice,

    /// <summary>玩家点击暂停菜单里的“退出游戏”</summary>
    ExitedApplication,

    /// <summary>没有走菜单退出，而是外部关闭程序、停止 Play 模式时由 OnApplicationQuit 结束</summary>
    ApplicationQuit,
}

/// <summary>
/// 一次回合的运行时快照，创建后属性不再改变
/// 后续的行为统计脚本可以根据 RoundNumber 区分每一局，把统计结果写入 player_match_stats
/// </summary>
public sealed class RoundInfo
{
    /// <summary>本局在本次游戏运行中的回合序号，从 1 开始递增 </summary>
    public int RoundNumber { get; }

    /// <summary>本局类型：射击练习或武器测试 </summary>
    public RoundKind Kind { get; }

    /// <summary>本局开始时所在的 Unity 场景名 </summary>
    public string SceneName { get; }

    /// <summary>本局正式开始的 UTC 时间 </summary>
    public DateTime StartedAtUtc { get; }

    public RoundInfo(int roundNumber, RoundKind kind, string sceneName, DateTime startedAtUtc)
    {
        RoundNumber = roundNumber;
        Kind = kind;
        SceneName = sceneName;
        StartedAtUtc = startedAtUtc;
    }
}

/// <summary>
/// 跨场景的回合状态管理器
/// </summary>
public static class RoundManager
{
    /// <summary>射击练习场景的名称</summary>
    public const string PracticeSceneName = "ShootingRange";

    /// <summary>新武器测试场景的名称</summary>
    public const string ActualCombatSceneName = "NewWeaponTest";

    // 下一个回合的序号
    private static int nextRoundNumber;

    // 当前正在进行的回合；为 null 表示当前没有进行中的回合。
    private static RoundInfo current;

    /// <summary>当前回合的只读快照；没有进行中的回合时为 null。</summary>
    public static RoundInfo Current => current;

    /// <summary>是否有回合在进行 </summary>
    public static bool IsRoundActive => current != null;

    /// <summary>当前回合号 </summary>
    public static int CurrentRoundNumber => current.RoundNumber;

    /// <summary>当前回合类型；没有回合时返回 RoundKind.None </summary>
    public static RoundKind CurrentRoundKind => current.Kind;

    /// <summary>当前回合所在场景名；没有回合时返回空字符串 </summary>
    public static string CurrentSceneName => current.SceneName;

    /// <summary>当前回合的开始时间（UTC）；没有回合时返回 DateTime.MinValue </summary>
    public static DateTime CurrentRoundStartedAtUtc => current.StartedAtUtc;

    /// <summary>
    /// 回合开始事件
    /// 以后的统计脚本可以在这里清空本局内存计数器、记录开始时间。
    /// </summary>
    public static event Action<RoundInfo> RoundStarted;

    /// <summary>
    /// 回合结束事件
    /// 参数：刚结束的回合快照、结束原因、结束时刻（UTC）
    /// 触发时 current 已经被清空，因此需要用到回合号/类型时请使用回调参数里的 RoundInfo，而不是再读 RoundManager.Current。
    /// 以后的统计脚本可以在这里结算并写库；常规退出不要依赖 OnApplicationQuit 做异步写库。
    /// </summary>
    public static event Action<RoundInfo, RoundEndReason, DateTime> RoundEnded;

    /// <summary>把 Unity 场景名映射成回合类型</summary>
    public static RoundKind KindForScene(string sceneName)
    {
        if (sceneName == PracticeSceneName) return RoundKind.ShootingPractice;
        else return RoundKind.ActualCombat;
    }

    /// <summary>
    /// 开始一个新回合
    /// </summary>
    /// <param name="sceneName">刚加载完成的玩法场景名，用来决定回合类型</param>
    internal static void StartRoundForScene(string sceneName)
    {
        // 根据场景名取得回合类型
        RoundKind kind = KindForScene(sceneName);

        // 自增创建快照，更新 current，发事件
        nextRoundNumber++;
        current = new RoundInfo(nextRoundNumber, kind, sceneName, DateTime.UtcNow);
        RoundStarted?.Invoke(current);
    }

    /// <summary>
    /// 结束当前回合
    /// </summary>
    /// <param name="reason">结束原因</param>
    internal static void EndCurrentRound(RoundEndReason reason)
    {
        // 保存旧回合快照，清空 current，发事件
        RoundInfo ended = current;
        current = null;
        RoundEnded?.Invoke(ended, reason, DateTime.UtcNow);
    }
}
