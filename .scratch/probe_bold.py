# -*- coding: utf-8 -*-
import io
from pptx import Presentation

F = r"C:\Users\xiaoming\xwechat_files\wxid_6484694846611_af0c\msg\file\2026-11\科目二PPT_补充版.pptx"
prs = Presentation(F)
out = []
for idx in (2, 3, 10, 15):
    s = prs.slides[idx - 1]
    for sh in s.shapes:
        if sh.has_text_frame and sh.text_frame.text.strip():
            t = sh.text_frame.text.strip()
            if len(t) < 30:
                p = sh.text_frame.paragraphs[0]
                r = p.runs[0] if p.runs else None
                if r is not None:
                    out.append("slide%d | %r | bold=%s size=%s" % (
                        idx, t[:20], r.font.bold, r.font.size.pt if r.font.size else None))
io.open(r"C:\Users\xiaoming\Downloads\KeMuEr\.scratch\bold_probe.txt", "w", encoding="utf-8").write("\n".join(out))
print("ok", len(out))
