from pptx import Presentation
from pptx.util import Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN

SRC = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_分工排序版2.pptx"
OUT = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_分工排序版3.pptx"

FONT = "微软雅黑"
WHITE = RGBColor(255, 255, 255)
YELLOW = RGBColor(0xE8, 0xB3, 0x3C)
INK_MID = RGBColor(0x3A, 0x40, 0x46)


def set_text(sh, text, size, bold=False, color=WHITE):
    tf = sh.text_frame
    tf.clear()
    p = tf.paragraphs[0]
    p.alignment = PP_ALIGN.LEFT
    r = p.add_run()
    r.text = text
    r.font.name = FONT
    r.font.size = Pt(size)
    r.font.bold = bold
    r.font.color.rgb = color


prs = Presentation(SRC)

# 分工页
for sh in prs.slides[1].shapes:
    if not sh.has_text_frame:
        continue
    t = sh.text_frame.text.strip()
    if t.startswith("Xbox 手柄、KM2 系统与最终考场"):
        set_text(sh, "Xbox 手柄、KM2 最终考场部分、最初的路线流程与挑战模式、UI 排版、报告与 PPT",
                 7.2, False, INK_MID)
    elif t.startswith("教学/练习关、键盘与四键板、主菜单"):
        set_text(sh, "教学/练习关、KM2 训练关、键盘与四键板、主菜单、后续路线、大部分场景、PPT",
                 7.2, False, INK_MID)

# 丁分区页
for sh in prs.slides[9].shapes:
    if not sh.has_text_frame:
        continue
    t = sh.text_frame.text.strip()
    if t == "Xbox 手柄 · KM2 系统 · 最终考场 · UI 排版 · 报告与 PPT":
        set_text(sh, "Xbox 手柄 · KM2 最终考场 · 挑战模式 · UI 排版 · 报告与 PPT", 12.5, False, YELLOW)
    elif t == "KM2 路线/判定/评分/成绩记录与挑战模式":
        set_text(sh, "最终考场的路线/判定/评分/成绩记录与挑战模式", 10.5, False, WHITE)

# 陈分区页
for sh in prs.slides[15].shapes:
    if not sh.has_text_frame:
        continue
    t = sh.text_frame.text.strip()
    if t == "教学关与练习关 · 键盘与四键板 · 主菜单 · 后续路线 · 场景":
        set_text(sh, "教学关与练习关 · KM2 训练关 · 键盘与四键板 · 主菜单 · 场景", 12.5, False, YELLOW)
    elif t == "后续路线与流程、大部分场景、模型与材质":
        set_text(sh, "KM2 训练关、后续路线与流程、大部分场景、模型与材质", 10.5, False, WHITE)

prs.save(OUT)
print("saved", OUT)
