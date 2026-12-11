using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 一键生成科目二考场场景：一条完整的考试路线（倒车入库 → 侧方停车 → 坡道定点停车和起步
/// → 直角转弯 → 曲线行驶），带标准尺寸的标线、坡道、护栏、绿化和灯光。
///
/// 菜单：科目二 / 生成科目二考场场景
/// 场景：Assets/Scenes/Km2_Exam.unity
///
/// 所有坐标都写在这里，改尺寸只改常量；判定用的库位、停车线、车道中心线也在这里一起生成，
/// 保证「看到的线」和「判定用的线」是同一份数据。
/// </summary>
public static class Km2ExamGroundBuilder
{
    public const string ScenePath = "Assets/Scenes/Km2_Exam.unity";

    const string CarPrefabPath = "Assets/Models/Awbmecreations/Mobile Optimize-Free Low Poly Cars/Prefabs/Hatchback Car_15.prefab";
    const string ParkedCarPath = "Assets/Models/Awbmecreations/Mobile Optimize-Free Low Poly Cars/Prefabs/Classic Car_9.prefab";
    const string ConePrefabPath = "Assets/Models/Assets Storms/Cone/Prefabs/cone.prefab";
    const string PackRoot = "Assets/Models/Pandazole_Ultimate_Pack/Pandazole City Town Pack/Prefabs/";

    const int GroundLayer = 9;     // Ramp 层：路面和草地都在这层，靠根物体名区分是否出界
    const int ObstacleLayer = 8;   // Obstacle 层：车撞不穿的东西

    // ---------------- 场地 ----------------
    const float YardXMin = -52f, YardXMax = 38f;
    const float YardZMin = -30f, YardZMax = 42f;

    // ---------------- 科目 1 / 2 共用的通道（沿 +X，z = -20）----------------
    const float AisleZ = -20f;
    const float AisleHalf = 3.25f;      // 通道宽 6.5 米
    const float AisleXStart = -36f;
    const float AisleXEnd = 26f;

    // 科目 1：倒车入库。库位在通道北侧，库长沿 Z
    const float Bay1X = -23f;
    const float Bay1Width = 2.5f;       // 沿 X
    const float Bay1Length = 5.4f;      // 沿 Z（进深）
    const float StartLine1X = -19f;     // 倒车起点线

    // 科目 2：侧方停车。车位在通道南侧，车位长沿 X
    const float Bay2XMin = -4f, Bay2XMax = 2f;
    const float Bay2Width = 2.5f;       // 沿 Z
    const float Bay2Length = 6.0f;      // 沿 X

    // 科目 3：坡道。车道沿 +Z，中心 x = 32.25
    const float RampXMin = 30.25f, RampXMax = 34.25f;
    const float RampUpZ0 = -14f, RampUpZ1 = 6f;
    const float RampTopZ1 = 10f, RampDownZ1 = 30f;
    const float RampRise = 2.6f;
    const float StopLineZ = 0f;

    // 科目 4：直角转弯。左转进西向车道
    const float CornerZ = 36f;          // 出口车道中心线
    const float CornerX = 32.25f;       // 进口车道中心线
    const float CornerLaneHalf = 2f;    // 车道宽 4 米
    const float CornerEndX = 22f;

    // 科目 5：曲线行驶。两个半径 8 米的圆弧
    const float CurveR = 8f;
    static readonly Vector3 CurveP0 = new Vector3(22f, 0f, 36f);   // 起点，朝西
    static readonly Vector3 CurveC1 = new Vector3(22f, 0f, 28f);   // 第一个圆心（左转）
    static readonly Vector3 CurveC2 = new Vector3(6f, 0f, 28f);    // 第二个圆心（右转）
    static readonly Vector3 CurveEnd = new Vector3(-16f, 0f, 20f); // 终点

    const float LaneHalf = 2f;

    static Material _asphalt, _grass, _white, _yellow, _wall, _concrete, _cone;

    [MenuItem("科目二/生成科目二考场场景", false, 2)]
    public static void BuildFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    public static bool Build()
    {
        EnsureFolder("Assets/Scenes");
        EnsureFolder("Assets/Materials");

        var carPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CarPrefabPath);
        var conePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ConePrefabPath);
        if (carPrefab == null)
        {
            Debug.LogError("[科目二] 找不到车模型：" + CarPrefabPath);
            return false;
        }

        _asphalt = MakeMaterial("M_Asphalt", new Color(0.22f, 0.23f, 0.25f), 0.15f);
        _grass = MakeMaterial("M_Grass", new Color(0.33f, 0.42f, 0.26f), 0.05f);
        _white = MakeMaterial("M_LineWhite", new Color(0.93f, 0.93f, 0.90f), 0.25f);
        _yellow = MakeMaterial("M_LineYellow", new Color(0.92f, 0.76f, 0.12f), 0.25f);
        _wall = MakeMaterial("M_Wall", new Color(0.86f, 0.86f, 0.84f), 0.2f);
        _concrete = MakeMaterial("M_Concrete", new Color(0.55f, 0.56f, 0.57f), 0.1f);
        _cone = MakeMaterial("M_Cone", new Color(0.86f, 0.24f, 0.08f), 0.22f);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rng = new System.Random(20261208);

        var root = new GameObject("Km2_Exam").transform;
        // 路面和草地必须是场景根物体：OffTrackResetter 靠「根物体名是不是 Road」判断有没有开出路面
        var ground = NewRoot("Ground", null);
        var road = NewRoot("Road", null);
        var lines = NewRoot("Lines", root);
        var props = NewRoot("Props", root);
        var markers = NewRoot("Markers", root);
        var zones = NewRoot("Zones", root);
        var route = NewRoot("Route", root);

        // ---------------- 地面 ----------------
        var grass = GameObject.CreatePrimitive(PrimitiveType.Plane);
        grass.name = "Ground_Grass";
        grass.transform.SetParent(ground, false);
        grass.transform.position = new Vector3(-5f, -0.02f, 6f);
        grass.transform.localScale = new Vector3(60f, 1f, 60f);   // 600 米
        grass.GetComponent<Renderer>().sharedMaterial = _grass;
        grass.layer = GroundLayer;

        float yardW = YardXMax - YardXMin;
        float yardD = YardZMax - YardZMin;
        var yard = GameObject.CreatePrimitive(PrimitiveType.Plane);
        yard.name = "Yard_Asphalt";
        yard.transform.SetParent(road, false);
        yard.transform.position = new Vector3((YardXMin + YardXMax) * 0.5f, 0f, (YardZMin + YardZMax) * 0.5f);
        yard.transform.localScale = new Vector3(yardW / 10f, 1f, yardD / 10f);
        yard.GetComponent<Renderer>().sharedMaterial = _asphalt;
        yard.layer = GroundLayer;

        // ---------------- 坡道 ----------------
        BuildWedge("Ramp_Up", RampXMin, RampXMax, RampUpZ0, 0f, RampUpZ1, RampRise, _concrete, road);
        BuildWedge("Ramp_Down", RampXMin, RampXMax, RampTopZ1, RampRise, RampDownZ1, 0f, _concrete, road);
        Box("Ramp_Top", new Vector3((RampXMin + RampXMax) * 0.5f, RampRise * 0.5f, (RampUpZ1 + RampTopZ1) * 0.5f),
            new Vector3(RampXMax - RampXMin, RampRise, RampTopZ1 - RampUpZ1), _concrete, road, GroundLayer, true);

        // 坡道两侧护栏
        BuildRail(props, new Vector3(RampXMin - 0.2f, 0f, RampUpZ0), new Vector3(RampXMin - 0.2f, RampRise, RampUpZ1), 0.7f, 0.15f);
        BuildRail(props, new Vector3(RampXMax + 0.2f, 0f, RampUpZ0), new Vector3(RampXMax + 0.2f, RampRise, RampUpZ1), 0.7f, 0.15f);
        BuildRail(props, new Vector3(RampXMin - 0.2f, RampRise, RampUpZ1), new Vector3(RampXMin - 0.2f, RampRise, RampTopZ1), 0.7f, 0.15f);
        BuildRail(props, new Vector3(RampXMax + 0.2f, RampRise, RampUpZ1), new Vector3(RampXMax + 0.2f, RampRise, RampTopZ1), 0.7f, 0.15f);
        BuildRail(props, new Vector3(RampXMin - 0.2f, RampRise, RampTopZ1), new Vector3(RampXMin - 0.2f, 0f, RampDownZ1), 0.7f, 0.15f);
        BuildRail(props, new Vector3(RampXMax + 0.2f, RampRise, RampTopZ1), new Vector3(RampXMax + 0.2f, 0f, RampDownZ1), 0.7f, 0.15f);

        // ---------------- 标线 ----------------
        float aisleSouth = AisleZ - AisleHalf;
        float aisleNorth = AisleZ + AisleHalf;
        float bay1XMin = Bay1X - Bay1Width * 0.5f, bay1XMax = Bay1X + Bay1Width * 0.5f;
        float bay1ZNear = aisleNorth, bay1ZFar = aisleNorth + Bay1Length;
        float bay2ZNear = aisleSouth, bay2ZFar = aisleSouth - Bay2Width;

        // 通道南边线（侧方车位处断开）
        PaintLine(lines, new Vector3(AisleXStart, 0f, aisleSouth), new Vector3(Bay2XMin, 0f, aisleSouth), 0.15f, _white);
        PaintLine(lines, new Vector3(Bay2XMax, 0f, aisleSouth), new Vector3(AisleXEnd, 0f, aisleSouth), 0.15f, _white);
        // 侧方车位三边
        PaintLine(lines, new Vector3(Bay2XMin, 0f, bay2ZNear), new Vector3(Bay2XMin, 0f, bay2ZFar), 0.15f, _white);
        PaintLine(lines, new Vector3(Bay2XMax, 0f, bay2ZNear), new Vector3(Bay2XMax, 0f, bay2ZFar), 0.15f, _white);
        PaintLine(lines, new Vector3(Bay2XMin, 0f, bay2ZFar), new Vector3(Bay2XMax, 0f, bay2ZFar), 0.15f, _white);

        // 通道北边线（倒车入库库口处断开）
        PaintLine(lines, new Vector3(AisleXStart, 0f, aisleNorth), new Vector3(bay1XMin, 0f, aisleNorth), 0.15f, _white);
        PaintLine(lines, new Vector3(bay1XMax, 0f, aisleNorth), new Vector3(AisleXEnd, 0f, aisleNorth), 0.15f, _white);
        // 倒车入库库位三边
        PaintLine(lines, new Vector3(bay1XMin, 0f, bay1ZNear), new Vector3(bay1XMin, 0f, bay1ZFar), 0.15f, _yellow);
        PaintLine(lines, new Vector3(bay1XMax, 0f, bay1ZNear), new Vector3(bay1XMax, 0f, bay1ZFar), 0.15f, _yellow);
        PaintLine(lines, new Vector3(bay1XMin, 0f, bay1ZFar), new Vector3(bay1XMax, 0f, bay1ZFar), 0.15f, _yellow);
        // 倒车起点线
        PaintLine(lines, new Vector3(StartLine1X, 0f, aisleSouth), new Vector3(StartLine1X, 0f, aisleNorth), 0.2f, _yellow);

        // 坡道车道边线（跟着坡面走）
        PaintRampEdge(lines, RampXMin);
        PaintRampEdge(lines, RampXMax);
        // 坡道停车线
        float stopY = RampHeight(StopLineZ);
        PaintLine(lines, new Vector3(RampXMin, stopY, StopLineZ), new Vector3(RampXMax, stopY, StopLineZ), 0.3f, _yellow);

        // 直角转弯：进口车道延伸到路口，再画出口车道
        float cornerInnerX = CornerX - CornerLaneHalf;
        float cornerOuterX = CornerX + CornerLaneHalf;
        float cornerInnerZ = CornerZ - CornerLaneHalf;
        float cornerOuterZ = CornerZ + CornerLaneHalf;
        PaintLine(lines, new Vector3(cornerInnerX, 0f, RampDownZ1), new Vector3(cornerInnerX, 0f, cornerInnerZ), 0.15f, _white);
        PaintLine(lines, new Vector3(cornerOuterX, 0f, RampDownZ1), new Vector3(cornerOuterX, 0f, cornerOuterZ), 0.15f, _white);
        PaintLine(lines, new Vector3(cornerInnerX, 0f, cornerInnerZ), new Vector3(CornerEndX, 0f, cornerInnerZ), 0.15f, _white);
        PaintLine(lines, new Vector3(cornerOuterX, 0f, cornerOuterZ), new Vector3(CornerEndX, 0f, cornerOuterZ), 0.15f, _white);

        // 曲线行驶：两侧边线
        var curveCenter = BuildCurveCenterline();
        PaintPolyline(lines, Offset(curveCenter, LaneHalf), 0.15f, _white);
        PaintPolyline(lines, Offset(curveCenter, -LaneHalf), 0.15f, _white);
        // 终点线
        PaintLine(lines, new Vector3(CurveEnd.x, 0f, CurveEnd.z - LaneHalf), new Vector3(CurveEnd.x, 0f, CurveEnd.z + LaneHalf), 0.3f, _yellow);

        // ---------------- 判定用的锚点 ----------------
        var bay1Anchor = Marker(zones, "Z1_bay_center", new Vector3(Bay1X, 0f, bay1ZNear + Bay1Length * 0.5f));
        var bay2Anchor = Marker(zones, "Z2_bay_center", new Vector3((Bay2XMin + Bay2XMax) * 0.5f, 0f, bay2ZNear - Bay2Width * 0.5f));
        var stopLine = Marker(zones, "Z3_stopline", new Vector3((RampXMin + RampXMax) * 0.5f, stopY, StopLineZ));
        Marker(zones, "Z3_edge_right", new Vector3(RampXMax, stopY, StopLineZ));

        var lane4 = BuildLane(zones, "Z4_lane",
            new[]
            {
                new Vector3(CornerX, 0f, 28f),
                new Vector3(CornerX, 0f, CornerZ),
                new Vector3(CornerEndX, 0f, CornerZ)
            }, CornerLaneHalf);

        var lane5 = BuildLane(zones, "Z5_lane", curveCenter, LaneHalf);

        // ---------------- 路线航点 ----------------
        var s1 = new Km2Stage
        {
            number = 1,
            title = "倒车入库",
            points = new[]
            {
                Marker(route, "S1_0", new Vector3(-34f, 0f, AisleZ), 90f),
                Marker(route, "S1_1", new Vector3(StartLine1X, 0f, AisleZ), 90f),
                bay1Anchor,
                Marker(route, "S1_3", new Vector3(-12f, 0f, AisleZ), 90f)
            },
            radius = 3.5f,
            instruction = "沿通道开到黄色起点线，挂 R 挡把车倒进北侧库位。\n入位要同时满足：四个角都在库内、车身摆正、停稳。\n再挂前进挡开出来。",
            bayPointIndex = 2,
            bayCenter = bay1Anchor,
            baySize = new Vector2(Bay1Width, Bay1Length),
            bayYawDeg = 0f,
            bayAlignToleranceDeg = 15f,
            bayEdgeTolerance = 0.15f,
            timeLimitSeconds = 300f
        };

        var s2 = new Km2Stage
        {
            number = 2,
            title = "侧方停车",
            points = new[]
            {
                Marker(route, "S2_0", new Vector3(-10f, 0f, AisleZ), 90f),
                Marker(route, "S2_1", new Vector3(6f, 0f, AisleZ), 90f),
                bay2Anchor,
                Marker(route, "S2_3", new Vector3(12f, 0f, AisleZ), 90f)
            },
            radius = 3.5f,
            instruction = "沿通道开过南侧车位，挂 R 挡倒车入位。\n入位要同时满足：四个角都在库内、车身摆正、停稳。\n再开出来继续往前走。",
            bayPointIndex = 2,
            bayCenter = bay2Anchor,
            baySize = new Vector2(Bay2Width, Bay2Length),
            bayYawDeg = 90f,
            bayAlignToleranceDeg = 15f,
            bayEdgeTolerance = 0.15f,
            timeLimitSeconds = 150f
        };

        var s3 = new Km2Stage
        {
            number = 3,
            title = "坡道定点停车和起步",
            points = new[]
            {
                Marker(route, "S3_0", new Vector3(22f, 0f, AisleZ), 90f),
                Marker(route, "S3_1", new Vector3(CornerX, 0f, -18f), 0f),
                Marker(route, "S3_2", new Vector3(CornerX, stopY, StopLineZ), 0f),
                Marker(route, "S3_3", new Vector3(CornerX, RampHeight(26f), 26f), 0f)
            },
            radius = 3f,
            instruction = "上坡，在黄色停车线前停稳：前保险杠尽量贴近停车线，\n车身右侧靠边线。停稳后按提示时间起步下坡。",
            requireStopAtPoint = true,
            stopPointIndex = 2,
            stopLine = stopLine,
            timeLimitSeconds = 0f
        };

        var s4 = new Km2Stage
        {
            number = 4,
            title = "直角转弯",
            points = new[]
            {
                Marker(route, "S4_0", new Vector3(CornerX, RampHeight(28f), 28f), 0f),
                Marker(route, "S4_1", new Vector3(CornerX, 0f, CornerZ), 0f),
                Marker(route, "S4_2", new Vector3(24f, 0f, CornerZ), 270f)
            },
            radius = 3.5f,
            instruction = "减速进直角弯，贴外侧打方向左转。\n车轮压到边线判不合格。",
            lane = lane4
        };

        var s5 = new Km2Stage
        {
            number = 5,
            title = "曲线行驶",
            points = new[]
            {
                Marker(route, "S5_0", CurveP0, 270f),
                Marker(route, "S5_1", new Vector3(14f, 0f, 28f), 180f),
                Marker(route, "S5_2", new Vector3(6f, 0f, 20f), 270f),
                Marker(route, "S5_3", CurveEnd, 270f)
            },
            radius = 4f,
            instruction = "保持低速，沿 S 弯通过。\n车轮压到边线判不合格。",
            lane = lane5
        };

        // ---------------- 停车箭头 ----------------
        StopArrow(markers, new Vector3(StartLine1X, 4.2f, AisleZ), 1, new Color(1f, 0.35f, 0.35f));
        StopArrow(markers, new Vector3(Bay1X, 4.2f, bay1ZNear + Bay1Length * 0.5f), 1, new Color(1f, 0.85f, 0.2f));
        StopArrow(markers, new Vector3(6f, 4.2f, AisleZ), 2, new Color(1f, 0.35f, 0.35f));
        StopArrow(markers, new Vector3((Bay2XMin + Bay2XMax) * 0.5f, 4.2f, bay2ZNear - Bay2Width * 0.5f), 2, new Color(1f, 0.85f, 0.2f));
        StopArrow(markers, new Vector3(CornerX, stopY + 4.2f, StopLineZ), 3, new Color(1f, 0.85f, 0.2f));

        // ---------------- 地面项目名 ----------------
        GroundLabel(lines, "1 倒车入库", new Vector3(Bay1X, 0.03f, bay1ZFar + 2.2f), 0f, _white);
        GroundLabel(lines, "2 侧方停车", new Vector3((Bay2XMin + Bay2XMax) * 0.5f, 0.03f, bay2ZFar - 2.2f), 0f, _white);
        GroundLabel(lines, "3 坡道定点", new Vector3(RampXMin - 4.5f, 0.03f, -8f), 90f, _white);
        GroundLabel(lines, "4 直角转弯", new Vector3(CornerX + 6.5f, 0.03f, CornerZ), 90f, _white);
        GroundLabel(lines, "5 曲线行驶", new Vector3(-2f, 0.03f, 26f), 0f, _white);

        // ---------------- 围栏 / 绿化 / 道具 ----------------
        BuildFence(props);
        BuildGreenery(props, rng);
        BuildSigns(props);
        BuildGate(props);
        if (conePrefab != null) BuildCones(conePrefab, props);

        // ---------------- 教练车 ----------------
        var car = BuildPlayerCar(carPrefab, root);

        if (AssetDatabase.LoadAssetAtPath<GameObject>(ParkedCarPath) != null)
        {
            PlaceParkedCar(ParkedCarPath, new Vector3(-44f, 0f, -27f), 90f, props, "ParkedCar_1");
            PlaceParkedCar(ParkedCarPath, new Vector3(-40f, 0f, -27f), 90f, props, "ParkedCar_2");
        }

        // ---------------- 相机 ----------------
        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        camGO.transform.SetParent(root, false);
        camGO.transform.position = new Vector3(-47f, 4f, AisleZ);
        var cam = camGO.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 900f;
        camGO.AddComponent<AudioListener>();
        var chase = camGO.AddComponent<ChaseCamera>();
        chase.target = car.transform;
        camGO.AddComponent<PauseMenu>();   // 场内暂停：Esc / 长按绿键 1.2 秒

        // ---------------- 灯光 / 环境 ----------------
        var lightGO = new GameObject("Sun_Directional");
        lightGO.transform.SetParent(root, false);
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

        // ---------------- 考试导演 ----------------
        var examStart = Marker(route, "E0_examStart", new Vector3(-44f, 0f, AisleZ), 90f);
        car.transform.position = examStart.position;
        car.transform.rotation = examStart.rotation;

        var directorGO = new GameObject("KM2_Director");
        directorGO.transform.SetParent(root, false);
        var director = directorGO.AddComponent<Km2RouteDirector>();
        director.car = car.GetComponent<CarController>();
        director.examStart = examStart;
        director.teleportOnTutorialComplete = false;
        director.autoBegin = true;
        director.stages = new[] { s1, s2, s3, s4, s5 };

        var levelGO = new GameObject("KM2_LevelManager");
        levelGO.transform.SetParent(root, false);
        var level = levelGO.AddComponent<LevelManager>();
        level.exam = director;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();

        Selection.activeGameObject = car;
        Debug.Log("[科目二] 考场场景已生成：" + ScenePath);
        return true;
    }

    // ---------------- 坡道高度 ----------------

    static float RampHeight(float z)
    {
        if (z <= RampUpZ0) return 0f;
        if (z <= RampUpZ1) return RampRise * (z - RampUpZ0) / (RampUpZ1 - RampUpZ0);
        if (z <= RampTopZ1) return RampRise;
        if (z <= RampDownZ1) return RampRise * (1f - (z - RampTopZ1) / (RampDownZ1 - RampTopZ1));
        return 0f;
    }

    static void PaintRampEdge(Transform parent, float x)
    {
        const int steps = 22;
        float z0 = RampUpZ0, z1 = RampDownZ1;
        Vector3 prev = new Vector3(x, RampHeight(z0), z0);
        for (int i = 1; i <= steps; i++)
        {
            float z = Mathf.Lerp(z0, z1, (float)i / steps);
            Vector3 cur = new Vector3(x, RampHeight(z), z);
            PaintLine(parent, prev, cur, 0.15f, _white);
            prev = cur;
        }
    }

    // ---------------- 曲线中心线 ----------------

    static Vector3[] BuildCurveCenterline()
    {
        var pts = new List<Vector3>();
        const int seg = 12;

        for (int i = 0; i <= seg; i++)
        {
            float a = Mathf.Lerp(90f, 180f, (float)i / seg) * Mathf.Deg2Rad;
            pts.Add(new Vector3(CurveC1.x + CurveR * Mathf.Cos(a), 0f, CurveC1.z + CurveR * Mathf.Sin(a)));
        }
        for (int i = 1; i <= seg; i++)
        {
            float a = Mathf.Lerp(0f, -90f, (float)i / seg) * Mathf.Deg2Rad;
            pts.Add(new Vector3(CurveC2.x + CurveR * Mathf.Cos(a), 0f, CurveC2.z + CurveR * Mathf.Sin(a)));
        }
        pts.Add(CurveEnd);
        return pts.ToArray();
    }

    /// <summary>把折线整体向一侧平移 off 米（画边线用）。</summary>
    static Vector3[] Offset(Vector3[] pts, float off)
    {
        var res = new Vector3[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            Vector3 a = pts[Mathf.Max(0, i - 1)];
            Vector3 b = pts[Mathf.Min(pts.Length - 1, i + 1)];
            Vector3 d = (b - a);
            d.y = 0f;
            if (d.sqrMagnitude < 1e-6f) d = Vector3.forward;
            d.Normalize();
            Vector3 side = new Vector3(-d.z, 0f, d.x);
            res[i] = pts[i] + side * off;
        }
        return res;
    }

    // ---------------- 基础构件 ----------------

    static Transform NewRoot(string name, Transform parent)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        return go.transform;
    }

    static Transform Marker(Transform parent, string name, Vector3 pos, float yaw = 0f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        return go.transform;
    }

    static Km2LanePath BuildLane(Transform parent, string name, Vector3[] pts, float halfWidth)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var lane = go.AddComponent<Km2LanePath>();
        lane.points = pts;
        lane.halfWidth = halfWidth;
        return lane;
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

    /// <summary>画一条地面标线：从 a 到 b，宽度 width，贴在地面上方一点点。</summary>
    static void PaintLine(Transform parent, Vector3 a, Vector3 b, float width, Material mat)
    {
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
            PaintLine(parent, pts[i], pts[i + 1], width, mat);
    }

    /// <summary>护栏：一根贴着坡面走的方柱，放在 Obstacle 层，车撞不穿。</summary>
    static void BuildRail(Transform parent, Vector3 a, Vector3 b, float height, float thickness)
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

    /// <summary>实心楔形（坡道用）：顶面从 (z0,y0) 斜到 (z1,y1)，底面贴地。</summary>
    static GameObject BuildWedge(string name, float xMin, float xMax, float z0, float y0, float z1, float y1, Material mat, Transform parent)
    {
        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var tris = new List<int>();

        Vector3 a = new Vector3(xMin, 0f, z0), b = new Vector3(xMax, 0f, z0);
        Vector3 c = new Vector3(xMin, y0, z0), d = new Vector3(xMax, y0, z0);
        Vector3 e = new Vector3(xMin, 0f, z1), f = new Vector3(xMax, 0f, z1);
        Vector3 g = new Vector3(xMin, y1, z1), h = new Vector3(xMax, y1, z1);

        AddQuad(verts, normals, tris, c, d, h, g);   // 顶面
        AddQuad(verts, normals, tris, a, b, d, c);   // 前
        AddQuad(verts, normals, tris, e, f, h, g);   // 后
        AddQuad(verts, normals, tris, a, c, g, e);   // 左
        AddQuad(verts, normals, tris, b, d, h, f);   // 右

        var mesh = new Mesh();
        mesh.name = name;
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        var mc = go.AddComponent<MeshCollider>();
        mc.sharedMesh = mesh;
        go.layer = GroundLayer;
        return go;
    }

    /// <summary>追加一个双面四边形：正反两面各有一份顶点和法线，不依赖绕序。</summary>
    static void AddQuad(List<Vector3> verts, List<Vector3> normals, List<int> tris,
        Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
        if (n.sqrMagnitude < 1e-8f) n = Vector3.Cross(p2 - p0, p3 - p0);
        n.Normalize();

        int baseIndex = verts.Count;
        verts.Add(p0); verts.Add(p1); verts.Add(p2); verts.Add(p3);
        normals.Add(n); normals.Add(n); normals.Add(n); normals.Add(n);
        tris.Add(baseIndex); tris.Add(baseIndex + 1); tris.Add(baseIndex + 2);
        tris.Add(baseIndex); tris.Add(baseIndex + 2); tris.Add(baseIndex + 3);

        int back = verts.Count;
        verts.Add(p0); verts.Add(p1); verts.Add(p2); verts.Add(p3);
        normals.Add(-n); normals.Add(-n); normals.Add(-n); normals.Add(-n);
        tris.Add(back); tris.Add(back + 2); tris.Add(back + 1);
        tris.Add(back); tris.Add(back + 3); tris.Add(back + 2);
    }

    static void StopArrow(Transform parent, Vector3 pos, int stageIndex, Color color)
    {
        var go = new GameObject("Stop_" + stageIndex);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        var tm = go.AddComponent<TextMesh>();
        tm.text = "▼";
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (tm.font == null) tm.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        tm.fontSize = 90;
        tm.characterSize = 0.28f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;

        go.AddComponent<Billboard>();
        var marker = go.AddComponent<StopMarker>();
        marker.stageIndex = stageIndex;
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
        tm.characterSize = 0.18f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = mat != null ? mat.color : Color.white;
    }

    // ---------------- 围栏 / 绿化 / 道具 ----------------

    static void BuildFence(Transform props)
    {
        float h = 1.0f, t = 0.2f;
        float cx = (YardXMin + YardXMax) * 0.5f, cz = (YardZMin + YardZMax) * 0.5f;
        float w = YardXMax - YardXMin, d = YardZMax - YardZMin;

        Box("Fence_N", new Vector3(cx, h * 0.5f, YardZMax), new Vector3(w + t, h, t), _wall, props, ObstacleLayer, true);
        Box("Fence_S", new Vector3(cx, h * 0.5f, YardZMin), new Vector3(w + t, h, t), _wall, props, ObstacleLayer, true);
        Box("Fence_E", new Vector3(YardXMax, h * 0.5f, cz), new Vector3(t, h, d + t), _wall, props, ObstacleLayer, true);
        Box("Fence_W", new Vector3(YardXMin, h * 0.5f, cz), new Vector3(t, h, d + t), _wall, props, ObstacleLayer, true);
    }

    static void BuildGreenery(Transform props, System.Random rng)
    {
        string[] trees = { "Prop_Tree_01", "Prop_Tree_02", "Prop_Tree_03", "Prop_Tree_04",
                           "Prop_Tree_05", "Prop_Tree_06", "Prop_Tree_07", "Prop_Tree_08" };
        string[] bushes = { "Prop_Bush_01", "Prop_Bush_02" };

        // 围栏外一圈行道树
        for (float x = YardXMin - 6f; x <= YardXMax + 6f; x += 11f)
        {
            PlacePackProp(trees[rng.Next(trees.Length)], new Vector3(x, 0f, YardZMax + 5f), (float)rng.NextDouble() * 360f, 5.5f, props, "Tree_N");
            PlacePackProp(trees[rng.Next(trees.Length)], new Vector3(x, 0f, YardZMin - 5f), (float)rng.NextDouble() * 360f, 5.5f, props, "Tree_S");
        }
        for (float z = YardZMin + 6f; z <= YardZMax - 6f; z += 11f)
        {
            PlacePackProp(trees[rng.Next(trees.Length)], new Vector3(YardXMin - 5f, 0f, z), (float)rng.NextDouble() * 360f, 5.5f, props, "Tree_W");
            PlacePackProp(trees[rng.Next(trees.Length)], new Vector3(YardXMax + 5f, 0f, z), (float)rng.NextDouble() * 360f, 5.5f, props, "Tree_E");
        }

        // 围栏脚下的灌木
        for (float x = YardXMin + 4f; x <= YardXMax - 4f; x += 9f)
        {
            PlacePackProp(bushes[rng.Next(bushes.Length)], new Vector3(x, 0f, YardZMax + 1.2f), (float)rng.NextDouble() * 360f, 1.1f, props, "Bush_N");
            PlacePackProp(bushes[rng.Next(bushes.Length)], new Vector3(x, 0f, YardZMin - 1.2f), (float)rng.NextDouble() * 360f, 1.1f, props, "Bush_S");
        }

        // 第二圈树，把远处的草地填一填
        for (float x = YardXMin - 18f; x <= YardXMax + 18f; x += 13f)
        {
            PlacePackProp(trees[rng.Next(trees.Length)], new Vector3(x + (float)rng.NextDouble() * 4f, 0f, YardZMax + 16f + (float)rng.NextDouble() * 6f), (float)rng.NextDouble() * 360f, 7f, props, "Tree_N2");
            PlacePackProp(trees[rng.Next(trees.Length)], new Vector3(x + (float)rng.NextDouble() * 4f, 0f, YardZMin - 16f - (float)rng.NextDouble() * 6f), (float)rng.NextDouble() * 360f, 7f, props, "Tree_S2");
        }
        for (float z = YardZMin - 6f; z <= YardZMax + 6f; z += 13f)
        {
            PlacePackProp(trees[rng.Next(trees.Length)], new Vector3(YardXMin - 16f - (float)rng.NextDouble() * 6f, 0f, z), (float)rng.NextDouble() * 360f, 7f, props, "Tree_W2");
            PlacePackProp(trees[rng.Next(trees.Length)], new Vector3(YardXMax + 16f + (float)rng.NextDouble() * 6f, 0f, z), (float)rng.NextDouble() * 360f, 7f, props, "Tree_E2");
        }

        // 远处的楼，给天际线一点层次
        string[] buildings = { "Env_CommercialBuilding_01", "Env_CompanyBuilding_02", "Env_ResidentBuilding_03",
                               "Env_Motel_02", "Env_CommercialBuilding_04", "Env_ResidentBuilding_05" };
        Vector3[] spots =
        {
            new Vector3(-70f, 0f, 70f), new Vector3(-30f, 0f, 78f), new Vector3(20f, 0f, 80f),
            new Vector3(70f, 0f, 60f), new Vector3(80f, 0f, -10f), new Vector3(-80f, 0f, -20f)
        };
        for (int i = 0; i < spots.Length; i++)
            PlacePackProp(buildings[i % buildings.Length], spots[i], 0f, 14f + (float)rng.NextDouble() * 8f, props, "Bld_" + i);
    }

    static void BuildSigns(Transform props)
    {
        PlacePackProp("Prop_StreetSign_Speed_15", new Vector3(-42f, 0f, aisleSouthEdge() - 0.8f), 180f, 2.3f, props, "Sign_Start");
        PlacePackProp("Prop_StreetSign_Parking", new Vector3(Bay1X - 2.2f, 0f, aisleNorthEdge() + 0.6f), 180f, 2.3f, props, "Sign_Bay1");
        PlacePackProp("Prop_StreetSign_Side", new Vector3(Bay2XMax + 1.5f, 0f, aisleSouthEdge() - 0.6f), 180f, 2.3f, props, "Sign_Bay2");
        PlacePackProp("Prop_StreetSign_Slope", new Vector3(RampXMax + 1.2f, 0f, RampUpZ0 - 1.5f), 180f, 2.3f, props, "Sign_Slope");
        PlacePackProp("Prop_StreetSign_TurnLeft", new Vector3(RampXMax + 1.2f, 0f, RampDownZ1 + 2f), 180f, 2.3f, props, "Sign_Corner");
    }

    static float aisleSouthEdge() { return AisleZ - AisleHalf; }
    static float aisleNorthEdge() { return AisleZ + AisleHalf; }

    /// <summary>起点门：两根立柱 + 横梁 + 横幅。放在起点前方，玩家开出去时从下面穿过。</summary>
    static void BuildGate(Transform props)
    {
        float x = -39f;
        float z0 = aisleSouthEdge() - 0.6f, z1 = aisleNorthEdge() + 0.6f;

        Box("Gate_Post_S", new Vector3(x, 2.2f, z0), new Vector3(0.3f, 4.4f, 0.3f), _wall, props, ObstacleLayer, true);
        Box("Gate_Post_N", new Vector3(x, 2.2f, z1), new Vector3(0.3f, 4.4f, 0.3f), _wall, props, ObstacleLayer, true);
        Box("Gate_Beam", new Vector3(x, 4.5f, (z0 + z1) * 0.5f), new Vector3(0.3f, 0.5f, z1 - z0 + 0.3f), _wall, props, ObstacleLayer, false);

        var banner = new GameObject("Gate_Banner");
        banner.transform.SetParent(props, false);
        banner.transform.position = new Vector3(x - 0.2f, 4.5f, (z0 + z1) * 0.5f);
        banner.transform.rotation = Quaternion.Euler(0f, -90f, 0f);   // 朝向来车方向（西）
        var tm = banner.AddComponent<TextMesh>();
        tm.text = "科目二考场";
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (tm.font == null) tm.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        tm.fontSize = 90;
        tm.characterSize = 0.12f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = new Color(1f, 0.85f, 0.2f);
    }

    static void BuildCones(GameObject conePrefab, Transform props)
    {
        var cones = NewRoot("Cones", props);
        float s = aisleSouthEdge(), n = aisleNorthEdge();

        PlaceCone(conePrefab, new Vector3(AisleXStart - 1.5f, 0f, s - 0.6f), cones);
        PlaceCone(conePrefab, new Vector3(AisleXStart - 1.5f, 0f, n + 0.6f), cones);
        PlaceCone(conePrefab, new Vector3(Bay2XMin - 0.6f, 0f, s - 0.4f), cones);
        PlaceCone(conePrefab, new Vector3(Bay2XMax + 0.6f, 0f, s - 0.4f), cones);
        PlaceCone(conePrefab, new Vector3(RampXMin - 0.6f, 0f, RampUpZ0 - 1f), cones);
        PlaceCone(conePrefab, new Vector3(RampXMax + 0.6f, 0f, RampUpZ0 - 1f), cones);
        PlaceCone(conePrefab, new Vector3(CornerEndX - 1f, 0f, CornerZ + CornerLaneHalf + 0.5f), cones);
        PlaceCone(conePrefab, new Vector3(CurveEnd.x - 1.5f, 0f, CurveEnd.z + LaneHalf + 0.5f), cones);
    }

    static void PlaceCone(GameObject prefab, Vector3 position, Transform parent)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        Bounds b = GetBounds(go);
        if (b.size.y > 0.01f) go.transform.localScale = go.transform.localScale * (0.7f / b.size.y);

        b = GetBounds(go);
        go.transform.position += new Vector3(0f, position.y - b.min.y, 0f);

        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.sharedMaterial = _cone;

        // 锥桶模型本身没有碰撞体，这里按缩放后的实际尺寸补一个盒子。
        // 注意要换算回本地尺寸：模型只有 0.02 米大，是被放大了几十倍才到 0.7 米的。
        foreach (var c in go.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(c);

        b = GetBounds(go);
        Vector3 lossy = go.transform.lossyScale;
        Vector3 worldCenter = b.center - go.transform.position;
        var box = go.AddComponent<BoxCollider>();
        box.center = new Vector3(worldCenter.x / lossy.x, worldCenter.y / lossy.y, worldCenter.z / lossy.z);
        box.size = new Vector3(b.size.x / lossy.x, b.size.y / lossy.y, b.size.z / lossy.z);

        // 不放 Obstacle 层：车是 kinematic，撞上锥桶时物理会把锥桶推开，而不是把车挡住
        SetLayerRecursive(go, 0);

        var rb = go.GetComponent<Rigidbody>();
        if (rb == null) rb = go.AddComponent<Rigidbody>();
        rb.mass = 3f;
        rb.drag = 0.4f;
        rb.angularDrag = 0.8f;

        if (go.GetComponent<ConeKnock>() == null) go.AddComponent<ConeKnock>();
    }

    // ---------------- 车辆 ----------------

    static GameObject BuildPlayerCar(GameObject prefab, Transform parent)
    {
        var root = new GameObject("PlayerCar");
        root.transform.SetParent(parent, false);
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;

        var visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        visual.name = "Visual";
        visual.transform.SetParent(root.transform, false);
        FitVehicle(visual.transform, Vector3.zero, 0f, 4.5f);

        var carInput = root.AddComponent<CarInput>();
        carInput.profile = ControlProfileKind.External4Pad;   // 钉死四键板，避免 Auto 误判
        carInput.steerAxisCandidates = new[] { "Stick X", "Stick X2" };
        carInput.throttleAxisCandidates = new[] { "Stick Y", "Stick Y2" };

        var controller = root.AddComponent<CarController>();
        // 坡道是本场景自己搭的，碰撞体顶面就是真实高度，不需要标定偏移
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

    static void PlaceParkedCar(string path, Vector3 position, float yaw, Transform parent, string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return;

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        FitVehicle(go.transform, position, yaw, 4.5f);
        go.transform.SetParent(parent, true);
        AddObstacle(go);
    }

    /// <summary>把任意车模型缩放到指定车长，底部贴地，车头朝 +Z。</summary>
    static void FitVehicle(Transform t, Vector3 position, float yaw, float targetLength)
    {
        t.position = position;
        t.rotation = Quaternion.Euler(0f, yaw, 0f);

        Bounds b = GetBounds(t.gameObject);
        float length = Mathf.Max(b.size.x, b.size.z);
        if (length > 0.01f) t.localScale *= targetLength / length;

        if (b.size.x > b.size.z) t.rotation = Quaternion.Euler(0f, yaw + 90f, 0f);

        b = GetBounds(t.gameObject);
        t.position += new Vector3(0f, position.y - b.min.y, 0f);
    }

    // ---------------- 通用 ----------------

    static GameObject PlacePackProp(string prefabName, Vector3 position, float yaw, float targetHeight, Transform parent, string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PackRoot + prefabName + ".prefab");
        if (prefab == null)
        {
            Debug.LogWarning("[科目二] 缺 prefab：" + prefabName);
            return null;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Bounds b = GetBounds(go);
        if (b.size.y > 0.01f && targetHeight > 0.01f)
            go.transform.localScale *= targetHeight / b.size.y;

        b = GetBounds(go);
        go.transform.position += new Vector3(0f, position.y - b.min.y, 0f);
        go.transform.SetParent(parent, true);
        go.name = name;
        AddObstacle(go);
        return go;
    }

    static Bounds GetBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    /// <summary>给场景道具挂一个贴合包围盒的碰撞体，并放到 Obstacle 层，让车撞不穿。</summary>
    static void AddObstacle(GameObject go)
    {
        if (go == null) return;
        SetLayerRecursive(go, ObstacleLayer);

        Bounds b = GetBounds(go);
        if (b.size.sqrMagnitude < 0.0001f) return;

        Vector3 min = Vector3.one * float.MaxValue;
        Vector3 max = Vector3.one * float.MinValue;
        Transform t = go.transform;
        for (int c = 0; c < 8; c++)
        {
            Vector3 corner = new Vector3(
                (c & 1) == 0 ? b.min.x : b.max.x,
                (c & 2) == 0 ? b.min.y : b.max.y,
                (c & 4) == 0 ? b.min.z : b.max.z);
            Vector3 local = t.InverseTransformPoint(corner);
            min = Vector3.Min(min, local);
            max = Vector3.Max(max, local);
        }

        var box = go.GetComponent<BoxCollider>();
        if (box == null) box = go.AddComponent<BoxCollider>();
        box.center = (min + max) * 0.5f;
        box.size = max - min;
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
    }

    static Material MakeMaterial(string name, Color color, float smoothness)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        var shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Diffuse");

        var mat = new Material(shader);
        mat.color = color;
        mat.SetFloat("_Glossiness", smoothness);
        mat.SetFloat("_Metallic", 0f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void EnsureBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(x => x.path == ScenePath))
            list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
