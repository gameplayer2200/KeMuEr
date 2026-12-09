#if UI_SNAPSHOT
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 只在这个宏打开的「截图版」播放器里存在：按顺序切几个界面状态，各截一张图。
/// 用 ScreenCapture 抓自己的后台缓冲，不依赖窗口是否在前台。
///
/// 构建：UiSnapshot.Build（会带上 UI_SNAPSHOT 宏）
/// 运行：UiSnapshot.exe -uishot "D:/.../shots"
/// </summary>
public class DebugShot : MonoBehaviour
{
    static string _dir;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-uishot") _dir = args[i + 1];

        if (string.IsNullOrEmpty(_dir)) return;

        Directory.CreateDirectory(_dir);
        var go = new GameObject("[DebugShot]");
        DontDestroyOnLoad(go);
        go.AddComponent<DebugShot>();
    }

    void Start()
    {
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        yield return new WaitForSecondsRealtime(2.5f);
        yield return Shot("01_menu");

        SceneManager.LoadScene("Km2_Exam");
        yield return new WaitForSecondsRealtime(3.0f);

        var dir = FindObjectOfType<Km2RouteDirector>();
        if (dir != null && !dir.IsActive)
        {
            dir.BeginExam();
            yield return new WaitForSecondsRealtime(1.0f);
        }
        yield return Shot("02_exam");

        // 暂停面板：Open() 是私有方法，反射调一下
        var pause = FindObjectOfType<PauseMenu>();
        if (pause != null)
        {
            Call(pause, "Open");
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("03_pause");
            Call(pause, "Close");
            yield return new WaitForSecondsRealtime(0.4f);
        }

        // 结算成绩单：Finish() 也是私有的
        if (dir != null)
        {
            Call(dir, "Finish");
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("04_finish");
        }

        yield return new WaitForSecondsRealtime(0.3f);
        Application.Quit();
    }

    static void Call(object target, string name)
    {
        var m = target.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance);
        if (m == null) { Debug.LogWarning("[DebugShot] 找不到方法 " + name); return; }
        m.Invoke(target, null);
    }

    static IEnumerator Shot(string name)
    {
        string path = Path.Combine(_dir, name + ".png");
        ScreenCapture.CaptureScreenshot(path);
        yield return new WaitForSecondsRealtime(0.5f);
        Debug.Log("[DebugShot] " + path);
    }
}
#endif
