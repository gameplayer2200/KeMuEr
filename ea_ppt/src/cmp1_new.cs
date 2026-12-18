void OnTutorialCompleted()
{
    if (practiceMode)
    {
        // 教完先问一句：去专项训练，还是留在地图自己练
        if (choiceAfterTutorial)
        {
            _choice = true;
            FreeRoamActive = true;
            return;          // 不传车、不进关卡
        }

        BeginExam();         // 老出口还在，只是排在后面
    }
}
