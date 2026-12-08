using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 主菜单：开始考试 / 五个专项训练 / 退出。
/// 支持鼠标点选，也支持键盘与手柄（W/S 或摇杆上下移动，回车 / 前进挡键确认）。
/// </summary>
public class GameMenu : MonoBehaviour
{
    public const string SceneMenu = "Menu";
    public const string SceneExam = "Km2_Exam";
    public const string SceneBay = "Train_BayReverse";
    public const string SceneParallel = "Train_ParallelPark";
    public const string SceneSlope = "Train_SlopeStop";
    public const string SceneCorner = "Train_RightAngle";
    public const string SceneCurve = "Train_CurveS";
    public const string ScenePractice = "Test";        // 教学 + 一圈练习，跑完自动进考场

    struct Item
    {
        public string label;
        public string note;
        public string scene;
        public bool primary;
        public bool quit;
        public bool locked;
        public bool challenge;
    }

    List<Item> _items = new List<Item>();

    void BuildItems()
    {
        _items.Clear();
        _items.Add(new Item { label = "新手教学 · 练习", note = "6 步按键教学 → 练习一圈 → 进考场", scene = ScenePractice });
        bool unlocked = Km2Records.AllSubjectsPassed;
        _items.Add(new Item
        {
            label = unlocked ? "开始考试" : "开始考试（未解锁）",
            note = unlocked ? "五项连考 · 倒车入库起" : ("五个专项都到 80 分才解锁 · 现在 " + Km2Records.SubjectsPassed() + "/" + Km2Records.SubjectKeys.Length),
            scene = SceneExam,
            primary = true,
            locked = !unlocked
        });
        _items.Add(new Item { label = "倒车入库", note = Km2Records.SubjectNote("bay"), scene = SceneBay });
        _items.Add(new Item { label = "侧方停车", note = Km2Records.SubjectNote("parallel"), scene = SceneParallel });
        _items.Add(new Item { label = "半坡定点停车", note = Km2Records.SubjectNote("slope"), scene = SceneSlope });
        _items.Add(new Item { label = "直角转弯", note = Km2Records.SubjectNote("corner"), scene = SceneCorner });
        _items.Add(new Item { label = "曲线行驶 S 弯", note = Km2Records.SubjectNote("curve"), scene = SceneCurve });

        if (Km2Records.ChallengeUnlocked)
        {
            int best = Km2Records.BestChallenge;
            _items.Add(new Item
            {
                label = "挑战模式",
                note = best > 0 ? ("严格规则 · 最高 " + best + " 分") : "严格规则 · 照搬真实科目二",
                scene = SceneExam,
                challenge = true
            });
        }

        _items.Add(new Item { label = "退出游戏", note = "", scene = null, quit = true });
    }

    int _sel = 1;          // 默认停在「开始考试」上
    string _toast;         // 点被锁住的项时的一句话提示
    float _toastUntil;
    int _fadeFrames;
    string _pendingScene;
    float _stickLatch;

    static readonly Dictionary<Color, Texture2D> TexCache = new Dictionary<Color, Texture2D>();

    static Texture2D Tex(Color c)
    {
        Texture2D t;
        if (TexCache.TryGetValue(c, out t) && t != null) return t;
        t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var px = new Color32[16];
        for (int i = 0; i < px.Length; i++) px[i] = c;
        t.SetPixels32(px);
        t.Apply();
        t.hideFlags = HideFlags.HideAndDontSave;
        TexCache[c] = t;
        return t;
    }

    static readonly Color Bg = new Color(0.055f, 0.063f, 0.075f, 1f);
    static readonly Color BgDeep = new Color(0.035f, 0.041f, 0.050f, 1f);
    static readonly Color Ink = new Color(0.93f, 0.94f, 0.95f, 1f);
    static readonly Color Muted = new Color(0.55f, 0.58f, 0.62f, 1f);
    static readonly Color Amber = new Color(0.91f, 0.70f, 0.24f, 1f);
    static readonly Color Panel = new Color(0.085f, 0.095f, 0.111f, 1f);
    static readonly Color PanelLine = new Color(0.16f, 0.18f, 0.21f, 1f);
    static readonly Color Btn = new Color(0.098f, 0.11f, 0.128f, 1f);
    static readonly Color BtnHot = new Color(0.16f, 0.18f, 0.21f, 1f);

    static GUIStyle _title, _sub, _kicker, _btn, _btnNote, _panelText, _panelHead, _foot, _num;

    static GUIStyle MakeStyle(int size, Color color, bool bold, TextAnchor anchor)
    {
        var s = new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            alignment = anchor,
            richText = false,
            clipping = TextClipping.Overflow,
            wordWrap = false
        };
        s.normal.textColor = color;
        if (bold) s.fontStyle = FontStyle.Bold;
        return s;
    }

    void BuildStyles()
    {
        if (_title != null) return;
        float k = Mathf.Max(0.7f, Screen.height / 900f);   // 以 900 高为基准缩放

        _kicker = MakeStyle(Mathf.RoundToInt(15 * k), Muted, false, TextAnchor.MiddleLeft);
        _title = MakeStyle(Mathf.RoundToInt(60 * k), Ink, true, TextAnchor.MiddleLeft);
        _sub = MakeStyle(Mathf.RoundToInt(24 * k), Amber, false, TextAnchor.MiddleLeft);
        _btn = MakeStyle(Mathf.RoundToInt(24 * k), Ink, true, TextAnchor.MiddleLeft);
        _btnNote = MakeStyle(Mathf.RoundToInt(15 * k), Muted, false, TextAnchor.MiddleRight);
        _panelHead = MakeStyle(Mathf.RoundToInt(18 * k), Amber, true, TextAnchor.MiddleLeft);
        _panelText = MakeStyle(Mathf.RoundToInt(16 * k), Ink, false, TextAnchor.UpperLeft);
        _foot = MakeStyle(Mathf.RoundToInt(13 * k), Muted, false, TextAnchor.MiddleLeft);
        _num = MakeStyle(Mathf.RoundToInt(15 * k), Muted, true, TextAnchor.MiddleCenter);
    }

    void Awake()
    {
        BuildItems();
    }

    void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (!string.IsNullOrEmpty(_pendingScene))
        {
            _fadeFrames++;
            if (_fadeFrames > 6) SceneManager.LoadScene(_pendingScene);
            return;
        }

        int dir = 0;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.Alpha2))
            dir = 1;
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Alpha1))
            dir = -1;

        float axis = 0f;
        try { axis = Input.GetAxisRaw("Stick Y"); } catch { axis = 0f; }
        bool stickDown = axis < -0.55f, stickUp = axis > 0.55f;
        if (_stickLatch <= 0f)
        {
            if (stickDown) { dir = 1; _stickLatch = 0.22f; }
            else if (stickUp) { dir = -1; _stickLatch = 0.22f; }
        }
        _stickLatch -= Time.deltaTime;

        if (dir != 0)
        {
            _sel = (_sel + dir + _items.Count) % _items.Count;
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            Activate(_sel);

        // 手柄：绿键（前进挡，键 3）确认
        if (Input.GetKeyDown((KeyCode)((int)KeyCode.JoystickButton0 + 3)))
            Activate(_sel);
    }

    void Activate(int i)
    {
        if (i < 0 || i >= _items.Count) return;
        var it = _items[i];
        if (it.quit)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            return;
        }
        if (string.IsNullOrEmpty(it.scene)) return;

        if (it.locked)
        {
            _toast = "先把五个专项都练到 80 分（现在 " + Km2Records.SubjectsPassed() + "/" + Km2Records.SubjectKeys.Length + "）";
            _toastUntil = Time.unscaledTime + 2.2f;
            return;
        }

        // 挑战模式靠这个静态字段跨场景传参，其它入口一律回到普通
        Km2RouteDirector.PendingDifficulty = it.challenge ? Km2Difficulty.Challenge : Km2Difficulty.Normal;

        _pendingScene = it.scene;
        _fadeFrames = 0;
    }

    void OnGUI()
    {
        BuildStyles();

        float W = Screen.width, H = Screen.height;
        GUI.DrawTexture(new Rect(0, 0, W, H), Tex(Bg));
        GUI.DrawTexture(new Rect(0, 0, W, H * 0.34f), Tex(BgDeep));

        float pad = W * 0.062f;
        float leftW = W * 0.40f;

        // ---- 左栏：标题 ----
        GUI.Label(new Rect(pad, H * 0.085f, leftW, H * 0.03f), "MET4332K · 互动游戏开发专题 · 自定义控制器", _kicker);
        GUI.Label(new Rect(pad, H * 0.125f, leftW, H * 0.09f), "《科目二》", _title);
        GUI.Label(new Rect(pad, H * 0.222f, leftW, H * 0.04f), "自定义控制器 · 考场模拟", _sub);

        GUI.DrawTexture(new Rect(pad, H * 0.283f, W * 0.052f, 4f), Tex(Amber));

        // 本地成绩摘要（PlayerPrefs：最高分 / 挑战解锁）
        GUI.Label(new Rect(pad, H * 0.300f, leftW, H * 0.026f), Km2Records.Summary(), _foot);

        // ---- 左栏：菜单项 ----
        float top = H * 0.335f;
        float gap = H * 0.0115f;
        float avail = H * 0.885f - top;
        int n = Mathf.Max(1, _items.Count);
        float bh = Mathf.Min(H * 0.068f, (avail - (n - 1) * gap) / n);

        for (int i = 0; i < _items.Count; i++)
        {
            var it = _items[i];
            var r = new Rect(pad, top + i * (bh + gap), leftW, bh);
            bool hover = r.Contains(Event.current.mousePosition);
            if (hover && _sel != i) _sel = i;

            bool hot = _sel == i;
            bool locked = it.locked;

            Color bg;
            if (locked) bg = hot ? new Color(0.14f, 0.15f, 0.17f, 1f) : new Color(0.09f, 0.10f, 0.115f, 1f);
            else if (it.primary) bg = hot ? new Color(0.98f, 0.78f, 0.34f) : Amber;
            else bg = hot ? BtnHot : Btn;

            Color fg;
            if (locked) fg = new Color(0.52f, 0.55f, 0.60f);
            else if (it.primary) fg = new Color(0.09f, 0.10f, 0.12f);
            else fg = Ink;

            GUI.DrawTexture(r, Tex(bg));
            if (!it.primary || locked)
                GUI.DrawTexture(new Rect(r.x, r.y, 4f, r.height),
                    Tex(locked ? new Color(0.28f, 0.30f, 0.34f) : (hot ? Amber : PanelLine)));

            var labelStyle = _btn;
            var old = labelStyle.normal.textColor;
            labelStyle.normal.textColor = fg;
            GUI.Label(new Rect(r.x + 22f, r.y, r.width - 44f, r.height), it.label, labelStyle);
            labelStyle.normal.textColor = old;

            if (!string.IsNullOrEmpty(it.note))
            {
                var ns = _btnNote;
                var oldN = ns.normal.textColor;
                ns.normal.textColor = locked ? new Color(0.58f, 0.60f, 0.64f)
                                    : (it.primary ? new Color(0.25f, 0.22f, 0.12f) : Muted);
                GUI.Label(new Rect(r.x + 22f, r.y, r.width - 44f, r.height), it.note, ns);
                ns.normal.textColor = oldN;
            }

            if (hot && Event.current.type == EventType.MouseDown && hover)
            {
                Activate(i);
                Event.current.Use();
            }
        }

        // ---- 右栏：操作提示 ----
        float px = W * 0.475f, py = H * 0.335f, pw = W * 0.475f, ph = H * 0.50f;
        GUI.DrawTexture(new Rect(px, py, pw, ph), Tex(Panel));
        GUI.DrawTexture(new Rect(px, py, pw, 2f), Tex(Amber));

        float tx = px + 26f, ty = py + 22f;
        GUI.Label(new Rect(tx, ty, pw - 52f, 26f), "操作提示", _panelHead);
        ty += 38f;

        string[] lines =
        {
            "摇杆　　推 = 油门　　拉 = 刹车",
            "绿键　　前进挡（1 挡）",
            "红键　　倒挡（R 挡）",
            "黄键　　手刹（锁定）",
            "蓝键　　切换视角",
            "键盘　　W / S 油门刹车，A / D 方向",
            "　　　　R 倒挡，1 前进挡，空格 手刹，Q 视角",
            "　　",
            "菜单　　↑ ↓ 选择　　回车 / 绿键 确认",
            "场内　　Esc 暂停　（继续 / 重开 / 回菜单）",
            "　　　　长按绿键 1.2 秒 也能暂停"
        };
        for (int i = 0; i < lines.Length; i++)
            GUI.Label(new Rect(tx, ty + i * 26f, pw - 52f, 26f), lines[i], _panelText);

        // ---- 底部 ----
        GUI.DrawTexture(new Rect(0, H - H * 0.075f, W, 1f), Tex(PanelLine));
        GUI.Label(new Rect(pad, H - H * 0.062f, W * 0.7f, H * 0.04f),
            "丁晓铭 250433319　·　赵祉寒 250441774　·　陈屹航 250446063　·　方杉泰 250444229", _foot);
        GUI.Label(new Rect(W - pad - 260f, H - H * 0.062f, 260f, H * 0.04f),
            "2026 年 12 月　v1.0", MakeStyle(Mathf.RoundToInt(13 * Mathf.Max(0.7f, Screen.height / 900f)), Muted, false, TextAnchor.MiddleRight));

        // 一句话提示（点未解锁的「开始考试」时出现）
        if (!string.IsNullOrEmpty(_toast) && Time.unscaledTime < _toastUntil)
        {
            float tw = Mathf.Min(W * 0.6f, 620f);
            float th = Mathf.Max(34f, H * 0.05f);
            Rect box = new Rect((W - tw) * 0.5f, H - H * 0.075f - th - 12f, tw, th);
            GUI.DrawTexture(box, Tex(new Color(0.09f, 0.10f, 0.12f, 0.95f)));
            GUI.DrawTexture(new Rect(box.x, box.y, 4f, box.height), Tex(Amber));
            GUI.Label(new Rect(box.x + 14f, box.y, box.width - 24f, box.height), _toast,
                MakeStyle(Mathf.RoundToInt(15 * Mathf.Max(0.7f, Screen.height / 900f)), Ink, false, TextAnchor.MiddleLeft));
        }

        // 转场遮罩
        if (!string.IsNullOrEmpty(_pendingScene))
        {
            float a = Mathf.Clamp01(_fadeFrames / 6f);
            var c = BgDeep;
            c.a = a;
            GUI.DrawTexture(new Rect(0, 0, W, H), Tex(c));
        }
    }
}
