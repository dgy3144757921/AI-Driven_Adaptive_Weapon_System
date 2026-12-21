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

        if (Weapon.state == WeaponState.Inspect) //切换检视
        {
            Weapon.StateMachine.ChangeState(Weapon.InspectState);
            return;
        }

        if (Weapon.state == WeaponState.Idle)//切换为待机状态
        {
            Weapon.StateMachine.ChangeState(Weapon.IdleState);
            return;
        }

        if (Time.time < Weapon.nextFireTime) return;//射击间隔未到，按住时等到冷却结束再开火

        //交叉淡入播放开火动画
        Weapon.animator.CrossFadeInFixedTime(Weapon.fireHash, 0.1f);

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

        //子弹从枪口出发，瞄准准星射线上的命中点，避免枪口偏移导致弹着点固定偏离准星
        Vector3 spawnPos = Weapon.shootPoint.position;//子弹生成点
        Vector3 targetPos = hit.collider != null ? hit.point : spawnPos + shootDirection * Weapon.range;//射线命中点
        Vector3 bulletDirection = (targetPos - spawnPos).normalized;//计算从子弹生成点到射线命中点的子弹飞行方向

        //从对象池取出子弹并按照飞行方向施加力
        GameObject bullet = Weapon.bulletPool.Get(spawnPos, Quaternion.LookRotation(bulletDirection));
        Rigidbody bulletRigidbody = bullet.GetComponent<Rigidbody>();
        bulletRigidbody.useGravity = false;//将子弹设为不受重力
        bulletRigidbody.linearDamping = 0f;//将子弹所受空气阻力设为零，避免干扰计算出的弹道
        bulletRigidbody.linearVelocity = bulletDirection * Weapon.bulletForce;
        //从对象池取出子弹壳
        GameObject casing = Weapon.casingPool.Get(Weapon.casingBulletSpawnPoint.position);

        if (hit.collider != null)
        {
            Debug.Log("命中了" + hit.transform.name);
        }

        Weapon.currentBullet--;//子弹数-1
        Weapon.FireRequested = false;//本次点击已消耗
        Weapon.nextFireTime = Time.time + Weapon.fireRate;//开火后，更新下次开火时间为本次时间加射击间隔
        Weapon.UpdateAmmoUI();//更新子弹UI
    }


    public override void OnExit()
    {
    }
}
