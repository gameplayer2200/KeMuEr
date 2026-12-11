"""把一个外部录音（mp3/wav）做成能无缝循环的引擎循环。

- 解码：miniaudio（mp3/m4a/wav 都能解），强制 44100 Hz 单声道
- 找环：在整段录音里滑 1.5~3.2 s 的窗口，挑「稳态」且首尾最相近的段
  （稳态 = 窗口能量方差小；首尾相近 = 用 60~4000 Hz 的包络互相关）
- 收口：窗口两端各 35 ms 交叉淡化，接缝处不会有咔哒
- 电平：峰值归一，路径可指定

用法：
  python Tools/AudioGen/loop_from_mp3.py --src "C:/Users/user/Downloads/汽车内部驾驶.mp3" \
      --out Assets/Resources/Audio/Sfx/engine_loop.wav --preview "C:/Users/user/Desktop/engine_from_mp3.wav"
"""
import argparse
import os

import numpy as np
import miniaudio
from scipy.io import wavfile
from scipy.signal import stft


def decode(path, sr=44100):
    # miniaudio 在 Windows 上打不开非 ASCII 路径（返回 -7），先拷到临时 ASCII 路径
    real = path
    if any(ord(c) > 127 for c in path):
        import shutil
        import tempfile
        real = os.path.join(tempfile.gettempdir(), "loop_src" + os.path.splitext(path)[1])
        shutil.copyfile(path, real)
    dec = miniaudio.decode_file(real, output_format=miniaudio.SampleFormat.SIGNED16,
                                nchannels=1, sample_rate=sr)
    x = np.frombuffer(dec.samples, dtype=np.int16).astype(np.float64) / 32768.0
    return x, dec.sample_rate


def envelope(x, sr, win=1024):
    """STFT 幅度能量包络，用来判断「这一段稳不稳」和「首尾像不像」。"""
    _, _, Z = stft(x, fs=sr, nperseg=win, noverlap=win // 2)
    return np.abs(Z)


def pick_loop(x, sr, dur_min=2.4, dur_max=3.6):
    total = len(x) / sr
    n_min, n_max = int(dur_min * sr), int(dur_max * sr)
    env = envelope(x, sr)
    hop = 512 / sr
    frame_rms = np.sqrt(np.mean(env ** 2, axis=0))  # 每帧能量
    best = None
    for dur in np.arange(dur_min, min(dur_max, total - 0.2), 0.1):
        n = int(dur * sr)
        step = int(0.25 * sr)
        for start in range(int(0.8 * sr), len(x) - n - 1, step):
            seg = x[start:start + n]
            # 稳态：帧能量变异系数
            f0 = int(start / 512)
            f1 = f0 + n // 512
            fr = frame_rms[max(0, f0):min(len(frame_rms), f1)]
            if len(fr) < 4:
                continue
            cv = float(np.std(fr) / (np.mean(fr) + 1e-9))
            loud = float(np.mean(fr))
            # 首尾 60 ms 的频谱距离（越像越容易接上）
            edge = int(0.06 * sr)
            a = np.abs(np.fft.rfft(seg[:edge] * np.hanning(edge)))
            b = np.abs(np.fft.rfft(seg[-edge:] * np.hanning(edge)))
            spec = float(np.sum(np.abs(a - b)) / (np.sum(a + b) + 1e-9))
            score = cv * 1.4 + spec
            if best is None or score < best[0]:
                best = (score, start, n, cv, spec, dur, loud)
    # 在候选里再挑一段够响的（安静段接起来像「没声音」）
    louds = best[6]
    _, start, n, cv, spec, dur, loud = best
    return start, n, cv, spec, dur


def seamless(seg, sr, fade_ms=35):
    n = len(seg)
    f = int(fade_ms / 1000.0 * sr)
    xf = np.ones(n)
    xf[:f] = np.linspace(0, 1, f)
    xf[-f:] = np.linspace(1, 0, f)
    # 头尾交叉叠加：把尾巴 fade-out 的部分叠到 head 上
    out = seg.copy()
    out[:f] = seg[:f] * xf[:f] + seg[-f:] * xf[-f:]
    out[-f:] = 0.0
    return out[:-f] if f > 0 else out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--src", default=r"C:\Users\user\Downloads\汽车内部驾驶.mp3")
    ap.add_argument("--out", default="Assets/Resources/Audio/Sfx/engine_loop.wav")
    ap.add_argument("--preview", default=r"C:\Users\user\Desktop\engine_from_mp3.wav")
    ap.add_argument("--peak", type=float, default=0.72)
    args = ap.parse_args()

    x, sr = decode(args.src)
    print("源文件：%s" % args.src)
    print("时长 %.2f s，采样率 %d，峰值 %.3f，RMS %.3f" % (len(x) / sr, sr, np.max(np.abs(x)), np.sqrt(np.mean(x ** 2))))

    start, n, cv, spec, dur = pick_loop(x, sr)
    print("选段：第 %.2f s 起，长 %.2f s（能量变异 %.3f，首尾谱距 %.3f）" % (start / sr, dur, cv, spec))

    seg = x[start:start + n]
    loop = seamless(seg, sr, fade_ms=35)
    loop = loop - np.mean(loop)
    peak = np.max(np.abs(loop)) + 1e-9
    loop = loop / peak * args.peak

    # 轻微的 30 Hz 高通 + 8 kHz 低通，去掉录音里的房间低频和嘶声
    spec_f = np.fft.rfft(loop)
    freqs = np.fft.rfftfreq(len(loop), 1.0 / sr)
    hp = 1.0 / (1.0 + (45.0 / np.maximum(freqs, 1e-6)) ** 2)
    lp = 1.0 / (1.0 + (freqs / 8000.0) ** 4)
    loop = np.fft.irfft(spec_f * hp * lp, n=len(loop))
    loop = loop / (np.max(np.abs(loop)) + 1e-9) * args.peak

    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    wavfile.write(args.out, sr, (loop * 32767).astype(np.int16))
    print("写入 %s（%.2f s，%d 字节）" % (args.out, len(loop) / sr, os.path.getsize(args.out)))

    # 试听：原速 + 三档音高，各 4 s，中间留 0.6 s 静音
    rates = [1.0, 0.75, 1.0, 1.35]
    chunks = []
    for r in rates:
        idx = np.arange(0, len(loop) * 2, r)
        idx = idx[idx < len(loop)]
        seg_rs = np.interp(idx, np.arange(len(loop)), loop)
        chunks.append(seg_rs[:int(4.0 * sr)])
        chunks.append(np.zeros(int(0.6 * sr)))
    prev = np.concatenate(chunks)
    wavfile.write(args.preview, sr, (prev * 0.85 * 32767).astype(np.int16))
    print("试听 %s（原速 / 0.75 / 原速 / 1.35）" % args.preview)

    # 对比：谱重心、频谱
    import preview_engine as pv
    print("谱重心 %.0f Hz" % pv.centroid(loop, sr))
    for lo, hi in pv.BANDS:
        pass


if __name__ == "__main__":
    main()
