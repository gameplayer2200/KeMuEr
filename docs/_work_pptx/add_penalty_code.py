from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE

SRC = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_最终版9.pptx"
OUT = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_最终版10.pptx"

FONT = "微软雅黑"
CODE_FONT = "Consolas"
INK = RGBColor(0x1A, 0x1D, 0x21)
INK_MID = RGBColor(0x3A, 0x40, 0x46)
SOFT = RGBColor(0x8A, 0x93, 0xA0)
BG = RGBColor(0xF2, 0xF3, 0xF5)
WHITE = RGBColor(0xFF, 0xFF, 0xFF)
YELLOW = RGBColor(0xE8, 0xB3, 0x3C)
CODE_BG = RGBColor(0x1E, 0x1E, 0x1E)
CODE_FG = RGBColor(0xD4, 0xD4, 0xD4)
COMMENT = RGBColor(0x6A, 0x99, 0x55)
LINE_NO = RGBColor(0x6E, 0x76, 0x81)


def first_text(slide):
    for sh in slide.shapes:
        if sh.has_text_frame and sh.text_frame.text.strip():
            return sh.text_frame.text.strip().split("\n")[0]
    return ""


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


def add_code_card(slide, x, y, w, h, lines):
    card = slide.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(x), Inches(y), Inches(w), Inches(h))
    card.fill.solid()
    card.fill.fore_color.rgb = CODE_BG
    card.line.fill.background()

    tb = slide.shapes.add_textbox(Inches(x + 0.14), Inches(y + 0.12), Inches(w - 0.28), Inches(h - 0.24))
    tf = tb.text_frame
    tf.word_wrap = False
    tf.margin_left = 0
    tf.margin_right = 0
    tf.margin_top = 0
    tf.margin_bottom = 0
    tf.vertical_anchor = MSO_ANCHOR.TOP

    for i, line in enumerate(lines, 1):
        p = tf.paragraphs[0] if i == 1 else tf.add_paragraph()
        p.alignment = PP_ALIGN.LEFT
        p.space_after = Pt(0)
        p.line_spacing = 1.0

        num = p.add_run()
        num.text = str(i).rjust(2) + "  "
        num.font.name = CODE_FONT
        num.font.size = Pt(7.2)
        num.font.color.rgb = LINE_NO

        code, comment = line, ""
        if "//" in line:
            idx = line.index("//")
            code, comment = line[:idx], line[idx:]

        if code:
            r = p.add_run()
            r.text = code
            r.font.name = CODE_FONT
            r.font.size = Pt(7.2)
            r.font.color.rgb = CODE_FG
        if comment:
            r = p.add_run()
            r.text = comment
            r.font.name = CODE_FONT
            r.font.size = Pt(7.2)
            r.font.color.rgb = COMMENT


prs = Presentation(SRC)

# 新增判罚代码页
slide = prs.slides.add_slide(prs.slide_layouts[6])
bg = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, prs.slide_width, prs.slide_height)
bg.fill.solid()
bg.fill.fore_color.rgb = BG
bg.line.fill.background()

accent = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.67), Inches(0.75), Inches(0.58), Inches(0.04))
accent.fill.solid()
accent.fill.fore_color.rgb = YELLOW
accent.line.fill.background()

add_text(slide, 0.67, 0.5, 8.66, 0.4, "判罚代码：规则写成字段，再用 Deduct 落地", 18, True, INK)
add_text(slide, 0.67, 0.93, 8.66, 0.24, "CA：进圈即过；EA：每项科目带一张 Km2Stage 规则表，命中哪条就扣哪条", 9.75, False, SOFT)

add_text(slide, 0.67, 1.32, 3.0, 0.22, "CA 版 · 一个半径判到底", 8.5, True, INK)
add_code_card(slide, 0.67, 1.58, 4.24, 2.8, [
    "// CA：只有一个通过半径",
    "if (Vector3.Distance(car.position, point.position) < 4.5f)",
    "    Pass();                  // 进圈即过，没有扣分项",
    "",
    "// 压线、停车、溜车都不判",
    "// 只要进圈，就算通过",
])

add_text(slide, 5.15, 1.32, 3.4, 0.22, "EA 版 · 规则字段 + Deduct", 8.5, True, INK)
add_code_card(slide, 5.15, 1.58, 4.16, 3.1, [
    "// EA：每条规则都是 Km2Stage 上的字段",
    "if (frontErr > stage.stopFrontOk)",
    "    Deduct(stage, \"前保险杠偏离停车线\",",
    "           stage.stopFrontPenalty);",
    "",
    "if (_slopeMaxRollback > stage.rollbackFatal)",
    "    Fail(stage, \"溜车超过 \" + Cm(stage.rollbackFatal));",
    "",
    "void Deduct(Km2Stage stage, string reason, int points) {",
    "    _score.Deduct(stage.number, reason,",
    "                  points, ElapsedSeconds);",
    "    ShowToast(\"扣 \" + points + \" 分：\" + reason, true);",
    "}",
])

add_text(slide, 0.67, 4.8, 8.66, 0.5,
         "判罚不再是散在 if 里的常数：每项科目带一张规则表，命中哪条就调 Deduct；扣分同时写进成绩册与 HUD toast，练习模式只提示、不终止。",
         8.5, False, INK_MID)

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
    "判罚代码：规则写成字段，再用 Deduct 落地",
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
