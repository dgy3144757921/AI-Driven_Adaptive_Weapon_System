using JetBrains.Annotations;
using UnityEngine;

public class ReloadState : WeaponStateBase
{
    int currentHash;//本次播放的动画ID

    public ReloadState(Weapon_AutomaticGun weapon) : base(weapon)
    {
    }

    public override void OnEnter()
    {
        Weapon.FireRequested = false;//丢弃换弹前缓存的点击，避免换弹结束后自动开火

        //根据当前弹匣是否有剩余子弹判断播放对应动画及音频 
        currentHash = Weapon.currentBullet > 0
            ? Weapon.reloadAmmoLeftHash : Weapon.reloadOutOfAmmoHash;

        Weapon.animator.Play(currentHash);

        Weapon.audioSource.clip = currentHash == Weapon.reloadAmmoLeftHash
            ? Weapon.reloadSoundAmmotLeft : Weapon.reloadSoundOutOfAmmo;
        Weapon.audioSource.Play();
    }
    public override void OnUpdate()
    {
        //动画播放完毕自动切换回待机状态，期间不能被其他动画打断
        if (Weapon.onReloadFinished || Weapon.animator.GetCurrentAnimatorStateInfo(0).shortNameHash != currentHash)
        {
            Weapon.StateMachine.ChangeState(Weapon.IdleState);
        }

        Weapon.crosshair.ShrinkCross(Weapon.crosshair.reloadRecoverSpeed);//换弹时准星回缩
    }
    public override void OnExit()
    {
        Weapon.onReloadFinished = false;//重置播放完成标记位
    }
}
