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
    public static readonly Color InkSoft    = Hex("707A87");   // 弱文字 / 占位（比以前深一档，白底上不再发虚）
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
        EnsureFont();
        K = Mathf.Clamp(Screen.height / 800f, 0.70f, 1.6f);
        VW = Screen.width / K;
        VH = Screen.height / K;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(K, K, 1f));
    }

    // ==================== 字体 ====================

    static Font _font;
    static Font _numFont;

    /// <summary>数字用的字体名（速度、计时、总分这类大字用它，和正文拉开层次）。</summary>
    public static string NumFontName
    {
        get { return _numFont != null ? _numFont.name : FontName; }
    }

    /// <summary>当前用的字体名，界面上想显示「字体缺失」提示时用得到。</summary>
    public static string FontName
    {
        get { return _font != null ? _font.name : "(系统默认)"; }
    }

    public static string ActiveFont
    {
        get { return _font != null ? _font.name : "(null)"; }
    }

    /// <summary>
    /// IMGUI 默认只有 Arial，中文靠系统兜底，字重和字形在不同机器上会飘。
    /// 这里优先用雅黑一类的无衬线中文字体，找不到再退回系统字体。
    /// </summary>
    static void EnsureFont()
    {
        if (_font != null) return;

        // 系统里装了什么字体是运行时才知道的，先把候选过滤一遍，免得 Create 拿错名
        string[] installed = Font.GetOSInstalledFontNames();
        string[] candidates =
        {
            "Microsoft YaHei UI", "Microsoft YaHei", "微软雅黑",
            "PingFang SC", "Hiragino Sans GB", "Noto Sans CJK SC",
            "Source Han Sans SC", "SimHei"
        };

        var hits = new List<string>();
        for (int i = 0; i < candidates.Length; i++)
        {
            string want = candidates[i];
            for (int j = 0; j < installed.Length; j++)
                if (string.Equals(installed[j], want, System.StringComparison.OrdinalIgnoreCase))
                {
                    hits.Add(installed[j]);
                    break;
                }
        }

        string pick = hits.Count > 0 ? hits[0] : null;
        if (pick != null) _font = Font.CreateDynamicFontFromOSFont(pick, 28);
        if (_font == null) _font = Font.CreateDynamicFontFromOSFont(candidates, 28);
        Debug.Log("[UiKit] 字体候选命中 " + hits.Count + " 个：" + string.Join(", ", hits.ToArray())
                  + " → 使用 " + FontName);

        if (_font == null) return;

        GUI.skin.font = _font;
        StyleCache.Clear();   // 旧样式抓着老字体，得重建

        // 数字再挑一个更有「仪表盘」味道的：Bahnschrift / DIN / Segoe Semibold，
        // 都带中文兜底，混排（比如「0 / 5」「10 m」）也不会掉字。
        string num = FirstInstalled(installed, "Bahnschrift", "DIN Alternate", "DIN Condensed",
                                    "Segoe UI Semibold", "Consolas");
        if (!string.IsNullOrEmpty(num))
            _numFont = Font.CreateDynamicFontFromOSFont(new[] { num, FontName }, 48);
        Debug.Log("[UiKit] 数字字体：" + NumFontName);
    }

    static string FirstInstalled(string[] installed, params string[] wants)
    {
        for (int i = 0; i < wants.Length; i++)
            for (int j = 0; j < installed.Length; j++)
                if (string.Equals(installed[j], wants[i], System.StringComparison.OrdinalIgnoreCase))
                    return installed[j];
        return null;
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
            if (_font != null) st.font = _font;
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
                    GUIContent.none, RoundStyle(radius + 1, hot ? Fade(Cone, 0.55f) : Hair));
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

    /// <summary>整屏压暗：暂停、结算都走它，浓度只在一处改。</summary>
    public static void Scrim(Rect r, float alpha)
    {
        Fill(r, new Color(0.02f, 0.03f, 0.05f, alpha));
    }

    public static Color Fade(Color c, float a)
    {
        c.a = a;
        return c;
    }

    static readonly Dictionary<string, float> Anims = new Dictionary<string, float>();

    /// <summary>按 key 缓动到目标值。用 unscaledDeltaTime，暂停时也能动。
    /// 第一次调用直接用 start（默认 = target），要做「入场动画」就显式传 0。</summary>
    public static float Eased(string key, float target, float speed = 14f, float start = float.NaN)
    {
        float cur;
        if (!Anims.TryGetValue(key, out cur))
            cur = float.IsNaN(start) ? target : start;
        cur = Mathf.Lerp(cur, target, 1f - Mathf.Exp(-speed * Mathf.Max(0f, Time.unscaledDeltaTime)));
        Anims[key] = cur;
        return cur;
    }

    /// <summary>分段进度：走过的、当前的、没到的三种状态一眼分得开。</summary>
    public static void Stepper(Rect r, int count, int index)
    {
        if (count <= 1) return;
        float gap = 5f;
        float w = (r.width - gap * (count - 1)) / count;
        for (int i = 0; i < count; i++)
        {
            Color c = i < index ? Fade(SignBlue, 0.50f) : i == index ? Cone : Hair;
            Round(new Rect(r.x + i * (w + gap), r.y, w, r.height), c, Mathf.RoundToInt(r.height * 0.5f));
        }
    }

    /// <summary>把一段文字按宽度断成多行（西文按词、中文按字），排版前先算高度用。
    /// 原文里已有的换行（\n）先切开，每段再各自折行 —— 说明文案里本来就写死了换行。</summary>
    public static List<string> Wrap(string text, int size, float width, bool bold = false)
    {
        var lines = new List<string>();
        if (string.IsNullOrEmpty(text) || width <= 4f) return lines;

        string[] paragraphs = text.Replace("\r\n", "\n").Split('\n');
        for (int p = 0; p < paragraphs.Length; p++)
        {
            string para = paragraphs[p];
            if (para.Length == 0)
            {
                lines.Add("");
                continue;
            }

            var tokens = new List<string>();
            var word = new System.Text.StringBuilder();
            for (int i = 0; i < para.Length; i++)
            {
                char ch = para[i];
                bool ascii = (ch >= '0' && ch <= '9') || (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z')
                             || ch == '-' || ch == '/' || ch == '.' || ch == '%';
                if (ascii) { word.Append(ch); continue; }
                if (word.Length > 0) { tokens.Add(word.ToString()); word.Length = 0; }
                tokens.Add(ch.ToString());
            }
            if (word.Length > 0) tokens.Add(word.ToString());

            var sb = new System.Text.StringBuilder();
            float w = 0f;
            for (int i = 0; i < tokens.Count; i++)
            {
                string tk = tokens[i];
                float tw = Width(tk, size, bold);
                if (w + tw > width && sb.Length > 0)
                {
                    lines.Add(sb.ToString().TrimEnd());
                    sb.Length = 0;
                    w = 0f;
                    if (tk == " ") continue;
                }
                sb.Append(tk);
                w += tw;
            }
            lines.Add(sb.ToString().TrimEnd());
        }

        return lines;
    }

    /// <summary>
    /// 按宽度断行、按自己给的行距逐行画。IMGUI 的 wordWrap 行距由字体大小钉死，
    /// 中文多行挤在一起，所以说明文字统一走这里。返回总高度。
    /// </summary>
    public static float Lines(Rect r, string text, int size, Color color, float lineH, bool bold = false)
    {
        var lines = Wrap(text, size, r.width, bold);
        for (int i = 0; i < lines.Count; i++)
            Label(new Rect(r.x, r.y + i * lineH, r.width, lineH + 3f), lines[i],
                  size, color, TextAnchor.MiddleLeft, bold);

        return lines.Count * lineH;
    }

    /// <summary>画一排键帽 + 一句说明，返回占用的宽度。全项目的键位提示统一走它。</summary>
    public static float Keys(float x, float y, string[] caps, string label,
                             Color? capBg = null, Color? capFg = null, Color? capEdge = null, Color? labelC = null)
    {
        Color bg = capBg ?? new Color(1f, 1f, 1f, 0.10f);
        Color fg = capFg ?? new Color(1f, 1f, 1f, 0.78f);
        Color edge = capEdge ?? new Color(1f, 1f, 1f, 0.18f);
        Color lc = labelC ?? new Color(1f, 1f, 1f, 0.45f);

        float cx = x;
        for (int i = 0; i < caps.Length; i++)
        {
            float w = Width(caps[i], T1, true) + 14f;
            Rect r = new Rect(cx, y, w, 20f);
            GUI.Box(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), GUIContent.none, RoundStyle(6, edge));
            Round(r, bg, 5);
            Label(r, caps[i], T1, fg, TextAnchor.MiddleCenter, true);
            cx += w + 5f;
        }
        float lw = Width(label, T1) + 4f;
        Label(new Rect(cx, y, lw, 20f), label, T1, lc, TextAnchor.MiddleLeft);
        return cx + lw - x;
    }

    /// <summary>数字/计量专用标签：走数字字体，字号大、字重要窄，读起来像仪表。</summary>
    public static void Num(Rect r, string text, int size, Color c,
                           TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
    {
        string key = "num|" + size + "|" + (int)c.r + "," + (int)c.g + "," + (int)c.b + "," + (int)(c.a * 255)
                     + "|" + anchor + "|" + bold;
        GUIStyle st;
        if (!StyleCache.TryGetValue(key, out st))
        {
            st = new GUIStyle(GUI.skin.label);
            st.fontSize = size;
            st.alignment = anchor;
            st.richText = false;
            st.clipping = TextClipping.Overflow;
            st.wordWrap = false;
            st.normal.textColor = c;
            st.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            if (_numFont != null) st.font = _numFont;
            StyleCache[key] = st;
        }
        st.normal.textColor = c;
        GUI.Label(r, text, st);
    }

    /// <summary>
    /// 列表行：编号牌 + 左对齐的标题/副标题 + 右侧状态胶囊。
    /// 选中态靠「左侧橙色竖条 + 底色」区分，不做位移；主操作整行锥桶橙。
    /// </summary>
    public static bool Row(Rect r, string title, string note, bool hot, bool primary, bool locked,
                           string index, string right = "", Color? rightTint = null,
                           float rightColW = 0f)
    {
        int radius = R;
        bool filled = hot && !locked;      // 谁被选中谁实心橙；primary 只表示这是主操作，不再常亮

        Color fill = filled ? (hot ? ConeHi : Cone)
                   : locked ? PaperSunk
                   : (hot ? Paper : PaperSunk);
        Color titleColor = filled ? Color.white : (locked ? InkSoft : Ink);
        Color noteColor = filled ? Fade(Color.white, 0.84f) : (locked ? Fade(InkSoft, 0.80f) : InkMid);

        Shadow(r, radius, hot ? 0.22f : 0.10f);
        Round(r, fill, radius);

        // 浅色行补一圈 1px 描边，不然米白底铺在深色背景上边缘会糊
        if (!filled)
        {
            GUI.Box(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f),
                    GUIContent.none, RoundStyle(radius + 1, hot ? Fade(Cone, 0.55f) : Hair));
            Round(r, fill, radius);
        }

        // 选中：左侧竖条从中间长出来
        if (hot && !filled)
        {
            float h = Eased("rowbar|" + index, r.height - 22f, 18f);
            Round(new Rect(r.x + 2f, r.y + (r.height - h) * 0.5f, 4f, h), Cone, 2);
        }

        float textX = r.x + S4;
        if (!string.IsNullOrEmpty(index))
        {
            Rect chip = new Rect(r.x + S3, r.y + (r.height - 30f) * 0.5f, 34f, 30f);
            Round(chip, filled ? new Color(1f, 1f, 1f, 0.20f) : Paper, 8);
            Label(new Rect(chip.x, chip.y + 1f, chip.width, chip.height), index, T1,
                  filled ? Fade(Color.white, 0.92f) : InkSoft, TextAnchor.MiddleCenter, true);
            textX = chip.xMax + S3;
        }

        float rightW = string.IsNullOrEmpty(right) ? 0f : Width(right, T1, true) + 30f;
        float blockW = Mathf.Max(rightW, rightColW);
        float textW = Mathf.Max(40f, r.xMax - S4 - blockW - textX - 10f);

        if (string.IsNullOrEmpty(note))
        {
            Label(new Rect(textX, r.y, textW, r.height), title, T4, titleColor, TextAnchor.MiddleLeft, true);
        }
        else
        {
            Label(new Rect(textX, r.y + 11f, textW, 24f), title, T4, titleColor, TextAnchor.MiddleLeft, true);
            Label(new Rect(textX, r.y + 35f, textW, 19f), note, T2, noteColor, TextAnchor.MiddleLeft);
        }

        if (rightW > 0f)
        {
            Color tint = rightTint ?? (locked ? InkSoft : (filled ? Color.white : (hot ? Cone : InkSoft)));
            // 胶囊右对齐：一列行看下来右边齐成一条线，比各自贴边整齐
            Rect pr = new Rect(r.xMax - S4 - blockW + (blockW - rightW), r.y + (r.height - 22f) * 0.5f, rightW, 22f);
            Round(pr, filled ? new Color(1f, 1f, 1f, 0.22f) : Paper, 11);
            Dot(new Rect(pr.x + 9f, pr.y + (pr.height - 6f) * 0.5f, 6f, 6f), tint);
            Label(new Rect(pr.x + 20f, pr.y, pr.width - 26f, pr.height), right, T1, tint,
                  TextAnchor.MiddleLeft, true);
        }

        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }
}
