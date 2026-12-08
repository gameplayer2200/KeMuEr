# -*- coding: utf-8 -*-
"""从渲染出的 PDF 回读文本，逐页核对关键文案与页面边界。"""
import fitz, sys

PDF = r"C:\Users\xiaoming\Downloads\KeMuEr\.scratch\ppt-shots\科目二项目汇报.pdf"

expect = {
    1: ["《科目二》", "自定义控制器", "两种手柄预设同一套代码", "2026 年 11 月"],
    2: ["把五个考点排进一张城市场景", "倒车入库", "侧方停车", "坡道定点停车和起步",
        "直角转弯", "曲线行驶", "顺序是硬约束", "库位要贴着主路放", "坡道是这个场景里的变数"],
    3: ["入库不再", "四角线内", "车身摆正", "已停稳", "挂过倒挡",
        "实测边界", "车身斜 8 度", "车身斜 10 度", "车身偏 1.5 m", "最关键的一条"],
    4: ["一套代码，两种手柄", "功能", "外接四键板", "Xbox 手柄",
        "1 前进挡", "R 倒挡", "手刹", "切视角", "键 3", "键 9", "键 6", "键 0", "A", "B", "Y", "X"],
    5: ["手柄适配：把模拟量翻译成驾驶", "中位漂移", "斜推比正推小", "抖动与误触",
        "摇杆 X 轴", "转向角", "油门 / 刹车", "为什么用", "变量"],
    6: ["场景、操作与语音", "场景", "操作", "语音", "18 条语音引导",
        "运动学自行车模型", "运行期自建音频总线"],
    7: ["汇报到这里", "做完了", "验过了", "还没定", "车头是否需要朝外", "谢谢"],
}
# 任何页都不该出现这些被删除的内容
banned = ["自动识别", "现场重绑", "避开一个坑", "团队其他成员", "所有改动未提交", "X1K4"]

doc = fitz.open(PDF)
fail = 0
for i, page in enumerate(doc, start=1):
    txt = page.get_text("text")
    for s in expect.get(i, []):
        if s not in txt:
            print("MISSING p%d: %r" % (i, s)); fail += 1
    for b in banned:
        if b in txt:
            print("BANNED p%d: %r" % (i, b)); fail += 1
    # 边界检查：任何文本块的 bbox 都必须落在页面内
    w, h = page.rect.width, page.rect.height
    for blk in page.get_text("blocks"):
        x0, y0, x1, y1 = blk[:4]
        if x0 < -1 or y0 < -1 or x1 > w + 1 or y1 > h + 1:
            print("OUT-OF-BOUNDS p%d block(%.0f,%.0f)-(%.0f,%.0f): %r"
                  % (i, x0, y0, x1, y1, (blk[4] or "")[:40]))
            fail += 1

print("pages:", doc.page_count, "failures:", fail)
doc.close()
sys.exit(1 if fail else 0)
