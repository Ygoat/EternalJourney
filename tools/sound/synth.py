"""合成で作る効果音（射撃・照射・命中・ロケットの轟音）を assets/sounds/synth/ に書き出す。
  pip install numpy soundfile
  python tools/sound/synth.py            （rocket を付けると、出撃ムービーの轟音も作り直す）"""
import os
import sys
import wave
import numpy as np
import soundfile as sf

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


def steady(signal, window=.12, amount=.75):
    """音の強さの偶然のむらをならす（低い雑音はそのままだと途切れて聞こえる）"""
    size = int(RATE * window)
    power = np.convolve(np.pad(signal ** 2, size, mode="wrap"), np.hanning(size) / np.hanning(size).sum(), "same")
    return level(signal / np.maximum(power[size:-size], 1e-9) ** (amount / 2))


def rocket(seconds=9.0, seed=7):
    """ロケットエンジン: 途切れない低い轟音に、燃焼の荒い音と爆ぜる音が乗る。
    強さを周期的に上下させるとヘリコプターの羽音に聞こえるので、うねりは不規則で浅くする"""
    rng = np.random.default_rng(seed)
    n = int(RATE * seconds)
    t = np.arange(n) / RATE
    noise = lambda: rng.standard_normal(n)
    # うねり: 決まった周期を持たない、ゆっくりした揺れと細かい震え
    swell = lambda depth: 1 + depth * np.clip(level(band(noise(), .3, 2)) + .6 * level(band(noise(), 4, 24)), -2, 2)
    # 低音（小さなスピーカーでも聞こえるよう、歪ませて倍音を足す）。帯を広くとって音のうなりを防ぐ
    low = np.tanh(steady(band(noise(), 30, 170)) * 1.5) * swell(.13)
    # 燃焼の荒い音
    body = steady(band(noise(), 130, 800)) * swell(.15)
    hiss = level(band(noise(), 900, 4200)) * swell(.10)
    # 爆ぜる音（まばらな強い破裂）
    hits = (rng.random(n) < 70 / RATE) * rng.exponential(1, n)
    decay = np.exp(-np.arange(int(RATE * .03)) / (RATE * .006))
    crackle = np.convolve(hits, decay)[:n] * noise()
    crackle = level(band(crackle, 250, 2600))
    out = 1.0 * low + .55 * body + .10 * hiss + .12 * crackle
    out = np.tanh(out * .6)
    out *= np.minimum(1, t / .05) * np.minimum(1, (seconds - t) / .4)
    return out


def source(name):
    """素材集の音（assets/sounds/impact/）。合成した音に質感として重ねる"""
    data, rate = sf.read(os.path.join(OUT, "..", "impact", name + ".ogg"), always_2d=True)
    mono = data.mean(1)
    mono = mono[np.argmax(np.abs(mono) > .04):]          # 頭の無音を詰めて、出だしを揃える
    return unit(np.interp(np.arange(0, len(mono), rate / RATE), np.arange(len(mono)), mono))


def fit(signal, n):
    return np.pad(signal[:n], (0, max(0, n - len(signal))))


def drop(t, high, low, speed, decay, drive):
    """打撃: 一瞬で低くなって沈む。強く歪ませて倍音を足し、小さなスピーカーでも重さが伝わるようにする"""
    wave_ = np.sin(2 * np.pi * np.cumsum(low + (high - low) * np.exp(-t / speed)) / RATE)
    return np.tanh(wave_ * np.exp(-t / decay) * drive) / np.tanh(drive)


def burst(rng, t, low, high, decay, attack=.0004):
    """破裂音・爆風: 帯を絞った雑音が、すぐに消える"""
    return .5 * level(band(rng.standard_normal(len(t)), low, high)) * np.exp(-t / decay) * np.minimum(1, t / attack)


def space(signal, echoes):
    """壁からの跳ね返り。短い音に奥行きを足す"""
    out = signal.copy()
    for delay, gain in echoes:
        k = int(RATE * delay)
        out[k:] += band(signal, 90, 2600)[:-k] * gain
    return out


def close(signal, t, drive=1.0):
    """全体を軽く歪ませて密度を上げ、終わりをなめらかに消す"""
    return np.tanh(signal * drive) * np.minimum(1, t / .0003) * np.clip((t[-1] - t) / .05, 0, 1)


def clock(seconds):
    return np.arange(int(RATE * seconds)) / RATE


def afterglow(rng, signal, t, seconds, gain, low=140, dark=1100):
    """余韻: 広い所で撃ったような残響。連射の合間を埋めず、撃ち終わりに尾を引く程度に小さく重ねる。
    seconds は 60dB 下がるまでの時間、gain は元の音に対する余韻の大きさ、low と dark は余韻の下限と上限(Hz)"""
    room = level(band(rng.standard_normal(len(t)), low, dark)) * np.exp(-6.9 * t / seconds) * np.minimum(1, t / .012)
    size = 2 * len(t)
    wet = np.fft.irfft(np.fft.rfft(signal, size) * np.fft.rfft(room, size), size)[:len(t)]
    return signal + unit(wet) * np.max(np.abs(signal)) * gain


def shot_normal(seed, pitch):
    """通常弾「バッ」: 機関銃の1発。1秒に約12発鳴って「ババババ」とつながる。
    高さのある低音（正弦波）を使うと太鼓に聞こえるので、火薬の破裂も重さもすべて雑音で作り、次の弾までに鳴りやませる"""
    rng, t = np.random.default_rng(seed), clock(.50)
    out = (1.5 * burst(rng, t, 1800, 7500, .006) + 2.3 * burst(rng, t, 480 * pitch, 1700 * pitch, .017)
           + 1.7 * burst(rng, t, 90 * pitch, 420 * pitch, .021))
    k = int(RATE * .034)                                 # 遊底が戻る小さな金属音
    out[k:] += .22 * burst(rng, t, 2200, 5200, .005)[:-k]
    return close(afterglow(rng, out, t, .55, .10), t, 1.5)


def shot_penetrate(seed, pitch):
    """貫通弾「ダッ」: 大口径の機関銃。鋭く裂ける音と、通常弾より低く重い胴鳴り"""
    rng, t = np.random.default_rng(seed), clock(.60)
    out = (1.9 * burst(rng, t, 2400, 10000, .008) + 2.0 * burst(rng, t, 330 * pitch, 1200 * pitch, .021)
           + 2.0 * burst(rng, t, 80 * pitch, 330 * pitch, .025))
    return close(afterglow(rng, out, t, .70, .11, 140, 1600), t, 1.5)


def shot_scatter(seed, pitch):
    """拡散弾「ズバッ」: 散弾銃。わずかにずれた破裂が重なって、横に広がる"""
    rng, t = np.random.default_rng(seed), clock(.80)
    out = np.zeros(len(t))
    for delay, gain in ((0, 1), (.006, .8), (.013, .7), (.022, .55), (.033, .4)):
        k = int(RATE * delay)
        out[k:] += gain * (1.1 * burst(rng, t, 1300, 7000, .008) + 1.5 * burst(rng, t, 350 * pitch, 1500 * pitch, .022))[:len(t) - k]
    out += 2.2 * burst(rng, t, 75 * pitch, 340 * pitch, .045)
    return close(afterglow(rng, out, t, .95, .14), t, 1.4)


def shot_explosion(seed, pitch):
    """爆発弾「ドガァンッ」: 1秒に1発の大砲。低い爆風と、荒く割れる破裂。余韻もいちばん長い"""
    rng, t = np.random.default_rng(seed), clock(1.50)
    grain = np.repeat(rng.uniform(.25, 1, len(t) // 260 + 1), 260)[:len(t)]
    out = (1.4 * burst(rng, t, 1000, 5200, .016) + 2.0 * burst(rng, t, 260 * pitch, 1100 * pitch, .060) * grain
           + 2.6 * burst(rng, t, 45 * pitch, 260 * pitch, .100, .002))
    return close(afterglow(rng, out, t, 1.6, .20, 90, 700), t, 1.5)


def hit(seed, pitch):
    """弾の命中「ドガッ」: 重い打撃と、装甲がひしゃげる音"""
    rng, t = np.random.default_rng(seed), clock(.34)
    # 装甲の響き（割り切れない高さの組。短く切って、鐘に聞こえないようにする）
    plate = sum(np.sin(2 * np.pi * f * pitch * t + rng.uniform(0, 6)) * g * np.exp(-t / d)
                for f, g, d in ((287, 1, .05), (463, .8, .04), (791, .6, .028), (1243, .45, .02), (1907, .3, .014)))
    # ひしゃげる音（粒の粗い雑音）
    grain = np.repeat(rng.uniform(.15, 1, len(t) // 180 + 1), 180)[:len(t)]
    crunch = burst(rng, t, 240 * pitch, 1500 * pitch, .042) * grain
    out = (.80 * drop(t, 270 * pitch, 76 * pitch, .015, .040, 3.0) + 1.3 * burst(rng, t, 1900, 6500, .009)
           + 1.9 * crunch + .34 * unit(plate) + .35 * fit(source(f"footstep_snow_00{seed % 5}"), len(t)))
    return close(space(out, ((.029, .2), (.057, .12))), t, 1.3)


def sizzle(seed, pitch):
    """照射の命中「ジュッ」: 焼ける音。細かく続くので軽くする"""
    rng, t = np.random.default_rng(seed), clock(.16)
    grain = (rng.random(len(t)) < 900 / RATE) * rng.exponential(1, len(t))
    pops = np.convolve(grain, np.exp(-np.arange(200) / 40))[:len(t)] * rng.standard_normal(len(t))
    out = unit(band(pops, 700 * pitch, 5200 * pitch)) * np.exp(-t / .045) + .16 * drop(t, 240, 130, .01, .018, 2)
    return close(out * np.minimum(1, t / .003), t)


def looped(seconds, seed):
    """継ぎ目のない音の下ごしらえ（band は端がつながるので、ここから作った雑音はそのまま繰り返せる）"""
    rng = np.random.default_rng(seed)
    t = clock(seconds)
    swell = lambda low, high, depth: 1 + depth * np.clip(level(band(rng.standard_normal(len(t)), low, high)), -2, 2)
    noise = lambda low, high: level(band(rng.standard_normal(len(t)), low, high))
    return t, noise, swell


def hum(t, notes):
    """ビームの芯。高さは曲の調を選ばないラ（A）とミ（E）だけ。0.5Hz の倍数にして2秒でつながるようにする"""
    out = np.zeros(len(t))
    for f, gain in notes:
        for detune, side in ((-.5, 1), (0, 1.2), (.5, 1)):
            for k in range(1, 12):
                out += np.sin(2 * np.pi * (f * k + detune * k) * t + k * k) * gain * side / k ** 1.25
    return level(out)


def beam_laser():
    """レーザー「ビィィ」"""
    t, noise, swell = looped(2, 61)
    out = band(hum(t, ((110, 1), (220, .7), (165, .35))), 120, 2600) * swell(3, 18, .12) + .22 * noise(2600, 7500) * swell(20, 60, .4)
    return np.tanh(out * .8)


def beam_piercing():
    """貫通レーザー「ヴゥゥン」: 低く太い"""
    t, noise, swell = looped(2, 62)
    out = band(hum(t, ((55, 1), (110, .9), (220, .5), (330, .3))), 70, 3200) * swell(2, 12, .14) + .28 * noise(1800, 6500) * swell(20, 60, .45)
    return np.tanh(out * .9)


def beam_flame():
    """火炎「ゴォォ」: 低い燃焼と、爆ぜる粒"""
    t, noise, swell = looped(3, 63)
    out = 1.0 * noise(60, 320) * swell(1, 7, .22) + .6 * noise(320, 1500) * swell(4, 22, .35) + .16 * noise(1500, 6000) * swell(10, 45, .7)
    return np.tanh(out * .75)


def beam_cold():
    """冷気「シュゴォ」: 高い噴流と、凍る粒のきらめき"""
    t, noise, swell = looped(3, 64)
    out = .8 * noise(700, 2600) * swell(1, 6, .18) + .55 * noise(2600, 8000) * swell(5, 25, .3) + .5 * noise(110, 380)
    return np.tanh(out * .7)


def start_laser(seed, high):
    """照射の始まり「ビシュッ」: 力が集まって放たれる"""
    rng, t = np.random.default_rng(seed), clock(.26)
    core = np.sin(2 * np.pi * np.cumsum(high * (.35 + .65 * np.minimum(1, t / .035))) / RATE + 2.5 * np.sin(2 * np.pi * 110 * t))
    out = .6 * core * np.exp(-t / .06) + 1.3 * burst(rng, t, 1500, 8000, .028, .002) + .4 * drop(t, 320, 100, .012, .030, 2.4)
    return close(out, t, 1.1)


def start_flame():
    """着火「ボウッ」"""
    rng, t = np.random.default_rng(73), clock(.42)
    out = .6 * drop(t, 190, 66, .03, .06, 2.4) + 1.5 * burst(rng, t, 140, 1100, .12, .018) + .8 * burst(rng, t, 900, 4500, .07, .01)
    return close(out, t, 1.1)


def start_cold():
    """噴射の始まり「プシュッ」"""
    rng, t = np.random.default_rng(74), clock(.32)
    out = 1.5 * burst(rng, t, 1400, 8000, .07, .004) + .3 * drop(t, 260, 110, .012, .024, 2.2) + .8 * burst(rng, t, 300, 1200, .06, .006)
    return close(out, t, 1.1)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    if "rocket" in sys.argv:                             # 出撃ムービーの轟音は、指定したときだけ作り直す
        save("rocket_engine", rocket(), .78)
    for make in (shot_normal, shot_penetrate, shot_scatter, shot_explosion):
        for i, pitch in enumerate((1.0, .95, 1.05, .98, 1.02)):          # 連射で同じ音が続かないよう多めに作る
            save(f"{make.__name__}_{i}", make(40 + i, pitch), .9)
    for i, pitch in enumerate((1.0, .92, 1.07, .96, 1.12)):
        save(f"hit_{i}", hit(50 + i, pitch), .9)
    for i, pitch in enumerate((1.0, .9, 1.12)):
        save(f"sizzle_{i}", sizzle(80 + i, pitch), .9)
    for make in (beam_laser, beam_piercing, beam_flame, beam_cold):
        save(make.__name__, make(), .7)
    save("start_laser", start_laser(71, 880), .9)
    save("start_piercing", start_laser(72, 440), .9)
    save("start_flame", start_flame(), .9)
    save("start_cold", start_cold(), .9)
    sys.exit(0)
