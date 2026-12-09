import io

p = "Assets/Scripts/CarController.cs"
s = io.open(p, encoding="utf-8").read()

# 1) 字段
old = '''    [Tooltip("上坡时滚阻的折减比例（越小越容易溜车，真实车约 0.3~0.5）。")]
    public float slopeRollingScale = 0.4f;'''
new = '''    [Tooltip("上坡时滚阻的折减比例（越小越容易溜车，真实车约 0.3~0.5）。")]
    public float slopeRollingScale = 0.4f;

    [Header("半联动/起步蓄力")]
    [Tooltip("拉着手刹踩油门时先把动力蓄起来（像踩离合给油），松手刹后这股力会推车起步。")]
    public bool clutchLaunchAssist = true;
    [Tooltip("最多蓄多少秒的油门（0.9 秒 ≈ 手刹拉着给一脚油）。")]
    public float clutchReserveMax = 0.9f;
    [Tooltip("蓄力转换成起步推力的比例，1 = 全部兑现。")]
    public float clutchAssistScale = 0.8f;'''
assert old in s
s = s.replace(old, new, 1)

# 2) 状态
old = '''    float _slopePitchDeg;      // Unity 俯仰（正 = 车头朝下）；爬坡时为负'''
new = '''    float _slopePitchDeg;      // Unity 俯仰（正 = 车头朝下）；爬坡时为负
    float _clutchReserve;      // 手刹拉着时蓄下的“油门秒数”
    float _launchAssist;       // 松手刹后待兑现的起步冲量（m/s）'''
assert old in s
s = s.replace(old, new, 1)

# 3) 蓄力逻辑：手刹拉住时按油门蓄力，松手刹把蓄力换成起步冲量
old = '''        bool engineCut = _driving.Handbrake;   // 手刹 = 离合断开，油门空转'''
new = '''        bool engineCut = _driving.Handbrake;   // 手刹 = 离合断开，油门空转

        // ---- 0) 半联动蓄力：手刹拉着踩油门 = 踩离合给油，动力先攒着 ----
        if (clutchLaunchAssist)
        {
            if (engineCut)
            {
                if (_driving.Throttle > 0.05f)
                    _clutchReserve = Mathf.Min(_clutchReserve + _driving.Throttle * dt, Mathf.Max(0f, clutchReserveMax));
                _launchAssist = 0f;                       // 重新拉手刹 = 之前的冲量作废
            }
            else if (_clutchReserve > 0f)
            {
                _launchAssist += _clutchReserve * engineAccel * Mathf.Clamp01(clutchAssistScale);
                _clutchReserve = 0f;                      // 松手刹那一下兑现
            }
        }
        else
        {
            _clutchReserve = 0f;
            _launchAssist = 0f;
        }'''
assert old in s
s = s.replace(old, new, 1)

# 4) 兑现：握住油门时把冲量平滑放出来（不分帧硬塞，避免窜车）
old = '''        // ---- 2) 刹车：只减到 0，不反向 ----'''
new = '''        // ---- 1.8) 起步蓄力兑现：松手刹后这几帧额外推一把 ----
        if (_launchAssist > 0f && powerDir != 0f && _driving.Throttle > 0.05f && !engineCut)
        {
            float extra = Mathf.Min(_launchAssist, engineAccel * 0.8f * dt);
            speed = Advance(speed, powerDir * extra);
            _launchAssist -= extra;
        }
        else if (powerDir == 0f || engineCut)
        {
            _launchAssist = 0f;                           // 松油 / 再拉手刹就丢掉
        }

        // ---- 2) 刹车：只减到 0，不反向 ----'''
assert old in s
s = s.replace(old, new, 1)

io.open(p, "w", encoding="utf-8", newline="").write(s)
print("clutch launch assist added")
