void OnTutorialCompleted()
{
    // 练习场：教学完成后先在本场景跑一圈
    if (practiceMode)
    {
        if (!teleportOnTutorialComplete || examStart == null)
        { LoadExamScene(-1); return; }
        BeginExam();          // 教完直接开考，没有别的出口
        return;
    }

    // 考场是独立场景：教学一结束就把玩家送过去
    if (!string.IsNullOrEmpty(examSceneName))
    { LoadExamScene(-1); return; }
}
