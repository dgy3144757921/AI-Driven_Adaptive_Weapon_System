using UnityEngine;

public class FireState : WeaponStateBase
{
    public FireState(Weapon_AutomaticGun weapon) : base(weapon)
    {
    }

    public override void OnEnter()
    {
        
    }

    public override void OnUpdate()
    {    
        if (Weapon.state == WeaponState.Reload)//切换为换弹状态
        {
            Weapon.StateMachine.ChangeState(Weapon.ReloadState);
            return;
        }

        if (Weapon.state == WeaponState.AimFire) //切换瞄准开火
        {
            Weapon.StateMachine.ChangeState(Weapon.AimFireState);
            return;
        }

        if (Weapon.state == WeaponState.Aim) //切换瞄准
        {
            Weapon.StateMachine.ChangeState(Weapon.AimState);
            return;
        }

        if (Weapon.state == WeaponState.Inspect) //切换检视
        {
            Weapon.StateMachine.ChangeState(Weapon.InspectState);
            return;
        }

        if (Weapon.state == WeaponState.Idle)//切换为待机状态 
        {
            Weapon.StateMachine.ChangeState(Weapon.IdleState);
            return;
        }

        if (Time.time < Weapon.nextFireTime) return;//射击间隔未到，按住时等到冷却结束再开火

        //准星扩散
        Weapon.crosshair.ExpandCross(20);

        //交叉淡入播放开火动画，音效、特效、弹道与弹药消耗交由动画事件 OnFire 处理
        Weapon.animator.CrossFadeInFixedTime(Weapon.fireHash, 0.1f);
    }


    public override void OnExit()
    {
    }
}
