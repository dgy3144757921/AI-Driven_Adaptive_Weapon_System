using UnityEngine;

public class ReloadState : WeaponStateBase
{
    public ReloadState(Weapon_AutomaticGun weapon) : base(weapon)
    {
    }

    public override void OnEnter()
    {
        Weapon.Reload();
    }
    public override void OnUpdate()
    {
        if (Weapon.state == WeaponState.Idle)//ÇÐ»»Îª´ý»ú×´Ì¬
        {
            Weapon.StateMachine.ChangeState(Weapon.IdleState);
            return;
        }

        if (Weapon.state == WeaponState.Fire)//ÇÐ»»Îª¿ª»ð×´Ì¬
        {
            Weapon.StateMachine.ChangeState(Weapon.FireState);
            return;
        }

        Weapon.ShrinkCross(Weapon.reloadRecoverSpeed);//»»µ¯Ê±×¼ÐÇ»ØËõ
    }
    public override void OnExit()
    {
        
    }
}
