# -*- coding: utf-8 -*-
"""引擎音色 A/B：重算旧版（60 Hz / 共振峰 370-1100-2400 / 无气门声），
和新版（72 Hz / 220-700-1600-3200 / 气门声 / 60 Hz 高通）摆在一起出一张对比图，
另外导一段「怠速 → 中速 → 高转」的试听 wav，方便直接听音高变化。

运行： python Tools/AudioGen/preview_engine.py
"""
import os
import sys
import wave

import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gen_sfx

SR = gen_sfx.SR
rng = np.random.default_rng(20261119)
DESKTOP = os.path.join(os.path.expanduser("~"), "Desktop")
ASSETS = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))),
                      "Assets", "Resources", "Audio", "Sfx")
CUR = os.path.join(ASSETS, "engine_loop.wav")
SPORT = os.path.join(ASSETS, "engine_sport_loop.wav")


def engine_v2():
    """第二版参数（用户说「还是闷、还是轰」的那一版），只为对比存在。"""
    n = 2 * SR
    t = np.arange(n) / SR
    f0 = 60.0

    def formant(f):
        return (1.0 + 1.40 * np.exp(-((f - 370.0) / 280.0) ** 2)
                + 0.55 * np.exp(-((f - 1100.0) / 500.0) ** 2)
                + 0.25 * np.exp(-((f - 2400.0) / 700.0) ** 2))

    harm = np.zeros_like(t)
    for k in range(1, 16):
        f = k * f0
        amp = formant(f) / (k ** 0.8) * ((k / (k + 1.8)) ** 0.95)
        if k % 2 == 0:
            amp *= 1.25
        harm += amp * np.sin(2 * np.pi * f * t + (k * 2.1) % (2 * np.pi))
    harm /= np.sqrt((harm ** 2).mean())

    air = gen_sfx.circular_noise(lambda f: gen_sfx.band(f, 400.0, 2500.0, order=3) *
                                 (0.5 + 0.5 * np.exp(-((f - 900.0) / 700.0) ** 2)), n)
    air /= np.sqrt((air ** 2).mean())
    air *= 1.0 + 0.08 * np.sin(2 * np.pi * f0 * t) + 0.03 * np.sin(2 * np.pi * 12.0 * t)

    sig = 0.90 * harm + 0.10 * air
    sig /= np.sqrt((sig ** 2).mean())
    sig = np.tanh(0.85 * sig) / np.tanh(0.85)
    sig *= 1.0 + 0.04 * np.sin(2 * np.pi * 3.0 * t)
    return sig / np.max(np.abs(sig)) * 0.72


def load_wav(path):
    with wave.open(path) as w:
        sr = w.getframerate()
        x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float64) / 32768.0
    return x, sr


BANDS = [(0, 60), (60, 120), (120, 300), (300, 800), (800, 2000), (2000, 6000), (6000, 12000)]


def band_percent(x, sr):
    spec = np.abs(np.fft.rfft(x)) ** 2
    f = np.fft.rfftfreq(len(x), 1.0 / sr)
    tot = spec.sum() or 1.0
    return [100.0 * spec[(f >= lo) & (f < hi)].sum() / tot for lo, hi in BANDS]


def centroid(x, sr):
    spec = np.abs(np.fft.rfft(x)) ** 2
    f = np.fft.rfftfreq(len(x), 1.0 / sr)
    return (spec * f).sum() / (spec.sum() or 1.0)


def draw(old, new, sr):
    W, H = 1180, 520
    img = Image.new("RGB", (W, H), (250, 250, 248))
    d = ImageDraw.Draw(img)
    try:
        f_title = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 26)
        f_body = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 17)
        f_small = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 15)
    except Exception:
        f_title = f_body = f_small = ImageFont.load_default()

    d.text((36, 26), "引擎循环：旧版 vs 第三版（频段能量占比）", font=f_title, fill=(26, 29, 33))
    d.text((36, 62), "旧版「闷」= 高频几乎没有；「轰」= 120 Hz 以下堆了四分之一能量", font=f_small, fill=(120, 128, 136))

    pct_old = band_percent(old, sr)
    pct_new = band_percent(new, sr)

    x0, x1 = 190, W - 190
    y = 110
    row_h = 46
    for i, (lo, hi) in enumerate(BANDS):
        yy = y + i * row_h
        d.text((36, yy + 10), "%d–%d Hz" % (lo, hi), font=f_body, fill=(60, 66, 72))
        for j, (pct, color) in enumerate(((pct_old[i], (200, 96, 78)), (pct_new[i], (58, 150, 106)))):
            by = yy + j * 16
            w = int((x1 - x0) * min(1.0, pct / 40.0))
            d.rounded_rectangle([x0, by, x0 + max(3, w), by + 12], 5, fill=color)
            d.text((x0 + max(3, w) + 8, by - 2), "%.1f%%" % pct, font=f_small, fill=(90, 96, 102))

    d.text((36, y + len(BANDS) * row_h + 18),
           "频谱重心  旧 %.0f Hz  →  新 %.0f Hz     120 Hz 以下  旧 %.1f%%  →  新 %.1f%%"
           % (centroid(old, sr), centroid(new, sr), pct_old[0] + pct_old[1], pct_new[0] + pct_new[1]),
           font=f_body, fill=(26, 29, 33))
    d.rectangle([W - 250, 96, W - 238, 108], fill=(200, 96, 78))
    d.text((W - 230, 93), "旧版", font=f_small, fill=(200, 96, 78))
    d.rectangle([W - 160, 96, W - 148, 108], fill=(58, 150, 106))
    d.text((W - 140, 93), "第三版", font=f_small, fill=(58, 150, 106))
    d.text((36, H - 26),
           "第三版：基频 72 Hz、1 次谐波压到 0.19、共振峰 220/700/1600/3200、4 ms 气门声、60 Hz 高通",
           font=f_small, fill=(120, 128, 136))
    out = os.path.join(DESKTOP, "engine_ab.png")
    img.save(out)
    print("对比图:", out)
    return pct_old, pct_new


def resample(x, rate):
    idx = np.arange(0, len(x) - 1, rate)
    return np.interp(idx, np.arange(len(x)), x)


def preview(new, sr):
    """怠速 / 中速 / 高转三档各 2 s，直接听音高和音色。"""
    parts = []
    gap = np.zeros(int(0.25 * sr))
    for rate in (0.85, 1.15, 1.50):
        parts.append(resample(new, rate))
        parts.append(gap)
    x = np.concatenate(parts)
    x = np.clip(x / (np.max(np.abs(x)) or 1.0) * 0.85, -1.0, 1.0)
    out = os.path.join(DESKTOP, "engine_preview.wav")
    with wave.open(out, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(sr)
        w.writeframes((x * 32767.0).astype("<i2").tobytes())
    print("试听:", out, "%.1fs" % (len(x) / sr))


if __name__ == "__main__":
    new, sr = load_wav(CUR)
    old = engine_v2()
    draw(old, new, sr)
    preview(new, sr)
