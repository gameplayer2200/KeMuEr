using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 选关管理器。
///
/// 城市练习场是自由选关：
///   键盘：任何时候直接按数字 0 回教学、1..5 跳对应科目；
///   手柄：同时按住 绿键+红键 1 秒打开选关，摇杆上下选择，绿键开始、红键关闭。
/// 正式考场里数字和组合键都不生效，避免开车时误跳。
///
/// 数字键和驾驶键不冲突：前进挡已经从 1 改到 E。
/// </summary>
public class LevelManager : MonoBehaviour
{
    [Header("依赖")]
    public TutorialDirector tutorial;
    public Km2RouteDirector exam;

    [Tooltip("显示选关菜单的按键（反引号，键盘左上角 ~ 键）")]
    public KeyCode menuKey = KeyCode.BackQuote;

    [Tooltip("是否启用数字键快捷跳关。")]
    public bool enableQuickSelect = true;

    [Tooltip("第一关（按键教学）所在场景名。考场场景里按 0 回教学关时用。")]
    public string tutorialSceneName = "Test";

    [Header("手柄组合键选关")]
    [Tooltip("练习场里同时按住 绿键+红键 多久打开选关（秒）。")]
    public float padMenuHoldSeconds = 1f;

    [Tooltip("摇杆上下切换选项的间隔（秒）。")]
    public float padNavInterval = 0.22f;

    bool _menuVisible;

    // ---- 手柄选关 ----
    static readonly string[] PadItems =
    {
        "按键教学",
        "倒车入库",
        "侧方停车",
        "坡道定点停车和起步",
        "直角转弯",
        "曲线行驶"
    };

    bool _padMenuOpen;
    int _padIndex;
    float _padHold;
    float _padNavCooldown;
    CarController _car;
    CarInput _carInput;
    IDrivingInput _restoreInput;

    void OnEnable()
    {
        Resolve();
    }

    void OnDisable()
    {
        if (_padMenuOpen) ClosePadMenu();
    }

    void Resolve()
    {
        if (tutorial == null) tutorial = FindObjectOfType<TutorialDirector>();
        if (exam == null) exam = FindObjectOfType<Km2RouteDirector>();
    }

    /// <summary>车队引用：场景切换后车的对象会变，空了就重新找。</summary>
    void ResolveCar()
    {
        if (_car == null)
            _car = exam != null && exam.car != null ? exam.car : FindObjectOfType<CarController>();
        if (_car != null && _carInput == null)
            _carInput = _car.GetComponent<CarInput>();
    }

    void Update()
    {
#if UNITY_EDITOR
        UpdateDebugKeys();
#endif
        UpdatePadMenu();
    }

#if UNITY_EDITOR
    /// <summary>
    /// 数字选关是开发期工具，只编译进编辑器版本。
    ///
    /// 城市练习场自由选关：数字键直接生效，不用先开菜单。
    /// 正式考场里只保留 ` 菜单，数字要菜单打开才生效，防止开车时误按跳关。
    /// </summary>
    void UpdateDebugKeys()
    {
        if (Input.GetKeyDown(menuKey))
        {
            _menuVisible = !_menuVisible;
        }

        Resolve();
        bool practice = exam != null && exam.practiceMode;

        if (!enableQuickSelect) return;
        if (!practice && !_menuVisible) return;

        // 数字键 1..5 直接跳科目二对应科目
        if (Input.GetKeyDown(KeyCode.Alpha1)) Jump(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Jump(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) Jump(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) Jump(3);
        if (Input.GetKeyDown(KeyCode.Alpha5)) Jump(4);

        // 数字键 0 回第一关（教学）
        if (Input.GetKeyDown(KeyCode.Alpha0)) JumpToTutorial();
    }
#endif

    // ---------------- 手柄组合键选关 ----------------

    void UpdatePadMenu()
    {
        Resolve();
        bool practice = exam != null && exam.practiceMode;

        // 只在练习场开放，正式考场里组合键不响应
        if (!practice)
        {
            if (_padMenuOpen) ClosePadMenu();
            _padHold = 0f;
            return;
        }

        ResolveCar();
        if (_car == null || _carInput == null) return;

        if (!_padMenuOpen)
        {
            bool combo = _carInput.IsButtonHeld(CarAction.Drive) && _carInput.IsButtonHeld(CarAction.Reverse);
            if (combo)
            {
                _padHold += Time.unscaledDeltaTime;
                if (_padHold >= padMenuHoldSeconds) OpenPadMenu();
            }
            else
            {
                _padHold = 0f;
            }
            return;
        }

        // 菜单打开后：红键退出、绿键确认
        if (_carInput.IsButtonDown(CarAction.Reverse)) { ClosePadMenu(); return; }
        if (_carInput.IsButtonDown(CarAction.Drive)) { ConfirmPadSelection(); return; }
        if (Input.GetKeyDown(KeyCode.Escape)) { ClosePadMenu(); return; }

        // 摇杆上下（键盘 W/S 也能用）切换选项：上 = 往上选，下 = 往下选
        _padNavCooldown -= Time.unscaledDeltaTime;
        if (_padNavCooldown <= 0f)
        {
            int dir = 0;
            if (_carInput.Throttle > 0.5f) dir = -1;
            else if (_carInput.Brake > 0.5f) dir = 1;

            if (dir != 0)
            {
                _padIndex = (_padIndex + dir + PadItems.Length) % PadItems.Length;
                _padNavCooldown = padNavInterval;
            }
        }
    }

    void OpenPadMenu()
    {
        Resolve();
        ResolveCar();

        _padMenuOpen = true;
        _padHold = 0f;
        _padNavCooldown = 0.25f;
        _menuVisible = false;

        // 默认停在当前科目上
        _padIndex = exam != null ? Mathf.Clamp(exam.CurrentStage + 1, 0, PadItems.Length - 1) : 0;

        // 选关期间把车的输入摘掉，摇杆只用来选菜单
        _restoreInput = _carInput;
        if (_car != null) _car.SetDrivingInput(null);

        AudioDirector.PlaySfx("gear_shift", 0.6f, 1.1f);
        Debug.Log("[选关] 手柄组合键打开选关，当前选项：" + PadItems[_padIndex]);
    }

    void ClosePadMenu()
    {
        _padMenuOpen = false;

        ResolveCar();
        if (_car != null && _restoreInput != null)
            _car.SetDrivingInput(_restoreInput);

        _restoreInput = null;
    }

    void ConfirmPadSelection()
    {
        int index = _padIndex;
        ClosePadMenu();

        if (index <= 0) JumpToTutorial();
        else Jump(index - 1);
    }

    // ---------------- 跳关 ----------------

    /// <summary>跳到科目二第 stageIndex 个科目（0 起）。</summary>
    void Jump(int stageIndex)
    {
        if (exam == null) { Resolve(); if (exam == null) return; }
        // 练习场在本场景内跳科目；正式考场才需要加载场景
        if (!exam.practiceMode && !string.IsNullOrEmpty(exam.examSceneName)) exam.LoadExamScene(stageIndex);
        else exam.JumpToStage(stageIndex);
        _menuVisible = false;
    }

    void JumpToTutorial()
    {
        if (tutorial == null) Resolve();

        // 考场场景里没有教学导演：直接回教学场景
        if (tutorial == null)
        {
            if (!string.IsNullOrEmpty(tutorialSceneName)) SceneManager.LoadScene(tutorialSceneName);
            _menuVisible = false;
            return;
        }

        if (exam != null && (exam.IsActive || exam.IsEnded)) exam.FinishExamForMenu();
        tutorial.RestartFromMenu();
        _menuVisible = false;
    }

    // ---------------- 菜单 HUD ----------------

    GUIStyle _title, _row, _key, _selected, _hint;

    void EnsureStyles()
    {
        if (_title != null) return;
        _title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
        _title.normal.textColor = new Color(1f, 0.93f, 0.82f);
        _row = new GUIStyle(GUI.skin.label) { fontSize = 18 };
        _row.normal.textColor = Color.white;
        _key = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
        _key.normal.textColor = new Color(0.55f, 1f, 0.55f);
        _selected = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold };
        _selected.normal.textColor = new Color(1f, 0.85f, 0.2f);
        _hint = new GUIStyle(GUI.skin.label) { fontSize = 17 };
        _hint.normal.textColor = new Color(0.78f, 0.82f, 0.88f);
    }

    void OnGUI()
    {
        if (_padMenuOpen)
        {
            DrawPadMenu();
            return;
        }

        if (!_menuVisible) return;
        EnsureStyles();

        float w = 360f, h = 326f;
        Rect panel = new Rect(24f, 24f, w, h);
        DrawPanel(panel);

        float x = panel.x + 18f, y = panel.y + 14f;
        GUI.Label(new Rect(x, y, w - 36f, 30f), "选关", _title);
        y += 40f;

        GUI.Label(new Rect(x, y, w - 36f, 22f), "[0]  第一关 · 按键教学", _key); y += 26f;
        GUI.Label(new Rect(x, y, w - 36f, 22f), "[1]  倒车入库", _key); y += 26f;
        GUI.Label(new Rect(x, y, w - 36f, 22f), "[2]  侧方停车", _key); y += 26f;
        GUI.Label(new Rect(x, y, w - 36f, 22f), "[3]  坡道定点停车和起步", _key); y += 26f;
        GUI.Label(new Rect(x, y, w - 36f, 22f), "[4]  直角转弯", _key); y += 26f;
        GUI.Label(new Rect(x, y, w - 36f, 22f), "[5]  曲线行驶", _key); y += 26f;

        y += 8f;
        GUI.Label(new Rect(x, y, w - 36f, 22f), "练习场可直接按数字；按 ` 关闭菜单", _row);
    }

    /// <summary>手柄选关：居中面板，摇杆上下选、绿键确认、红键关闭。</summary>
    void DrawPadMenu()
    {
        EnsureStyles();

        float w = Mathf.Min(460f, Screen.width - 48f);
        float h = 380f;
        Rect panel = new Rect((Screen.width - w) * 0.5f, 48f, w, h);
        DrawPanel(panel);

        float x = panel.x + 24f;
        float y = panel.y + 16f;

        GUI.Label(new Rect(x, y, w - 48f, 32f), "练习选关", _title);
        y += 42f;

        for (int i = 0; i < PadItems.Length; i++)
        {
            bool selected = i == _padIndex;
            string text = (selected ? "▶ " : "   ") + (i == 0 ? "0  " : i + "  ") + PadItems[i];
            GUI.Label(new Rect(x, y, w - 48f, 26f), text, selected ? _selected : _row);
            y += 30f;
        }

        y += 10f;
        GUI.Label(new Rect(x, y, w - 48f, 24f), "摇杆 ↑↓ / W S 选择", _hint);
        y += 26f;
        GUI.Label(new Rect(x, y, w - 48f, 24f), "绿键 开始      红键 关闭", _hint);
    }

    static void DrawPanel(Rect panel)
    {
        var old = GUI.color;
        GUI.color = new Color(0.03f, 0.04f, 0.06f, 0.92f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
