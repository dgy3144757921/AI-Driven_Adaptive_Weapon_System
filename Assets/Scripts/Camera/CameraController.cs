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
        panTilt.TiltAxis.Value = pitch;//将限制后的值赋给Cinemachine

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
