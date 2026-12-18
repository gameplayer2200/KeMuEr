void Finish()
{
    if (_finished) return;
    if (!_score.Failed && stages != null && _stage < stages.Length)
        MarkItemFinished();

    // 专项训练：单科结束就出「再次训练 / 记入成绩」
    if (trainingMode)
    {
        _finished = true; _active = false; _ended = true;
        _elapsedSeconds = Mathf.Max(0f, Time.time - _examStartTime);
        if (freezeCarWhenFinished) FreezeCar();
        ShowToast("训练完成：" + _score.Score + " 分");
        return;                       // 不写考试档案
    }

    // 考场：通过才记分，普通模式通过顺带解锁挑战
    Km2Records.SubmitScore(_score.Score, IsChallenge, _score.Passed);
}
