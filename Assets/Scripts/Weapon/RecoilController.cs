using UnityEngine;

/// <summary>
/// 后坐力控制器：每次实际开火增加后坐力并驱动镜头俯仰，枪械随主相机一起上抬；停火后按固定速度回落。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Weapon_AutomaticGun))]
[DefaultExecutionOrder(-100)]
public class RecoilController : MonoBehaviour
{
    [Header("垂直后坐力")]
    [Tooltip("后坐力偏小的前几发子弹数量")]
    [Min(0)] public int lowRecoilShotCount = 3;

    [Tooltip("前几发的较小后坐力")]
    [Min(0f)] public float lowRecoilPerShot = 0.35f;

    [Tooltip("单发最大后坐力：")]
    [Min(0f)] public float maxRecoilPerShot = 1.2f;

    [Tooltip("连续射击时每发后坐力增加的大小")]
    [Min(0f)] public float recoilIncreasePerShot = 0.15f;

    [Tooltip("开镜后坐力倍率")]
    [Min(0f)] public float aimingRecoilMultiplier = 0.7f;

    [Tooltip("恢复速度：停火后的回落速度")]
    [Min(0f)] public float recoverySpeed = 8f;

    private Weapon_AutomaticGun weapon;
    private CameraController cameraController;
    private float currentRecoil;
    private float currentShotRecoil;
    private int shotsInBurst;
    private int lastShotFrame = -1;
    private bool initialized;

    /// <summary>镜头当前实际抬高的角度（度）；达到仰角上限后不再增加，枪械随相机一起停止上抬。</summary>
    public float CurrentRecoil => currentRecoil;

    /// <summary>最近一发的单发后坐力（度/发），已应用单发上限和开镜倍率。</summary>
    public float CurrentShotRecoil => currentShotRecoil;

    /// <summary>本轮连射已打出的发数；累计后坐力回落到 0 后重新计数。</summary>
    public int ShotsInBurst => shotsInBurst;

    private void Awake()
    {
        Initialize();
    }

    private void OnValidate()
    {
        lowRecoilShotCount = Mathf.Max(0, lowRecoilShotCount);
        lowRecoilPerShot = Mathf.Max(0f, lowRecoilPerShot);
        maxRecoilPerShot = Mathf.Max(lowRecoilPerShot, maxRecoilPerShot);
        recoilIncreasePerShot = Mathf.Max(0f, recoilIncreasePerShot);
        aimingRecoilMultiplier = Mathf.Max(0f, aimingRecoilMultiplier);
        recoverySpeed = Mathf.Max(0f, recoverySpeed);
    }

    private void Initialize()
    {
        if (initialized) return;

        weapon = GetComponent<Weapon_AutomaticGun>();
        cameraController = FindFirstObjectByType<CameraController>();
        initialized = true;
    }

    /// <summary>
    /// 由 Weapon_AutomaticGun.OnFire 在每次实际发射时调用一次。
    /// </summary>
    public void OnShotFired()
    {
        if (!initialized) Initialize();

        int weakShotCount = Mathf.Max(0, lowRecoilShotCount);
        float weakRecoil = Mathf.Max(0f, lowRecoilPerShot);
        float perShotCap = Mathf.Max(weakRecoil, maxRecoilPerShot);

        int shotNumber = shotsInBurst + 1;
        float shotRecoil = weakRecoil;
        if (shotNumber > weakShotCount)
        {
            float rampedRecoil = weakRecoil + Mathf.Max(0f, recoilIncreasePerShot) * (shotNumber - weakShotCount);
            shotRecoil = Mathf.Min(perShotCap, rampedRecoil);
        }

        if (weapon != null && weapon.isAiming) shotRecoil *= Mathf.Max(0f, aimingRecoilMultiplier);

        currentShotRecoil = shotRecoil;
        currentRecoil += shotRecoil;
        shotsInBurst = shotNumber;
        lastShotFrame = Time.frameCount;
        ApplyRecoil();
    }

    private void LateUpdate()
    {
        if (!initialized) return;

        bool triggerStillDown = weapon != null &&
                                (weapon.state == WeaponState.Fire || weapon.state == WeaponState.AimFire);
        bool firing = triggerStillDown || lastShotFrame == Time.frameCount;

        if (!firing)
        {
            if (currentRecoil > 0f)
            {
                currentRecoil = Mathf.MoveTowards(currentRecoil, 0f, Mathf.Max(0f, recoverySpeed) * Time.deltaTime);
            }

            if (currentRecoil <= 0f)
            {
                currentRecoil = 0f;
                currentShotRecoil = 0f;
                shotsInBurst = 0;
            }
        }

        ApplyRecoil();
    }

    /// <summary>
    /// 清空累计后坐力、连射计数和视觉偏移。
    /// </summary>
    public void ResetRecoil()
    {
        currentRecoil = 0f;
        currentShotRecoil = 0f;
        shotsInBurst = 0;
        lastShotFrame = -1;

        if (!initialized) return;

        if (cameraController != null) cameraController.SetVerticalRecoilOffset(0f);
    }

    private void ApplyRecoil()
    {
        float appliedRecoil = currentRecoil;
        if (cameraController != null)
        {
            cameraController.SetVerticalRecoilOffset(currentRecoil);
            //镜头到达仰角上限后不再有可用的上抬角度，累计值停在实际上抬量。
            appliedRecoil = cameraController.AppliedRecoilPitch;
        }

        currentRecoil = Mathf.Max(0f, appliedRecoil);
    }

    private void OnDisable()
    {
        ResetRecoil();
    }
}
