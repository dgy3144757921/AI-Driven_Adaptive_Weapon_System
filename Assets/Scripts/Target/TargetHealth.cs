using UnityEngine;

public enum HitZone
{
    Body,
    Head
}

/// <summary>
/// 靶子生命值与受伤计算，命中部位由带Tag的碰撞体区分，复用原TargetScript的倒下、音效和自动弹起流程
/// </summary>
public class TargetHealth : TargetScript
{
    [Header("生命值")]
    [Tooltip("靶子当前生命值")] public int hp = 100;

    private int maxHp;
    private bool waitingForRecovery;

    public bool IsDead => hp <= 0;

    private void Awake()
    {
        maxHp = hp;
    }

    /// <summary>
    /// 被弹丸命中时由弹丸调用：根据命中碰撞体的Tag确定部位，读取发射枪械的伤害属性后由靶子计算并扣除本次伤害
    /// </summary>
    public void OnHit(Weapon_AutomaticGun weapon, HitZone hitZone)
    {
        if (weapon == null) return;

        int damage = hitZone == HitZone.Head ? weapon.headDamage : weapon.bodyDamage;
        TakeDamage(damage);
    }

    /// <summary>
    /// 扣除生命值，生命值归零时通知原TargetScript让靶子倒下
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (damage <= 0 || IsDead) return;

        hp = Mathf.Max(hp - damage, 0);
        if (hp == 0)
        {
            isHit = true;
            waitingForRecovery = true;
        }
    }

    private void LateUpdate()
    {
        if (!waitingForRecovery || isHit) return;

        //原TargetScript开始弹起靶子时就会把isHit复位，等起身动画播完再恢复生命值
        Animation targetAnimation = GetComponent<Animation>();
        if (targetAnimation != null && targetAnimation.IsPlaying("target_up")) return;

        hp = maxHp;
        waitingForRecovery = false;
    }
}
