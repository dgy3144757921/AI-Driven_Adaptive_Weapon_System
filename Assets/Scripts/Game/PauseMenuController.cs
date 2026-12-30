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

    [SerializeField] private Button restartPracticeButton;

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

    private void Awake()
    {
        Instance = this;
        isPaused = false;
        suppressInputUntilFrame = -1;
        RoundKind kind = RoundManager.KindForScene(gameObject.scene.name);

        // 正式开始一个新回合：触发 RoundStarted 事件
        RoundManager.StartRoundForScene(gameObject.scene.name);
        Debug.Log($"[Round] 第 {RoundManager.CurrentRoundNumber} 回合开始：{RoundManager.CurrentSceneName}（{RoundManager.CurrentRoundKind}）");

        BindButtonHandlers(kind);//按钮绑定回调事件
        UpdateRoundInfo();//更新回合信息
        var stats = PracticeStats.TakeCompleted();//取得练习信息
        if (gameObject.scene.name == RoundManager.ActualCombatSceneName && stats != null)//进入正式战斗时按练习信息推荐武器
            RecommendWeapon(stats);
        RestoreTimeAndAudio();//恢复全局时间流速和音频状态
        ApplyCursorLocked(true);//隐藏光标
        menuRoot.SetActive(false);//隐藏菜单列表
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))//监听esc输入
        {
            if (isPaused)
            {
                ResumeGame(); // 已暂停 → 按 Esc 继续游戏
            }
            else
            {
                PauseGame(); // 正常游戏 → 按 Esc 打开预制菜单并冻结玩法输入
            }
        }
    }

    private void OnDestroy()
    {
        RestoreTimeAndAudio();//恢复全局时间流速和音频状态
    }

    /// <summary>
    /// 把按钮点击事件绑定到本脚本的回调方法
    /// </summary>
    private void BindButtonHandlers(RoundKind kind)
    {
        resumeButton.onClick.AddListener(OnResumeClicked);
        restartButton.onClick.AddListener(OnRestartGameClicked);
        exitButton.onClick.AddListener(OnExitGameClicked);
        if (gameObject.scene.name == RoundManager.ActualCombatSceneName)
        {
            restartPracticeButton.onClick.AddListener(OnRestartPracticeClicked);
        }
        if (kind == RoundKind.ShootingPractice)//靶场练习时才绑定结束练习按钮监听
        {
            endPracticeButton.onClick.AddListener(OnEndPracticeClicked);
        }
    }

    /// <summary>
    /// 刷新回合信息文本
    /// </summary>
    private void UpdateRoundInfo()
    {
        string phaseName = RoundManager.CurrentRoundKind == RoundKind.ShootingPractice ? "靶场练习" : "正式战斗";
        roundInfoText.text = $"第 {RoundManager.CurrentRoundNumber} 回合  ·  {phaseName}";
    }

    /// <summary>
    /// 暂停游戏并显示菜单
    /// </summary>
    private void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f; //冻结游戏时间
        AudioListener.pause = true; //暂停音频接收
        ApplyCursorLocked(false); // 解锁并显示光标
        menuRoot.SetActive(true); // 显示菜单

        Debug.Log($"[PauseMenu] 已暂停：第 {RoundManager.CurrentRoundNumber} 回合（{RoundManager.CurrentSceneName}），timeScale={Time.timeScale}");
    }

    /// <summary>
    /// 恢复游戏：由再次按 Esc 或点击“继续游戏”进入。
    /// 先设置输入屏蔽帧，再清除暂停标志，保证本帧剩余时间即使玩家/武器/镜头脚本晚于本脚本执行，也仍看到 GameplayInputBlocked=true，
    /// 不会把点击按钮的左键或恢复用的按键当成开火/瞄准。下一帧所有 Input.GetMouseButtonDown/GetKeyDown 已恢复为 false，玩法正常继续。
    /// </summary>
    private void ResumeGame()
    {
        suppressInputUntilFrame = Time.frameCount + 1;//设置输入屏蔽帧
        isPaused = false;
        RestoreTimeAndAudio();//恢复全局时间流速和音频状态
        ApplyCursorLocked(true);//隐藏光标
        menuRoot.SetActive(false);//隐藏菜单
        Debug.Log($"[PauseMenu] 继续游戏：第 {RoundManager.CurrentRoundNumber} 回合（{RoundManager.CurrentSceneName}），timeScale={Time.timeScale}");
    }

    #region 武器推荐
    /// <summary>当前正式回合匹配到的武器名称；未匹配时为空，匹配成功后据此自动装备</summary>
    public string RecommendedWeapon { get; private set; }

    /// <summary>异步读取数据库候选并保留最高分，同分沿用查询返回的名称顺序，选出后自动装备</summary>
    private async void RecommendWeapon(PracticeStats stats)
    {
        if (stats.ShotsFired == 0)
        {
            roundInfoText.text += "\n未推荐：本轮练习未开火";
            return;
        }
        try
        {
            var candidates = await WeaponCandidate.LoadAsync();
            if (!this) return; // 若等待数据库期间已经离开当前场景，取消操作
            float bestScore = -1f;
            foreach (var gun in candidates)//遍历所有武器并逐把评分，保留最高分
            {
                float score = WeaponScorer.Score(stats, gun, candidates);
                if (score <= bestScore) continue;
                bestScore = score;
                RecommendedWeapon = gun.Name;
            }
            string result = RecommendedWeapon == null ? "未推荐：武器配置表为空" : $"推荐：{RecommendedWeapon}（匹配分 {bestScore:F1}）";
            if (RecommendedWeapon != null)//有推荐结果时自动装备对应武器，缺少预制体则保持原武器
                result += WeaponLoadout.Equip(RecommendedWeapon) ? $"已自动装备" : "未装备";
            roundInfoText.text += "\n" + result;
            Debug.Log("[武器推荐] " + result);
        }
        catch (System.Exception e)
        {
            if (!this) return;
            roundInfoText.text += "\n未推荐：无法读取武器配置";
            Debug.LogWarning($"[武器推荐] 读取或解析配置失败（{e.GetType().Name}），请检查数据库连接与表结构。");
        }
    }

    #endregion

    #region 按钮点击的回调函数
    /// <summary>“继续游戏”按钮回调</summary>
    private void OnResumeClicked()
    {
        ResumeGame();
    }

    /// <summary>
    /// “结束练习”按钮回调
    /// </summary>
    private void OnEndPracticeClicked()
    {
        RoundInfo ended = RoundManager.Current;//保存旧回合快照 
        RoundManager.EndCurrentRound(RoundEndReason.CompletedPractice);//结束当前回合
        Debug.Log($"[Round] 第 {ended.RoundNumber} 回合结束：完成射击练习（{ended.SceneName}）。即将进入 {RoundManager.ActualCombatSceneName} 开始新回合。");

        PrepareForSceneTransition(); //清理标记、恢复时间音频
        SceneManager.LoadScene(RoundManager.ActualCombatSceneName, LoadSceneMode.Single);//加载场景
    }

    /// <summary>
    /// “重新游戏”按钮回调
    /// </summary>
    private void OnRestartGameClicked()
    {
        RoundInfo ended = RoundManager.Current;//保存旧回合快照 
        string sceneToReload = ended.SceneName;//待加载的场景名称
        RoundManager.EndCurrentRound(RoundEndReason.Restarted);//结束当前回合
        Debug.Log($"[Round] 第 {ended.RoundNumber} 回合结束：重新游戏（{ended.Kind}）。即将重新载入 {sceneToReload} 开始新回合。");

        PrepareForSceneTransition();//清理标记、恢复时间音频
        SceneManager.LoadScene(sceneToReload, LoadSceneMode.Single);//重载当前场景
    }

    /// <summary>
    /// “重新练习”按钮回调
    /// </summary>
    private void OnRestartPracticeClicked()
    {
        RoundInfo ended = RoundManager.Current;//保存旧回合快照 
        RoundManager.EndCurrentRound(RoundEndReason.RestartPractice);//结束当前回合
        Debug.Log($"[Round] 第 {ended.RoundNumber} 回合结束：重新练习（{ended.Kind}）。即将回到靶场 {RoundManager.PracticeSceneName} 开始新回合。");

        PrepareForSceneTransition();//清理标记、恢复时间音频
        SceneManager.LoadScene(RoundManager.PracticeSceneName, LoadSceneMode.Single);//加载靶场场景
    }

    /// <summary>
    /// “退出游戏”按钮回调
    /// </summary>
    private void OnExitGameClicked()
    {
        RoundInfo ended = RoundManager.Current;//保存旧回合快照 
        RoundManager.EndCurrentRound(RoundEndReason.ExitedApplication);//结束当前回合
        Debug.Log($"[Round] 第 {ended.RoundNumber} 回合结束：退出游戏。");

        PrepareForSceneTransition();//清理标记、恢复时间音频
        ApplyCursorLocked(false);// 解锁并显示光标
        
        //退出运行
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    #endregion

    #region 通用状态工具
    /// <summary>
    /// 统一清理标记、恢复时间音频
    /// </summary>
    private void PrepareForSceneTransition()
    {
        isPaused = false;
        suppressInputUntilFrame = -1;
        RestoreTimeAndAudio();
    }

    /// <summary>恢复正常的游戏时间流速与音频播放状态</summary>
    private static void RestoreTimeAndAudio()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    /// <summary>
    /// 切换鼠标状态
    /// </summary>
    private static void ApplyCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
    #endregion
}
