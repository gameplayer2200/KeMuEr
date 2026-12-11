using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// 打一个临时播放器，专门用来截图看界面（不改仓库里的构建设置）。
/// 批次模式调用：
///   Unity.exe -batchmode -quit -projectPath . -executeMethod UiSnapshot.Build
/// 产物：Temp/ui_build/UiSnapshot.exe
/// </summary>
public static class UiSnapshot
{
    // 绝对路径：批次模式下相对路径会落到 Unity 进程的工作目录，不容易找
    static string OutDir
    {
        get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../.snapshot/player")); }
    }
    const string Exe = "UiSnapshot.exe";

    [MenuItem("Tools/界面/打一个截图用的播放器")]
    public static void Build()
    {
        BuildInternal(true);
    }

    /// <summary>批次入口：失败也要给出非零退出码，CI 里能看见。</summary>
    public static void BuildFromBatch()
    {
        if (!BuildInternal(false)) EditorApplication.Exit(1);
    }

    static bool BuildInternal(bool logVerbose)
    {
        Directory.CreateDirectory(OutDir);

        var scenes = new string[EditorBuildSettings.scenes.Length];
        for (int i = 0; i < scenes.Length; i++) scenes[i] = EditorBuildSettings.scenes[i].path;

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(OutDir, Exe),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
            // 截图版才编进 DebugShot，正式包不会带这段调试代码
            extraScriptingDefines = new[] { "UI_SNAPSHOT" }
        };

        // 截图版的窗口参数只在这一刻生效，构建完把项目设置还原，
        // 不然每次截图都会把 ProjectSettings.asset 改成 1600×900 窗口模式（会污染仓库）
        bool oldRun = PlayerSettings.runInBackground;
        FullScreenMode oldMode = PlayerSettings.fullScreenMode;
        int oldW = PlayerSettings.defaultScreenWidth;
        int oldH = PlayerSettings.defaultScreenHeight;
        bool oldRes = PlayerSettings.resizableWindow;
        try
        {
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
        }
        catch (System.Exception e) { Debug.LogWarning("[界面快照] 设置窗口参数失败：" + e.Message); }

        BuildReport report = BuildPipeline.BuildPlayer(options);

        PlayerSettings.runInBackground = oldRun;
        PlayerSettings.fullScreenMode = oldMode;
        PlayerSettings.defaultScreenWidth = oldW;
        PlayerSettings.defaultScreenHeight = oldH;
        PlayerSettings.resizableWindow = oldRes;

        BuildSummary s = report.summary;
        Debug.Log(string.Format("[界面快照] 构建结果 {0}，大小 {1:0.0} MB，耗时 {2:0}s，错误 {3}",
            s.result, s.totalSize / 1048576f, s.totalTime.TotalSeconds, s.totalErrors));

        if (logVerbose) EditorUtility.RevealInFinder(Path.GetFullPath(Path.Combine(OutDir, Exe)));
        return s.result == BuildResult.Succeeded;
    }
}
