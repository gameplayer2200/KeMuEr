# -*- coding: utf-8 -*-
"""导出当前引擎音的三档试听（怠速 0.75 / 中速 1.15 / 高转 1.55），
省得为了听个音色去开游戏。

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


def resample(x, rate):
    idx = np.arange(0, len(x) - 1, rate)
    return np.interp(idx, np.arange(len(x)), x)


def preview(new, sr, title=""):
    """怠速 / 中速 / 高转三档各 2 s，直接听音高和音色。"""
    parts = []
    gap = np.zeros(int(0.25 * sr))
    for rate in (0.75, 1.15, 1.55):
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
    print(("试听: " + out + "  %.1fs" % (len(x) / sr)))


if __name__ == "__main__":
    x, sr = load_wav(CUR)
    preview(x, sr, "引擎三档试听：怠速 0.75 / 中速 1.15 / 高转 1.55")
