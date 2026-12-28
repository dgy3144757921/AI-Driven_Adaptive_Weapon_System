using UnityEngine;


/// <summary>
/// 水平移动状态
/// </summary>
public enum HorizontalState
{
    idle,
    walk,
    run,
    crouch,
}

/// <summary>
/// 竖直移动状态
/// </summary>
public enum VerticalState
{
    jump,
    fall,
    grounded
}

/// <summary>
/// 角色控制器
/// </summary>
public class PlayerController : MonoBehaviour
{
    private CharacterController characterController;
    private AudioSource footstepSource;//循环脚步音效
    private AudioSource sfxSource;//一次性音效（起跳、落地） 

    public Vector3 moveDirection;//移动方向
    public float gravity = -20f;//重力
    public float moveSpeed;//水平移动速度
    public float verticalVelocity;//垂直速度
    public float eps = 1e-6f; //浮点判断阈值
    private float jumpBufferTimer;//跳跃缓冲剩余时间
    private float coyoteTimer;//土狼时间剩余时间
    private float standHeight;//站立时的胶囊高度
    private Vector3 standCenter;//站立时的胶囊中心
    private float crouchAmount;//蹲姿进度：0 完全站立，1 完全下蹲

    //状态机
    public StateMachine<PlayerController> StateMachine {  get; private set; }
    public IdleState IdleState { get; private set; }
    public WalkState WalkState { get; private set; }
    public RunState RunState { get; private set; }
    public CrouchState CrouchState { get; private set; }
    public JumpState JumpState { get; private set; }
    public FallState FallState { get; private set; }

    [Header("玩家属性")]
    [Tooltip("行走速度")]public float walkSpeed = 4f;
    [Tooltip("奔跑速度")] public float runSpeed = 6f;
    [Tooltip("下蹲行走速度")] public float crouchSpeed = 2f;
    [Tooltip("下蹲时的胶囊高度（不小于 2 倍半径）")] public float crouchHeight = 1f;
    [Tooltip("下蹲/站起的过渡时间")] public float crouchTransitionTime = 0.15f;
    [Tooltip("跳跃高度")] public float jumpHeight = 2f;
    [Tooltip("跳跃缓冲时间")] public float jumpBufferTime = 0.2f;
    [Tooltip("土狼时间：走出平台边缘后仍可起跳的时间")] public float coyoteTime = 0.1f;

    [Header("键位设置")]
    [Tooltip("奔跑按键")] public KeyCode runInput = KeyCode.LeftShift;
    [Tooltip("跳跃按键")] public KeyCode jumpInput = KeyCode.Space;
    [Tooltip("下蹲按键")] public KeyCode crouchInput = KeyCode.LeftControl;

    [Header("玩家状态")]
    [Tooltip("水平移动状态")] public HorizontalState hState;
    // 竖直移动状态：由竖直速度符号推导
    public VerticalState vState
    {
        get
        {
            if (verticalVelocity > 0f) return VerticalState.jump;//竖直方向速度向上，跳跃状态
            return characterController.isGrounded ? VerticalState.grounded : VerticalState.fall;//竖直方向速度向下，isGrounded为在地上，否则为下落状态 
        }
    }

    /// <summary>
    /// 落地时按当前水平输入进入的贴地状态
    /// </summary>
    public StateBase<PlayerController> GroundedState
    {
        get
        {
            switch (hState)
            {
                case HorizontalState.walk: return WalkState;
                case HorizontalState.run: return RunState;
                case HorizontalState.crouch: return CrouchState;
                default: return IdleState;
            }
        }
    }

    /// <summary>
    /// 蹲姿进度：0 完全站立，1 完全下蹲，表现层用它同步视角
    /// </summary>
    public float CrouchAmount => crouchAmount;

    [Header("音效")]
    [Tooltip("行走音效")] public AudioClip walkSound;
    [Tooltip("奔跑音效")] public AudioClip runSound;
    [Tooltip("起跳音效")] public AudioClip jumpSound;
    [Tooltip("落地音效")] public AudioClip landSound;
    [Tooltip("最短滞空时间：在下落状态里的时间短于该值不播落地音效")] public float landSoundMinAirTime = 0.3f;

    [Header("准星控制")]
    [Tooltip("玩家持有的武器")] public Weapon_AutomaticGun weapon;
    [Tooltip("行走时增加的扩散")] public float walkSpread = 10f;
    [Tooltip("奔跑时增加的扩散")] public float runSpread = 20f;
    [Tooltip("空中时增加的扩散")] public float airSpread = 30f;
    [Tooltip("完全下蹲时准星缩小量")] public float crouchShrinkAmount = 20f;

    /// <summary>当前移动/空中状态带来的准星扩散偏移</summary>
    public float MovementSpread { get; private set; }

    /// <summary>由玩家状态设置当前状态的移动扩散偏移</summary>
    public void SetMovementSpread(float value)
    {
        MovementSpread = value;
    }

    private void Awake()
    {
        gameObject.layer = LayerMask.NameToLayer("Player");//归到Player层，准星射线可通过层遮罩忽略玩家自身
        characterController = GetComponent<CharacterController>();

        //脚步音效打开Loop
        footstepSource = GetComponent<AudioSource>();
        footstepSource.playOnAwake = false;
        footstepSource.loop = true;

        //一次性音效(起跳、落地)
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.volume = 1f;

        //记录站立时的胶囊参数，下蹲时在此基础上修改
        standHeight = characterController.height;
        standCenter = characterController.center;
        crouchHeight = Mathf.Clamp(crouchHeight, characterController.radius * 2f, standHeight);
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StateMachine = new StateMachine<PlayerController>(this);
        IdleState = new IdleState(this);
        WalkState = new WalkState(this);
        RunState = new RunState(this);
        CrouchState = new CrouchState(this);
        JumpState = new JumpState(this);
        FallState = new FallState(this);

        StateMachine.ChangeState(IdleState);//设置默认状态为Idle
    }

    // Update is called once per frame
    void Update()
    {
        if (PauseMenuController.GameplayInputBlocked) return;//暂停时冻结玩家输入，恢复游戏的点击不穿透到玩法

        //获取相机视角的正方向和右向
        Vector3 forward = Camera.main.transform.forward;
        Vector3 right = Camera.main.transform.right;

        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();
       
        //获取输入
        float v = Input.GetAxisRaw("Vertical");
        float h = Input.GetAxisRaw("Horizontal");
        moveDirection = forward * v + right * h;
        moveDirection.Normalize();

        //判断水平状态
        if (Input.GetKey(crouchInput)) //下蹲优先级最高
        {
            hState = HorizontalState.crouch;
        }
        else if (moveDirection.sqrMagnitude > eps) //有移动输入
        {
            if (Input.GetKey(runInput)) //奔跑
            {
                hState = HorizontalState.run;
            }
            else //行走
            {
                hState = HorizontalState.walk;
            }
        }
        else //待机
        {
            hState = HorizontalState.idle;
        }

        //下蹲：胶囊高度按蹲姿进度平滑过渡，站起来前先确认头顶有空间
        UpdateCrouch();

        //跳跃缓冲：按下后开始倒计时，倒计时内只要落地就起跳
        if (Input.GetKeyDown(jumpInput))
        {
            jumpBufferTimer = jumpBufferTime;
        }
        else if (jumpBufferTimer > eps)
        {
            jumpBufferTimer -= Time.deltaTime;
        }

        //地面状态共有逻辑
        if(vState == VerticalState.grounded)
        {
            verticalVelocity = - 2f;
            coyoteTimer = coyoteTime;//贴着地，持续刷新土狼时间
        }
        else if (coyoteTimer > eps)
        {
            coyoteTimer -= Time.deltaTime;//离地后开始倒计时
        }

        StateMachine.Update();//更新状态机

        //起跳：贴着地，或者刚离开平台边缘还在土狼时间内
        if (jumpBufferTimer > eps && coyoteTimer > eps)
        {
            StateMachine.ChangeState(JumpState);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
        }

        //移动
        Moving(moveDirection , moveSpeed);

        //把玩家状态对准星的修正量推给武器
        if (weapon != null && weapon.crosshair != null)
        {
            weapon.crosshair.SetMovementSpread(MovementSpread);//根据移动状态设置准星偏移
            weapon.crosshair.SetCrouchShrink(crouchShrinkAmount * crouchAmount);//根据蹲姿进度设置准星偏移
        }
    }

    /// <summary>
    /// 蹲姿进度向目标靠拢，并同步胶囊高度
    /// </summary>
    private void UpdateCrouch()
    {
        //贴地且按着蹲键才算要蹲；腾空时一律站起，起跳瞬间开始松开蹲姿
        bool wantCrouch = hState == HorizontalState.crouch && vState == VerticalState.grounded;

        //想站起但头顶空间不够，继续保持下蹲
        if (!wantCrouch && crouchAmount > 0f && !CanStandUp()) wantCrouch = true;
        //匀速逼近目标高度
        float amount = Mathf.MoveTowards(crouchAmount, wantCrouch ? 1f : 0f,
                                         Time.deltaTime / Mathf.Max(0.01f, crouchTransitionTime));
        if (amount == crouchAmount) return;//抵达目标高度，退出

        crouchAmount = amount;//更新当前进度
        ApplyCrouch(amount);//将下蹲进度实际应用到设置高度
    }

    /// <summary>
    /// 按蹲姿进度设置胶囊高度，脚底位置保持不变
    /// </summary>
    private void ApplyCrouch(float amount)
    {
        float height = Mathf.Lerp(standHeight, crouchHeight, amount);//按进度插值
        Vector3 center = standCenter;
        center.y = standCenter.y - (standHeight - height) * 0.5f;//高度差补齐中心点位移

        characterController.height = height;
        characterController.center = center;
    }

    /// <summary>
    /// 头顶是否够站起来的空间
    /// </summary>
    public bool CanStandUp()
    {
        float radius = characterController.radius * 0.95f;//判定半径略小于胶囊半径，避免胶囊侧面碰到紧贴身体的墙误判为头顶碰撞
        Vector3 feet = transform.TransformPoint(standCenter) - transform.up * (standHeight * 0.5f);//计算脚底世界坐标

        //构造检测胶囊，只覆盖从蹲姿顶端到站姿顶端
        Vector3 p0 = feet + Vector3.up * (crouchHeight + radius);//胶囊下球心
        Vector3 p1 = feet + Vector3.up * (standHeight - radius);//胶囊上球心
        if (p1.y < p0.y) p1 = p0;//蹲站高度差不足一个胶囊直径时退化成球

        Collider[] hits = Physics.OverlapCapsule(p0, p1, radius, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider hit in hits)
        {
            if (hit.transform.IsChildOf(transform)) continue;//忽略自己身上的碰撞体
            return false;
        }
        return true;
    }

    /// <summary>
    /// 角色移动
    /// </summary>
    /// <param name="direction">归一化方向</param>
    /// <param name="speed">移动速度</param>
    public void Moving(Vector3 direction,float speed)
    {
        //将垂直位移和水平位移合并到一次Move中
        Vector3 motion = direction * speed * Time.deltaTime + Vector3.up * verticalVelocity * Time.deltaTime;
        characterController.Move(motion);

        //跳跃时碰头，竖直速度清零
        if (verticalVelocity > 0f && (characterController.collisionFlags & CollisionFlags.Above) != 0)//位与：判断collisionFlags是否包含CollisionFlags.Above即是否包含头顶碰撞
        {
            verticalVelocity = 0f;
        }
    }

    /// <summary>
    /// 设置人物移动音效
    /// </summary>
    /// <param name="clip">要设置的音频</param>
    /// <param name="doPlay">播放/暂停</param>
    /// <param name="pitch">播放倍率</param>
    public void SetPlayerFootSound(AudioClip clip , bool doPlay , float pitch)
    {
        //暂停音频
        if (!doPlay)
        {
            if (footstepSource.isPlaying) footstepSource.Pause();
            return;
        }

        if (clip == null) return;

        footstepSource.pitch = pitch;
        if (footstepSource.clip != clip) footstepSource.clip = clip;//换素材重置播放进度

        //播放音频
        if (!footstepSource.isPlaying) footstepSource.Play();
    }

    /// <summary>
    /// 播放一次性音效（起跳、落地）
    /// </summary>
    /// <param name="clip">要播放的音频</param>
    /// <param name="pitch">播放倍率</param>
    /// <param name="volume">音量</param>
    public void PlayPlayersfxSound(AudioClip clip , float pitch = 1f , float volume = 1f)
    {
        if (clip == null) return;

        //使用PlayOneShot在独立音源上叠加播放，不打断脚步循环
        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(clip , volume);
    }
}
