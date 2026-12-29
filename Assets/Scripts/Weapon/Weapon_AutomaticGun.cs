using JetBrains.Annotations;
using Newtonsoft.Json.Linq;
using System;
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
    [NonSerialized][Tooltip("枪械默认位置")] public Vector3 defaultPosition;
    [Tooltip("枪械瞄准位置")] public Vector3 aimingPosition = new Vector3(0, -0.1f , 0);

    [Header("音频")]
    [Tooltip("开火音效")] public AudioClip shootSound; 
    [Tooltip("带消音器开火音效")] public AudioClip silencerShootSound; 
    [Tooltip("换弹音效")] public AudioClip reloadSoundAmmotLeft;  
    [Tooltip("空仓换弹音效")] public AudioClip reloadSoundOutOfAmmo; 
    [Tooltip("瞄准音效")] public AudioClip aimSound;

    [Header("特效")]
    [Tooltip("枪口火光")] public Light muzzleflashLight;
    [Tooltip("火焰粒子特效")] public ParticleSystem muzzlePartic;
    [Tooltip("火星粒子特效")] public ParticleSystem sparkPartic;
    public float lightDuration = 0.02f;//灯光持续时间
    //火光散布区间
    private int minSparkEmission = 1;
    private int maxSparkEmission = 7;

    [Header("子弹")]
    [Tooltip("子弹预制体")] public GameObject bulletPrefab;
    [Tooltip("子弹壳预制体")] public GameObject casingPrefab;
    [Tooltip("子弹对象池")] public ObjectPool bulletPool;
    [Tooltip("子弹壳对象池")] public ObjectPool casingPool;

    //动画状态ID:把动画状态名字字符串转为哈希值，避免每次调用时重复传字符串增加开销
    [NonSerialized][Tooltip("切枪动画")] public int takeOutHash;
    [NonSerialized][Tooltip("开火动画")] public int fireHash;
    [NonSerialized][Tooltip("换弹动画")] public int reloadAmmoLeftHash;
    [NonSerialized][Tooltip("空仓换弹动画")] public int reloadOutOfAmmoHash;
    [NonSerialized][Tooltip("检视动画")] public int inspectHash;
    [NonSerialized][Tooltip("检视动画Trigger值")] public int inspectTriggerHash;
    [NonSerialized][Tooltip("行走动画Bool值")] public int walkBoolHash;
    [NonSerialized][Tooltip("奔跑动画Bool值")] public int runBoolHash;
    [NonSerialized][Tooltip("进入瞄准动画")] public int aimInHash;
    [NonSerialized][Tooltip("退出瞄准动画")] public int aimOutHash;
    [NonSerialized][Tooltip("瞄准射击动画")] public int aimFireHash;
    [NonSerialized][Tooltip("瞄准Bool值")] public int aimBoolHash;

    [Header("键位设置")]
    [Tooltip("换弹")] public KeyCode reloadInput = KeyCode.R;
    [Tooltip("切换射击模式")] public KeyCode changeShootModeInput = KeyCode.B;
    [Tooltip("检视武器")] public KeyCode inspectInput = KeyCode.Y;

    [Header("枪械属性")]
    [Tooltip("武器类型")] public bool IS_AUTORIFLE;//是否是全自动武器
    [Tooltip("是否有消音器")] public bool HAS_SILENCER;
    [Tooltip("射程")] public float range = 300f;
    [Tooltip("射击间隔")] private float fireRate;
    [NonSerialized][Tooltip("下一次允许开火的时间（腰射与瞄准开火共用）")] public float nextFireTime;
    [Tooltip("初始射击间隔")] public float originRate = 0.12f;
    [Tooltip("半自动射击间隔")] public float semiRate = 0.2f;
    [Tooltip("瞄准时的射击误差")] public float aimingSpreadFactor = 3f; 
    [Tooltip("子弹发射的力")] public float bulletForce = 150f;
    [Tooltip("弹夹子弹上限")] public int bulletMag = 30;
    [NonSerialized][Tooltip("当前弹夹剩余子弹")] public int currentBullet;
    [Tooltip("备弹数量")] private int extraBullet;

    [Header("伤害")]
    [Tooltip("命中身体时扣除的生命值")] public int bodyDamage = 50;
    [Tooltip("命中头部时扣除的生命值")] public int headDamage = 100;

    [Header("瞄准视野")]
    [Tooltip("驱动主相机的Cinemachine虚拟相机")] public CinemachineCamera viewCamera;
    [Tooltip("默认视野大小")] public float normalFieldOfView = 60f;
    [Tooltip("瞄准时的视野大小")] public float aimingFieldOfView = 40f;
    [Tooltip("视野过渡的平滑时间")] public float fieldOfViewSmoothTime = 0.1f;
    private float targetFieldOfView;//当前视野过渡的目标值
    private float fieldOfViewVelocity;//SmoothDamp使用的速度缓存 

    [Header("射击检测")]
    [Tooltip("准星射线检测的Layer层")] public LayerMask aimMask;

    [Header("枪械状态")]
    [Tooltip("状态枚举")]public WeaponState state;
    [Tooltip("是否处于瞄准状态（右键切换）")] public bool isAiming;
    [Tooltip("射击模式")]public ShootMode shootMode;
    private CharacterController playerMovement; // 读取玩家实际位移产生的速度，不依赖移动按键或动画状态
    private bool nextShotStartsBurst = true; // 下一发是否计为新一轮连射的首发
    private string shootModeName;//射击模式对应中文名称
    public bool onReloadFinished = false;//判断换弹动画是否播放完毕的标记位
    
    //将检测开火输入设为只读属性，Update时，每帧都会重新Get一次ShootInput，实现每帧判断是否输入
    private bool ShootInput => shootMode == ShootMode.Auto ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);//根据当前射击模式读取开火输入：全自动按住连发，半自动按下单发

    [Header("准星")]
    [Tooltip("准星控制器")] public CrosshairController crosshair;

    [Header("后坐力")]
    [Tooltip("后坐力控制器（未绑定时自动获取同一物体上的组件）")] public RecoilController recoil;

    [Header("UI")]
    [Tooltip("子弹数量")] public TMP_Text ammoTextUI;
    [Tooltip("射击模式")] public TMP_Text shootModeTextUI;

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
        playerMovement = FindFirstObjectByType<PlayerController>().GetComponent<CharacterController>();

        //未在Inspector绑定时自动获取同一物体上的准星控制器
        if (crosshair == null) crosshair = GetComponent<CrosshairController>();

        //未在Inspector绑定时自动获取同一物体上的后坐力控制器
        if (recoil == null) recoil = GetComponent<RecoilController>();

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
        if (PauseMenuController.GameplayInputBlocked) return;//暂停时冻结武器输入，恢复游戏的点击不穿透成开火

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
            if (Input.GetMouseButtonDown(0))
            {
                FireRequested = true;//缓存这次点击，冷却中松开也不会丢失
                nextShotStartsBurst = true;//记录本次射击为本轮射击的首发子弹
            }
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

        crosshair.UpdateCross(state == WeaponState.Aim || state == WeaponState.AimFire);//准星扩散过渡
        UpdateFieldOfView();//平滑过渡虚拟相机视野
    }

    #region 开火相关
    /// <summary>
    /// 开火时的行为（由 fire / aim_fire 动画事件调用）
    /// </summary>
    public void OnFire()
    {
        if (PauseMenuController.GameplayInputBlocked) return;//暂停期间即使收到动画事件也不允许实际发射

        //播放音效
        audioSource.clip = HAS_SILENCER ? silencerShootSound : shootSound;
        audioSource.Play();

        //播放特效
        StartCoroutine(MuzzleFlashLightOn());//开启枪口火光协程
        muzzlePartic.Emit(1);//发射一个火焰粒子
        sparkPartic.Emit(UnityEngine.Random.Range(minSparkEmission, maxSparkEmission));//发射火星粒子

        //每次实际开火通知后坐力控制器，镜头视角与枪口按同一累计角度同步上抬
        if (recoil != null) recoil.OnShotFired();

        //射线检测
        bool aiming = state == WeaponState.AimFire;//开火时是否为瞄准开火状态
        Shoot(aiming, out RaycastHit hit, out Vector3 shootDirection);

        //子弹从枪口出发，瞄准准星射线上的命中点，避免枪口偏移导致弹着点固定偏离准星
        Vector3 spawnPos = shootPoint.position;//子弹生成点
        Vector3 targetPos = hit.collider != null ? hit.point : spawnPos + shootDirection * range;//射线命中点
        Vector3 bulletDirection = (targetPos - spawnPos).normalized;//计算从子弹生成点到射线命中点的子弹飞行方向

        //从对象池取出子弹并按照飞行方向施加力
        GameObject bullet = bulletPool.Get(spawnPos, Quaternion.LookRotation(bulletDirection));
        BulletPoolScript bulletScript = bullet.GetComponent<BulletPoolScript>();
        if (bulletScript != null) bulletScript.SetMaxTravelDistance(range);//把武器射程交给本次发射的子弹，超出射程后不再命中
        if (bulletScript != null) bulletScript.SetShooter(this);//记录发射本次弹丸的枪械，靶子命中时从该枪械读取伤害属性
        Rigidbody bulletRigidbody = bullet.GetComponent<Rigidbody>();
        bulletRigidbody.useGravity = false;//将子弹设为不受重力
        bulletRigidbody.linearDamping = 0f;//将子弹所受空气阻力设为零，避免干扰计算出的弹道
        bulletRigidbody.linearVelocity = bulletDirection * bulletForce;

        //开火统计 
        Vector3 velocity = playerMovement != null ? playerMovement.velocity : Vector3.zero;//开火时玩家的移动速度
        bool moving = velocity.sqrMagnitude > 0.0001f; // 三轴速度均参与判断；速度小于0.01 m/s 视为静止，忽略微小抖动
        PracticeStats.Current?.RecordShot(aiming, moving, fireRate, nextShotStartsBurst);//更新开火统计
        nextShotStartsBurst = false;//清空首发射击标记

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
    private void Shoot(bool aiming, out RaycastHit hit, out Vector3 shootDirection)
    {
        hit = default;
        Camera aimCamera = Camera.main;

        //腰射时在准星空隙范围内随机取一个屏幕点，让子弹落点始终落在准星范围内；瞄准时按武器属性固定偏移
        float spreadPixels = crosshair.GetCurrentSpreadPixels(aiming, aimingSpreadFactor);
        float angle = UnityEngine.Random.value * Mathf.PI * 2f;//Random.value取[0, 1)的随机数，乘2π，得到[0, 2π)的随机角度，也就是随机选一个方向
        float radius = Mathf.Sqrt(UnityEngine.Random.value) * spreadPixels;//UnityEngine.Random.value 取[0, 1) 的随机数，乘上spreadPixels决定离准星中心多远，开平方Sqrt是为了让随机点在圆内按面积均匀分布（半径越小的地方概率按面积比例缩小，落点不会全挤在中心）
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
    #endregion

    #region 子弹和射击模式相关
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

        nextShotStartsBurst = true;//设置首发射击标记为真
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
    #endregion

    #region 瞄准相关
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
    #endregion
}
