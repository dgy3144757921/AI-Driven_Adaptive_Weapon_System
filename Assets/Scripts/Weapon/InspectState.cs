using UnityEngine;
using UnityPipeline.Microsoft.CodeAnalysis.FlowAnalysis;

public class InspectState : WeaponStateBase
{
    private bool enteredInspect;
    public InspectState(Weapon_AutomaticGun weapon) : base(weapon)
    {
    }

    public override void OnEnter()
    {
        enteredInspect = false;
        Weapon.animator.SetTrigger(Weapon.inspectTriggerHash);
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

        if (Weapon.state == WeaponState.Fire)//切换为开火状态
        {
            Weapon.StateMachine.ChangeState(Weapon.FireState);
            return;
        }

        if (Weapon.state == WeaponState.Idle)//切换为待机状态
        {
            Weapon.StateMachine.ChangeState(Weapon.IdleState);
            return;
        }

        if (Weapon.animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Weapon.inspectHash)
        {
            enteredInspect = true;//混合结束后动画状态机真正进入检视状态 
            return;
        }

        if (enteredInspect)//检视播完自动过渡回idle
        {
            Weapon.StateMachine.ChangeState(Weapon.IdleState);
        }
    }
    public override void OnExit()
    {
        
    }
}
