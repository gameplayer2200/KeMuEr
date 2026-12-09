using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 界面绘制的公共底座：设计令牌 + 圆角卡片 + 阴影 + 字阶。
///
/// 之前每个面板都自己拍一组颜色、字号、透明度（0.55 / 0.62 / 0.72 / 0.75 / 0.80 / 0.88 / 0.96），
/// 于是同一块屏幕上有七个不同的"深灰"。这里把颜色、字号、间距、圆角全部收成固定档位，
/// 任何界面只从这些档位里取值，不再手写 new Color(...)。
///
/// 视觉体系取自科目二本身：交通标志蓝（指示牌）、锥桶橙（警示 / 主操作）、
/// 警告黄、通行绿、禁令红，底色是考场的纸白。深色只留给投影，不留给面板。
/// </summary>
public static class UiKit
{
    // ==================== 色板 ====================

    public static Color Hex(string h)
    {
        return new Color(
            System.Convert.ToInt32(h.Substring(0, 2), 16) / 255f,
            System.Convert.ToInt32(h.Substring(2, 2), 16) / 255f,
            System.Convert.ToInt32(h.Substring(4, 2), 16) / 255f,
            1f);
    }

    public static readonly Color Paper      = Hex("FBF9F4");   // 卡片底：考场单据纸白
    public static readonly Color PaperSunk  = Hex("F0EBDF");   // 次级底：输入槽 / 未选中
    public static readonly Color Ink        = Hex("16202B");   // 主文字
    public static readonly Color InkMid     = Hex("4A5665");   // 次文字
    public static readonly Color InkSoft    = Hex("8A93A0");   // 弱文字 / 占位
    public static readonly Color Hair       = Hex("E2D9C8");   // 1px 描边

    public static readonly Color SignBlue   = Hex("0E4A7B");   // 指示标志蓝：结构色
    public static readonly Color SignBlueHi = Hex("1D6FA8");
    public static readonly Color Cone       = Hex("E4572E");   // 锥桶橙：主操作
    public static readonly Color ConeHi     = Hex("F4703F");
    public static readonly Color Warn       = Hex("F2B705");   // 警告黄
    public static readonly Color Pass       = Hex("1B7F5A");   // 通行绿
    public static readonly Color Fail       = Hex("C0392B");   // 禁令红

    public static readonly Color BtnGreen   = Hex("2E9E5B");
    public static readonly Color BtnRed     = Hex("C0392B");
    public static readonly Color BtnYellow  = Hex("F2B705");
    public static readonly Color BtnBlue    = Hex("1D6FA8");

    // ==================== 尺度 ====================

    /// <summary>字号阶。只有这几档，别再出现 17 / 19 / 23 这种临时值。</summary>
    public const int T1 = 12, T2 = 14, T3 = 16, T4 = 19, T5 = 23, T6 = 30, T7 = 40, T8 = 56;

    /// <summary>间距阶（4 的倍数）。</summary>
    public const float S1 = 4f, S2 = 8f, S3 = 12f, S4 = 16f, S5 = 24f, S6 = 32f, S7 = 48f;

    /// <summary>卡片圆角。</summary>
    public const int R = 10;

    // ==================== 虚拟分辨率 ====================

    public static float K = 1f;    // 缩放系数（以 800 高为基准）
    public static float VW, VH;    // 缩放后的虚拟宽高

    /// <summary>开始绘制：设定 GUI.matrix，之后所有坐标都按 1600×800 的逻辑空间写。
    /// 设计基准从 900 降到 800，同一套字号在窗口里会放大约 12%，解决小窗口字太小的问题。</summary>
    public static void Begin()
    {
        K = Mathf.Clamp(Screen.height / 800f, 0.70f, 1.6f);
        VW = Screen.width / K;
        VH = Screen.height / K;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(K, K, 1f));
    }

    // ==================== 贴图 ====================

    static readonly Dictionary<string, Texture2D> TexCache = new Dictionary<string, Texture2D>();

    static Texture2D Cached(string key, System.Func<Texture2D> build)
    {
        Texture2D t;
        if (TexCache.TryGetValue(key, out t) && t != null) return t;
        t = build();
        t.hideFlags = HideFlags.HideAndDontSave;
        TexCache[key] = t;
        return t;
    }

    static string Key(Color c)
    {
        return Mathf.RoundToInt(c.r * 255f) + "_" + Mathf.RoundToInt(c.g * 255f) + "_"
             + Mathf.RoundToInt(c.b * 255f) + "_" + Mathf.RoundToInt(c.a * 255f);
    }

    /// <summary>圆角矩形贴图（带 1px 抗锯齿）。radius == 半边长时就是正圆。</summary>
    static Texture2D RoundTex(int radius, Color c)
    {
        return Cached("rt" + radius + "_" + Key(c), delegate
        {
            int size = radius * 2 + 6;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;

            var px = new Color32[size * size];
            float half = size * 0.5f;
            float inner = half - radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - inner;
                    float dy = Mathf.Abs(y + 0.5f - half) - inner;
                    float d = Mathf.Min(Mathf.Max(dx, dy), 0f)
                            + Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f)
                                       + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                            - radius;
                    Color col = c;
                    col.a *= Mathf.Clamp01(0.5f - d);
                    px[y * size + x] = col;
                }
            }

            t.SetPixels32(px);
            t.Apply();
            return t;
        });
    }

    static Texture2D ShadowTex(int radius, int blur)
    {
        return Cached("sh" + radius + "_" + blur, delegate
        {
            int size = (radius + blur) * 2 + 6;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;

            var px = new Color32[size * size];
            float half = size * 0.5f;
            float inner = half - blur - radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - inner;
                    float dy = Mathf.Abs(y + 0.5f - half) - inner;
                    float d = Mathf.Min(Mathf.Max(dx, dy), 0f)
                            + Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f)
                                       + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                            - radius;
                    float a = Mathf.Clamp01((blur - d) / (blur * 2f));
                    a = a * a * (3f - 2f * a);
                    px[y * size + x] = new Color(0.02f, 0.05f, 0.09f, a);
                }
            }

            t.SetPixels32(px);
            t.Apply();
            return t;
        });
    }

    static Texture2D GradTex(Color top, Color bottom)
    {
        return Cached("gr" + Key(top) + Key(bottom), delegate
        {
            const int n = 64;
            var t = new Texture2D(1, n, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n];
            for (int i = 0; i < n; i++)
                px[i] = Color.Lerp(top, bottom, i / (float)(n - 1));
            t.SetPixels32(px);
            t.Apply();
            return t;
        });
    }

    static Texture2D GlowTex()
    {
        return Cached("glow", delegate
        {
            const int n = 96;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n];
            float half = n * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a;
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            }
            t.SetPixels32(px);
            t.Apply();
            return t;
        });
    }

    // ==================== 绘制原语 ====================

    public static void Fill(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    /// <summary>竖向渐变铺满一块区域，用来给背景做深度。</summary>
    public static void Grad(Rect r, Color top, Color bottom)
    {
        Color old = GUI.color;
        GUI.color = Color.white;
        GUI.DrawTexture(r, GradTex(top, bottom));
        GUI.color = old;
    }

    /// <summary>柔光：给背景一点光源感，避免整块死黑。</summary>
    public static void Glow(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, GlowTex());
        GUI.color = old;
    }

    static GUIStyle RoundStyle(int radius, Color c)
    {
        string key = "rs" + radius + "_" + Key(c);
        GUIStyle st;
        if (StyleCache.TryGetValue(key, out st) && st != null) return st;
        st = new GUIStyle
        {
            border = new RectOffset(radius, radius, radius, radius),
            stretchWidth = true,
            stretchHeight = true
        };
        st.normal.background = RoundTex(radius, c);
        StyleCache[key] = st;
        return st;
    }

    public static void Round(Rect r, Color c, int radius)
    {
        GUI.Box(r, GUIContent.none, RoundStyle(radius, c));
    }

    static Texture2D CircleTex()
    {
        return Cached("circle", delegate
        {
            const int n = 48;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n];
            float half = n * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - (half - 0.5f);
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                }
            }
            t.SetPixels32(px);
            t.Apply();
            return t;
        });
    }

    /// <summary>圆点，r 是外接正方形。用独立的圆贴图，不受 9 宫格拉伸影响。</summary>
    public static void Dot(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, CircleTex());
        GUI.color = old;
    }

    static GUIStyle ShadowStyle(int radius, int blur)
    {
        string key = "shs" + radius + "_" + blur;
        GUIStyle st;
        if (StyleCache.TryGetValue(key, out st) && st != null) return st;
        st = new GUIStyle
        {
            border = new RectOffset(radius + blur, radius + blur, radius + blur, radius + blur),
            stretchWidth = true,
            stretchHeight = true
        };
        st.normal.background = ShadowTex(radius, blur);
        StyleCache[key] = st;
        return st;
    }

    /// <summary>柔和投影。alpha 是浓度，y 偏移固定向下 3px。</summary>
    public static void Shadow(Rect r, int radius, float alpha)
    {
        const int blur = 12;
        Color old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.Box(new Rect(r.x - blur, r.y - blur + 3f, r.width + blur * 2f, r.height + blur * 2f),
                GUIContent.none, ShadowStyle(radius, blur));
        GUI.color = old;
    }

    /// <summary>标准卡片：投影 + 1px 描边 + 纸白底。</summary>
    public static void Card(Rect r, Color fill, int radius = R, float shadow = 0.16f)
    {
        if (shadow > 0f) Shadow(r, radius, shadow);
        GUI.Box(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f),
                GUIContent.none, RoundStyle(radius + 1, Hair));
        Round(r, fill, radius);
    }

    /// <summary>虚线：路面标线的味道，用来分组而不加框。</summary>
    public static void Dash(Rect r, Color c, float dash = 9f, float gap = 7f)
    {
        float x = r.x;
        while (x < r.xMax)
        {
            Fill(new Rect(x, r.y, Mathf.Min(dash, r.xMax - x), Mathf.Max(1f, r.height)), c);
            x += dash + gap;
        }
    }

    // ==================== 文字 ====================

    static readonly Dictionary<string, GUIStyle> StyleCache = new Dictionary<string, GUIStyle>();

    /// <summary>取一个字号 / 对齐 / 粗细固定下来的文字样式。</summary>
    public static GUIStyle Text(int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft,
                                bool bold = false, bool wrap = false)
    {
        string key = size + "|" + (int)anchor + "|" + (bold ? 1 : 0) + "|" + (wrap ? 1 : 0);
        GUIStyle st;
        if (!StyleCache.TryGetValue(key, out st) || st == null)
        {
            st = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                alignment = anchor,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                richText = false,
                wordWrap = wrap,
                clipping = wrap ? TextClipping.Clip : TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            StyleCache[key] = st;
        }
        st.normal.textColor = color;
        return st;
    }

    public static void Label(Rect r, string s, int size, Color color,
                             TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, bool wrap = false)
    {
        GUI.Label(r, s, Text(size, color, anchor, bold, wrap));
    }

    /// <summary>量一段文字有多宽，用来算胶囊宽度，避免写死尺寸导致中英混排溢出。</summary>
    public static float Width(string s, int size, bool bold = false)
    {
        if (string.IsNullOrEmpty(s)) return 0f;
        return Text(size, Color.white, TextAnchor.MiddleLeft, bold).CalcSize(new GUIContent(s)).x;
    }

    // ==================== 组件 ====================

    /// <summary>胶囊标签：状态灯、档位、成绩都用它，形状统一。</summary>
    public static void Pill(Rect r, string text, Color bg, Color fg, int size = T2, bool bold = true)
    {
        Round(r, bg, Mathf.RoundToInt(r.height * 0.5f));
        Label(new Rect(r.x + r.height * 0.34f, r.y, r.width - r.height * 0.5f, r.height),
              text, size, fg, TextAnchor.MiddleLeft, bold);
    }

    /// <summary>带色点的胶囊：用来表示手柄的四个彩色按键。</summary>
    public static void PillDot(Rect r, Color dot, string text, Color bg, Color fg, int size = T2)
    {
        Round(r, bg, Mathf.RoundToInt(r.height * 0.5f));
        float d = r.height * 0.42f;
        Dot(new Rect(r.x + r.height * 0.28f, r.y + (r.height - d) * 0.5f, d, d), dot);
        Label(new Rect(r.x + r.height * 0.28f + d + S2, r.y, r.width - d - S3, r.height),
              text, size, fg, TextAnchor.MiddleLeft, false);
    }

    /// <summary>
    /// 按钮：primary 用锥桶橙实心，其余用描边。悬停只是加深一档，不做位移。
    /// 返回是否被点击。
    /// </summary>
    public static bool Button(Rect r, string label, bool primary, bool hot, int size = T4)
    {
        int radius = Mathf.RoundToInt(Mathf.Min(r.height * 0.5f, 10f));
        if (primary)
        {
            Shadow(r, radius, hot ? 0.26f : 0.16f);
            Round(r, hot ? ConeHi : Cone, radius);
            Label(r, label, size, Color.white, TextAnchor.MiddleCenter, true);
        }
        else
        {
            Round(r, hot ? PaperSunk : Paper, radius);
            GUI.Box(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f),
                    GUIContent.none, RoundStyle(radius + 1, hot ? Cone : Hair));
            Label(r, label, size, hot ? Ink : InkMid, TextAnchor.MiddleCenter, hot);
        }
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    /// <summary>进度条：底槽 + 填充。用于专项达标进度。</summary>
    public static void Bar(Rect r, float value, Color fill, Color track)
    {
        Round(r, track, Mathf.RoundToInt(r.height * 0.5f));
        float w = r.width * Mathf.Clamp01(value);
        if (w > 2f) Round(new Rect(r.x, r.y, w, r.height), fill, Mathf.RoundToInt(r.height * 0.5f));
    }

    /// <summary>列表行：左色条 + 标题 + 副标题，选中态靠左色条和底色区分，不靠位移。</summary>
    public static bool Row(Rect r, string title, string note, bool hot, bool primary, bool locked,
                           string index, string right = "")
    {
        int radius = R;
        Color fill;
        Color titleColor;
        Color noteColor;

        if (primary && !locked) fill = hot ? ConeHi : Cone;
        else if (locked) fill = PaperSunk;
        else fill = hot ? Paper : PaperSunk;

        if (primary && !locked) { titleColor = Color.white; noteColor = new Color(1f, 1f, 1f, 0.82f); }
        else if (locked) { titleColor = InkSoft; noteColor = InkSoft; }
        else { titleColor = Ink; noteColor = InkMid; }

        Shadow(r, radius, hot ? 0.20f : 0.10f);
        Round(r, fill, radius);

        if (hot && !(primary && !locked))
            Round(new Rect(r.x, r.y + 10f, 4f, r.height - 20f), Cone, 2);

        // 左编号 + 右状态只是两侧的浮层，标题在整行里真正居中
        if (!string.IsNullOrEmpty(index))
        {
            Color idxColor = (primary && !locked) ? new Color(1f, 1f, 1f, 0.70f) : InkSoft;
            Label(new Rect(r.x + S4, r.y, 36f, r.height), index, T1, idxColor, TextAnchor.MiddleCenter, true);
        }

        if (!string.IsNullOrEmpty(right))
            Label(new Rect(r.xMax - S4 - 96f, r.y, 96f, r.height), right,
                  T2, noteColor, TextAnchor.MiddleRight, false);

        float tw = r.width - S4 * 2f;
        if (string.IsNullOrEmpty(note))
        {
            // 单行项（退出游戏）：没有副标题，就把标题放在整行垂直居中
            Label(new Rect(r.x + S4, r.y, tw, r.height), title, T4, titleColor, TextAnchor.MiddleCenter, true);
        }
        else
        {
            Label(new Rect(r.x + S4, r.y + 9f, tw, 24f), title, T4, titleColor, TextAnchor.MiddleCenter, true);
            Label(new Rect(r.x + S4, r.y + 34f, tw, 19f), note, T2, noteColor, TextAnchor.MiddleCenter, false);
        }

        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }
}
