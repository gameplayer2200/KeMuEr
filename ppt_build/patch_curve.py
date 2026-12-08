import io, re

p = "Assets/Editor/Km2TrainingBuilder.cs"
s = io.open(p, encoding="utf-8").read()

start = s.index("    static void BuildCurve()")
end = s.index("    // ============================================================ 主菜单场景")

new_fn = '''    static void BuildCurve()
    {
        var c = NewCtx("Train_CurveS");

        var center = new List<Vector3>();
        const int n = 56;
        const float z0 = -44f, z1 = 28f, amp = 7f;
        for (int i = 0; i <= n; i++)
        {
            float t = (float)i / n;
            float z = Mathf.Lerp(z0, z1, t);
            float x = amp * Mathf.Sin(t * Mathf.PI * 2f);
            center.Add(new Vector3(x, 0f, z));
        }
        var pts = center.ToArray();

        Ribbon("Road_CurveS", pts, 3.5f, c.road);
        PaintPolyline(c.lines, Offset(pts, 3.5f), 0.15f, _white);
        PaintPolyline(c.lines, Offset(pts, -3.5f), 0.15f, _white);
        GroundLabel(c.lines, "S 弯 · 曲线行驶", new Vector3(0f, 0.03f, -22f), 0f, _white);

        var lane = Lane(c.zones, "Z5_lane", pts, 3.5f);

        // 车停在 z≈-30 那一段，朝向取路的切线，免得开局就斜着压线
        int i0 = 9;
        Vector3 spawn = pts[i0];
        Vector3 d0 = (pts[i0 + 1] - pts[i0]).normalized;
        float yaw = Mathf.Atan2(d0.x, d0.z) * Mathf.Rad2Deg;

        int iA = i0 + 6;
        int iB = i0 + (n - i0) / 2;

        var stage = new Km2Stage
        {
            number = 5,
            title = "曲线行驶",
            points = new[]
            {
                Marker(c.route, "S5_0", pts[iA], yaw),
                Marker(c.route, "S5_1", pts[iB], 0f),
                Marker(c.route, "S5_2", pts[n], 0f)
            },
            radius = 5f,
            instruction = "保持低速，沿 S 弯通过。\\n车轮压到边线判不合格。",
            lane = lane,
            laneGraceSeconds = 1.2f
        };

        Vector3 camPos = spawn - d0 * 9f + Vector3.up * 6.5f;
        Finish(c, "Train_CurveS", stage, spawn, yaw, camPos, "曲线行驶 · 专项训练");
    }

'''

s = s[:start] + new_fn + s[end:]
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("rewrote BuildCurve")
