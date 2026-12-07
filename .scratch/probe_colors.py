# -*- coding: utf-8 -*-
import io, os
from pptx import Presentation
from pptx.util import Pt

F = r"C:\Users\xiaoming\xwechat_files\wxid_6484694846611_af0c\msg\file\2026-11\科目二PPT_补充版.pptx"
prs = Presentation(F)

buf = io.StringIO()
for i in (2, 4, 5, 9, 11, 12, 13, 15):
    s = prs.slides[i - 1]
    buf.write("\n===== SLIDE %d =====\n" % i)
    for sh in s.shapes:
        desc = []
        if sh.shape_type is not None:
            desc.append(str(sh.shape_type))
        if sh.has_text_frame and sh.text_frame.text.strip():
            tf = sh.text_frame
            p0 = tf.paragraphs[0] if tf.paragraphs else None
            sz = None
            color = None
            name = None
            if p0 and p0.runs:
                r = p0.runs[0]
                sz = r.font.size.pt if r.font.size else None
                color = None
                if r.font.color and r.font.color.type is not None:
                    try:
                        color = str(r.font.color.rgb)
                    except Exception:
                        color = "theme/other"
                name = r.font.name
            desc.append("text=%r" % (tf.text.strip()[:22],))
            if sz: desc.append("size=%s" % sz)
            if color: desc.append("font=%s/%s" % (name, color))
        try:
            ft = sh.fill
            if ft is not None and ft.type is not None and str(ft.type) not in ("MSO_FILL_TYPE.BACKGROUND (5)",):
                try:
                    desc.append("fill=%s/%s" % (ft.type, str(ft.fore_color.rgb)))
                except Exception:
                    desc.append("fill=%s" % ft.type)
        except Exception:
            pass
        buf.write("  %s\n" % " | ".join(desc))

OUT = r"C:\Users\xiaoming\Downloads\KeMuEr\.scratch\supp_colors.txt"
io.open(OUT, "w", encoding="utf-8").write(buf.getvalue())
print("ok")
