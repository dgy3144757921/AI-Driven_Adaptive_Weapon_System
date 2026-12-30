using System;
using UnityEngine;

/// <summary>
/// 玩家行为信息统计
/// </summary>
public sealed class PracticeStats
{
    public const float NearLimitMeters = 15f; // 近距离上限，等于此值归入中距离
    public const float MediumLimitMeters = 40f; // 中距离上限，等于此值归入远距离

    /// <summary>当前正在采集的靶场练习回合，非练习期间为空</summary>
    public static PracticeStats Current { get; private set; }
    /// <summary>正常结束练习后纳入推荐器的结果，重新练习时清空</summary>
    public static PracticeStats LastCompleted { get; private set; }

    /// <summary>实际发出的子弹数</summary>
    public int ShotsFired { get; private set; }
    /// <summary>近距离命中发数，距离从发射时的枪口量至碰撞点</summary>
    public int NearHitCount { get; private set; }
    /// <summary>中距离命中发数</summary>
    public int MediumHitCount { get; private set; }
    /// <summary>远距离命中发数</summary>
    public int FarHitCount { get; private set; }
    /// <summary>所有距离档的有效命中总数</summary>
    public int ShotsHit => NearHitCount + MediumHitCount + FarHitCount;
    /// <summary>有效射击轮数</summary>
    public int BurstCount { get; private set; }
    /// <summary>可区分头部和身体的命中数，不含无部位信息的旧靶（总命中数）</summary>
    public int ZonedHits { get; private set; }
    /// <summary>命中率，未开火记 0 </summary>
    public float HitRate => ShotsFired == 0 ? 0f : (float)ShotsHit / ShotsFired;
    /// <summary>平均每轮开火射出的子弹数，未开火记 0</summary>
    public float AvgBurstShots => BurstCount == 0 ? 0f : (float)ShotsFired / BurstCount;
    /// <summary>开镜开火时长占总开火时长的比例</summary>
    public float? AdsTimeRatio => Ratio(adsFireTime, fireTime);
    /// <summary>开火时角色正在移动的发数占比（跑打占比）</summary>
    public float? MovingFireRatio => Ratio(movingShots, ShotsFired);
    /// <summary>爆头率</summary>
    public float? HeadshotRatio => Ratio(headHits, ZonedHits);

    /// <summary>进入新回合时取走并清空上一次正常练习结果，防止场景重载重复推荐</summary>
    internal static PracticeStats TakeCompleted()
    {
        var stats = LastCompleted;
        LastCompleted = null;
        return stats;
    }

    private float adsFireTime; // 开镜开火时长，只累计开镜发射时的射击间隔
    private float fireTime; // 总开火时长，按每次实际发射的射击间隔累计
    private int movingShots; // 移动中发射的子弹数
    private int headHits; // 击中头部的子弹数

    /// <summary>
    /// 比例计算函数（可为空）
    /// </summary>
    private static float? Ratio(float part, float total) => total > 0f ? part / total : (float?)null;

    /// <summary>
    /// 初始化，本次运行的首个场景加载之前由Unity自动调用
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        Current = LastCompleted = null;//清空两个引用，保证本次运行从空状态开始
        RoundManager.RoundStarted -= StartRound;//先取消订阅，防止上次运行残留
        RoundManager.RoundEnded -= EndRound;
        RoundManager.RoundStarted += StartRound; //订阅回合开始事件
        RoundManager.RoundEnded += EndRound;//订阅回合结束事件
    }

    /// <summary>
    /// 回合开始的回调函数
    /// </summary>
    /// <param name="round"></param>
    private static void StartRound(RoundInfo round)
    {
        Current = round.Kind == RoundKind.ShootingPractice ? new PracticeStats() : null;//当场景为靶场练习时，创建统计对象
        if (Current != null) LastCompleted = null;//当统计对象不为空时清空统计结果
    }

    /// <summary>
    /// 回合结束的回调函数
    /// </summary>
    /// <param name="round"></param>
    /// <param name="reason"></param>
    /// <param name="endedAt"></param>
    private static void EndRound(RoundInfo round, RoundEndReason reason, DateTime endedAt)
    {
        if (Current != null && reason == RoundEndReason.CompletedPractice)//点击结束练习按钮正常退出时才保留结果
        {
            LastCompleted = Current;//将当前统计对象赋值给统计结果
            Debug.Log($"[PracticeStats] 一共发射了 {Current.ShotsFired} 发子弹，命中了 {Current.ShotsHit} 发，" +
                $"命中距离分布：近/中/远 {Current.NearHitCount}/{Current.MediumHitCount}/{Current.FarHitCount}，" +
                $"平均每轮开火射出 {Current.AvgBurstShots:F1} 发，开镜射击占比 {Percent(Current.AdsTimeRatio)}，" +
                $"跑打占比 {Percent(Current.MovingFireRatio)}，爆头率 {Percent(Current.HeadshotRatio)}");
        }
        Current = null;//将当前统计对象置空
    }

    /// <summary>
    /// 百分比格式化函数（空值返回“无样本”）
    /// </summary>
    private static string Percent(float? value) => value?.ToString("P0") ?? "无样本";

    /// <summary>
    /// 更新开火统计（每次开火时调用）
    /// </summary>
    /// <param name="aiming">是否瞄准</param>
    /// <param name="moving">是否移动</param>
    /// <param name="fireInterval">本次开火对应射击间隔</param>
    /// <param name="newBurst">是否为新一轮射击的首发子弹</param>
    internal void RecordShot(bool aiming, bool moving, float fireInterval, bool newBurst)
    {
        if (newBurst || ShotsFired == 0) BurstCount++;//本次开火为新一轮射击的首发子弹时，累加有效射击轮数
        ShotsFired++;//射出的子弹数累加
        if (moving) movingShots++;//移动时累加移动射出的子弹数
        fireTime += fireInterval;//开火时间累加
        if (aiming) adsFireTime += fireInterval;//瞄准时累加瞄准开火时长
    }

    /// <summary>
    /// 更新命中统计（每次有效命中时调用）
    /// </summary>
    /// <param name="distance">命中距离</param>
    /// <param name="head">是否命中头部</param>
    internal void RecordHit(float distance, bool? head)
    {
        if (distance < NearLimitMeters) NearHitCount++;//命中距离小于15米，累加近距离命中发数
        else if (distance < MediumLimitMeters) MediumHitCount++;//命中距离在15米至不足40米，累加中距离命中发数
        else FarHitCount++;//命中距离在40米及以上，累加远距离命中发数
        if (head.HasValue) ZonedHits++;//命中物体有头部判定时，累加实际总命中数
        if (head == true) headHits++;//命中头部时累加头部命中数
    }
}
