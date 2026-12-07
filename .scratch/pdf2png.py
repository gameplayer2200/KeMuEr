# -*- coding: utf-8 -*-
import fitz, os, glob

src = r"C:\Users\xiaoming\Downloads\KeMuEr\.scratch\ppt-shots"
pdfs = glob.glob(os.path.join(src, "*.pdf"))
assert pdfs, "no pdf found"
doc = fitz.open(pdfs[0])
print("pdf:", os.path.basename(pdfs[0]), "pages:", doc.page_count)
zoom = 1440.0 / doc[0].rect.width
mat = fitz.Matrix(zoom, zoom)
for i, page in enumerate(doc):
    out = os.path.join(src, "p%02d.png" % (i + 1))
    page.get_pixmap(matrix=mat).save(out)
    print("wrote", os.path.basename(out), os.path.getsize(out))
doc.close()
