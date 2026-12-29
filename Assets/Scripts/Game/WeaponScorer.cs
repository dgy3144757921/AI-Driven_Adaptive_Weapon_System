using System;
using System.Collections.Generic;
using UnityEngine;

internal static class WeaponScorer
{
    private const int FullShotSample = 20; // 开火行为维度达到完整权重所需的发数
    private const int FullHitSample = 10; // 命中分布维度达到完整权重所需的有效命中数
    private const int FullBurstSample = 5; // 点连偏好达到完整权重所需的有效射击轮数

    /// <summary>按练习行为计算候选武器的匹配分（0～100）；缺样本的维度不参与，小样本结果向中性分收缩。</summary>
    internal static float Score(PracticeStats stats, WeaponCandidate gun, List<WeaponCandidate> candidates)
    {
        float evidence = 0f; // 累计各维度相对中性值的加权偏移；适合当前玩家为正，不适合为负。
        float available = 0f; // 只累加有样本的维度权重，例如没有任何命中时，不计距离和头身两项。
        // 未开火时无法区分玩家倾向，所有候选都返回中性分 50，而不是最低分 0。
        if (stats == null || stats.ShotsFired == 0) return 50f;

        // Relative 比较的是这把枪在本批候选中的位置；扩散和后坐力越小越好，因此用 1 减去相对值，回正速度则直接取相对值。
        float hip = 1f - Relative(gun, candidates, w => w.HipSpread);
        float aim = 1f - Relative(gun, candidates, w => w.AimSpread);
        float stability = 1f - Relative(gun, candidates, w => w.Recoil);
        float recovery = Relative(gun, candidates, w => w.Recovery);
        if (stats.ShotsHit > 0)
        {
            // 距离偏好（25%）：用近、中、远各档的命中占比加权，不用总发数作分母，因为未命中的子弹没有命中距离。
            float range = Relative(gun, candidates, w => w.Range);
            // 短射程偏近（1-range），长射程偏远（range）；中距离分在候选射程区间的中点最高，在两端为 0。这是相对匹配，不是实际伤害衰减。
            float middle = 1f - Mathf.Abs(2f * range - 1f);
            float fit = (stats.NearHitCount * (1f - range) + stats.MediumHitCount * middle + stats.FarHitCount * range) / stats.ShotsHit;
            Add(ref evidence, ref available, fit, 25f, stats.ShotsHit, FullHitSample);
        }
        if (stats.BurstCount > 0)
        {
            // 点射／连射（25%）：统计整局所有射击轮。平均每轮 1 发只看点射分，5 发及以上只看连射分，3 发时两者各占一半。
            float sustained = Mathf.InverseLerp(1f, 5f, stats.AvgBurstShots);
            float cadence = 1f - Relative(gun, candidates, w => w.Interval); // 配置值是两发间隔，越短表示射速越快。
            float magazine = Relative(gun, candidates, w => w.Magazine);
            // 这里的 Auto 描述候选武器，而不是玩家的射击模式：能自动开火占连射分的一半，射速和弹匣各占四分之一。
            float continuousFit = gun.Auto ? (2f + cadence + magazine) / 4f : 0f;
            // 点射分等权考虑低后坐、快速回正和枪型偏好；最后一项给半自动 1、自动 0.5，自动武器也能靠操控性获得较高点射分。
            float tapFit = (stability + recovery + (gun.Auto ? 0.5f : 1f)) / 3f;
            Add(ref evidence, ref available, Mathf.Lerp(tapFit, continuousFit, sustained), 25f, stats.BurstCount, FullBurstSample);
        }
        // 腰射／开镜（15%）：按开镜开火时长占比混合两种精度；例如 80% 开镜就是 20% 腰射精度 + 80% 开镜精度，不按发数混合。
        if (stats.AdsTimeRatio.HasValue)
            Add(ref evidence, ref available, Mathf.Lerp(hip, aim, stats.AdsTimeRatio.Value), 15f, stats.ShotsFired, FullShotSample);
        // 移动开火（15%）：站定端用开镜精度代表精确射击能力，移动端用腰射精度和稳定性的均值；这是评分假设，不代表站定时一定开镜。
        if (stats.MovingFireRatio.HasValue)
            Add(ref evidence, ref available, Mathf.Lerp(aim, (hip + stability) / 2f, stats.MovingFireRatio.Value), 15f, stats.ShotsFired, FullShotSample);
        // 头身收益（15%）：按可分区命中的头身比例混合两项相对伤害。爆头率为 0 时使用身伤分；没有可分区命中时跳过整项。
        if (stats.HeadshotRatio.HasValue)
        {
            float body = Relative(gun, candidates, w => w.BodyDamage);
            float head = Relative(gun, candidates, w => w.HeadDamage);
            Add(ref evidence, ref available, Mathf.Lerp(body, head, stats.HeadshotRatio.Value), 15f, stats.ZonedHits, FullHitSample);
        }
        // 操控辅助（5%）：命中率为 0 时完全看低后坐和快速回正；命中率达到 100% 时所有枪在此项均得 0.5，不反向奖励难操控的枪。
        float assistance = Mathf.Lerp((stability + recovery) / 2f, 0.5f, stats.HitRate);
        Add(ref evidence, ref available, assistance, 5f, stats.ShotsFired, FullShotSample);
        // 从中性分 50 出发，用有效维度的权重和而非固定的 100 作分母，避免把缺失维度当成低分。
        return Mathf.Clamp(50f + 100f * evidence / available, 0f, 100f);
    }

    /// <summary>把参数映射到候选集的最小值和最大值之间，所有候选取值相同则返回中性值。</summary>
    private static float Relative(WeaponCandidate gun, List<WeaponCandidate> candidates, Func<WeaponCandidate, float> field)
    {
        float value = field(gun);
        float min = value, max = value;
        foreach (WeaponCandidate candidate in candidates)
        {
            float v = field(candidate);
            min = Mathf.Min(min, v);
            max = Mathf.Max(max, v);
        }
        return max > min ? Mathf.InverseLerp(min, max, value) : 0.5f;
    }

    /// <summary>累计当前维度相对中性值的偏移，按样本数降低证据不足的维度对最终分数的影响。</summary>
    private static void Add(ref float evidence, ref float available, float fit, float weight, int samples, int fullSample)
    {
        // 例如开火 5 发、满权重需 20 发，则只保留该项偏离 0.5 的四分之一；分母仍加完整权重，因此样本少时分数靠近 50，而不是放大少数几发的影响。
        evidence += weight * Mathf.Clamp01((float)samples / fullSample) * (fit - 0.5f);
        available += weight;
    }
}
