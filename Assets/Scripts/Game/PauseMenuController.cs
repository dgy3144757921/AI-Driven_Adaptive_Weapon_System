using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 暂停菜单行为控制器
/// </summary>
[DisallowMultipleComponent] 
[DefaultExecutionOrder(-20000)] // 比默认脚本更早执行 Update：先切换暂停状态，玩家/武器/镜头随后读到最新状态并跳过输入
public sealed class PauseMenuController : MonoBehaviour
{
    /// <summary>
    /// 当前场景中存活的暂停控制器，切场景时旧实例随旧场景销毁，新场景会创建新实例
    /// 玩家、武器、镜头脚本只通过静态属性 GameplayInputBlocked 间接判断是否需要停止响应输入
    /// </summary>
    public static PauseMenuController Instance { get; private set; }

    
    /// <summary> PauseMenuCanvas </summary>
    [Header("UI 引用")]
    [SerializeField] private GameObject menuRoot;

    /// <summary> 回合信息文本 </summary>
    [SerializeField] private Text roundInfoText;

    /// <summary> 继续游戏按钮 </summary>
    [SerializeField] private Button resumeButton;

    /// <summary>结束练习按钮</summary>
    [SerializeField] private Button endPracticeButton;

    /// <summary> 重新游戏按钮</summary>
    [SerializeField] private Button restartButton;

    /// <summary> 退出游戏按钮</summary>
    [SerializeField] private Button exitButton;

    #region 暂停状态
    // 是否处在暂停状态
    private bool isPaused;

    // 恢复后的输入屏蔽截止帧号，让本帧玩家/武器/镜头仍保持不响应，下一帧自然恢复正常
    private int suppressInputUntilFrame = -1;

    /// <summary>菜单当前是否处于暂停状态</summary>
    public bool IsPaused => isPaused;

    /// <summary>
    /// 输入门禁（为true时不响应玩法输入）
    /// </summary>
    public static bool GameplayInputBlocked
    {
        get
        {
            return Instance.isPaused || Time.frameCount <= Instance.suppressInputUntilFrame;
        }
    }
    #endregion

    #region Unity 生命周期
    private void Awake()
    {
        Instance = this;
        isPaused = false;
        suppressInputUntilFrame = -1;
        RoundKind kind = RoundManager.KindForScene(gameObject.scene.name);

        // 正式开始一个新回合：触发 RoundStarted 事件
        RoundManager.StartRoundForScene(gameObject.scene.name);
        Debug.Log($"[Round] 第 {RoundManager.CurrentRoundNumber} 回合开始：{RoundManager.CurrentSceneName}（{RoundManager.CurrentRoundKind}）");

        BindButtonHandlers(kind);
        UpdateRoundInfo();

        // 无论编辑器里上一轮是否停在暂停状态，进入新回合都要保证时间、音频、光标是正常游戏状态。
        RestoreTimeAndAudio();
        ApplyCursorLocked(true);
        HideMenu();
    }

    /// <summary>隐藏整个暂停 Canvas，但保留根物体上的本脚本继续执行 Update 和监听点击/按键。</summary>
    private void HideMenu()
    {
        menuRoot.SetActive(false);
    }

    /// <summary>
    /// 每帧检测 Esc。Time.timeScale=0 时 Update 仍会执行，所以暂停中也能用同一个按键恢复。
    /// </summary>
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
            {
                ResumeGame(); // 已暂停 → 按 Esc 继续游戏。
            }
            else
            {
                PauseGame(); // 正常游戏 → 按 Esc 打开预制菜单并冻结玩法。
            }
        }
    }

    /// <summary>
    /// 场景切换或退出时旧 Prefab 实例被销毁，恢复全局时间流速和音频状态。
    /// </summary>
    private void OnDestroy()
    {
        RestoreTimeAndAudio();
    }
    #endregion

    #region 初始化辅助：绑定点击、刷新文字
    /// <summary>
    /// 把按钮点击事件绑定到本脚本的回调方法。
    /// “继续/重新/退出”两个菜单都有；“结束练习”只在靶场练习回合绑定。
    /// </summary>
    private void BindButtonHandlers(RoundKind kind)
    {
        resumeButton.onClick.AddListener(OnResumeClicked);
        restartButton.onClick.AddListener(OnRestartGameClicked);
        exitButton.onClick.AddListener(OnExitGameClicked);
        if (kind == RoundKind.ShootingPractice)
        {
            endPracticeButton.onClick.AddListener(OnEndPracticeClicked);
        }
    }

    /// <summary>
    /// 把回合信息文本刷新成“第 N 回合 · 靶场练习/新武器测试”。
    /// </summary>
    private void UpdateRoundInfo()
    {
        string phaseName = RoundManager.CurrentRoundKind == RoundKind.ShootingPractice ? "靶场练习" : "新武器测试";
        roundInfoText.text = $"第 {RoundManager.CurrentRoundNumber} 回合  ·  {phaseName}";
    }
    #endregion

    #region 暂停与恢复
    /// <summary>
    /// 暂停游戏并显示已经搭好的菜单。
    /// Time.timeScale=0 会冻结基于缩放时间的物理、动画和协程等待，但各脚本的 Update 仍会执行，
    /// 所以玩家、武器、镜头还依赖 GameplayInputBlocked 主动跳过输入处理；
    /// AudioListener.pause=true 让声音也停下，鼠标则解锁并显示，便于点击 Canvas 上的按钮。
    /// </summary>
    private void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        ApplyCursorLocked(false); // 解锁并显示鼠标，让 EventSystem 可以点击 UI 按钮。
        menuRoot.SetActive(true); // 显示预制 Canvas（Overlay 叠加在游戏画面之上）。

        // 把 EventSystem 的当前选中项设为“继续游戏”，这样键盘回车/手柄也能直接确认第一项，并显示高亮。
        SelectDefaultButton();
        Debug.Log($"[PauseMenu] 已暂停：第 {RoundManager.CurrentRoundNumber} 回合（{RoundManager.CurrentSceneName}），timeScale={Time.timeScale}");
    }

    /// <summary>
    /// 恢复游戏：由再次按 Esc 或点击“继续游戏”进入。
    /// 先设置输入屏蔽帧，再清除暂停标志，保证本帧剩余时间即使玩家/武器/镜头脚本晚于本脚本执行，也仍看到 GameplayInputBlocked=true，
    /// 不会把点击按钮的左键或恢复用的按键当成开火/瞄准。下一帧所有 Input.GetMouseButtonDown/GetKeyDown 已恢复为 false，玩法正常继续。
    /// </summary>
    private void ResumeGame()
    {
        suppressInputUntilFrame = Time.frameCount + 1;
        isPaused = false;
        RestoreTimeAndAudio();
        ApplyCursorLocked(true);
        menuRoot.SetActive(false);
        Debug.Log($"[PauseMenu] 继续游戏：第 {RoundManager.CurrentRoundNumber} 回合（{RoundManager.CurrentSceneName}），timeScale={Time.timeScale}");
    }
    #endregion

    #region 按钮点击回调
    /// <summary>“继续游戏”按钮的适配方法：只负责调用 ResumeGame()，便于 Button.onClick 直接绑定。</summary>
    private void OnResumeClicked()
    {
        ResumeGame();
    }

    /// <summary>
    /// “结束练习”按钮回调：只绑定在练习回合的菜单上，按钮只在暂停时显示。
    /// 顺序：保存旧回合快照 → RoundManager 标记正常完成并触发 RoundEnded → 恢复时间/音频 → 加载 NewWeaponTest（Single 模式替换当前场景）。
    /// 新场景加载后，里面预制的 PauseMenu_WeaponTest 实例会执行 Awake，自动开启下一个回合号；当前脚本随旧场景销毁。
    /// </summary>
    private void OnEndPracticeClicked()
    {
        // 必须先保存 ended：EndCurrentRound 会把 RoundManager.Current 清空，之后日志还需要读取旧回合号。
        RoundInfo ended = RoundManager.Current;
        RoundManager.EndCurrentRound(RoundEndReason.CompletedPractice);
        Debug.Log($"[Round] 第 {ended.RoundNumber} 回合结束：完成射击练习（{ended.SceneName}）。即将进入 {RoundManager.WeaponTestSceneName} 开始新回合。");

        PrepareForSceneTransition();
        SceneManager.LoadScene(RoundManager.WeaponTestSceneName, LoadSceneMode.Single);
    }

    /// <summary>
    /// “重新游戏”按钮回调：重新载入当前所在场景，并把它视作一个全新的回合（回合号继续自增）。
    /// 在 ShootingRange 使用会重开练习；在 NewWeaponTest 使用只会重开当前的武器测试，不会自动返回靶场。
    /// 必须先保存 sceneToReload，因为 EndCurrentRound 之后 RoundManager.Current 已为空。
    /// </summary>
    private void OnRestartGameClicked()
    {
        RoundInfo ended = RoundManager.Current;
        string sceneToReload = ended.SceneName;
        RoundManager.EndCurrentRound(RoundEndReason.Restarted);
        Debug.Log($"[Round] 第 {ended.RoundNumber} 回合结束：重新游戏（{ended.Kind}）。即将重新载入 {sceneToReload} 开始新回合。");

        PrepareForSceneTransition();
        // 重载同一场景：旧整个场景被销毁，之前所有弹药、位置、目标状态归零；新场景的 PauseMenuController.Awake 再开启新回合。
        SceneManager.LoadScene(sceneToReload, LoadSceneMode.Single);
    }

    /// <summary>
    /// “退出游戏”按钮回调：先把当前回合以 ExitedApplication 结束，再恢复时间/音频和鼠标显示，最后退出。
    /// 编辑器里 Application.Quit 不会停止 Play，所以用预编译指令在编辑器分支调用 EditorApplication.isPlaying=false；正式构建则走 Application.Quit()。
    /// </summary>
    private void OnExitGameClicked()
    {
        RoundInfo ended = RoundManager.Current;
        RoundManager.EndCurrentRound(RoundEndReason.ExitedApplication);
        Debug.Log($"[Round] 第 {ended.RoundNumber} 回合结束：退出游戏。");

        isPaused = false;
        RestoreTimeAndAudio();
        // 退出后把鼠标还给操作系统/编辑器；启动游戏时 CameraController.Start 会重新锁定，新的 PauseMenuController.Awake 也会锁定。
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    #endregion

    #region 通用状态工具
    /// <summary>
    /// 真正调用 SceneManager.LoadScene 之前的统一清理：
    /// 1. 清掉暂停标志并立即恢复 Time.timeScale 和 AudioListener.pause。因为 timeScale 是全局静态状态，不会因为切场景自动恢复；
    /// 2. 清空输入屏蔽帧，新场景第一帧就可以正常操作。
    /// 菜单本体无需手动隐藏：Single 加载后旧场景连同 Canvas 一起销毁，新场景从自己预制的菜单重新开始。
    /// </summary>
    private void PrepareForSceneTransition()
    {
        isPaused = false;
        suppressInputUntilFrame = -1;
        RestoreTimeAndAudio();
    }

    /// <summary>恢复正常的游戏时间流速与音频播放状态。进入新回合、继续游戏、切场景、退出和销毁时都会用到。</summary>
    private static void RestoreTimeAndAudio()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    /// <summary>
    /// 切换鼠标状态。游戏进行中锁定并隐藏（鼠标移动用于转动视角）；暂停时解锁并显示（用于点击菜单按钮）。
    /// 注意 Cursor.visible 与 locked 相反。
    /// </summary>
    private static void ApplyCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    /// <summary>
    /// 暂停后默认选中“继续游戏”。场景里已有 EventSystem，因此 UGUI 的 Button 可以接收鼠标点击；
    /// 先清空再设置是为了确保每次打开菜单都重新触发选中，而不是停留在上次点击的“重新游戏”等按钮上。
    /// </summary>
    private void SelectDefaultButton()
    {
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }
    #endregion
}
