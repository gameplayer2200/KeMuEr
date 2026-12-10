using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 生成五个「专项训练」场景 + 主菜单场景，并把它们写进 Build Settings。
///
/// 菜单：科目二 / 生成专项训练场景（5 个）
///
/// 训练场比考场刻意放大：车道 9 米（考场 6.5 米）、库位 3.0×6.2 米、判定容差放宽到 20°/0.25 米，
/// 目的是让学员先练动作，不被场地挤到。
/// </summary>
public static class Km2TrainingBuilder
{
    const string CarPrefabPath = "Assets/Models/Awbmecreations/Mobile Optimize-Free Low Poly Cars/Prefabs/Hatchback Car_15.prefab";
    const string ConePrefabPath = "Assets/Models/Assets Storms/Cone/Prefabs/cone.prefab";
    const string TrainDir = "Assets/Scenes/Train";
    const string MenuScenePath = "Assets/Scenes/Menu.unity";

    const int GroundLayer = 9;     // 路面/草地：出界判定靠这一层
    const int ObstacleLayer = 8;   // 撞不穿的东西

    // ---------------- 训练场尺寸（放大版） ----------------
    const float LaneHalf = 4.5f;      // 车道宽 9 米
    const float BayWidth = 2.7f;      // 库位宽（沿 X）
    const float BayDepth = 5.6f;      // 库位深（沿 Z）
    const float BayTolDeg = 20f;      // 摆正容差（比考场的 15° 松一点）
    const float BayEdgeTol = 0.25f;   // 出界容差

    static Material _asphalt, _grass, _white, _yellow, _wall, _concrete, _cone;

    class Ctx
    {
        public Transform root, ground, road, lines, props, zones, route;
        public UnityEngine.SceneManagement.Scene scene;
    }

    // ============================================================ 入口

    [MenuItem("科目二/生成专项训练场景（5 个）", false, 3)]
    public static void BuildFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildAll();
    }

    public static bool BuildAll()
    {
        EnsureFolder(TrainDir);
        if (!LoadMaterials()) return false;

        BuildBay();
        BuildParallel();
        BuildSlope();
        BuildCorner();
        BuildCurve();
        BuildMenu();
        SetupBuildSettings();

        Debug.Log("[专项训练] 五个训练场 + 主菜单已生成");
        return true;
    }

    static bool LoadMaterials()
    {
        _asphalt = Mat("M_Asphalt", new Color(0.22f, 0.23f, 0.25f), 0.15f);
        _grass = Mat("M_Grass", new Color(0.33f, 0.42f, 0.26f), 0.05f);
        _white = Mat("M_LineWhite", new Color(0.93f, 0.93f, 0.90f), 0.25f);
        _yellow = Mat("M_LineYellow", new Color(0.92f, 0.76f, 0.12f), 0.25f);
        _wall = Mat("M_Wall", new Color(0.86f, 0.86f, 0.84f), 0.2f);
        _concrete = Mat("M_Concrete", new Color(0.55f, 0.56f, 0.57f), 0.1f);
        _cone = Mat("M_Cone", new Color(0.86f, 0.24f, 0.08f), 0.22f);
        return _asphalt != null;
    }

    // ============================================================ 1 倒车入库

    static void BuildBay()
    {
        var c = NewCtx("Train_BayReverse");
        Pad(c.road, new Vector3(0f, 0f, -2f), new Vector2(28f, 76f));

        // 库位：西侧三个，从 x=-6 往西挖 5.6 米
        float bayFrontX = -6f;
        float bayBackX = bayFrontX - BayDepth;            // -11.6
        float[] div = { -4.05f, -1.35f, 1.35f, 4.05f };
        float lo = div[0], hi = div[div.Length - 1];

        for (int i = 0; i < div.Length; i++)
            Line(c.lines, new Vector3(bayFrontX, 0f, div[i]), new Vector3(bayBackX, 0f, div[i]), 0.15f, _white);

        Line(c.lines, new Vector3(bayBackX, 0f, lo), new Vector3(bayBackX, 0f, hi), 0.15f, _white);

        // 通道边线 + 起点线
        Line(c.lines, new Vector3(6f, 0f, -24f), new Vector3(6f, 0f, 24f), 0.15f, _white);
        Line(c.lines, new Vector3(-6f, 0f, 6f), new Vector3(6f, 0f, 6f), 0.15f, _white);
        Line(c.lines, new Vector3(-6f, 0f, -8f), new Vector3(6f, 0f, -8f), 0.3f, _yellow);
        Line(c.lines, new Vector3(bayBackX, 0f, -8f), new Vector3(-6f, 0f, -8f), 0.3f, _yellow);

        var bayCenter = Marker(c.zones, "Z1_bay_center", new Vector3(bayFrontX - BayDepth * 0.5f, 0f, 0f));

        GroundLabel(c.lines, "倒车入库", new Vector3(-9.1f, 0.03f, -8.5f), 0f, _white);
        Arrow(c.props, new Vector3(0f, 3.6f, -8f), 1);
        Arrow(c.props, new Vector3(-9.1f, 3.6f, 0f), 1);

        var stage = new Km2Stage
        {
            number = 1,
            title = "倒车入库",
            points = new[]
            {
                Marker(c.route, "S1_0", new Vector3(0f, 0f, -16f), 0f),
                Marker(c.route, "S1_1", new Vector3(0f, 0f, 0f), 0f),
                bayCenter,
                Marker(c.route, "S1_3", new Vector3(0f, 0f, 10f), 0f)
            },
            radius = 5f,
            instruction = "把车开到黄色起点线，挂 R 挡倒进中间库位。\n入位要同时满足：四个角都在库内、车身摆正、停稳。\n再挂前进挡开出来。",
            bayPointIndex = 2,
            bayCenter = bayCenter,
            baySize = new Vector2(BayWidth, BayDepth),
            bayYawDeg = 90f,
            bayAlignToleranceDeg = BayTolDeg,
            bayEdgeTolerance = BayEdgeTol,
            bayRequireReverse = true,
            bayLineFatal = true,
            timeLimitSeconds = 300f
        };

        Finish(c, "Train_BayReverse", stage, new Vector3(0f, 0f, -26f), 0f,
            new Vector3(0f, 5f, -34f), "倒车入库 · 专项训练", "bay");
    }

    // ============================================================ 2 侧方停车

    static void BuildParallel()
    {
        var c = NewCtx("Train_ParallelPark");
        Pad(c.road, new Vector3(0f, 0f, -4f), new Vector2(26f, 80f));

        float bayFrontX = 6f;                 // 车位开口
        float bayBackX = bayFrontX + 2.8f;    // 深 2.8 米
        float bayZ = 0f;
        float halfL = 6.6f * 0.5f;

        // 车位三边
        Line(c.lines, new Vector3(bayBackX, 0f, -12f), new Vector3(bayBackX, 0f, 12f), 0.15f, _white);
        Line(c.lines, new Vector3(bayFrontX, 0f, bayZ + halfL), new Vector3(bayBackX, 0f, bayZ + halfL), 0.15f, _white);
        Line(c.lines, new Vector3(bayFrontX, 0f, bayZ - halfL), new Vector3(bayBackX, 0f, bayZ - halfL), 0.15f, _white);
        Line(c.lines, new Vector3(bayFrontX, 0f, bayZ - 12f), new Vector3(bayFrontX, 0f, bayZ - halfL), 0.15f, _white);
        Line(c.lines, new Vector3(bayFrontX, 0f, bayZ + halfL), new Vector3(bayFrontX, 0f, bayZ + 12f), 0.15f, _white);
        Line(c.lines, new Vector3(bayFrontX, 0f, -10.8f), new Vector3(bayBackX, 0f, -10.8f), 0.12f, _white);
        Line(c.lines, new Vector3(bayFrontX, 0f, 10.8f), new Vector3(bayBackX, 0f, 10.8f), 0.12f, _white);

        // 车位外沿
        Line(c.lines, new Vector3(bayBackX, 0f, -13f), new Vector3(bayBackX, 0f, 13f), 0.15f, _white);

        // 起点提示线
        Line(c.lines, new Vector3(-4.5f, 0f, -6f), new Vector3(4.5f, 0f, -6f), 0.0f, _white);

        var bayCenter = Marker(c.zones, "Z2_bay_center", new Vector3(bayFrontX + 1.4f, 0f, bayZ));

        GroundLabel(c.lines, "侧方停车", new Vector3(2.0f, 0.03f, 15f), 0f, _white);
        GroundLabel(c.lines, "先把车开到车位前方再倒", new Vector3(0f, 0.03f, -14f), 0f, _white);
        Arrow(c.props, new Vector3(0f, 4.2f, 8f), 2);
        Arrow(c.props, new Vector3(7.5f, 4.2f, 0f), 2);

        var stage = new Km2Stage
        {
            number = 2,
            title = "侧方停车",
            points = new[]
            {
                Marker(c.route, "S2_0", new Vector3(0f, 0f, -20f), 0f),
                Marker(c.route, "S2_1", new Vector3(0f, 0f, 8f), 0f),
                bayCenter,
                Marker(c.route, "S2_3", new Vector3(0f, 0f, -10f), 0f)
            },
            radius = 5f,
            instruction = "沿路开过右侧车位，挂 R 挡倒进车位。\n入位要同时满足：四个角都在框内、车身摆正、停稳。\n再开出来继续走。",
            bayPointIndex = 2,
            bayCenter = bayCenter,
            baySize = new Vector2(2.8f, 6.6f),
            bayYawDeg = 0f,
            bayAlignToleranceDeg = BayTolDeg,
            bayEdgeTolerance = BayEdgeTol,
            bayRequireReverse = true,
            bayLineFatal = true,
            timeLimitSeconds = 180f
        };

        Finish(c, "Train_ParallelPark", stage, new Vector3(0f, 0f, -30f), 0f,
            new Vector3(0f, 5f, -38f), "侧方停车 · 专项训练", "parallel");
    }

    // ============================================================ 3 半坡定点

    const float SlopeZ0 = -6f, SlopeZ1 = 14f, SlopeTopZ1 = 16f, SlopeDownZ1 = 30f;
    const float SlopeRise = 1.6f;   // 20 米升 1.6 米 ≈ 4.6°，比考场的 12~15° 缓
    const float SlopeHalf = 4.5f;

    static float SlopeHeight(float z)
    {
        if (z <= SlopeZ0) return 0f;
        if (z <= SlopeZ1) return SlopeRise * (z - SlopeZ0) / (SlopeZ1 - SlopeZ0);
        if (z <= SlopeTopZ1) return SlopeRise;
        if (z <= SlopeDownZ1) return SlopeRise * (1f - (z - SlopeTopZ1) / (SlopeDownZ1 - SlopeTopZ1));
        return 0f;
    }

    static void BuildSlope()
    {
        var c = NewCtx("Train_SlopeStop");
        Pad(c.road, new Vector3(0f, 0f, -26f), new Vector2(SlopeHalf * 2f, 44f));   // 与坡道同宽（9 m），z -48..-4
        Wedge("Ramp_Up", -SlopeHalf, SlopeHalf, SlopeZ0, 0f, SlopeZ1, SlopeRise, _concrete, c.road);
        Box("Ramp_Top", new Vector3(0f, SlopeRise * 0.5f, (SlopeZ1 + SlopeTopZ1) * 0.5f),
            new Vector3(SlopeHalf * 2f, SlopeRise, SlopeTopZ1 - SlopeZ1), _concrete, c.road, GroundLayer, true);
        Wedge("Ramp_Down", -SlopeHalf, SlopeHalf, SlopeTopZ1, SlopeRise, SlopeDownZ1, 0f, _concrete, c.road);
        Pad(c.road, new Vector3(0f, 0f, 33f), new Vector2(SlopeHalf * 2f, 8f));

        float stopY = SlopeHeight(4f);
        Line(c.lines, new Vector3(-SlopeHalf, 0f, -6f + 0.01f), new Vector3(-SlopeHalf, 0f, -5.9f), 0.001f, _white); // 占位，避免空场景
        RampEdge(c.lines, -SlopeHalf);
        RampEdge(c.lines, SlopeHalf);
        Line(c.lines, new Vector3(-SlopeHalf, stopY, 4f), new Vector3(SlopeHalf, stopY, 4f), 0.3f, _yellow);
        Line(c.lines, new Vector3(-SlopeHalf, 0f, -48f), new Vector3(-SlopeHalf, 0f, -6f), 0.15f, _white);
        Line(c.lines, new Vector3(SlopeHalf, 0f, -48f), new Vector3(SlopeHalf, 0f, -6f), 0.15f, _white);

        Rail(c.props, new Vector3(-SlopeHalf - 0.25f, 0f, SlopeZ0), new Vector3(-SlopeHalf - 0.25f, SlopeRise, SlopeZ1), 0.8f, 0.15f);
        Rail(c.props, new Vector3(SlopeHalf + 0.25f, 0f, SlopeZ0), new Vector3(SlopeHalf + 0.25f, SlopeRise, SlopeZ1), 0.8f, 0.15f);
        Rail(c.props, new Vector3(-SlopeHalf - 0.25f, SlopeRise, SlopeZ1), new Vector3(-SlopeHalf - 0.25f, 0f, SlopeDownZ1), 0.8f, 0.15f);
        Rail(c.props, new Vector3(SlopeHalf + 0.25f, SlopeRise, SlopeZ1), new Vector3(SlopeHalf + 0.25f, 0f, SlopeDownZ1), 0.8f, 0.15f);

        var stopLine = Marker(c.zones, "Z3_stopline", new Vector3(0f, stopY, 4f));
        Marker(c.zones, "Z3_edge_right", new Vector3(SlopeHalf, stopY, 4f));

        GroundLabel(c.lines, "半坡定点停车", new Vector3(0f, 0.03f, -12f), 0f, _white);
        Arrow(c.props, new Vector3(0f, stopY + 4.2f, 4f), 3);

        var stage = new Km2Stage
        {
            number = 3,
            title = "半坡定点停车",
            points = new[]
            {
                Marker(c.route, "S3_0", new Vector3(0f, 0f, -26f), 0f),
                Marker(c.route, "S3_1", new Vector3(0f, 0f, -6f), 0f),
                Marker(c.route, "S3_2", new Vector3(0f, stopY, 4f), 0f),
                Marker(c.route, "S3_3", new Vector3(0f, SlopeHeight(24f), 24f), 0f)
            },
            radius = 4f,
            instruction = "上坡，前保险杠尽量贴近黄色停车线时停稳，\n车身右侧靠边线。停稳后按提示时间起步下坡。",
            requireStopAtPoint = true,
            stopPointIndex = 2,
            stopLine = stopLine,
            timeLimitSeconds = 0f
        };

        Finish(c, "Train_SlopeStop", stage, new Vector3(0f, 0f, -36f), 0f,
            new Vector3(0f, 5f, -44f), "半坡定点停车 · 专项训练", "slope");
    }

    // ============================================================ 4 直角转弯

    static void BuildCorner()
    {
        var c = NewCtx("Train_RightAngle");
        Pad(c.road, new Vector3(0f, 0f, -8f), new Vector2(9f, 44f));       // 进口：z -30..14
        Pad(c.road, new Vector3(-11.75f, 0f, 10f), new Vector2(32.5f, 9f)); // 出口：x -28..4.5, z 5.5..14.5

        Line(c.lines, new Vector3(-LaneHalf, 0f, -30f), new Vector3(-LaneHalf, 0f, 5.5f), 0.15f, _white);
        Line(c.lines, new Vector3(LaneHalf, 0f, -30f), new Vector3(LaneHalf, 0f, 14.5f), 0.15f, _white);
        Line(c.lines, new Vector3(-28f, 0f, 14.5f), new Vector3(LaneHalf, 0f, 14.5f), 0.15f, _white);
        Line(c.lines, new Vector3(-28f, 0f, 5.5f), new Vector3(-LaneHalf, 0f, 5.5f), 0.15f, _white);
        Line(c.lines, new Vector3(-LaneHalf, 0f, 5.5f), new Vector3(LaneHalf, 0f, 5.5f), 0.15f, _white);

        GroundLabel(c.lines, "直角转弯", new Vector3(0f, 0.03f, -12f), 0f, _white);
        Arrow(c.props, new Vector3(0f, 4.2f, -2f), 4);

        var lane = Lane(c.zones, "Z4_lane", new[]
        {
            new Vector3(0f, 0f, -30f),
            new Vector3(0f, 0f, 10f),
            new Vector3(-28f, 0f, 10f)
        }, LaneHalf);

        var stage = new Km2Stage
        {
            number = 4,
            title = "直角转弯",
            points = new[]
            {
                Marker(c.route, "S4_0", new Vector3(0f, 0f, -16f), 0f),
                Marker(c.route, "S4_1", new Vector3(0f, 0f, 3f), 0f),
                Marker(c.route, "S4_2", new Vector3(-12f, 0f, 10f), 270f),
                Marker(c.route, "S4_3", new Vector3(-24f, 0f, 10f), 270f)
            },
            radius = 4f,
            instruction = "进弯前贴外侧，车头过了内角再向左打满方向，\n出弯后回正。车轮压到边线判不合格。",
            lane = lane,
            laneGraceSeconds = 1.2f
        };

        Finish(c, "Train_RightAngle", stage, new Vector3(0f, 0f, -26f), 0f,
            new Vector3(0f, 5f, -34f), "直角转弯 · 专项训练", "corner");
    }

    // ============================================================ 5 曲线行驶

    static void BuildCurve()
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
            instruction = "保持低速，沿 S 弯通过。\n车轮压到边线判不合格。",
            lane = lane,
            laneGraceSeconds = 1.2f
        };

        Vector3 camPos = spawn - d0 * 9f + Vector3.up * 6.5f;
        Finish(c, "Train_CurveS", stage, spawn, yaw, camPos, "曲线行驶 · 专项训练", "curve");
    }

    // ============================================================ 主菜单场景

    static void BuildMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        camGO.transform.position = new Vector3(0f, 2f, -12f);
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.055f, 0.063f, 0.075f, 1f);
        cam.fieldOfView = 60f;
        cam.cullingMask = 0;
        camGO.AddComponent<AudioListener>();

        var menuGO = new GameObject("GameMenu");
        menuGO.AddComponent<GameMenu>();

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.2f, 0.22f, 0.26f);
        RenderSettings.fog = false;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, MenuScenePath);
        Debug.Log("[专项训练] 主菜单已生成：" + MenuScenePath);
    }

    // ============================================================ 场景骨架

    static Ctx NewCtx(string rootName)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var c = new Ctx { scene = scene };
        c.ground = NewRoot("Ground", null);
        c.road = NewRoot("Road", null);
        c.root = NewRoot(rootName, null);
        c.lines = NewRoot("Lines", c.root);
        c.props = NewRoot("Props", c.root);
        c.zones = NewRoot("Zones", c.root);
        c.route = NewRoot("Route", c.root);

        var grass = GameObject.CreatePrimitive(PrimitiveType.Plane);
        grass.name = "Ground_Grass";
        grass.transform.SetParent(c.ground, false);
        grass.transform.position = new Vector3(0f, -0.02f, 0f);
        grass.transform.localScale = new Vector3(40f, 1f, 40f);   // 400 米
        grass.GetComponent<Renderer>().sharedMaterial = _grass;
        grass.layer = GroundLayer;

        var lightGO = new GameObject("Sun_Directional");
        lightGO.transform.SetParent(c.root, false);
        lightGO.transform.rotation = Quaternion.Euler(48f, 40f, 0f);
        var sun = lightGO.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.95f, 0.87f);
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.8f;

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.48f, 0.52f, 0.58f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.0012f;
        RenderSettings.fogColor = new Color(0.74f, 0.78f, 0.82f);
        var sky = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        if (sky != null) RenderSettings.skybox = sky;

        return c;
    }

    static void Finish(Ctx c, string sceneName, Km2Stage stage, Vector3 start, float yaw, Vector3 camPos, string title,
                       string subject = null)
    {
        var carPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CarPrefabPath);
        var car = BuildPlayerCar(carPrefab, c.root);

        var startMarker = Marker(c.route, "E0_start", start, yaw);
        car.transform.position = startMarker.position;
        car.transform.rotation = startMarker.rotation;

        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        camGO.transform.SetParent(c.root, false);
        camGO.transform.position = camPos;
        var cam = camGO.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 900f;
        camGO.AddComponent<AudioListener>();
        var chase = camGO.AddComponent<ChaseCamera>();
        chase.target = car.transform;
        chase.chaseOffset = new Vector3(0f, 6.5f, -10.5f);
        chase.lookHeight = 2.2f;
        camGO.AddComponent<PauseMenu>();   // 场内暂停：Esc / 长按绿键 1.2 秒

        var dirGO = new GameObject("KM2_Director");
        dirGO.transform.SetParent(c.root, false);
        var dir = dirGO.AddComponent<Km2RouteDirector>();
        dir.car = car.GetComponent<CarController>();
        dir.examStart = startMarker;
        dir.teleportOnTutorialComplete = false;
        dir.autoBegin = true;
        dir.modeLabel = "训练";
        dir.stages = new[] { stage };
        dir.trainingMode = true;
        dir.trainingSubject = subject;
        dir.trainingTitle = stage.title;

        EditorSceneManager.MarkSceneDirty(c.scene);
        string path = TrainDir + "/" + sceneName + ".unity";
        EditorSceneManager.SaveScene(c.scene, path);
        Debug.Log("[专项训练] 已生成：" + path);
    }

    // ============================================================ 基础构件

    static Transform NewRoot(string name, Transform parent)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        return go.transform;
    }

    static void Pad(Transform road, Vector3 center, Vector2 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Pad";
        go.transform.SetParent(road, false);
        go.transform.position = new Vector3(center.x, -0.1f, center.z);
        go.transform.localScale = new Vector3(size.x, 0.2f, size.y);
        go.GetComponent<Renderer>().sharedMaterial = _asphalt;
        go.layer = GroundLayer;
    }

    static void Line(Transform parent, Vector3 a, Vector3 b, float width, Material mat)
    {
        if (width < 0.001f) return;
        Vector3 d = b - a;
        float len = d.magnitude;
        if (len < 0.01f) return;

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Line";
        go.transform.SetParent(parent, false);
        go.transform.position = (a + b) * 0.5f + Vector3.up * 0.02f;
        go.transform.rotation = Quaternion.LookRotation(d / len, Vector3.up);
        go.transform.localScale = new Vector3(width, 0.02f, len);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
    }

    static void PaintPolyline(Transform parent, Vector3[] pts, float width, Material mat)
    {
        for (int i = 0; i + 1 < pts.Length; i++)
            Line(parent, pts[i], pts[i + 1], width, mat);
    }

    static void RampEdge(Transform parent, float x)
    {
        const int steps = 20;
        Vector3 prev = new Vector3(x, SlopeHeight(SlopeZ0), SlopeZ0);
        for (int i = 1; i <= steps; i++)
        {
            float z = Mathf.Lerp(SlopeZ0, SlopeDownZ1, (float)i / steps);
            var cur = new Vector3(x, SlopeHeight(z), z);
            Line(parent, prev, cur, 0.15f, _white);
            prev = cur;
        }
    }

    static void Rail(Transform parent, Vector3 a, Vector3 b, float height, float thickness)
    {
        Vector3 d = b - a;
        float len = d.magnitude;
        if (len < 0.01f) return;

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Rail";
        go.transform.SetParent(parent, false);
        go.transform.position = (a + b) * 0.5f + Vector3.up * (height * 0.5f);
        go.transform.rotation = Quaternion.LookRotation(d / len, Vector3.up);
        go.transform.localScale = new Vector3(thickness, height, len);
        go.GetComponent<Renderer>().sharedMaterial = _wall;
        go.layer = ObstacleLayer;
    }

    static GameObject Box(string name, Vector3 center, Vector3 size, Material mat, Transform parent, int layer, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.layer = layer;
        if (!keepCollider)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
        return go;
    }

    static void Wedge(string name, float xMin, float xMax, float z0, float y0, float z1, float y1, Material mat, Transform parent)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();

        // 近端（z0，高度 y0）与远端（z1，高度 y1）共 8 个角点
        Vector3 a = new Vector3(xMin, 0f, z0), b = new Vector3(xMax, 0f, z0);
        Vector3 c = new Vector3(xMin, y0, z0), d = new Vector3(xMax, y0, z0);
        Vector3 e = new Vector3(xMin, 0f, z1), f = new Vector3(xMax, 0f, z1);
        Vector3 g = new Vector3(xMin, y1, z1), h = new Vector3(xMax, y1, z1);

        Tri(verts, tris, c, g, h); Tri(verts, tris, c, h, d);   // 顶面  +Y
        Tri(verts, tris, a, b, f); Tri(verts, tris, a, f, e);   // 底面  -Y
        Tri(verts, tris, a, e, g); Tri(verts, tris, a, g, c);   // 左侧  -X
        Tri(verts, tris, b, d, h); Tri(verts, tris, b, h, f);   // 右侧  +X
        Tri(verts, tris, a, c, d); Tri(verts, tris, a, d, b);   // 近端  -Z
        Tri(verts, tris, e, f, h); Tri(verts, tris, e, h, g);   // 远端  +Z

        var mesh = new Mesh { name = name + "_mesh" };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        go.layer = GroundLayer;
    }

    /// <summary>加一个三角形；退化（面积为 0）的直接扔掉，避免出现法线乱指的垃圾面。</summary>
    static void Tri(List<Vector3> verts, List<int> tris, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        Vector3 nrm = Vector3.Cross(p1 - p0, p2 - p0);
        if (nrm.sqrMagnitude < 1e-6f) return;
        int i = verts.Count;
        verts.Add(p0); verts.Add(p1); verts.Add(p2);
        tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
    }

    static void AddQuad(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        int i = v.Count;
        v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
        Vector3 nn = Vector3.Cross(p1 - p0, p2 - p0).normalized;
        n.Add(nn); n.Add(nn); n.Add(nn); n.Add(nn);
        t.Add(i); t.Add(i + 1); t.Add(i + 2);
        t.Add(i); t.Add(i + 2); t.Add(i + 3);
    }

    /// <summary>把折线扫成一条带子（S 弯路面用）。</summary>
    static void Ribbon(string name, Vector3[] pts, float halfWidth, Transform parent)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();

        for (int i = 0; i < pts.Length; i++)
        {
            Vector3 a = pts[Mathf.Max(0, i - 1)];
            Vector3 b = pts[Mathf.Min(pts.Length - 1, i + 1)];
            Vector3 d = b - a; d.y = 0f;
            if (d.sqrMagnitude < 1e-6f) d = Vector3.forward;
            d.Normalize();
            var side = new Vector3(-d.z, 0f, d.x) * halfWidth;
            verts.Add(pts[i] - side);
            verts.Add(pts[i] + side);
        }

        for (int i = 0; i + 1 < pts.Length; i++)
        {
            int k = i * 2;
            tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
            tris.Add(k + 1); tris.Add(k + 3); tris.Add(k + 2);
        }

        var mesh = new Mesh { name = name + "_mesh" };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = _asphalt;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        go.layer = GroundLayer;
    }

    static Vector3[] Offset(Vector3[] pts, float off)
    {
        var res = new Vector3[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            Vector3 a = pts[Mathf.Max(0, i - 1)];
            Vector3 b = pts[Mathf.Min(pts.Length - 1, i + 1)];
            Vector3 d = b - a; d.y = 0f;
            if (d.sqrMagnitude < 1e-6f) d = Vector3.forward;
            d.Normalize();
            res[i] = pts[i] + new Vector3(-d.z, 0f, d.x) * off;
        }
        return res;
    }

    static Transform Marker(Transform parent, string name, Vector3 pos, float yaw = 0f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        return go.transform;
    }

    static Km2LanePath Lane(Transform parent, string name, Vector3[] pts, float halfWidth)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var lane = go.AddComponent<Km2LanePath>();
        lane.points = pts;
        lane.halfWidth = halfWidth;
        return lane;
    }

    static void GroundLabel(Transform parent, string text, Vector3 pos, float yaw, Material mat)
    {
        var go = new GameObject("Label_" + text);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(90f, yaw, 0f);

        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (tm.font == null) tm.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        tm.fontSize = 90;
        tm.characterSize = 0.035f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = mat != null ? mat.color : Color.white;
    }

    static void Arrow(Transform props, Vector3 pos, int stageIndex)
    {
        var go = new GameObject("Stop_" + stageIndex);
        go.transform.SetParent(props, false);
        go.transform.position = pos;

        var tm = go.AddComponent<TextMesh>();
        tm.text = "▼";
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (tm.font == null) tm.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        tm.fontSize = 90;
        tm.characterSize = 0.28f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = new Color(1f, 0.85f, 0.2f);

        go.AddComponent<Billboard>();
        var marker = go.AddComponent<StopMarker>();
        marker.stageIndex = stageIndex;
    }

    static void Cones(GameObject conePrefab, Transform props)
    {
        var pts = new[]
        {
            new Vector3(-3f, 0f, -10f), new Vector3(3f, 0f, -10f),
            new Vector3(-3f, 0f, -14f), new Vector3(3f, 0f, -14f)
        };
        for (int i = 0; i < pts.Length; i++)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(conePrefab);
            go.name = "cone_edge_" + i;
            go.transform.SetParent(props, true);
            go.transform.position = pts[i];
        }
    }

    static GameObject BuildPlayerCar(GameObject prefab, Transform parent)
    {
        var root = new GameObject("PlayerCar");
        root.transform.SetParent(parent, false);

        var visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        visual.name = "Visual";
        visual.transform.SetParent(root.transform, false);
        FitVehicle(visual.transform, Vector3.zero, 0f, 4.5f);

        var input = root.AddComponent<CarInput>();
        // 这套工程就是为这块四键板做的：钉死预设，别让 Auto 在设备枚举慢一拍时退回 X1K4
        input.profile = ControlProfileKind.External4Pad;

        var controller = root.AddComponent<CarController>();
        controller.rampCalibrationY = 0f;

        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.mass = 1200f;

        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.75f, 0.15f);
        box.size = new Vector3(1.7f, 1.5f, 4.4f);

        var resetter = root.AddComponent<OffTrackResetter>();
        resetter.groundMask = 1 << GroundLayer;
        resetter.roadRootName = "Road";

        // 原型车模偏大（2.05 × 4.5 m），统一缩到 0.8 倍
        Km2CarScale.Apply(root);

        return root;
    }

    static Bounds GetBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    static void FitVehicle(Transform t, Vector3 position, float yaw, float targetLength)
    {
        t.position = position;
        t.rotation = Quaternion.Euler(0f, yaw, 0f);

        var b = GetBounds(t.gameObject);
        float length = Mathf.Max(b.size.x, b.size.z);
        if (length > 0.01f) t.localScale *= targetLength / length;
        if (b.size.x > b.size.z) t.rotation = Quaternion.Euler(0f, yaw + 90f, 0f);

        b = GetBounds(t.gameObject);
        t.position += new Vector3(0f, position.y - b.min.y, 0f);
    }

    // ============================================================ 账户

    static Material Mat(string name, Color color, float smoothness)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        var shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Diffuse");
        var mat = new Material(shader) { color = color };
        mat.SetFloat("_Glossiness", smoothness);
        mat.SetFloat("_Metallic", 0f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void SetupBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        void Add(string path)
        {
            if (System.IO.File.Exists(path))
                scenes.Add(new EditorBuildSettingsScene(path, true));
        }
        Add(MenuScenePath);
        Add("Assets/Scenes/Test.unity");
        Add("Assets/Scenes/Km2_Exam.unity");
        Add(TrainDir + "/Train_BayReverse.unity");
        Add(TrainDir + "/Train_ParallelPark.unity");
        Add(TrainDir + "/Train_SlopeStop.unity");
        Add(TrainDir + "/Train_RightAngle.unity");
        Add(TrainDir + "/Train_CurveS.unity");

        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[专项训练] Build Settings 已更新，共 " + scenes.Count + " 个场景，菜单排第一");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
