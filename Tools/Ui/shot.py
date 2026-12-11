"""启动截图用的播放器，按脚本按键并在关键帧截屏。

用法示例：
  python shot.py --out Temp/ui_shots --steps "menu:0:;enter:1.2:exam"

--steps 用分号分段，每段 "名字:等待秒数:按键"，按键可为空或如下：
  enter / esc / space / down / up / wait
截屏只截播放器窗口（按窗口矩形裁），不截整屏。
"""
import argparse
import ctypes
import ctypes.wintypes as wintypes
import os
import subprocess
import sys
import time

from PIL import ImageGrab

user32 = ctypes.windll.user32
try:
    ctypes.windll.shcore.SetProcessDpiAwareness(2)
except Exception:
    pass

SW_RESTORE = 9
VK = {
    "enter": 0x0D, "esc": 0x1B, "space": 0x20,
    "down": 0x28, "up": 0x26, "left": 0x25, "right": 0x27,
    "w": 0x57, "s": 0x53, "a": 0x41, "d": 0x44,
    "q": 0x51, "e": 0x45, "r": 0x52, "g": 0x47,
    "1": 0x31, "2": 0x32, "3": 0x33, "4": 0x34,
}


def find_window(pid):
    result = []

    @ctypes.WINFUNCTYPE(ctypes.c_bool, wintypes.HWND, wintypes.LPARAM)
    def cb(hwnd, _):
        owner = wintypes.DWORD()
        user32.GetWindowThreadProcessId(hwnd, ctypes.byref(owner))
        if owner.value == pid and user32.IsWindowVisible(hwnd):
            length = user32.GetWindowTextLengthW(hwnd)
            if length > 0:
                buf = ctypes.create_unicode_buffer(length + 1)
                user32.GetWindowTextW(hwnd, buf, length + 1)
                rect = wintypes.RECT()
                user32.GetWindowRect(hwnd, ctypes.byref(rect))
                w = rect.right - rect.left
                h = rect.bottom - rect.top
                if w > 400 and h > 300:
                    result.append((hwnd, buf.value, rect, w, h))
        return True

    user32.EnumWindows(cb, 0)
    return result


def grab_window(hwnd, rect):
    """用 PrintWindow 抓窗口自身的内容（被别的程序挡住也能拿到），失败再退回整屏抠图。"""
    from PIL import Image

    w = rect.right - rect.left
    h = rect.bottom - rect.top
    gdi32 = ctypes.windll.gdi32

    hdc = user32.GetWindowDC(hwnd)
    mem = gdi32.CreateCompatibleDC(hdc)
    bmp = gdi32.CreateCompatibleBitmap(hdc, w, h)
    gdi32.SelectObject(mem, bmp)

    ok = user32.PrintWindow(hwnd, mem, 2)  # 2 = PW_RENDERFULLCONTENT，能抓 D3D
    if not ok:
        ok = user32.PrintWindow(hwnd, mem, 0)

    class BITMAPINFOHEADER(ctypes.Structure):
        _fields_ = [("biSize", wintypes.DWORD), ("biWidth", wintypes.LONG),
                    ("biHeight", wintypes.LONG), ("biPlanes", wintypes.WORD),
                    ("biBitCount", wintypes.WORD), ("biCompression", wintypes.DWORD),
                    ("biSizeImage", wintypes.DWORD), ("biXPelsPerMeter", wintypes.LONG),
                    ("biYPelsPerMeter", wintypes.LONG), ("biClrUsed", wintypes.DWORD),
                    ("biClrImportant", wintypes.DWORD)]

    bi = BITMAPINFOHEADER()
    bi.biSize = ctypes.sizeof(BITMAPINFOHEADER)
    bi.biWidth = w
    bi.biHeight = -h  # 负数 = 自上而下
    bi.biPlanes = 1
    bi.biBitCount = 32
    bi.biCompression = 0

    buf = ctypes.create_string_buffer(w * h * 4)
    gdi32.GetDIBits(mem, bmp, 0, h, buf, ctypes.byref(bi), 0)

    gdi32.DeleteObject(bmp)
    gdi32.DeleteDC(mem)
    user32.ReleaseDC(hwnd, hdc)

    img = Image.frombuffer("RGBA", (w, h), buf, "raw", "BGRA", 0, 1).convert("RGB")
    if not ok or img.getextrema() == ((0, 0), (0, 0), (0, 0)):
        return ImageGrab.grab(bbox=(rect.left, rect.top, rect.right, rect.bottom))
    return img


def key_down_up(vk):
    user32.keybd_event(vk, 0, 0, 0)
    time.sleep(0.05)
    user32.keybd_event(vk, 0, 2, 0)


def parse_steps(spec):
    steps = []
    for block in spec.split(";"):
        block = block.strip()
        if not block:
            continue
        parts = block.split(":")
        name = parts[0]
        delay = float(parts[1]) if len(parts) > 1 and parts[1] else 0.0
        keys = parts[2] if len(parts) > 2 else ""
        steps.append((name, delay, [k for k in keys.split(",") if k]))
    return steps


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--exe", required=True)
    ap.add_argument("--out", default="Temp/ui_shots")
    ap.add_argument("--steps", default="menu:0:")
    ap.add_argument("--width", type=int, default=1600)
    ap.add_argument("--height", type=int, default=900)
    args = ap.parse_args()

    out = os.path.abspath(args.out)
    os.makedirs(out, exist_ok=True)

    proc = subprocess.Popen([
        os.path.abspath(args.exe),
        "-screen-width", str(args.width),
        "-screen-height", str(args.height),
        "-screen-fullscreen", "0",
    ])
    try:
        win = None
        for _ in range(60):
            time.sleep(0.5)
            found = find_window(proc.pid)
            if found:
                win = found[0]
                break
        if not win:
            print("找不到播放器窗口", file=sys.stderr)
            return 1
        hwnd, title, rect, _, _ = win
        print("窗口:", title, rect.left, rect.top, rect.right - rect.left, rect.bottom - rect.top)

        user32.ShowWindow(hwnd, SW_RESTORE)
        # 置顶 + 抢前台：后台进程直接 SetForegroundWindow 常常失败，
        # 这里先把窗口抬到 TOPMOST，再用 AttachThreadInput 借前台线程的输入队列
        HWND_TOPMOST = -1
        SWP = 0x0001 | 0x0002 | 0x0040  # NOSIZE | NOMOVE | SHOWWINDOW
        user32.SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP)
        fg = user32.GetForegroundWindow()
        cur = ctypes.windll.kernel32.GetCurrentThreadId()
        fg_tid = user32.GetWindowThreadProcessId(fg, None)
        if cur != fg_tid:
            user32.AttachThreadInput(cur, fg_tid, True)
            user32.SetForegroundWindow(hwnd)
            user32.AttachThreadInput(cur, fg_tid, False)
        else:
            user32.SetForegroundWindow(hwnd)
        user32.BringWindowToTop(hwnd)
        time.sleep(2.0)  # 等场景加载完、首帧界面画出来
        if user32.GetForegroundWindow() != hwnd:
            print("警告：窗口不在前台，截屏可能抓到别的程序", file=sys.stderr)

        for name, delay, keys in parse_steps(args.steps):
            if delay:
                time.sleep(delay)
            if keys:
                for k in keys:
                    vk = VK.get(k)
                    if vk is None:
                        print("未知按键:", k, file=sys.stderr)
                        continue
                    key_down_up(vk)
                    time.sleep(0.15)
                time.sleep(0.6)
            r = wintypes.RECT()
            user32.GetWindowRect(hwnd, ctypes.byref(r))
            clip = wintypes.RECT()
            path = os.path.join(out, name + ".png")
            grab_window(hwnd, r).save(path)
            print("已截屏:", path, r.right - r.left, "x", r.bottom - r.top)
        return 0
    finally:
        time.sleep(0.3)
        proc.terminate()
        try:
            proc.wait(timeout=10)
        except Exception:
            proc.kill()


if __name__ == "__main__":
    sys.exit(main())
