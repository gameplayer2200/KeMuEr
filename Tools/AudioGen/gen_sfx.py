# -*- coding: utf-8 -*-
"""合成科目二项目需要的车辆音效，输出到 Assets/Resources/Audio/Sfx。

全部程序化合成，不依赖任何外部素材，避免版权问题。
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
    """小排量汽油机（教练车）的行驶音，2 秒无缝循环。第三版：提亮、去轰。

    用户反馈两版都「闷」「轰」，所以这版按「闷=没有高频、轰=低频堆太厚」两头一起改：

      - 基频抬到 72 Hz（2 秒 144 个周期，整数），播放音高收窄到 0.85~1.50
        → 怠速点火频率 61 Hz、最高 108 Hz（约 1200~3200 rpm 的教练车）
      - 1 次谐波单独压到 0.19 倍：低音鼓一样的「轰」基本来自基频，
        真正给「汽油机」音色的是 2~8 次谐波（144~576 Hz）
      - 四个共振峰搬到 220 / 700 / 1600 / 3200 Hz，前两个宽、后两个窄：
        旧的 370 Hz 单一窄峰是「闷罐」的来源
      - 加「气门声」：每次点火 4 ms 的 1.5~7 kHz 衰减噪声，电平 0.10，
        这一层几乎不增加低频，但会把整体从闷变脆
      - 气流噪声抬到 300~4000 Hz、电平 0.14
      - 最后 60 Hz 高通 + 轻微软削波，把 60 Hz 以下的次低频直接砍掉

    目标是频谱重心落在 450~650 Hz、120 Hz 以下低于 12%、2 kHz 以上超过 8%。
    """
    n = 2 * SR
    t = np.arange(n) / SR
    f0 = 72.0                       # 2 秒窗口正好 144 个周期，循环无缝

    def formant(f):
        return (1.0
                + 0.90 * np.exp(-((f - 220.0) / 260.0) ** 2)
                + 0.55 * np.exp(-((f - 700.0) / 420.0) ** 2)
                + 0.32 * np.exp(-((f - 1600.0) / 600.0) ** 2)
                + 0.20 * np.exp(-((f - 3200.0) / 900.0) ** 2))

    harm = np.zeros_like(t)
    for k in range(1, 26):
        f = k * f0
        if f > 8000.0:
            break
        # 低阶单独压：k=1 只有 0.19，k=2 以上迅速回到正常
        base = formant(f) / (k ** 0.72)
        base *= (k / (k + 2.6)) ** 1.35
        if k % 2 == 0:
            base *= 1.15                       # 四缸四冲程：每转两次点火，偶次更重
        harm += base * np.sin(2 * np.pi * f * t + (k * 2.1) % (2 * np.pi))
    harm /= np.sqrt((harm ** 2).mean())

    # 气流声：宽带，带一点转速起伏
    air = circular_noise(lambda f: band(f, 300.0, 4000.0, order=3) *
                         (0.55 + 0.45 * np.exp(-((f - 1100.0) / 1200.0) ** 2)), n)
    air /= np.sqrt((air ** 2).mean())
    flutter = 1.0 + 0.07 * np.sin(2 * np.pi * f0 * t) + 0.03 * np.sin(2 * np.pi * 12.0 * t)
    air *= flutter

    # 气门/机械「嗒」：每个点火周期一次 4 ms 衰减噪声，再带通到 1.5~7 kHz
    tick_n = np.arange(n) / SR
    period = 1.0 / f0
    phase = np.mod(tick_n, period)
    env = np.exp(-phase / 0.004)
    tick = rng.normal(0, 1, n) * env
    tick = fft_filter(tick, lo=1500.0, hi=7000.0, order=2)
    tick /= np.sqrt((tick ** 2).mean())

    sig = 0.86 * harm + 0.14 * air + 0.10 * tick
    sig /= np.sqrt((sig ** 2).mean())

    # 存在感搁架：1~5 kHz 抬一点、200~300 Hz 的「罐子味」压一点
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    shape = (1.0 + 0.55 * np.exp(-((freqs - 2600.0) / 1600.0) ** 2)
             - 0.22 * np.exp(-((freqs - 250.0) / 180.0) ** 2))
    sig = np.fft.irfft(np.fft.rfft(sig) * shape, n)

    sig = fft_filter(sig, lo=60.0, order=2)              # 砍掉 60 Hz 以下的次低频
    sig /= np.sqrt((sig ** 2).mean())
    sig = np.tanh(0.55 * sig) / np.tanh(0.55)            # 只留一点排气毛边，别削出方波
    sig *= 1.0 + 0.02 * np.sin(2 * np.pi * 3.0 * t)
    save("engine_loop.wav", sig, peak_out=0.70)


def engine_sport_loop():
    """跑车引擎音，2 秒无缝循环（第四份素材，和教练车那版并存，可切换）。

    教练车那版要「像」，这版要「好听」：点火频率抬到 96 Hz 起步（怠速约 2900 rpm），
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
    save("engine_sport_loop.wav", sig, peak_out=0.72)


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


if __name__ == "__main__":
    engine_loop()
    engine_sport_loop()
    wind_loop()
    skid_loop()
    brake_loop()
    impact()
    cone_hit()
    gear_shift()
    handbrake()
    reverse_beep()
    horn()
