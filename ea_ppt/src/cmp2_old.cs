void Finish()
{
    if (_finished) return;
    if (!_score.Failed && stages != null && _stage < stages.Length)
        MarkItemFinished();

    // 练习场跑完一圈：提示一句，送进正式考场
    if (practiceMode && !string.IsNullOrEmpty(examSceneName))
    {
        FreezeCar();
        ShowToast("练习完成，进入正式考试");
        return;
    }

    // 考场结算：冻结车辆，摊开用时与锥桶两行数字
    _finished = true; _active = false; _ended = true;
    FreezeCar();
}
