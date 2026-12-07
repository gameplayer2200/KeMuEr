# -*- coding: utf-8 -*-
"""按 .scratch/deck/*.svg 的最终设计稿重建 7 页汇报 PPT（960x540 px @ 96dpi）。"""
import os
from pptx import Presentation
from pptx.util import Emu, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE
from pptx.enum.dml import MSO_LINE_DASH_STYLE

PX = 9525  # 1 px = 9525 EMU
FONT = "Microsoft YaHei"

DARK   = "1A1D21"
LIGHT  = "F2F3F5"
WHITE  = "FFFFFF"
PAPER  = "F7F8FA"
BORDER = "DDE1E6"
GOLD   = "E8B33C"
RED    = "E05C4A"
BLUE   = "5B9BD5"
GREEN  = "4CAF6E"
PURPLE = "9B6BD6"
INK    = "2B3036"
INK2   = "3A4046"
GREY   = "8A9199"
RULE   = "E9EDF1"
DASHC  = "C7CDD4"

prs = Presentation()
prs.slide_width = Emu(960 * PX)
prs.slide_height = Emu(540 * PX)


def C(h):
    return RGBColor.from_string(h)


def _set_ea(run, name=FONT):
    rPr = run._r.get_or_add_rPr()
    for tag in ("a:ea", "a:cs"):
        el = rPr.find("{http://schemas.openxmlformats.org/drawingml/2006/main}" + tag.split(":")[1])
        if el is None:
            from lxml import etree
            el = etree.SubElement(rPr, "{http://schemas.openxmlformats.org/drawingml/2006/main}" + tag.split(":")[1])
        el.set("typeface", name)


def rect(x, y, w, h, fill=None, line=None, lw=1.0, dash=None, radius=None, shape=None):
    if shape is None:
        shape = MSO_SHAPE.ROUNDED_RECTANGLE if radius else MSO_SHAPE.RECTANGLE
    s = prs.slides[-1].shapes.add_shape(shape, Emu(int(x * PX)), Emu(int(y * PX)),
                                        Emu(int(w * PX)), Emu(int(h * PX)))
    if radius and shape == MSO_SHAPE.ROUNDED_RECTANGLE:
        try:
            s.adjustments[0] = min(0.5, radius / (min(w, h) / 2.0))
        except Exception:
            pass
    if fill:
        s.fill.solid()
        s.fill.fore_color.rgb = C(fill)
    else:
        s.fill.background()
    if line:
        s.line.color.rgb = C(line)
        s.line.width = Emu(int(lw * 12700))
        if dash:
            s.line.dash_style = MSO_LINE_DASH_STYLE.DASH
    else:
        s.line.fill.background()
    s.shadow.inherit = False
    s.text_frame.word_wrap = False
    return s


def circle(cx, cy, r, fill):
    s = prs.slides[-1].shapes.add_shape(MSO_SHAPE.OVAL, Emu(int((cx - r) * PX)), Emu(int((cy - r) * PX)),
                                        Emu(int(2 * r * PX)), Emu(int(2 * r * PX)))
    s.fill.solid()
    s.fill.fore_color.rgb = C(fill)
    s.line.fill.background()
    s.shadow.inherit = False
    return s


def tri(x, y, w, h, fill):
    s = prs.slides[-1].shapes.add_shape(MSO_SHAPE.ISOSCELES_TRIANGLE, Emu(int(x * PX)), Emu(int(y * PX)),
                                        Emu(int(w * PX)), Emu(int(h * PX)))
    s.rotation = 180
    s.fill.solid()
    s.fill.fore_color.rgb = C(fill)
    s.line.fill.background()
    s.shadow.inherit = False
    return s


def text(x, y, s, size, color=INK, bold=False, anchor="left", width=None, name=FONT):
    """(x, y) 是 SVG 基线坐标。"""
    top = y - size * 1.02
    h = size * 1.55
    w = width if width is not None else max(40, len(s) * size * 1.05 + 20)
    if anchor == "right":
        left = x - w
    elif anchor == "center":
        left = x - w / 2.0
    else:
        left = x
    tb = prs.slides[-1].shapes.add_textbox(Emu(int(left * PX)), Emu(int(top * PX)),
                                           Emu(int(w * PX)), Emu(int(h * PX)))
    tf = tb.text_frame
    tf.word_wrap = False
    tf.margin_left = tf.margin_right = tf.margin_top = tf.margin_bottom = 0
    tf.vertical_anchor = MSO_ANCHOR.TOP
    p = tf.paragraphs[0]
    p.alignment = {"left": PP_ALIGN.LEFT, "right": PP_ALIGN.RIGHT, "center": PP_ALIGN.CENTER}[anchor]
    r = p.add_run()
    r.text = s
    r.font.size = Pt(size * 0.75)   # px -> pt
    r.font.bold = bold
    r.font.color.rgb = C(color)
    r.font.name = name
    _set_ea(r, name)
    return tb


def badge_num(cx, cy, s, size=14, color=WHITE):
    w = 30
    tb = prs.slides[-1].shapes.add_textbox(Emu(int((cx - w / 2) * PX)), Emu(int((cy - 10) * PX)),
                                           Emu(int(w * PX)), Emu(int(20 * PX)))
    tf = tb.text_frame
    tf.word_wrap = False
    tf.margin_left = tf.margin_right = tf.margin_top = tf.margin_bottom = 0
    tf.vertical_anchor = MSO_ANCHOR.MIDDLE
    p = tf.paragraphs[0]
    p.alignment = PP_ALIGN.CENTER
    r = p.add_run()
    r.text = s
    r.font.size = Pt(size * 0.75)
    r.font.bold = True
    r.font.color.rgb = C(color)
    r.font.name = FONT
    _set_ea(r)
    return tb


def new_slide(bg):
    s = prs.slides.add_slide(prs.slide_layouts[6])
    rect(0, 0, 960, 540, fill=bg)
    return s


# ============================ 第 1 页 封面 ============================
new_slide(DARK)
rect(64, 72, 56, 4, fill=GOLD)
text(64, 104, "MET4332K · 互动游戏开发专题 · 自定义控制器", 13, GREY)
text(64, 198, "《科目二》", 44, LIGHT, bold=True)
text(64, 248, "自定义控制器 · 考场的可玩化", 26, GOLD)
rect(64, 288, 120, 2, fill=INK2)
text(64, 336, "科目二五个考点，在一张考场地图上跑通", 16, LIGHT)
text(64, 368, "入库从「靠近就算过」改成四条硬判定", 16, LIGHT)
text(64, 400, "两种手柄预设同一套代码，键号可现场重绑", 16, LIGHT)
rect(700, 404, 196, 2, fill=INK2)
rect(700, 428, 120, 2, fill=INK2)
rect(700, 452, 196, 2, fill=INK2)
text(896, 500, "2026 年 11 月", 13, GREY, anchor="right")

# ============================ 第 2 页 区域规划 ============================
new_slide(LIGHT)
text(64, 76, "把五个考点排进一张城市场景", 24, DARK, bold=True)
text(64, 106, "五个考点复用园区现有道路与模型，只规划位置和先后顺序", 13, GREY)

stages = [
    (134, RED,    "倒车入库",           "主路北段 · 新建库位"),
    (210, BLUE,   "侧方停车",           "主路南段 · 新建库位"),
    (286, GOLD,   "坡道定点停车和起步", "复用拱桥 · 坡度过陡"),
    (362, GREEN,  "直角转弯",           "东南路口 · 复用"),
    (438, PURPLE, "曲线行驶",           "西北波浪路 · 复用"),
]
for i, (y, col, name, sub) in enumerate(stages):
    rect(64, y, 366, 56, fill=WHITE, line=BORDER, lw=1, radius=6)
    circle(94, y + 28, 15, col)
    badge_num(94, y + 28, str(i + 1), 14)
    text(122, y + 23, name, 16, DARK, bold=True)
    text(122, y + 44, sub, 12, GREY)
    if i < len(stages) - 1:
        rect(93, y + 58, 2, 14, fill=DASHC)
        tri(90, y + 64, 8, 6, DASHC)

rect(470, 134, 426, 106, fill=WHITE, line=BORDER, lw=1, radius=6)
rect(470, 134, 4, 106, fill=GOLD)
text(492, 162, "顺序是硬约束", 15, DARK, bold=True)
text(492, 190, "倒车入库必须第一，曲线行驶必须最后。", 13, INK2)
text(492, 214, "坡道按需求挪到第三位，不是地理上的直线顺序。", 13, INK2)

rect(470, 254, 426, 106, fill=WHITE, line=BORDER, lw=1, radius=6)
rect(470, 254, 4, 106, fill=RED)
text(492, 282, "库位要贴着主路放", 15, DARK, bold=True)
text(492, 310, "引车道和库位都得落在路面范围内。", 13, INK2)
text(492, 334, "超出路宽，车就开在草地上了。", 13, INK2)

rect(470, 374, 426, 120, fill=WHITE, line=BORDER, lw=1, radius=6)
rect(470, 374, 4, 120, fill=BLUE)
text(492, 402, "坡道是这个场景里的变数", 15, DARK, bold=True)
text(492, 430, "园区里那座拱桥坡度 12–15 度，比真考场", 13, INK2)
text(492, 452, "的 6.8 度陡一倍。用它做坡道项目，难度", 13, INK2)
text(492, 474, "和手感都要重新标定 —— 这是个待定项。", 13, INK2)

# ============================ 第 3 页 库位判定 ============================
new_slide(LIGHT)
text(64, 76, "入库不再「靠近就算过」", 24, DARK, bold=True)
text(64, 106, "原判定只比距离 4.5 米；现在四条同时满足、并保持 0.6 秒，才算入位", 13, GREY)

for x in (64, 276, 488, 700):
    rect(x, 130, 196, 132, fill=WHITE, line=BORDER, lw=1, radius=6)

# 卡 1
rect(96, 152, 44, 24, fill=None, line=GREEN, lw=2)
rect(104, 160, 28, 8, fill=GREEN)
text(162, 170, "四角线内", 15, DARK, bold=True)
text(96, 204, "车身矩形四个角", 12, INK2)
text(96, 224, "都在库位矩形内", 12, INK2)
text(96, 248, "容差 0.05 m", 11, GREY)

# 卡 2
rect(308, 148, 46, 30, fill=None, line=DASHC, lw=1, dash=True)
rect(312, 152, 38, 9, fill=GREEN, radius=1)
rect(312, 165, 38, 9, fill=None, line=RED, lw=1.5, dash=True, radius=1)
text(374, 170, "车身摆正", 15, DARK, bold=True)
text(308, 204, "车身与库轴夹角", 12, INK2)
text(308, 224, "不超过 8 度", 12, INK2)
text(308, 248, "斜 10° 就判不过", 11, GREY)

# 卡 3
rect(520, 162, 44, 6, fill=RULE, radius=3)
rect(520, 162, 10, 6, fill=GREEN, radius=3)
text(586, 170, "已停稳", 15, DARK, bold=True)
text(520, 204, "速度不超过", 12, INK2)
text(520, 224, "0.42 m/s（约 1.5 km/h）", 12, INK2)
text(520, 248, "还要连续保持 0.6 秒", 11, GREY)

# 卡 4
text(732, 178, "R", 28, GOLD, bold=True)
text(760, 170, "挂过倒挡", 15, DARK, bold=True)
text(732, 204, "本项过程中", 12, INK2)
text(732, 224, "至少按过一次 R", 12, INK2)
text(732, 248, "挂过就锁定，退出也保留", 11, GREY)

text(64, 306, "实测边界", 15, DARK, bold=True)
rect(64, 320, 420, 30, fill=INK)
text(80, 340, "场景", 12, LIGHT)
text(248, 340, "结果", 12, LIGHT)
text(396, 340, "余量", 12, LIGHT)

rows = [
    (350, WHITE,   "车身斜 8 度",           "通过",   GREEN, "0.18 m"),
    (384, PAPER,   "车身斜 10 度",          "不通过", RED,   "0.11 m"),
    (418, WHITE,   "车身偏 1.5 m",          "不通过", RED,   "−1.02 m"),
    (452, PAPER,   "摆得完美，但没按过 R",  "不通过", RED,   "三条满足"),
]
for y, bg, a, b, bc, c in rows:
    rect(64, y, 420, 34, fill=bg)
    text(80, y + 22, a, 13, DARK)
    text(248, y + 22, b, 13, bc, bold=True)
    text(396, y + 22, c, 13, INK2)

rect(512, 306, 384, 180, fill=DARK, radius=6)
rect(512, 306, 4, 180, fill=GOLD)
text(540, 340, "最关键的一条", 15, GOLD, bold=True)
text(540, 374, "20 个用例全过。但真正说明判定", 13, LIGHT)
text(540, 396, "生效的，是表格最后一行：车摆得", 13, LIGHT)
text(540, 418, "完美，没按过倒挡，四条只满足", 13, LIGHT)
text(540, 440, "三条，照样判不过。", 13, LIGHT)
text(540, 470, "倒车入库与侧方停车共用同一套判定", 11, GREY)

# ============================ 第 4 页 手柄对照 ============================
new_slide(LIGHT)
text(64, 76, "一套代码，两种手柄", 24, DARK, bold=True)
text(64, 106, "数字键号不可能相同，能对齐的是「颜色 → 功能」这一层", 13, GREY)

rect(64, 150, 832, 52, fill=INK)
text(96, 183, "功能", 15, LIGHT, bold=True)
text(356, 183, "外接四键板", 15, LIGHT, bold=True)
text(648, 183, "Xbox 手柄", 15, LIGHT, bold=True)

pads = [
    (202, WHITE, "1 前进挡", "键 3", "A", GREEN),
    (268, PAPER, "R 倒挡",   "键 9", "B", RED),
    (334, WHITE, "手刹",     "键 6", "Y", GOLD),
    (400, PAPER, "切视角",   "键 0", "X", BLUE),
]
for y, bg, func, key, letter, col in pads:
    rect(64, y, 832, 66, fill=bg)
    text(96, y + 40, func, 17, DARK)
    text(356, y + 40, key, 17, INK2, bold=True)
    rect(640, y + 28, 18, 18, fill=col, radius=3)
    text(670, y + 43, letter, 17, col, bold=True)

# ============================ 第 5 页 手柄适配 ============================
new_slide(LIGHT)
text(64, 76, "手柄适配：把模拟量翻译成驾驶", 24, DARK, bold=True)
text(64, 106, "一根摇杆两个轴，要同时扛住方向盘和油门刹车 —— 这中间有三道坎", 13, GREY)

gates = [
    (64,  GOLD,  "中位漂移",
     ["PS2 摇杆的中位天生偏 10%，", "硬写 512 的话，手不碰也会", "一直往一边跑。"],
     "上电采样 2 秒取均值，写进 EEPROM"),
    (348, BLUE,  "斜推比正推小",
     ["摇杆是个圆，斜着推对角，", "轴读数是 0.7 而不是 1。", "死区还会吞掉小角度。"],
     "径向归一化 + 死区外重映射到 0–1"),
    (632, GREEN, "抖动与误触",
     ["8 位 ADC 读数会跳，机械键", "按下也会弹跳几毫秒。", "直接读会一路火花。"],
     "八点滑动平均 + 20 ms 按键去抖"),
]
for i, (x, col, name, body, fix) in enumerate(gates):
    rect(x, 136, 264, 178, fill=WHITE, line=BORDER, lw=1, radius=6)
    rect(x, 136, 4, 178, fill=col)
    circle(x + 32, 166, 14, col)
    badge_num(x + 32, 166, str(i + 1), 13)
    text(x + 58, 172, name, 15, DARK, bold=True)
    for j, line in enumerate(body):
        text(x + 24, 204 + j * 22, line, 12, INK2)
    rect(x + 24, 266, 216, 34, fill=PAPER, radius=4)
    text(x + 36, 288, fix, 11, BLUE)

text(64, 352, "每个物理量都映射成一个游戏内变量，不是一个布尔事件", 15, DARK, bold=True)
rect(64, 366, 560, 32, fill=INK)
text(84, 388, "物理输入", 12, LIGHT)
text(216, 388, "游戏内变量", 12, LIGHT)
text(376, 388, "范围 / 状态", 12, LIGHT)

mrows = [
    (398, WHITE, "摇杆 X 轴", "转向角", "−35° ~ +35°"),
    (428, PAPER, "摇杆 Y 轴", "油门 / 刹车", "0 ~ 1（同一根轴两头用）"),
    (458, WHITE, "四颗按键", "挡位 / 手刹 / 视角", "R / N / 1 · 锁止 · 两档"),
]
for y, bg, a, b, c in mrows:
    rect(64, y, 560, 30, fill=bg)
    text(84, y + 20, a, 12, DARK)
    text(216, y + 20, b, 12, INK2)
    text(376, y + 20, c, 12, INK2)

rect(648, 366, 248, 126, fill=DARK, radius=6)
text(674, 396, "为什么用「变量」不用「事件」", 14, GOLD, bold=True)
text(674, 424, "事件只知道「按了」，不知道", 12, LIGHT)
text(674, 446, "「按到多深、保持了多久」。", 12, LIGHT)
text(674, 470, "而科目二要的正是那个深度。", 12, LIGHT)

# ============================ 第 6 页 场景·操作·语音 ============================
new_slide(LIGHT)
text(64, 76, "场景、操作与语音：支撑整场考试的三层", 24, DARK, bold=True)
text(64, 106, "从一座园区，到一辆开得动的教练车，再到每一句提示", 13, GREY)

columns = [
    (64, BLUE, "场景",
     ["拼出一座城市场景", "道路 / 路口 / 拱桥", "建筑 / 树木 / 路牌", "锥桶与停放的车辆"],
     "低多边形",
     ["水泥灰地面、白线、", "黄黑反光锥 —— 和真实", "教练场同一个调子"]),
    (348, GREEN, "操作",
     ["运动学自行车模型", "不依赖 WheelCollider", "油门 / 刹车 / 手刹", "三挡：R / N / 1"],
     "为什么不用 WheelCollider",
     ["它靠物理模拟，低速下会", "抖、会打滑。而科目二只有", "20 km/h，必须跟手"]),
    (632, PURPLE, "语音",
     ["18 条语音引导", "教学六步 + 五项 + 完成", "10 种车辆音效", "底部同步字幕"],
     "运行期自建音频总线",
     ["不往场景里挂组件，", "场景文件零改动，多人", "协作时不会互相覆盖"]),
]
for x, col, name, bullets, note_title, notes in columns:
    rect(x, 146, 264, 330, fill=WHITE, line=BORDER, lw=1, radius=6)
    rect(x, 146, 264, 4, fill=col)
    text(x + 24, 186, name, 17, DARK, bold=True)
    rect(x + 24, 200, 216, 1, fill=RULE)
    for j, b in enumerate(bullets):
        circle(x + 32, 230 + j * 32, 3, col)
        text(x + 46, 235 + j * 32, b, 13, INK2)
    rect(x + 24, 362, 216, 88, fill=PAPER, radius=4)
    text(x + 36, 386, note_title, 12, col, bold=True)
    for j, n in enumerate(notes):
        text(x + 36, 408 + j * 20, n, 12, INK2)

# ============================ 第 7 页 收束 ============================
new_slide(DARK)
rect(64, 72, 56, 4, fill=GOLD)
text(64, 126, "汇报到这里", 24, LIGHT, bold=True)

cols = [
    (64,  GREEN, "做完了",
     ["五个考点在同一场景跑通", "两项入库改成硬判定", "手柄适配：三道坎 + 映射表", "坡道从穿模到能真的爬"]),
    (354, BLUE,  "验过了",
     ["20 个库位判定用例", "Play 模式两项自动自检", "编译零错误零警告", "音频资源 18 声全通过"]),
    (644, GOLD,  "还没定",
     ["车头是否需要朝外", "库宽 2.62 m 是否放宽", "坡道 12–15 度偏陡", "压线是否要判罚"]),
]
for x, col, head, items in cols:
    text(x, 186, head, 15, col, bold=True)
    rect(x, 198, 250, 2, fill=INK2)
    for j, it in enumerate(items):
        rect(x, 218 + j * 38, 3, 14, fill=col)
        text(x + 14, 230 + j * 38, it, 13, LIGHT)

rect(64, 410, 832, 1, fill=INK2)
text(896, 500, "谢谢", 13, GREY, anchor="right")

out = r"C:\Users\xiaoming\Downloads\KeMuEr\科目二项目汇报.pptx"
prs.save(out)
print("saved:", out)
print("slides:", len(prs.slides))
print("size:", os.path.getsize(out), "bytes")
