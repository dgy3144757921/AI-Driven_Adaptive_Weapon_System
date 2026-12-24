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

    //当前垂直旋转角度
    private float pitch;
    private float recoilPitchOffset;//当前后坐力额外抬头的角度（度）
    private float appliedRecoilPitchOffset;//镜头受仰角限制后实际抬高的角度（度）

    [Header("鼠标灵敏度")] 
    [Tooltip("水平灵敏度")]public float mouseSensitivityX = 0.5f;
    [Tooltip("水平灵敏度")] public float mouseSensitivityY = 0.5f;

    [Header("Vertical Rotation Limit")]//垂直旋转限制
    public float minPitch = -70f;
    public float macPitch = 70f;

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
        pitch = Mathf.Clamp(pitch, minPitch, macPitch);

        //将限制后的值赋给Cinemachine
        panTilt.TiltAxis.Value = pitch;

        //隐藏鼠标光标，按Esc恢复显示
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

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
    /// 镜头相对鼠标基准俯仰实际抬高的角度（度），已计入仰角上限限制
    /// </summary>
    public float AppliedRecoilPitch => appliedRecoilPitchOffset;

    /// <summary>
    /// 设置后坐力产生的额外抬头角度，由 RecoilController 每帧同步
    /// </summary>
    /// <param name="upwardDegrees">向上抬起的角度（度）</param>
    public void SetVerticalRecoilOffset(float upwardDegrees)
    {
        recoilPitchOffset = Mathf.Max(0f, upwardDegrees);
        ApplyAimPitch();
    }

    /// <summary>
    /// 应用后坐力偏移：只改变镜头实际俯仰，不修改鼠标控制的基准俯仰角，恢复后自动回到原瞄准方向
    /// </summary>
    private void ApplyAimPitch()
    {
        if (panTilt == null) return;

        //Cinemachine 的 TiltAxis 正值向下，向上后坐力需要从基准角中减去，并继续受俯仰范围限制
        float tilt = Mathf.Clamp(pitch - recoilPitchOffset, minPitch, macPitch);
        panTilt.TiltAxis.Value = tilt;
        appliedRecoilPitchOffset = pitch - tilt;//实际抬头角度只取镜头没有被仰角上限截掉的部分
    }

    // Update is called once per frame
    void Update()
    {
        if (panTilt == null) return;

        //获取鼠标输入
        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        //水平旋转
        panTilt.PanAxis.Value += mouseX * mouseSensitivityX;

        //垂直旋转
        pitch -= mouseY * mouseSensitivityY;
        pitch = Mathf.Clamp(pitch, minPitch, macPitch);//限制俯仰角度
        ApplyAimPitch();//在鼠标基准角上叠加后坐力偏移后赋给Cinemachine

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
}
