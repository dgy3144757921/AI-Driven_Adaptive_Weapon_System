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
        if(Weapon.state == WeaponState.Fire)
        {
            Weapon.StateMachine.ChangeState(Weapon.FireState);
            return;
        }
    }

    public override void OnExit()
    {
        
    }
}
