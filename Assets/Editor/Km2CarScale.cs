using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 车模统一收小：这台 Hatchback 的原厂尺寸是 2.05 × 4.5 m，比真实两厢车（约 1.75 × 4.1）大一圈，
/// 放在 3.5 m 的车道里视觉上几乎占满，所以统一缩到 0.8 倍（1.64 × 3.6 m）。
/// 缩的是根节点的缩放，碰撞体和渲染一起缩；同时把判定用的车身半宽、半长、轴距按同一比例改掉，
/// 否则库位余量会按旧车身算，判定和画面对不上。
/// </summary>
public static class Km2CarScale
{
    /// <summary>车模缩放倍数（0.8 = 原尺寸的八折）。</summary>
    public const float Scale = 0.8f;

    // 原型尺寸（缩放前）
    const float RawHalfWidth = 0.82f;
    const float RawHalfLength = 2.2f;
    const float RawWheelbase = 2.6f;

    static readonly string[] Scenes =
    {
        "Assets/Scenes/Test.unity",
        "Assets/Scenes/Km2_Exam.unity",
        "Assets/Scenes/Train/Train_BayReverse.unity",
        "Assets/Scenes/Train/Train_ParallelPark.unity",
        "Assets/Scenes/Train/Train_SlopeStop.unity",
        "Assets/Scenes/Train/Train_RightAngle.unity",
        "Assets/Scenes/Train/Train_CurveS.unity"
    };

    /// <summary>对一辆车应用缩放（生成器在造车结束时调用，改场景也走这里）。</summary>
    public static void Apply(GameObject carRoot)
    {
        if (carRoot == null) return;

        carRoot.transform.localScale = new Vector3(Scale, Scale, Scale);

        var c = carRoot.GetComponent<CarController>();
        if (c != null)
        {
            c.bodyHalfWidth = RawHalfWidth * Scale;
            c.bodyHalfLength = RawHalfLength * Scale;
            c.wheelbase = RawWheelbase * Scale;
            EditorUtility.SetDirty(c);
        }

        // 碰撞体的 local size 跟着 transform 缩，不用改；只把中心按比例落下来
        var box = carRoot.GetComponent<BoxCollider>();
        if (box != null)
        {
            box.center = new Vector3(0f, 0.75f * Scale, 0.15f * Scale);
            EditorUtility.SetDirty(box);
        }

        EditorUtility.SetDirty(carRoot);
    }

    [MenuItem("科目二/完善/统一收小车模（0.8 倍）", false, 33)]
    public static void ApplyToAllScenes()
    {
        int total = 0;
        foreach (string path in Scenes)
        {
            if (!System.IO.File.Exists(path)) continue;

            var scene = EditorSceneManager.OpenScene(path);
            int n = 0;

            foreach (var c in Object.FindObjectsOfType<CarController>(true))
            {
                Apply(c.gameObject);
                n++;
            }

            if (n > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            total += n;
            Debug.Log(string.Format("[收小车模] {0}：{1} 辆", System.IO.Path.GetFileName(path), n));
        }

        Debug.Log("[收小车模] 共处理 " + total + " 辆，缩放 " + Scale + " 倍");
    }
}
