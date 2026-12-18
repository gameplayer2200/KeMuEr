// ---- 0) 半联动蓄力：手刹拉着踩油门 = 踩离合给油 ----
if (engineCut && _driving.Throttle > 0.05f)
    _clutchReserve = Mathf.Min(
        _clutchReserve + _driving.Throttle * dt, clutchReserveMax);

// ---- 1.5) 坡度重力：上坡往下拽，下坡顺着推 ----
float climbDeg = -_slopePitchDeg;
if (slopePhysics && !engineCut && Mathf.Abs(climbDeg) >= 1.5f)
    gravityAlong = -Mathf.Sin(climbDeg * Mathf.Deg2Rad)
                   * gravityAccel * slopeGravityScale;
if (gravityAlong != 0f) speed += gravityAlong * dt;

// ---- 1.8) 起步蓄力兑现：松手刹这几帧额外推一把 ----
if (_launchAssist > 0f && powerDir != 0f && !engineCut)
    speed = Advance(speed, powerDir * _launchAssist);
