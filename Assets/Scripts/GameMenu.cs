using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 主菜单：开始考试 / 五个专项训练 / 退出。
/// 支持鼠标点选，也支持键盘与手柄（W/S 或摇杆上下移动，回车 / 前进挡键确认）。
///
/// 视觉走「考场指示牌」一路：左侧一块交通标志蓝的牌子上写科目名，
/// 中间是专项达标进度，右侧是纸白的科目清单，主操作只有一个（锥桶橙实心）。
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
        public string right;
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
        _items.Add(new Item
        {
            label = "新手教学 · 练习",
            note = "6 步按键教学 → 练习一圈 → 进考场",
            right = "推荐",
            scene = ScenePractice
        });
        bool unlocked = Km2Records.AllSubjectsPassed;
        _items.Add(new Item
        {
            label = unlocked ? "开始考试" : "开始考试（未解锁）",
            note = unlocked ? "五项连考 · 倒车入库起" : ("五个专项都到 80 分才解锁 · 现在 " + Km2Records.SubjectsPassed() + "/" + Km2Records.SubjectKeys.Length),
            right = unlocked ? "可考" : "未解锁",
            scene = SceneExam,
            primary = true,
            locked = !unlocked
        });
        _items.Add(new Item { label = "倒车入库", note = "倒进库位，车身摆正", right = SubjectRight("bay"), scene = SceneBay });
        _items.Add(new Item { label = "侧方停车", note = "倒入车位，四角在线内", right = SubjectRight("parallel"), scene = SceneParallel });
        _items.Add(new Item { label = "半坡定点停车", note = "定点停稳，按时起步", right = SubjectRight("slope"), scene = SceneSlope });
        _items.Add(new Item { label = "直角转弯", note = "贴外侧通过直角弯", right = SubjectRight("corner"), scene = SceneCorner });
        _items.Add(new Item { label = "曲线行驶 S 弯", note = "低速沿 S 弯通过", right = SubjectRight("curve"), scene = SceneCurve });

        if (Km2Records.ChallengeUnlocked)
        {
            _items.Add(new Item
            {
                label = "挑战模式",
                note = "严格规则 · 照搬真实科目二",
                right = Km2Records.BestChallenge > 0 ? Km2Records.BestChallenge + " 分" : "已解锁",
                scene = SceneExam,
                challenge = true
            });
        }

        _items.Add(new Item { label = "退出游戏", note = "", right = "", scene = null, quit = true });
    }

    static string SubjectRight(string key)
    {
        int best = Km2Records.SubjectBest(key);
        return best > 0 ? best + " 分" : "未练";
    }

    int _sel = 0;          // 默认停在当前最该做的那一项（见 SelectDefault）
    string _toast;         // 点被锁住的项时的一句话提示
    float _toastUntil;
    int _fadeFrames;
    string _pendingScene;
    float _stickLatch;
    bool _stickArmed = true;   // 摇杆必须回中才算下一次，按住不连跳

    void Awake()
    {
        BuildItems();
        SelectDefault();
    }

    /// <summary>默认选中：主操作解锁了就停在它上面，否则停在第一项可点的（新手教学），
    /// 不让光标一开机就落在灰行上。</summary>
    void SelectDefault()
    {
        for (int i = 0; i < _items.Count; i++)
            if (_items[i].primary && !_items[i].locked) { _sel = i; return; }

        for (int i = 0; i < _items.Count; i++)
            if (!_items[i].locked && !_items[i].quit) { _sel = i; return; }

        _sel = 0;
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
        // 这块板的 Stick Y：往上推是负值（和 CarInput 里 invertThrottle 是同一件事），
        // 所以「轴值小于 0 = 往上」。之前写反了，主菜单才会「往上拨却往下走」。
        bool stickUp = axis < -0.55f, stickDown = axis > 0.55f;
        if (Mathf.Abs(axis) < 0.30f) _stickArmed = true;     // 回中后重新上膛
        if (_stickLatch <= 0f && _stickArmed)
        {
            if (stickUp) { dir = -1; _stickLatch = 0.26f; _stickArmed = false; }
            else if (stickDown) { dir = 1; _stickLatch = 0.26f; _stickArmed = false; }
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

    // ---------------- 界面 ----------------

    void OnGUI()
    {
        UiKit.Begin();
        float vw = UiKit.VW, vh = UiKit.VH;

        // ---- 背景：深墨底 + 两处柔光，避免整屏死黑 ----
        UiKit.Grad(new Rect(0f, 0f, vw, vh), UiKit.Hex("131C27"), UiKit.Hex("070B10"));
        UiKit.Glow(new Rect(vw * 0.50f, -vh * 0.46f, vh * 1.40f, vh * 1.40f),
                   new Color(0.12f, 0.36f, 0.54f, 0.30f));
        UiKit.Glow(new Rect(-vh * 0.35f, vh * 0.52f, vh * 0.95f, vh * 0.95f),
                   new Color(0.92f, 0.46f, 0.18f, 0.10f));

        // ---- 三栏布局：指示牌 + 考试进度 + 科目清单，整块在屏幕里居中 ----
        const float signW = 420f, opsW = 420f, listW = 520f, gap = 24f, progressW = 300f;
        const float opsH = 330f;
        bool showProgress = vw >= 1400f;
        float contentW = signW + gap + (showProgress ? progressW + gap : 80f) + listW;
        float leftX = Mathf.Max(40f, (vw - contentW) * 0.5f);
        float rightX = leftX + contentW - listW;

        float gapY = 8f;
        int n = Mathf.Max(1, _items.Count);
        float bh = 68f;
        float listH = n * (bh + gapY) + 28f;
        float leftH = 236f + 62f + opsH;
        float contentH = Mathf.Max(leftH, listH);
        // 入场：整块从下方 12px 抬上来（unscaledTime，切场景前也不会卡住）
        float rise = (1f - UiKit.Eased("menu-in", 1f, 6f, 0f)) * 12f;
        float top = Mathf.Max(32f, (vh - contentH) * 0.5f) + rise;

        // ================= 左栏：指示牌 =================
        Rect sign = new Rect(leftX, top, signW, 236f);
        UiKit.Shadow(sign, 14, 0.60f);
        UiKit.Round(sign, UiKit.SignBlue, 14);
        UiKit.Round(new Rect(sign.x + 7f, sign.y + 7f, sign.width - 14f, sign.height - 14f), Color.white, 10);
        UiKit.Round(new Rect(sign.x + 10f, sign.y + 10f, sign.width - 20f, sign.height - 20f), UiKit.SignBlue, 9);

        UiKit.Label(new Rect(sign.x, sign.y + 44f, sign.width, 72f), "科目二",
                    UiKit.T8, Color.white, TextAnchor.MiddleCenter, true);
        UiKit.Label(new Rect(sign.x, sign.y + 120f, sign.width, 28f), "自定义控制器 · 考场模拟",
                    UiKit.T4, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleCenter);
        UiKit.Label(new Rect(sign.x + 20f, sign.y + 156f, sign.width - 40f, 24f),
                    "倒车入库 · 侧方停车 · 半坡定点 · 直角转弯 · 曲线",
                    UiKit.T3, new Color(1f, 1f, 1f, 0.62f), TextAnchor.MiddleCenter);

        // ---- 左栏：一句引导 ----
        // 这里原本放「专项训练 0/5 达标」，和中间的进度卡完全重复；
        // 换成一句「下一步该点哪」，顺便解释右侧列表的默认选中项为什么是它。
        float summaryY = sign.yMax + 16f;
        UiKit.Dash(new Rect(leftX, summaryY, signW, 2f), new Color(1f, 1f, 1f, 0.14f));
        bool examOpen = Km2Records.AllSubjectsPassed;
        UiKit.Pill(new Rect(leftX, summaryY + 11f, 64f, 24f), "推荐", UiKit.Cone, Color.white, UiKit.T2);
        UiKit.Label(new Rect(leftX + 76f, summaryY + 9f, signW - 76f, 28f),
                    examOpen ? "五项都过了，直接开考" : "先走一遍新手教学，跑完直接进考场",
                    UiKit.T3, new Color(1f, 1f, 1f, 0.66f));

        Rect ops = new Rect(leftX, summaryY + 46f, opsW, opsH);
        UiKit.Card(ops, UiKit.Paper, UiKit.R, 0.22f);

        float ox = ops.x + 22f, oy = ops.y + 18f, ow = ops.width - 44f;
        UiKit.Label(new Rect(ox, oy, ow, 24f), "操作提示", UiKit.T4, UiKit.InkMid, TextAnchor.MiddleLeft, true);
        UiKit.Dash(new Rect(ox, oy + 32f, ow, 2f), UiKit.Hair, 8f, 6f);

        float rowY = ops.y + 64f;
        const float rowH = 36f;

        UiKit.Label(new Rect(ox, rowY, 56f, rowH), "摇杆", UiKit.T4, UiKit.InkSoft);
        UiKit.Label(new Rect(ox + 62f, rowY, ow - 62f, rowH), "推 油门 · 拉 刹车 · 左右 方向", UiKit.T4, UiKit.Ink);
        rowY += rowH;

        string[][] btns =
        {
            new[] { "绿键", "前进挡（1 挡）" },
            new[] { "红键", "倒挡（R 挡）" },
            new[] { "黄键", "手刹" },
            new[] { "蓝键", "切换视角" },
        };
        Color[] cols = { UiKit.BtnGreen, UiKit.BtnRed, UiKit.BtnYellow, UiKit.BtnBlue };
        for (int i = 0; i < btns.Length; i++)
        {
            UiKit.PillDot(new Rect(ox, rowY + 5f, 92f, 28f), cols[i], btns[i][0], UiKit.PaperSunk, UiKit.Ink, UiKit.T3);
            UiKit.Label(new Rect(ox + 102f, rowY, ow - 102f, rowH), btns[i][1], UiKit.T4, UiKit.Ink);
            rowY += rowH;
        }

        UiKit.Label(new Rect(ox, rowY, 56f, rowH), "键盘", UiKit.T4, UiKit.InkSoft);
        UiKit.Label(new Rect(ox + 62f, rowY - 2f, ow - 62f, 22f), "W / S 油门刹车 · A / D 方向", UiKit.T3, UiKit.Ink);
        UiKit.Label(new Rect(ox + 62f, rowY + 20f, ow - 62f, 22f), "E 前进 · R 倒挡 · 空格 手刹 · Q 视角", UiKit.T3, UiKit.InkMid);

        UiKit.Label(new Rect(ox, ops.yMax - 36f, ow, 20f),
                    "手柄 绿+红 长按 = 练习选关", UiKit.T2, UiKit.InkSoft);

        // ================= 中栏：专项达标进度 =================
        if (showProgress)
            DrawProgressCard(new Rect(leftX + signW + gap, top, progressW, leftH));

        // ================= 右栏：科目清单 =================
        // 状态胶囊统一列宽（取全表最宽的一条），右侧才齐
        float rightColW = 0f;
        for (int i = 0; i < _items.Count; i++)
        {
            var t = _items[i];
            if (string.IsNullOrEmpty(t.right)) continue;
            rightColW = Mathf.Max(rightColW, UiKit.Width(t.right, UiKit.T1, true) + 30f);
        }

        for (int i = 0; i < _items.Count; i++)
        {
            var it = _items[i];
            var r = new Rect(rightX, top + i * (bh + gapY), listW, bh);
            bool hover = r.Contains(Event.current.mousePosition);
            if (hover && _sel != i) _sel = i;

            // 右侧状态胶囊的颜色按语义给：推荐=橙、已达标=绿、锁住/未练=灰
            Color? tint;
            if (it.primary && !it.locked) tint = _sel == i ? Color.white : UiKit.Cone;
            else if (it.right == "推荐") tint = UiKit.Cone;
            else if (!string.IsNullOrEmpty(it.right) && it.right.EndsWith("分")) tint = UiKit.Pass;
            else tint = UiKit.InkSoft;

            if (UiKit.Row(r, it.label, it.note, _sel == i, it.primary, it.locked,
                          (i + 1).ToString("00"), it.right, tint, rightColW))
            {
                Activate(i);
                Event.current.Use();
            }
        }

        // 键位提示：键帽 + 说明，比一行灰字好认
        float hy = top + n * (bh + gapY) + 10f;
        float kw = UiKit.Keys(rightX, hy, new[] { "↑ ↓", "摇杆" }, "选择",
                              null, null, null, new Color(1f, 1f, 1f, 0.42f));
        UiKit.Keys(rightX + kw + 22f, hy, new[] { "回车", "绿键" }, "确认",
                   new Color(1f, 1f, 1f, 0.14f), new Color(1f, 1f, 1f, 0.85f), null,
                   new Color(1f, 1f, 1f, 0.42f));

        // ================= 页脚 =================
        UiKit.Dash(new Rect(leftX, vh - 30f, contentW, 1f), new Color(1f, 1f, 1f, 0.10f));
        UiKit.Label(new Rect(rightX + listW - 300f, vh - 22f, 300f, 20f), "2026 年 12 月　v1.0",
                    UiKit.T2, new Color(1f, 1f, 1f, 0.34f), TextAnchor.MiddleRight);

        // ================= 提示与转场 =================
        if (!string.IsNullOrEmpty(_toast) && Time.unscaledTime < _toastUntil)
        {
            int size = UiKit.T4;
            float textW = UiKit.Width(_toast, size);
            float tw = Mathf.Min(textW + 64f, vw - 80f);
            float th = 58f;
            Rect box = new Rect((vw - tw) * 0.5f, vh - 180f, tw, th);
            UiKit.Card(box, UiKit.Paper, UiKit.R, 0.30f);
            UiKit.Round(new Rect(box.x, box.y + 12f, 4f, th - 24f), UiKit.Warn, 2);
            UiKit.Label(new Rect(box.x + 22f, box.y, tw - 40f, th), _toast, size, UiKit.Ink, TextAnchor.MiddleLeft, false);
        }

        if (!string.IsNullOrEmpty(_pendingScene))
        {
            float a = Mathf.Clamp01(_fadeFrames / 6f);
            UiKit.Fill(new Rect(0f, 0f, vw, vh), new Color(0.03f, 0.05f, 0.07f, a));
        }
    }

    /// <summary>中间栏：五项专项的达标进度 + 正式考试 / 挑战模式状态。</summary>
    void DrawProgressCard(Rect card)
    {
        UiKit.Card(card, UiKit.Paper, 14, 0.22f);

        // 蓝色头部：覆盖整张卡的顶边，先画圆角顶，再用方角补齐，避免顶部露出一条白边
        Rect hdr = new Rect(card.x - 1f, card.y - 1f, card.width + 2f, 58f);
        UiKit.Round(new Rect(hdr.x, hdr.y, hdr.width, 32f), UiKit.SignBlue, 15);
        UiKit.Fill(new Rect(hdr.x, hdr.y + 16f, hdr.width, hdr.height - 16f), UiKit.SignBlue);

        float x = card.x + 22f, w = card.width - 44f;
        UiKit.Label(new Rect(x, card.y + 8f, w, 30f), "考试进度",
                    UiKit.T5, Color.white, TextAnchor.MiddleLeft, true);
        UiKit.Label(new Rect(x, card.y + 34f, w, 18f), "五项专项 · 每项 80 分达标",
                    UiKit.T2, new Color(1f, 1f, 1f, 0.82f));

        int passed = Km2Records.SubjectsPassed();
        float y = card.y + 74f;

        // 五段进度：走过的、当前的、没到的一眼分得开（比一根细线看得清）
        UiKit.Stepper(new Rect(x, y, w, 6f), Km2Records.SubjectKeys.Length, passed);
        y += 22f;

        for (int i = 0; i < Km2Records.SubjectKeys.Length; i++)
        {
            int best = Km2Records.SubjectBest(Km2Records.SubjectKeys[i]);
            bool ok = best >= Km2Records.SubjectPassScore;
            Color c = ok ? UiKit.Pass : (best > 0 ? UiKit.Warn : UiKit.Hair);

            UiKit.Dot(new Rect(x, y + 15f, 10f, 10f), c);
            UiKit.Label(new Rect(x + 20f, y, w - 84f, 34f),
                        Km2Records.SubjectNames[i], UiKit.T4, ok ? UiKit.Ink : UiKit.InkMid);
            UiKit.Label(new Rect(x + w - 64f, y, 64f, 34f),
                        ok || best > 0 ? best + " 分" : "未练",
                        UiKit.T3, c, TextAnchor.MiddleRight, true);
            y += 50f;
        }

        UiKit.Dash(new Rect(x, y + 2f, w, 1f), UiKit.Hair, 8f, 6f);
        y += 18f;

        bool unlocked = Km2Records.AllSubjectsPassed;
        UiKit.Label(new Rect(x, y, 110f, 26f), "正式考试", UiKit.T3, UiKit.InkSoft);
        UiKit.Label(new Rect(x + 110f, y, w - 110f, 26f),
                    unlocked ? "已解锁" : (passed + "/5 达标"),
                    UiKit.T3, unlocked ? UiKit.Pass : UiKit.Fail, TextAnchor.MiddleRight, true);
        y += 36f;

        UiKit.Label(new Rect(x, y, 110f, 26f), "挑战模式", UiKit.T3, UiKit.InkSoft);
        string challenge = Km2Records.ChallengeUnlocked
            ? (Km2Records.BestChallenge > 0 ? "最高 " + Km2Records.BestChallenge + " 分" : "已解锁")
            : "考试通过后解锁";
        UiKit.Label(new Rect(x + 110f, y, w - 110f, 26f),
                    challenge, UiKit.T3,
                    Km2Records.ChallengeUnlocked ? UiKit.Pass : UiKit.InkSoft,
                    TextAnchor.MiddleRight, Km2Records.ChallengeUnlocked);

        // 底部大数字，把中栏下半段填满
        y += 46f;
        UiKit.Label(new Rect(x, y, w, 20f), "已达标", UiKit.T2, UiKit.InkSoft);
        UiKit.Num(new Rect(x, y + 18f, w, 54f), passed + " / " + Km2Records.SubjectKeys.Length,
                  UiKit.T7 + 2, UiKit.SignBlue, TextAnchor.MiddleLeft, true);

        UiKit.Label(new Rect(x, card.yMax - 34f, w, 20f), "成绩保存在本机", UiKit.T2, UiKit.InkSoft);
    }
}
