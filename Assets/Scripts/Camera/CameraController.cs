using Unity.Cinemachine;
using UnityEngine;
/// <summary>
/// 相机控制器 
/// </summary>
public class CameraController : MonoBehaviour
{
    private CinemachinePanTilt panTilt;
    private CinemachineCamera cinemachineCamera;

    private PlayerController player;//玩家
    private Transform followTarget;//相机跟随点（Player 下的 CameraTarget）
    private Vector3 followTargetStandPos;//站立时跟随点的本地位置

    private float pitch;//当前垂直旋转角度
    private float pan;//当前水平旋转角度（不含后坐力）
    private float recoilPitchOffset;//尚未恢复且镜头实际生效的向上后坐力偏移
    private float recoilYawOffset;//尚未恢复且镜头实际生效的水平后坐力偏移，正数向右、负数向左

    [Header("鼠标灵敏度")] 
    [Tooltip("水平灵敏度")]public float mouseSensitivityX = 0.5f;
    [Tooltip("水平灵敏度")] public float mouseSensitivityY = 0.5f;

    [Header("垂直旋转限制")]
    public float minPitch = -70f;
    public float maxPitch = 70f;

    [Header("下蹲视角")]
    [Tooltip("下蹲时相机随蹲姿下降的高度")] public float crouchCameraOffset = 1f;

    private void Awake()
    {
        panTilt = GetComponent<CinemachinePanTilt>();
        cinemachineCamera = GetComponent<CinemachineCamera>();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitFollowTarget();

        if (panTilt == null) return;

        //初始化俯仰角
        pitch = panTilt.TiltAxis.Value;

        //限制俯仰角度
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        //初始化水平角并记录为鼠标控制的基准角
        pan = panTilt.PanAxis.Value;

        //将基准角赋给Cinemachine
        panTilt.TiltAxis.Value = pitch;
        panTilt.PanAxis.Value = pan;

        //隐藏鼠标光标，按Esc恢复显示
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (panTilt == null) return;
        if (PauseMenuController.GameplayInputBlocked) return;//暂停时镜头不再跟随鼠标和响应光标点击

        //获取鼠标输入
        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");
        ApplyLook(mouseX, mouseY);

        //按Esc恢复光标显示
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        //按鼠标左键隐藏光标
        if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        //下蹲时压低跟随点，视角同步下降
        if (followTarget != null)
        {
            Vector3 pos = followTargetStandPos;
            pos.y -= crouchCameraOffset * player.CrouchAmount;
            followTarget.localPosition = pos;
        }
    }

    /// <summary>
    /// 相机控制器绑定的玩家
    /// </summary>
    public PlayerController Player => player;

    /// <summary>
    /// 找到 Player 下的相机跟随点，并记录站立时的本地高度
    /// </summary>
    private void InitFollowTarget()
    {
        player = FindFirstObjectByType<PlayerController>();
        if (player == null || cinemachineCamera == null) return;

        Transform target = cinemachineCamera.Target.TrackingTarget;
        if (target == null || !target.IsChildOf(player.transform)) return;//若不是玩家的子物体不接管

        followTarget = target;
        followTargetStandPos = target.localPosition;
    }

    /// <summary>
    /// 应用鼠标视角输入：向上或未受后坐力影响时正常转动；存在后坐力时，向下压枪优先抵扣未恢复的后坐力
    /// </summary>
    private void ApplyLook(float mouseX, float mouseY)
    {
        //鼠标输入的水平旋转：鼠标向右移动产生的转角为正
        float yawDelta = mouseX * mouseSensitivityX;

        //水平方向存在未恢复的后坐力时，反方向的鼠标位移优先用于抵扣它
        if (recoilYawOffset > 0f && yawDelta < 0f)
        {
            float compensated = Mathf.Max(yawDelta, -recoilYawOffset);
            recoilYawOffset += compensated;
            yawDelta -= compensated;
        }
        else if (recoilYawOffset < 0f && yawDelta > 0f)
        {
            float compensated = Mathf.Min(yawDelta, -recoilYawOffset);
            recoilYawOffset += compensated;
            yawDelta -= compensated;
        }

        pan += yawDelta;//将计算后的本帧水平位移累加到总水平位移上

        //鼠标输入的垂直旋转：鼠标向下移动产生的转角为正
        float pitchDelta = -mouseY * mouseSensitivityY;

        //还有后坐力未恢复时，向下压枪的鼠标位移优先抵扣未恢复的后坐力，多出的部分才改变基准俯仰角
        if (pitchDelta > 0f && recoilPitchOffset > 0f)
        {
            float compensated = Mathf.Min(pitchDelta, recoilPitchOffset);//本次向下位移中用于“偿还后坐力”的角度，取两者较小值，保证不会抵扣超过剩余后坐力
            recoilPitchOffset -= compensated;//减掉主动压枪后剩余的后坐力造成的实际向上位移
            pitchDelta -= compensated;//竖直方向实际位移
        }

        pitch = Mathf.Clamp(pitch + pitchDelta, minPitch, maxPitch);//将计算后的本帧垂直位移累加到总垂直位移上并限制俯仰角度
        ApplyAimRotation();//在鼠标基准角上叠加后坐力偏移后赋给Cinemachine
    }

    /// <summary>
    /// 当前尚未恢复、且镜头实际生效的向上后坐力偏移，已计入仰角上限和玩家压枪抵扣
    /// </summary>
    public float AppliedRecoilPitch => recoilPitchOffset;

    /// <summary>
    /// 当前尚未恢复、且镜头实际生效的水平后坐力偏移，正数向右，负数向左
    /// </summary>
    public float AppliedRecoilYaw => recoilYawOffset;

    /// <summary>
    /// 同时设置垂直向上和水平方向的后坐力偏移，由 RecoilController 在开火、恢复和同步时调用
    /// </summary>
    /// <param name="upwardDegrees">向上抬起的角度</param>
    /// <param name="rightDegrees">水平偏移的角度，正数向右，负数向左</param>
    public void SetRecoilOffset(float upwardDegrees, float rightDegrees)
    {
        recoilPitchOffset = Mathf.Max(0f, upwardDegrees);
        recoilYawOffset = rightDegrees;
        ApplyAimRotation();
    }

    /// <summary>
    /// 应用后坐力偏移：只改变镜头的实际俯仰和水平朝向，不修改鼠标控制的基准角，恢复后回到原瞄准方向
    /// </summary>
    private void ApplyAimRotation()
    {
        if (panTilt == null)
        {
            recoilPitchOffset = 0f;
            recoilYawOffset = 0f;
            return;
        }

        //Cinemachine 的 TiltAxis 正值向下、PanAxis 正值向右：向上后坐力从俯仰基准中减去，水平后坐力直接叠加到水平基准
        float tilt = Mathf.Clamp(pitch - recoilPitchOffset, minPitch, maxPitch);
        panTilt.TiltAxis.Value = tilt;
        panTilt.PanAxis.Value = pan + recoilYawOffset;

        recoilPitchOffset = Mathf.Max(0f, pitch - tilt);//只保留镜头实际生效且尚未恢复的俯仰偏移
    }
}
