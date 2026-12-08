import io

p = "build_pptx.py"
s = io.open(p, encoding="utf-8").read()

fn = '''
# ---------------- 封面：项目组成员 ----------------
def fix_cover():
    sl = prs.slides[0]
    txt(sl, 0.67, 4.36, 1.2, 0.20, "项　目　组", 8.5, AMBER, True)
    members = [("丁晓铭", "250433319"), ("赵祉寒", "250441774"),
               ("陈屹航", "250446063"), ("方杉泰", "250444229")]
    cols = [0.67, 3.30]
    rows = [4.66, 5.00]
    for i, (name, sid) in enumerate(members):
        x = cols[i // 2]
        y = rows[i % 2]
        txt(sl, x, y, 0.90, 0.22, name, 10.5, WHITE)
        txt(sl, x + 0.92, y + 0.03, 1.15, 0.20, sid, 8.5, MUTED)


fix_cover()


'''

anchor = "prs.save(DST)"
assert anchor in s
s = s.replace(anchor, fn.lstrip("\n") + anchor, 1)
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("patched cover members")
