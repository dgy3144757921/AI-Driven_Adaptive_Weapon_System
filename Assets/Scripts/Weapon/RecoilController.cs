using UnityEngine;

/// <summary>
/// 后坐力控制器：每次实际开火增加垂直与水平后坐力并驱动镜头偏转，枪械随主相机一起运动；停火后按固定速度回落。 
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Weapon_AutomaticGun))]
[DefaultExecutionOrder(-100)]
public class RecoilController : MonoBehaviour
{
    private Weapon_AutomaticGun weapon;
    private CameraController cameraController;

    [Header("垂直后坐力")]
    [Tooltip("后坐力偏小的前几发子弹数量")]
    [Min(0)] public int lowRecoilShotCount = 3;

    [Tooltip("前几发的较小后坐力")]
    [Min(0f)] public float lowRecoilPerShot = 0.6f;

    [Tooltip("单发最大后坐力：")]
    [Min(0f)] public float maxRecoilPerShot = 1.2f;

    [Tooltip("连续射击时每发后坐力增加的大小")]
    [Min(0f)] public float recoilIncreasePerShot = 0.15f;

    [Header("水平后坐力")]
    [Tooltip("前几发的固定水平偏移角度：正数向右，负数向左")]
    public float[] horizontalFixedOffsets = { 0.15f, -0.25f, -0.3f, 0.2f, 0.1f, -0.4f, -0.35f, 0.3f};

    [Tooltip("随机水平偏移最大角度：")]
    [Min(0f)] public float horizontalRandomMaxAngle = 0.4f;

    [Header("通用")]
    [Tooltip("开镜后坐力倍率：作用于每发的垂直和水平后坐力")]
    [Min(0f)] public float aimingRecoilMultiplier = 1f;

    [Tooltip("恢复速度：停火后垂直和水平后坐力每秒回落的角度")]
    [Min(0f)] public float recoverySpeed = 8f;

    [Tooltip("下蹲时的后坐力倍率")] private float crouchingMultiplier = 0.8f;
    [Tooltip("镜头当前实际抬高的角度")]private float currentVerticalRecoil;
    [Tooltip("镜头当前实际生效的水平后坐力偏移")]private float currentHorizontalRecoil;//正数向右，负数向左
    [Tooltip("本轮连射已打出的子弹数")]private int shotsInBurst;//垂直和水平后坐力都回落到 0 后重新计数
    [Tooltip("开火发生的帧")]private int lastShotFrame = -1;

    private void Awake()
    {
        weapon = GetComponent<Weapon_AutomaticGun>();
        cameraController = FindFirstObjectByType<CameraController>();
    }

    private void LateUpdate()
    {
        //先同步镜头的实际偏移,再计算需要恢复多少度
        if (cameraController != null)
        {
            currentVerticalRecoil = cameraController.AppliedRecoilPitch;
            currentHorizontalRecoil = cameraController.AppliedRecoilYaw;
        }

        //判断是否正在开火
        bool triggerStillDown = weapon != null &&
                                (weapon.state == WeaponState.Fire || weapon.state == WeaponState.AimFire);
        bool firing = triggerStillDown || lastShotFrame == Time.frameCount;//防止动画事件刚触发、状态又在本帧切换时立刻把刚加上的后坐力扣掉

        //停火后线性恢复：垂直量向0回落，水平量按符号向0回落，两者使用相同的角度速度
        if (!firing)
        {
            float recoveryStep = Mathf.Max(0f, recoverySpeed) * Time.deltaTime;
            currentVerticalRecoil = Mathf.MoveTowards(currentVerticalRecoil, 0f, recoveryStep);
            currentHorizontalRecoil = Mathf.MoveTowards(currentHorizontalRecoil, 0f, recoveryStep);

            if (currentVerticalRecoil <= 0f && currentHorizontalRecoil == 0f)
            {
                currentVerticalRecoil = 0f;
                currentHorizontalRecoil = 0f;
                shotsInBurst = 0;
            }
        }

        ApplyRecoil();//将结果应用到镜头实际偏移
    }

    private void OnDisable()
    {
        ResetRecoil();//清空后坐力相关信息
    }

    /// <summary>
    /// 由 Weapon_AutomaticGun.OnFire 在每次实际发射时调用一次
    /// </summary>
    public void OnShotFired()
    {
        //同一帧内玩家可能已经反向压枪抵扣了部分后坐力，先同步镜头的实际偏移再叠加本发偏移
        if (cameraController != null)
        {
            currentVerticalRecoil = cameraController.AppliedRecoilPitch;
            currentHorizontalRecoil = cameraController.AppliedRecoilYaw;
        }

        //垂直后坐力
        float perShotCap = Mathf.Max(lowRecoilPerShot, maxRecoilPerShot);//单发后坐力上限：不得小于最小后坐力

        int shotNumber = shotsInBurst + 1;//计算当前是连发中的第几发
        float verticalRecoil = lowRecoilPerShot;//先默认使用最小后坐力 
        if (shotNumber > lowRecoilShotCount)//连发数大于后坐力偏小阶段：后坐力逐发递增计算，并限制在最小后坐力和最大后坐力区间
        {
            float rampedRecoil = lowRecoilPerShot + recoilIncreasePerShot * (shotNumber - lowRecoilShotCount);
            verticalRecoil = Mathf.Min(perShotCap, rampedRecoil);
        }

        //水平后坐力：前几发按数组记录的固定值，超出数组长度后在正负最大角度之间随机
        float horizontalRecoil;
        if (horizontalFixedOffsets != null && shotNumber <= horizontalFixedOffsets.Length)
        {
            horizontalRecoil = horizontalFixedOffsets[shotNumber - 1];
        }
        else
        {
            float maxHorizontal = Mathf.Max(0f, horizontalRandomMaxAngle);
            horizontalRecoil = Random.Range(-maxHorizontal, maxHorizontal);
        }

        //瞄准开火时坐力乘上开镜倍率
        if (weapon != null && weapon.isAiming)
        {
            verticalRecoil *= aimingRecoilMultiplier;
            horizontalRecoil *= aimingRecoilMultiplier;
        }

        //完全下蹲时后坐力乘上下蹲倍率（减百分之20后坐力）
        if (cameraController!=null && cameraController.Player != null && cameraController.Player.CrouchAmount >= 1f)
        {
            verticalRecoil *= crouchingMultiplier;
            horizontalRecoil *= crouchingMultiplier;
        }

        //累加本发后坐力并更新连射状态
        currentVerticalRecoil += verticalRecoil;
        currentHorizontalRecoil += horizontalRecoil;
        shotsInBurst = shotNumber;
        lastShotFrame = Time.frameCount;//记录开火发生在哪一帧

        ApplyRecoil();//将计算结果应用到镜头实际偏移
    }

    /// <summary>
    /// 把目标后坐力输出给镜头
    /// </summary>
    private void ApplyRecoil()
    {
        float appliedVerticalRecoil = currentVerticalRecoil;
        float appliedHorizontalRecoil = currentHorizontalRecoil;
        if (cameraController != null)
        {
            cameraController.SetRecoilOffset(currentVerticalRecoil, currentHorizontalRecoil);//把垂直和水平目标偏移一起交给镜头
            appliedVerticalRecoil = cameraController.AppliedRecoilPitch;//取回镜头实际生效的垂直偏移
            appliedHorizontalRecoil = cameraController.AppliedRecoilYaw;//取回镜头实际生效的水平偏移
        }

        //将镜头实际偏移作为当前偏移量,用于下次更新计算偏移
        currentVerticalRecoil = Mathf.Max(0f, appliedVerticalRecoil);
        currentHorizontalRecoil = appliedHorizontalRecoil;
    }

    /// <summary>
    /// 清空累计后坐力、连射计数和视觉偏移。
    /// </summary>
    public void ResetRecoil()
    {
        currentVerticalRecoil = 0f;
        currentHorizontalRecoil = 0f;
        shotsInBurst = 0;
        lastShotFrame = -1;

        if (cameraController != null) cameraController.SetRecoilOffset(0f, 0f);
    }
}
