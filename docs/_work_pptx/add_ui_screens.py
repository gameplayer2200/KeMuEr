from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE

SRC = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_最终版5.pptx"
OUT = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_最终版6.pptx"

FONT = "微软雅黑"
INK = RGBColor(0x1A, 0x1D, 0x21)
INK_MID = RGBColor(0x3A, 0x40, 0x46)
SOFT = RGBColor(0x8A, 0x93, 0xA0)
BG = RGBColor(0xF2, 0xF3, 0xF5)
WHITE = RGBColor(0xFF, 0xFF, 0xFF)
YELLOW = RGBColor(0xE8, 0xB3, 0x3C)

ASSETS = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\_work_pptx\assets"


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


def build_ui_slide(slide, title, subtitle, image, blocks, note):
    for sh in list(slide.shapes):
        sh._element.getparent().remove(sh._element)

    bg = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, Inches(10), Inches(5.625))
    bg.fill.solid()
    bg.fill.fore_color.rgb = BG
    bg.line.fill.background()

    accent = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.67), Inches(0.75), Inches(0.58), Inches(0.04))
    accent.fill.solid()
    accent.fill.fore_color.rgb = YELLOW
    accent.line.fill.background()

    add_text(slide, 0.67, 0.42, 8.66, 0.4, title, 18, True, INK)
    add_text(slide, 0.67, 0.93, 8.66, 0.24, subtitle, 9.75, False, SOFT)

    frame = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.64), Inches(1.31), Inches(5.48), Inches(3.12))
    frame.fill.solid()
    frame.fill.fore_color.rgb = WHITE
    frame.line.fill.background()
    slide.shapes.add_picture(image, Inches(0.67), Inches(1.34), width=Inches(5.4), height=Inches(3.04))

    y = 1.35
    for t, body in blocks:
        sq = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(6.35), Inches(y + 0.06), Inches(0.07), Inches(0.07))
        sq.fill.solid()
        sq.fill.fore_color.rgb = YELLOW
        sq.line.fill.background()
        add_text(slide, 6.52, y, 2.9, 0.22, t, 10.2, True, INK)
        add_text(slide, 6.52, y + 0.26, 2.9, 0.55, body, 8.2, False, INK_MID)
        y += 0.88

    bar = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.67), Inches(4.74), Inches(0.04), Inches(0.4))
    bar.fill.solid()
    bar.fill.fore_color.rgb = YELLOW
    bar.line.fill.background()
    add_text(slide, 0.9, 4.74, 8.2, 0.4, note, 8.4, False, SOFT)


prs = Presentation(SRC)

# 把原来的单页 UI 改成三页：主菜单 / HUD / 结算
ui1 = prs.slides[12]
build_ui_slide(
    ui1,
    "主菜单：三栏，把「练、考、进度」放在一屏",
    "先告诉玩家「怎么开」，再告诉他「还差什么」；不需要先读说明书",
    ASSETS + r"\ui_menu_1600x900.png",
    [
        ("左：科目牌 + 操作提示", "科目名、当前模式、推荐入口放在最显眼的位置；新手第一次进来先看到「怎么开」，而不是一堆关卡。"),
        ("中：五项进度 + 考试状态", "五个专项的达标数、正式考试与挑战模式状态常驻；练不够时考试项灰着，直接写「现在 2/5」，不用点进去才知道。"),
        ("右：编号 + 标题 + 状态", "每一行左编号、中标题、右状态，扫一眼就知道哪项没练、哪项已解锁；锁定项灰显并给一句话原因。"),
        ("整组垂直居中", "1600×800 逻辑空间下整组居中，1080p / 720p 都不空不挤；底部只留键盘与手柄提示。"),
    ],
    "颜色只从 UiKit 取：纸白底、指示牌蓝结构色、锥桶橙主操作；字号 12–56 八档。",
)


def add_ui_slide(prs, title, subtitle, image, blocks, note):
    slide = prs.slides.add_slide(prs.slide_layouts[6])
    build_ui_slide(slide, title, subtitle, image, blocks, note)
    return slide


add_ui_slide(
    prs,
    "HUD：任务、车辆、按键、字幕各占一块",
    "开车时视线不离开路面，重要信息按「看哪里」分区，而不是堆在中间",
    ASSETS + r"\ui_hud_1600x900.png",
    [
        ("左上：任务卡", "当前科目、第 n/N 步、目标距离和时间放在左上；玩家不用记流程，扫一眼就知道下一步。"),
        ("右上：仪表", "车速、挡位、手刹、成绩、用时放大到右上；数字大、对比高，余光也能读到。"),
        ("底部：按键条 + 字幕", "按键条和字幕分成两条：按键条常驻，字幕只在说话时出现；提示卡按文字宽度自适应，不压字幕。"),
        ("中间留空", "屏幕中心留给车和线，不放常驻面板；倒车入库时库角、边线不会被 UI 挡住。"),
    ],
    "同一套 HUD 也用于专项训练与挑战模式，只换标题和状态，不再每个场景写一套。",
)

add_ui_slide(
    prs,
    "结算：先给结论，再给下一步",
    "合格/不合格、总分、分项、去向，四件事按阅读顺序从上往下排",
    ASSETS + r"\ui_result_1600x900.png",
    [
        ("顶部：结论", "先用通行绿/禁令红给「合格/不合格」和总分；玩家不用逐项算，也知道这局过没过。"),
        ("中部：分项", "五项逐条列出通过/未完成、扣分与用时；哪一科丢分、为什么丢，一眼能对上。"),
        ("底部：两个出口", "「重新开始（Enter）」和「返回菜单」固定在底部；不合格也能一键重来，不用回菜单再点一次。"),
        ("通过后：挑战入口", "通过后多一个「挑战模式 · 严格规则」，把下一档难度放在结算页，玩家顺势就能继续。"),
    ],
    "结算页与主菜单、HUD 共用同一套 UiKit 令牌；按钮只有主操作（锥桶橙）和次操作（纸白）两档。",
)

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
    "手柄：从「能开车」到「能操作整个游戏」",
    "判罚：把教练嘴里的规则写成字段",
    "先练够，才准考：五科各 80 分",
    "主菜单：三栏，把「练、考、进度」放在一屏",
    "HUD：任务、车辆、按键、字幕各占一块",
    "结算：先给结论，再给下一步",
    "代码对比 ①：教学结束之后做什么",
    "代码对比 ②：结束之后能做什么",
    "代码对比 ③：坡道终于有物理了",
    "一张地图 → 八个场景，各有各的职责",
    "五个专项训练场：把一科拆出来单独练",
    "地图：从「一片草地」到「一座有碰撞的城」",
    "声音：20 条语音 + 10 段音效，全部在运行时装配",
    "演示视频：从教学到五科连考",
    "汇报到这里",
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
