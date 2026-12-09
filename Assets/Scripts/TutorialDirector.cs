using UnityEngine;

/// <summary>
/// 第一关 · 按键教学。
///
/// 不再考"从 A 点开到 B 点"，而是把摇杆和四个按键逐个讲一遍：
/// 挂挡 → 手刹 → 油门 → 方向 → 切视角 → 倒挡。
/// 每一步等玩家真的做出这个动作才进入下一步，只提示、不判罚。
/// 讲完自动把车交给科目二。
/// </summary>
public class TutorialDirector : MonoBehaviour
{
    /// <summary>教学跑完时触发。科目二流程订阅它，把车 TP 到考试路线起点。</summary>
    public static event System.Action Completed;

    public CarController car;
    public Transform startPoint;

    /// <summary>教学是否已经跑完。</summary>
    public bool IsComplete { get { return _done; } }

    struct LessonStep
    {
        public readonly string title;
        public readonly string text;
        public LessonStep(string title, string text)
        {
            this.title = title;
            this.text = text;
        }
    }

    // 场景里没有任何路点数据：整套课程写死在代码里，改文案只改这里。
    static readonly LessonStep[] Steps =
    {
        new LessonStep("挂 1 档 · 绿键",
            "按手柄绿色按键（键 3）或键盘 E = 挂前进挡。\n右上角仪表会从「N 空挡」变成「1 前进挡」。"),
        new LessonStep("松手刹 · 黄键",
            "上车时手刹是拉着的（右上角仪表显示「手刹」）。\n按黄键松开它，灯灭了车才会动。"),
        new LessonStep("油门 · 摇杆前推",
            "把摇杆向前推（键盘 W）= 给油。\n推多少给多少，起步轻推就行；往回拉是刹车（键盘 S）。"),
        new LessonStep("方向 · 摇杆左右",
            "摇杆向左/向右推（键盘 A / D）= 打方向。\n松手后车轮自动回正，方向盘不用自己回。"),
        new LessonStep("切视角 · 蓝键",
            "按蓝色按键（键 0）在「跟车视角 / 俯视视角」之间切换，键盘 Q 也行。"),
        new LessonStep("倒挡 · 红键",
            "先停稳，再按红色按键（键 9）或键盘 R = 挂 R 挡倒车。\n车速快的时候挂不进倒挡。"),
    };

    CarInput _input;
    int _step;
    float _hold;
    bool _done;
    int _conesHit;
    string _toast = "";
    float _toastUntil;
    float _lastConeVoice = -10f;

    // 玩家是否真的按过对应按键（用来区分"初始状态"和"做出动作"）
    bool _sawDrive;
    bool _sawReverse;
    bool _sawCamera;
    bool _handbrakeSeen;

    void OnEnable()
    {
        ConeKnock.Knocked += OnConeKnocked;
        ResolveInput();
    }

    void OnDisable()
    {
        ConeKnock.Knocked -= OnConeKnocked;
        if (_input != null) _input.OnAction -= OnCarAction;
        _input = null;
    }

    void ResolveInput()
    {
        if (_input == null && car != null) _input = car.GetComponent<CarInput>();
        if (_input == null) _input = FindObjectOfType<CarInput>();
        if (_input != null)
        {
            _input.OnAction -= OnCarAction;   // 防重复订阅
            _input.OnAction += OnCarAction;
        }
    }

    void OnCarAction(CarAction action)
    {
        switch (action)
        {
            case CarAction.Drive: _sawDrive = true; break;
            case CarAction.Reverse: _sawReverse = true; break;
            case CarAction.Camera: _sawCamera = true; break;
        }
    }

    void Start()
    {
        _step = 0;
        ShowToast("跟着左上角的提示，把每个按键都按一遍");
        AudioDirector.Say(VoiceLines.TutIntro);
        AudioDirector.Say(VoiceLines.TutorialStepKey(0));
    }

    void OnConeKnocked(ConeKnock cone)
    {
        _conesHit++;
        ShowToast("碰倒了 1 个锥桶（教学关不扣分，正式考试扣 10 分）");
        if (Time.time - _lastConeVoice > 2f)
        {
            _lastConeVoice = Time.time;
            AudioDirector.Say(VoiceLines.TutCone);
        }
    }

    void Update()
    {
        if (car == null) return;
        if (_input == null) ResolveInput();
        if (_done) return;

        switch (_step)
        {
            case 0: // 挂 1 档
                if (_sawDrive && car.Gear == DriveGear.Drive) Next();
                break;

            case 1: // 手刹：先按下去锁住，再按一次松开
                if (_input != null)
                {
                    if (_input.Handbrake) _handbrakeSeen = true;
                    else if (_handbrakeSeen) Next();
                }
                break;

            case 2: // 起步
                if (car.SpeedKmh > 3f) Next();
                break;

            case 3: // 方向
                if (_input != null)
                {
                    if (Mathf.Abs(_input.Steer) > 0.55f)
                    {
                        _hold += Time.deltaTime;
                        if (_hold > 0.2f) Next();
                    }
                    else
                    {
                        _hold = 0f;
                    }
                }
                break;

            case 4: // 切视角
                if (_sawCamera) Next();
                break;

            case 5: // 倒挡
                if (_sawReverse && car.Gear == DriveGear.Reverse) Next();
                break;
        }
    }

    void Next()
    {
        _hold = 0f;
        _step++;
        Debug.Log(string.Format("[TUT] 教学进度 {0}/{1} carPos={2} speed={3:F2}",
            _step, Steps.Length, car != null ? car.transform.position.ToString() : "-",
            car != null ? car.SpeedKmh : 0f));

        if (_step >= Steps.Length)
        {
            _done = true;
            ShowToast("教学完成！按键都认识了，接下来选下一站");
            AudioDirector.Say(VoiceLines.TutDone);
            if (Completed != null) Completed();
        }
        else
        {
            ShowToast("✓ 这一步过了：" + Steps[_step - 1].title);
            AudioDirector.Say(VoiceLines.TutorialStepKey(_step));
        }
    }

    void Restart()
    {
        _step = 0;
        _hold = 0f;
        _conesHit = 0;
        _done = false;
        _sawDrive = false;
        _sawReverse = false;
        _sawCamera = false;
        _handbrakeSeen = false;
        if (startPoint != null && car != null)
            car.ResetToPose(startPoint.position, startPoint.rotation);
        ShowToast("已回到起点，按键教学从头开始");
        AudioDirector.SayNow(VoiceLines.TutIntro);
    }

    /// <summary>选关菜单跳回第一关时调用：重置教学流程并把车放回起点。</summary>
    public void RestartFromMenu()
    {
        Restart();
    }

    /// <summary>给外部（比如跑出跑道回退）用的短提示。</summary>
    public void Toast(string message)
    {
        ShowToast(message);
    }

    void ShowToast(string message)
    {
        _toast = message;
        _toastUntil = Time.time + 2.5f;
    }

    // ---------------- HUD ----------------

    /// <summary>科目二接管后，第一关的 HUD 就不再画，避免两块卡片叠在一起。</summary>
    bool HandOverToExam()
    {
        return Km2RouteDirector.ExamActive || Km2RouteDirector.FreeRoamActive;
    }

    void OnGUI()
    {
        // 科目二接管后，第一关的 HUD 全部让位，避免两块面板重叠
        if (HandOverToExam()) return;

        // 暂停面板打开时也让位，别让任务卡压在面板下面
        if (PauseMenu.IsPaused) return;

        UiKit.Begin();
        float vw = UiKit.VW, vh = UiKit.VH;

        // ---- 顶部任务卡 ----
        float cardW = Mathf.Min(580f, vw - 24f - 292f);
        float cardH = 188f;
        Rect card = new Rect(24f, 24f, cardW, cardH);
        UiKit.Card(card, UiKit.Paper, UiKit.R, 0.26f);
        UiKit.Round(new Rect(card.x, card.y, cardW, 6f), UiKit.SignBlue, 3);
        UiKit.Round(new Rect(card.x, card.y, cardW, 14f), UiKit.SignBlue, 6);

        string header;
        string body;

        if (_done)
        {
            header = "按键教学 · 完成";
            body = "摇杆和四个按键都认识了。\n接下来跑一圈：倒车入库 → 侧方停车 → 半坡定点 → 直角转弯 → 曲线。";
        }
        else
        {
            var step = Steps[Mathf.Min(_step, Steps.Length - 1)];
            header = step.title;
            body = step.text;
        }

        float cx = card.x + 20f, cw = cardW - 40f;

        if (!_done)
            UiKit.Pill(new Rect(cx, card.y + 24f, 84f, 24f),
                       string.Format("{0} / {1}", _step + 1, Steps.Length),
                       UiKit.SignBlue, Color.white, UiKit.T2);

        UiKit.Label(new Rect(cx + (_done ? 0f : 96f), card.y + 22f, cw - (_done ? 0f : 96f), 28f),
                    header, UiKit.T5, UiKit.Ink, TextAnchor.MiddleLeft, true);

        // 正文行距也自己控（26px），和科目二的任务卡保持同一节奏
        UiKit.Lines(new Rect(cx, card.y + 62f, cw, 76f), body, UiKit.T4, UiKit.InkMid, 26f);

        // 步骤进度：六格，做完的是蓝的，当前这格是橙的
        float segW = (cw - (Steps.Length - 1) * 6f) / Steps.Length;
        for (int i = 0; i < Steps.Length; i++)
        {
            Color c = _done ? UiKit.SignBlue
                    : (i < _step ? UiKit.SignBlue : (i == _step ? UiKit.Cone : UiKit.PaperSunk));
            UiKit.Round(new Rect(cx + i * (segW + 6f), card.y + cardH - 20f, segW, 4f), c, 2);
        }

        // ---- 左下操作说明：贴到任务卡下面，把屏幕底部整条让给字幕 ----
        float helpW = Mathf.Min(540f, vw - 48f);
        string helpText = CarInputMap.HelpLines(_input);
        GUIStyle helpStyle = UiKit.Text(UiKit.T2, UiKit.InkMid, TextAnchor.UpperLeft, false, true);
        float textH = helpStyle.CalcHeight(new GUIContent(helpText), helpW - 40f);

        float helpH = 54f + textH + 16f;   // 标题 + 虚线 + 正文 + 底部留白，按内容自适应
        float helpY = card.y + cardH + 14f;
        if (helpY + helpH > vh - 90f) helpY = Mathf.Max(0f, vh - helpH - 90f);
        Rect help = new Rect(24f, helpY, helpW, helpH);
        UiKit.Card(help, UiKit.Paper, UiKit.R, 0.20f);

        UiKit.Label(new Rect(help.x + 20f, help.y + 14f, helpW - 40f, 22f), "操作",
                    UiKit.T3, UiKit.InkMid, TextAnchor.MiddleLeft, true);
        UiKit.Dash(new Rect(help.x + 20f, help.y + 42f, helpW - 40f, 2f), UiKit.Hair, 8f, 6f);
        UiKit.Label(new Rect(help.x + 20f, help.y + 54f, helpW - 40f, textH), helpText,
                    UiKit.T2, UiKit.InkMid, TextAnchor.UpperLeft, false, true);

        // ---- 右上仪表 ----
        if (car != null)
        {
            Rect dash = new Rect(vw - 24f - 268f, 24f, 268f, 176f);
            UiKit.Card(dash, UiKit.Paper, UiKit.R, 0.26f);

            float dx = dash.x + 22f, dw = dash.width - 44f;

            UiKit.Label(new Rect(dx, dash.y + 12f, 140f, 52f),
                        Mathf.RoundToInt(car.SpeedKmh).ToString(), UiKit.T7, UiKit.Ink, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(dx + 94f, dash.y + 38f, 90f, 20f), "km/h", UiKit.T3, UiKit.InkSoft);

            string gear = car.Gear == DriveGear.Reverse ? "R 倒挡"
                        : car.Gear == DriveGear.Neutral ? "N 空挡" : "1 前进挡";
            Color gearColor = car.Gear == DriveGear.Reverse ? UiKit.Cone
                            : car.Gear == DriveGear.Neutral ? UiKit.InkSoft : UiKit.SignBlue;
            UiKit.Pill(new Rect(dx, dash.y + 70f, 112f, 28f), gear, gearColor, Color.white, UiKit.T3);

            if (_input != null && _input.Handbrake)
                UiKit.Pill(new Rect(dx + 120f, dash.y + 70f, 78f, 28f), "手刹", UiKit.Fail, Color.white, UiKit.T3);

            UiKit.Label(new Rect(dx, dash.y + 106f, dw, 20f), "本机控制器", UiKit.T2, UiKit.InkSoft);
            UiKit.Label(new Rect(dx, dash.y + 128f, dw, 22f),
                        _input != null ? _input.CurrentProfileName : "未连接", UiKit.T3, UiKit.InkMid);
        }

        // ---- Toast ----
        if (Time.time < _toastUntil && !string.IsNullOrEmpty(_toast))
        {
            int size = UiKit.T5;
            float textW = UiKit.Width(_toast, size);
            if (textW > vw - 160f)
            {
                size = UiKit.T4;
                textW = UiKit.Width(_toast, size);
            }

            float tw = Mathf.Min(textW + 84f, vw - 60f);
            Rect box = new Rect((vw - tw) * 0.5f, vh * 0.70f, tw, 62f);
            UiKit.Card(box, UiKit.Paper, UiKit.R, 0.26f);
            UiKit.Round(new Rect(box.x, box.y + 12f, 4f, box.height - 24f), UiKit.Cone, 2);
            UiKit.Label(new Rect(box.x + 24f, box.y, tw - 44f, box.height), _toast,
                        size, UiKit.Ink, TextAnchor.MiddleCenter);
        }

        if (_done)
        {
            string sub = "接下来选择下一站";
            float tw = Mathf.Clamp(Mathf.Max(UiKit.Width("按键教学完成", UiKit.T6, true),
                                              UiKit.Width(sub, UiKit.T3)) + 96f,
                                   360f, vw - 60f);
            float th = 104f;
            Rect box = new Rect((vw - tw) * 0.5f, vh * 0.34f, tw, th);
            UiKit.Card(box, UiKit.Paper, 14, 0.32f);
            UiKit.Round(new Rect(box.x, box.y, tw, 6f), UiKit.Pass, 3);
            UiKit.Label(new Rect(box.x, box.y + 28f, tw, 36f), "按键教学完成",
                        UiKit.T6, UiKit.Pass, TextAnchor.MiddleCenter, true);
            UiKit.Label(new Rect(box.x, box.y + 70f, tw, 22f), sub,
                        UiKit.T3, UiKit.InkMid, TextAnchor.MiddleCenter);
        }
    }
}
