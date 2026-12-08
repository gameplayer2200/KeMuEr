import io

p = r'Assets/Scripts/GameMenu.cs'
s = io.open(p, encoding='utf-8').read()


def sub(old, new, count=1):
    global s
    assert old in s, old[:90]
    s = s.replace(old, new, count)


# 未解锁项：不要用琥珀高亮，改成灰底 + 灰字（仍可选中，点下去弹提示）
sub('''            bool hot = _sel == i;
            Color bg = it.primary
                ? (hot ? new Color(0.98f, 0.78f, 0.34f) : Amber)
                : (hot ? BtnHot : Btn);
            Color fg = it.primary ? new Color(0.09f, 0.10f, 0.12f) : Ink;

            GUI.DrawTexture(r, Tex(bg));
            if (!it.primary)
                GUI.DrawTexture(new Rect(r.x, r.y, 4f, r.height), Tex(hot ? Amber : PanelLine));''',
'''            bool hot = _sel == i;
            bool locked = it.locked;

            Color bg;
            if (locked) bg = hot ? new Color(0.14f, 0.15f, 0.17f, 1f) : new Color(0.09f, 0.10f, 0.115f, 1f);
            else if (it.primary) bg = hot ? new Color(0.98f, 0.78f, 0.34f) : Amber;
            else bg = hot ? BtnHot : Btn;

            Color fg;
            if (locked) fg = new Color(0.52f, 0.55f, 0.60f);
            else if (it.primary) fg = new Color(0.09f, 0.10f, 0.12f);
            else fg = Ink;

            GUI.DrawTexture(r, Tex(bg));
            if (!it.primary || locked)
                GUI.DrawTexture(new Rect(r.x, r.y, 4f, r.height),
                    Tex(locked ? new Color(0.28f, 0.30f, 0.34f) : (hot ? Amber : PanelLine)));''')

io.open(p, 'w', encoding='utf-8', newline='').write(s)
print('locked row style patched')
