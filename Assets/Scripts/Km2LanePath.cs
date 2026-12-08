using UnityEngine;

/// <summary>
/// 车道中心线 + 半宽。车轮离中心线的横向距离超过半宽，就算压线。
/// 直角转弯和曲线行驶用它判定：路是弯的，用「离中心线多远」比逐段线段求交稳。
/// </summary>
public class Km2LanePath : MonoBehaviour
{
    [Tooltip("中心线上的点（世界坐标，按行进顺序）。")]
    public Vector3[] points = new Vector3[0];

    [Tooltip("车道半宽（米）。")]
    public float halfWidth = 2f;

    /// <summary>点到中心线的最近水平距离。</summary>
    public float DistanceToCenterline(Vector3 p)
    {
        float best = float.MaxValue;
        if (points == null || points.Length == 0) return best;
        if (points.Length == 1) return Horizontal(p, points[0]);

        for (int i = 0; i + 1 < points.Length; i++)
        {
            Vector3 a = points[i];
            Vector3 b = points[i + 1];
            a.y = p.y;
            b.y = p.y;

            Vector3 ab = b - a;
            float len2 = ab.sqrMagnitude;
            float t = len2 > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2) : 0f;
            float d = Vector3.Distance(p, a + ab * t);
            if (d < best) best = d;
        }
        return best;
    }

    /// <summary>四个车轮里离中心线最远的那个距离。</summary>
    public float MaxWheelOffset(CarController car)
    {
        if (car == null) return 0f;

        float halfTrack = car.bodyHalfWidth * 0.92f;
        float axle = car.wheelbase * 0.5f;
        Vector3 p = car.transform.position;
        Vector3 f = car.transform.forward;
        Vector3 r = car.transform.right;

        float worst = 0f;
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 wheel = p + r * (sx * halfTrack) + f * (sz * axle);
                float d = DistanceToCenterline(wheel);
                if (d > worst) worst = d;
            }
        }
        return worst;
    }

    /// <summary>离边线还剩多少余量（负数 = 已经压线）。</summary>
    public float Margin(CarController car)
    {
        return halfWidth - MaxWheelOffset(car);
    }

    static float Horizontal(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
