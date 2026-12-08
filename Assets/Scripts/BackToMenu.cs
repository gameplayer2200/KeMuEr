using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 场内返回菜单：Esc 回到主菜单。挂在每个训练 / 考试场景的相机或根物体上。
/// 顺带在右下角画一行提示，免得玩家不知道能返回。
/// </summary>
public class BackToMenu : MonoBehaviour
{
    public string menuScene = "Menu";
    public bool showHint = true;


    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))
        {
            SceneManager.LoadScene(menuScene);
            return;
        }

        // 手柄按键都被占满了（蓝键长按是重绑扫描），所以返回只留键盘：Esc / 退格
    }

    void OnGUI()
    {
        if (!showHint) return;
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(Screen.height / 900f * 15f),
            alignment = TextAnchor.MiddleRight
        };
        style.normal.textColor = new Color(0.85f, 0.86f, 0.88f, 0.55f);
        GUI.Label(new Rect(Screen.width - 320f, Screen.height - 40f, 300f, 24f), "Esc 返回菜单", style);
    }
}
