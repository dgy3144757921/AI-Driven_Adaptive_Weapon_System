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
        if (Weapon.state == WeaponState.Idle)//切换为待机状态
        {
            Weapon.StateMachine.ChangeState(Weapon.IdleState);
            return;
        }

        if (Weapon.state == WeaponState.Reload)//切换为换弹状态
        {
            Weapon.StateMachine.ChangeState(Weapon.ReloadState);
            return;
        }

        if (Time.time < nextFireTime) return;//射击间隔未到，按住时等到冷却结束再开火

        //播放开火动画
        Weapon.animator.SetTrigger("Fire");

        //播放音效
        Weapon.audioSource.clip = Weapon.shootSound;
        Weapon.audioSource.Play();

        //播放特效
        Weapon.StartCoroutine(Weapon.MuzzleFlashLightOn());//开启枪口火光协程
        Weapon.muzzlePartic.Emit(1);//发射一个火焰粒子
        Weapon.sparkPartic.Emit(Random.Range(Weapon.minSparkEmission,Weapon.maxSparkEmission));//发射火星粒子

        //准星扩散
        Weapon.ExpandCross(20);

        //射线检测
        Weapon.Shoot(out RaycastHit hit , out Vector3 shootDirection);

        GameObject bullet = Object.Instantiate(Weapon.bulletPrefab, Weapon.shootPoint.position, Quaternion.LookRotation(shootDirection));
        bullet.GetComponent<Rigidbody>().linearVelocity = shootDirection * Weapon.bulletForce; 

        if (hit.collider != null)
        {
            Debug.Log("命中了" + hit.transform.name);
        }



        Weapon.currentBullet--;//子弹数-1
        Weapon.FireRequested = false;//本次点击已消耗
        nextFireTime = Time.time + Weapon.fireRate;//开火后，更新下次开火时间为本次时间加射击间隔
    }


    public override void OnExit()
    {
    }
}
