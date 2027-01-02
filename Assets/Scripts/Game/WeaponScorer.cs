using System;
using System.Collections.Generic;
using UnityEngine;

internal static class WeaponScorer
{
    private const int FullShotSample = 20; // 开火行为维度达到完整权重所需的发数
    private const int FullHitSample = 10; // 命中分布维度达到完整权重所需的有效命中数
    private const int FullBurstSample = 5; // 点射／连射倾向维度达到完整权重所需的有效射击轮数

    private const float RangeWeight = 43f;    // 射击距离权重（%）
    private const float BurstWeight = 38f;    // 点射／连射倾向权重（%）
    private const float AdsWeight = 5f;       // 腰射／开镜倾向权重（%）
    private const float MovingWeight = 5f;    // 移动开火权重（%）
    private const float HitZoneWeight = 5f;   // 头身收益权重（%）
    private const float AssistanceWeight = 4f; // 操控辅助权重（%）


    /// <summary>
    /// 计算武器的匹配分值（0～100）；缺样本的维度不参与，小样本结果向中性分收缩
    /// </summary>
    /// <param name="stats">刚结束的练习里玩家的行为数据</param>
    /// <param name="gun">当前待打分的武器</param>
    /// <param name="candidates">参与比较的全部候选武器</param>
    /// <returns></returns>
    internal static float Score(PracticeStats stats, WeaponCandidate gun, List<WeaponCandidate> candidates)
    {
        float evidence = 0f; // 累计的加权偏移量
        float available = 0f; // 已参与评分的维度权重之和

        // 未开火时无法区分玩家倾向，所有候选武器得分都返回中性分 50
        if (stats == null || stats.ShotsFired == 0) return 50f;

        float hip = 1f - Relative(gun, candidates, (WeaponCandidate w) => w.HipSpread);//腰射准星扩散属性分
        float aim = 1f - Relative(gun, candidates, (WeaponCandidate w) => w.AimSpread);//瞄准射击精度属性分
        float stability = 1f - Relative(gun, candidates, (WeaponCandidate w) => w.Recoil);//后坐力稳定性属性分
        float recovery = Relative(gun, candidates, (WeaponCandidate w) => w.Recovery);//后坐力恢复属性分
        float adsStability = 1f - Relative(gun, candidates, (WeaponCandidate w) => w.Recoil * w.AimingRecoilMultiplier);//开镜后坐力倍率属性分

        if (stats.ShotsHit > 0)
        {
            // 射击距离 权重（43%）：射程、瞄准视野和子弹初速度共同决定距离适配能力，再用近、中、远各档的命中占比加权

            float range = Relative(gun, candidates, (WeaponCandidate w) => w.Range);//射程属性分
            float zoom = 1f - Relative(gun, candidates, (WeaponCandidate w) => w.AimingFieldOfView);//瞄具倍率属性分
            float velocity = Relative(gun, candidates, (WeaponCandidate w) => w.BulletForce);//子弹初速度属性分
            float reach = (range + zoom + velocity) / 3f;// 射程、瞄具倍率和子弹初速度三项等权平均，值越高越偏中远距

            //近距离适合度 = 1 - reach ；中距离适合度 = 1 - | 2 × reach - 1 | ；远距离适合度 = reach
            //按玩家各距离命中数混合三种单项分得到最终适合度：
            //fit = (近距离命中数 × 近距离适合度 + 中距离命中数 × 中距离适合度 + 远距离命中数 × 远距离适合度) / 总命中数

            float middle = 1f - Mathf.Abs(2f * reach - 1f);//中距离适合度
            float fit = (stats.NearHitCount * (1f - reach) + stats.MediumHitCount * middle + stats.FarHitCount * reach) / stats.ShotsHit;//距离维度适合度
            Add(ref evidence, ref available, fit, RangeWeight, stats.ShotsHit, FullHitSample);//累加射击距离维度的得分到最终武器评分
        }
        if (stats.BurstCount > 0)
        {
            // 点射／连射倾向 权重（38%）：统计整局所有射击轮，平均每轮射击发射 1 发子弹时只看点射分，5 发及以上只看连射分

            float sustained = Mathf.InverseLerp(1f, 5f, stats.AvgBurstShots);//计算点射／连射占比

            float cadence = 1f - Relative(gun, candidates, (WeaponCandidate w) => w.Interval); //射速属性分
            float magazine = Relative(gun, candidates, (WeaponCandidate w) => w.Magazine);//弹匣容量属性分

            //连射适合度 = （自动射击能力 + 射速属性分 + 弹匣容量属性分）/4，自动射击能力固定为2分
            float continuousFit = gun.Auto ? (2f + cadence + magazine) / 4f : 0f;
            //点射适合度 = （后坐力稳定性属性分 + 后坐力恢复属性分 + 默认射击模式得分）/3，默认射击模式得分：全自动0.5分，半自动1分
            float tapFit = (stability + recovery + (gun.Auto ? 0.5f : 1f)) / 3f;

            //按玩家点射／连射占比混合两种单项分：点射适合度 + 点射/连射占比 *（连射适合度-点射适合度）
            Add(ref evidence, ref available, Mathf.Lerp(tapFit, continuousFit, sustained), BurstWeight, stats.BurstCount, FullBurstSample);//累加点射/连射倾向维度的得分到最终武器评分
        }
        // 腰射／开镜倾向 权重（5%）：
        // 开镜端同时考虑瞄准扩散和开镜后坐稳定性，两项各占一半；腰射端由腰射扩散属性分决定
        float adsFit = (aim + adsStability) / 2f;//开镜射击适合度
        if (stats.AdsTimeRatio.HasValue)
            //适合度：按开镜开火时长占比混合腰射扩散属性分和开镜射击适合度
            Add(ref evidence, ref available, Mathf.Lerp(hip, adsFit, stats.AdsTimeRatio.Value), AdsWeight, stats.ShotsFired, FullShotSample);
        // 移动开火权重（5%）：
        if (stats.MovingFireRatio.HasValue)
            //适合度：站定端用开镜精度代表精确射击能力，移动端用腰射精度和稳定性的均值，用跑打占比混合两种单项分
            Add(ref evidence, ref available, Mathf.Lerp(aim, (hip + stability) / 2f, stats.MovingFireRatio.Value), MovingWeight, stats.ShotsFired, FullShotSample);
        // 头身收益权重（5%）：
        if (stats.HeadshotRatio.HasValue)
        {
            float body = Relative(gun, candidates, (WeaponCandidate w) => w.BodyDamage);//身体命中伤害属性分
            float head = Relative(gun, candidates, (WeaponCandidate w) => w.HeadDamage);//头部命中伤害属性分

            //适合度：按爆头率混合头部命中和身体命中伤害属性分
            Add(ref evidence, ref available, Mathf.Lerp(body, head, stats.HeadshotRatio.Value), HitZoneWeight, stats.ZonedHits, FullHitSample);
        }
        // 操控辅助权重（4%）：
        //适合度：命中率为 0 时适合度完全参考后坐力稳定性和后坐力恢复属性分；命中率达到 100% 时所有枪在此项均得 0.5，不反向奖励难操控的枪
        //根据命中率混合两种单项分
        float assistance = Mathf.Lerp((stability + recovery) / 2f, 0.5f, stats.HitRate);
        Add(ref evidence, ref available, assistance, AssistanceWeight, stats.ShotsFired, FullShotSample);

        // 从中性分 50 开始计分
        return Mathf.Clamp(50f + 100f * evidence / available, 0f, 100f);
    }

    /// <summary>
    /// 武器属性归一化（把参数映射到所有候选武器的该项属性的最小值和最大值之间），所有候选取值相同则返回中性值
    /// </summary>
    /// <param name="gun">当前待归一化的候选武器</param>
    /// <param name="candidates">参与比较的全部候选武器</param>
    /// <param name="field">待归一化的属性（传入武器类型返回武器属性的委托）</param>
    /// <returns></returns>
    private static float Relative(WeaponCandidate gun, List<WeaponCandidate> candidates, Func<WeaponCandidate, float> field)
    {
        float value = field(gun);
        float min = value, max = value;
        foreach (WeaponCandidate candidate in candidates)//遍历所有武器，求出该项属性的最大值和最小值
        {
            float v = field(candidate);
            min = Mathf.Min(min, v);
            max = Mathf.Max(max, v);
        }
        return max > min ? Mathf.InverseLerp(min, max, value) : 0.5f;//反向插值求出属性在所有候选武器的该项属性中的相对位置
    }

    /// <summary>
    /// 把一个评分维度的结果累加到最终武器评分，按样本数降低证据不足的维度对最终分数的影响
    /// </summary>
    /// <param name="evidence">累计的加权偏移量</param>
    /// <param name="available">已参与评分的维度权重之和</param>
    /// <param name="fit">当前维度对这把枪的单项适合度</param>
    /// <param name="weight">该项维度权重</param>
    /// <param name="samples">该项项实际拥有的样本数</param>
    /// <param name="fullSample">足以按完整影响力计分的样本数</param>
    private static void Add(ref float evidence, ref float available, float fit, float weight, int samples, int fullSample)
    {
        evidence += weight * Mathf.Clamp01((float)samples / fullSample) * (fit - 0.5f); //按可靠度累加相对于适合度中性值的偏移
        available += weight;//将本项权重累加到已参与评分的维度权重之和
    }
}
