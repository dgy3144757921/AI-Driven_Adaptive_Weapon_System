using UnityEngine;

public class ReloadState : WeaponStateBase
{
    public ReloadState(Weapon_AutomaticGun weapon) : base(weapon)
    {
    }

    public override void OnEnter()
    {
        
    }
    public override void OnUpdate()
    {
        Weapon.ShrinkCross(Weapon.reloadRecoverSpeed);//»»µ¯Ê±×¼ÐÇ»ØËõ
    }
    public override void OnExit()
    {
        
    }
}
