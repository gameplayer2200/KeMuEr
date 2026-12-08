using UnityEngine;

/// <summary>
/// 本地成绩档案（PlayerPrefs）：最高分、挑战模式是否解锁、跑过几次、五个专项训练的最好成绩。
/// 只存整数，不做存档文件，换机器就重来 —— 这是课设，不是联网游戏。
/// </summary>
public static class Km2Records
{
    const string KeyBestNormal = "km2.best.normal";
    const string KeyBestChallenge = "km2.best.challenge";
    const string KeyChallenge = "km2.challenge.unlocked";
    const string KeyPlays = "km2.plays";
    const string SubjectPrefix = "km2.train.";

    /// <summary>专项训练的达标线：五项都到 80 分才允许开考。</summary>
    public const int SubjectPassScore = 80;

    /// <summary>五个专项的存档键（场景里 Km2RouteDirector.trainingSubject 用同一套值）。</summary>
    public static readonly string[] SubjectKeys = { "bay", "parallel", "slope", "corner", "curve" };

    /// <summary>五个专项的显示名，与 SubjectKeys 一一对应。</summary>
    public static readonly string[] SubjectNames = { "倒车入库", "侧方停车", "坡道定点", "直角转弯", "曲线行驶" };

    /// <summary>普通模式最高分；0 表示还没考过。</summary>
    public static int BestNormal { get { return PlayerPrefs.GetInt(KeyBestNormal, 0); } }

    /// <summary>挑战模式最高分；0 表示没通过挑战。</summary>
    public static int BestChallenge { get { return PlayerPrefs.GetInt(KeyBestChallenge, 0); } }

    public static int Best(bool challenge)
    {
        return challenge ? BestChallenge : BestNormal;
    }

    /// <summary>普通模式通过一次后解锁挑战（真实科目二规则）。</summary>
    public static bool ChallengeUnlocked { get { return PlayerPrefs.GetInt(KeyChallenge, 0) == 1; } }

    public static int Plays { get { return PlayerPrefs.GetInt(KeyPlays, 0); } }

    // ---------------- 专项训练 ----------------

    /// <summary>某一项专项训练的最好成绩（0 = 还没练过）。key 取 SubjectKeys 里的值。</summary>
    public static int SubjectBest(string key)
    {
        if (string.IsNullOrEmpty(key)) return 0;
        return PlayerPrefs.GetInt(SubjectPrefix + key, 0);
    }

    /// <summary>一项专项训练结束、玩家选择「记入成绩」时调用：留最好的一次。</summary>
    public static void SubmitSubject(string key, int score)
    {
        if (string.IsNullOrEmpty(key)) return;
        string k = SubjectPrefix + key;
        if (score > PlayerPrefs.GetInt(k, 0)) PlayerPrefs.SetInt(k, score);
        PlayerPrefs.Save();
    }

    /// <summary>五项里已经达到 80 分的有几项。</summary>
    public static int SubjectsPassed()
    {
        int n = 0;
        for (int i = 0; i < SubjectKeys.Length; i++)
            if (SubjectBest(SubjectKeys[i]) >= SubjectPassScore) n++;
        return n;
    }

    /// <summary>五项专项都达标，才允许开考。</summary>
    public static bool AllSubjectsPassed { get { return SubjectsPassed() >= SubjectKeys.Length; } }

    /// <summary>专项训练进度的一句话摘要（菜单用）。</summary>
    public static string SubjectSummary()
    {
        return "专项训练 " + SubjectsPassed() + "/" + SubjectKeys.Length + " 达标（每项 " + SubjectPassScore + " 分）";
    }

    /// <summary>某一项的状态文案：达标 / 最好 N 分 / 未练。</summary>
    public static string SubjectNote(string key)
    {
        int best = SubjectBest(key);
        if (best >= SubjectPassScore) return "已达标 · 最好 " + best + " 分";
        if (best > 0) return "未达标 · 最好 " + best + " 分";
        return "未训练";
    }

    // ---------------- 考试 ----------------

    /// <summary>一局结束时调用：只在通过时记分，通过普通模式顺带解锁挑战。</summary>
    public static void SubmitScore(int score, bool challenge, bool passed)
    {
        PlayerPrefs.SetInt(KeyPlays, Plays + 1);

        if (passed)
        {
            string key = challenge ? KeyBestChallenge : KeyBestNormal;
            if (score > PlayerPrefs.GetInt(key, 0)) PlayerPrefs.SetInt(key, score);
            if (!challenge) PlayerPrefs.SetInt(KeyChallenge, 1);
        }

        PlayerPrefs.Save();
    }

    /// <summary>菜单里的一句话成绩摘要。</summary>
    public static string Summary()
    {
        if (Plays <= 0) return SubjectSummary();

        string s = "最高 " + BestNormal + " 分";
        if (ChallengeUnlocked) s += "    挑战 " + (BestChallenge > 0 ? BestChallenge + " 分" : "已解锁");
        s += "    " + SubjectSummary();
        return s;
    }

    /// <summary>调试用：清空档案（菜单栏 科目二/清空本地成绩）。</summary>
    public static void Clear()
    {
        PlayerPrefs.DeleteKey(KeyBestNormal);
        PlayerPrefs.DeleteKey(KeyBestChallenge);
        PlayerPrefs.DeleteKey(KeyChallenge);
        PlayerPrefs.DeleteKey(KeyPlays);
        for (int i = 0; i < SubjectKeys.Length; i++) PlayerPrefs.DeleteKey(SubjectPrefix + SubjectKeys[i]);
        PlayerPrefs.Save();
    }
}
