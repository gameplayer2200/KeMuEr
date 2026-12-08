using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 收尾整理：把六个体力活一次性做完 —— 换暂停菜单、把教学/练习场接进 Build Settings。
/// 菜单栏：科目二 / 完善 / 接入暂停菜单与教学入口
/// </summary>
public static class Km2Polish
{
    static readonly string[] Scenes =
    {
        "Assets/Scenes/Menu.unity",
        "Assets/Scenes/Test.unity",
        "Assets/Scenes/Km2_Exam.unity",
        "Assets/Scenes/Train/Train_BayReverse.unity",
        "Assets/Scenes/Train/Train_ParallelPark.unity",
        "Assets/Scenes/Train/Train_SlopeStop.unity",
        "Assets/Scenes/Train/Train_RightAngle.unity",
        "Assets/Scenes/Train/Train_CurveS.unity"
    };

    [MenuItem("科目二/完善/接入暂停菜单与教学入口", false, 30)]
    public static void Apply()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        int swapped = 0, added = 0;

        foreach (string path in Scenes)
        {
            if (System.IO.File.Exists(path) == false) continue;

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            // Menu 场景不需要场内暂停
            if (path.Contains("/Menu.unity"))
            {
                EditorSceneManager.SaveScene(scene);
                continue;
            }

            // 1) 摘掉旧的 BackToMenu（它一按 Esc 就直接回菜单）
            foreach (var old in Object.FindObjectsOfType<BackToMenu>(true))
            {
                Object.DestroyImmediate(old);
                swapped++;
            }

            // 2) 在 Main Camera 上挂 PauseMenu（没有相机就挂到场景根物体里第一个有 CarController 的对象）
            Camera cam = Camera.main;
            if (cam == null)
            {
                foreach (var c in Object.FindObjectsOfType<CarController>(true))
                {
                    cam = c.GetComponentInChildren<Camera>(true);
                    if (cam != null) break;
                }
            }

            if (cam != null && cam.GetComponent<PauseMenu>() == null)
            {
                var pm = cam.gameObject.AddComponent<PauseMenu>();
                pm.menuScene = "Menu";
                added++;
                EditorUtility.SetDirty(cam.gameObject);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        EnsureBuildSettings();

        Debug.Log(string.Format("[完善] 暂停菜单：移除 BackToMenu {0} 个、新增 PauseMenu {1} 个；Build Settings 已含教学/练习场", swapped, added));
    }

    [MenuItem("科目二/完善/解锁挑战模式（演示用）", false, 31)]
    public static void UnlockChallenge()
    {
        PlayerPrefs.SetInt("km2.challenge.unlocked", 1);
        PlayerPrefs.Save();
        Debug.Log("[完善] 挑战模式已解锁：菜单里会出现「挑战模式」");
    }

    [MenuItem("科目二/完善/清空本地成绩", false, 32)]
    public static void ClearRecords()
    {
        Km2Records.Clear();
        Debug.Log("[完善] 本地成绩已清空：最高分、挑战解锁都归零");
    }

    static void EnsureBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>();
        foreach (string path in Scenes)
            if (System.IO.File.Exists(path))
                list.Add(new EditorBuildSettingsScene(path, true));

        // 已存在但不在列表里的场景（比如别的关卡）放最后，别弄丢
        foreach (var s in EditorBuildSettings.scenes)
        {
            bool exists = false;
            foreach (var n in list)
                if (n.path == s.path) { exists = true; break; }
            if (!exists) list.Add(s);
        }

        EditorBuildSettings.scenes = list.ToArray();
    }
}
