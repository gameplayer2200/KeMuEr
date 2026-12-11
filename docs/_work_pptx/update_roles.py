from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN

SRC = "科目二.pptx"
OUT = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_分工版.pptx"

INK = RGBColor(26, 29, 33)
INK_MID = RGBColor(58, 64, 70)
INK_SOFT = RGBColor(138, 145, 153)
WHITE = RGBColor(255, 255, 255)
CONE = RGBColor(228, 87, 46)
FONT = "微软雅黑"


def set_text(shape, text, size, bold=False, color=INK, align=PP_ALIGN.LEFT):
    tf = shape.text_frame
    tf.clear()
    tf.word_wrap = True
    p = tf.paragraphs[0]
    p.alignment = align
    r = p.add_run()
    r.text = text
    r.font.name = FONT
    r.font.size = Pt(size)
    r.font.bold = bold
    r.font.color.rgb = color
    tf.margin_left = 0
    tf.margin_right = 0
    tf.margin_top = 0
    tf.margin_bottom = 0


prs = Presentation(SRC)

# ---------- Slide 13: 四个人 -> 三个人 ----------
s13 = prs.slides[12]
for sh in s13.shapes:
    if sh.has_text_frame and "四个人" in sh.text_frame.text:
        set_text(sh, "语音离线合成、音效程序化生成；场景文件零改动，三个人改同一份工程也不打架",
                 9.75, False, INK_SOFT)

# ---------- Slide 14: 标题点明 Xbox 手柄适配 ----------
s14 = prs.slides[13]
for sh in s14.shapes:
    if sh.has_text_frame and sh.text_frame.text.startswith("手柄：从"):
        set_text(sh, "Xbox 手柄适配：从「能开车」到「能操作整个游戏」",
                 18, True, INK)

# ---------- Slide 20: 分工与贡献 ----------
s20 = prs.slides[19]

# 标题与副标题
for sh in s20.shapes:
    if sh.has_text_frame and sh.text_frame.text == "分工与贡献":
        set_text(sh, "分工与贡献", 18, True, INK)
    elif sh.has_text_frame and sh.text_frame.text.startswith("按提交记录整理"):
        set_text(sh, "按提交记录整理；占比 35 / 30 / 35；每人负责的模块对应后半场要讲的幻灯片",
                 9.75, False, INK_SOFT)

# 表头：插入“占比”列，并把“负责模块”右移
for sh in s20.shapes:
    if not sh.has_text_frame:
        continue
    t = sh.text_frame.text.strip()
    if t == "负责模块":
        sh.left = Inches(4.85)
        sh.width = Inches(4.45)
    elif t in ("组员", "学号"):
        pass

# 新增“占比”表头
head = s20.shapes.add_textbox(Inches(3.99), Inches(1.42), Inches(0.8), Inches(0.2))
set_text(head, "占比", 7.6, True, WHITE)

# 更新三行模块文本、位置，并插入占比
rows = [
    ("丁晓铭", "35%", "Xbox 手柄、KM2 系统与最终考场、最初的路线流程与挑战模式、UI 排版、报告", 1.95),
    ("赵祉寒", "30%", "游戏音频与语音提示、界面文案、报告与 PPT", 2.65),
    ("陈屹航", "35%", "教学/练习关、键盘与四键板、主菜单、后续路线流程、大部分场景、PPT", 3.35),
]
for name, pct, module, y in rows:
    for sh in s20.shapes:
        if not sh.has_text_frame:
            continue
        t = sh.text_frame.text.strip()
        if t == name:
            set_text(sh, name, 8.19, True, INK)
        elif t == module or (name == "丁晓铭" and t.startswith("车辆物理与输入")) \
                or (name == "赵祉寒" and t.startswith("幻灯片与教学关文案")) \
                or (name == "陈屹航" and t.startswith("场景搭建、考点与训练场布置")):
            set_text(sh, module, 7.2, False, INK_MID)
            sh.left = Inches(4.85)
            sh.width = Inches(4.45)
    pct_box = s20.shapes.add_textbox(Inches(3.99), Inches(y - 0.02), Inches(0.8), Inches(0.24))
    set_text(pct_box, pct, 8.19, True, CONE)

# 贡献口径第一条补上占比
for sh in s20.shapes:
    if sh.has_text_frame and sh.text_frame.text.startswith("1. 分工按提交记录"):
        set_text(sh, "1. 分工按提交记录（文件 + 关键模块）与工时整理，占比为 35 / 30 / 35，组内确认为准。",
                 7.0, False, INK_MID)

prs.save(OUT)
print("saved", OUT)
