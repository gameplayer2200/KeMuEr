from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE

SRC = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_分工版.pptx"
OUT = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_最终版.pptx"

FONT = "微软雅黑"
INK = RGBColor(0x1A, 0x1D, 0x21)
INK_MID = RGBColor(0x3A, 0x40, 0x46)
SOFT = RGBColor(0x8A, 0x93, 0xA0)
BG = RGBColor(0xF2, 0xF3, 0xF5)
WHITE = RGBColor(0xFF, 0xFF, 0xFF)
YELLOW = RGBColor(0xE8, 0xB3, 0x3C)


def first_text(slide):
    for sh in slide.shapes:
        if sh.has_text_frame and sh.text_frame.text.strip():
            return sh.text_frame.text.strip().split("\n")[0]
    return ""


def set_text(sh, text, size=9.0, bold=False, color=INK_MID, align=PP_ALIGN.LEFT):
    tf = sh.text_frame
    tf.clear()
    p = tf.paragraphs[0]
    p.alignment = align
    r = p.add_run()
    r.text = text
    r.font.name = FONT
    r.font.size = Pt(size)
    r.font.bold = bold
    r.font.color.rgb = color


def add_text(slide, x, y, w, h, text, size=9.0, bold=False, color=INK_MID, align=PP_ALIGN.LEFT):
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.margin_left = 0
    tf.margin_right = 0
    tf.margin_top = 0
    tf.margin_bottom = 0
    tf.vertical_anchor = MSO_ANCHOR.TOP
    p = tf.paragraphs[0]
    p.alignment = align
    r = p.add_run()
    r.text = text
    r.font.name = FONT
    r.font.size = Pt(size)
    r.font.bold = bold
    r.font.color.rgb = color
    return tb


def add_card(slide, x, y, w, h, title, body):
    card = slide.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(x), Inches(y), Inches(w), Inches(h))
    card.fill.solid()
    card.fill.fore_color.rgb = WHITE
    card.line.fill.background()

    bar = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(x), Inches(y), Inches(0.04), Inches(h))
    bar.fill.solid()
    bar.fill.fore_color.rgb = YELLOW
    bar.line.fill.background()

    add_text(slide, x + 0.2, y + 0.12, w - 0.4, 0.22, title, 10.5, True, INK)
    add_text(slide, x + 0.2, y + 0.4, w - 0.4, h - 0.5, body, 8.8, False, INK_MID)


def add_new_slide(prs, title, subtitle, cards, note):
    slide = prs.slides.add_slide(prs.slide_layouts[6])

    bg = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, prs.slide_width, prs.slide_height)
    bg.fill.solid()
    bg.fill.fore_color.rgb = BG
    bg.line.fill.background()

    accent = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.67), Inches(0.75), Inches(0.58), Inches(0.04))
    accent.fill.solid()
    accent.fill.fore_color.rgb = YELLOW
    accent.line.fill.background()

    add_text(slide, 0.67, 0.42, 8.66, 0.4, title, 18, True, INK)
    add_text(slide, 0.67, 0.93, 8.66, 0.24, subtitle, 9.75, False, SOFT)

    positions = [(0.67, 1.4), (5.15, 1.4), (0.67, 3.0), (5.15, 3.0)]
    for (x, y), (t, b) in zip(positions, cards):
        add_card(slide, x, y, 4.24, 1.45, t, b)

    bar = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.67), Inches(4.66), Inches(0.04), Inches(0.46))
    bar.fill.solid()
    bar.fill.fore_color.rgb = YELLOW
    bar.line.fill.background()
    add_text(slide, 0.9, 4.66, 8.2, 0.46, note, 8.8, False, INK_MID)
    return slide


prs = Presentation(SRC)

# 分工页：更新为最终口径（含 PPT、KM2 拆分）
for sh in prs.slides[19].shapes:
    if not sh.has_text_frame:
        continue
    t = sh.text_frame.text.strip()
    if t.startswith("Xbox 手柄、KM2 系统与最终考场"):
        set_text(sh, "Xbox 手柄、KM2 最终考场部分、最初的路线流程与挑战模式、UI 排版、报告与 PPT", 7.2, False, INK_MID)
    elif t.startswith("教学/练习关、键盘与四键板、主菜单"):
        set_text(sh, "教学/练习关、KM2 训练关、键盘与四键板、主菜单、后续路线、大部分场景、PPT", 7.2, False, INK_MID)

# 两张补充内容页
add_new_slide(
    prs,
    "关卡结构：四段式，练够了再考",
    "教学 → 城市练习 → 正式考试 → 挑战；专项训练单独记分，五项 80 分解锁考试",
    [
        ("新手教学", "6 步按键教学，读挡位、手刹、油门、方向、视角与倒挡；教完在城里自由开一圈。"),
        ("城市练习", "不设固定路线；键盘 0–5 直接跳关，手柄绿+红长按 1 秒打开选关，选关时摘掉车辆输入。"),
        ("正式考试", "五项连考：倒车入库 → 侧方 → 坡道 → 直角 → 曲线；任何一项不合格立即结算。"),
        ("挑战模式", "普通通关后解锁；倒库 210 秒、侧方 90 秒、停车 2 秒扣 5 分、30 秒起步。"),
    ],
    "五个专项各留最好成绩，五项都到 80 分才开放正式考试；普通与挑战共用同一套判定函数，只换参数。",
)

add_new_slide(
    prs,
    "界面：从各写各的到一套设计令牌",
    "UiKit 统一颜色、字号、间距与圆角；主菜单、HUD、字幕、暂停与结算只从档位取值",
    [
        ("设计令牌", "逻辑分辨率 1600×800，缩放 0.70–1.6；字号 12 / 14 / 16 / 19 / 23 / 30 / 40 / 56 八档；纸白、指示牌蓝、锥桶橙。"),
        ("主菜单", "三栏：左侧科目牌、中间五项进度、右侧关卡清单；整组垂直居中，锁定项灰显并给一句提示。"),
        ("HUD 与字幕", "左上任务卡显示第 n/N 步，右上仪表放大车速/挡位/手刹；底部按键条与字幕安全区，提示卡按文字宽度自适应。"),
        ("结算与暂停", "不合格页给「重新开始（Enter）」与「返回菜单」；通过后可进挑战模式；长按绿键 1.2 秒暂停。"),
    ],
    "同一套令牌也用在挑战模式、专项训练与结算页，不再每个面板各写一套颜色和字号。",
)

# 最终顺序
KEYS = [
    "MET4332K · 互动游戏开发专题 · 自定义控制器",
    "分工与贡献",
    "CA 之后，我们又往前走了一步",
    "技术方向：四个选项里，为什么选「自定义控制器」",
    "架构与数据流：四层，依赖只往下走",
    "数据结构与优化：每帧都跑的东西，别分配内存",
    "怎么保证它不坏：四套 Play 模式自检",
    "运行手册：三步跑起来，两条命令验一遍",
    "CA 结尾留的四个问题，现在的答案",
    "关卡结构：四段式，练够了再考",
    "手柄：从「能开车」到「能操作整个游戏」",
    "判罚：把教练嘴里的规则写成字段",
    "代码对比 ③：坡道终于有物理了",
    "先练够，才准考：五科各 80 分",
    "代码对比 ②：结束之后能做什么",
    "界面：从各写各的到一套设计令牌",
    "一张地图 → 八个场景，各有各的职责",
    "五个专项训练场：把一科拆出来单独练",
    "代码对比 ①：教学结束之后做什么",
    "地图：从「一片草地」到「一座有碰撞的城」",
    "声音：20 条语音 + 10 段音效，全部在运行时装配",
    "演示视频：从教学到五科连考",
    "汇报到这里",
]

slides = list(prs.slides)
elements = list(prs.slides._sldIdLst)
assert len(slides) == len(elements), (len(slides), len(elements))
by_key = {first_text(s): e for s, e in zip(slides, elements)}
missing = [k for k in KEYS if k not in by_key]
assert not missing, missing

for e in elements:
    prs.slides._sldIdLst.remove(e)
for k in KEYS:
    prs.slides._sldIdLst.append(by_key[k])

prs.save(OUT)
print("saved", OUT, "slides", len(prs.slides))
for i, s in enumerate(prs.slides, 1):
    print(i, first_text(s))
