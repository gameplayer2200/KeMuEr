import io

p = r'Assets/Scripts/Km2RouteDirector.cs'
s = io.open(p, encoding='utf-8').read()


def sub(old, new, count=1):
    global s
    assert old in s, old[:90]
    s = s.replace(old, new, count)


# 1) 新增一行菜单式的可点条（暗底 + 选中琥珀条）
sub('''    void DrawChoicePanel()''',
'''    /// <summary>一格可点的菜单条：选中时琥珀色高亮，返回是否被点。</summary>
    bool DrawMenuRow(Rect r, string text, bool hot, int fontSize)
    {
        DrawPanel(r, hot ? new Color(0.20f, 0.16f, 0.07f, 0.98f) : new Color(0.10f, 0.11f, 0.13f, 0.95f));
        if (hot) DrawPanel(new Rect(r.x, r.y, 4f, r.height), new Color(0.91f, 0.70f, 0.24f, 1f));
        var st = new GUIStyle(_small) { fontSize = fontSize, alignment = TextAnchor.MiddleLeft };
        st.normal.textColor = hot ? new Color(1f, 0.92f, 0.72f) : new Color(0.86f, 0.89f, 0.93f);
        GUI.Label(new Rect(r.x + 18f, r.y, r.width - 24f, r.height), text, st);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    void DrawChoicePanel()''')

# 2) 二选一面板的两行改成 DrawMenuRow
sub('''        var btn = new GUIStyle(GUI.skin.button) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
        float by = card.y + 112f;
        _choiceA = new Rect(card.x + 40f, by, card.width - 80f, 52f);
        _choiceB = new Rect(card.x + 40f, by + 66f, card.width - 80f, 52f);

        var on = new GUIStyle(btn);
        on.normal.textColor = new Color(1f, 0.92f, 0.72f);
        var off = new GUIStyle(btn);
        off.normal.textColor = new Color(0.80f, 0.84f, 0.90f);

        if (GUI.Button(_choiceA, "① 返回主菜单 · 去做专项训练", _choiceSel == 0 ? on : off)) ChooseAfterTutorial(0);
        if (GUI.Button(_choiceB, "② 留在地图 · 自由练习", _choiceSel == 1 ? on : off)) ChooseAfterTutorial(1);''',
'''        float by = card.y + 112f;
        _choiceA = new Rect(card.x + 40f, by, card.width - 80f, 52f);
        _choiceB = new Rect(card.x + 40f, by + 66f, card.width - 80f, 52f);

        if (DrawMenuRow(_choiceA, "① 返回主菜单 · 去做专项训练", _choiceSel == 0, 19)) ChooseAfterTutorial(0);
        if (DrawMenuRow(_choiceB, "② 留在地图 · 自由练习", _choiceSel == 1, 19)) ChooseAfterTutorial(1);''')

# 3) 训练结算的两个按钮也统一成同一套样式
sub('''        var btn = new GUIStyle(GUI.skin.button) { fontSize = 18 };
        float by = card.y + card.height - 64f;
        Rect btnA = new Rect(card.x + card.width * 0.5f - 240f, by, 228f, 44f);
        Rect btnB = new Rect(card.x + card.width * 0.5f + 12f, by, 228f, 44f);

        if (GUI.Button(btnA, "再次训练（Enter）", btn)) RestartExam();
        if (GUI.Button(btnB, "记入成绩（Esc）", btn)) SaveTrainingAndLeave();''',
'''        float by = card.y + card.height - 64f;
        Rect btnA = new Rect(card.x + card.width * 0.5f - 240f, by, 228f, 44f);
        Rect btnB = new Rect(card.x + card.width * 0.5f + 12f, by, 228f, 44f);

        if (DrawMenuRow(btnA, "再次训练（Enter）", true, 17)) RestartExam();
        if (DrawMenuRow(btnB, "记入成绩（Esc）", false, 17)) SaveTrainingAndLeave();''')

io.open(p, 'w', encoding='utf-8', newline='').write(s)
print('rows restyled')
