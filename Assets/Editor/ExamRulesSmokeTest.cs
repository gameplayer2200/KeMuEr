using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 考试规则自检：坡道定点停车、车道压线、成绩册。
///
/// 做法和库位自检一样：进 Play 模式，把车直接摆到指定位置，让导演按真实规则跑一遍，再看结果。
///   1) 前保险杠离线 40 厘米（50 以内）：不扣分，考试继续；
///   2) 前保险杠离线 65 厘米（50~80 之间）：扣 10 分，考试继续；
///   3) 前保险杠离线 90 厘米（超过 80）：判不合格，考试终止，成绩 0；
///   4) 直角转弯把车摆到车道外：车轮压线判不合格；再验证「重新开始」。
///
/// 用 MenuItem「科目二/考试规则自检」触发。状态走 SessionState，进 Play 会做域名重载。
/// </summary>
public static class ExamRulesSmokeTest
{
    const int PhaseIdle = 0;
    const int PhaseWaitPlay = 1;
    const int PhaseRunning = 2;
    const int PhaseStop = 3;
    const int PhaseDone = 4;

    const string KeyPhase = "ExamRules.Phase";
    const string KeyStep = "ExamRules.Step";
    const string KeyStepStart = "ExamRules.StepStart";
    const string KeyErrors = "ExamRules.Errors";
    const string KeyErrorText = "ExamRules.ErrorText";
    const string KeyCheckFail = "ExamRules.CheckFail";
    const string KeyNotes = "ExamRules.Notes";
    const string KeyRestoreBg = "ExamRules.RestoreBg";

    static int Phase
    {
        get { return SessionState.GetInt(KeyPhase, PhaseIdle); }
        set { SessionState.SetInt(KeyPhase, value); }
    }

    [InitializeOnLoadMethod]
    static void Boot()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;

        if (Phase != PhaseIdle)
        {
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
        }
    }

    [MenuItem("科目二/考试规则自检（坡道 + 压线）")]
    public static void Run()
    {
        SessionState.SetBool(KeyRestoreBg, PlayerSettings.runInBackground);
        PlayerSettings.runInBackground = true;

        SessionState.SetInt(KeyErrors, 0);
        SessionState.SetInt(KeyCheckFail, 0);
        SessionState.SetString(KeyErrorText, "");
        SessionState.SetString(KeyNotes, "");
        SessionState.SetInt(KeyStep, 0);

        EditorSceneManager.OpenScene(Km2ExamGroundBuilder.ScenePath);

        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;

        Phase = PhaseWaitPlay;
        Debug.Log("[规则自检] 进入 Play 模式检查「坡道定点 / 车道压线 / 成绩册」");
        EditorApplication.isPlaying = true;
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (Phase == PhaseIdle) return;
        if (type != LogType.Exception && type != LogType.Error) return;

        SessionState.SetInt(KeyErrors, SessionState.GetInt(KeyErrors, 0) + 1);
        string text = SessionState.GetString(KeyErrorText, "");
        if (text.Length < 4000) SessionState.SetString(KeyErrorText, text + type + ": " + condition + "\n");
    }

    static void Note(string line)
    {
        SessionState.SetString(KeyNotes, SessionState.GetString(KeyNotes, "") + line + "\n");
    }

    static void Require(bool ok, string message)
    {
        if (ok) return;
        SessionState.SetInt(KeyCheckFail, SessionState.GetInt(KeyCheckFail, 0) + 1);
        Note("✗ " + message);
    }

    static void SetPoint(Km2RouteDirector exam, int point)
    {
        var f = typeof(Km2RouteDirector).GetField("_point",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (f == null) { Require(false, "找不到私有字段 _point"); return; }
        f.SetValue(exam, point);
    }

    /// <summary>把车摆到坡道上的指定位置：前保险杠离线 frontOffset 米，右侧离边线 edgeGap 米。</summary>
    static void PlaceOnRamp(CarController car, Km2Stage stage, float frontOffset, float edgeGap)
    {
        Vector3 line = stage.stopLine.position;
        float z = line.z + frontOffset - car.bodyHalfLength;
        float x = line.x + (stage.rightEdgeLine.position.x - line.x) - edgeGap - car.bodyHalfWidth;

        float y = 0f;
        RaycastHit hit;
        if (Physics.Raycast(new Vector3(x, 30f, z), Vector3.down, out hit, 60f, ~0, QueryTriggerInteraction.Ignore))
            y = hit.point.y;

        car.ResetToPose(new Vector3(x, y, z), Quaternion.identity);
    }

    static void Tick()
    {
        int phase = Phase;
        if (phase == PhaseIdle) return;

        double now = EditorApplication.timeSinceStartup;

        if (phase == PhaseWaitPlay)
        {
            if (!EditorApplication.isPlaying) return;
            Phase = PhaseRunning;
            SessionState.SetFloat(KeyStepStart, (float)now);
            return;
        }

        if (phase == PhaseRunning)
        {
            if (!EditorApplication.isPlaying) { Phase = PhaseDone; return; }
            RunSteps(now);
            return;
        }

        if (phase == PhaseStop)
        {
            if (EditorApplication.isPlaying) return;
            Phase = PhaseDone;
        }

        if (Phase == PhaseDone) Finish();
    }

    static void RunSteps(double now)
    {
        float since = (float)now - SessionState.GetFloat(KeyStepStart, (float)now);
        int step = SessionState.GetInt(KeyStep, 0);

        var exam = UnityEngine.Object.FindObjectOfType<Km2RouteDirector>();
        var car = UnityEngine.Object.FindObjectOfType<CarController>();

        switch (step)
        {
            case 0: // 摆到坡道：前保险杠离线 40 厘米（放宽后 50 厘米内不扣分）
                if (since < 1.5f) return;
                if (exam == null || car == null)
                {
                    Require(false, "场景里找不到 Km2RouteDirector / CarController");
                    Stop();
                    return;
                }
                exam.JumpToStage(2);
                SetPoint(exam, exam.stages[2].stopPointIndex);
                PlaceOnRamp(car, exam.stages[2], 0.4f, 0.2f);
                Note("· 摆车：前保险杠离线 40cm，右侧边距 20cm");
                NextStep(1, now);
                break;

            case 1: // 40 厘米在容差内：不扣分、考试继续
                if (since < 1.3f) return;
                Note("· 扣分=" + exam.Score.TotalDeducted + " 已结束=" + exam.IsEnded);
                Require(!exam.IsEnded, "离线 40 厘米却把考试判停了");
                Require(exam.Score.TotalDeducted == 0, "离线 40 厘米不应扣分，实际扣 " + exam.Score.TotalDeducted);
                Require(exam.Score.Score == 100, "未扣分时成绩应为 100，实际 " + exam.Score.Score);

                // 重新开考，摆到离线 65 厘米（50~80 之间）
                exam.JumpToStage(2);
                SetPoint(exam, exam.stages[2].stopPointIndex);
                PlaceOnRamp(car, exam.stages[2], 0.65f, 0.2f);
                Note("· 摆车：前保险杠离线 65cm");
                NextStep(2, now);
                break;

            case 2: // 65 厘米：扣 10 分，考试继续
                if (since < 1.3f) return;
                Note("· 扣分=" + exam.Score.TotalDeducted + " 已结束=" + exam.IsEnded);
                Require(!exam.IsEnded, "离线 65 厘米却把考试判停了");
                Require(exam.Score.TotalDeducted == 10, "离线 65 厘米应扣 10 分，实际扣 " + exam.Score.TotalDeducted);
                Require(exam.Score.Score == 90, "扣 10 分后成绩应为 90，实际 " + exam.Score.Score);

                // 再摆到离线 90 厘米（超过 80：不合格）
                exam.JumpToStage(2);
                SetPoint(exam, exam.stages[2].stopPointIndex);
                PlaceOnRamp(car, exam.stages[2], 0.9f, 0.2f);
                Note("· 摆车：前保险杠离线 90cm");
                NextStep(3, now);
                break;

            case 3: // 超过 80 厘米：不合格，考试终止
                if (since < 1.3f) return;
                Note("· 已结束=" + exam.IsEnded + " 不合格=" + exam.Score.Failed + " 原因=" + exam.Score.FailReason);
                Require(exam.IsEnded, "离线 90 厘米没有终止考试");
                Require(exam.Score.Failed, "离线 90 厘米没有判不合格");
                Require(exam.Score.Score == 0, "不合格时成绩应为 0，实际 " + exam.Score.Score);
                Require(!exam.Score.Passed, "不合格却判了合格");

                // 直角转弯：先在车道里，再摆到车道外
                exam.JumpToStage(3);
                NextStep(4, now);
                break;

            case 4: // 等车轮先落进车道，再摆出去
                if (since < 0.6f) return;
                var lane = exam.stages[3].lane;
                if (lane == null)
                {
                    Require(false, "科目 4 没有配置车道中心线");
                    Stop();
                    return;
                }
                Vector3 p = car.transform.position;
                car.ResetToPose(new Vector3(p.x + lane.halfWidth + 1.2f, p.y, p.z), Quaternion.identity);
                Note("· 摆车：横向偏移出车道");
                NextStep(5, now);
                break;

            case 5: // 压线判不合格，再点「重新开始」
                if (since < 0.9f) return;
                Note("· 已结束=" + exam.IsEnded + " 不合格=" + exam.Score.Failed + " 原因=" + exam.Score.FailReason);
                Require(exam.IsEnded, "车轮压线没有终止考试");
                Require(exam.Score.Failed, "车轮压线没有判不合格");
                Require(exam.Score.FailReason.Contains("压"), "不合格原因不是压线：" + exam.Score.FailReason);

                Note("· 调用 RestartExam 重考");
                exam.RestartExam();
                NextStep(6, now);
                break;

            case 6: // 重载场景后应自动重新开考，成绩清零
                if (since < 1.6f) return;
                var again = UnityEngine.Object.FindObjectOfType<Km2RouteDirector>();
                Require(again != null, "重开后场景里找不到 Km2RouteDirector");
                if (again != null)
                {
                    Note("· 重开后 IsActive=" + again.IsActive + " IsEnded=" + again.IsEnded
                         + " 扣分=" + again.Score.TotalDeducted + " 科目=" + again.CurrentStage);
                    Require(again.IsActive, "重开后没有重新开考");
                    Require(!again.IsEnded, "重开后成绩单还挂着");
                    Require(again.Score.TotalDeducted == 0, "重开后扣分没清零：" + again.Score.TotalDeducted);

                    // 难度预设：挑战模式应回到真实科目二的严格参数
                    var apply = typeof(Km2RouteDirector).GetMethod("ApplyDifficultyPreset",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    Require(apply != null, "找不到 ApplyDifficultyPreset");
                    if (apply != null)
                    {
                        again.difficulty = Km2Difficulty.Challenge;
                        apply.Invoke(again, null);
                        Km2Stage c1 = again.stages[0];
                        Note("· 挑战模式：限时=" + c1.timeLimitSeconds + " 中途停车=" + c1.midStopSeconds
                             + " 坡道=" + c1.stopFrontOk + "/" + c1.stopFrontBad + " 摆正=" + c1.bayAlignToleranceDeg);
                        Require(c1.timeLimitSeconds == 210f, "挑战模式倒车入库限时应为 210 秒");
                        Require(c1.midStopSeconds == 2f, "挑战模式中途停车阈值应为 2 秒");
                        Require(c1.stopFrontOk == 0.3f, "挑战模式坡道容差应为 30 厘米");

                        again.difficulty = Km2Difficulty.Normal;
                        apply.Invoke(again, null);
                        Km2Stage n1 = again.stages[0];
                        Note("· 普通模式：限时=" + n1.timeLimitSeconds + " 中途停车=" + n1.midStopSeconds
                             + " 坡道=" + n1.stopFrontOk + "/" + n1.stopFrontBad);
                        Require(n1.timeLimitSeconds == 0f, "普通模式不应限时");
                        Require(n1.midStopSeconds == 0f, "普通模式不应判中途停车");
                        Require(n1.stopFrontOk == 0.5f, "普通模式坡道容差应为 50 厘米");
                    }
                }

                Note("· 切到练习场景，检查手柄组合键选关的冻结/恢复");
                UnityEngine.SceneManagement.SceneManager.LoadScene("Test");
                NextStep(7, now);
                break;

            case 7: // 练习场：打开手柄选关应冻结驾驶，关闭后恢复
                if (since < 2.0f) return;
                var lm = UnityEngine.Object.FindObjectOfType<LevelManager>();
                var car7 = UnityEngine.Object.FindObjectOfType<CarController>();
                Require(lm != null, "练习场景里找不到 LevelManager");
                Require(car7 != null, "练习场景里找不到 CarController");
                if (lm != null && car7 != null)
                {
                    var open = typeof(LevelManager).GetMethod("OpenPadMenu",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var close = typeof(LevelManager).GetMethod("ClosePadMenu",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var openField = typeof(LevelManager).GetField("_padMenuOpen",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    Require(open != null && close != null && openField != null, "找不到手柄选关的私有方法");
                    if (open != null && close != null && openField != null)
                    {
                        open.Invoke(lm, null);
                        bool menuOpen = (bool)openField.GetValue(lm);
                        Note("· 打开选关：menuOpen=" + menuOpen + " 车辆可操作=" + car7.DrivingEnabled);
                        Require(menuOpen, "调用 OpenPadMenu 后菜单没打开");
                        Require(!car7.DrivingEnabled, "选关打开后车辆没有被冻结输入");

                        close.Invoke(lm, null);
                        Note("· 关闭选关：车辆可操作=" + car7.DrivingEnabled);
                        Require(!(bool)openField.GetValue(lm), "调用 ClosePadMenu 后菜单没关闭");
                        Require(car7.DrivingEnabled, "关闭选关后没有恢复驾驶输入");
                    }
                }
                Stop();
                break;
        }
    }

    static void NextStep(int step, double now)
    {
        SessionState.SetInt(KeyStep, step);
        SessionState.SetFloat(KeyStepStart, (float)now);
    }

    static void Stop()
    {
        Phase = PhaseStop;
        Debug.Log("[规则自检] 收尾，退出 Play 模式");
        EditorApplication.isPlaying = false;
    }

    static void Finish()
    {
        Phase = PhaseIdle;
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;

        int errors = SessionState.GetInt(KeyErrors, 0);
        int checkFail = SessionState.GetInt(KeyCheckFail, 0);
        string errText = SessionState.GetString(KeyErrorText, "");
        string notes = SessionState.GetString(KeyNotes, "");

        PlayerSettings.runInBackground = SessionState.GetBool(KeyRestoreBg, false);

        int fail = errors + checkFail;

        var sb = new StringBuilder();
        sb.AppendLine("[规则自检] 运行期错误 " + errors + " 条");
        if (errText.Length > 0) sb.AppendLine(errText);
        if (notes.Length > 0) sb.Append(notes);
        sb.AppendLine(fail == 0 ? "[规则自检] 规则判定通过" : "[规则自检] 规则判定失败（" + fail + " 项）");
        Debug.Log(sb.ToString());

        if (Application.isBatchMode) QuitBatch((fail == 0 ? "PASS" : "FAIL") + " " + fail + "\n" + sb);
    }

    static void QuitBatch(string result)
    {
        try
        {
            File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), "Temp/exam_rules_result.txt"), result);
        }
        catch (System.Exception) { }

        var killer = new System.Threading.Thread(() =>
        {
            System.Threading.Thread.Sleep(8000);
            try { System.Diagnostics.Process.GetCurrentProcess().Kill(); } catch (System.Exception) { }
        });
        killer.IsBackground = true;
        killer.Start();

        EditorApplication.Exit(result.StartsWith("PASS") ? 0 : 1);
    }
}
