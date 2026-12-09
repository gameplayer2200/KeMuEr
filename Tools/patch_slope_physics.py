import io

p = "Assets/Scripts/CarController.cs"
s = io.open(p, encoding="utf-8").read()

# 1) 新增字段
old_field = '''    [Header("坡道跟随")]'''
new_field = '''    [Header("坡度物理")]
    [Tooltip("开启后：上坡要对抗重力（提速变慢、马力不够会溜车），下坡会顺着重力加速。")]
    public bool slopePhysics = true;
    [Tooltip("重力加速度（m/s²）。")]
    public float gravityAccel = 9.81f;
    [Tooltip("坡度重力放大系数：调大 = 坡更“沉”，1 就是真实重力。")]
    public float slopeGravityScale = 1.2f;
    [Tooltip("上坡时滚阻的折减比例（越小越容易溜车，真实车约 0.3~0.5）。")]
    public float slopeRollingScale = 0.4f;

    [Header("坡道跟随")]'''
assert old_field in s
s = s.replace(old_field, new_field, 1)

# 2) 记录俯仰角
old_state = '''    float _baseY;'''
new_state = '''    float _baseY;
    float _slopePitchDeg;      // Unity 俯仰（正 = 车头朝下）；爬坡时为负'''
assert old_state in s
s = s.replace(old_state, new_state, 1)

old_pitch = '''        targetPitch = Mathf.Clamp(targetPitch, -maxSlopeDeg, maxSlopeDeg);'''
new_pitch = '''        targetPitch = Mathf.Clamp(targetPitch, -maxSlopeDeg, maxSlopeDeg);
        _slopePitchDeg = targetPitch;'''
assert old_pitch in s
s = s.replace(old_pitch, new_pitch, 1)

# 3) 速度积分：先加重力，再算动力/刹车/手刹/滚阻
old_power = '''        bool engineCut = _driving.Handbrake;   // 手刹 = 离合断开，油门空转

        if (powerDir != 0f && _driving.Throttle > 0f && !engineCut)'''
new_power = '''        bool engineCut = _driving.Handbrake;   // 手刹 = 离合断开，油门空转

        // ---- 1.5) 坡度重力：车头朝上就往下拽，朝下就顺着推 ----
        // 手刹拉住时车被驻车制动锁在坡上，重力不参与（所以半坡停车后必须先松手刹才谈溜车）。
        float climbDeg = -_slopePitchDeg;                           // 上坡为正
        float gravityAlong = 0f;
        if (slopePhysics && !engineCut)
            gravityAlong = -Mathf.Sin(climbDeg * Mathf.Deg2Rad) * gravityAccel * slopeGravityScale;
        if (gravityAlong != 0f) speed += gravityAlong * dt;

        if (powerDir != 0f && _driving.Throttle > 0f && !engineCut)'''
assert old_power in s
s = s.replace(old_power, new_power, 1)

# 4) 坡上滚阻折减，让“溜车 / 下冲”更明显
old_drag = '''        float drag = rollingDecel * dt * (Gear == DriveGear.Neutral ? 2f : 1f);'''
new_drag = '''        float dragScale = (slopePhysics && Mathf.Abs(climbDeg) > 3f) ? Mathf.Clamp01(slopeRollingScale) : 1f;
        float drag = rollingDecel * dragScale * dt * (Gear == DriveGear.Neutral ? 2f : 1f);'''
assert old_drag in s
s = s.replace(old_drag, new_drag, 1)

# 5) 只读属性，方便 HUD / 调试
old_prop = '''    public bool CanShift { get { return Mathf.Abs(Speed) <= shiftSpeedLimit; } }'''
new_prop = '''    public bool CanShift { get { return Mathf.Abs(Speed) <= shiftSpeedLimit; } }
    /// <summary>当前爬坡角（度，正 = 车头朝上）。平地是 0。</summary>
    public float ClimbDeg { get { return -_slopePitchDeg; } }'''
assert old_prop in s
s = s.replace(old_prop, new_prop, 1)

io.open(p, "w", encoding="utf-8", newline="").write(s)
print("slope physics added")
