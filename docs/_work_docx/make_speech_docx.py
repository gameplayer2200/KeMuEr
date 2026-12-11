from docx import Document
from docx.shared import Pt, Cm, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_LINE_SPACING
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

OUT = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\8-16页演讲稿_5分钟.docx"

BLUE = RGBColor(0x0E, 0x4A, 0x7B)
ORANGE = RGBColor(0xE4, 0x57, 0x2E)
INK = RGBColor(0x33, 0x38, 0x3D)
SOFT = RGBColor(0x7A, 0x82, 0x8A)
FONT = "微软雅黑"


def set_run_font(run, size=10.5, bold=False, color=INK):
    run.font.name = FONT
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.color.rgb = color
    run._element.get_or_add_rPr().rFonts.set(qn("w:eastAsia"), FONT)


def add_body(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.line_spacing = 1.5
    p.paragraph_format.first_line_indent = Cm(0.74)
    r = p.add_run(text)
    set_run_font(r, 10.5, False, INK)
    return p


def add_heading(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(12)
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    set_run_font(r, 12, True, BLUE)
    return p


def add_bottom_border(paragraph, color="0E4A7B", size="10"):
    pPr = paragraph._p.get_or_add_pPr()
    pBdr = OxmlElement("w:pBdr")
    bottom = OxmlElement("w:bottom")
    bottom.set(qn("w:val"), "single")
    bottom.set(qn("w:sz"), size)
    bottom.set(qn("w:space"), "4")
    bottom.set(qn("w:color"), color)
    pBdr.append(bottom)
    pPr.append(pBdr)


doc = Document()

section = doc.sections[0]
section.page_width = Cm(21)
section.page_height = Cm(29.7)
section.top_margin = Cm(2.2)
section.bottom_margin = Cm(2.2)
section.left_margin = Cm(2.3)
section.right_margin = Cm(2.3)

# 默认样式
normal = doc.styles["Normal"]
normal.font.name = FONT
normal.font.size = Pt(10.5)
normal.element.rPr.rFonts.set(qn("w:eastAsia"), FONT)

# 标题
p = doc.add_paragraph()
p.paragraph_format.space_after = Pt(2)
r = p.add_run("《科目二》EA 汇报演讲稿")
set_run_font(r, 20, True, BLUE)

p = doc.add_paragraph()
p.paragraph_format.space_after = Pt(10)
r = p.add_run("第 8–16 页｜约 5 分钟｜丁晓铭")
set_run_font(r, 10.5, False, SOFT)
add_bottom_border(p)

# 开场
add_heading(doc, "开场（约 10 秒）")
add_body(doc, "接下来 8 到 16 页由我讲，主要回答三件事：CA 留下的问题怎么落地、关卡和手柄怎么接、判罚和 UI 为什么这么做。")

add_heading(doc, "第 8 页｜CA 四个问题的答案（约 30 秒）")
add_body(doc, "CA 留了四个问题。车头朝向不判，改判有没有挂过 R；库宽考场 2.5 米、训练场 2.7 米、侧方 2.8 米；坡道训练场重建成 4.56 度，并加上坡度物理；压线把 30 / 50 厘米写进 stage 字段，训练场强制开启。五个训练场全链路跑通，编译 0 error。")

add_heading(doc, "第 9 页｜关卡结构：四段式（约 30 秒）")
add_body(doc, "关卡现在是四段：6 步教学、城市自由练习、五项正式考试、挑战模式。城市练习键盘 0–5、手柄绿+红长按 1 秒选关；正式考试五项连考，不合格立即结算；挑战模式普通通关解锁，倒库 210 秒、侧方 90 秒、停车 2 秒扣 5 分。五个专项都到 80 分才开放考试。")

add_heading(doc, "第 10 页｜Xbox 手柄适配（约 35 秒）")
add_body(doc, "手柄这块我做 Xbox 适配：X 轴方向盘正负 35 度，死区 8%，0.12 秒滤波；Y 轴推是油门、拉是刹车；四个键对应 1 档、R 档、手刹、视角；插上就认成 HID，不装驱动；上电采样 2 秒取零点，断线回键盘。这里踩过坑：Stick Y 往上推是负值，用 invertThrottle 翻过来，否则菜单会往上拨却往下走。")

add_heading(doc, "第 11 页｜判罚规则表（约 35 秒）")
add_body(doc, "判罚做成一张表：限时、中途停车、坡道定点、边线、起步超时、后溜、熄火，每条对应 Km2Stage 字段。严格档是倒库 210 秒、侧方 90 秒；停车 2 秒扣 5 分；保险杠 30 厘米内满分、50 厘米不合格；边线 30 / 50 厘米；起步 30 秒；后溜 0.3 米不合格；熄火扣 10 分。转向灯没键，只写说明。还删掉了一条误伤的右边线 50 厘米规则。")

add_heading(doc, "第 12 页｜判罚代码（约 35 秒）")
add_body(doc, "代码里，CA 是距离小于 4.5 米就 Pass，压线、停车、溜车都不判；EA 是每条规则都是字段，命中就 Deduct 或 Fail，扣分同时写成绩册和 HUD。好处是规则只有一份，普通和挑战只换参数，训练场和考场共用同一套判定。")

add_heading(doc, "第 13 页｜80 分门槛（约 25 秒）")
add_body(doc, "80 分门槛：五个专项各留最好成绩，存在 PlayerPrefs，五项都大于等于 80，考试项才亮。没达标点考试会给提示“现在 2/5”，菜单顶部常驻进度，玩家不会跳过专项直接考。")

add_heading(doc, "第 14 页｜主菜单（约 30 秒）")
add_body(doc, "主菜单三栏：左边科目牌和操作提示，先告诉玩家怎么开；中间五项进度和考试状态；右边关卡清单，编号、标题、状态一行看清。整组垂直居中，1080p 和 720p 都不空不挤；颜色和字号只从 UiKit 取。")

add_heading(doc, "第 15 页｜HUD（约 30 秒）")
add_body(doc, "HUD 按“看哪里”分区：左上任务卡放科目、第 n/5 项、距离和时间；右上仪表放车速、挡位、手刹、成绩；底部按键条和字幕分两条，提示卡自适应不压字幕；中间留给车和线。同一套 HUD 也用于训练和挑战。")

add_heading(doc, "第 16 页｜结算页（约 30 秒）")
add_body(doc, "结算是先结论、再分项、最后给出路：顶部合格/不合格和总分，用绿和红；中间五项通过情况、扣分、用时；底部重新开始和返回菜单；通过后多一个挑战模式入口。这张截图是自检强制结算，只完成第一项，不是真实成绩。")

add_heading(doc, "收尾（约 5 秒）")
add_body(doc, "我这部分到这里，第 17 页交给陈屹航。")

# 页脚
footer = section.footer
fp = footer.paragraphs[0]
fp.alignment = WD_ALIGN_PARAGRAPH.CENTER
fr = fp.add_run("科目二 · EA 汇报 · 第 8–16 页")
set_run_font(fr, 8.5, False, SOFT)

doc.save(OUT)
print("saved", OUT)
