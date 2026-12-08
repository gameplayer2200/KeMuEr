using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>考试难度。普通模式放宽规则；挑战模式照搬真实科目二。</summary>
public enum Km2Difficulty
{
    Normal = 0,
    Challenge = 1
}

/// <summary>科目二的一项考试科目。</summary>
[System.Serializable]
public class Km2Stage
{
    [Tooltip("1=倒车入库 2=侧方停车 3=坡道定点停车和起步 4=直角转弯 5=曲线行驶")]
    public int number = 1;

    [Tooltip("科目名（HUD 显示用）")]
    public string title = "倒车入库";

    [Tooltip("这个科目的引导路点（按顺序开过去）。到达最后一个点表示本科目结束。")]
    public Transform[] points = new Transform[0];

    [Tooltip("到达判定半径（米）")]
    public float radius = 5f;

    [Tooltip("最后一个点是否要求停稳（速度 < stopSpeed）。")]
    public bool requireStopAtEnd;

    [TextArea]
    public string instruction = "";

    [Header("库位判定")]
    [Tooltip("哪一段航点用库位判定。-1 = 不用（纯到达判定）。\n" +
             "填 2 表示走到 points[2] 时，不是「靠近」就算过，而是必须停进库才算过。\n" +
             "侧方停车 / 倒车入库都填 2。")]
    public int bayPointIndex = -1;

    [Tooltip("库位中心锚点。留空则用 points[bayPointIndex] 的位置。")]
    public Transform bayCenter;

    [Tooltip("库位尺寸：(横向宽度, 纵向长度)，单位米。bayYawDeg 为 0 时 x 是横宽、y 是纵深。")]
    public Vector2 baySize = new Vector2(2.62f, 6.4f);

    [Tooltip("库位朝向（度）。0 = 库长沿世界 Z 轴；90 = 库长沿世界 X 轴。")]
    public float bayYawDeg;

    [Tooltip("车身与库轴允许的最大夹角（度）。超过就判没摆正。")]
    public float bayAlignToleranceDeg = 15f;

    [Tooltip("四角允许溢出库边的量（米）。0 表示必须严格在线内。")]
    public float bayEdgeTolerance = 0.15f;

    [Tooltip("是否要求入位过程中挂过倒挡。")]
    public bool bayRequireReverse = true;

    [Tooltip("车身曾经完全进库后又出库，判不合格（车身出线）。")]
    public bool bayLineFatal = true;

    [Header("考试规则")]
    [Tooltip("本项限时（秒）。0 = 不限时。倒车入库 210 秒、侧方停车 90 秒。")]
    public float timeLimitSeconds;

    [Tooltip("停住多久算「中途停车」（秒）。")]
    public float midStopSeconds = 4f;

    [Tooltip("每次中途停车扣多少分。")]
    public int midStopPenalty = 2;

    [Tooltip("车道中心线（直角转弯 / 曲线行驶用）。车轮压到边线判不合格。留空 = 不判压线。")]
    public Km2LanePath lane;

    [Tooltip("压线多久才判定（秒），防止贴边时抖动误判。")]
    public float laneGraceSeconds = 0.5f;

    [Header("定点停车（坡道）")]
    [Tooltip("本项有定点停车要求：开到 points[stopPointIndex] 必须在停车线停稳。")]
    public bool requireStopAtPoint;

    [Tooltip("定点停车在第几个航点。")]
    public int stopPointIndex = 1;

    [Tooltip("停车线位置。留空则用 points[stopPointIndex]。")]
    public Transform stopLine;

    [Tooltip("右侧边线位置（判右侧边距用）。留空 = 不判边距。")]
    public Transform rightEdgeLine;

    [Tooltip("前保险杠离停车线多少米以内不扣分。")]
    public float stopFrontOk = 0.5f;

    [Tooltip("前保险杠离停车线超过多少米判不合格。")]
    public float stopFrontBad = 0.8f;

    [Tooltip("前保险杠偏差在两者之间时扣多少分。")]
    public int stopFrontPenalty = 10;

    [Tooltip("车身右侧离边线多少米以内不扣分。")]
    public float edgeOk = 0.5f;

    [Tooltip("车身右侧离边线超过多少米判不合格。")]
    public float edgeBad = 0.8f;

    [Tooltip("边距在两者之间时扣多少分。")]
    public int edgePenalty = 10;

    [Tooltip("停稳后多少秒内必须起步，超时判不合格。")]
    public float startTimeoutSeconds = 45f;

    [Tooltip("溜车超过多少米判不合格。")]
    public float rollbackFatal = 0.5f;

    [Tooltip("溜车但没超过上限时扣多少分。")]
    public int rollbackPenalty = 10;

    [Tooltip("熄火一次扣多少分。")]
    public int stallPenalty = 5;
}

/// <summary>
/// 科目二考试：按 1 倒车入库 → 2 侧方停车 → 3 坡道定点停车和起步 → 4 直角转弯 → 5 曲线行驶
/// 的顺序依次引导，同时按规则扣分；任何一项判不合格，考试立即终止。
///
/// 难度分两档（见 ApplyDifficultyPreset）：
///   普通（默认）：不限时、不判中途停车，坡道 50 / 80 厘米、45 秒起步，容差放宽；
///   挑战（普通通关后解锁）：照搬真实科目二，2 秒不动扣分、限时 210/90 秒、
///     坡道 30 / 50 厘米、30 秒起步，溜车超过 30 厘米判不合格。
///
/// 判罚分三档：
///   · 库位科目（1、2）：四角线内 + 车身摆正 + 已停稳 + 挂过倒挡，四条全中才算入位；曾经进库又出库判不合格。
///   · 坡道（3）：必须在停车线停稳，前保险杠偏差和右侧边距超过阈值扣分或判不合格；
///     停稳后限时内起步，溜车超过上限判不合格，熄火扣分。
///   · 车道科目（4、5）：车轮离车道中心线超过半宽判压线不合格。
/// </summary>
public class Km2RouteDirector : MonoBehaviour
{
    [Header("依赖")]
    public CarController car;

    [Header("起点")]
    [Tooltip("第一关跑完后，车被 TP 到这里（位置 + 朝向）。留空则不 TP。")]
    public Transform examStart;

    [Tooltip("是否在第一关完成时自动 TP 到考试起点。")]
    public bool teleportOnTutorialComplete = true;

    [Tooltip("教学完成后要加载的考试场景名。留空 = 在本场景内 TP 到 examStart。")]
    public string examSceneName = "";

    [Tooltip("场景一加载就自动开考（考场专用场景用）。")]
    public bool autoBegin;

    [Tooltip("抬头显示里的模式名。留空 = 按难度自动取「科目二 / 练习 / 挑战」；专项训练场填「训练」。")]
    public string modeLabel = "";

    [Tooltip("考试难度。普通 = 放宽规则；挑战 = 照搬真实科目二。")]
    public Km2Difficulty difficulty = Km2Difficulty.Normal;

    /// <summary>跨场景指定下一局的难度（挑战模式按钮 / 重新开始时写入）。</summary>
    public static Km2Difficulty PendingDifficulty = Km2Difficulty.Normal;

    /// <summary>当前是不是挑战模式（真实科目二规则）。</summary>
    public bool IsChallenge { get { return difficulty == Km2Difficulty.Challenge; } }

    [Tooltip("练习模式：判不合格不终止考试，跑完一圈后加载正式考场（examSceneName）。")]
    public bool practiceMode;

    [Tooltip("练习场：教学结束后先让玩家自由开，按确认键再开始科目练习")]
    public bool freeRoamAfterTutorial;

    [Tooltip("练习场：教学结束后弹两个选项（回主菜单做专项训练 / 留在地图自由练）")]
    public bool choiceAfterTutorial;

    [Header("专项训练")]
    [Tooltip("训练场的结算改成「再次训练 / 记入成绩」，分数记到 Km2Records.SubjectBest")]
    public bool trainingMode;

    [Tooltip("专项键名，取 Km2Records.SubjectKeys：bay / parallel / slope / corner / curve")]
    public string trainingSubject;

    [Tooltip("结算面板上显示的科目名，留空则用场景里唯一一科的 title")]
    public string trainingTitle;

    [Tooltip("自由练习阶段面板的第二行提示")]
    public string freeRoamHint = "按 回车 / 绿键 开始三项练习（坡道 · 直角 · 曲线）    Esc 暂停 · 回菜单去「专项训练」";

    [Header("考试科目（按编号顺序）")]
    public Km2Stage[] stages = new Km2Stage[0];

    [Header("判定")]
    [Tooltip("低于这个速度算停车（m/s），约 1.5 km/h。")]
    public float stopSpeed = 0.42f;

    [Tooltip("要求停稳时要连续保持多少秒。")]
    public float stopHoldSeconds = 0.6f;

    [Tooltip("到达一个点后要连续保持多少秒才算数（防止高速擦过）。")]
    public float arriveHoldSeconds = 0.15f;

    [Header("结束")]
    [Tooltip("跑完一圈后冻结车辆操作：成绩单背后车不能还在乱跑。")]
    public bool freezeCarWhenFinished = true;

    // ---- 运行时状态 ----
    int _stage;
    int _point;
    float _holdTimer;
    bool _active;
    bool _freeRoam;
    float _freeRoamAt;
    bool _choice;            // 教学完成后那张二选一面板
    int _choiceSel;
    Rect _choiceA, _choiceB; // 鼠标点击用
    float _hs = 1f;     // HUD 缩放：以 900 像素高为基准
    float _vw, _vh;     // 缩放后的虚拟分辨率

    /// <summary>自由练习阶段：第一关的教学 HUD 需要让位。</summary>
    public static bool FreeRoamActive;
    bool _finished;
    string _toast = "";
    float _toastUntil;
    bool _toastBad;

    // 库位判定：当前科目里是否挂过倒挡（挂一次就锁定，直到本科目结束）
    bool _reverseSeen;

    // 当前帧的库位判定结果，HUD 读它画状态灯
    BayJudgeResult _bay;

    // 结束状态：跑完一圈后进入，画成绩单、冻结车辆
    bool _ended;
    float _examStartTime;
    float _elapsedSeconds;
    int _conesHit;
    IDrivingInput _drivingCache;   // 冻结前缓存的输入源

    // ---- 成绩与规则状态 ----
    Km2ExamScore _score = new Km2ExamScore();

    float _itemTime;          // 当前科目已用时间
    bool _itemMoved;          // 本项是否已经动过车（没动之前停车不算中途停车）
    float _midStopTimer;
    bool _midStopArmed = true;
    bool _bayInsideLatch;     // 车身曾经完全进过库
    bool _laneEntered;        // 车轮曾经落在车道内
    float _laneOffTimer;
    float _laneMargin;

    // 定点停车状态机：0 = 接近停车线，1 = 已停稳等起步，2 = 已起步
    int _slopeState;
    float _slopeHold;
    Vector3 _slopeDir = Vector3.forward;
    Vector3 _slopeStopPos;
    float _slopeStopTime;
    float _slopeMaxRollback;
    bool _slopeRollbackCharged;
    float _stallTimer;
    bool _stallCharged;
    float _slopeFrontOffset;
    float _slopeEdgeDist;

    // 练习跑完后延时加载正式考场的时间点（0 = 没有）
    float _pendingExamLoad;

    StopMarker[] _stopMarkers;

    /// <summary>科目二是否已经接管画面（第一关据此决定要不要继续画自己的 HUD）。</summary>
    public static bool ExamActive { get; private set; }

    /// <summary>选关菜单跳转用：加载考场场景后直接从第几项开始（-1 = 从头）。</summary>
    public static int PendingStage = -1;

    public bool IsActive { get { return _active; } }
    public bool IsFinished { get { return _finished; } }

    /// <summary>一圈跑完了（或被判不合格），正在显示成绩单。</summary>
    public bool IsEnded { get { return _ended; } }

    /// <summary>这一圈用了多少秒（从 BeginExam 开始算）。</summary>
    public float ElapsedSeconds { get { return _ended ? _elapsedSeconds : Mathf.Max(0f, Time.time - _examStartTime); } }

    /// <summary>这一圈碰倒的锥桶数量。</summary>
    public int ConesHit { get { return _conesHit; } }

    public int CurrentStage { get { return _stage; } }

    /// <summary>成绩册：扣分记录、分项成绩、总分、是否合格。</summary>
    public Km2ExamScore Score { get { return _score; } }

    /// <summary>当前科目是否正在做库位判定（HUD 据此决定要不要画状态灯）。</summary>
    public bool BayActive
    {
        get
        {
            if (!_active || _finished || stages == null) return false;
            if (_stage < 0 || _stage >= stages.Length) return false;
            var s = stages[_stage];
            if (s.bayPointIndex < 0) return false;
            return _point >= s.bayPointIndex;
        }
    }

    /// <summary>当前帧的库位判定结果。</summary>
    public BayJudgeResult BayState { get { return _bay; } }

    /// <summary>正在做库位判定，且已经走到库位那一格（倒车雷达据此工作）。</summary>
    public bool BayMarginActive
    {
        get
        {
            if (!_active || _ended || stages == null) return false;
            if (_stage < 0 || _stage >= stages.Length) return false;
            var s = stages[_stage];
            return s.bayPointIndex >= 0 && _point == s.bayPointIndex;
        }
    }

    /// <summary>车身四角离库边的最小余量（米，负数 = 已越界）。</summary>
    public float BayMargin { get { return _bay.minMargin; } }

    /// <summary>正在跑压线判定（直角转弯 / 曲线行驶），且车轮已经进入过车道。</summary>
    public bool LaneMarginActive
    {
        get
        {
            if (!_active || _ended || stages == null) return false;
            if (_stage < 0 || _stage >= stages.Length) return false;
            return stages[_stage].lane != null && _laneEntered;
        }
    }

    /// <summary>车轮离车道边线的最小余量（米，负数 = 已压线）。</summary>
    public float LaneMargin { get { return _laneMargin; } }

    void OnEnable()
    {
        TutorialDirector.Completed += OnTutorialCompleted;
        ConeKnock.Knocked += OnConeKnocked;
        ResolveCar();
        CacheStopMarkers();
        ExamActive = false;
        HideAllStopMarkers();
    }

    void OnDisable()
    {
        FreeRoamActive = false;
        TutorialDirector.Completed -= OnTutorialCompleted;
        ConeKnock.Knocked -= OnConeKnocked;
        ExamActive = false;
    }

    void Start()
    {
        // 上一局（或挑战模式按钮）指定的难度，进场时生效
        // 训练场永远按真实规则判（80 分达标才有意义）；考场才看菜单选的难度
        difficulty = trainingMode ? Km2Difficulty.Challenge : PendingDifficulty;
        PendingDifficulty = Km2Difficulty.Normal;
        ApplyDifficultyPreset();

        if (!autoBegin) return;

        int pending = PendingStage;
        PendingStage = -1;
        if (pending >= 0) JumpToStage(pending);
        else BeginExam();
    }

    /// <summary>
    /// 按难度套规则：
    ///   普通：不扣中途停车、不限时，坡道 50/80 厘米、45 秒起步，容差整体放宽；
    ///   挑战：照搬真实科目二，2 秒不动就扣分、限时 210/90 秒、坡道 30/50 厘米、30 秒起步。
    /// </summary>
    void ApplyDifficultyPreset()
    {
        if (stages == null) return;
        bool challenge = IsChallenge;

        for (int i = 0; i < stages.Length; i++)
        {
            Km2Stage s = stages[i];

            if (challenge)
            {
                s.timeLimitSeconds = s.number == 1 ? 210f : (s.number == 2 ? 90f : 0f);
                s.midStopSeconds = 2f;
                s.midStopPenalty = 5;
                s.bayAlignToleranceDeg = 8f;
                s.bayEdgeTolerance = 0.05f;
                s.stopFrontOk = 0.3f;
                s.stopFrontBad = 0.5f;
                s.edgeOk = 0.3f;
                s.edgeBad = 0.5f;
                s.startTimeoutSeconds = 30f;
                s.rollbackFatal = 0.3f;
                s.stallPenalty = 10;
                s.laneGraceSeconds = 0.25f;
            }
            else
            {
                s.timeLimitSeconds = 0f;
                s.midStopSeconds = 0f;      // 0 = 不判中途停车
                s.midStopPenalty = 0;
                s.bayAlignToleranceDeg = 15f;
                s.bayEdgeTolerance = 0.15f;
                s.stopFrontOk = 0.5f;
                s.stopFrontBad = 0.8f;
                s.edgeOk = 0.5f;
                s.edgeBad = 0.8f;
                s.startTimeoutSeconds = 45f;
                s.rollbackFatal = 0.5f;
                s.stallPenalty = 5;
                s.laneGraceSeconds = 0.5f;
            }
        }
    }

    void OnConeKnocked(ConeKnock cone)
    {
        if (!_active || _ended) return;
        _conesHit++;
        if (stages != null && _stage < stages.Length)
            Deduct(stages[_stage], "碰倒锥桶", 10);
    }

    void HideAllStopMarkers()
    {
        if (_stopMarkers == null) CacheStopMarkers();
        if (_stopMarkers == null) return;
        for (int i = 0; i < _stopMarkers.Length; i++)
            if (_stopMarkers[i] != null) _stopMarkers[i].SetForStage(-1);
    }

    void ResolveCar()
    {
        if (car == null) car = FindObjectOfType<CarController>();
    }

    void CacheStopMarkers()
    {
        _stopMarkers = FindObjectsOfType<StopMarker>();
    }

    void OnTutorialCompleted()
    {
        // 练习场：教学完成后先在本场景跑一圈练习，跑完再进正式考场
        if (practiceMode)
        {
            // 教完先问一句：去专项训练，还是留在地图自己练
            if (choiceAfterTutorial)
            {
                ResolveCar();
                RestoreDriving();
                _choice = true;
                _choiceSel = 0;
                _freeRoam = false;
                FreeRoamActive = true;
                return;
            }

            // 教完先放玩家自己开一圈：不进关卡，按确认键才开始三科练习
            if (freeRoamAfterTutorial)
            {
                ResolveCar();
                RestoreDriving();
                _freeRoam = true;
                FreeRoamActive = true;
                _freeRoamAt = Time.time;
                return;
            }
            if (!teleportOnTutorialComplete || examStart == null) { LoadExamScene(-1); return; }
            BeginExam();
            return;
        }

        // 考场是独立场景：教学一结束就把玩家送过去
        if (!string.IsNullOrEmpty(examSceneName))
        {
            LoadExamScene(-1);
            return;
        }

        if (!teleportOnTutorialComplete) return;
        if (examStart == null) return;
        BeginExam();
    }

    /// <summary>加载考场场景。stageIndex ≥ 0 表示直接从该项开始（选关菜单用）。</summary>
    public void LoadExamScene(int stageIndex)
    {
        if (string.IsNullOrEmpty(examSceneName)) return;
        PendingStage = stageIndex;
        PendingDifficulty = difficulty;
        SceneManager.LoadScene(examSceneName);
    }

    /// <summary>把车放到考试起点并从头开始科目二。</summary>
    public void BeginExam()
    {
        ResolveCar();
        if (car == null) return;

        if (examStart != null)
            car.ResetToPose(examStart.position, examStart.rotation);

        _freeRoam = false;
        FreeRoamActive = false;
        _stage = 0;
        _point = 0;
        _holdTimer = 0f;
        _active = true;
        _finished = false;
        _ended = false;
        _elapsedSeconds = 0f;
        _examStartTime = Time.time;
        _conesHit = 0;
        _score.Reset(stages);
        BeginItem();
        RestoreDriving();
        ExamActive = true;
        RefreshStopMarkers();
        ShowToast(practiceMode
            ? "练习开始：1 倒车入库（绿+红长按选关）"
            : "科目二开始：1 倒车入库");
        AudioDirector.Say(VoiceLines.Km2Start);
        if (stages != null && stages.Length > 0) AudioDirector.Say(VoiceLines.StageKey(stages[0].number));
    }

    /// <summary>
    /// 测试用：直接跳到指定科目（stage 下标，0 起），车被放到该科目第一个航点。
    /// 供 LevelManager 选关时调用。
    /// </summary>
    public void JumpToStage(int stageIndex)
    {
        ResolveCar();
        if (car == null) return;
        if (stages == null || stages.Length == 0) return;
        if (stageIndex < 0 || stageIndex >= stages.Length) return;

        var stage = stages[stageIndex];
        if (stage.points == null || stage.points.Length == 0) return;

        _stage = stageIndex;
        _point = 0;
        _holdTimer = 0f;
        _active = true;
        _finished = false;
        _ended = false;
        _elapsedSeconds = 0f;
        _examStartTime = Time.time;
        _conesHit = 0;
        _score.Reset(stages);
        BeginItem();
        RestoreDriving();
        ExamActive = true;

        car.ResetToPose(stage.points[0].position, stage.points[0].rotation);
        RefreshStopMarkers();
        ShowToast("跳转到：" + stage.number + " " + stage.title);
        AudioDirector.Say(VoiceLines.StageKey(stage.number));
    }

    /// <summary>进入新科目：清掉上一项的规则状态。</summary>
    void BeginItem()
    {
        _reverseSeen = false;
        _bay = new BayJudgeResult();
        _itemTime = 0f;
        _itemMoved = false;
        _midStopTimer = 0f;
        _midStopArmed = true;
        _bayInsideLatch = false;
        _laneEntered = false;
        _laneOffTimer = 0f;
        _laneMargin = 0f;
        _slopeState = 0;
        _slopeHold = 0f;
        _slopeMaxRollback = 0f;
        _slopeRollbackCharged = false;
        _stallTimer = 0f;
        _stallCharged = false;
        _slopeFrontOffset = 0f;
        _slopeEdgeDist = 0f;
        _holdTimer = 0f;

        if (stages != null && _stage < stages.Length)
        {
            var s = stages[_stage];
            if (s.requireStopAtPoint) _slopeDir = ComputeTravelDir(s);
        }
    }

    void RefreshStopMarkers()
    {
        if (_stopMarkers == null) CacheStopMarkers();
        if (_stopMarkers == null) return;
        int current = _stage + 1;  // 科目编号 1 起
        for (int i = 0; i < _stopMarkers.Length; i++)
        {
            if (_stopMarkers[i] != null) _stopMarkers[i].SetForStage(current);
        }
    }

    void Update()
    {
        // 练习跑完后延时加载正式考场
        if (_pendingExamLoad > 0f)
        {
            if (Time.time >= _pendingExamLoad)
            {
                _pendingExamLoad = 0f;
                LoadExamScene(-1);
            }
            return;
        }

        // 成绩单阶段：训练场 Enter = 再来一次、Esc = 记入成绩走人；考场不合格时 Enter = 重考
        if (_ended)
        {
            if (trainingMode)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) RestartExam();
                else if (Input.GetKeyDown(KeyCode.Escape)) SaveTrainingAndLeave();
                return;
            }
            if (_score.Failed &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
                RestartExam();
            return;
        }

        if (_choice)
        {
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) _choiceSel = 0;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) _choiceSel = 1;
            if (Input.GetKeyDown(KeyCode.Escape)) { SceneManager.LoadScene("Menu"); return; }
            if (ConfirmPressed()) ChooseAfterTutorial(_choiceSel);
            return;
        }

        if (_freeRoam)
        {
            ResolveCar();
            if (car != null && Time.time - _freeRoamAt > 0.8f && ConfirmPressed())
            {
                _freeRoam = false;
                BeginExam();
            }
            return;
        }

        if (!_active || _finished) return;
        ResolveCar();
        if (car == null) return;
        if (stages == null || stages.Length == 0) return;
        if (_stage >= stages.Length) { Finish(); return; }

        var stage = stages[_stage];
        float dt = Time.deltaTime;
        _itemTime += dt;

        // 库位科目：只要本项还没结束，挂过一次倒挡就记下来（退出倒挡也保留）
        if (stage.bayPointIndex >= 0 && car.Gear == DriveGear.Reverse) _reverseSeen = true;

        // 先跑规则：超时、中途停车、压线、出线、定点停车。判不合格会直接结束考试。
        RunItemRules(stage, dt);
        if (_finished) return;

        if (stage.points == null || stage.points.Length == 0) { AdvanceStage(); return; }

        // 定点停车那一格由规则模块推进，普通到达判定不管它
        if (stage.requireStopAtPoint && _point == stage.stopPointIndex) return;

        // ---- 库位航点：目标不是「靠近」，而是「四条规则全满足并保持」----
        if (stage.bayPointIndex >= 0 && _point == stage.bayPointIndex)
        {
            Transform anchor = stage.bayCenter != null ? stage.bayCenter : stage.points[stage.bayPointIndex];

            _bay = Km2BayJudge.Evaluate(
                car, anchor,
                stage.baySize, stage.bayYawDeg,
                stage.bayAlignToleranceDeg, stage.bayEdgeTolerance,
                stage.bayRequireReverse, stopSpeed,
                _reverseSeen);

            if (_bay.AllOk)
            {
                _holdTimer += dt;
                if (_holdTimer >= stopHoldSeconds)
                {
                    _holdTimer = 0f;
                    _point++;
                    if (_point >= stage.points.Length) AdvanceStage();
                }
            }
            else
            {
                _holdTimer = 0f;
            }
            return;
        }

        var target = stage.points[Mathf.Min(_point, stage.points.Length - 1)];
        if (target == null) { AdvanceStage(); return; }

        Vector3 p = car.transform.position;
        float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(target.position.x, target.position.z));
        bool arrived = d <= Mathf.Max(0.1f, stage.radius);

        bool isLastPoint = _point >= stage.points.Length - 1;
        bool needStop = isLastPoint && stage.requireStopAtEnd;
        bool ok = arrived && (!needStop || car.SpeedKmh / 3.6f <= stopSpeed);

        if (ok)
        {
            _holdTimer += dt;
            if (_holdTimer >= (needStop ? stopHoldSeconds : arriveHoldSeconds))
            {
                _holdTimer = 0f;
                _point++;
                if (_point >= stage.points.Length) AdvanceStage();
            }
        }
        else
        {
            _holdTimer = 0f;
        }
    }

    // ---------------- 考试规则 ----------------

    void RunItemRules(Km2Stage stage, float dt)
    {
        float speed = car.SpeedKmh / 3.6f;
        if (speed > 0.6f) _itemMoved = true;

        // 1) 限时
        if (stage.timeLimitSeconds > 0f && _itemTime > stage.timeLimitSeconds)
        {
            Fail(stage, "超过规定时间 " + Mathf.RoundToInt(stage.timeLimitSeconds) + " 秒");
            return;
        }

        // 2) 中途停车：正在做库位判定且已满足、或定点停车已停稳时不算
        bool allowedStop = !_itemMoved
            || (stage.bayPointIndex >= 0 && _point >= stage.bayPointIndex && _bay.AllOk)
            || (stage.requireStopAtPoint && _point == stage.stopPointIndex && _slopeState >= 1);

        if (stage.midStopSeconds > 0f && !allowedStop && speed <= stopSpeed)
        {
            _midStopTimer += dt;
            if (_midStopArmed && _midStopTimer >= stage.midStopSeconds)
            {
                Deduct(stage, "中途停车超过 " + stage.midStopSeconds.ToString("0") + " 秒", stage.midStopPenalty);
                _midStopArmed = false;
            }
        }
        else
        {
            _midStopTimer = 0f;
            if (speed > 0.6f) _midStopArmed = true;
        }

        // 3) 车轮压线（直角转弯 / 曲线行驶）
        if (stage.lane != null && stage.lane.points != null && stage.lane.points.Length > 1)
        {
            float off = stage.lane.MaxWheelOffset(car);
            _laneMargin = stage.lane.halfWidth - off;
            if (off <= stage.lane.halfWidth) _laneEntered = true;

            if (_laneEntered)
            {
                if (off > stage.lane.halfWidth)
                {
                    _laneOffTimer += dt;
                    if (_laneOffTimer >= stage.laneGraceSeconds)
                    {
                        Fail(stage, "车轮压道路边缘线");
                        return;
                    }
                }
                else
                {
                    _laneOffTimer = 0f;
                }
            }
        }

        // 4) 库位出线：车身曾经完全进库，之后又出库
        if (stage.bayLineFatal && stage.bayPointIndex >= 0 && _point == stage.bayPointIndex)
        {
            if (!_bayInsideLatch)
            {
                if (_bay.cornersInside) _bayInsideLatch = true;
            }
            else if (!_bay.cornersInside && NearBay(stage))
            {
                Fail(stage, "车身出线");
                return;
            }
        }

        // 5) 定点停车
        if (stage.requireStopAtPoint && _point == stage.stopPointIndex)
            RunSlopeStop(stage, dt);
    }

    bool NearBay(Km2Stage stage)
    {
        Transform anchor = stage.bayCenter != null ? stage.bayCenter : stage.points[stage.bayPointIndex];
        if (anchor == null) return false;
        float reach = Mathf.Max(stage.baySize.x, stage.baySize.y) + 2f;
        Vector3 p = car.transform.position;
        return Vector2.Distance(new Vector2(p.x, p.z), new Vector2(anchor.position.x, anchor.position.z)) <= reach;
    }

    /// <summary>定点停车：接近 → 停稳判定 → 限时内起步，全程盯着溜车和熄火。</summary>
    void RunSlopeStop(Km2Stage stage, float dt)
    {
        Transform lineT = stage.stopLine != null ? stage.stopLine : stage.points[stage.stopPointIndex];
        if (lineT == null) return;

        Vector3 dir = _slopeDir;
        Vector3 linePos = lineT.position;
        float speed = car.SpeedKmh / 3.6f;

        Vector3 carF = car.transform.forward;
        carF.y = 0f;
        if (carF.sqrMagnitude < 1e-6f) carF = dir;
        carF.Normalize();

        Vector3 bumper = car.transform.position + carF * car.bodyHalfLength;
        _slopeFrontOffset = Vector3.Dot(bumper - linePos, dir);
        _slopeEdgeDist = EdgeDistance(stage, dir);

        if (_slopeState == 0)
        {
            // 开过头了还没停
            if (_slopeFrontOffset > 3f)
            {
                Fail(stage, "未在停车线停车");
                return;
            }

            float along = Vector3.Dot(car.transform.position - linePos, dir);
            if (Mathf.Abs(along) <= 4f && speed <= stopSpeed)
            {
                _slopeHold += dt;
                if (_slopeHold < stopHoldSeconds) return;

                float frontErr = Mathf.Abs(_slopeFrontOffset);
                if (frontErr > stage.stopFrontBad)
                {
                    Fail(stage, "前保险杠偏离停车线超过 " + Cm(stage.stopFrontBad));
                    return;
                }
                if (frontErr > stage.stopFrontOk)
                    Deduct(stage, "前保险杠偏离停车线超过 " + Cm(stage.stopFrontOk), stage.stopFrontPenalty);

                if (stage.rightEdgeLine != null)
                {
                    if (_slopeEdgeDist > stage.edgeBad)
                    {
                        Fail(stage, "车身距右侧边线超过 " + Cm(stage.edgeBad));
                        return;
                    }
                    if (_slopeEdgeDist > stage.edgeOk)
                        Deduct(stage, "车身距右侧边线超过 " + Cm(stage.edgeOk), stage.edgePenalty);
                }

                _slopeState = 1;
                _slopeStopPos = car.transform.position;
                _slopeStopTime = Time.time;
                _slopeMaxRollback = 0f;
                _slopeRollbackCharged = false;
                _stallTimer = 0f;
                _stallCharged = false;
                ShowToast("定点完成，" + Mathf.RoundToInt(stage.startTimeoutSeconds) + " 秒内起步");
            }
            else
            {
                _slopeHold = 0f;
            }
            return;
        }

        if (_slopeState == 1)
        {
            float progress = Vector3.Dot(car.transform.position - _slopeStopPos, dir);

            // 溜车
            if (progress < -0.05f)
            {
                _slopeMaxRollback = Mathf.Max(_slopeMaxRollback, -progress);
                if (_slopeMaxRollback > stage.rollbackFatal)
                {
                    Fail(stage, "溜车超过 " + Cm(stage.rollbackFatal));
                    return;
                }
            }

            // 熄火：手刹拉着还在踩油门
            var input = car.GetComponent<CarInput>();
            if (input != null && input.Handbrake && input.Throttle > 0.5f && speed <= 0.1f)
            {
                _stallTimer += dt;
                if (!_stallCharged && _stallTimer >= 1.2f)
                {
                    Deduct(stage, "熄火", stage.stallPenalty);
                    _stallCharged = true;
                }
            }
            else
            {
                _stallTimer = 0f;
            }

            if (Time.time - _slopeStopTime > stage.startTimeoutSeconds)
            {
                Fail(stage, "起步超过 " + Mathf.RoundToInt(stage.startTimeoutSeconds) + " 秒");
                return;
            }

            if (speed > 0.6f && progress > 0.3f)
            {
                if (!_slopeRollbackCharged && _slopeMaxRollback > 0.05f)
                {
                    Deduct(stage, "起步溜车", stage.rollbackPenalty);
                    _slopeRollbackCharged = true;
                }
                _slopeState = 2;
                _point++;
                _holdTimer = 0f;
            }
        }
    }

    /// <summary>米 → "xx 厘米"（提示文案用）。</summary>
    static string Cm(float meters)
    {
        return Mathf.RoundToInt(meters * 100f) + " 厘米";
    }

    /// <summary>车身右侧到右侧边线的距离（沿行进方向的右手侧量）。</summary>
    float EdgeDistance(Km2Stage stage, Vector3 dir)
    {
        if (stage.rightEdgeLine == null) return 0f;

        Vector3 right = new Vector3(dir.z, 0f, -dir.x);   // 行进方向的右手侧
        Vector3 carRight = car.transform.right;
        carRight.y = 0f;
        if (carRight.sqrMagnitude < 1e-6f) carRight = right;
        carRight.Normalize();

        Vector3 side = car.transform.position + carRight * car.bodyHalfWidth;
        return Mathf.Abs(Vector3.Dot(side - stage.rightEdgeLine.position, right));
    }

    /// <summary>定点停车的行进方向：取停车点前后两个航点连线。</summary>
    Vector3 ComputeTravelDir(Km2Stage stage)
    {
        if (stage.points == null || stage.points.Length < 2) return Vector3.forward;

        int i = Mathf.Clamp(stage.stopPointIndex, 0, stage.points.Length - 1);
        int a = Mathf.Clamp(i - 1, 0, stage.points.Length - 1);
        int b = Mathf.Clamp(i + 1, 0, stage.points.Length - 1);

        Vector3 from = stage.points[a].position;
        Vector3 to = stage.points[b].position;
        Vector3 d = to - from;
        d.y = 0f;
        return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.forward;
    }

    void Deduct(Km2Stage stage, string reason, int points)
    {
        if (points <= 0) return;
        _score.Deduct(stage.number, reason, points, ElapsedSeconds);
        ShowToast("扣 " + points + " 分：" + reason, true);
        Debug.Log(string.Format("[科目二] 科目{0} 扣 {1} 分：{2}", stage.number, points, reason));
    }

    void Fail(Km2Stage stage, string reason)
    {
        // 练习模式不终止：提示一下，把本科目的规则状态清掉，让玩家接着练
        if (practiceMode)
        {
            ShowToast("练习 · " + reason + "（正式考试判不合格）", true);
            Debug.Log(string.Format("[练习] 科目{0} 触发不合格条件：{1}", stage.number, reason));
            BeginItem();
            return;
        }

        _score.Fail(stage.number, reason, ElapsedSeconds);
        ShowToast("不合格：" + reason, true);
        Debug.Log(string.Format("[科目二] 科目{0} 不合格：{1}", stage.number, reason));
        Finish();
    }

    void AdvanceStage()
    {
        MarkItemFinished();

        _stage++;
        _point = 0;

        if (stages == null || _stage >= stages.Length) { Finish(); return; }

        BeginItem();
        RefreshStopMarkers();
        ShowToast("下一项：" + stages[_stage].number + " " + stages[_stage].title);
        AudioDirector.Say(VoiceLines.StageKey(stages[_stage].number));
    }

    void MarkItemFinished()
    {
        if (stages == null || _stage >= stages.Length) return;
        _score.MarkFinished(stages[_stage].number, _itemTime);
    }

    void Finish()
    {
        if (_finished) return;

        // 跑完最后一格时，_stage 已经越界；直接结算（DebugFinish）时补记当前科目
        if (!_score.Failed && stages != null && _stage < stages.Length) MarkItemFinished();

        // 专项训练：单科结束就出「再次训练 / 记入成绩」面板
        if (trainingMode)
        {
            _finished = true;
            _active = false;
            _ended = true;
            _elapsedSeconds = Mathf.Max(0f, Time.time - _examStartTime);
            if (_stopMarkers != null)
                for (int i = 0; i < _stopMarkers.Length; i++)
                    if (_stopMarkers[i] != null) _stopMarkers[i].SetForStage(-1);
            if (freezeCarWhenFinished) FreezeCar();
            if (_score.Failed) ShowToast("训练终止：" + _score.FailReason, true);
            else ShowToast("训练完成：" + _score.Score + " 分");
            AudioDirector.Say(VoiceLines.Km2Done);
            return;
        }

        // 练习场跑完一圈：不结算，提示一下再进正式考场
        if (practiceMode && !string.IsNullOrEmpty(examSceneName))
        {
            _finished = true;
            _active = false;
            HideAllStopMarkers();
            if (freezeCarWhenFinished) FreezeCar();
            ShowToast("练习完成，进入正式考试");
            _pendingExamLoad = Time.time + 2f;
            return;
        }

        _finished = true;
        _active = false;
        _ended = true;
        _elapsedSeconds = Mathf.Max(0f, Time.time - _examStartTime);

        // 存本地档案：通过才记分，普通模式通过顺带解锁挑战
        Km2Records.SubmitScore(_score.Score, IsChallenge, _score.Passed);
        if (_stopMarkers != null)
        {
            for (int i = 0; i < _stopMarkers.Length; i++)
                if (_stopMarkers[i] != null) _stopMarkers[i].SetForStage(-1);  // 全部隐藏
        }
        if (freezeCarWhenFinished) FreezeCar();

        if (_score.Failed) ShowToast("考试终止：" + _score.FailReason, true);
        else ShowToast("科目二完成！成绩 " + _score.Score + " 分");
        AudioDirector.Say(VoiceLines.Km2Done);
    }

    /// <summary>
    /// 冻结车辆：成绩单期间车不能还跟着摇杆跑。
    /// CarController.Update 开头就是 `if (_driving == null) return;`，把输入源摘掉即可。
    /// </summary>
    void FreezeCar()
    {
        if (car == null) return;
        var input = car.GetComponent<CarInput>();
        if (input != null) _drivingCache = input;
        car.SetDrivingInput(null);
    }

    /// <summary>把冻结前缓存的输入源装回去。</summary>
    void RestoreDriving()
    {
        if (car == null) return;
        if (_drivingCache == null)
        {
            var input = car.GetComponent<CarInput>();
            if (input != null) _drivingCache = input;
        }
        if (_drivingCache != null) car.SetDrivingInput(_drivingCache);
    }

    /// <summary>
    /// 重新开始：正式考场直接重载当前场景（进场自动开考）；练习场就地重跑一圈。
    /// 成绩单上的「重新开始」按钮和 Enter 都走这里。
    /// </summary>
    public void RestartExam()
    {
        if (practiceMode)
        {
            _finished = false;
            _ended = false;
            _pendingExamLoad = 0f;
            BeginExam();
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        PendingDifficulty = difficulty;   // 重考保持当前难度
        if (!string.IsNullOrEmpty(scene.name)) SceneManager.LoadScene(scene.name);
    }

    /// <summary>通关后进入挑战模式：重载考场，套用真实科目二规则。</summary>
    void StartChallenge()
    {
        PendingDifficulty = Km2Difficulty.Challenge;
        Scene scene = SceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(scene.name)) SceneManager.LoadScene(scene.name);
    }

    /// <summary>测试用：不跑路线，直接进入结束状态（验证成绩单 / 冻结 / 重来链路）。</summary>
    public void DebugFinish()
    {
        ResolveCar();
        if (!_active && !_ended) BeginExam();
        Finish();
    }

    /// <summary>秒 → "分:秒"（成绩单和 HUD 共用）。</summary>
    public static string FormatTime(float seconds)
    {
        if (seconds < 0f) seconds = 0f;
        int m = Mathf.FloorToInt(seconds / 60f);
        float s = seconds - m * 60f;
        return string.Format("{0}:{1:00.0}", m, s);
    }

    /// <summary>选关菜单切回第一关时调用：结束科目二流程并清空接管状态。</summary>
    public void FinishExamForMenu()
    {
        _active = false;
        _finished = true;
        _ended = false;
        ExamActive = false;
        RestoreDriving();
        if (_stopMarkers != null)
        {
            for (int i = 0; i < _stopMarkers.Length; i++)
                if (_stopMarkers[i] != null) _stopMarkers[i].SetForStage(-1);
        }
    }

    void ShowToast(string m)
    {
        ShowToast(m, false);
    }

    void ShowToast(string m, bool bad)
    {
        _toast = m;
        _toastBad = bad;
        _toastUntil = Time.time + 2.5f;
    }

    // ---------------- HUD ----------------

    GUIStyle _title, _body, _small, _big;

    void EnsureStyles()
    {
        if (_title != null) return;
        _title = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
        _title.normal.textColor = new Color(1f, 0.93f, 0.82f);
        _body = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
        _body.normal.textColor = Color.white;
        _small = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        _small.normal.textColor = new Color(0.85f, 0.88f, 0.92f);
        _big = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold };
        _big.normal.textColor = new Color(0.55f, 1f, 0.55f);
    }

    void OnGUI()
    {
        // 按窗口高度整体缩放 HUD：1280×720 以下不再挤成一团
        _hs = Mathf.Clamp(Screen.height / 900f, 0.62f, 1.35f);
        _vw = Screen.width / _hs;
        _vh = Screen.height / _hs;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(_hs, _hs, 1f));

        if (_choice) { DrawChoicePanel(); return; }
        if (_freeRoam) { DrawFreeRoamBanner(); return; }
        if (!_active && !_finished) return;
        EnsureStyles();

        if (_ended)
        {
            DrawFinishScreen();
            return;
        }

        if (_finished)
        {
            var s = new GUIStyle(_big) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0f, _vh * 0.3f, _vw, 60f), "科目二路线完成", s);
            return;
        }

        var stage = stages[Mathf.Min(_stage, stages.Length - 1)];

        // 顶部任务卡：和第一关同一位置、同一尺寸（第一关此时已经不画了）
        float cardW = Mathf.Min(620f, _vw - 48f);
        float cardH = 152f;
        Rect card = new Rect(24f, 24f, cardW, cardH);
        DrawPanel(card, new Color(0.04f, 0.05f, 0.07f, 0.80f));

        string mode = string.IsNullOrEmpty(modeLabel)
            ? (practiceMode ? "练习" : (IsChallenge ? "挑战" : "科目二"))
            : modeLabel;
        // 只有一个科目的场景（专项训练）不重复念编号
        // 进度用「第几项 / 共几项」；科目号只在和进度不一致时才显示（练习场剔掉前两科后会不一样）
        string stageNo = stage.number == _stage + 1 ? "" : ("科目 " + stage.number + "   ");
        string header = stages.Length == 1
            ? string.Format("{0} · {1}", mode, stage.title)
            : string.Format("{0} · {1}/{2}   {3}{4}", mode, _stage + 1, stages.Length, stageNo, stage.title);
        if (stage.points != null && stage.points.Length > 0)
            header += string.Format("   {0}/{1}", Mathf.Min(_point + 1, stage.points.Length), stage.points.Length);

        GUI.Label(new Rect(card.x + 18f, card.y + 10f, card.width - 36f, 32f), header, _title);
        GUI.Label(new Rect(card.x + 18f, card.y + 50f, card.width - 36f, 92f), stage.instruction, _body);

        // 目标距离（库位科目在最后一点改成显示「离库边还有多少余量」）
        if (stage.points != null && stage.points.Length > 0)
        {
            var target = stage.points[Mathf.Min(_point, stage.points.Length - 1)];
            if (target != null)
            {
                Vector3 p = car.transform.position;
                float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(target.position.x, target.position.z));
                Rect dist = new Rect(_vw * 0.5f - 120f, 24f, 240f, 52f);
                DrawPanel(dist, new Color(0.04f, 0.05f, 0.07f, 0.62f));

                string distText;
                if (stage.bayPointIndex >= 0 && _point == stage.bayPointIndex)
                {
                    float m = _bay.minMargin;
                    distText = m >= 0f
                        ? "离库边  " + m.ToString("0.00") + " m"
                        : "已越界  " + Mathf.Abs(m).ToString("0.00") + " m";
                }
                else if (stage.requireStopAtPoint && _point == stage.stopPointIndex)
                {
                    distText = "停车线  " + Mathf.RoundToInt(Mathf.Abs(_slopeFrontOffset) * 100f) + " cm";
                }
                else
                {
                    bool needStop = _point >= stage.points.Length - 1 && stage.requireStopAtEnd;
                    distText = (needStop ? "停车点  " : "目标  ") + Mathf.RoundToInt(d) + " m";
                }

                GUI.Label(new Rect(dist.x + 12f, dist.y + 8f, 220f, 34f), distText, _body);
            }
        }

        // ---- 库位状态灯：倒车入库 / 侧方停车专用 ----
        // 四条规则逐条亮灯，绿的表示已满足。玩家靠它知道差在哪一条，而不是到点了莫名其妙不过。
        if (stage.bayPointIndex >= 0 && _point == stage.bayPointIndex)
        {
            Rect bay = new Rect(card.x, card.y + cardH + 10f, cardW, 44f);
            DrawPanel(bay, new Color(0.04f, 0.05f, 0.07f, 0.72f));

            var okStyle = new GUIStyle(_small) { fontSize = 17 };
            okStyle.normal.textColor = new Color(0.5f, 1f, 0.55f);
            var badStyle = new GUIStyle(_small) { fontSize = 17 };
            badStyle.normal.textColor = new Color(1f, 0.55f, 0.45f);

            float x = bay.x + 14f;
            float y = bay.y + 10f;

            string[] labels = new string[]
            {
                _bay.cornersInside ? "四角在线内 ✓" : "四角溢出 ✗",
                _bay.aligned ? "车身摆正 ✓" : ("车身斜 " + Mathf.RoundToInt(_bay.alignErrorDeg) + "° ✗"),
                _bay.stopped ? "已停稳 ✓" : "还在动 ✗",
                _bay.reversed ? "倒挡 ✓" : "未挂倒挡 ✗",
            };
            bool[] state = new bool[]
            {
                _bay.cornersInside, _bay.aligned, _bay.stopped, _bay.reversed
            };

            for (int i = 0; i < labels.Length; i++)
            {
                GUI.Label(new Rect(x, y, 130f, 24f), labels[i], state[i] ? okStyle : badStyle);
                x += 142f;
            }
        }

        // ---- 定点停车状态：坡道专用 ----
        if (stage.requireStopAtPoint && _point == stage.stopPointIndex)
        {
            Rect slope = new Rect(card.x, card.y + cardH + 10f, cardW, 44f);
            DrawPanel(slope, new Color(0.04f, 0.05f, 0.07f, 0.72f));

            var okStyle = new GUIStyle(_small) { fontSize = 17 };
            okStyle.normal.textColor = new Color(0.5f, 1f, 0.55f);
            var badStyle = new GUIStyle(_small) { fontSize = 17 };
            badStyle.normal.textColor = new Color(1f, 0.55f, 0.45f);

            bool frontOk = Mathf.Abs(_slopeFrontOffset) <= stage.stopFrontOk;
            bool edgeOkNow = _slopeEdgeDist <= stage.edgeOk;
            bool started = _slopeState >= 1;

            GUI.Label(new Rect(slope.x + 14f, slope.y + 10f, 200f, 24f),
                "定点偏差 " + Mathf.RoundToInt(Mathf.Abs(_slopeFrontOffset) * 100f) + " cm",
                frontOk ? okStyle : badStyle);
            GUI.Label(new Rect(slope.x + 220f, slope.y + 10f, 200f, 24f),
                "右侧边距 " + Mathf.RoundToInt(_slopeEdgeDist * 100f) + " cm",
                edgeOkNow ? okStyle : badStyle);
            GUI.Label(new Rect(slope.x + 426f, slope.y + 10f, 180f, 24f),
                started ? "已停稳 ✓" : "未停稳 ✗",
                started ? okStyle : badStyle);
        }

        // ---- 车道余量：直角转弯 / 曲线行驶专用 ----
        if (stage.lane != null && _laneEntered)
        {
            Rect lane = new Rect(card.x, card.y + cardH + 10f, 300f, 44f);
            DrawPanel(lane, new Color(0.04f, 0.05f, 0.07f, 0.72f));

            var okStyle = new GUIStyle(_small) { fontSize = 17 };
            okStyle.normal.textColor = new Color(0.5f, 1f, 0.55f);
            var badStyle = new GUIStyle(_small) { fontSize = 17 };
            badStyle.normal.textColor = new Color(1f, 0.55f, 0.45f);

            bool ok = _laneMargin >= 0f;
            GUI.Label(new Rect(lane.x + 14f, lane.y + 10f, 280f, 24f),
                ok ? ("离边线 " + Mathf.RoundToInt(_laneMargin * 100f) + " cm")
                   : ("已压线 " + Mathf.RoundToInt(-_laneMargin * 100f) + " cm"),
                ok ? okStyle : badStyle);
        }

        // ---- 右上仪表（速度 + 档位 + 手刹 + 成绩）----
        // 科目二接管后第一关的 HUD 让位了，这段仪表盘得在这里补上，否则档位显示会消失。
        if (car != null)
        {
            Rect dash = new Rect(_vw - 250f, 24f, 226f, 148f);
            DrawPanel(dash, new Color(0.04f, 0.05f, 0.07f, 0.75f));

            var speedStyle = new GUIStyle(_title);
            speedStyle.fontSize = 30;
            speedStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(dash.x + 16f, dash.y + 6f, 200f, 36f),
                Mathf.RoundToInt(car.SpeedKmh) + " km/h", speedStyle);

            string gear = car.Gear == DriveGear.Reverse ? "R 倒挡"
                        : car.Gear == DriveGear.Neutral ? "N 空挡" : "1 前进挡";
            var carInput = car.GetComponent<CarInput>();
            GUI.Label(new Rect(dash.x + 16f, dash.y + 46f, 200f, 24f),
                gear + (carInput != null && carInput.Handbrake ? "   手刹" : ""), _small);

            GUI.Label(new Rect(dash.x + 16f, dash.y + 74f, 200f, 24f),
                "用时 " + FormatTime(ElapsedSeconds), _small);

            string scoreLine = "成绩 " + _score.Score + " 分";
            if (stage.timeLimitSeconds > 0f)
                scoreLine += "   剩 " + Mathf.Max(0f, stage.timeLimitSeconds - _itemTime).ToString("0") + " 秒";
            GUI.Label(new Rect(dash.x + 16f, dash.y + 102f, 210f, 24f), scoreLine, _small);
        }

        DrawKeyLegend();

        if (Time.time < _toastUntil && !string.IsNullOrEmpty(_toast))
        {
            var s = new GUIStyle(_body) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            if (_toastBad) s.normal.textColor = new Color(1f, 0.45f, 0.4f);
            GUI.Label(new Rect(0f, _vh * 0.72f, _vw, 40f), _toast, s);
        }
    }

    /// <summary>
    /// <summary>自由练习阶段：回车 / 空格 / 手柄绿键 确认开始科目练习。</summary>
    bool ConfirmPressed()
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) return true;
        if (Input.GetKeyDown(KeyCode.Space)) return true;
        CarInput ci = car != null ? car.GetComponent<CarInput>() : null;
        if (ci == null) return false;
        int idx = ci.GetButtonIndex(CarAction.Drive);
        if (idx < 0) return false;
        return Input.GetKeyDown((KeyCode)((int)KeyCode.JoystickButton0 + idx));
    }

    /// <summary>教学刚结束时的自由练习面板：告诉玩家可以随便开，以及怎么继续。</summary>
    void DrawFreeRoamBanner()
    {
        EnsureStyles();
        float w = Mathf.Min(_vw - 60f, 860f);
        float h = 108f;
        Rect box = new Rect((_vw - w) * 0.5f, _vh * 0.56f, w, h);
        DrawPanel(box, new Color(0.05f, 0.06f, 0.08f, 0.88f));
        DrawPanel(new Rect(box.x, box.y, 5f, h), new Color(0.91f, 0.70f, 0.24f, 1f));
        GUIStyle head = new GUIStyle(_body);
        head.fontSize = 23;
        head.fontStyle = FontStyle.Bold;
        head.normal.textColor = new Color(0.91f, 0.70f, 0.24f, 1f);
        GUI.Label(new Rect(box.x + 22f, box.y + 12f, w - 44f, 30f),
                  "教学结束 · 现在可以随便开", head);
        GUIStyle small = new GUIStyle(_small);
        small.fontSize = 15;
        GUI.Label(new Rect(box.x + 22f, box.y + 46f, w - 44f, 24f),
                  "先在考场里把油门、方向盘、视角切换都摸熟，不着急开始。", small);
        GUI.Label(new Rect(box.x + 22f, box.y + 74f, w - 44f, 24f), freeRoamHint, small);
        DrawKeyLegend();
    }

    /// 左下角常驻键位条：菜单里那条说明玩家一进场景就看不见了，这里按当前预设实时读。
    /// </summary>
    void DrawKeyLegend()
    {
        var ci = car != null ? car.GetComponent<CarInput>() : null;

        string Joy(string color, CarAction a)
        {
            if (ci == null) return color + "键未检测";
            int idx = ci.GetButtonIndex(a);
            return idx < 0 ? color + "键未绑" : color + "键" + idx;
        }

        string line1 = Joy("绿", CarAction.Drive) + " 前进挡    "
                     + Joy("红", CarAction.Reverse) + " 倒挡    "
                     + Joy("黄", CarAction.Handbrake) + " 手刹    "
                     + Joy("蓝", CarAction.Camera) + " 视角";
        string line2 = "摇杆 推=油门 拉=刹车，左右=方向   ·   键盘 1 前进 / R 倒挡 / 空格 手刹 / Q 视角";

        float w = Mathf.Min(_vw - 36f, 940f);
        Rect box = new Rect(18f, _vh - 64f, w, 50f);
        DrawPanel(box, new Color(0.04f, 0.05f, 0.07f, 0.55f));

        var l1 = new GUIStyle(_small) { fontSize = 17 };
        l1.normal.textColor = new Color(0.88f, 0.90f, 0.93f, 0.95f);
        var l2 = new GUIStyle(_small) { fontSize = 14 };
        l2.normal.textColor = new Color(0.68f, 0.72f, 0.77f, 0.9f);

        GUI.Label(new Rect(box.x + 14f, box.y + 4f, box.width - 20f, 24f), line1, l1);
        GUI.Label(new Rect(box.x + 14f, box.y + 25f, box.width - 20f, 22f), line2, l2);
    }

    /// <summary>
    /// 成绩单：跑完一圈或被判不合格后常驻显示。
    /// 车已冻结，本关没有重来入口。
    /// </summary>
    /// <summary>教学完成后的二选一：0 = 回主菜单做专项训练，1 = 留在地图自由练。</summary>
    public void ChooseAfterTutorial(int index)
    {
        _choice = false;
        if (index == 0) { SceneManager.LoadScene("Menu"); return; }
        _freeRoam = true;
        _freeRoamAt = Time.time;
        FreeRoamActive = true;
        ShowToast("自由练习中 · Esc 回菜单");
    }

    /// <summary>训练场：把本项成绩记进档案，然后回主菜单。</summary>
    public void SaveTrainingAndLeave()
    {
        if (!string.IsNullOrEmpty(trainingSubject))
            Km2Records.SubmitSubject(trainingSubject, _score.Score);
        SceneManager.LoadScene("Menu");
    }

    /// <summary>一格可点的菜单条：选中时琥珀色高亮，返回是否被点。</summary>
    bool DrawMenuRow(Rect r, string text, bool hot, int fontSize)
    {
        DrawPanel(r, hot ? new Color(0.20f, 0.16f, 0.07f, 0.98f) : new Color(0.10f, 0.11f, 0.13f, 0.95f));
        if (hot) DrawPanel(new Rect(r.x, r.y, 4f, r.height), new Color(0.91f, 0.70f, 0.24f, 1f));
        var st = new GUIStyle(_small) { fontSize = fontSize, alignment = TextAnchor.MiddleLeft };
        st.normal.textColor = hot ? new Color(1f, 0.92f, 0.72f) : new Color(0.86f, 0.89f, 0.93f);
        GUI.Label(new Rect(r.x + 18f, r.y, r.width - 24f, r.height), text, st);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    void DrawChoicePanel()
    {
        EnsureStyles();
        DrawPanel(new Rect(0f, 0f, _vw, _vh), new Color(0.02f, 0.03f, 0.04f, 0.55f));

        float w = Mathf.Min(680f, _vw - 60f);
        float h = 300f;
        Rect card = new Rect((_vw - w) * 0.5f, (_vh - h) * 0.5f, w, h);
        DrawPanel(card, new Color(0.06f, 0.08f, 0.11f, 0.96f));
        DrawPanel(new Rect(card.x, card.y, 5f, h), new Color(0.91f, 0.70f, 0.24f, 1f));

        var title = new GUIStyle(_big) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
        title.normal.textColor = new Color(0.91f, 0.70f, 0.24f, 1f);
        GUI.Label(new Rect(card.x + 20f, card.y + 18f, card.width - 40f, 44f), "按键教学完成", title);

        var sub = new GUIStyle(_small) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
        sub.normal.textColor = new Color(0.78f, 0.82f, 0.88f);
        GUI.Label(new Rect(card.x + 20f, card.y + 64f, card.width - 40f, 26f),
                  "摇杆和四个按键都试过了，接下来想做什么？", sub);

        float by = card.y + 112f;
        _choiceA = new Rect(card.x + 40f, by, card.width - 80f, 52f);
        _choiceB = new Rect(card.x + 40f, by + 66f, card.width - 80f, 52f);

        if (DrawMenuRow(_choiceA, "① 返回主菜单 · 去做专项训练", _choiceSel == 0, 19)) ChooseAfterTutorial(0);
        if (DrawMenuRow(_choiceB, "② 留在地图 · 自由练习", _choiceSel == 1, 19)) ChooseAfterTutorial(1);

        var foot = new GUIStyle(_small) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
        foot.normal.textColor = new Color(0.66f, 0.70f, 0.76f);
        GUI.Label(new Rect(card.x + 20f, card.y + h - 60f, card.width - 40f, 22f),
                  "↑↓ / 鼠标选择 · 回车 / 绿键确认 · Esc 直接回菜单", foot);
        GUI.Label(new Rect(card.x + 20f, card.y + h - 34f, card.width - 40f, 22f),
                  Km2Records.SubjectSummary(), foot);
    }

    /// <summary>训练场结算：完成 / 未达标 + 扣分明细 + 两个按钮。</summary>
    void DrawTrainingResult()
    {
        EnsureStyles();
        DrawPanel(new Rect(0f, 0f, _vw, _vh), new Color(0.02f, 0.03f, 0.04f, 0.72f));

        string name = !string.IsNullOrEmpty(trainingTitle) ? trainingTitle
                    : (stages != null && stages.Length > 0 ? stages[0].title : "专项训练");
        bool ok = !_score.Failed && _score.Score >= Km2Records.SubjectPassScore;

        int detail = _score.Records.Count > 4 ? 4 : _score.Records.Count;
        float w = Mathf.Min(660f, _vw - 56f);
        float h = 268f + detail * 24f;
        Rect card = new Rect((_vw - w) * 0.5f, Mathf.Max(12f, (_vh - h) * 0.5f), w, h);
        DrawPanel(card, new Color(0.06f, 0.08f, 0.11f, 0.96f));

        var title = new GUIStyle(_big) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
        title.normal.textColor = ok ? new Color(0.55f, 1f, 0.55f) : new Color(1f, 0.55f, 0.45f);
        GUI.Label(new Rect(card.x + 20f, card.y + 16f, card.width - 40f, 44f),
                  name + (ok ? " · 专项训练完成" : " · 专项训练未达标"), title);

        var score = new GUIStyle(_body) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
        score.normal.textColor = ok ? new Color(0.55f, 1f, 0.55f) : new Color(1f, 0.55f, 0.45f);
        GUI.Label(new Rect(card.x + 20f, card.y + 62f, card.width - 40f, 34f),
                  "成绩 " + _score.Score + " 分 · 达标线 " + Km2Records.SubjectPassScore + " 分"
                  + "    ·    最好 " + Km2Records.SubjectBest(trainingSubject) + " 分", score);

        var row = new GUIStyle(_small) { fontSize = 16 };
        float y = card.y + 108f;

        if (_score.Failed)
        {
            var fail = new GUIStyle(row) { alignment = TextAnchor.MiddleCenter };
            fail.normal.textColor = new Color(1f, 0.55f, 0.45f);
            GUI.Label(new Rect(card.x + 20f, y, card.width - 40f, 24f), "不合格：" + _score.FailReason, fail);
            y += 28f;
        }

        if (detail > 0)
        {
            var head = new GUIStyle(_small) { fontSize = 15 };
            head.normal.textColor = new Color(1f, 0.93f, 0.82f);
            GUI.Label(new Rect(card.x + 40f, y, 300f, 22f), "扣分明细", head);
            y += 24f;
            for (int i = 0; i < detail; i++)
            {
                var rec = _score.Records[i];
                GUI.Label(new Rect(card.x + 40f, y, card.width - 80f, 22f),
                          string.Format("{0}   -{1}", rec.reason, rec.points), row);
                y += 24f;
            }
            if (_score.Records.Count > detail)
            {
                GUI.Label(new Rect(card.x + 40f, y, card.width - 80f, 22f),
                          "…… 另有 " + (_score.Records.Count - detail) + " 条", row);
                y += 24f;
            }
        }
        else
        {
            GUI.Label(new Rect(card.x + 40f, y, card.width - 80f, 22f), "本项没有扣分。", row);
        }

        var end = new GUIStyle(_small) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
        end.normal.textColor = new Color(0.72f, 0.76f, 0.82f);
        GUI.Label(new Rect(card.x + 20f, card.y + card.height - 100f, card.width - 40f, 22f),
                  "用时 " + FormatTime(_elapsedSeconds) + "     碰倒锥桶 " + _conesHit + " 个", end);

        float by = card.y + card.height - 64f;
        Rect btnA = new Rect(card.x + card.width * 0.5f - 240f, by, 228f, 44f);
        Rect btnB = new Rect(card.x + card.width * 0.5f + 12f, by, 228f, 44f);

        if (DrawMenuRow(btnA, "再次训练（Enter）", true, 17)) RestartExam();
        if (DrawMenuRow(btnB, "记入成绩（Esc）", false, 17)) SaveTrainingAndLeave();
    }

    void DrawFinishScreen()
    {
        if (trainingMode) { DrawTrainingResult(); return; }

        DrawPanel(new Rect(0f, 0f, _vw, _vh), new Color(0.02f, 0.03f, 0.04f, 0.70f));

        var items = _score.Items;
        int rows = items != null ? items.Count : 0;
        int detail = _score.Records.Count > 4 ? 4 : _score.Records.Count;

        float w = Mathf.Min(700f, _vw - 56f);
        float h = 250f + rows * 28f + detail * 24f + 52f;
        Rect card = new Rect((_vw - w) * 0.5f, Mathf.Max(12f, (_vh - h) * 0.5f), w, h);
        DrawPanel(card, new Color(0.06f, 0.08f, 0.11f, 0.96f));

        bool passed = _score.Passed;
        string modeName = IsChallenge ? "科目二挑战" : "科目二考试";
        var title = new GUIStyle(_big) { fontSize = 32, alignment = TextAnchor.MiddleCenter };
        title.normal.textColor = passed ? new Color(0.55f, 1f, 0.55f) : new Color(1f, 0.45f, 0.4f);
        GUI.Label(new Rect(card.x + 20f, card.y + 16f, card.width - 40f, 46f),
            modeName + (passed ? " · 合格" : " · 不合格"), title);

        var scoreStyle = new GUIStyle(_body) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
        scoreStyle.normal.textColor = passed ? new Color(0.55f, 1f, 0.55f) : new Color(1f, 0.45f, 0.4f);
        GUI.Label(new Rect(card.x + 20f, card.y + 62f, card.width - 40f, 38f),
            "成绩 " + _score.Score + " 分 · " + (IsChallenge ? "挑战模式" : "普通模式")
            + (Km2Records.Best(IsChallenge) > 0 ? "    ·    历史最高 " + Km2Records.Best(IsChallenge) + " 分" : ""), scoreStyle);

        var row = new GUIStyle(_small) { fontSize = 17 };
        float y = card.y + 112f;

        if (_score.Failed)
        {
            var fail = new GUIStyle(_small) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
            fail.normal.textColor = new Color(1f, 0.55f, 0.45f);
            GUI.Label(new Rect(card.x + 20f, y, card.width - 40f, 24f),
                "科目 " + _score.FailStage + "：" + _score.FailReason, fail);
            y += 30f;
        }

        if (items != null)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                string state = it.failed ? "不合格" : (it.finished ? "通过" : "未完成");
                string tail = it.failed ? it.failReason : ("扣 " + it.deducted + " 分");

                var st = new GUIStyle(row);
                st.normal.textColor = it.failed ? new Color(1f, 0.5f, 0.45f)
                                     : (it.finished ? new Color(0.85f, 0.88f, 0.92f) : new Color(0.7f, 0.7f, 0.72f));

                GUI.Label(new Rect(card.x + 40f, y, 260f, 24f), it.number + "  " + it.title, st);
                GUI.Label(new Rect(card.x + 300f, y, 100f, 24f), state, st);
                GUI.Label(new Rect(card.x + 400f, y, card.width - 440f, 24f), tail, st);
                y += 28f;
            }
        }

        y += 8f;
        if (_score.Records.Count > 0)
        {
            var head = new GUIStyle(_small) { fontSize = 16 };
            head.normal.textColor = new Color(1f, 0.93f, 0.82f);
            GUI.Label(new Rect(card.x + 40f, y, 300f, 22f), "扣分明细", head);
            y += 24f;

            for (int i = 0; i < detail; i++)
            {
                var rec = _score.Records[i];
                GUI.Label(new Rect(card.x + 40f, y, card.width - 80f, 22f),
                    string.Format("科目 {0}  {1}   -{2}", rec.stage, rec.reason, rec.points), row);
                y += 24f;
            }
            if (_score.Records.Count > detail)
            {
                GUI.Label(new Rect(card.x + 40f, y, card.width - 80f, 22f),
                    "…… 另有 " + (_score.Records.Count - detail) + " 条", row);
                y += 24f;
            }
        }

        var end = new GUIStyle(_small) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        end.normal.textColor = new Color(0.72f, 0.76f, 0.82f);

        GUI.Label(new Rect(card.x + 20f, card.y + card.height - 104f, card.width - 40f, 24f),
            "用时 " + FormatTime(_elapsedSeconds) + "     碰倒锥桶 " + _conesHit + " 个", end);

        var btn = new GUIStyle(GUI.skin.button) { fontSize = 19 };
        float by = card.y + card.height - 70f;
        Rect btnA = new Rect(card.x + card.width * 0.5f - 252f, by, 240f, 42f);
        Rect btnB = new Rect(card.x + card.width * 0.5f + 12f, by, 240f, 42f);

        if (_score.Failed)
        {
            if (GUI.Button(btnA, "重新开始（Enter）", btn))
                RestartExam();
        }
        else if (!IsChallenge)
        {
            // 普通模式通关 → 解锁挑战模式（真实科目二规则）
            if (GUI.Button(btnA, "挑战模式（严格规则）", btn))
                StartChallenge();
        }
        else
        {
            GUI.Label(btnA, "挑战模式完成", end);
        }

        if (GUI.Button(btnB, "返回菜单（Esc）", btn))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Menu");
        }

        // 回车 / 绿键 = 左边那个按钮的默认动作
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
        {
            if (_score.Failed) RestartExam();
            else if (!IsChallenge) StartChallenge();
        }
    }

    static void DrawPanel(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
