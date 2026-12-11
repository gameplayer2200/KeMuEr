import io

p = "Assets/Scripts/Km2RouteDirector.cs"
s = io.open(p, encoding="utf-8").read()


def sub(old, new, count=1):
    global s
    assert old in s, old[:100]
    s = s.replace(old, new, count)


# ---------- 1) 状态字段 ----------
sub('''    float _choiceStickLatch; // 摇杆一格一格切，防连跳''',
'''    float _choiceStickLatch; // 摇杆一格一格切，防连跳
    float _uiLatch;          // 结算面板的摇杆锁存
    int _trainSel;           // 训练结算：0 再次训练 / 1 记入成绩
    int _finishSel;          // 考试结算：0 左边动作 / 1 返回菜单''')

# ---------- 2) 手柄小工具 ----------
sub('''    bool ConfirmPressed()''',
'''    /// <summary>手柄上的某个动作键这一帧是否按下（没有硬件时返回 false）。</summary>
    bool JoyDown(CarAction action)
    {
        CarInput ci = car != null ? car.GetComponent<CarInput>() : null;
        if (ci == null) return false;
        int idx = ci.GetButtonIndex(action);
        if (idx < 0) return false;
        try { return Input.GetKeyDown((KeyCode)((int)KeyCode.JoystickButton0 + idx)); }
        catch { return false; }
    }

    /// <summary>面板里用摇杆上下挪光标：上推 = 上一项，下拉 = 下一项，带锁存不连跳。</summary>
    void NavGroup(int count, ref int sel)
    {
        if (count <= 1) return;
        CarInput ci = car != null ? car.GetComponent<CarInput>() : null;
        if (ci == null) return;

        if (_uiLatch > 0f) { _uiLatch -= Time.unscaledDeltaTime; return; }
        if (ci.Throttle > 0.55f) { sel = (sel - 1 + count) % count; _uiLatch = 0.25f; }
        else if (ci.Brake > 0.55f) { sel = (sel + 1) % count; _uiLatch = 0.25f; }
    }

    bool ConfirmPressed()''')

# ---------- 3) 结算阶段的输入：训练结算 + 考试结算都支持摇杆/绿键/红键 ----------
sub('''        // 成绩单阶段：训练场 Enter = 再来一次、Esc = 记入成绩走人；考场不合格时 Enter = 重考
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
        }''',
'''        // 成绩单阶段：都能用摇杆挪光标 + 绿键确认 + 红键返回
        if (_ended)
        {
            if (trainingMode)
            {
                NavGroup(2, ref _trainSel);

                bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
                bool back = Input.GetKeyDown(KeyCode.Escape) || JoyDown(CarAction.Reverse);
                if (enter) _trainSel = 0;

                if (back) { SaveTrainingAndLeave(); return; }
                if (enter || JoyDown(CarAction.Drive))
                {
                    if (_trainSel == 0) RestartExam();
                    else SaveTrainingAndLeave();
                }
                return;
            }

            NavGroup(2, ref _finishSel);

            bool enter2 = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            bool back2 = Input.GetKeyDown(KeyCode.Escape) || JoyDown(CarAction.Reverse);
            if (enter2) _finishSel = 0;

            if (back2 || (_finishSel == 1 && JoyDown(CarAction.Drive)))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("Menu");
                return;
            }
            if (enter2 || JoyDown(CarAction.Drive))
            {
                if (_score.Failed) RestartExam();
                else if (!IsChallenge) StartChallenge();
                else
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene("Menu");
                }
            }
            return;
        }''')

# ---------- 4) 训练结算的两个按钮：按 _trainSel 高亮 ----------
sub('''        if (UiKit.Button(btnA, "再次训练（Enter）", true, Hot(btnA), UiKit.T3)) RestartExam();
        if (UiKit.Button(btnB, "记入成绩（Esc）", false, Hot(btnB), UiKit.T3)) SaveTrainingAndLeave();''',
'''        if (UiKit.Button(btnA, "再次训练（Enter / 绿键）", _trainSel == 0, _trainSel == 0, UiKit.T3)) RestartExam();
        if (UiKit.Button(btnB, "记入成绩（Esc / 红键）", _trainSel == 1, _trainSel == 1, UiKit.T3)) SaveTrainingAndLeave();''')

# ---------- 5) 考试结算的两个按钮：谁选中谁橙 ----------
sub('''        if (_score.Failed)
        {
            if (UiKit.Button(btnA, "重新开始（Enter）", true, Hot(btnA), UiKit.T3)) RestartExam();
        }
        else if (!IsChallenge)
        {
            // 普通模式通关 → 解锁挑战模式（真实科目二规则）
            if (UiKit.Button(btnA, "挑战模式 · 严格规则", true, Hot(btnA), UiKit.T3)) StartChallenge();
        }
        else
        {
            UiKit.Label(btnA, "挑战模式完成", UiKit.T3, UiKit.Pass, TextAnchor.MiddleCenter, true);
        }

        if (UiKit.Button(btnB, "返回菜单（Esc）", false, Hot(btnB), UiKit.T3))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Menu");
        }''',
'''        bool aHot = _finishSel == 0, bHot = _finishSel == 1;

        if (_score.Failed)
        {
            if (UiKit.Button(btnA, "重新开始（Enter / 绿键）", aHot, aHot, UiKit.T3)) RestartExam();
        }
        else if (!IsChallenge)
        {
            // 普通模式通关 → 解锁挑战模式（真实科目二规则）
            if (UiKit.Button(btnA, "挑战模式 · 严格规则", aHot, aHot, UiKit.T3)) StartChallenge();
        }
        else
        {
            UiKit.Label(btnA, "挑战模式完成", UiKit.T3, UiKit.Pass, TextAnchor.MiddleCenter, true);
        }

        if (UiKit.Button(btnB, "返回菜单（Esc / 红键）", bHot, bHot, UiKit.T3))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Menu");
        }''')

# ---------- 6) 二选一面板：红键也当返回菜单 ----------
sub('''            if (Input.GetKeyDown(KeyCode.Escape)) { SceneManager.LoadScene("Menu"); return; }
            if (ConfirmPressed()) ChooseAfterTutorial(_choiceSel);''',
'''            if (Input.GetKeyDown(KeyCode.Escape) || JoyDown(CarAction.Reverse))
            {
                SceneManager.LoadScene("Menu");
                return;
            }
            if (ConfirmPressed()) ChooseAfterTutorial(_choiceSel);''')

io.open(p, "w", encoding="utf-8", newline="").write(s)
print("panels bound to controller")
