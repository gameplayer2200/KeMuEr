using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 场内暂停菜单：Esc 暂停（继续 / 重开本关 / 返回主菜单）。
/// 原来那个 BackToMenu 一按 Esc 就回菜单，中间没有任何缓冲，误触就等于丢进度 —— 换掉它。
/// 手柄按键不够用（四个键都被驾驶占了），所以进暂停用「长按绿键 1.2 秒」，
/// 面板里的确认/重开/返回分别复用绿键、红键、黄键。
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public string menuScene = "Menu";

    [Tooltip("长按绿键多久打开暂停（秒）。")]
    public float holdToOpen = 1.2f;

    bool _paused;
    int _sel;
    float _holdGreen;
    float _axisLatch;          // 摇杆一格一格挪，别让模拟量抖动带着光标乱飞
    bool _axisArmed = true;

    /// <summary>暂停中。场景里的 HUD / 提示条要据此让位，不然暂停面板下面还压着一堆字。</summary>
    public static bool IsPaused { get; private set; }

    static readonly string[] Labels = { "继续", "重开本关", "返回主菜单" };
    static readonly string[] Notes = { "回到车上", "本关从头开始", "放弃这一局" };

    // ---- 手柄键号：优先跟当前 CarInput 的预设走，取不到就用四键板的默认值 ----
    int _btnGreen = 3, _btnRed = 9, _btnYellow = 6;
    CarInput _input;

    void Start()
    {
        Time.timeScale = 1f;
        ResolveButtons();
    }

    void ResolveButtons()
    {
        if (_input == null) _input = GetComponent<CarInput>();
        if (_input == null) _input = GetComponentInParent<CarInput>();
        if (_input == null) _input = FindObjectOfType<CarInput>();
        if (_input == null) return;

        int g = _input.GetButtonIndex(CarAction.Drive);
        int r = _input.GetButtonIndex(CarAction.Reverse);
        int y = _input.GetButtonIndex(CarAction.Handbrake);
        if (g >= 0) _btnGreen = g;
        if (r >= 0) _btnRed = r;
        if (y >= 0) _btnYellow = y;
    }

    static bool JoyDown(int index)
    {
        if (index < 0) return false;
        try { return Input.GetKeyDown((KeyCode)((int)KeyCode.JoystickButton0 + index)); }
        catch { return false; }
    }

    static bool JoyHeld(int index)
    {
        if (index < 0) return false;
        try { return Input.GetKey((KeyCode)((int)KeyCode.JoystickButton0 + index)); }
        catch { return false; }
    }

    void Update()
    {
        if (_paused) { UpdatePaused(); return; }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))
        {
            Open();
            return;
        }

        // 长按绿键进暂停：绿键在场景里只触发一次「挂前进挡」，按住没有副作用
        if (JoyHeld(_btnGreen))
        {
            _holdGreen += Time.unscaledDeltaTime;
            if (_holdGreen >= holdToOpen)
            {
                _holdGreen = 0f;
                Open();
            }
        }
        else _holdGreen = 0f;
    }

    void Open()
    {
        _paused = true;
        IsPaused = true;
        _sel = 0;
        _holdGreen = 0f;
        Time.timeScale = 0f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        AudioListener.pause = false;   // 车已经停了，不闷掉音效，避免恢复时忘记
    }

    void Close()
    {
        _paused = false;
        IsPaused = false;
        Time.timeScale = 1f;
    }

    void UpdatePaused()
    {
        float axis = 0f;
        try { axis = Input.GetAxisRaw("Stick Y"); } catch { axis = 0f; }

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            _sel = (_sel + 1) % Labels.Length;
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            _sel = (_sel + Labels.Length - 1) % Labels.Length;

        // 摇杆：往上推是负值；一格要等 0.26 秒、且必须回中一次才会走下一格
        if (Mathf.Abs(axis) < 0.30f) _axisArmed = true;
        if (_axisLatch > 0f) _axisLatch -= Time.unscaledDeltaTime;
        else if (_axisArmed && Mathf.Abs(axis) > 0.55f)
        {
            if (axis > 0f) _sel = (_sel + 1) % Labels.Length;
            else _sel = (_sel + Labels.Length - 1) % Labels.Length;
            _axisLatch = 0.26f;
            _axisArmed = false;
        }

        // 直接按三个键也能动作，不用先挪光标
        if (Input.GetKeyDown(KeyCode.R) || JoyDown(_btnRed)) { Choose(1); return; }
        if (JoyDown(_btnYellow)) { Choose(2); return; }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)) { Choose(0); return; }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Space) || JoyDown(_btnGreen))
            Choose(_sel);
    }

    void Choose(int i)
    {
        _sel = i;
        if (i == 0) { Close(); return; }
        if (i == 1) { Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().name); return; }
        if (i == 2) { Time.timeScale = 1f; SceneManager.LoadScene(menuScene); }
    }

    void OnDisable()
    {
        Time.timeScale = 1f;
        IsPaused = false;
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        IsPaused = false;
    }

    // ---------------- 界面 ----------------

    void OnGUI()
    {
        UiKit.Begin();
        float vw = UiKit.VW, vh = UiKit.VH;

        if (!_paused)
        {
            // 成绩单铺在屏幕上时不显示右下角的暂停提示，免得同一屏三条提示打架
            if (Km2RouteDirector.ShowingResult) return;

            Rect hint = new Rect(vw - 24f - 132f, vh - 150f, 132f, 34f);
            UiKit.Card(hint, UiKit.Paper, UiKit.R, 0.16f);
            UiKit.Label(hint, "Esc 暂停", UiKit.T2, UiKit.InkSoft, TextAnchor.MiddleCenter);
            return;
        }

        // 暂停时把游戏画面压成背景板；HUD 那边会因为 IsPaused 让位
        UiKit.Scrim(new Rect(0f, 0f, vw, vh), 0.72f);

        float w = Mathf.Min(520f, vw - 60f);
        const float px = 30f;
        float pw = w - px * 2f;
        const float bh = 56f;
        float h = 104f + bh + 12f + 52f + 24f + 42f;

        // 面板从下方 10px 浮上来（unscaledTime，timeScale = 0 也动）
        float slide = (1f - UiKit.Eased("pause-in", 1f, 16f, 0f)) * 10f;
        Rect card = new Rect((vw - w) * 0.5f, (vh - h) * 0.5f + slide, w, h);
        UiKit.Card(card, UiKit.Paper, 14, 0.36f);

        // 顶部蓝色标条：跟考场指示牌同色，读作「界面层」
        UiKit.Round(new Rect(card.x, card.y, w, 6f), UiKit.SignBlue, 3);
        UiKit.Round(new Rect(card.x, card.y, w, 14f), UiKit.SignBlue, 6);

        UiKit.Label(new Rect(card.x + px, card.y + 26f, pw - 90f, 38f), "已暂停",
                    UiKit.T6, UiKit.Ink, TextAnchor.MiddleLeft, true);
        UiKit.Label(new Rect(card.x + px, card.y + 64f, pw - 60f, 20f), "车已经停稳，可以放心离开",
                    UiKit.T2, UiKit.InkSoft);

        // 右上角一个「暂停」小方牌，比再写一遍「II」稳定
        Rect glyph = new Rect(card.xMax - px - 34f, card.y + 30f, 34f, 34f);
        UiKit.Round(glyph, UiKit.PaperSunk, 9);
        UiKit.Round(new Rect(glyph.x + 10f, glyph.y + 9f, 5f, 16f), UiKit.InkSoft, 2);
        UiKit.Round(new Rect(glyph.x + 19f, glyph.y + 9f, 5f, 16f), UiKit.InkSoft, 2);

        UiKit.Dash(new Rect(card.x + px, card.y + 92f, pw, 2f), UiKit.Hair, 8f, 6f);

        // 主操作整宽，下面两个次操作各占一半
        float top = card.y + 104f;
        Rect b0 = new Rect(card.x + px, top, pw, bh);
        if (b0.Contains(Event.current.mousePosition) && _sel != 0) _sel = 0;
        if (UiKit.Button(b0, "", true, _sel == 0, UiKit.T4)) Choose(0);
        // 主按钮：左边动作、右边结果，字号和透明度分开，不再像两个并排的词
        UiKit.Label(new Rect(b0.x + 20f, b0.y, b0.width - 40f, b0.height),
                    "继续", UiKit.T2 + 5, Color.white, TextAnchor.MiddleLeft, true);
        UiKit.Label(new Rect(b0.x, b0.y, b0.width - 20f, b0.height),
                    "回到车上", UiKit.T1 + 3, UiKit.Fade(Color.white, 0.82f), TextAnchor.MiddleRight);

        float half = (pw - 14f) * 0.5f;
        Rect b1 = new Rect(card.x + px, top + bh + 12f, half, 52f);
        Rect b2 = new Rect(b1.xMax + 14f, b1.y, half, 52f);

        if (b1.Contains(Event.current.mousePosition) && _sel != 1) _sel = 1;
        if (UiKit.Button(b1, "重开本关", false, _sel == 1, UiKit.T4)) Choose(1);

        if (b2.Contains(Event.current.mousePosition) && _sel != 2) _sel = 2;
        if (UiKit.Button(b2, "返回主菜单", false, _sel == 2, UiKit.T4)) Choose(2);

        UiKit.Label(new Rect(b1.x, b1.yMax + 5f, half, 18f), "本关从头开始", UiKit.T2, UiKit.InkSoft, TextAnchor.MiddleCenter);
        UiKit.Label(new Rect(b2.x, b2.yMax + 5f, half, 18f), "放弃这一局", UiKit.T2, UiKit.InkSoft, TextAnchor.MiddleCenter);

        // 键位提示：键帽 + 说明，和主菜单同一套
        // 键位提示：键帽 + 说明，和主菜单同一套。手柄四个键都用来开车，所以这里写死它的复用规则。
        float ky = card.y + h - 34f;
        float kw = UiKit.Keys(card.x + px, ky, new[] { "↑ ↓", "摇杆" }, "选择",
                              UiKit.PaperSunk, UiKit.InkMid, UiKit.Hair, UiKit.InkSoft);
        kw += UiKit.Keys(card.x + px + kw + 14f, ky, new[] { "绿键" }, "确认",
                         UiKit.PaperSunk, UiKit.InkMid, UiKit.Hair, UiKit.InkSoft) + 14f;
        kw += UiKit.Keys(card.x + px + kw, ky, new[] { "红键" }, "重开",
                         UiKit.PaperSunk, UiKit.InkMid, UiKit.Hair, UiKit.InkSoft) + 14f;
        UiKit.Keys(card.x + px + kw, ky, new[] { "黄键" }, "返回主菜单",
                   UiKit.PaperSunk, UiKit.InkMid, UiKit.Hair, UiKit.InkSoft);
    }
}
