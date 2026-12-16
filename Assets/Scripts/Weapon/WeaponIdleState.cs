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
        if(Weapon.state == WeaponState.Fire)//ÇÐ»»Îª¿ª»ð×´Ì¬
        {
            Weapon.StateMachine.ChangeState(Weapon.FireState);
            return;
        }

        if(Weapon.state == WeaponState.Reload)//ÇÐ»»Îª»»µ¯×´Ì¬
        {
            Weapon.StateMachine.ChangeState(Weapon.ReloadState);
            return;
        }
    }

    public override void OnExit()
    {
        
    }
}
