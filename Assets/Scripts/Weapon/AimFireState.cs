using UnityEngine;

public class AimFireState : WeaponStateBase
{
    public AimFireState(Weapon_AutomaticGun weapon) : base(weapon)
    {
    }

    public override void OnEnter()
    {
        Weapon.animator.SetBool(Weapon.aimBoolHash, true);
    }
    public override void OnUpdate()
    {
        if (Weapon.state == WeaponState.Reload) //切换换弹
        {
            Weapon.isAiming = false;
            Weapon.transform.localPosition = Weapon.defaultPosition;//恢复默认持枪位置
            Weapon.StateMachine.ChangeState(Weapon.ReloadState);
            return;
        }

        if (Weapon.state == WeaponState.Fire) //切换开火
        {
            Weapon.transform.localPosition = Weapon.defaultPosition;//恢复默认持枪位置
            Weapon.StateMachine.ChangeState(Weapon.FireState);
            return;
        }

        if (Weapon.state == WeaponState.Aim) //切换瞄准
        {
            Weapon.StateMachine.ChangeState(Weapon.AimState);
            return;
        }

        if (Weapon.state == WeaponState.Idle) //切换待机
        {
            Weapon.StateMachine.ChangeState(Weapon.IdleState);
            return;
        }

        if (Weapon.animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Weapon.aimInHash)
        {
            Weapon.transform.localPosition = Weapon.aimingPosition;//切换武器持枪位置
        }

        if (Time.time < Weapon.nextFireTime) return;//射击间隔未到，按住时等到冷却结束再开火 

        Weapon.transform.localPosition = Weapon.aimingPosition;//切换武器持枪位置
        //交叉淡入播放瞄准开火动画，音效、特效、弹道与弹药消耗交由动画事件 OnFire 处理
        Weapon.animator.CrossFadeInFixedTime(Weapon.aimFireHash, 0.1f);
    }
    public override void OnExit()
    {
        Weapon.animator.SetBool(Weapon.aimBoolHash, false);
        if (!Weapon.isAiming) Weapon.StartCoroutine(Weapon.AimOutIEnumerator());//启动协程
    }
}
