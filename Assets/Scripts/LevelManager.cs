using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 测试用选关管理器：让测试时不用从头跑，直接跳到想测的关卡。
///
/// 城市练习场是自由选关：任何时候直接按数字即可。
///   0      → 第一关（按键教学）
///   1..5   → 科目二对应科目（1倒车入库 2侧方 3坡道 4直角 5曲线）
/// 正式考场里数字键默认不生效，避免误跳（按 ` 打开菜单后才响应）。
///
/// 数字键和驾驶键不冲突：前进挡已经从 1 改到 E。
///
/// 纯测试工具，正式打包时可在场景里禁用本组件（或由构建脚本剔除）。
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

    bool _menuVisible;

    void OnEnable()
    {
        Resolve();
    }

    void Resolve()
    {
        if (tutorial == null) tutorial = FindObjectOfType<TutorialDirector>();
        if (exam == null) exam = FindObjectOfType<Km2RouteDirector>();
    }

    void Update()
    {
#if UNITY_EDITOR
        UpdateDebugKeys();
#endif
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

    GUIStyle _title, _row, _key;

    void EnsureStyles()
    {
        if (_title != null) return;
        _title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
        _title.normal.textColor = new Color(1f, 0.93f, 0.82f);
        _row = new GUIStyle(GUI.skin.label) { fontSize = 18 };
        _row.normal.textColor = Color.white;
        _key = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
        _key.normal.textColor = new Color(0.55f, 1f, 0.55f);
    }

    void OnGUI()
    {
        if (!_menuVisible) return;
        EnsureStyles();

        float w = 360f, h = 326f;
        Rect panel = new Rect(24f, 24f, w, h);
        var old = GUI.color;
        GUI.color = new Color(0.03f, 0.04f, 0.06f, 0.90f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = old;

        float x = panel.x + 18f, y = panel.y + 14f;
        GUI.Label(new Rect(x, y, w - 36f, 30f), "选关（测试用）", _title);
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
}
