import io

p = r'Assets/Editor/Km2TrainingBuilder.cs'
s = io.open(p, encoding='utf-8').read()


def sub(old, new, count=1):
    global s
    assert old in s, old[:90]
    s = s.replace(old, new, count)


# ---------- 1) 库位尺寸收小 ----------
sub('''    const float BayWidth = 3.0f;      // 库位宽（沿 X）
    const float BayDepth = 6.2f;      // 库位深（沿 Z）''',
'''    const float BayWidth = 2.7f;      // 库位宽（沿 X）
    const float BayDepth = 5.6f;      // 库位深（沿 Z）''')

# 倒车入库：三条分隔线跟着收窄（原来 3.1 米一格）
sub('''        float[] div = { -4.65f, -1.55f, 1.55f, 4.65f };''',
'''        float[] div = { -4.05f, -1.35f, 1.35f, 4.05f };''')
sub('''        // 库位：西侧三个，从 x=-6 往西挖 6.2 米
        float bayFrontX = -6f;
        float bayBackX = bayFrontX - BayDepth;            // -12.2''',
'''        // 库位：西侧三个，从 x=-6 往西挖 5.6 米
        float bayFrontX = -6f;
        float bayBackX = bayFrontX - BayDepth;            // -11.6''')
sub('''        Line(c.lines, new Vector3(-12.2f, 0f, -8f), new Vector3(-6f, 0f, -8f), 0.3f, _yellow);''',
'''        Line(c.lines, new Vector3(bayBackX, 0f, -8f), new Vector3(-6f, 0f, -8f), 0.3f, _yellow);''')

# 侧方停车：深 3.0 → 2.8，长 7.2 → 6.6
sub('''        float bayFrontX = 6f;                 // 车位开口
        float bayBackX = bayFrontX + 3.0f;    // 深 3 米
        float bayZ = 0f;
        float halfL = 7.2f * 0.5f;''',
'''        float bayFrontX = 6f;                 // 车位开口
        float bayBackX = bayFrontX + 2.8f;    // 深 2.8 米
        float bayZ = 0f;
        float halfL = 6.6f * 0.5f;''')
sub('''        var bayCenter = Marker(c.zones, "Z2_bay_center", new Vector3(bayFrontX + 1.5f, 0f, bayZ));''',
'''        var bayCenter = Marker(c.zones, "Z2_bay_center", new Vector3(bayFrontX + 1.4f, 0f, bayZ));''')
sub('''            baySize = new Vector2(3.0f, 7.2f),''',
'''            baySize = new Vector2(2.8f, 6.6f),''')

# ---------- 2) Finish：标记成专项训练 + 严格规则 ----------
sub('''    static void Finish(Ctx c, string sceneName, Km2Stage stage, Vector3 start, float yaw, Vector3 camPos, string title)''',
'''    static void Finish(Ctx c, string sceneName, Km2Stage stage, Vector3 start, float yaw, Vector3 camPos, string title,
                       string subject = null)''')

sub('''        dir.autoBegin = true;
        dir.modeLabel = "训练";
        dir.stages = new[] { stage };''',
'''        dir.autoBegin = true;
        dir.modeLabel = "训练";
        dir.stages = new[] { stage };
        dir.trainingMode = true;
        dir.trainingSubject = subject;
        dir.trainingTitle = stage.title;''')

# 给五个场景补 subject 键
sub('''        Finish(c, "Train_BayReverse", stage, new Vector3(0f, 0f, -26f), 0f,
            new Vector3(0f, 5f, -34f), "倒车入库 · 专项训练");''',
'''        Finish(c, "Train_BayReverse", stage, new Vector3(0f, 0f, -26f), 0f,
            new Vector3(0f, 5f, -34f), "倒车入库 · 专项训练", "bay");''')

sub('''        Finish(c, "Train_ParallelPark", stage, new Vector3(0f, 0f, -30f), 0f,
            new Vector3(0f, 5f, -38f), "侧方停车 · 专项训练");''',
'''        Finish(c, "Train_ParallelPark", stage, new Vector3(0f, 0f, -30f), 0f,
            new Vector3(0f, 5f, -38f), "侧方停车 · 专项训练", "parallel");''')

sub('''        Finish(c, "Train_SlopeStop", stage, new Vector3(0f, 0f, -36f), 0f,
            new Vector3(0f, 5f, -44f), "半坡定点停车 · 专项训练");''',
'''        Finish(c, "Train_SlopeStop", stage, new Vector3(0f, 0f, -36f), 0f,
            new Vector3(0f, 5f, -44f), "半坡定点停车 · 专项训练", "slope");''')

sub('''        Finish(c, "Train_RightAngle", stage, new Vector3(0f, 0f, -26f), 0f,
            new Vector3(0f, 5f, -34f), "直角转弯 · 专项训练");''',
'''        Finish(c, "Train_RightAngle", stage, new Vector3(0f, 0f, -26f), 0f,
            new Vector3(0f, 5f, -34f), "直角转弯 · 专项训练", "corner");''')

sub('''        Finish(c, "Train_CurveS", stage, spawn, yaw, camPos, "曲线行驶 · 专项训练");''',
'''        Finish(c, "Train_CurveS", stage, spawn, yaw, camPos, "曲线行驶 · 专项训练", "curve");''')

io.open(p, 'w', encoding='utf-8', newline='').write(s)
print('builder patched')
