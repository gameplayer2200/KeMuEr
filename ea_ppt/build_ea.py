# -*- coding: utf-8 -*-
"""生成 EA 汇报 PPT：以 CA 版（科目二PPT(1).pptx）为基线，讲清 EA 阶段补了什么。"""
import os
from PIL import Image
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE

HERE = os.path.dirname(os.path.abspath(__file__))
IMG = os.path.join(HERE, "img")
SHOT = os.path.abspath(os.path.join(HERE, "..", "Assets", "Screenshots"))

W, H = 10.0, 5.625

BG      = RGBColor(0xF2, 0xF3, 0xF5)
WHITE   = RGBColor(0xFF, 0xFF, 0xFF)
INK     = RGBColor(0x1A, 0x1D, 0x21)
BODY    = RGBColor(0x3A, 0x40, 0x46)
MUTED   = RGBColor(0x8A, 0x91, 0x99)
ALT     = RGBColor(0xF7, 0xF8, 0xFA)
DARK    = RGBColor(0x1A, 0x1D, 0x21)
DARK2   = RGBColor(0x2B, 0x30, 0x36)
AMBER   = RGBColor(0xE8, 0xB3, 0x3C)
RED     = RGBColor(0xE0, 0x5C, 0x4A)
BLUE    = RGBColor(0x5B, 0x9B, 0xD5)
GREEN   = RGBColor(0x4C, 0xAF, 0x6E)
BORDER  = RGBColor(0xE9, 0xED, 0xF1)
HEADTXT = RGBColor(0xC9, 0xD1, 0xD9)

FONT = "微软雅黑"


def inch(v):
    return Inches(v)


def sld(prs):
    s = prs.slides.add_slide(prs.slide_layouts[6])
    rect(s, 0, 0, W, H, BG)
    return s


def rect(s, x, y, w, h, fill=None, line=None, radius=None, line_w=0.75):
    shp_type = MSO_SHAPE.ROUNDED_RECTANGLE if radius else MSO_SHAPE.RECTANGLE
    shp = s.shapes.add_shape(shp_type, inch(x), inch(y), inch(w), inch(h))
    if radius:
        try:
            shp.adjustments[0] = radius
        except Exception:
            pass
    if fill is None:
        shp.fill.background()
    else:
        shp.fill.solid()
        shp.fill.fore_color.rgb = fill
    if line is None:
        shp.line.fill.background()
    else:
        shp.line.color.rgb = line
        shp.line.width = Pt(line_w)
    shp.shadow.inherit = False
    shp.text_frame.word_wrap = True
    return shp


def text(s, x, y, w, h, body, size=10.5, color=BODY, bold=False,
         align=PP_ALIGN.LEFT, anchor=MSO_ANCHOR.TOP, spacing=1.0, space_after=0):
    tb = s.shapes.add_textbox(inch(x), inch(y), inch(w), inch(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.margin_left = 0
    tf.margin_right = 0
    tf.margin_top = 0
    tf.margin_bottom = 0
    tf.vertical_anchor = anchor
    lines = body.split("\n") if isinstance(body, str) else list(body)
    for i, ln in enumerate(lines):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.alignment = align
        p.line_spacing = spacing
        p.space_after = Pt(space_after)
        r = p.add_run()
        r.text = ln
        r.font.name = FONT
        r.font.size = Pt(size)
        r.font.bold = bold
        r.font.color.rgb = color
    return tb


def title(s, t, sub=None, dark=False):
    text(s, 0.67, 0.50, 8.66, 0.40, t, 18, WHITE if dark else INK, True)
    if sub:
        text(s, 0.67, 0.93, 8.66, 0.24, sub, 9.75, MUTED)
    return 1.32 if sub else 1.10


def card(s, x, y, w, h, accent=AMBER, fill=WHITE, bar="left", line=BORDER):
    rect(s, x, y, w, h, fill, line=line, radius=0.045)
    if accent is not None:
        if bar == "left":
            rect(s, x, y, 0.04, h, accent)
        else:
            rect(s, x, y, w, 0.045, accent)


def pic(s, path, x, y, w=None, h=None):
    iw, ih = Image.open(path).size
    if w is not None and h is None:
        h = w * ih / iw
    elif h is not None and w is None:
        w = h * iw / ih
    s.shapes.add_picture(path, inch(x), inch(y), inch(w), inch(h))
    return y + h


def codebox(s, path, x, y, w, max_h=None, align_right=False, caption=None):
    iw, ih = Image.open(path).size
    h = w * ih / iw
    if max_h is not None and h > max_h:
        h = max_h
        w = h * iw / ih
    if align_right:
        x = x - w
    pic(s, path, x, y, w=w, h=h)
    if caption:
        text(s, x, y + h + 0.06, w, 0.22, caption, 7.5, MUTED)
        h += 0.26
    return y + h


def kpi(s, x, y, w, h, num, label, note, accent=AMBER):
    card(s, x, y, w, h, accent=accent, bar="top")
    text(s, x + 0.16, y + 0.18, w - 0.32, 0.46, num, 24, INK, True)
    text(s, x + 0.16, y + 0.66, w - 0.32, 0.22, label, 10, INK, True)
    text(s, x + 0.16, y + 0.92, w - 0.32, h - 0.98, note, 7.8, MUTED, spacing=1.18)


def table(s, x, y, cols, rows, row_h=0.30, head_h=0.30, fs=8.0, head_fs=8.0,
          col_align=None, first_bold=True, total_w=None):
    total = total_w if total_w else sum(c[1] for c in cols)
    cx = x
    rect(s, x, y, total, head_h, DARK2)
    for i, (name, cw) in enumerate(cols):
        al = PP_ALIGN.LEFT if i == 0 else PP_ALIGN.CENTER
        if col_align and i < len(col_align):
            al = col_align[i]
        text(s, cx + 0.12, y + 0.07, cw - 0.24, head_h - 0.08, name, head_fs, HEADTXT, True, al)
        cx += cw
    ry = y + head_h
    for ri, row in enumerate(rows):
        rect(s, x, ry, total, row_h, WHITE if ri % 2 == 0 else ALT, line=BORDER, line_w=0.5)
        cx = x
        for i, cell in enumerate(row):
            if i >= len(cols):
                break
            cw = cols[i][1]
            al = PP_ALIGN.LEFT if i == 0 else PP_ALIGN.CENTER
            if col_align and i < len(col_align):
                al = col_align[i]
            text(s, cx + 0.12, ry + (row_h - 0.20) / 2, cw - 0.24, 0.20, cell, fs,
                 INK if (i == 0 and first_bold) else BODY, i == 0 and first_bold, al)
            cx += cw
        ry += row_h
    return ry


def bullets(s, x, y, w, items, size=7.8, gap=0.30, dot=AMBER, title_size=9.0):
    cy = y
    for it in items:
        if isinstance(it, tuple):
            head, body = it
            rect(s, x, cy + 0.06, 0.05, 0.14, dot)
            text(s, x + 0.15, cy, w - 0.15, 0.22, head, title_size, INK, True)
            text(s, x + 0.15, cy + 0.23, w - 0.15, 0.22, body, size, MUTED)
            cy += gap + 0.22
        else:
            rect(s, x, cy + 0.08, 0.05, 0.10, dot)
            text(s, x + 0.15, cy, w - 0.15, 0.24, it, size, BODY)
            cy += gap
    return cy


def build():
    prs = Presentation()
    prs.slide_width = inch(W)
    prs.slide_height = inch(H)

    # ---------------- 1 封面 ----------------
    s = prs.slides.add_slide(prs.slide_layouts[6])
    rect(s, 0, 0, W, H, DARK)
    rect(s, 0.67, 0.75, 0.58, 0.04, AMBER)
    text(s, 0.67, 0.95, 6.5, 0.21, "MET4332K · 互动游戏开发专题 · 自定义控制器", 8.5, RGBColor(0x9A, 0xA2, 0xAB))
    text(s, 0.67, 1.42, 6.2, 0.95, "《科目二》", 44, WHITE, True)
    text(s, 0.67, 2.35, 6.6, 0.34, "EA 版 · 从「跑通一圈」到「能练、能考、能判」", 15, AMBER)
    text(s, 0.67, 2.78, 6.9, 0.26, "相较 CA 逐项升级：五个专项训练场 · 解锁门槛 · 现实判罚 · 坡度物理 · 全流程手柄",
         9.5, RGBColor(0xA8, 0xB0, 0xB9))
    rect(s, 0.67, 3.28, 1.25, 0.02, RGBColor(0x3A, 0x40, 0x46))

    text(s, 0.67, 3.62, 2.0, 0.20, "项　目　组", 8.5, AMBER, True)
    people = [("丁晓铭", "250433319"), ("赵祉寒", "250441774"),
              ("陈屹航", "250446063"), ("方杉泰", "250444229")]
    for i, (nm, sid) in enumerate(people):
        px = 0.67 + (i % 2) * 2.55
        py = 3.92 + (i // 2) * 0.36
        text(s, px, py, 0.92, 0.24, nm, 10.5, WHITE)
        text(s, px + 0.95, py + 0.03, 1.2, 0.20, sid, 8.5, RGBColor(0x8A, 0x91, 0x99))

    for i in range(3):
        rect(s, 7.29, 4.21 + i * 0.25, 2.04 if i != 1 else 1.25, 0.02, RGBColor(0x3A, 0x40, 0x46))
    text(s, 7.88, 5.02, 1.4, 0.18, "2026 年 12 月", 8.5, RGBColor(0x8A, 0x91, 0x99))

    # ---------------- 2 一页看懂 ----------------
    s = sld(prs)
    y = title(s, "CA 之后，我们又往前走了一步",
              "CA 证明这套判定跑得通；EA 要让它像一所驾校 —— 能练、能考，而且练不够不许考")
    kpi(s, 0.67, y, 2.10, 1.86, "1 → 8", "场景数", "原来只有一张地图；现在主菜单 / 教学 / 考场 / 五个专项各一个", AMBER)
    kpi(s, 2.89, y, 2.10, 1.86, "0 → 8", "现实扣分规则", "限时、中途停车、定点 50 cm、30 秒起步、溜车 0.3 m……", BLUE)
    kpi(s, 5.11, y, 2.10, 1.86, "5 × 80", "才准开考", "五个专项各打 80 分，考试项才从灰变橙、写「五项连考」", RED)
    kpi(s, 7.33, y, 2.00, 1.86, "0 → 1", "坡道物理", "上坡掉速、马力不足就溜车、手刹给油蓄力、下坡冲得更快", GREEN)
    card(s, 0.67, y + 2.06, 8.66, 1.52, accent=None, fill=WHITE)
    text(s, 0.90, y + 2.22, 8.2, 0.24, "一句话总结", 10, INK, True)
    text(s, 0.90, y + 2.54, 8.2, 0.90,
         "CA 版是「一条完整的链」：教学 → 五科 → 成绩单。EA 把它拆成「练 + 考」两套体系：\n"
         "五个专项各自成关、各自判罚，练够了才解锁考试，而考试用的是真实科目二的扣分规则。\n"
         "另外还有：主菜单 9 项 / 暂停与存档 / 坡起半联动 / 跑出跑道自动回退 3 秒 —— 下面逐条展开。",
         8.8, BODY, spacing=1.28)
    text(s, 0.67, y + 3.82, 8.66, 0.24,
         "代码位置：Km2Records.cs（存档与门槛）· Km2RouteDirector.cs（判定与结算）· CarController.cs（坡度物理与蓄力）",
         8.0, MUTED)

    # ---------------- 3 八个场景 ----------------
    s = sld(prs)
    y = title(s, "一张地图 → 八个场景，各有各的职责",
              "Scenes in Build 里现在是 8 个，0 号主菜单就是启动场景")
    rows = [
        ["Menu", "主菜单", "9 项：教学 / 考试 / 五个专项 / 挑战 / 退出；未达标的项灰着并给提示"],
        ["Test", "新手教学", "6 步按键教学，教完二选一：回菜单练专项，还是留在地图自由开"],
        ["Km2_Exam", "正式考场", "五科连考，挑战档按真实规则扣分，结束出成绩单"],
        ["Train_BayReverse", "倒车入库", "库位 2.7 × 5.6 m，单科结算，达标即记入成绩"],
        ["Train_ParallelPark", "侧方停车", "车位 2.8 × 6.6 m，和考场同一套四角判定"],
        ["Train_SlopeStop", "半坡定点", "坡 4.56°（考场 12–15° 的老问题修掉了），30 秒起步"],
        ["Train_RightAngle", "直角转弯", "车道 9 m 宽，压线判罚与考场一致"],
        ["Train_CurveS", "曲线行驶 S 弯", "扫掠出来的 7 m 宽弯道，边缘有实体路面"],
    ]
    end = table(s, 0.67, y, [("场景", 2.05), ("角色", 1.35), ("内容", 5.26)], rows,
                row_h=0.395, fs=8.0, head_h=0.32)
    text(s, 0.67, end + 0.14, 8.66, 0.24,
         "训练场全部 autoBegin：点进去就直接开练，不用再从菜单里挑科目。", 8.2, MUTED)

    # ---------------- 4 五个专项训练场 ----------------
    s = sld(prs)
    y = title(s, "五个专项训练场：把一科拆出来单独练",
              "每个场景只放一个科目 —— 练侧方就去侧方，不用先跑完倒库")
    rows = [
        ["倒车入库", "库 2.7 × 5.6 m", "四角线内 · 夹角 ≤ 20° · 停稳 0.6 s · 挂过 R", "余量 0.25 m"],
        ["侧方停车", "车位 2.8 × 6.6 m", "同一套四角判定，库轴转 90°", "余量 0.25 m"],
        ["坡道定点", "坡长 20 m / 升 1.6 m（4.56°）", "保险杠进 30 cm 满分、50 cm 不合格，30 秒内起步", "溜车 0.3 m 不合格"],
        ["直角转弯", "车道 9 m / 弯心半径 8 m", "车身不出边线，压线即扣分", "边距 0.3 / 0.5 m"],
        ["曲线行驶 S 弯", "中心线 72 m / 路宽 7 m", "轮距中心线偏移量判罚，中途停车扣 5 分", "偏移 0.3 / 0.5 m"],
    ]
    end = table(s, 0.67, y, [("科目", 1.45), ("场地", 2.25), ("判定", 3.36), ("容差 / 罚则", 1.60)], rows,
                row_h=0.42, fs=7.9, head_h=0.32)
    yy = end + 0.20
    card(s, 0.67, yy, 4.24, 1.30, accent=RED)
    text(s, 0.90, yy + 0.14, 3.8, 0.22, "为什么把车道从 6.5 m 放到 9 m", 9.5, INK, True)
    text(s, 0.90, yy + 0.42, 3.84, 0.74,
         "CA 时在考场里掉头一把过不去，反馈是「路太小、操作困难」。\n"
         "训练场统一 9 m，考场保持原尺寸 —— 练得松一点，考得严一点。", 8.0, BODY, spacing=1.22)
    card(s, 5.15, yy, 4.18, 1.30, accent=BLUE)
    text(s, 5.38, yy + 0.14, 3.7, 0.22, "判罚口径：训练场一律严格档", 9.5, INK, True)
    text(s, 5.38, yy + 0.42, 3.74, 0.74,
         "训练场开始前就把 difficulty 钉成 Challenge，玩家改不了；\n"
         "考场仍可选普通档 —— 练的时候严格，考试才有退路。", 8.0, BODY, spacing=1.22)

    # ---------------- 5 门槛 ----------------
    s = sld(prs)
    y = title(s, "先练够，才准考：五科各 80 分",
              "成绩存在 PlayerPrefs，关掉游戏再进来还在；没达标时考试项是灰的")
    card(s, 0.67, y, 4.24, 1.62, accent=RED)
    text(s, 0.90, y + 0.14, 3.8, 0.22, "门槛怎么算", 10, INK, True)
    text(s, 0.90, y + 0.42, 3.84, 0.30, "Km2Records.SubjectPassScore = 80", 10.5, RED, True)
    text(s, 0.90, y + 0.76, 3.84, 0.70,
         "五个专项各留最好成绩（km2.train.bay / parallel / slope /\ncorner / curve）；五项都 ≥ 80，考试项才从灰变橙。",
         8.0, BODY, spacing=1.22)

    card(s, 0.67, y + 1.80, 4.24, 1.62, accent=AMBER)
    text(s, 0.90, y + 1.94, 3.8, 0.22, "没达标时点了会怎样", 10, INK, True)
    text(s, 0.90, y + 2.22, 3.84, 0.78,
         "不弹报错、不静默失败：底部出一条提示「先把五个专项都\n练到 80 分（现在 2/5）」，标题上方常驻达标进度。",
         8.0, BODY, spacing=1.22)

    pic(s, os.path.join(SHOT, "menu_clean.png"), 5.15, y - 0.04, w=4.18)
    text(s, 5.15, y + 2.62, 4.18, 0.52,
         "未达标：考试项灰化，五个专项后面写「未训练 / 未达标 · 最好 N 分」；\n五项都 ≥ 80 后，考试项亮起并写「五项连考 · 倒车入库起」。",
         7.8, MUTED, spacing=1.18)

    rect(s, 0.67, y + 3.66, 8.66, 0.02, BORDER)
    text(s, 0.67, y + 3.76, 8.66, 0.24,
         "副作用是好的：玩家不会再跳过专项直接考 —— 菜单顶部常驻「专项训练 x/5 达标」，进游戏前就知道还差几项。",
         8.0, MUTED)

    # ---------------- 6 代码对比 ① ----------------
    s = sld(prs)
    y = title(s, "代码对比 ①：教学结束之后做什么",
              "CA：教完就把车丢进考场；EA：先问一句，玩家自己选")
    text(s, 0.67, y, 3.0, 0.22, "CA 版 · 只有一个出口", 9, MUTED, True)
    codebox(s, os.path.join(IMG, "cmp1_old.png"), 0.67, y + 0.26, 4.24, max_h=3.10)
    text(s, 5.15, y, 3.4, 0.22, "EA 版 · 多了一个出口", 9, AMBER, True)
    codebox(s, os.path.join(IMG, "cmp1_new.png"), 5.15, y + 0.26, 4.24, max_h=3.10)
    text(s, 0.67, 4.76, 8.66, 0.50,
         "多出来的 choiceAfterTutorial 不改考试逻辑，只把「教学完成」这个事件多接了一个分支：\n"
         "置 _choice、放开车、不进关卡 —— 面板上选完，再决定是回菜单还是留在原地。", 8.0, BODY, spacing=1.22)

    # ---------------- 7 代码对比 ② ----------------
    s = sld(prs)
    y = title(s, "代码对比 ②：结束之后能做什么",
              "CA：结算只剩两行数字，没有任何按键；EA：训练结算可再来一次，考场结算会存档")
    text(s, 0.67, y, 3.4, 0.22, "CA 版 · 冻结 + 摊开数字", 9, MUTED, True)
    codebox(s, os.path.join(IMG, "cmp2_old.png"), 0.67, y + 0.26, 4.24, max_h=3.10)
    text(s, 5.15, y, 3.4, 0.22, "EA 版 · 分训练 / 考场两条路", 9, AMBER, True)
    codebox(s, os.path.join(IMG, "cmp2_new.png"), 5.15, y + 0.26, 4.24, max_h=3.10)
    text(s, 0.67, 4.66, 8.66, 0.50,
         "训练结束不写考试档案，只把这一科的最好成绩记进 km2.train.*；考场结束才 SubmitScore，\n"
         "而且只有通过才记分 —— 「练」和「考」的存档互不污染。", 8.0, BODY, spacing=1.22)

    # ---------------- 8 判罚 ----------------
    s = sld(prs)
    y = title(s, "判罚：把教练嘴里的规则写成字段",
              "训练场强制走严格档；考场可选普通档 —— 规则本身是一张表，不是散在 if 里")
    rows = [
        ["限时", "timeLimitSeconds", "倒库 210 s / 侧方 90 s，超时终止"],
        ["中途停车", "midStopSeconds / midStopPenalty", "停超过 2 s，一次扣 5 分"],
        ["坡道定点", "stopFrontOk / stopFrontBad", "保险杠进 30 cm 满分，50 cm 不合格"],
        ["边线距离", "edgeOk / edgeBad", "30 cm 内不扣，50 cm 外不合格"],
        ["起步超时", "startTimeoutSeconds", "停稳后 30 s 内不起步，终止"],
        ["后溜", "rollbackFatal", "后溜超过 0.3 m，直接不合格"],
        ["熄火", "stallPenalty", "一次扣 10 分"],
        ["转向灯", "—（暂无输入）", "板上没有转向灯键，这条只写进说明，不判"],
    ]
    end = table(s, 0.67, y, [("规则", 1.55), ("字段", 3.30), ("严格档取值", 3.81)], rows,
                row_h=0.315, fs=7.9, head_h=0.30)
    yy = end + 0.18
    card(s, 0.67, yy, 8.66, 0.86, accent=RED)
    text(s, 0.92, yy + 0.12, 8.2, 0.22, "同时删掉了一条误伤的规则", 9.5, INK, True)
    text(s, 0.92, yy + 0.40, 8.2, 0.34,
         "「车身距右侧边线超过 50 厘米」在训练场几乎每次都触发（车道窄、又没参照物）—— 按你的要求整条删掉，只保留黄线定点。",
         8.0, BODY)

    # ---------------- 9 代码对比 ③ ----------------
    s = sld(prs)
    y = title(s, "代码对比 ③：坡道终于有物理了",
              "CA：只有「平地一套常数」；EA：重力分量 + 半联动蓄力，坡起不够力就溜")
    text(s, 0.67, y, 3.4, 0.22, "CA 版 · 没有坡的概念", 9, MUTED, True)
    codebox(s, os.path.join(IMG, "cmp3_old.png"), 0.67, y + 0.26, 4.24, max_h=2.90)
    text(s, 5.15, y, 3.4, 0.22, "EA 版 · 重力分量 + 蓄力", 9, AMBER, True)
    codebox(s, os.path.join(IMG, "cmp3_new.png"), 5.15, y + 0.26, 4.24, max_h=2.90)
    text(s, 0.67, 4.60, 8.66, 0.24,
         "实测（坡 4.56°）：重力分量 0.94 m/s²，满油门 2.4 m/s² → 坡上净 1.18（平地 1.7）", 8.2, BODY)
    text(s, 0.67, 4.88, 8.66, 0.24,
         "所以坡起至少要 39% 油门；手刹拉着踩油门会蓄 0.9 秒的力，松开瞬间平滑推出去 —— 这就是半联动。",
         8.2, MUTED)

    # ---------------- 10 手柄全流程 ----------------
    s = sld(prs)
    y = title(s, "手柄：从「能开车」到「能操作整个游戏」",
              "四个键在开车时全被占满，所以其余操作都靠「长按」和「菜单里复用」")
    rows = [
        ["长按绿键 1.2 s", "打开暂停（= Esc）", "场上没有第五个键，只能用长按"],
        ["暂停面板", "摇杆选择 · 绿键确认", "红键 = 重开本关，黄键 = 返回主菜单"],
        ["结算面板", "摇杆选择 · 绿键 · 红键返回", "训练「记入成绩」、考场「返回菜单」都是红键"],
        ["长按蓝键 1.5 s", "重新扫描四个键位", "换台电脑枚举出别的键号时现场救急"],
        ["菜单选择", "摇杆上下 · 绿键确认", "摇杆回中才走下一格，按住不刷屏"],
    ]
    end = table(s, 0.67, y, [("操作", 1.75), ("手柄做法", 2.85), ("说明", 4.06)], rows,
                row_h=0.325, fs=7.8, head_h=0.30)
    yy = end + 0.16
    pic(s, os.path.join(IMG, "pause_crop.png"), 0.67, yy, w=3.55)
    card(s, 4.50, yy, 4.83, 1.42, accent=BLUE)
    text(s, 4.72, yy + 0.13, 4.4, 0.22, "踩过的坑：方向反了两次", 9.5, INK, True)
    text(s, 4.72, yy + 0.40, 4.44, 0.92,
         "这块板的 Stick Y 往上推是负值，CarInput 里用 invertThrottle 把它翻过来了 —— 菜单和暂停面板直接读原始轴，"
         "就会「往上拨却往下走」，还因为逐帧读轴而一路刷到底。", 7.8, BODY, spacing=1.2)

    # ---------------- 11 地图 ----------------
    s = sld(prs)
    y = title(s, "地图：从「一片草地」到「一座有碰撞的城」",
              "CA 时除了几栋楼，地面、树、路障都没有碰撞体 —— 车会直接穿过去")
    pic(s, os.path.join(SHOT, "map_all.png"), 0.67, y, w=5.42)
    text(s, 4.38, y + 2.16, 1.62, 0.44, "五个训练场\n统一正交相机", 7.5, RGBColor(0xB8, 0xBE, 0xC6), spacing=1.2)
    text(s, 0.67, y + 2.86, 5.42, 0.22, "俯视：同一比例尺下的五个专项训练场", 7.8, MUTED)
    card(s, 0.67, y + 3.20, 5.42, 0.62, accent=AMBER)
    text(s, 0.90, y + 3.30, 5.0, 0.22, "跑出跑道：自动退回 3 秒前", 9.0, INK, True)
    text(s, 0.90, y + 3.52, 5.0, 0.22, "每帧记 (t, 位置, 朝向)，出界 0.4 秒触发 WarpTo，挡位与手刹不变", 7.8, MUTED)
    bullets(s, 6.22, y + 0.02, 3.12, [
        ("92 幢楼 / 151 棵树 / 77 丛灌木", "沿路自动铺，最近离路面 7 m，不挡道"),
        ("路面全部 MeshCollider", "layer 9 = Ramp，坡道探针才踩得到实地"),
        ("树的胶囊 0.45 m", "曾因 lossyScale=15 生成 13.5 m 粗的胶囊，把整条路堵死"),
        ("10 个静态路障", "T 字路口锥桶加 BoxCollider，撞上去车停住"),
        ("削掉一条断头路", "z > 50 的 6 段路面删掉，地图不再有死胡同"),
        ("车模缩到 0.8 倍", "2.05 × 4.50 m → 1.64 × 3.60 m，判定参数同步缩"),
    ], size=7.8, gap=0.295, title_size=9.0)

    # ---------------- 12 CA 的四个问题 ----------------
    s = sld(prs)
    y = title(s, "CA 结尾留的四个问题，现在的答案",
              "当时写在「还没定」一栏里的四条，EA 都已经落成具体的数")
    rows = [
        ["车头是否需要朝外", "不知道要不要判方向", "不判车头朝向，改判「挂过 R」：没按过倒挡、摆得再完美也不算过"],
        ["库宽 2.62 m 是否放宽", "窄得玩家进不去", "考场保持 2.5 m；训练场放到 2.7 m，侧方 2.8 m —— 先练后考"],
        ["坡道 12–15° 偏陡", "CA 时坡上不去", "训练场重建成 4.56°（20 m 升 1.6 m），并加上坡度物理"],
        ["压线是否要判罚", "没实现", "严格档把边线 30 / 50 cm 写进 stage 字段；训练场强制开启"],
    ]
    end = table(s, 0.67, y, [("CA 的问题", 2.35), ("当时的顾虑", 2.10), ("EA 的做法", 4.21)], rows,
                row_h=0.56, fs=8.2, head_h=0.30)
    yy = end + 0.22
    card(s, 0.67, yy, 8.66, 0.92, accent=GREEN)
    text(s, 0.92, yy + 0.12, 8.2, 0.22, "顺带把「怎么验证」也补上了", 9.5, INK, True)
    text(s, 0.92, yy + 0.40, 8.2, 0.44,
         "五个训练场逐个进 Play 跑过：进场直接开考、判定推进、结算面板、记入成绩、菜单解锁 —— 全链路走通，编译 0 error。",
         8.0, BODY, spacing=1.2)

    # ---------------- 13 收尾 ----------------
    s = prs.slides.add_slide(prs.slide_layouts[6])
    rect(s, 0, 0, W, H, DARK)
    rect(s, 0.67, 0.75, 0.58, 0.04, AMBER)
    text(s, 0.67, 0.98, 6.0, 0.40, "汇报到这里", 20, WHITE, True)
    text(s, 0.67, 1.46, 6.9, 0.22, "CA 是一条线，EA 是一张网：五个入口、一道门槛、一套判罚", 9.5, RGBColor(0x9A, 0xA2, 0xAB))

    cols = [
        ("做完了", AMBER, ["五个专项训练场 + 独立结算", "五科 80 分解锁考试", "现实扣分规则进 stage", "坡度物理与半联动", "主菜单 / 暂停 / 挑战模式"]),
        ("验过了", GREEN, ["8 个场景逐个进 Play 走通", "训练结算 → 记入成绩 → 解锁", "坡度 4.56° 溜车实测", "编译 0 error / 0 warning", "存档清空后回到干净状态"]),
        ("下一步", BLUE, ["转向灯输入（板上没键）", "更多语音与教练提示", "成绩曲线 / 复盘回放", "打包成可安装 exe"]),
    ]
    for i, (head, col, items) in enumerate(cols):
        x = 0.67 + i * 3.10
        text(s, x, 1.92, 2.60, 0.24, head, 11, col, True)
        rect(s, x, 2.22, 2.60, 0.01, RGBColor(0x3A, 0x40, 0x46))
        for j, it in enumerate(items):
            rect(s, x, 2.44 + j * 0.40, 0.03, 0.14, col)
            text(s, x + 0.14, 2.38 + j * 0.40, 2.44, 0.24, it, 8.5, RGBColor(0xC5, 0xCB, 0xD2))

    text(s, 8.60, 5.02, 0.80, 0.24, "谢谢", 10, AMBER, True, PP_ALIGN.RIGHT)

    out = os.path.join(HERE, "EA_科目二.pptx")
    prs.save(out)
    print("saved", out, len(prs.slides._sldIdLst), "slides")


if __name__ == "__main__":
    build()
