from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE

SRC = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_最终版7.pptx"
OUT = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_最终版8.pptx"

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


def set_text(sh, text, size, bold=False, color=INK_MID, align=PP_ALIGN.LEFT):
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


prs = Presentation(SRC)

# 第 10 页改为丁的 Xbox 手柄适配（映射、轴、校准）
s10 = prs.slides[9]
replacements = {
    "手柄：从「能开车」到「能操作整个游戏」": ("Xbox 手柄适配：把摇杆翻译成 ±35°", 18, True, INK),
    "四个键在开车时全被占满，所以其余操作都靠「长按」和「菜单里复用」": ("同一套车辆代码接 Xbox 手柄、键盘和自制四键板；差别只在输入层", 9.75, False, SOFT),
    "长按绿键 1.2 s": ("摇杆 X", 7.2, False, INK_MID),
    "打开暂停（= Esc）": ("方向盘 −35°~+35°", 7.2, False, INK_MID),
    "场上没有第五个键，只能用长按": ("死区 8%，0.12 s 一阶滤波", 7.2, False, INK_MID),
    "暂停面板": ("摇杆 Y", 7.2, False, INK_MID),
    "摇杆选择 · 绿键确认": ("油门 / 刹车", 7.2, False, INK_MID),
    "红键 = 重开本关，黄键 = 返回主菜单": ("同一根轴两头用：推是油门，拉是刹车", 7.2, False, INK_MID),
    "结算面板": ("四个键", 7.2, False, INK_MID),
    "摇杆选择 · 绿键 · 红键返回": ("1 档 / R 档 / 手刹 / 视角", 7.2, False, INK_MID),
    "训练「记入成绩」、考场「返回菜单」都是红键": ("与三套按键预设一致", 7.2, False, INK_MID),
    "长按蓝键 1.5 s": ("连接", 7.2, False, INK_MID),
    "重新扫描四个键位": ("插上即认成 HID Gamepad", 7.2, False, INK_MID),
    "换台电脑枚举出别的键号时现场救急": ("不装驱动、不走串口", 7.2, False, INK_MID),
    "菜单选择": ("校准", 7.2, False, INK_MID),
    "摇杆上下 · 绿键确认": ("上电采样 2 秒取零点", 7.2, False, INK_MID),
    "摇杆回中才走下一格，按住不刷屏": ("中位漂移 ±10%，断线回键盘代打", 7.2, False, INK_MID),
}
for sh in s10.shapes:
    if not sh.has_text_frame:
        continue
    t = sh.text_frame.text.strip()
    if t in replacements:
        text, size, bold, color = replacements[t]
        set_text(sh, text, size, bold, color)

# 新增陈的手柄长按页
slide = prs.slides.add_slide(prs.slide_layouts[6])
bg = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, prs.slide_width, prs.slide_height)
bg.fill.solid()
bg.fill.fore_color.rgb = BG
bg.line.fill.background()

accent = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.67), Inches(0.75), Inches(0.58), Inches(0.04))
accent.fill.solid()
accent.fill.fore_color.rgb = YELLOW
accent.line.fill.background()

add_text(slide, 0.67, 0.42, 8.66, 0.4, "手柄长按：四个键不够用，就用时间换功能", 18, True, INK)
add_text(slide, 0.67, 0.93, 8.66, 0.24, "驾驶时四个键全被占满；长按不增加按键，也不会和短按动作冲突", 9.75, False, SOFT)

cards = [
    ("长按绿键 1.2 s", "打开暂停（= Esc）。场上没有第五个键，只能用时间换一个入口。"),
    ("长按蓝键 1.5 s", "重新扫描四个键位；换一台电脑枚举出别的键号时现场救急。"),
    ("绿 + 红长按 1 s", "练习场打开选关；摇杆上下选，绿键开始，红键关闭。"),
    ("菜单里复用摇杆", "摇杆上下选择、绿键确认；回中才走下一格，按住不刷屏。"),
]
positions = [(0.67, 1.4), (5.15, 1.4), (0.67, 3.0), (5.15, 3.0)]
for (x, y), (t, body) in zip(positions, cards):
    card = slide.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(x), Inches(y), Inches(4.24), Inches(1.45))
    card.fill.solid()
    card.fill.fore_color.rgb = WHITE
    card.line.fill.background()
    bar = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(x), Inches(y), Inches(0.04), Inches(1.45))
    bar.fill.solid()
    bar.fill.fore_color.rgb = YELLOW
    bar.line.fill.background()
    add_text(slide, x + 0.2, y + 0.12, 3.84, 0.22, t, 10.5, True, INK)
    add_text(slide, x + 0.2, y + 0.4, 3.84, 0.95, body, 8.8, False, INK_MID)

bar = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.67), Inches(4.66), Inches(0.04), Inches(0.46))
bar.fill.solid()
bar.fill.fore_color.rgb = YELLOW
bar.line.fill.background()
add_text(slide, 0.9, 4.66, 8.2, 0.46, "长按阈值统一放在 CarInput / PauseMenu / LevelManager 的参数里，改手感不用改逻辑；短按动作不受影响。", 8.8, False, INK_MID)

KEYS = [
    "MET4332K · 互动游戏开发专题 · 自定义控制器",
    "CA 之后，我们又往前走了一步",
    "技术方向：四个选项里，为什么选「自定义控制器」",
    "架构与数据流：四层，依赖只往下走",
    "数据结构与优化：每帧都跑的东西，别分配内存",
    "怎么保证它不坏：四套 Play 模式自检",
    "运行手册：三步跑起来，两条命令验一遍",
    "CA 结尾留的四个问题，现在的答案",
    "关卡结构：四段式，练够了再考",
    "Xbox 手柄适配：把摇杆翻译成 ±35°",
    "判罚：把教练嘴里的规则写成字段",
    "先练够，才准考：五科各 80 分",
    "主菜单：三栏，把「练、考、进度」放在一屏",
    "HUD：任务、车辆、按键、字幕各占一块",
    "结算：先给结论，再给下一步",
    "手柄长按：四个键不够用，就用时间换功能",
    "代码对比 ①：教学结束之后做什么",
    "代码对比 ②：结束之后能做什么",
    "代码对比 ③：坡道终于有物理了",
    "一张地图 → 八个场景，各有各的职责",
    "五个专项训练场：把一科拆出来单独练",
    "地图：从「一片草地」到「一座有碰撞的城」",
    "声音：20 条语音 + 10 段音效，全部在运行时装配",
    "演示视频：从教学到五科连考",
    "谢谢",
]

slides = list(prs.slides)
elements = list(prs.slides._sldIdLst)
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
