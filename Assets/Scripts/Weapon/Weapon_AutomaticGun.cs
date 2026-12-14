using UnityEngine;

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

    [Header("武器部件位置")]
    [Tooltip("射击位置")] public Transform shootPoint;
    [Tooltip("子弹特效位置")] public Transform bulletVFXPoint;
    [Tooltip("子弹抛壳位置")] public Transform casingBulletSpawnPoint;

    [Header("枪械属性")]
    [Tooltip("射程")] public float range = 300f;
    [Tooltip("射击间隔")] public float fireRate = 0.2f;
    [Tooltip("原始射速")] public float originRate;
    [Tooltip("射击偏移")] public float SpreadFactor; 
    [Tooltip("子弹发射的力")] public float bulletForce;

    [Header("射击检测")]
    [Tooltip("准星射线检测的层，需排除Player层")] public LayerMask aimMask;

    public WeaponState state;//状态枚举
    public bool FireRequested { get; set; }//缓存的轻点开火请求，由FireState消耗

    //状态机
    public StateMachine<Weapon_AutomaticGun> StateMachine {  get; private set; }
    public FireState FireState { get; private set; }
    public WeaponIdleState IdleState { get; private set; }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (aimMask.value == 0) aimMask = ~(1 << LayerMask.NameToLayer("Player"));
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StateMachine = new StateMachine<Weapon_AutomaticGun>(this);
        FireState = new FireState(this);
        IdleState = new WeaponIdleState(this);

        StateMachine.ChangeState(IdleState);//设置默认状态为Idle
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))//换弹优先级最高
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
    }
}
