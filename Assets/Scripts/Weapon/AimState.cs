using UnityEngine;

public class AimState : WeaponStateBase
{
    public AimState(Weapon_AutomaticGun weapon) : base(weapon)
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

        if (Input.GetKeyDown(Weapon.inspectInput)) //切换检视
        {
            Weapon.isAiming = false;
            Weapon.StateMachine.ChangeState(Weapon.InspectState);
            return;
        }

        if (Weapon.state == WeaponState.Fire) //切换开火
        {
            Weapon.transform.localPosition = Weapon.defaultPosition;//恢复默认持枪位置
            Weapon.StateMachine.ChangeState(Weapon.FireState);
            return;
        }

        if (Weapon.state == WeaponState.AimFire) //切换瞄准开火
        {
            Weapon.StateMachine.ChangeState(Weapon.AimFireState);
            return;
        }

        if (Weapon.state == WeaponState.Idle) //切换待机
        {
            Weapon.StateMachine.ChangeState(Weapon.IdleState);
            return;
        }
        
        if(Weapon.animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Weapon.aimInHash)
        {
            Weapon.transform.localPosition = Weapon.aimingPosition;//切换武器持枪位置
        }
    }
    public override void OnExit()
    {
        Weapon.animator.SetBool(Weapon.aimBoolHash, false);
        if (!Weapon.isAiming) Weapon.StartCoroutine(Weapon.AimOutIEnumerator());//启动协程
    }
}
