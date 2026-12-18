void UpdateSpeed(float dt)
{
    float speed = Speed;
    float powerDir = Gear == DriveGear.Drive ? 1f
                   : Gear == DriveGear.Reverse ? -1f : 0f;
    bool engineCut = _driving.Handbrake;

    // 1) 动力：只朝挡位方向推
    if (powerDir != 0f && _driving.Throttle > 0f && !engineCut)
        speed = Advance(speed, powerDir * _driving.Throttle * engineAccel * dt);

    // 2) 刹车 / 手刹：只减到 0
    if (_driving.Brake > 0f)
        speed = TowardZero(speed, _driving.Brake * brakeDecel * dt);

    // 3) 自然滚阻 —— 平地一套常数，没有坡度的概念
    speed = TowardZero(speed, rollingDecel * dt);
}
