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
        Time.timeScale = 1f;
    }

    void UpdatePaused()
    {
        float axis = 0f;
        try { axis = Input.GetAxisRaw("Stick Y"); } catch { axis = 0f; }

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || axis < -0.55f)
            _sel = (_sel + 1) % Labels.Length;
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || axis > 0.55f)
            _sel = (_sel + Labels.Length - 1) % Labels.Length;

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

    void OnDisable() { Time.timeScale = 1f; }
    void OnDestroy() { Time.timeScale = 1f; }

    // ---------------- 界面 ----------------

    void OnGUI()
    {
        UiKit.Begin();
        float vw = UiKit.VW, vh = UiKit.VH;

        if (!_paused)
        {
            Rect hint = new Rect(vw - 24f - 132f, vh - 150f, 132f, 34f);
            UiKit.Card(hint, UiKit.Paper, UiKit.R, 0.16f);
            UiKit.Label(hint, "Esc 暂停", UiKit.T2, UiKit.InkSoft, TextAnchor.MiddleCenter);
            return;
        }

        UiKit.Fill(new Rect(0f, 0f, vw, vh), new Color(0.02f, 0.04f, 0.06f, 0.62f));

        float w = Mathf.Min(480f, vw - 60f);
        float h = 336f;
        Rect card = new Rect((vw - w) * 0.5f, (vh - h) * 0.5f, w, h);
        UiKit.Card(card, UiKit.Paper, 14, 0.34f);

        // 顶部蓝色标条：跟考场指示牌同色，提示这是「界面层」不是游戏层
        UiKit.Round(new Rect(card.x, card.y, w, 6f), UiKit.SignBlue, 3);
        UiKit.Round(new Rect(card.x, card.y, w, 14f), UiKit.SignBlue, 6);

        float px = card.x + 28f, pw = w - 56f;

        UiKit.Label(new Rect(px, card.y + 28f, pw, 38f), "已暂停", UiKit.T6, UiKit.Ink, TextAnchor.MiddleLeft, true);
        UiKit.Label(new Rect(px, card.y + 66f, pw, 20f), "车已经停稳，可以放心离开",
                    UiKit.T2, UiKit.InkSoft);
        UiKit.Dash(new Rect(px, card.y + 94f, pw, 2f), UiKit.Hair, 8f, 6f);

        float top = card.y + 110f;
        float bh = 52f;

        for (int i = 0; i < Labels.Length; i++)
        {
            Rect r = new Rect(px, top + i * (bh + 8f), pw, bh);
            bool hot = _sel == i;
            if (r.Contains(Event.current.mousePosition) && !hot) _sel = i;

            if (UiKit.Button(r, Labels[i] + "　　" + Notes[i], i == 0, hot, UiKit.T4))
                Choose(i);
        }

        UiKit.Label(new Rect(px, card.y + h - 40f, pw, 20f),
                    "↑↓ 选择　回车 / 绿键 确认　红键 重开　黄键 返回",
                    UiKit.T2, UiKit.InkSoft, TextAnchor.MiddleCenter);
    }
}
