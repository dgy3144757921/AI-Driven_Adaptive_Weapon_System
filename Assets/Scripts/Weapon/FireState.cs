using UnityEngine;

public class FireState : WeaponStateBase
{
    private float nextFireTime;//下一次允许开火的时间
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

        if (Time.time < nextFireTime) return;//射击间隔未到，按住时等到冷却结束再开火

        Weapon.animator.SetTrigger("Fire");
        
        Camera aimCamera = Camera.main;
        if (aimCamera == null) return;

        Ray aimRay = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));//从屏幕中心发射准星射线

        //设置随机弹道（在相机空间内偏移，范围为正负SpreadFactor）
        Vector3 spreadOffset = aimCamera.transform.TransformDirection(new Vector3(
            Random.Range(-Weapon.SpreadFactor, Weapon.SpreadFactor),
            Random.Range(-Weapon.SpreadFactor, Weapon.SpreadFactor), 0f));
        Vector3 shootDirection = (aimRay.direction + spreadOffset).normalized;

        RaycastHit hit;//保存射线命中对象的信息
        if (Physics.Raycast(aimRay.origin, shootDirection, out hit, Weapon.range, Weapon.aimMask, QueryTriggerInteraction.Ignore))
        {
            Debug.Log("命中了" + hit.transform.name);
        }

        Weapon.FireRequested = false;//本次点击已消耗
        nextFireTime = Time.time + Weapon.fireRate;//开火后，更新下次开火时间为本次时间加射击间隔
    }

    public override void OnExit()
    {
    }
}
