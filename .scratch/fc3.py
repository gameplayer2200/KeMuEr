# -*- coding: utf-8 -*-
"""最终校验：读输出文件本身，逐项断言。"""
import io
from pptx import Presentation

F = r"C:\Users\xiaoming\Downloads\KeMuEr\科目二PPT_补充版_修订v3.pptx"
prs = Presentation(F)
out = ["slides=%d  size=%.1fMB" % (len(prs.slides), len(open(F, "rb").read()) / 1048576.0)]

def alltext(slide):
    buf = []
    for sh in slide.shapes:
        if sh.has_text_frame:
            buf.append(sh.text_frame.text)
    return "\n".join(buf)

BAD = ["复位", "退格", "5 个键", "七步", "30 个", "20 条", "再来一圈",
       "ResetToStageStart", "蓝键", "X1K4", "第五个键"]
out.append("\n=== 残留检查（应全为 -）===")
bad_total = 0
for i, s in enumerate(prs.slides, start=1):
    t = alltext(s)
    hits = [b for b in BAD if b in t]
    if hits:
        bad_total += len(hits)
        out.append("  p%02d !! %s" % (i, hits))
out.append("  残留合计 = %d" % bad_total)

out.append("\n=== 代码面板检查（8 页应有「核心代码 n/8」）===")
for i, s in enumerate(prs.slides, start=1):
    t = alltext(s)
    if "核心代码" in t:
        tag = [ln for ln in t.split("\n") if "核心代码" in ln][0]
        out.append("  p%02d %s" % (i, tag))

out.append("\n=== 数字核对 ===")
for i, s in enumerate(prs.slides, start=1):
    t = alltext(s)
    for k in ("17 条语音", "教学六步", "27 个", "6 步"):
        if k in t:
            out.append("  p%02d 含 %r" % (i, k))

out.append("\n=== 第 6 页表格行位（应 4 行、无复位）===")
for sh in prs.slides[5].shapes:
    if sh.has_text_frame and sh.text_frame.text.strip() in ("1 前进挡", "R 倒挡", "手刹", "切视角"):
        out.append("  %.2f  %s" % (sh.top / 914400.0, sh.text_frame.text.strip()))

io.open(r"C:\Users\xiaoming\Downloads\KeMuEr\.scratch\supp-shots\final_check.txt", "w", encoding="utf-8").write("\n".join(out))
print("\n".join(out))
