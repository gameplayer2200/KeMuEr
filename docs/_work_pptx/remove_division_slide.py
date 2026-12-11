from pptx import Presentation

SRC = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_最终版.pptx"
OUT = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_最终版2.pptx"


def first_text(slide):
    for sh in slide.shapes:
        if sh.has_text_frame and sh.text_frame.text.strip():
            return sh.text_frame.text.strip().split("\n")[0]
    return ""


prs = Presentation(SRC)
slides = list(prs.slides)
elements = list(prs.slides._sldIdLst)
assert len(slides) == len(elements)

for s, e in zip(slides, elements):
    if first_text(s) == "分工与贡献":
        prs.slides._sldIdLst.remove(e)
        prs.part.drop_rel(e.rId)
        break

prs.save(OUT)
print("saved", OUT, "slides", len(prs.slides))
for i, s in enumerate(prs.slides, 1):
    print(i, first_text(s))
