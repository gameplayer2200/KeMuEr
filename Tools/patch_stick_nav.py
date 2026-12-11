import io

# ---------------- 1) 主菜单：摇杆方向反了 + 按住连发 ----------------
p = "Assets/Scripts/GameMenu.cs"
s = io.open(p, encoding="utf-8").read()

assert "    float _stickLatch;" in s
s = s.replace("    float _stickLatch;",
              "    float _stickLatch;\n    bool _stickArmed = true;   // 摇杆必须回中才算下一次，按住不连跳", 1)

old = '''        bool stickDown = axis < -0.55f, stickUp = axis > 0.55f;
        if (_stickLatch <= 0f)
        {
            if (stickDown) { dir = 1; _stickLatch = 0.22f; }
            else if (stickUp) { dir = -1; _stickLatch = 0.22f; }
        }
        _stickLatch -= Time.deltaTime;'''
new = '''        // 这块板的 Stick Y：往上推是负值（和 CarInput 里 invertThrottle 是同一件事），
        // 所以「轴值小于 0 = 往上」。之前写反了，主菜单才会「往上拨却往下走」。
        bool stickUp = axis < -0.55f, stickDown = axis > 0.55f;
        if (Mathf.Abs(axis) < 0.30f) _stickArmed = true;     // 回中后重新上膛
        if (_stickLatch <= 0f && _stickArmed)
        {
            if (stickUp) { dir = -1; _stickLatch = 0.26f; _stickArmed = false; }
            else if (stickDown) { dir = 1; _stickLatch = 0.26f; _stickArmed = false; }
        }
        _stickLatch -= Time.deltaTime;'''
assert old in s
s = s.replace(old, new, 1)
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("GameMenu stick fixed")

# ---------------- 2) 暂停面板：摇杆连跳 ----------------
p = "Assets/Scripts/PauseMenu.cs"
s = io.open(p, encoding="utf-8").read()

assert "    float _holdGreen;" in s
s = s.replace("    float _holdGreen;",
              "    float _holdGreen;\n    float _axisLatch;          // 摇杆一格一格挪，别让模拟量抖动带着光标乱飞\n    bool _axisArmed = true;", 1)

old = '''        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || axis < -0.55f)
            _sel = (_sel + 1) % Labels.Length;
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || axis > 0.55f)
            _sel = (_sel + Labels.Length - 1) % Labels.Length;'''
new = '''        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            _sel = (_sel + 1) % Labels.Length;
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            _sel = (_sel + Labels.Length - 1) % Labels.Length;

        // 摇杆：往上推是负值；一格要等 0.26 秒、且必须回中一次才会走下一格
        if (Mathf.Abs(axis) < 0.30f) _axisArmed = true;
        if (_axisLatch > 0f) _axisLatch -= Time.unscaledDeltaTime;
        else if (_axisArmed && Mathf.Abs(axis) > 0.55f)
        {
            if (axis > 0f) _sel = (_sel + 1) % Labels.Length;
            else _sel = (_sel + Labels.Length - 1) % Labels.Length;
            _axisLatch = 0.26f;
            _axisArmed = false;
        }'''
assert old in s
s = s.replace(old, new, 1)
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("PauseMenu stick latch fixed")

# ---------------- 3) 导演：结算面板 + 二选一也加回中上膛 ----------------
p = "Assets/Scripts/Km2RouteDirector.cs"
s = io.open(p, encoding="utf-8").read()

assert "    float _uiLatch;          // 结算面板的摇杆锁存" in s
s = s.replace("    float _uiLatch;          // 结算面板的摇杆锁存",
              "    float _uiLatch;          // 结算面板的摇杆锁存\n    bool _uiArmed = true;    // 摇杆回中后才允许下一格", 1)

old = '''    void NavGroup(int count, ref int sel)
    {
        if (count <= 1) return;
        CarInput ci = car != null ? car.GetComponent<CarInput>() : null;
        if (ci == null) return;

        if (_uiLatch > 0f) { _uiLatch -= Time.unscaledDeltaTime; return; }
        if (ci.Throttle > 0.55f) { sel = (sel - 1 + count) % count; _uiLatch = 0.25f; }
        else if (ci.Brake > 0.55f) { sel = (sel + 1) % count; _uiLatch = 0.25f; }
    }'''
new = '''    void NavGroup(int count, ref int sel)
    {
        if (count <= 1) return;
        CarInput ci = car != null ? car.GetComponent<CarInput>() : null;
        if (ci == null) return;

        float v = ci.Throttle - ci.Brake;          // 推 = +1、拉 = -1，CarInput 已经校准过方向
        if (Mathf.Abs(v) < 0.30f) _uiArmed = true;
        if (_uiLatch > 0f) { _uiLatch -= Time.unscaledDeltaTime; return; }
        if (!_uiArmed || Mathf.Abs(v) < 0.55f) return;

        if (v > 0f) sel = (sel - 1 + count) % count;
        else sel = (sel + 1) % count;
        _uiLatch = 0.26f;
        _uiArmed = false;
    }'''
assert old in s
s = s.replace(old, new, 1)

old2 = '''                if (_choiceStickLatch > 0f) _choiceStickLatch -= Time.unscaledDeltaTime;
                else if (joy.Throttle > 0.55f) { _choiceSel = 0; _choiceStickLatch = 0.25f; }
                else if (joy.Brake > 0.55f) { _choiceSel = 1; _choiceStickLatch = 0.25f; }'''
new2 = '''                float v = joy.Throttle - joy.Brake;
                if (Mathf.Abs(v) < 0.30f) _uiArmed = true;
                if (_choiceStickLatch > 0f) _choiceStickLatch -= Time.unscaledDeltaTime;
                else if (_uiArmed && v > 0.55f) { _choiceSel = 0; _choiceStickLatch = 0.26f; _uiArmed = false; }
                else if (_uiArmed && v < -0.55f) { _choiceSel = 1; _choiceStickLatch = 0.26f; _uiArmed = false; }'''
assert old2 in s
s = s.replace(old2, new2, 1)
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("director nav latch fixed")
