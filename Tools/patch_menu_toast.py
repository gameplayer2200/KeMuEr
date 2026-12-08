import io

p = r'Assets/Scripts/GameMenu.cs'
s = io.open(p, encoding='utf-8').read()


def sub(old, new, count=1):
    global s
    assert old in s, old[:90]
    s = s.replace(old, new, count)


# 1) 提示字段
sub('''    int _sel = 1;          // 默认停在「开始考试」上''',
'''    int _sel = 1;          // 默认停在「开始考试」上
    string _toast;         // 点被锁住的项时的一句话提示
    float _toastUntil;''')

# 2) 在转场遮罩之前画提示
sub('''        // 转场遮罩
        if (_pendingScene != null)''',
'''        // 一句话提示（点未解锁的「开始考试」时出现）
        if (!string.IsNullOrEmpty(_toast) && Time.unscaledTime < _toastUntil)
        {
            float tw = Mathf.Min(W * 0.6f, 620f);
            float th = Mathf.Max(34f, H * 0.05f);
            Rect box = new Rect((W - tw) * 0.5f, H - H * 0.075f - th - 12f, tw, th);
            GUI.DrawTexture(box, Tex(new Color(0.09f, 0.10f, 0.12f, 0.95f)));
            GUI.DrawTexture(new Rect(box.x, box.y, 4f, box.height), Tex(Amber));
            GUI.Label(new Rect(box.x + 14f, box.y, box.width - 24f, box.height), _toast,
                MakeStyle(Mathf.RoundToInt(15 * Mathf.Max(0.7f, Screen.height / 900f)), Ink, false, TextAnchor.MiddleLeft));
        }

        // 转场遮罩
        if (_pendingScene != null)''')

io.open(p, 'w', encoding='utf-8', newline='').write(s)
print('toast patched')
