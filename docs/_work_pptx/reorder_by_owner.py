from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE

SRC = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_分工版.pptx"
OUT = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_分工排序版.pptx"

FONT = "微软雅黑"
INK = RGBColor(0x1A, 0x1D, 0x21)
YELLOW = RGBColor(0xE8, 0xB3, 0x3C)
WHITE = RGBColor(0xFF, 0xFF, 0xFF)
SOFT = RGBColor(0x8A, 0x93, 0xA0)
INK_MID = RGBColor(0x3A, 0x40, 0x46)


def style_run(r, size, bold=False, color=WHITE):
    r.font.name = FONT
    r.font.size = Pt(size)
    r.font.bold = bold
    r.font.color.rgb = color


def add_text(slide, x, y, w, h, text, size=10.5, bold=False, color=WHITE, align=PP_ALIGN.LEFT):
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
    style_run(r, size, bold, color)
    return tb


def add_divider(prs, part, name, pct, role, bullets):
    slide = prs.slides.add_slide(prs.slide_layouts[6])

    bg = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, prs.slide_width, prs.slide_height)
    bg.fill.solid()
    bg.fill.fore_color.rgb = INK
    bg.line.fill.background()

    accent = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.67), Inches(0.75), Inches(0.58), Inches(0.04))
    accent.fill.solid()
    accent.fill.fore_color.rgb = YELLOW
    accent.line.fill.background()

    add_text(slide, 0.67, 0.95, 6.0, 0.22, part, 9.0, True, YELLOW)
    add_text(slide, 0.67, 1.32, 7.6, 0.72, name + " · " + pct, 30, True, WHITE)
    add_text(slide, 0.67, 2.18, 8.4, 0.4, role, 12.5, False, YELLOW)

    y = 3.0
    for line in bullets:
        sq = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.67), Inches(y + 0.07), Inches(0.07), Inches(0.07))
        sq.fill.solid()
        sq.fill.fore_color.rgb = YELLOW
        sq.line.fill.background()
        add_text(slide, 0.92, y, 8.2, 0.28, line, 10.5, False, WHITE)
        y += 0.38

    add_text(slide, 7.9, 4.85, 1.4, 0.24, part.split(" / ")[0] + " / 03", 8.0, False, SOFT, PP_ALIGN.RIGHT)
    return slide


prs = Presentation(SRC)

# 分工页：丁也参与 PPT
for sh in prs.slides[19].shapes:
    if sh.has_text_frame and sh.text_frame.text.startswith("Xbox 手柄、KM2 系统与最终考场"):
        tf = sh.text_frame
        tf.clear()
        p = tf.paragraphs[0]
        p.alignment = PP_ALIGN.LEFT
        r = p.add_run()
        r.text = "Xbox 手柄、KM2 系统与最终考场、最初的路线流程与挑战模式、UI 排版、报告与 PPT"
        style_run(r, 7.2, False, INK_MID)
        break

# 三个主讲分区页
d1 = add_divider(
    prs, "PART 01 / 03", "丁晓铭", "35%",
    "Xbox 手柄 · KM2 系统 · 最终考场 · UI 排版 · 报告与 PPT",
    ["Xbox 手柄映射、组合键、长按与死区",
     "KM2 路线/判定/评分/成绩记录与挑战模式",
     "最终考场搭建、UI 排版、报告与 PPT"]
)
d2 = add_divider(
    prs, "PART 02 / 03", "陈屹航", "35%",
    "教学关与练习关 · 键盘与四键板 · 主菜单 · 后续路线 · 场景",
    ["全部教学关与五个专项练习场",
     "键盘与四键板映射、主菜单",
     "后续路线与流程、大部分场景、模型与材质"]
)
d3 = add_divider(
    prs, "PART 03 / 03", "赵祉寒", "30%",
    "游戏音频与语音提示 · 界面文案 · 报告与 PPT · 演示视频",
    ["20 条语音与 10 段程序化音效",
     "界面文案与内容",
     "技术报告、PPT 与 4 分 06 秒演示视频"]
)

# 当前 24 页：原 21 页 + 3 页分区页（追加在末尾：索引 21/22/23）
order = [0, 19, 1, 2, 10, 11, 15, 16, 18, 21, 13, 8, 9, 5, 7, 22, 3, 4, 6, 14, 23, 12, 17, 20]
sldIdLst = prs.slides._sldIdLst
ids = list(sldIdLst)
for e in ids:
    sldIdLst.remove(e)
for i in order:
    sldIdLst.append(ids[i])

prs.save(OUT)
print("saved", OUT, "slides", len(prs.slides))
