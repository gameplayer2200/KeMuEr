from pptx import Presentation

SRC = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_最终版2.pptx"
OUT = r"c:\Users\xiaoming\Downloads\KeMuEr\docs\科目二_最终版3.pptx"


def first_text(slide):
    for sh in slide.shapes:
        if sh.has_text_frame and sh.text_frame.text.strip():
            return sh.text_frame.text.strip().split("\n")[0]
    return ""


KEYS = [
    "MET4332K · 互动游戏开发专题 · 自定义控制器",
    "CA 之后，我们又往前走了一步",
    "技术方向：四个选项里，为什么选「自定义控制器」",
    "架构与数据流：四层，依赖只往下走",
    "数据结构与优化：每帧都跑的东西，别分配内存",
    "怎么保证它不坏：四套 Play 模式自检",
    "运行手册：三步跑起来，两条命令验一遍",
    "CA 结尾留的四个问题，现在的答案",
    "关卡结构：四段式，练够了再考",
    "代码对比 ③：坡道终于有物理了",
    "手柄：从「能开车」到「能操作整个游戏」",
    "判罚：把教练嘴里的规则写成字段",
    "先练够，才准考：五科各 80 分",
    "代码对比 ②：结束之后能做什么",
    "界面：从各写各的到一套设计令牌",
    "一张地图 → 八个场景，各有各的职责",
    "五个专项训练场：把一科拆出来单独练",
    "代码对比 ①：教学结束之后做什么",
    "地图：从「一片草地」到「一座有碰撞的城」",
    "声音：20 条语音 + 10 段音效，全部在运行时装配",
    "演示视频：从教学到五科连考",
    "汇报到这里",
]

prs = Presentation(SRC)
slides = list(prs.slides)
elements = list(prs.slides._sldIdLst)
by_key = {first_text(s): e for s, e in zip(slides, elements)}
assert all(k in by_key for k in KEYS), [k for k in KEYS if k not in by_key]

for e in elements:
    prs.slides._sldIdLst.remove(e)
for k in KEYS:
    prs.slides._sldIdLst.append(by_key[k])

prs.save(OUT)
print("saved", OUT)
for i, s in enumerate(prs.slides, 1):
    print(i, first_text(s))
