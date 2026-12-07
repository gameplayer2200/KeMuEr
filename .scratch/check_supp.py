# -*- coding: utf-8 -*-
import io
import re

P = r".scratch\supp-shots\text.txt"
pages = []
cur = None
for line in io.open(P, encoding="utf-8"):
    line = line.rstrip("\n")
    m = re.match(r"===== PAGE (\d+) =====", line)
    if m:
        cur = int(m.group(1))
        pages.append([cur, []])
    elif pages:
        pages[-1][1].append(line)

BAD = ["复位", "退格", "5 个键", "七步", "30 个", "20 条", "再来一圈",
       "ResetToStageStart", "蓝键", "X1K4", "第五个键"]
GOOD = {
    1: [], 2: ["倒车入库", "曲线行驶", "顺序是硬约束"],
    4: ["四角线内", "车身摆正", "已停稳", "挂过倒挡", "Km2BayJudge"],
    5: ["一套代码", "键 3", "键 9", "键 6", "键 0", "ControlProfile"],
    6: ["4 个键", "教学"],
    9: ["中位漂移", "斜推", "抖动", "CarInput", "死区"],
    10: ["17 条语音引导", "教学六步"],
    11: ["6 步", "自动接考", "结算成绩单"],
    12: ["用时", "碰倒锥桶", "冻结"],
    13: ["27 个", "FlowSmokeTest", "SessionState"],
    15: ["汇报到这里", "27 个全通过", "bayPointIndex"],
}

out = []
for n, lines in pages:
    body = "\n".join(lines)
    hits = [b for b in BAD if b in body]
    missing = [g for g in GOOD.get(n, []) if g not in body]
    status = "OK" if not hits and not missing else "!!"
    out.append("p%02d %s 残留=%s 缺=%s" % (n, status, hits or "-", missing or "-"))

out.append("")
out.append("--- 关键行 ---")
for n, lines in pages:
    if n in (6, 10, 13, 15):
        out.append("== p%d ==" % n)
        for ln in lines:
            if any(k in ln for k in ("键", "语音", "音频", "步", "27", "17", "全通过")):
                out.append("   " + ln.strip())

with io.open(r".scratch\supp-shots\check.txt", "w", encoding="utf-8") as f:
    f.write("\n".join(out))
print("\n".join(out))
