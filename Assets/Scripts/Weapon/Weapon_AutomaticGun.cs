using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum WeaponState
{
    Idle,
    Fire,
    Reload,
    Aim,
    AimShooting
}

public class Weapon_AutomaticGun : MonoBehaviour
{
    public Animator animator;
    public AudioSource audioSource;

    [Header("武器部件位置")]
    [Tooltip("射击位置")] public Transform shootPoint;
    [Tooltip("子弹特效位置")] public Transform bulletVFXPoint;
    [Tooltip("子弹抛壳位置")] public Transform casingBulletSpawnPoint;

    [Header("音频")]
    [Tooltip("开火音效")] public AudioClip shootSound; 
    [Tooltip("带消音器开火音效")] public AudioClip silencerShootSound; 
    [Tooltip("换弹音效")] public AudioClip reloadSoundAmmotLeft;  
    [Tooltip("空仓换弹音效")] public AudioClip reloadSoundOutOfAmmo; 
    [Tooltip("瞄准音效")] public AudioClip aimSound; 


    [Header("枪械属性")]
    [Tooltip("射程")] public float range = 300f;
    [Tooltip("射击间隔")] public float fireRate = 0.12f;
    [Tooltip("原始射速")] public float originRate;
    [Tooltip("射击偏移")] public float SpreadFactor; 
    [Tooltip("子弹发射的力")] public float bulletForce = 100f;
    [Tooltip("弹夹子弹上限")] public int bulletMag = 30;
    [Tooltip("当前弹夹剩余子弹")] public int currentBullet;
    [Tooltip("备弹数量")] public int extraBullet;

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

    [Header("射击检测")]
    [Tooltip("准星射线检测的Layer层")] public LayerMask aimMask;

    [Header("枪械状态")]
    public WeaponState state;//状态枚举

    [Header("UI")]
    [Tooltip("准星")]public Image[] crossQuarterImgs; 
    [Tooltip("当前准星扩散")] public float currentExpandedDegree; 
    [Tooltip("准星扩散过渡速度")] [SerializeField] private float crossExpandSmoothSpeed = 20f;
    [Tooltip("最大扩散")][SerializeField] private float maxCrossDegree = 60f; 
    [Tooltip("停止射击时的回缩速度（像素/秒）")] public float recoverSpeed = 200f;
    [Tooltip("换弹时的回缩速度（像素/秒）")] public float reloadRecoverSpeed = 220f;
    [Tooltip("子弹数量")] public TMP_Text ammoTextUI;
    [Tooltip("射击模式")] public TMP_Text shootModeTextUI;
    private Vector3[] crossBasePos;//准星初始位置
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

    private void Awake()
    {
        animator = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();

        if (aimMask.value == 0) aimMask = ~(1 << LayerMask.NameToLayer("Player"));

        currentBullet = bulletMag;
        extraBullet = bulletMag * 5;

        muzzleflashLight.enabled = false;

        crossBasePos = new Vector3[crossDirs.Length];
        for (int i = 0; i < crossDirs.Length; i++)
        {
            crossBasePos[i] = crossQuarterImgs[i].transform.localPosition;
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StateMachine = new StateMachine<Weapon_AutomaticGun>(this);
        FireState = new FireState(this);
        IdleState = new WeaponIdleState(this);
        ReloadState = new ReloadState(this);

        StateMachine.ChangeState(IdleState);//设置默认状态为Idle
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R) || currentBullet == 0)//换弹优先级最高
        {
            state = WeaponState.Reload;
        }
        else if (Input.GetMouseButton(0) || FireRequested)//射击
        {
            if (Input.GetMouseButtonDown(0)) FireRequested = true;//缓存这次点击，冷却中松开也不会丢失
            if (Input.GetMouseButton(1))//开镜射击
            {
                state = WeaponState.AimShooting;
            }
            else
            {
                state = WeaponState.Fire;//腰射
            }
        }
        else if (Input.GetMouseButton(1))//开镜
        {
            state = WeaponState.Aim;
        }
        else
        {
            state = WeaponState.Idle;
        }

        //更新状态机
        StateMachine.Update();
        UpdateCross();//准星扩散过渡
    }



    /// <summary>
    /// 开火：从屏幕中心发射带散布的射线做命中检测
    /// hit保存命中对象信息，hit.collider为null表示未命中
    /// </summary>
    public void Shoot(out RaycastHit hit , out Vector3 shootDirection)
    {
        hit = default;
        Camera aimCamera = Camera.main;

        Ray aimRay = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));//从屏幕中心发射准星射线

        //设置随机弹道（在相机空间内偏移，范围为正负SpreadFactor）
        Vector3 spreadOffset = aimCamera.transform.TransformDirection(new Vector3(
            Random.Range(-SpreadFactor, SpreadFactor),
            Random.Range(-SpreadFactor, SpreadFactor), 0f));
        shootDirection = (aimRay.direction + spreadOffset).normalized;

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
    /// 计算准星回缩
    /// </summary>
    /// <param name="speed">每秒回缩量</param>
    public void ShrinkCross(float speed)
    {
        currentExpandedDegree = Mathf.MoveTowards(currentExpandedDegree, 0f, speed * Time.deltaTime);//每秒按回缩量对扩散程度进行累减
    }

    /// <summary>
    /// 更新准星平滑扩散/回缩
    /// </summary>
    private void UpdateCross()
    {
        float displayDegree = currentExpandedDegree + movementSpread - crouchShrink;//准星实际变化 = 开火扩散 + 移动扩散 - 下蹲缩小

        float t = 1f - Mathf.Exp(-crossExpandSmoothSpeed * Time.deltaTime);//帧率无关的平滑系数
        for (int i = 0; i < crossDirs.Length; i++)
        {
            Vector3 targetPos = crossBasePos[i] + crossDirs[i] * displayDegree;//求出目标位置
            crossQuarterImgs[i].transform.localPosition =
                Vector3.Lerp(crossQuarterImgs[i].transform.localPosition, targetPos, t);//从当前位置到目标位置插值
        }
    }
}
