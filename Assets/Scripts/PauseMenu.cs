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

    GUIStyle _title, _item, _hint, _note;
    float _k;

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

    void BuildStyles()
    {
        _k = Mathf.Max(0.75f, Screen.height / 900f);

        _title = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(30 * _k),
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold
        };
        _title.normal.textColor = new Color(0.93f, 0.94f, 0.95f);

        _item = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(22 * _k),
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Bold
        };

        _note = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(14 * _k),
            alignment = TextAnchor.MiddleCenter
        };
        _note.normal.textColor = new Color(0.6f, 0.63f, 0.68f, 0.9f);

        _hint = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(15 * _k),
            alignment = TextAnchor.MiddleRight
        };
        _hint.normal.textColor = new Color(0.85f, 0.86f, 0.88f, 0.55f);
    }

    static Texture2D _tex;
    static Texture2D Tex()
    {
        if (_tex != null) return _tex;
        _tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var px = new Color32[16];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        _tex.SetPixels32(px);
        _tex.Apply();
        _tex.hideFlags = HideFlags.HideAndDontSave;
        return _tex;
    }

    static void Fill(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Tex());
        GUI.color = old;
    }

    void OnGUI()
    {
        if (BuildStylesNeeded()) BuildStyles();

        if (!_paused)
        {
            GUI.Label(new Rect(Screen.width - 360f, Screen.height - 40f, 340f, 24f), "Esc 暂停", _hint);
            return;
        }

        Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.04f, 0.72f));

        float w = Mathf.Min(460f * _k, Screen.width - 40f);
        float h = 300f * _k;
        Rect card = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

        Fill(card, new Color(0.075f, 0.088f, 0.105f, 0.97f));
        Fill(new Rect(card.x, card.y, 4f, card.height), new Color(0.91f, 0.70f, 0.24f, 1f));

        GUI.Label(new Rect(card.x, card.y + 22f * _k, card.width, 44f * _k), "已暂停", _title);

        float top = card.y + 92f * _k;
        float bh = 46f * _k;
        float pad = 28f * _k;

        for (int i = 0; i < Labels.Length; i++)
        {
            Rect r = new Rect(card.x + pad, top + i * (bh + 8f * _k), card.width - pad * 2f, bh);
            bool hot = _sel == i;
            if (r.Contains(Event.current.mousePosition) && !hot) _sel = i;

            Fill(r, hot ? new Color(0.98f, 0.78f, 0.34f) : new Color(0.12f, 0.135f, 0.155f, 1f));
            var st = new GUIStyle(_item);
            st.normal.textColor = hot ? new Color(0.09f, 0.10f, 0.12f) : new Color(0.9f, 0.92f, 0.94f);
            GUI.Label(new Rect(r.x + 18f * _k, r.y, r.width - 36f * _k, r.height), Labels[i], st);

            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Choose(i);
        }

        GUI.Label(new Rect(card.x, card.y + card.height - 46f * _k, card.width, 24f * _k),
            "↑↓ 选择   回车 / 绿键 确认   红键 重开   黄键 返回", _note);
    }

    bool BuildStylesNeeded()
    {
        return _title == null || Mathf.Abs(_k - Mathf.Max(0.75f, Screen.height / 900f)) > 0.001f;
    }
}
