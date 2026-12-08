import io

p = r'Assets/Scripts/Km2RouteDirector.cs'
s = io.open(p, encoding='utf-8').read()


def sub(old, new, count=1):
    global s
    assert old in s, old[:80]
    s = s.replace(old, new, count)


# ---------- 1) 字段 ----------
sub('''    [Tooltip("练习场：教学结束后先让玩家自由开，按确认键再开始科目练习")]
    public bool freeRoamAfterTutorial;''',
'''    [Tooltip("练习场：教学结束后先让玩家自由开，按确认键再开始科目练习")]
    public bool freeRoamAfterTutorial;

    [Tooltip("练习场：教学结束后弹两个选项（回主菜单做专项训练 / 留在地图自由练）")]
    public bool choiceAfterTutorial;

    [Header("专项训练")]
    [Tooltip("训练场的结算改成「再次训练 / 记入成绩」，分数记到 Km2Records.SubjectBest")]
    public bool trainingMode;

    [Tooltip("专项键名，取 Km2Records.SubjectKeys：bay / parallel / slope / corner / curve")]
    public string trainingSubject;

    [Tooltip("结算面板上显示的科目名，留空则用场景里唯一一科的 title")]
    public string trainingTitle;''')

sub('''    bool _freeRoam;
    float _freeRoamAt;''',
'''    bool _freeRoam;
    float _freeRoamAt;
    bool _choice;            // 教学完成后那张二选一面板
    int _choiceSel;
    Rect _choiceA, _choiceB; // 鼠标点击用''')

# ---------- 2) 教学完成分支 ----------
sub('''        if (practiceMode)
        {
            // 教完先放玩家自己开一圈：不进关卡，按确认键才开始三科练习
            if (freeRoamAfterTutorial)''',
'''        if (practiceMode)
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
            if (freeRoamAfterTutorial)''')

# ---------- 3) Update 输入 ----------
sub('''        if (_freeRoam)
        {
            ResolveCar();''',
'''        if (_choice)
        {
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) _choiceSel = 0;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) _choiceSel = 1;
            if (Input.GetKeyDown(KeyCode.Escape)) { SceneManager.LoadScene("Menu"); return; }
            if (ConfirmPressed()) ChooseAfterTutorial(_choiceSel);
            return;
        }

        if (_freeRoam)
        {
            ResolveCar();''')

sub('''        // 成绩单阶段：不合格时可以按 Enter 重考
        if (_ended)
        {
            if (_score.Failed &&''',
'''        // 成绩单阶段：训练场 Enter = 再来一次、Esc = 记入成绩走人；考场不合格时 Enter = 重考
        if (_ended)
        {
            if (trainingMode)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) RestartExam();
                else if (Input.GetKeyDown(KeyCode.Escape)) SaveTrainingAndLeave();
                return;
            }
            if (_score.Failed &&''')

# ---------- 4) OnGUI ----------
sub('        if (_freeRoam) { DrawFreeRoamBanner(); return; }',
    '        if (_choice) { DrawChoicePanel(); return; }\n'
    '        if (_freeRoam) { DrawFreeRoamBanner(); return; }')

# ---------- 5) Finish：训练场走自己的结算 ----------
sub('''        // 练习场跑完一圈：不结算，提示一下再进正式考场
        if (practiceMode && !string.IsNullOrEmpty(examSceneName))''',
'''        // 专项训练：单科结束就出「再次训练 / 记入成绩」面板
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
        if (practiceMode && !string.IsNullOrEmpty(examSceneName))''')

# ---------- 6) 结算面板分流 ----------
sub('''    void DrawFinishScreen()
    {
        DrawPanel(new Rect(0f, 0f, _vw, _vh), new Color(0.02f, 0.03f, 0.04f, 0.70f));''',
'''    void DrawFinishScreen()
    {
        if (trainingMode) { DrawTrainingResult(); return; }

        DrawPanel(new Rect(0f, 0f, _vw, _vh), new Color(0.02f, 0.03f, 0.04f, 0.70f));''')

io.open(p, 'w', encoding='utf-8', newline='').write(s)
print('part 1 ok')
