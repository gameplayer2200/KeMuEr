# -*- coding: utf-8 -*-
"""合成科目二项目需要的车辆音效，输出到 Assets/Resources/Audio/Sfx。

除 engine_loop 外全部程序化合成，不依赖外部素材。
engine_loop.wav 现在是外部素材（汽车内部驾驶.mp3 → Tools/AudioGen/loop_from_mp3.py），
默认不动它；确实要回到合成版时设环境变量 REGEN_ENGINE=1 再跑。
运行： python Tools/AudioGen/gen_sfx.py
"""
import os
import wave

import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))),
                   "Assets", "Resources", "Audio", "Sfx")
rng = np.random.default_rng(20261119)


def save(name, x, sr=SR, peak_out=0.85):
    os.makedirs(OUT, exist_ok=True)
    x = np.asarray(x, dtype=np.float64)
    peak = np.max(np.abs(x)) or 1.0
    x = np.clip(x / peak * peak_out, -1.0, 1.0)
    data = (x * 32767.0).astype("<i2")
    with wave.open(os.path.join(OUT, name), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(sr)
        w.writeframes(data.tobytes())
    print("%-22s %5.2fs  %6d B" % (name, len(x) / sr, data.nbytes))


def fft_filter(x, lo=None, hi=None, order=2):
    """在频域做零相位滤波；循环素材也适用（循环卷积）。"""
    n = len(x)
    spec = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    mask = np.ones_like(freqs)
    if lo is not None:
        mask *= 1.0 / (1.0 + (lo / np.maximum(freqs, 1e-6)) ** (2 * order))
    if hi is not None:
        mask *= 1.0 / (1.0 + (freqs / hi) ** (2 * order))
    return np.fft.irfft(spec * mask, n)


def loopify(x, xfade=0.06):
    """把尾巴淡入头部，得到无缝循环。"""
    n = int(xfade * SR)
    if n <= 0 or n * 2 >= len(x):
        return x
    head = x[:n].copy()
    tail = x[-n:].copy()
    ramp = np.linspace(0.0, 1.0, n)
    x = x[:-n]
    x[:n] = head * ramp + tail * (1.0 - ramp)
    return x


def band(freqs, lo, hi, order=2):
    """零相位带通形状（频域掩码），用于造噪声。"""
    lo = np.maximum(lo, 1e-6)
    return (1.0 / (1.0 + (lo / np.maximum(freqs, 1e-6)) ** (2 * order)) *
            1.0 / (1.0 + (freqs / hi) ** (2 * order)))


def circular_noise(shape, n):
    """在 n 点窗口上天然周期（循环）的噪声：频域造谱，逆变换回时域。

    普通噪声首尾不接，循环播放时循环点会「咔」一下；这样造出来的噪声
    整个窗口就是一个周期，不需要交叉淡化。
    """
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    spec = np.fft.rfft(rng.normal(0, 1, n)) * shape(freqs)
    return np.fft.irfft(spec, n)


def engine_loop():
    """引擎音，2 秒无缝循环。

    只保留这一版：点火频率 96 Hz 起步（怠速约 2900 rpm），
    谐波一直排到 12 kHz，再加两层摩托车式的颗粒：
      - 2~6 次谐波的窄峰（排气主管），9 kHz 附近一层「金属哨音」当亮片
      - 不平衡点火的 growl：f0/2 的幅度调制，深度 0.16，给「突」的粗粒
      - 每 4 个点火周期一次 25 ms 的排气爆音（200~1500 Hz），像收油的爆燃
      - 最后的软削波更狠（tanh 1.15），让波形边缘更硬
    实测重心约 1.1~1.3 kHz，120 Hz 以下 3% 左右。
    """
    n = 2 * SR
    t = np.arange(n) / SR
    f0 = 96.0

    def formant(f):
        return (1.0
                + 0.60 * np.exp(-((f - 320.0) / 240.0) ** 2)
                + 0.95 * np.exp(-((f - 900.0) / 380.0) ** 2)
                + 0.75 * np.exp(-((f - 2400.0) / 700.0) ** 2)
                + 0.55 * np.exp(-((f - 5200.0) / 1400.0) ** 2)
                + 0.28 * np.exp(-((f - 9000.0) / 2200.0) ** 2))

    harm = np.zeros_like(t)
    for k in range(1, 130):
        f = k * f0
        if f > 16000.0:
            break
        amp = formant(f) / (k ** 0.55) * ((k / (k + 1.2)) ** 0.5)
        if 2 <= k <= 6:
            amp *= 1.35                       # 排气主管：2~6 阶
        harm += amp * np.sin(2 * np.pi * f * t + (k * 1.7) % (2 * np.pi))
    harm /= np.sqrt((harm ** 2).mean())

    # 不平衡点火的 growl：f0/2 的幅度调制 + 一点点随机拍
    growl = 1.0 + 0.16 * np.sin(2 * np.pi * (f0 * 0.5) * t) + 0.05 * np.sin(2 * np.pi * 7.0 * t)
    harm *= growl

    # 进气噪声：800~6500 Hz，随点火频率轻微起伏
    air = circular_noise(lambda f: band(f, 800.0, 6500.0, order=2) *
                         (0.6 + 0.4 * np.exp(-((f - 2200.0) / 1800.0) ** 2)), n)
    air /= np.sqrt((air ** 2).mean())
    air *= 1.0 + 0.12 * np.sin(2 * np.pi * f0 * t)

    # 排气爆音：每 4 个周期一响，25 ms 衰减，带通 200~1500 Hz
    period = 1.0 / f0
    phase = np.mod(np.arange(n) / SR, period * 4.0)
    pop_env = np.exp(-phase / 0.025)
    pop = rng.normal(0, 1, n) * pop_env
    pop = fft_filter(pop, lo=200.0, hi=1500.0, order=2)
    pop /= np.sqrt((pop ** 2).mean())

    sig = 0.82 * harm + 0.13 * air + 0.09 * pop
    sig /= np.sqrt((sig ** 2).mean())

    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    shape = (1.0 + 0.45 * np.exp(-((freqs - 5500.0) / 2600.0) ** 2)
             - 0.18 * np.exp(-((freqs - 180.0) / 140.0) ** 2))
    sig = np.fft.irfft(np.fft.rfft(sig) * shape, n)

    sig = fft_filter(sig, lo=70.0, order=2)
    sig /= np.sqrt((sig ** 2).mean())
    sig = np.tanh(1.15 * sig) / np.tanh(1.15)
    sig *= 1.0 + 0.02 * np.sin(2 * np.pi * 5.0 * t)
    save("engine_loop.wav", sig, peak_out=0.72)


def wind_loop():
    t = np.arange(2 * SR) / SR
    x = fft_filter(rng.normal(0, 1, 2 * SR), lo=60, hi=700)
    x *= 0.75 + 0.25 * np.sin(2 * np.pi * 0.5 * t)   # 0.5 Hz，2 秒整数周期
    save("wind_loop.wav", loopify(x))


def skid_loop():
    t = np.arange(SR) / SR
    tone = (0.55 * np.sin(2 * np.pi * 1150 * t) +
            0.22 * np.sin(2 * np.pi * 2300 * t + 0.6) +
            0.10 * np.sin(2 * np.pi * 3450 * t + 1.1))
    noise = fft_filter(rng.normal(0, 1, SR), lo=800, hi=1900)
    body = 0.45 * tone + 0.55 * noise
    am = 0.70 + 0.30 * np.sin(2 * np.pi * 7.0 * t)     # 7 Hz 抖动
    body *= am * (0.85 + 0.15 * np.sin(2 * np.pi * 3.0 * t + 0.9))
    save("skid_loop.wav", loopify(body))


def brake_loop():
    t = np.arange(SR) / SR
    x = fft_filter(rng.normal(0, 1, SR), lo=1800, hi=7500)
    x *= 0.8 + 0.2 * np.sin(2 * np.pi * 3.0 * t)
    save("brake_loop.wav", loopify(x) * 0.55)


def impact():
    n = int(0.38 * SR)
    t = np.arange(n) / SR
    thump = 0.95 * np.sin(2 * np.pi * 72 * t) * np.exp(-t * 15.0)
    crunch = fft_filter(rng.normal(0, 1, n), lo=250, hi=3200) * np.exp(-t * 26.0)
    x = thump * 0.9 + crunch * 0.8
    save("impact.wav", x)


def cone_hit():
    n = int(0.28 * SR)
    t = np.arange(n) / SR
    click = fft_filter(rng.normal(0, 1, n), lo=900, hi=6000) * np.exp(-t * 120.0)
    r1 = 0.6 * np.sin(2 * np.pi * 470 * t) * np.exp(-t * 26.0)
    r2 = 0.3 * np.sin(2 * np.pi * 1320 * t + 0.4) * np.exp(-t * 40.0)
    save("cone_hit.wav", click * 0.7 + r1 + r2)


def gear_shift():
    n = int(0.17 * SR)
    t = np.arange(n) / SR
    click = fft_filter(rng.normal(0, 1, n), lo=1400, hi=5200) * np.exp(-t * 110.0)
    thud = 0.7 * np.sin(2 * np.pi * 108 * t) * np.exp(-t * 34.0)
    gate = np.zeros(n)
    gate[int(0.045 * SR):] = 1.0       # 第二段：卡入
    click2 = fft_filter(rng.normal(0, 1, n), lo=900, hi=3800) * np.exp(-np.maximum(t - 0.045, 0) * 150.0) * gate
    save("gear_shift.wav", click * 0.8 + thud * 0.9 + click2 * 0.5)


def handbrake():
    n = int(0.55 * SR)
    t = np.arange(n) / SR
    x = np.zeros(n)
    for i in range(7):
        t0 = 0.01 + i * 0.07
        pass_click = fft_filter(rng.normal(0, 1, n), lo=2200, hi=6500)
        x += pass_click * np.exp(-np.maximum(t - t0, 0) * 150.0) * (t >= t0)
        x += 0.25 * np.sin(2 * np.pi * 3100 * t + i) * np.exp(-np.maximum(t - t0, 0) * 90.0) * (t >= t0)
    save("handbrake.wav", x)


def reverse_beep():
    n = int(0.26 * SR)
    t = np.arange(n) / SR
    x = np.sin(2 * np.pi * 960 * t)
    fade = min(int(0.012 * SR), n // 2)
    env = np.ones(n)
    env[:fade] = np.linspace(0, 1, fade)
    env[-fade:] = np.linspace(1, 0, fade)
    save("reverse_beep.wav", x * env)


def horn():
    n = int(0.55 * SR)
    t = np.arange(n) / SR
    x = (np.sin(2 * np.pi * 392 * t) + 0.6 * np.sin(2 * np.pi * 494 * t) +
         0.35 * np.sin(2 * np.pi * 784 * t))
    env = np.minimum(1.0, np.minimum(t * 40.0, (0.55 - t) * 30.0).clip(0, 1))
    save("horn.wav", x * env)


def should_regen_engine():
    import sys
    if os.environ.get("REGEN_ENGINE") == "1":
        return True
    path = os.path.join(OUT, "engine_loop.wav")
    if not os.path.exists(path):
        return True
    print("跳过 engine_loop.wav：现在是外部素材（见 音频系统说明.md）；要合成版设 REGEN_ENGINE=1", file=sys.stderr)
    return False


if __name__ == "__main__":
    if should_regen_engine():
        engine_loop()
    wind_loop()
    skid_loop()
    brake_loop()
    impact()
    cone_hit()
    gear_shift()
    handbrake()
    reverse_beep()
    horn()
