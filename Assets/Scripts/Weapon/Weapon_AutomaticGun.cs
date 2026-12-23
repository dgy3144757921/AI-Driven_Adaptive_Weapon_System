using JetBrains.Annotations;
using Newtonsoft.Json.Linq;
using System.Collections;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

public enum WeaponState
{
    Idle,
    Fire,
    Reload,
    Aim,
    AimFire,
    Inspect
}

public enum ShootMode
{
    Auto,
    Semi
}

public class Weapon_AutomaticGun : MonoBehaviour
{
    public Animator animator;
    public AudioSource audioSource;

    [Header("武器部件位置")]
    [Tooltip("子弹发射位置")] public Transform shootPoint;
    [Tooltip("子弹特效位置")] public Transform bulletVFXPoint;
    [Tooltip("子弹抛壳位置")] public Transform casingBulletSpawnPoint;
    [Tooltip("枪械默认位置")] public Vector3 defaultPosition;
    [Tooltip("枪械瞄准位置")] public Vector3 aimingPosition = new Vector3(0, -0.1f , 0);

    [Header("音频")]
    [Tooltip("开火音效")] public AudioClip shootSound; 
    [Tooltip("带消音器开火音效")] public AudioClip silencerShootSound; 
    [Tooltip("换弹音效")] public AudioClip reloadSoundAmmotLeft;  
    [Tooltip("空仓换弹音效")] public AudioClip reloadSoundOutOfAmmo; 
    [Tooltip("瞄准音效")] public AudioClip aimSound;

    [Header("动画状态ID")]//把动画状态名字字符串转为哈希值，避免每次调用时重复传字符串增加开销
    [Tooltip("切枪动画")] public int takeOutHash;
    [Tooltip("开火动画")] public int fireHash;
    [Tooltip("换弹动画")] public int reloadAmmoLeftHash;
    [Tooltip("空仓换弹动画")] public int reloadOutOfAmmoHash;
    [Tooltip("检视动画")] public int inspectHash;
    [Tooltip("检视动画Trigger值")] public int inspectTriggerHash;
    [Tooltip("行走动画Bool值")] public int walkBoolHash;
    [Tooltip("奔跑动画Bool值")] public int runBoolHash;
    [Tooltip("进入瞄准动画")] public int aimInHash;
    [Tooltip("退出瞄准动画")] public int aimOutHash;
    [Tooltip("瞄准射击动画")] public int aimFireHash;
    [Tooltip("瞄准Bool值")] public int aimBoolHash;

    [Header("键位设置")]
    [Tooltip("换弹")] public KeyCode reloadInput = KeyCode.R;
    [Tooltip("切换射击模式")] public KeyCode changeShootModeInput = KeyCode.B;
    [Tooltip("检视武器")] public KeyCode inspectInput = KeyCode.Y;

    [Header("枪械属性")]
    [Tooltip("武器类型")] public bool IS_AUTORIFLE;//是否是全自动武器
    [Tooltip("是否有消音器")] public bool HAS_SILENCER;
    [Tooltip("射程")] public float range = 300f;
    [Tooltip("射击间隔")] public float fireRate = 0.12f;
    [Tooltip("下一次允许开火的时间（腰射与瞄准开火共用）")] public float nextFireTime;
    [Tooltip("初始射击间隔")] public float originRate = 0.12f;
    [Tooltip("半自动射击间隔")] public float semiRate = 0.2f;
    [Tooltip("瞄准时的射击误差")] public float aimingSpreadFactor = 3f; 
    [Tooltip("子弹发射的力")] public float bulletForce = 150f;
    [Tooltip("弹夹子弹上限")] public int bulletMag = 30;
    [Tooltip("当前弹夹剩余子弹")] public int currentBullet;
    [Tooltip("备弹数量")] public int extraBullet;

    [Header("瞄准视野")]
    [Tooltip("驱动主相机的Cinemachine虚拟相机")] public CinemachineCamera viewCamera;
    [Tooltip("瞄准时是否开启准星中心点")] public bool CrossCenterImgOn;
    [Tooltip("默认视野大小")] public float normalFieldOfView = 60f;
    [Tooltip("瞄准时的视野大小")] public float aimingFieldOfView = 40f;
    [Tooltip("视野过渡的平滑时间")] public float fieldOfViewSmoothTime = 0.1f;
    private float targetFieldOfView;//当前视野过渡的目标值
    private float fieldOfViewVelocity;//SmoothDamp使用的速度缓存

    [Header("特效")]
    [Tooltip("枪口火光")] public Light muzzleflashLight;
    [Tooltip("火焰粒子特效")] public ParticleSystem muzzlePartic;
    [Tooltip("火星粒子特效")] public ParticleSystem sparkPartic;
    public float lightDuration = 0.02f;//灯光持续时间
    //火光散布区间
    public int minSparkEmission = 1;
    public int maxSparkEmission = 7;

    [Header("子弹")]
    [Tooltip("子弹预制体")] public GameObject bulletPrefab;
    [Tooltip("子弹壳预制体")] public GameObject casingPrefab;
    [Tooltip("子弹对象池")] public ObjectPool bulletPool;
    [Tooltip("子弹壳对象池")] public ObjectPool casingPool;

    [Header("射击检测")]
    [Tooltip("准星射线检测的Layer层")] public LayerMask aimMask;

    [Header("枪械状态")]
    [Tooltip("状态枚举")]public WeaponState state;
    [Tooltip("是否处于瞄准状态（右键切换）")] public bool isAiming;
    [Tooltip("射击模式")]public ShootMode shootMode;
    private string shootModeName;//射击模式对应中文名称
    public bool onReloadFinished = false;//判断换弹动画是否播放完毕的标记位
    
    //将检测开火输入设为只读属性，Update时，每帧都会重新Get一次ShootInput，实现每帧判断是否输入
    private bool ShootInput => shootMode == ShootMode.Auto ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);//根据当前射击模式读取开火输入：全自动按住连发，半自动按下单发

    [Header("UI")]
    [Tooltip("准星")]public Image[] crossQuarterImgs; 
    [Tooltip("初始准星扩散")] public float initialExpandedDegree = 45f;
    [Tooltip("当前准星扩散")] public float currentExpandedDegree; 
    [Tooltip("准星扩散过渡速度")] [SerializeField] private float crossExpandSmoothSpeed = 20f;
    [Tooltip("最大扩散")][SerializeField] private float maxCrossDegree = 60f; 
    [Tooltip("停止射击时的回缩速度（像素/秒）")] public float recoverSpeed = 200f;
    [Tooltip("换弹时的回缩速度（像素/秒）")] public float reloadRecoverSpeed = 220f;
    [Tooltip("子弹数量")] public TMP_Text ammoTextUI;
    [Tooltip("射击模式")] public TMP_Text shootModeTextUI;
    private Vector3[] crossCenterPos;//各准星线父空间中的中心点位置，准星基础线由中心点向外叠加扩散值算出
    //左、右、上、下 准星线对应方向
    private static readonly Vector3[] crossDirs = { Vector3.left, Vector3.right, Vector3.up, Vector3.down };
    private float movementSpread;//玩家移动/空中状态带来的扩散偏移
    private float crouchShrink;//玩家下蹲带来的准星缩小偏移

    public bool FireRequested { get; set; }//缓存的轻点开火请求，由FireState消耗

    //状态机
    public StateMachine<Weapon_AutomaticGun> StateMachine {  get; private set; }
    public FireState FireState { get; private set; }
    public WeaponIdleState IdleState { get; private set; }
    public ReloadState ReloadState { get; private set; }
    public InspectState InspectState { get; private set; }
    public AimState AimState { get; private set; } 
    public AimFireState AimFireState { get; private set; }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();

        //初始化动画状态ID
        takeOutHash = Animator.StringToHash("take_out_weapon");
        fireHash = Animator.StringToHash("fire");
        reloadAmmoLeftHash = Animator.StringToHash("reload_ammo_left");
        reloadOutOfAmmoHash = Animator.StringToHash("reload_out_of_ammo");
        inspectHash = Animator.StringToHash("inspect_weapon");
        inspectTriggerHash = Animator.StringToHash("Inspect");
        walkBoolHash = Animator.StringToHash("Walk");
        runBoolHash = Animator.StringToHash("Run");
        aimInHash = Animator.StringToHash("aim_in");
        aimOutHash = Animator.StringToHash("aim_out");
        aimFireHash = Animator.StringToHash("aim_fire");
        aimBoolHash = Animator.StringToHash("Aim");

        //射线检测层兜底排除Player层
        if (aimMask.value == 0) aimMask = ~(1 << LayerMask.NameToLayer("Player"));

        //初始化子弹数量
        currentBullet = bulletMag;
        extraBullet = bulletMag * 5;

        //默认关闭枪口火光
        muzzleflashLight.enabled = false;

        //根据配置的初始扩散值，从准星中心点向四个方向算出基础线位置，并立即应用
        Transform crossCenter = crossQuarterImgs[4].transform;//准星中心点（Line_C）
        crossCenterPos = new Vector3[crossDirs.Length];
        currentExpandedDegree = GetInitialExpandedDegree();
        for (int i = 0; i < crossDirs.Length; i++)
        {
            Transform crossLine = crossQuarterImgs[i].transform;
            Vector3 centerInParent = crossLine.parent.InverseTransformPoint(crossCenter.position);//把中心点换算到该准星线父节点的本地空间
            crossCenterPos[i] = centerInParent;
            crossLine.localPosition = centerInParent + crossDirs[i] * currentExpandedDegree;//基础线位置 = 中心点 + 方向 * 初始扩散值
        }

        //根据武器类型初始化射击模式
        if (IS_AUTORIFLE)
        {
            shootMode = ShootMode.Auto;
            shootModeName = "全自动";
            fireRate = originRate;
        }
        else
        {
            shootMode = ShootMode.Semi;
            shootModeName = "半自动";
            fireRate = semiRate;
        }

        //获取枪械初始位置
        defaultPosition = transform.localPosition;

        //获取驱动主相机的虚拟相机，视野初始保持默认大小
        if (viewCamera == null) viewCamera = FindFirstObjectByType<CinemachineCamera>();
        targetFieldOfView = normalFieldOfView;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StateMachine = new StateMachine<Weapon_AutomaticGun>(this);
        FireState = new FireState(this);
        IdleState = new WeaponIdleState(this);
        ReloadState = new ReloadState(this);
        InspectState = new InspectState(this);
        AimState = new AimState(this);
        AimFireState = new AimFireState(this);

        StateMachine.ChangeState(IdleState);//设置默认状态为Idle
        UpdateAmmoUI();//更新UI
    }

    // Update is called once per frame
    void Update()
    {
        //射击模式判断
        if (IS_AUTORIFLE)
        {
            if (Input.GetKeyDown(changeShootModeInput))
            {
                shootMode = shootMode == ShootMode.Auto ? ShootMode.Semi : ShootMode.Auto;//根据当前模式自动切换为另一种
                shootModeName = shootMode == ShootMode.Auto ? "全自动" : "半自动";//根据当前模式匹配中文名
                fireRate = shootMode == ShootMode.Auto ? originRate : semiRate;//根据当前模式匹配射速

                UpdateAmmoUI();//更新UI
            }
        }

        //切枪/换弹动画锁定期间忽略右键，其他时间右键切换瞄准，瞄准中再次点击右键退出瞄准
        bool aimInputLocked = animator.GetCurrentAnimatorStateInfo(0).shortNameHash == takeOutHash ||
                              StateMachine.CurrentState == ReloadState;
        if (!aimInputLocked && Input.GetMouseButtonDown(1))
        {
            isAiming = !isAiming;
        }

        //状态判断
        if (animator.GetCurrentAnimatorStateInfo(0).shortNameHash == takeOutHash)//切枪动画未播放完毕时锁定状态，任何状态都不能打断
        {
            state = WeaponState.Idle;
        }
        else if (StateMachine.CurrentState == ReloadState)//换弹期间锁定状态，不响应开火/瞄准等输入
        {
            state = WeaponState.Reload;
        }
        else if (extraBullet > 0 && currentBullet < bulletMag &&
            (Input.GetKeyDown(reloadInput) || currentBullet == 0))//换弹输入优先级最高
        {
            state = WeaponState.Reload;
        }
        else if (currentBullet > 0 && (ShootInput || FireRequested))//射击
        {
            if (Input.GetMouseButtonDown(0)) FireRequested = true;//缓存这次点击，冷却中松开也不会丢失
            if (isAiming)//开镜射击
            {
                state = WeaponState.AimFire;
            }
            else
            {
                state = WeaponState.Fire;//腰射
            }
        }
        else if (isAiming)//开镜
        {
            state = WeaponState.Aim;
        }
        else if (Input.GetKeyDown(inspectInput) || StateMachine.CurrentState == InspectState)//检视(检视动画期间锁定，避免被Idle覆盖，但可以被射击、换弹、瞄准打断）
        {
            state = WeaponState.Inspect;
        }
        else
        {
            state = WeaponState.Idle;
        }

        StateMachine.Update();//更新状态机

        //松开瞄准后立即把视野目标恢复为默认值，覆盖换弹、开火等打断瞄准的退出路径
        if (!isAiming) targetFieldOfView = normalFieldOfView;

        UpdateCross();//准星扩散过渡
        UpdateFieldOfView();//平滑过渡虚拟相机视野
    }

    /// <summary>
    /// 每帧平滑调整虚拟相机的视野，由CinemachineBrain同步到最终渲染的相机
    /// </summary>
    private void UpdateFieldOfView()
    {
        if (viewCamera == null) return;

        viewCamera.Lens.FieldOfView = Mathf.SmoothDamp(
            viewCamera.Lens.FieldOfView,
            targetFieldOfView,
            ref fieldOfViewVelocity,
            fieldOfViewSmoothTime);
    }

    /// <summary>
    /// 获取当前准星内部空隙半径，即四条准星线内边缘到屏幕中心的距离（UI像素），用来计算弹道偏移
    /// </summary>
    private float GetCurrentSpreadPixels()
    {
        //瞄准射击时弹道偏移按瞄准误差设置
        float displayDegree = state == WeaponState.AimFire
            ? aimingSpreadFactor
            : currentExpandedDegree + movementSpread - crouchShrink;//准星实际变化 = 开火扩散 + 移动扩散 - 下蹲缩小
        if (crossQuarterImgs == null || crossQuarterImgs.Length == 0 || crossQuarterImgs[0] == null)
        {
            return Mathf.Max(0f, displayDegree);
        }

        //准星线外边缘到屏幕中心的距离就是 displayDegree，扩散半径取这个范围
        float gap = Mathf.Max(0f, displayDegree);
        float canvasScale = crossQuarterImgs[0].canvas != null ? crossQuarterImgs[0].canvas.scaleFactor : 1f;//Canvas缩放大小
        return gap * canvasScale;
    }

    /// <summary>
    /// 执行一次开火（由 fire / aim_fire 动画事件调用）
    /// </summary>
    public void OnFire()
    {
        //播放音效
        audioSource.clip = HAS_SILENCER ? silencerShootSound : shootSound;
        audioSource.Play();

        //播放特效
        StartCoroutine(MuzzleFlashLightOn());//开启枪口火光协程
        muzzlePartic.Emit(1);//发射一个火焰粒子
        sparkPartic.Emit(Random.Range(minSparkEmission, maxSparkEmission));//发射火星粒子

        //射线检测
        Shoot(out RaycastHit hit, out Vector3 shootDirection);

        //子弹从枪口出发，瞄准准星射线上的命中点，避免枪口偏移导致弹着点固定偏离准星
        Vector3 spawnPos = shootPoint.position;//子弹生成点
        Vector3 targetPos = hit.collider != null ? hit.point : spawnPos + shootDirection * range;//射线命中点
        Vector3 bulletDirection = (targetPos - spawnPos).normalized;//计算从子弹生成点到射线命中点的子弹飞行方向

        //从对象池取出子弹并按照飞行方向施加力
        GameObject bullet = bulletPool.Get(spawnPos, Quaternion.LookRotation(bulletDirection));
        Rigidbody bulletRigidbody = bullet.GetComponent<Rigidbody>();
        bulletRigidbody.useGravity = false;//将子弹设为不受重力
        bulletRigidbody.linearDamping = 0f;//将子弹所受空气阻力设为零，避免干扰计算出的弹道
        bulletRigidbody.linearVelocity = bulletDirection * bulletForce;
        //从对象池取出子弹壳
        GameObject casing = casingPool.Get(casingBulletSpawnPoint.position);

        if (hit.collider != null)
        {
            Debug.Log("命中了" + hit.transform.name);
        }

        currentBullet--;//子弹数-1
        FireRequested = false;//本次点击已消耗
        nextFireTime = Time.time + fireRate;//开火后，更新下次开火时间为本次时间加射击间隔
        UpdateAmmoUI();//更新子弹UI
    }

    /// <summary>
    ///开火：从屏幕中心发射带散布的射线做命中检测
    /// </summary>
    /// <param name="hit">hit保存命中对象信息，hit.collider为null表示未命中</param>
    /// <param name="shootDirection">射线发射方向</param>
    public void Shoot(out RaycastHit hit , out Vector3 shootDirection)
    {
        hit = default;
        Camera aimCamera = Camera.main;

        //在准星空隙范围内随机取一个屏幕点，让子弹落点始终落在准星范围内
        float spreadPixels = GetCurrentSpreadPixels();
        float angle = Random.value * Mathf.PI * 2f;//Random.value取[0, 1)的随机数，乘2π，得到[0, 2π)的随机角度，也就是随机选一个方向
        float radius = Mathf.Sqrt(Random.value) * spreadPixels;//Random.value 取[0, 1) 的随机数，乘上spreadPixels决定离准星中心多远，开平方Sqrt是为了让随机点在圆内按面积均匀分布（半径越小的地方概率按面积比例缩小，落点不会全挤在中心）
        Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;

        Vector3 viewportPoint = new Vector3(
            0.5f + offset.x / aimCamera.pixelWidth,
            0.5f + offset.y / aimCamera.pixelHeight,
            0f);
        Ray aimRay = aimCamera.ViewportPointToRay(viewportPoint);
        shootDirection = aimRay.direction;

        Physics.Raycast(aimRay.origin, shootDirection, out hit, range, aimMask, QueryTriggerInteraction.Ignore);
    }

    /// <summary>
    /// 开启枪口火光
    /// </summary>
    /// <returns></returns>
    public IEnumerator MuzzleFlashLightOn()
    {
        muzzleflashLight.enabled = true;
        yield return new WaitForSeconds(lightDuration);//开启灯光后等待持续时间结束关闭灯光
        muzzleflashLight.enabled = false;
    }


    /// <summary>
    /// 设置移动/空中状态带来的扩散偏移（由 PlayerController 调用）
    /// </summary>
    public void SetMovementSpread(float value)
    {
        movementSpread = Mathf.Max(0f, value);
    }

    /// <summary>
    /// 设置下蹲带来的准星缩小偏移（由 PlayerController 调用）
    /// </summary>
    public void SetCrouchShrink(float value)
    {
        crouchShrink = Mathf.Max(0f, value);
    }

    /// <summary>
    /// 计算准星扩散
    /// </summary>
    /// <param name="add">准星扩散程度</param>
    public void ExpandCross(float add)
    {
        currentExpandedDegree = Mathf.Clamp(currentExpandedDegree + add, 0f, maxCrossDegree);//计算当前准星扩散程度
    }

    /// <summary>
    /// 获取配置的初始准星扩散值，限制在 [0, maxCrossDegree] 内
    /// </summary>
    private float GetInitialExpandedDegree()
    {
        return Mathf.Clamp(initialExpandedDegree, 0f, maxCrossDegree);
    }

    /// <summary>
    /// 计算准星回缩
    /// </summary>
    /// <param name="speed">每秒回缩量</param>
    public void ShrinkCross(float speed)
    {
        currentExpandedDegree = Mathf.MoveTowards(currentExpandedDegree, GetInitialExpandedDegree(), speed * Time.deltaTime);//每秒按回缩量回缩，最低回到初始扩散值
    }

    /// <summary>
    /// 更新准星平滑扩散/回缩
    /// </summary>
    private void UpdateCross()
    {
        //瞄准/瞄准射击时隐藏四条准星线，只保留中心点
        bool hideCrossLines = state == WeaponState.Aim || state == WeaponState.AimFire;
        float displayDegree = Mathf.Max(0f, currentExpandedDegree + movementSpread - crouchShrink);//准星实际扩散量 = 开火扩散 + 移动扩散 - 下蹲缩小，不能为负以免准星线越过中心翻转

        float t = 1f - Mathf.Exp(-crossExpandSmoothSpeed * Time.deltaTime);//帧率无关的平滑系数
        for (int i = 0; i < crossDirs.Length; i++)
        {
            crossQuarterImgs[i].enabled = !hideCrossLines;
            if(!CrossCenterImgOn) crossQuarterImgs[4].enabled = !hideCrossLines;
            Vector3 targetPos = crossCenterPos[i] + crossDirs[i] * displayDegree;//目标位置 = 中心点 + 方向 * 当前实际扩散量
            crossQuarterImgs[i].transform.localPosition =
                Vector3.Lerp(crossQuarterImgs[i].transform.localPosition, targetPos, t);//从当前位置到目标位置插值
        }
    }

    /// <summary>
    /// 更新子弹和射击模式UI
    /// </summary>
    public void UpdateAmmoUI()
    {
        ammoTextUI.text = currentBullet + "/" + extraBullet;
        shootModeTextUI.text = shootModeName;
    }

    /// <summary>
    /// 换子弹(由动画事件调用）
    /// </summary>
    public void Reload()
    {
        if (extraBullet <= 0 || currentBullet >= bulletMag) return;

        int needBullet = bulletMag - currentBullet;
        if (extraBullet >= needBullet)
        {
            currentBullet = bulletMag;
            extraBullet -= needBullet;
        }
        else
        {
            currentBullet += extraBullet;
            extraBullet = 0;
        }

        onReloadFinished = true;//更新动画播放完毕标记位为true
        UpdateAmmoUI();//更新子弹UI
    }

    /// <summary>
    /// 进入瞄准时的行为，交由动画事件调用
    /// </summary>
    public void OnAimIn()
    {
        //播放音频
        audioSource.clip = aimSound;
        audioSource.Play();

        //调整视野：这里只设置目标值，平滑过渡由UpdateFieldOfView每帧完成
        if (isAiming) targetFieldOfView = aimingFieldOfView;
    }

    /// <summary>
    /// 退出瞄准时的行为，交由动画事件调用
    /// </summary>
    public void OnAimOut()
    {
        //恢复默认视野
        if (!isAiming) targetFieldOfView = normalFieldOfView;
    }

    /// <summary>
    /// 退出瞄准时恢复默认持枪位置的协程
    /// </summary>
    /// <returns></returns>
    public IEnumerator AimOutIEnumerator()
    {
        yield return new WaitUntil(() => animator.GetCurrentAnimatorStateInfo(0).shortNameHash == aimOutHash);
        transform.localPosition = defaultPosition;//切换武器持枪位置
    }
}
