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
        if(Weapon.state == WeaponState.Reload)//ÇÐ»»Îª»»µ¯×´Ì¬
        {
            Weapon.StateMachine.ChangeState(Weapon.ReloadState);
            return;
        }

        if (Weapon.state == WeaponState.AimFire) //ÇÐ»»Ãé×¼¿ª»ð
        {
            Weapon.StateMachine.ChangeState(Weapon.AimFireState);
            return;
        }

        if (Weapon.state == WeaponState.Aim) //ÇÐ»»Ãé×¼
        {
            Weapon.StateMachine.ChangeState(Weapon.AimState);
            return;
        }

        if (Weapon.state == WeaponState.Fire)//ÇÐ»»Îª¿ª»ð×´Ì¬
        {
            Weapon.StateMachine.ChangeState(Weapon.FireState);
            return;
        }

        if (Weapon.state == WeaponState.Inspect)//ÇÐ»»Îª¼ìÊÓ×´Ì¬
        {
            Weapon.StateMachine.ChangeState(Weapon.InspectState);
            return;
        }
        //Î´´¦ÓÚ¿ª»ð×´Ì¬Ê±£¬×¼ÐÇ³ÖÐø»ØËõ
        Weapon.crosshair.ShrinkCross(Weapon.crosshair.recoverSpeed);
    }

    public override void OnExit()
    {
        
    }
}
