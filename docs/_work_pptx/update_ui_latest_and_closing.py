from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE

SRC = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_最终版6.pptx"
OUT = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_最终版7.pptx"

FONT = "微软雅黑"
INK = RGBColor(0x1A, 0x1D, 0x21)
WHITE = RGBColor(0xFF, 0xFF, 0xFF)
SOFT = RGBColor(0x8A, 0x93, 0xA0)

SHOTS = [
    (12, r"c:\Users\xiaoming\Downloads\KeMuEr\Assets\Screenshots\ui_menu_latest.png", "截图：当前版本 · 主菜单"),
    (13, r"c:\Users\xiaoming\Downloads\KeMuEr\Assets\Screenshots\ui_hud_latest.png", "截图：当前版本 · 考试 HUD"),
    (14, r"c:\Users\xiaoming\Downloads\KeMuEr\Assets\Screenshots\ui_result_latest.png", "截图：当前版本 · 结算页"),
]

prs = Presentation(SRC)

# 替换三张 UI 截图为最新运行截图
for idx, path, caption in SHOTS:
    slide = prs.slides[idx]
    for sh in list(slide.shapes):
        if sh.shape_type == 13:  # PICTURE
            sh._element.getparent().remove(sh._element)
    # 1468x695 ≈ 2.112:1，按宽度 5.4 放置，保持比例
    w = 5.4
    h = w * 695.0 / 1468.0
    y = 1.34 + (3.04 - h) / 2.0
    slide.shapes.add_picture(path, Inches(0.67), Inches(y), width=Inches(w), height=Inches(h))

    # 图片下方说明
    tb = slide.shapes.add_textbox(Inches(0.67), Inches(4.08), Inches(5.4), Inches(0.2))
    tf = tb.text_frame
    tf.margin_left = 0
    tf.margin_right = 0
    tf.margin_top = 0
    tf.margin_bottom = 0
    p = tf.paragraphs[0]
    p.alignment = PP_ALIGN.LEFT
    r = p.add_run()
    r.text = caption
    r.font.name = FONT
    r.font.size = Pt(7.5)
    r.font.color.rgb = SOFT

# 最后一页只保留「谢谢」
last = prs.slides[-1]
for sh in list(last.shapes):
    sh._element.getparent().remove(sh._element)

bg = last.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, prs.slide_width, prs.slide_height)
bg.fill.solid()
bg.fill.fore_color.rgb = INK
bg.line.fill.background()

tb = last.shapes.add_textbox(0, 0, prs.slide_width, prs.slide_height)
tf = tb.text_frame
tf.vertical_anchor = MSO_ANCHOR.MIDDLE
tf.margin_left = 0
tf.margin_right = 0
tf.margin_top = 0
tf.margin_bottom = 0
p = tf.paragraphs[0]
p.alignment = PP_ALIGN.CENTER
r = p.add_run()
r.text = "谢谢"
r.font.name = FONT
r.font.size = Pt(44)
r.font.bold = True
r.font.color.rgb = WHITE

prs.save(OUT)
print("saved", OUT)
