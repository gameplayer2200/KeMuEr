# -*- coding: utf-8 -*-
import io
import os
import pymupdf

PDF = r".scratch\supp-shots\科目二PPT_补充版_修订v4.pdf"
OUT = r".scratch\supp-shots"
doc = pymupdf.open(PDF)

log = []
for i, page in enumerate(doc):
    zoom = 1440.0 / page.rect.width
    pix = page.get_pixmap(matrix=pymupdf.Matrix(zoom, zoom))
    p = os.path.join(OUT, "p%02d.png" % (i + 1))
    pix.save(p)
    log.append("p%02d %dx%d %dKB" % (i + 1, pix.width, pix.height, os.path.getsize(p) // 1024))

# 顺带把每页文本落盘，便于核对
txt = []
for i, page in enumerate(doc):
    txt.append("===== PAGE %d =====" % (i + 1))
    txt.append(page.get_text("text"))
with io.open(r".scratch\supp-shots\text.txt", "w", encoding="utf-8") as f:
    f.write("\n".join(txt))

with io.open(r".scratch\supp-shots\render_log.txt", "w", encoding="utf-8") as f:
    f.write("\n".join(log))
print("\n".join(log))
