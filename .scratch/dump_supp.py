# -*- coding: utf-8 -*-
import io, os
from pptx import Presentation

F = r"C:\Users\xiaoming\xwechat_files\wxid_6484694846611_af0c\msg\file\2026-11\科目二PPT_补充版.pptx"
OUT = r"C:\Users\xiaoming\Downloads\KeMuEr\.scratch\supp_dump.txt"

buf = io.StringIO()
prs = Presentation(F)
buf.write("size: %d bytes\n" % os.path.getsize(F))
buf.write("slide size: %.3f x %.3f in\n" % (prs.slide_width / 914400.0, prs.slide_height / 914400.0))
buf.write("slides: %d\n" % len(prs.slides))


def walk(shapes, depth=0):
    out = []
    for sh in shapes:
        try:
            is_group = sh.shape_type is not None and "GROUP" in str(sh.shape_type)
        except Exception:
            is_group = False
        if is_group:
            out.append("%s[GROUP %s]" % ("  " * depth, sh.name))
            out.extend(walk(sh.shapes, depth + 1))
            continue
        txt = ""
        if sh.has_text_frame:
            txt = " | ".join(p.text for p in sh.text_frame.paragraphs if p.text.strip())
        try:
            pos = "(%.3f,%.3f %.3fx%.3f)" % (sh.left / 914400.0, sh.top / 914400.0,
                                             sh.width / 914400.0, sh.height / 914400.0)
        except Exception:
            pos = "(?,? ?x?)"
        out.append("%s%-16s %s %r" % ("  " * depth, str(sh.shape_type), pos, txt))
    return out


for i, s in enumerate(prs.slides, start=1):
    buf.write("\n===== SLIDE %d =====\n" % i)
    for line in walk(s.shapes):
        buf.write(line + "\n")
    if s.has_notes_slide:
        nt = s.notes_slide.notes_text_frame.text.strip()
        if nt:
            buf.write("  [NOTES] " + nt.replace("\n", " / ") + "\n")

with io.open(OUT, "w", encoding="utf-8") as f:
    f.write(buf.getvalue())
print("written:", OUT)
