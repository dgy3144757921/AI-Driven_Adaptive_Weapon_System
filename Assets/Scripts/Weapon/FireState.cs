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
        if (Weapon.state == WeaponState.Idle)
        {
            Weapon.StateMachine.ChangeState(Weapon.IdleState);
            return;
        }

        Weapon.animator.SetTrigger("Fire");
        RaycastHit hit;//保存射线命中对象的信息
        Vector3 shootDirection = Weapon.shootPoint.forward;//向射击点前方进行射线检测
        //设置随机弹道
        shootDirection = shootDirection + Weapon.shootPoint.TransformDirection(new Vector3(Random.Range(-Weapon.SpreadFactor, -Weapon.SpreadFactor), Random.Range(-Weapon.SpreadFactor, -Weapon.SpreadFactor)));
        if (Physics.Raycast(Weapon.shootPoint.position , shootDirection , out hit,  Weapon.range ))
        {
            Debug.Log("命中了"+hit.transform.name);
        }
    }

    public override void OnExit()
    {
    }
}
