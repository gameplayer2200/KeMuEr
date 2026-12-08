import io

p = r'Assets/Scripts/Km2RouteDirector.cs'
s = io.open(p, encoding='utf-8').read()

anchor = '    void DrawFinishScreen()'
assert anchor in s

methods = '''    /// <summary>教学完成后的二选一：0 = 回主菜单做专项训练，1 = 留在地图自由练。</summary>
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

        var btn = new GUIStyle(GUI.skin.button) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
        float by = card.y + 112f;
        _choiceA = new Rect(card.x + 40f, by, card.width - 80f, 52f);
        _choiceB = new Rect(card.x + 40f, by + 66f, card.width - 80f, 52f);

        var on = new GUIStyle(btn);
        on.normal.textColor = new Color(1f, 0.92f, 0.72f);
        var off = new GUIStyle(btn);
        off.normal.textColor = new Color(0.80f, 0.84f, 0.90f);

        if (GUI.Button(_choiceA, "① 返回主菜单 · 去做专项训练", _choiceSel == 0 ? on : off)) ChooseAfterTutorial(0);
        if (GUI.Button(_choiceB, "② 留在地图 · 自由练习", _choiceSel == 1 ? on : off)) ChooseAfterTutorial(1);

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

        var btn = new GUIStyle(GUI.skin.button) { fontSize = 18 };
        float by = card.y + card.height - 64f;
        Rect btnA = new Rect(card.x + card.width * 0.5f - 240f, by, 228f, 44f);
        Rect btnB = new Rect(card.x + card.width * 0.5f + 12f, by, 228f, 44f);

        if (GUI.Button(btnA, "再次训练（Enter）", btn)) RestartExam();
        if (GUI.Button(btnB, "记入成绩（Esc）", btn)) SaveTrainingAndLeave();
    }

'''

s = s.replace(anchor, methods + anchor, 1)
io.open(p, 'w', encoding='utf-8', newline='').write(s)
print('part 2 ok')
