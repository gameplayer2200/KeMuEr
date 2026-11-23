import io

p = "build_pptx.py"
s = io.open(p, encoding="utf-8").read()

# 媒体目录常量
s = s.replace('IMG = os.path.join(os.path.dirname(os.path.abspath(__file__)), "img")',
              'IMG = os.path.join(os.path.dirname(os.path.abspath(__file__)), "img")\n'
              'MEDIA = os.path.join(os.path.dirname(os.path.abspath(__file__)), "media")')

video_fn = '''
# ---------------- 最后一页：演示视频 ----------------
def slide_video():
    sl = page("演示视频：把六个动作走一遍",
              "4 分 06 秒真实录屏（编辑器 + 游戏画面），点击画面即可播放")
    sl.shapes.add_movie(os.path.join(MEDIA, "demo.mp4"),
                        Inches(1.20), Inches(1.30), Inches(7.60), Inches(4.01),
                        poster_frame_image=os.path.join(MEDIA, "frame8.png"),
                        mime_type="video/mp4")
    txt(sl, 1.20, 5.36, 7.60, 0.22,
        "原始录屏 1.36 GB / 2560×1352 / 60fps；这里压到 1080p 30fps（22 MB），PPT 内直接播放，不依赖外部文件。",
        8.0, MUTED)


slide_video()


'''

anchor = "prs.save(DST)"
assert anchor in s
s = s.replace(anchor, video_fn.lstrip("\n") + anchor, 1)
io.open(p, "w", encoding="utf-8", newline="").write(s)
print("patched video slide")
