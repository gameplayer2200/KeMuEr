import io

p = r'Assets/Scripts/GameMenu.cs'
s = io.open(p, encoding='utf-8').read()


def sub(old, new, count=1):
    global s
    assert old in s, old[:90]
    s = s.replace(old, new, count)


# 1) 菜单项：专项带成绩备注；考试未达标则锁住
sub('''        _items.Add(new Item { label = "开始考试", note = "五项连考 · 倒车入库起", scene = SceneExam, primary = true });
        _items.Add(new Item { label = "倒车入库", note = "专项训练", scene = SceneBay });
        _items.Add(new Item { label = "侧方停车", note = "专项训练", scene = SceneParallel });
        _items.Add(new Item { label = "半坡定点停车", note = "专项训练", scene = SceneSlope });
        _items.Add(new Item { label = "直角转弯", note = "专项训练", scene = SceneCorner });
        _items.Add(new Item { label = "曲线行驶 S 弯", note = "专项训练", scene = SceneCurve });''',
'''        bool unlocked = Km2Records.AllSubjectsPassed;
        _items.Add(new Item
        {
            label = unlocked ? "开始考试" : "开始考试（未解锁）",
            note = unlocked ? "五项连考 · 倒车入库起" : ("五个专项都到 80 分才解锁 · 现在 " + Km2Records.SubjectsPassed() + "/" + Km2Records.SubjectKeys.Length),
            scene = SceneExam,
            primary = true,
            locked = !unlocked
        });
        _items.Add(new Item { label = "倒车入库", note = Km2Records.SubjectNote("bay"), scene = SceneBay });
        _items.Add(new Item { label = "侧方停车", note = Km2Records.SubjectNote("parallel"), scene = SceneParallel });
        _items.Add(new Item { label = "半坡定点停车", note = Km2Records.SubjectNote("slope"), scene = SceneSlope });
        _items.Add(new Item { label = "直角转弯", note = Km2Records.SubjectNote("corner"), scene = SceneCorner });
        _items.Add(new Item { label = "曲线行驶 S 弯", note = Km2Records.SubjectNote("curve"), scene = SceneCurve });''')

# 2) Activate：锁住的项不进场，给一句提示
sub('''        if (string.IsNullOrEmpty(it.scene)) return;

        // 挑战模式靠这个静态字段跨场景传参，其它入口一律回到普通''',
'''        if (string.IsNullOrEmpty(it.scene)) return;

        if (it.locked)
        {
            _toast = "先把五个专项都练到 80 分（现在 " + Km2Records.SubjectsPassed() + "/" + Km2Records.SubjectKeys.Length + "）";
            _toastUntil = Time.unscaledTime + 2.2f;
            return;
        }

        // 挑战模式靠这个静态字段跨场景传参，其它入口一律回到普通''')

# 3) Item 加 locked 字段
sub('''        public bool primary;
        public bool quit;''',
'''        public bool primary;
        public bool quit;
        public bool locked;''')

io.open(p, 'w', encoding='utf-8', newline='').write(s)
print('menu items patched')
