# -*- coding: utf-8 -*-
"""重建补充版 PPT：删复位键内容 + 8 页内嵌核心代码面板 + 修正旧数字。"""
import os
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.oxml.ns import qn
from pptx.oxml import parse_xml
from lxml import etree

SRC = r"C:\Users\xiaoming\xwechat_files\wxid_6484694846611_af0c\msg\file\2026-11\科目二PPT_补充版.pptx"
DST = r"C:\Users\xiaoming\Downloads\KeMuEr\科目二PPT_补充版_修订v2.pptx"

BG, WHITE, ALT = "F2F3F5", "FFFFFF", "F7F8FA"
DARK, DARK2 = "1A1D21", "2B3036"
TXT, BODY, MUTED = "1A1D21", "3A4046", "8A9199"
BLUE, RED, GREEN, GOLD, PURPLE = "5B9BD5", "E05C4A", "4CAF6E", "E8B33C", "9B6BD6"
CODE_FG = "E9EDF1"
FONT = "微软雅黑"
MONO = "Consolas"


def _set_font(run, size, color, bold=False, latin=FONT, ea=FONT):
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.color.rgb = RGBColor.from_string(color)
    run.font.name = latin
    rPr = run._r.get_or_add_rPr()
    for tag in ("a:ea", "a:cs"):
        el = rPr.find(qn(tag))
        if el is None:
            el = etree.SubElement(rPr, qn(tag))
        el.set("typeface", ea)


def add_rect(slide, x, y, w, h, fill, radius=0.06, line=None, shape=MSO_SHAPE.ROUNDED_RECTANGLE):
    sh = slide.shapes.add_shape(shape, Inches(x), Inches(y), Inches(w), Inches(h))
    try:
        if shape == MSO_SHAPE.ROUNDED_RECTANGLE:
            sh.adjustments[0] = radius
    except Exception:
        pass
    sh.fill.solid()
    sh.fill.fore_color.rgb = RGBColor.from_string(fill)
    if line:
        sh.line.color.rgb = RGBColor.from_string(line)
        sh.line.width = Pt(0.75)
    else:
        sh.line.fill.background()
    try:
        sh.shadow.inherit = False
    except Exception:
        pass
    return sh


def add_text(slide, x, y, w, h, text, size, color, bold=False,
             align=PP_ALIGN.LEFT, anchor=MSO_ANCHOR.TOP, latin=FONT, ea=FONT, spacing=None):
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.margin_left = 0
    tf.margin_right = 0
    tf.margin_top = 0
    tf.margin_bottom = 0
    tf.vertical_anchor = anchor
    for i, ln in enumerate(str(text).split("\n")):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.alignment = align
        p.space_before = Pt(0)
        p.space_after = Pt(0)
        if spacing:
            p.line_spacing = spacing
        r = p.add_run()
        r.text = ln
        _set_font(r, size, color, bold, latin, ea)
    return tb


def add_code(slide, x, y, w, h, caption, lines, size=7.2, panel=DARK, fg=CODE_FG, file=None):
    add_rect(slide, x, y, w, h, panel, radius=0.05)
    # 左侧强调条
    add_rect(slide, x, y, 0.045, h, GOLD, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
    # 标题行：左说明，右文件名（像编辑器的标签）
    cw = w - 0.34
    if file:
        fw = min(2.30, 0.098 * len(file) + 0.30)
        add_text(slide, x + 0.20, y + 0.09, cw - fw - 0.12, 0.20, caption, 7.8, GOLD, bold=True)
        add_text(slide, x + w - 0.18 - fw, y + 0.09, fw, 0.20, file, 7.0,
                 "B8C0CC", align=PP_ALIGN.RIGHT, latin=MONO, ea=FONT)
    else:
        add_text(slide, x + 0.20, y + 0.09, cw, 0.20, caption, 7.8, GOLD, bold=True)
    tb = slide.shapes.add_textbox(Inches(x + 0.22), Inches(y + 0.33), Inches(w - 0.38), Inches(h - 0.42))
    tf = tb.text_frame
    tf.word_wrap = False
    tf.margin_left = 0
    tf.margin_right = 0
    tf.margin_top = 0
    tf.margin_bottom = 0
    for i, ln in enumerate(lines):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.space_before = Pt(0)
        p.space_after = Pt(0)
        p.line_spacing = 1.0
        r = p.add_run()
        r.text = ln
        _set_font(r, size, fg, False, MONO, FONT)


def add_bg(slide, color=BG):
    add_rect(slide, 0, 0, 10.0, 5.625, color, radius=0.0, shape=MSO_SHAPE.RECTANGLE)


def clear_slide(slide):
    tree = slide.shapes._spTree
    for sp in list(slide.shapes):
        tree.remove(sp._element)


def head(slide, title, sub):
    add_text(slide, 0.667, 0.50, 8.7, 0.42, title, 18, TXT, bold=True)
    add_text(slide, 0.667, 0.93, 8.7, 0.24, sub, 9.75, MUTED, spacing=1.15)


prs = Presentation(SRC)
S = list(prs.slides)


# ============ 第 2 页：区域规划 ============
s = S[1]
clear_slide(s)
add_bg(s)
head(s, "把五个考点排进一张城市场景",
     "五个考点复用园区现有道路与模型，只规划位置和先后顺序")

zones = [
    ("1", "倒车入库", "主路北段 · 新建库位", RED),
    ("2", "侧方停车", "主路南段 · 新建库位", BLUE),
    ("3", "坡道定点停车和起步", "复用拱桥 · 坡度过陡", GOLD),
    ("4", "直角转弯", "东南路口 · 复用", GREEN),
    ("5", "曲线行驶", "西北波浪路 · 复用", PURPLE),
]
for i, (num, name, note, col) in enumerate(zones):
    y = 1.30 + i * 0.60
    add_rect(s, 0.667, y, 3.60, 0.52, WHITE, radius=0.10)
    add_rect(s, 0.80, y + 0.14, 0.24, 0.24, col, radius=0.5, shape=MSO_SHAPE.OVAL)
    add_text(s, 0.80, y + 0.155, 0.24, 0.22, num, 9.5, WHITE, bold=True, align=PP_ALIGN.CENTER)
    add_text(s, 1.14, y + 0.05, 2.95, 0.24, name, 10.5, TXT, bold=True)
    add_text(s, 1.14, y + 0.29, 3.05, 0.18, note, 7.5, MUTED)

right_cards = [
    ("顺序是硬约束",
     "倒库必须第一、曲线必须最后，坡道按需求挪到第三位。\n"
     "这不是地理上的直线顺序，是考试流程本身规定的顺序。",
     GOLD),
    ("库位要贴着主路放",
     "引车道和库位都得落在路面范围内。\n"
     "超出路宽，车就开在草地上了 —— 场地感立刻崩掉。",
     RED),
    ("坡道是这个场景里的变数",
     "园区那座拱桥坡度 12–15°，真考场只有 6.8°，陡了一倍。\n"
     "拿它做坡道项目，难度与手感都要重新标定。",
     BLUE),
]
for i, (t, b, col) in enumerate(right_cards):
    y = 1.30 + i * 1.42
    add_rect(s, 4.52, y, 4.81, 1.28, WHITE, radius=0.06)
    add_rect(s, 4.52, y, 0.04, 1.28, col, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
    add_text(s, 4.76, y + 0.15, 4.40, 0.22, t, 10.5, TXT, bold=True)
    add_text(s, 4.76, y + 0.46, 4.36, 0.72, b, 8.0, BODY, spacing=1.3)


# ============ 第 4 页：库位判定 ============
s = S[3]
clear_slide(s)
add_bg(s)
head(s, "入库不再「靠近就算过」",
     "原判定只比距离 4.5 米；现在四条同时满足、并保持 0.6 秒，才算入位")

rules = [
    ("四角线内", ["车身矩形四个角", "都在库位矩形内"], "容差 0.05 m", GREEN),
    ("车身摆正", ["车身与库轴夹角", "不超过 8 度"], "斜 10° 就判不过", GREEN),
    ("已停稳", ["速度不超过", "0.42 m/s（约 1.5 km/h）"], "还要连续保持 0.6 秒", GREEN),
    ("挂过倒挡", ["本项过程中", "至少按过一次 R"], "挂过就锁定，退出也保留", GOLD),
]
for i, (t, body, note, col) in enumerate(rules):
    x = 0.667 + i * 2.19
    add_rect(s, x, 1.28, 2.06, 1.32, WHITE, radius=0.08)
    add_rect(s, x, 1.28, 2.06, 0.05, col, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
    add_text(s, x + 0.15, 1.44, 1.80, 0.22, t, 10.5, TXT, bold=True)
    add_text(s, x + 0.15, 1.71, 1.82, 0.18, body[0], 7.5, BODY)
    add_text(s, x + 0.15, 1.91, 1.82, 0.18, body[1], 7.5, BODY)
    add_text(s, x + 0.15, 2.20, 1.88, 0.18, note, 7.0, MUTED)
add_text(s, 7.237 + 1.62, 1.44, 0.35, 0.26, "R", 14, GOLD, bold=True)

# 实测边界表
add_rect(s, 0.667, 2.78, 3.60, 0.30, DARK2, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
add_text(s, 0.83, 2.83, 1.0, 0.20, "场景", 8.5, CODE_FG, bold=True)
add_text(s, 2.55, 2.83, 0.8, 0.20, "结果", 8.5, CODE_FG, bold=True)
add_text(s, 3.25, 2.83, 0.9, 0.20, "余量", 8.5, CODE_FG, bold=True)
rows = [
    ("车身斜 8 度", "通过", GREEN, "0.18 m"),
    ("车身斜 10 度", "不通过", RED, "0.11 m"),
    ("车身偏 1.5 m", "不通过", RED, "−1.02 m"),
    ("摆得完美，但没按过 R", "不通过", RED, "三条满足"),
]
for i, (a, b, bc, c) in enumerate(rows):
    y = 3.08 + i * 0.33
    add_rect(s, 0.667, y, 3.60, 0.33, WHITE if i % 2 == 0 else ALT, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
    add_text(s, 0.83, y + 0.07, 1.62, 0.20, a, 8.0, TXT)
    add_text(s, 2.55, y + 0.07, 0.70, 0.20, b, 8.0, bc, bold=True)
    add_text(s, 3.25, y + 0.07, 0.92, 0.20, c, 8.0, BODY)

add_text(s, 0.667, 4.50, 3.60, 0.72,
         "20 个用例全过。最后一行最关键：车摆得完美、没按过 R，四条只满足三条，照样判不过。",
         7.5, MUTED, spacing=1.2)

add_code(s, 4.52, 2.78, 4.81, 2.42,
         "把车身投影进库位坐标系，四个角逐一算余量",
         [
             "// 纯函数，HUD 每帧调也不改状态",
             "for sx in {-1,+1}: for sz in {-1,+1}:",
             "  outer = 车心 + carYaw*(sx*半宽, 0, sz*半长)",
             "  local = 库逆旋转 * (outer - 库心)",
             "  mx = 半宽 - |local.x|   // 到左右库边余量",
             "  mz = 半长 - |local.z|   // 到前后库边余量",
             "  if (mx < -0.05 || mz < -0.05) → 四角越界",
             "",
             "angle = 夹角折到 0..90      → aligned   = angle<=8°",
             "speed = SpeedKmh / 3.6      → stopped   = speed<=0.42",
             "reverseSeen 挂一次就锁定    → reversed  = true",
             "AllOk = 四条全中 → 再保持 0.6 秒才放行",
         ], file="Km2BayJudge.cs")


# ============ 第 5 页：手柄对照 ============
s = S[4]
clear_slide(s)
add_bg(s)
head(s, "一套代码，两种手柄",
     "数字键号不可能相同，能对齐的是「颜色 → 功能」这一层")

add_rect(s, 0.667, 1.30, 5.05, 0.42, DARK2, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
add_text(s, 0.92, 1.40, 1.4, 0.24, "功能", 10.5, CODE_FG, bold=True)
add_text(s, 2.55, 1.40, 1.5, 0.24, "外接四键板", 10.5, CODE_FG, bold=True)
add_text(s, 4.35, 1.40, 1.3, 0.24, "Xbox 手柄", 10.5, CODE_FG, bold=True)

pads = [
    ("1 前进挡", "键 3", "A", GREEN),
    ("R 倒挡", "键 9", "B", RED),
    ("手刹", "键 6", "Y", GOLD),
    ("切视角", "键 0", "L3", BLUE),
]
for i, (name, key, btn, col) in enumerate(pads):
    y = 1.72 + i * 0.62
    add_rect(s, 0.667, y, 5.05, 0.62, WHITE if i % 2 == 0 else ALT, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
    add_text(s, 0.92, y + 0.16, 1.55, 0.30, name, 11.25, TXT, bold=True)
    add_text(s, 2.55, y + 0.16, 1.0, 0.30, key, 11.25, BODY)
    add_rect(s, 4.32, y + 0.21, 0.20, 0.20, col, radius=0.5, shape=MSO_SHAPE.OVAL)
    add_text(s, 4.62, y + 0.16, 0.60, 0.30, btn, 11.25, col, bold=True)

add_text(s, 0.667, 4.36, 5.05, 0.66,
         "键号只活在一份预设里 —— 换手柄改的是预设，不是任何判定逻辑。\n"
         "长按切视角键 1.5 秒（或 F1）可现场重绑，扫完直接生效。",
         7.8, MUTED, spacing=1.4)

add_code(s, 5.90, 1.30, 3.42, 2.92,
         "键号收敛成一份预设，换手柄只改这一处",
         [
             "// 认颜色，不认键号",
             "// 绿=前进 红=倒挡 黄=手刹 蓝=视角",
             "",
             "[Serializable]",
             "public class ProfileData {",
             "  public int buttonReverse = 9;",
             "  public int buttonDrive = 3;",
             "  public int buttonHandbrake = 6;",
             "  public int buttonCamera = 0;",
             "}",
             "",
             "// 一次性写进 CarInput",
             "void Apply(CarInput input) {",
             "  input.buttonReverse =",
             "    data.buttonReverse;",
             "  input.buttonDrive = data.buttonDrive;",
             "  input.buttonHandbrake =",
             "    data.buttonHandbrake;",
             "  input.buttonCamera = data.buttonCamera;",
             "}",
             "",
             "// HUD / 扫描 / 判定都读这一份",
         ], size=6.7, file="ControlProfile.cs")


# ============ 第 9 页：手柄适配 ============
s = S[8]
clear_slide(s)
add_bg(s)
head(s, "手柄适配：把模拟量翻译成驾驶",
     "一根摇杆两个轴，要同时扛住方向盘和油门刹车 —— 这中间有三道坎")

hards = [
    ("1", GOLD, "中位漂移",
     ["PS2 摇杆的中位天生偏 10%，", "硬写 512 的话，手不碰也会", "一直往一边跑。"],
     "上电采样 2 秒取均值当中位", 0.667),
    ("2", BLUE, "斜推比正推小",
     ["摇杆是个圆，斜着推对角，", "轴读数是 0.7 而不是 1。", "死区还会吞掉小角度。"],
     "按可行行程归一化 + 死区外重映射", 3.625),
    ("3", GREEN, "抖动与误触",
     ["8 位 ADC 读数会跳，机械键", "按下也会弹跳几毫秒。", "直接读会一路火花。"],
     "死区 8% 掐掉中位抖动，档位只认边沿", 6.583),
]
for num, col, t, lines, sol, x in hards:
    add_rect(s, x, 1.28, 2.75, 1.80, WHITE, radius=0.08)
    add_rect(s, x + 0.19, 1.45, 0.28, 0.28, col, radius=0.5, shape=MSO_SHAPE.OVAL)
    add_text(s, x + 0.19, 1.47, 0.28, 0.26, num, 9.5, WHITE, bold=True, align=PP_ALIGN.CENTER)
    add_text(s, x + 0.60, 1.46, 2.05, 0.24, t, 10.5, TXT, bold=True)
    for j, ln in enumerate(lines):
        add_text(s, x + 0.25, 1.83 + j * 0.21, 2.35, 0.20, ln, 7.5, BODY)
    add_rect(s, x + 0.25, 2.50, 2.25, 0.42, ALT, radius=0.10)
    add_text(s, x + 0.33, 2.52, 2.10, 0.38, sol, 7.2, BLUE, spacing=1.1,
             anchor=MSO_ANCHOR.MIDDLE)

add_text(s, 0.667, 3.20, 4.35, 0.22,
         "每个物理量都映射成一个游戏内变量，而不是一个布尔事件", 8.5, TXT, bold=True)
add_rect(s, 0.667, 3.46, 4.35, 0.30, DARK2, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
add_text(s, 0.80, 3.51, 1.1, 0.20, "物理输入", 8.0, CODE_FG, bold=True)
add_text(s, 1.85, 3.51, 1.2, 0.20, "游戏内变量", 8.0, CODE_FG, bold=True)
add_text(s, 3.02, 3.51, 1.5, 0.20, "范围 / 状态", 8.0, CODE_FG, bold=True)
maps = [
    ("摇杆 X 轴", "转向角", "−35° ~ +35°"),
    ("摇杆 Y 轴", "油门 / 刹车", "0 ~ 1（同一根轴两头用）"),
    ("四颗按键", "挡位 / 手刹 / 视角", "R / N / 1 · 锁止 · 两档"),
]
for i, (a, b, c) in enumerate(maps):
    y = 3.76 + i * 0.34
    add_rect(s, 0.667, y, 4.35, 0.34, WHITE if i % 2 == 0 else ALT, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
    add_text(s, 0.80, y + 0.07, 1.0, 0.20, a, 8.0, TXT)
    add_text(s, 1.85, y + 0.07, 1.15, 0.20, b, 8.0, BODY)
    add_text(s, 3.02, y + 0.07, 1.90, 0.20, c, 8.0, BODY)

add_code(s, 5.20, 3.20, 4.13, 2.00,
         "中位校准 → 归一化 → 死区，三段把摇杆变成可用的方向盘",
         [
             "// 1) 静止取均值当 0",
             "_centerX = Σraw / 帧数;   // 2 秒窗口",
             "",
             "// 2) 减中位 + 按可行行程归一化",
             "float v = raw - center;",
             "float range = v >= 0 ? 1-center : center;",
             "v = Clamp(v / range, -1, 1);",
             "",
             "// 3) 死区外重映射回 0..1",
             "float a = Abs(v);",
             "if (a <= 0.08f) return 0f;",
             "return Sign(v) * InverseLerp(0.08f,1f,a);",
         ], size=6.9, file="CarInput.cs")


# ============ 第 11 页：一局流程 ============
s = S[10]
clear_slide(s)
add_bg(s)
head(s, "一局跑通的顺序：教学 → 五项 → 结算",
     "教学和考试在同一张地图上连着跑；跑完不跳回标题页，停在一张成绩单上")

steps = [
    ("01", RED, "按键教学 · 6 步",
     "挂挡 / 手刹 / 油门 / 方向 / 切视角 / 倒挡，每一步都得真按出来"),
    ("02", BLUE, "五项科目二",
     "倒库 → 侧方 → 坡道 → 直角 → 曲线，按顺序推进，每项停稳才放行"),
    ("03", GREEN, "结算成绩单",
     "用时、碰倒锥桶，两行数字摊开，全屏压暗只留这张卡"),
    ("04", GOLD, "教学自动接考",
     "第 6 步一完成就 TP 到考试起点，不重载场景、不等语音播完"),
]
for i, (num, col, t, body) in enumerate(steps):
    x = 0.667 + i * 2.19
    add_rect(s, x, 1.28, 2.06, 1.32, WHITE, radius=0.08)
    add_rect(s, x, 1.28, 2.06, 0.05, col, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
    add_text(s, x + 0.15, 1.42, 0.6, 0.20, num, 8.5, col, bold=True)
    add_text(s, x + 0.15, 1.63, 1.86, 0.22, t, 10.0, TXT, bold=True)
    add_text(s, x + 0.15, 1.90, 1.84, 0.64, body, 7.2, BODY, spacing=1.18)

add_rect(s, 0.667, 2.80, 4.30, 2.40, WHITE, radius=0.06)
add_text(s, 0.92, 2.96, 3.80, 0.24, "为什么教学和考试连着跑", 9.75, BLUE, bold=True)
why = [
    "同一张地图、同一辆车：教学与考试共用一套物理与判定",
    "不重载场景：省一次加载，也省一次黑屏",
    "控制权立刻交回玩家：不用等语音播完",
]
for j, line in enumerate(why):
    yy = 3.34 + j * 0.36
    add_rect(s, 0.94, yy + 0.055, 0.05, 0.12, BLUE, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
    add_text(s, 1.08, yy, 3.66, 0.28, line, 8.2, BODY, spacing=1.15)
add_rect(s, 0.92, 4.46, 3.80, 0.008, "D8DDE3", radius=0.0, shape=MSO_SHAPE.RECTANGLE)
add_text(s, 0.92, 4.60, 3.82, 0.50,
         "所以第 6 步一完成，车就被放到考试起点，接着跑第一项。",
         7.8, MUTED, spacing=1.3)

add_code(s, 5.15, 2.80, 4.15, 2.40,
         "教学一完成抛事件，考试接住后把车放到起点",
         [
             "// TutorialDirector：第 6 步完成即抛事件",
             "public static event Action Completed;",
             "",
             "// Km2RouteDirector 接住",
             "void OnTutorialCompleted() {",
             "  if (!teleportOnTutorialComplete)",
             "    return;",
             "  if (examStart == null) return;",
             "  BeginExam();   // TP 到起点 + 重置全部状态",
             "}",
             "",
             "// BeginExam 内部",
             "_stage = 0;  _point = 0;  _holdTimer = 0;",
             "ExamActive = true;  RestoreDriving();",
         ], size=6.9, file="Km2RouteDirector.cs")


# ============ 第 12 页：成绩单 ============
s = S[11]
clear_slide(s)
add_bg(s)
head(s, "结束不是黑屏：一张成绩单收尾",
     "跑完最后一项就冻结车辆，把这一圈的数字摊开给玩家看")

add_rect(s, 0.667, 1.28, 3.95, 2.62, DARK, radius=0.06)
add_rect(s, 1.00, 1.52, 3.28, 2.14, WHITE, radius=0.04)
add_text(s, 1.22, 1.68, 2.90, 0.24, "科目二完成 · 跑完一圈", 10.5, TXT, bold=True)
add_text(s, 1.22, 2.04, 1.30, 0.22, "用时", 8.5, MUTED)
add_text(s, 2.55, 2.03, 1.50, 0.24, "1:42.6", 9.5, TXT, align=PP_ALIGN.RIGHT)
add_text(s, 1.22, 2.34, 1.30, 0.22, "碰倒锥桶", 8.5, MUTED)
add_text(s, 2.55, 2.33, 1.50, 0.24, "2 个", 9.5, TXT, align=PP_ALIGN.RIGHT)
add_rect(s, 1.22, 2.66, 2.85, 0.01, "D8DDE3", radius=0.0, shape=MSO_SHAPE.RECTANGLE)
add_text(s, 1.22, 2.82, 2.85, 0.20, "本关到此结束", 7.5, MUTED)
add_text(s, 1.22, 3.18, 2.90, 0.34, "没有按键能重开这一局", 8.0, MUTED)

add_text(s, 0.667, 4.06, 3.95, 0.80,
         "结算页：全屏压暗 + 居中卡片，只留用时与锥桶两行数字，不再给别的选择。",
         7.5, MUTED, spacing=1.25)

add_code(s, 4.85, 1.28, 4.48, 1.95,
         "摘掉输入源就等于踩死刹车 —— 车不动，镜头照常",
         [
             "void Update() {",
             "  if (_driving == null) return;  // 车彻底不动",
             "  UpdateSteering(dt);",
             "  UpdateSpeed(dt);",
             "  UpdatePose(dt);",
             "}",
             "",
             "// 结算时 SetDrivingInput(null)",
             "// 车停住，镜头与 HUD 照常工作",
         ], size=6.9, file="CarController.cs")

add_rect(s, 4.85, 3.40, 4.48, 1.26, WHITE, radius=0.06)
add_text(s, 5.08, 3.55, 4.00, 0.22, "数字不新开一套统计", 9.75, TXT, bold=True)
add_text(s, 5.08, 3.84, 4.02, 0.72,
         "锥桶来自 ConeKnock.Knocked 事件；用时就是 BeginExam 与 Finish 两个时间戳相减，"
         "不另存计数器。",
         7.5, BODY, spacing=1.2)


# ============ 第 13 页：自检 ============
s = S[12]
clear_slide(s)
add_bg(s)
head(s, "怎么保证它不坏：两套 Play 模式自检",
     "真进 Play 跑一遍，出错就返回失败码 —— 不靠人眼盯")

checks = [
    ("音频自检 · AudioSmokeTest",
     "27 个音频资源（17 条语音 + 10 种音效）逐个 Resources.Load，查是否非静音、时长是否够；"
     "进 Play 再确认总线已建、语音在播、车辆音效挂上，播放期错误 0 条才算 PASS。", BLUE, 1.28),
    ("流程自检 · FlowSmokeTest",
     "开考 → 强制结算，逐项断言：车能不能开、冻结有没有生效、用时与锥桶计数是否落账。"
     "两项都真进 Play，不在编辑器里假装通过；失败就返回非 0 退出码，CI 也能直接判。",
     GREEN, 2.72),
]
for t, body, col, y in checks:
    add_rect(s, 0.667, y, 4.30, 1.28, WHITE, radius=0.06)
    add_rect(s, 0.667, y, 0.04, 1.28, col, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
    add_text(s, 0.92, y + 0.15, 3.85, 0.22, t, 9.75, TXT, bold=True)
    add_text(s, 0.92, y + 0.45, 3.86, 0.75, body, 7.2, BODY, spacing=1.25)

add_rect(s, 0.667, 4.16, 4.30, 0.80, ALT, radius=0.05)
add_text(s, 0.90, 4.26, 3.90, 0.62,
         "另附两份文档：音频系统说明.md（key 表 · 触发点）\n场景流程说明.md（流程 · 结束状态 · 自检命令）",
         7.2, BODY, spacing=1.2)

add_code(s, 5.15, 1.28, 4.15, 2.10,
         "状态放进 SessionState，域重载后还能接着跑",
         [
             "// 域重载会清空静态字段",
             "SessionState.SetString(",
             "  \"FlowSmoke.Phase\", \"Running\");",
             "",
             "// 重进 Play 后把 update 重新挂回",
             "[InitializeOnLoadMethod]",
             "static void Boot() {",
             "  EditorApplication.update += Tick;",
             "}",
             "",
             "// 看门狗：3 秒帧号不动判挂起",
         ], size=6.9, file="FlowSmokeTest.cs")

add_rect(s, 5.15, 3.52, 4.15, 1.44, DARK, radius=0.06)
add_text(s, 5.38, 3.66, 3.70, 0.22, "踩过的坑：域重载会把自检清空", 9.75, GOLD, bold=True)
add_text(s, 5.38, 3.96, 3.72, 0.92,
         "进 Play 触发一次域重载，监视脚本的静态字段当场清空、挂在 update 上的委托也断了，"
         "自检就卡死在一句日志上。改成 SessionState + InitializeOnLoadMethod + 看门狗才稳定。",
         7.2, CODE_FG, spacing=1.25)


# ============ 第 15 页：收束 ============
s = S[14]
clear_slide(s)
add_bg(s, DARK)
add_rect(s, 0.667, 0.75, 0.583, 0.042, GOLD, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
add_text(s, 0.667, 0.95, 5.0, 0.42, "汇报到这里", 18, "F2F3F5", bold=True)

cols = [
    ("做完了", GREEN, 0.667, [
        "五个考点在同一场景跑通",
        "两项入库改成硬判定",
        "手柄适配：三道坎 + 映射表",
        "坡道从穿模到能真的爬",
    ]),
    ("验过了", BLUE, 3.688, [
        "20 个库位判定用例",
        "Play 模式两项自动自检",
        "编译零错误零警告",
        "音频资源 27 个全通过",
    ]),
    ("还没定", GOLD, 6.708, [
        "车头是否需要朝外",
        "库宽 2.62 m 是否放宽",
        "坡道 12–15 度偏陡",
        "压线是否要判罚",
    ]),
]
for name, col, x, items in cols:
    add_text(s, x, 1.52, 2.60, 0.24, name, 11.25, col, bold=True)
    add_rect(s, x, 1.82, 2.60, 0.010, "3A4046", radius=0.0, shape=MSO_SHAPE.RECTANGLE)
    for j, it in enumerate(items):
        y = 1.98 + j * 0.38
        add_rect(s, x, y + 0.06, 0.028, 0.14, col, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
        add_text(s, x + 0.14, y, 2.42, 0.22, it, 9.5, "F2F3F5")

add_code(s, 0.667, 3.72, 8.70, 1.14,
         "判罚档位也是数据：改一个字段就换了考核方式",
         [
             "stages[0] 倒车入库  bayPointIndex = 2   // 四角 / 摆正 / 停稳 / 倒挡",
             "stages[1] 侧方停车  bayPointIndex = 2   // 同一套判定，共用一份代码",
             "stages[2] 坡道      bayPointIndex = -1  // 只判到点，不判库位",
             "stages[3] 直角转弯  bayPointIndex = -1",
             "stages[4] 曲线行驶  bayPointIndex = -1",
         ], size=7.0, panel=DARK2, file="Km2RouteDirector.cs")

add_text(s, 8.85, 5.05, 0.60, 0.22, "谢谢", 9.75, MUTED)


# ============ 第 6 页：删复位行（外科手术） ============
s = S[5]
kill = []
for sh in s.shapes:
    try:
        top = sh.top / 914400.0
        hh = sh.height / 914400.0
    except Exception:
        continue
    txt = sh.text_frame.text.strip() if sh.has_text_frame else ""
    if abs(top - 3.480) < 0.012 and abs(hh - 0.380) < 0.012:
        kill.append(sh)
    elif abs(top - 3.580) < 0.012 and txt in ("复位", "不占键", "X", "退格"):
        kill.append(sh)
for sh in kill:
    sh._element.getparent().remove(sh._element)
print("slide6 removed:", len(kill))

# 删掉复位行后剩 4 行，按 0.66 间距摊开，让表底（4.12）与右侧代码图底边（4.11）对齐
REPITCH = {2.190: 0.23, 2.620: 0.46, 3.050: 0.69,
           2.290: 0.23, 2.720: 0.46, 3.150: 0.69}
for sh in s.shapes:
    if sh.top is None:
        continue
    tt = sh.top / 914400.0
    for old, delta in REPITCH.items():
        if abs(tt - old) < 0.006:
            sh.top = sh.top + int(delta * 914400)
            break


for sh in s.shapes:
    if not sh.has_text_frame:
        continue
    for p in sh.text_frame.paragraphs:
        for r in p.runs:
            if "5 个键" in r.text:
                r.text = r.text.replace("5 个键", "4 个键")
                print("slide6 note fixed")


# 第 6 页：底部说明上移贴住表格，并给右侧代码图下方补一块解释
s6 = S[5]
for sh in list(s6.shapes):
    if sh.has_text_frame and "改键不用改代码" in sh.text_frame.text:
        sh.top = int(4.30 * 914400)
        sh.height = int(0.66 * 914400)
        for p in sh.text_frame.paragraphs:
            for r in p.runs:
                r.font.size = Pt(7.5)

# 右侧：代码图（1.42~4.11）下方补「为什么要能重绑」说明卡
add_rect(s6, 5.15, 4.30, 4.18, 0.86, WHITE, radius=0.06)
add_rect(s6, 5.15, 4.30, 0.04, 0.86, BLUE, radius=0.0, shape=MSO_SHAPE.RECTANGLE)
add_text(s6, 5.38, 4.42, 3.80, 0.20, "为什么键号要能现场改", 8.5, TXT, bold=True)
add_text(s6, 5.38, 4.66, 3.82, 0.44,
         "同一块板子在不同电脑上会被枚举成不同键号，写死一份映射就必然翻车。",
         7.2, BODY, spacing=1.2)


# ============ 第 10 页：修数字（外科手术） ============
s = S[9]
fixes = {"20 条语音引导": "17 条语音引导",
         "教学七步": "教学六步"}
for sh in s.shapes:
    if not sh.has_text_frame:
        continue
    for p in sh.text_frame.paragraphs:
        for r in p.runs:
            for k, v in fixes.items():
                if k in r.text:
                    r.text = r.text.replace(k, v)
                    print("slide10 fixed:", k, "->", v)

print("--- slide6 geometry ---")
for sh in S[5].shapes:
    t = sh.text_frame.text.replace("\n", "/")[:34] if sh.has_text_frame else ""
    print("  top=%.3f h=%.3f left=%.3f w=%.3f | %s"
          % (sh.top / 914400.0, sh.height / 914400.0, sh.left / 914400.0,
             sh.width / 914400.0, t))

prs.save(DST)
print("saved:", DST, os.path.getsize(DST), "bytes")
