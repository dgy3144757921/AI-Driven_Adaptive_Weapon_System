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
        if (Weapon.state == WeaponState.Reload) //ÇÐ»»»»µ¯
        {
            Weapon.isAiming = false;
            Weapon.transform.localPosition = Weapon.defaultPosition;//»Ö¸´Ä¬ÈÏ³ÖÇ¹Î»ÖÃ
            Weapon.StateMachine.ChangeState(Weapon.ReloadState);
            return;
        }

        if (Input.GetKeyDown(Weapon.inspectInput)) //ÇÐ»»¼ìÊÓ
        {
            Weapon.isAiming = false;
            Weapon.StateMachine.ChangeState(Weapon.InspectState);
            return;
        }

        if (Weapon.state == WeaponState.Fire) //ÇÐ»»¿ª»ð
        {
            Weapon.transform.localPosition = Weapon.defaultPosition;//»Ö¸´Ä¬ÈÏ³ÖÇ¹Î»ÖÃ
            Weapon.StateMachine.ChangeState(Weapon.FireState);
            return;
        }

        if (Weapon.state == WeaponState.AimFire) //ÇÐ»»Ãé×¼¿ª»ð
        {
            Weapon.StateMachine.ChangeState(Weapon.AimFireState);
            return;
        }

        if (Weapon.state == WeaponState.Idle) //ÇÐ»»´ý»ú
        {
            Weapon.StateMachine.ChangeState(Weapon.IdleState);
            return;
        }
        
        if(Weapon.animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Weapon.aimInHash)
        {
            Weapon.transform.localPosition = Weapon.aimingPosition;//ÇÐ»»ÎäÆ÷³ÖÇ¹Î»ÖÃ
        }
    }
    public override void OnExit()
    {
        Weapon.animator.SetBool(Weapon.aimBoolHash, false);
        if (!Weapon.isAiming) Weapon.StartCoroutine(Weapon.AimOutIEnumerator());//Æô¶¯Ð­³Ì
    }
}
