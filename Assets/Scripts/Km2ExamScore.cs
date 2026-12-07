using System.Collections.Generic;
using UnityEngine;

/// <summary>一条扣分记录。</summary>
public class Km2Deduction
{
    public int stage;        // 科目编号（1..5）
    public string reason;
    public int points;
    public float atSeconds;  // 扣分发生时考试已进行的秒数
}

/// <summary>单个科目的成绩。</summary>
public class Km2ItemResult
{
    public int number;
    public string title;
    public bool finished;    // 正常跑完
    public bool failed;      // 判不合格
    public string failReason;
    public int deducted;     // 本项累计扣分
    public float seconds;    // 本项用时
}

/// <summary>
/// 科目二成绩册：100 分制、80 分及格。
/// 扣分只累加；一旦某一项判「不合格」，整场考试立即终止，成绩记 0。
/// 碰倒锥桶按 10 分一个计（教学关的说法：正式考试扣 10 分）。
/// </summary>
public class Km2ExamScore
{
    public const int FullScore = 100;
    public const int PassScore = 80;
    public const int ConePenalty = 10;

    readonly List<Km2Deduction> _records = new List<Km2Deduction>();
    readonly List<Km2ItemResult> _items = new List<Km2ItemResult>();

    public bool Failed { get; private set; }
    public string FailReason { get; private set; }
    public int FailStage { get; private set; }
    public int TotalDeducted { get; private set; }

    public IList<Km2Deduction> Records { get { return _records; } }
    public IList<Km2ItemResult> Items { get { return _items; } }

    /// <summary>最终成绩：不合格记 0，否则 100 减累计扣分。</summary>
    public int Score
    {
        get { return Failed ? 0 : Mathf.Clamp(FullScore - TotalDeducted, 0, FullScore); }
    }

    public bool Passed { get { return !Failed && Score >= PassScore; } }

    public void Reset(Km2Stage[] stages)
    {
        _records.Clear();
        _items.Clear();
        Failed = false;
        FailReason = "";
        FailStage = 0;
        TotalDeducted = 0;

        if (stages == null) return;
        for (int i = 0; i < stages.Length; i++)
        {
            var r = new Km2ItemResult();
            r.number = stages[i].number;
            r.title = stages[i].title;
            _items.Add(r);
        }
    }

    public Km2ItemResult Item(int stageNumber)
    {
        for (int i = 0; i < _items.Count; i++)
            if (_items[i].number == stageNumber) return _items[i];
        return null;
    }

    public void Deduct(int stageNumber, string reason, int points, float atSeconds)
    {
        if (points <= 0) return;

        var rec = new Km2Deduction();
        rec.stage = stageNumber;
        rec.reason = reason;
        rec.points = points;
        rec.atSeconds = atSeconds;
        _records.Add(rec);
        TotalDeducted += points;

        var item = Item(stageNumber);
        if (item != null) item.deducted += points;
    }

    public void Fail(int stageNumber, string reason, float atSeconds)
    {
        if (Failed) return;
        Failed = true;
        FailStage = stageNumber;
        FailReason = reason;

        var item = Item(stageNumber);
        if (item != null)
        {
            item.failed = true;
            item.failReason = reason;
        }
    }

    public void MarkFinished(int stageNumber, float seconds)
    {
        var item = Item(stageNumber);
        if (item == null) return;
        item.finished = true;
        item.seconds = seconds;
    }
}
