using UnityEngine;

public class WeaponIdleState : WeaponStateBase
{
    public WeaponIdleState(Weapon_AutomaticGun weapon) : base(weapon)
    {
    }

    public override void OnEnter()
    {
        
    }
    public override void OnUpdate()
    {
        if(Weapon.state == WeaponState.Reload)//切换为换弹状态 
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

        if (Weapon.state == WeaponState.Fire)//切换为开火状态
        {
            Weapon.StateMachine.ChangeState(Weapon.FireState);
            return;
        }

        if (Weapon.state == WeaponState.Inspect)//切换为检视状态
        {
            Weapon.StateMachine.ChangeState(Weapon.InspectState);
            return;
        }
        //未处于开火状态时，准星持续回缩
        Weapon.crosshair.ShrinkCross(Weapon.crosshair.recoverSpeed);
    }

    public override void OnExit()
    {
        
    }
}
