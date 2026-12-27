"""合成で作る効果音（ロケットの轟音・射撃音）を assets/sounds/synth/ に書き出す。
  python tools/sound/synth.py            （numpy だけを使う）"""
import os
import sys
import wave
import numpy as np

RATE = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "assets", "sounds", "synth")


def band(signal, low, high, soft=0.35):
    """low〜high Hz だけを通す（端は1オクターブの soft 倍でなだらかに落とす）"""
    spectrum = np.fft.rfft(signal)
    f = np.maximum(np.fft.rfftfreq(len(signal), 1 / RATE), 1e-3)
    gain = 1 / (1 + (low / f) ** (2 / soft)) / (1 + (f / high) ** (2 / soft))
    return np.fft.irfft(spectrum * gain, len(signal))


def unit(signal):
    return signal / (np.max(np.abs(signal)) + 1e-9)


def level(signal):
    """実効値を1に揃える"""
    return signal / (np.sqrt(np.mean(signal ** 2)) + 1e-9)


def save(name, signal, peak=0.95):
    data = (unit(signal) * peak * 32767).astype("<i2")
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes(data.tobytes())
    print("SOUND", name, f"{len(signal) / RATE:.2f}s")


def rocket(seconds=9.0, seed=7):
    """ロケットエンジン: 腹に響く低音が「ゴゴゴ」と脈打ち、燃焼の荒い音と爆ぜる音が乗る"""
    rng = np.random.default_rng(seed)
    n = int(RATE * seconds)
    t = np.arange(n) / RATE
    noise = lambda: rng.standard_normal(n)
    # 脈動: 毎秒およそ11回。間隔も強さも揺らして、機械的な繰り返しに聞こえないようにする
    speed = 11 + 1.6 * level(band(noise(), .2, 1.5))
    phase = np.cumsum(speed) / RATE
    beat = (.5 + .5 * np.cos(2 * np.pi * phase)) ** 1.6
    beat *= 1 + .25 * np.clip(level(band(noise(), .5, 5)), -2, 2)
    # 低音（小さなスピーカーでも聞こえるよう、歪ませて倍音を足す）
    low = level(band(noise(), 32, 120))
    low = np.tanh(low * 1.5) * (.38 + .95 * beat)
    # 燃焼の荒い音。脈動に合わせてうねらせる
    body = level(band(noise(), 130, 800)) * (.32 + .95 * beat)
    hiss = level(band(noise(), 900, 4200)) * (.7 + .3 * beat)
    # 爆ぜる音（まばらな強い破裂）
    hits = (rng.random(n) < 38 / RATE) * rng.exponential(1, n)
    decay = np.exp(-np.arange(int(RATE * .03)) / (RATE * .006))
    crackle = np.convolve(hits, decay)[:n] * noise()
    crackle = level(band(crackle, 250, 2600))
    out = 1.0 * low + .5 * body + .09 * hiss + .17 * crackle
    out = np.tanh(out * .6)
    out *= np.minimum(1, t / .05) * np.minimum(1, (seconds - t) / .4)
    return out


def shot(seed, pitch=1.0):
    """射撃: 重い打撃「ドッ」＋鋭い破裂音＋短い爆風。高さが滑り落ちる「ピュン」は入れない"""
    rng = np.random.default_rng(seed)
    n = int(RATE * .3)
    t = np.arange(n) / RATE
    noise = lambda: rng.standard_normal(n)
    # 打撃: 一瞬で低くなって沈む（音程として聞こえないほど速い）
    freq = pitch * (92 + 330 * np.exp(-t / .010))
    thump = np.sin(2 * np.pi * np.cumsum(freq) / RATE) * np.exp(-t / .032)
    thump = np.tanh(thump * 3.6)
    # 破裂音
    crack = unit(band(noise(), 1500, 9000)) * np.exp(-t / .011)
    # 爆風
    blast = unit(band(noise(), 420 * pitch, 2200 * pitch)) * np.exp(-t / .038)
    # 余韻（低く短く残る）
    tail = unit(band(noise(), 220, 900)) * np.exp(-t / .07) * np.minimum(1, t / .012)
    out = np.tanh((.62 * thump + 1.5 * crack + 1.7 * blast + .55 * tail) * 1.4)
    out *= np.minimum(1, t / .0004) * np.clip((.3 - t) / .06, 0, 1)
    return out


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    save("rocket_engine", rocket())
    for i, pitch in enumerate((1.0, .94, 1.07, .9)):
        save(f"shot_{i}", shot(40 + i, pitch), .55)
    sys.exit(0)
