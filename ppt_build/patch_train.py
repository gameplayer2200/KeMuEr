import io

p = "Assets/Editor/Km2TrainingBuilder.cs"
s = io.open(p, encoding="utf-8").read()

def rep(old, new, count=1):
    global s
    assert old in s, old[:60]
    s = s.replace(old, new, count)

# 1) 地面文字缩小
rep('tm.characterSize = 0.18f;', 'tm.characterSize = 0.06f;')

# 2) 倒车入库：场地加长 + 起点后移 + 说明字挪远
rep('Pad(c.road, new Vector3(0f, 0f, 0f), new Vector2(28f, 62f));',
    'Pad(c.road, new Vector3(0f, 0f, -2f), new Vector2(28f, 76f));')
rep('GroundLabel(c.lines, "三个库位任选中间一个", new Vector3(0f, 0.03f, -12f), 0f, _white);',
    'GroundLabel(c.lines, "三个库位任选中间一个", new Vector3(0f, 0.03f, -21f), 0f, _white);')
rep('''        Finish(c, "Train_BayReverse", stage, new Vector3(0f, 0f, -16f), 0f,
            new Vector3(0f, 5f, -24f), "倒车入库 · 专项训练");''',
    '''        Finish(c, "Train_BayReverse", stage, new Vector3(0f, 0f, -26f), 0f,
            new Vector3(0f, 5f, -34f), "倒车入库 · 专项训练");''')

# 3) 侧方停车
rep('Pad(c.road, new Vector3(0f, 0f, 0f), new Vector2(26f, 66f));',
    'Pad(c.road, new Vector3(0f, 0f, -4f), new Vector2(26f, 80f));')
rep('''        Finish(c, "Train_ParallelPark", stage, new Vector3(0f, 0f, -20f), 0f,
            new Vector3(0f, 5f, -28f), "侧方停车 · 专项训练");''',
    '''        Finish(c, "Train_ParallelPark", stage, new Vector3(0f, 0f, -30f), 0f,
            new Vector3(0f, 5f, -38f), "侧方停车 · 专项训练");''')

# 4) 半坡：引道加长 + 起点后移
rep('Pad(c.road, new Vector3(0f, 0f, -18f), new Vector2(14f, 26f));   // z -31..-5',
    'Pad(c.road, new Vector3(0f, 0f, -26f), new Vector2(14f, 44f));   // z -48..-4')
rep('Line(c.lines, new Vector3(-SlopeHalf, 0f, -31f), new Vector3(-SlopeHalf, 0f, -6f), 0.15f, _white);',
    'Line(c.lines, new Vector3(-SlopeHalf, 0f, -48f), new Vector3(-SlopeHalf, 0f, -6f), 0.15f, _white);')
rep('Line(c.lines, new Vector3(SlopeHalf, 0f, -31f), new Vector3(SlopeHalf, 0f, -6f), 0.15f, _white);',
    'Line(c.lines, new Vector3(SlopeHalf, 0f, -48f), new Vector3(SlopeHalf, 0f, -6f), 0.15f, _white);')
rep('''        Finish(c, "Train_SlopeStop", stage, new Vector3(0f, 0f, -26f), 0f,
            new Vector3(0f, 5f, -33f), "半坡定点停车 · 专项训练");''',
    '''        Finish(c, "Train_SlopeStop", stage, new Vector3(0f, 0f, -36f), 0f,
            new Vector3(0f, 5f, -44f), "半坡定点停车 · 专项训练");''')

# 5) 直角转弯：进口加长 + 起点后移
rep('Pad(c.road, new Vector3(0f, 0f, -3f), new Vector2(9f, 34f));       // 进口：z -20..14',
    'Pad(c.road, new Vector3(0f, 0f, -8f), new Vector2(9f, 44f));       // 进口：z -30..14')
rep('Line(c.lines, new Vector3(-LaneHalf, 0f, -20f), new Vector3(-LaneHalf, 0f, 5.5f), 0.15f, _white);',
    'Line(c.lines, new Vector3(-LaneHalf, 0f, -30f), new Vector3(-LaneHalf, 0f, 5.5f), 0.15f, _white);')
rep('Line(c.lines, new Vector3(LaneHalf, 0f, -20f), new Vector3(LaneHalf, 0f, 14.5f), 0.15f, _white);',
    'Line(c.lines, new Vector3(LaneHalf, 0f, -30f), new Vector3(LaneHalf, 0f, 14.5f), 0.15f, _white);')
rep('''            new Vector3(0f, 0f, -20f),
            new Vector3(0f, 0f, 10f),
            new Vector3(-28f, 0f, 10f)''',
    '''            new Vector3(0f, 0f, -30f),
            new Vector3(0f, 0f, 10f),
            new Vector3(-28f, 0f, 10f)''')
rep('''        Finish(c, "Train_RightAngle", stage, new Vector3(0f, 0f, -16f), 0f,
            new Vector3(0f, 5f, -24f), "直角转弯 · 专项训练");''',
    '''        Finish(c, "Train_RightAngle", stage, new Vector3(0f, 0f, -26f), 0f,
            new Vector3(0f, 5f, -34f), "直角转弯 · 专项训练");''')

# 6) S 弯：中心线延长到 z=-30，车放在起点，第一个路点前移
rep('''            float z = Mathf.Lerp(-20f, 28f, t);''',
    '''            float z = Mathf.Lerp(-30f, 28f, t);''')
rep('''                Marker(c.route, "S5_0", pts[0], 0f),''',
    '''                Marker(c.route, "S5_0", pts[7], 0f),''')
rep('''        Finish(c, "Train_CurveS", stage, pts[0], 0f,
            new Vector3(pts[0].x, 5f, pts[0].z - 9f), "曲线行驶 · 专项训练");''',
    '''        Finish(c, "Train_CurveS", stage, pts[0], 0f,
            new Vector3(pts[0].x, 5f, pts[0].z - 8f), "曲线行驶 · 专项训练");''')

# 7) 箭头别顶到 HUD
rep('Arrow(c.props, new Vector3(0f, 4.2f, -8f), 1);', 'Arrow(c.props, new Vector3(0f, 3.6f, -8f), 1);')
rep('Arrow(c.props, new Vector3(-9.1f, 4.2f, 0f), 1);', 'Arrow(c.props, new Vector3(-9.1f, 3.6f, 0f), 1);')

io.open(p, "w", encoding="utf-8", newline="").write(s)
print("patched training builder")
