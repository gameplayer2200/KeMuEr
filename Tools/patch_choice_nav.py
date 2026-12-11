import io

# ---------- 1) UiKit.Row：只有选中的那一行是实心橙 ----------
p = "Assets/Scripts/UiKit.cs"
s = io.open(p, encoding="utf-8").read()
old = "        bool filled = primary && !locked;"
new = "        bool filled = hot && !locked;      // 谁被选中谁实心橙；primary 只表示这是主操作，不再常亮"
assert old in s
s = s.replace(old, new, 1)
io.open(p, "w", encoding="utf-8", newline="").write(s)

# ---------- 2) GameMenu：主操作行的状态胶囊在未选中时用橙色文字 ----------
p = "Assets/Scripts/GameMenu.cs"
s = io.open(p, encoding="utf-8").read()
old = '''            Color? tint;
            if (it.primary && !it.locked) tint = Color.white;'''
new = '''            Color? tint;
            if (it.primary && !it.locked) tint = _sel == i ? Color.white : UiKit.Cone;'''
assert old in s
s = s.replace(old, new, 1)
io.open(p, "w", encoding="utf-8", newline="").write(s)

# ---------- 3) 教学完成二选一：支持摇杆 / 鼠标悬停 ----------
p = "Assets/Scripts/Km2RouteDirector.cs"
s = io.open(p, encoding="utf-8").read()

old = "    Rect _choiceA, _choiceB; // 鼠标点击用"
new = "    Rect _choiceA, _choiceB; // 鼠标点击用\n    float _choiceStickLatch; // 摇杆一格一格切，防连跳"
assert old in s
s = s.replace(old, new, 1)

old = '''        if (_choice)
        {
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) _choiceSel = 0;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) _choiceSel = 1;
            if (Input.GetKeyDown(KeyCode.Escape)) { SceneManager.LoadScene("Menu"); return; }
            if (ConfirmPressed()) ChooseAfterTutorial(_choiceSel);
            return;
        }'''
new = '''        if (_choice)
        {
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) _choiceSel = 0;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) _choiceSel = 1;

            // 摇杆：上推 = 第一项，下拉 = 第二项。用 CarInput 已经校准/取反过的油门刹车值，
            // 这样和“推 = 油门”的手感一致，不用再猜 Stick Y 的正负。
            CarInput joy = car != null ? car.GetComponent<CarInput>() : null;
            if (joy != null)
            {
                if (_choiceStickLatch > 0f) _choiceStickLatch -= Time.unscaledDeltaTime;
                else if (joy.Throttle > 0.55f) { _choiceSel = 0; _choiceStickLatch = 0.25f; }
                else if (joy.Brake > 0.55f) { _choiceSel = 1; _choiceStickLatch = 0.25f; }
            }

            // 鼠标悬停也跟着高亮
            if (_choiceA.width > 1f)
            {
                Vector2 mp = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
                if (_choiceA.Contains(mp)) _choiceSel = 0;
                else if (_choiceB.Contains(mp)) _choiceSel = 1;
            }

            if (Input.GetKeyDown(KeyCode.Escape)) { SceneManager.LoadScene("Menu"); return; }
            if (ConfirmPressed()) ChooseAfterTutorial(_choiceSel);
            return;
        }'''
assert old in s
s = s.replace(old, new, 1)
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("all three patched")
