"""研究のファンファーレ（assets/sounds/fanfare/）を音の合成だけで作るスクリプト。

曲ごとに BGM（tools/bgm/generate_bgm.py）と同じ調・同じテンポで作り、背景の曲とぶつからないようにする。
  pip install numpy soundfile
  python tools/sound/fanfare.py [曲名 ...]   例: python tools/sound/fanfare.py battle boss

曲ごとに3つ書き出す
  {曲}_start.ogg   研究の始まり（低い金管が主音 → 5度 → オクターブと立ち上がり、合唱とティンパニが支える）
  {曲}_reveal.ogg  カードが出る（VI → VII → 主和音の「パ・パ・パーン」。合唱・オルガン・銅鑼・鐘を重ねる）
  {曲}_grand.ogg   レジェンド以上が出る（reveal のあと、もう一度 VI → VII と登りつめて高い主和音で結ぶ）
どれも大聖堂のような長い残響を付ける。繰り返しの研究では始まりを1秒で切るので、start の頂点は1秒より前に置く
曲によらず使うもの（主音ラで作り、鳴らすときに高さを合わせる）
  chime.ogg カードをめくる ／ rare.ogg・legend.ogg 珍しいカード ／ roll.ogg 溜めの小太鼓
"""
import os
import sys
import zlib

import numpy as np
import soundfile as sf

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "bgm"))
from generate_bgm import SR, envelope, freq  # noqa: E402

OUT = os.path.join(HERE, "..", "..", "assets", "sounds", "fanfare")
rng = np.random.default_rng(21)

# 曲名: (テンポ, 主音, 主和音の3度が長いか)。主音は金管の真ん中の高さ
KEYS = {
    "battle": (116, 57, False),      # イ短調
    "boss": (138, 52, False),        # ホ短調
    "nebula": (104, 57, True),       # イ長調
    "graveyard": (92, 50, False),    # ニ短調
    "fortress": (126, 52, False),    # ホ短調
}


class Score:
    """短い曲を書き込む譜面（拍で位置を決める）"""

    def __init__(self, bpm, seconds):
        self.beat = 60 / bpm
        self.buf = np.zeros((int(seconds * SR), 2))

    def add(self, sig, beat, gain, pan=0.0):
        start = int(beat * self.beat * SR)
        n = min(len(sig), len(self.buf) - start)
        angle = (pan + 1) * np.pi / 4
        self.buf[start:start + n] += sig[:n, None] * gain * [np.cos(angle), np.sin(angle)]

    def brass(self, midi, beat, beats, gain, pan=0.0, ring=0.0, warm=0.0):
        """金管。吹き込むと明るくなり、3人がわずかにずれて吹く。warm を上げるとホルンやチューバのように丸くなる"""
        dur = beats * self.beat + ring
        t = np.arange(int(dur * SR)) / SR
        for player, (det, late, side) in enumerate(((-5, 0, -.25), (0, .006, 0), (6, .011, .25))):
            f = freq(midi) * 2 ** (det / 1200)
            # 出だしの音程のしゃくりと、伸ばした音のビブラート
            bend = -.35 * np.exp(-t / .018) + .07 * np.sin(2 * np.pi * 5.3 * t + player) * np.clip((t - .22) / .3, 0, 1)
            phase = 2 * np.pi * np.cumsum(f * 2 ** (bend / 12)) / SR
            open_ = 1 - np.exp(-t / .022)
            bright = ((.42 + .34 * np.exp(-t / .16)) * open_ + .12) * (1 - .42 * warm)      # 倍音の残り方
            out = np.zeros_like(t)
            for k in range(1, 15):
                if f * k < 9000:
                    out += np.sin(phase * k) * bright ** (k - 1) / k ** .35
            out *= envelope(len(t), .012, min(.09 + ring * .85, dur * .8)) * (.82 + .18 * np.exp(-t / .1))
            self.add(np.tanh(out * .55), beat + late / self.beat, gain, pan + side)

    def strings(self, notes, beat, beats, gain, ring=.5):
        """和音の下敷き"""
        dur = beats * self.beat + ring
        t = np.arange(int(dur * SR)) / SR
        for i, m in enumerate(notes):
            for det, side in ((-8, -.7), (8, .7)):
                f = freq(m) * 2 ** (det / 1200)
                s = sum(np.sin(2 * np.pi * f * k * t + rng.uniform(0, 6)) * .5 ** k for k in range(1, 7))
                self.add(s * envelope(len(t), .05, ring * .9), beat, gain / len(notes), side)

    def choir(self, notes, beat, beats, gain, ring=.9, swell=.10):
        """「アー」と歌う合唱。口の形で決まる音域だけを強めた倍音を、少しずつ音程のずれた4人で重ねる"""
        dur = beats * self.beat + ring
        t = np.arange(int(dur * SR)) / SR
        for m in notes:
            for singer in range(4):
                f = freq(m) * 2 ** (rng.uniform(-11, 11) / 1200)
                vib = .16 * np.sin(2 * np.pi * rng.uniform(4.6, 5.6) * t + rng.uniform(0, 6)) * np.clip(t / .4, 0, 1)
                phase = 2 * np.pi * np.cumsum(f * 2 ** (vib / 12)) / SR
                out = np.zeros_like(t)
                for k in range(1, 26):
                    h = f * k
                    if h > 5200:
                        break
                    mouth = sum(g * np.exp(-((h - c) / w) ** 2) for c, w, g in ((640, 190, 1), (1080, 200, .7), (2650, 420, .28), (3300, 500, .14)))
                    out += np.sin(phase * k + rng.uniform(0, 6)) * (mouth + .05) / k ** .35
                self.add(out * envelope(len(t), swell, ring * .95), beat + singer * .012, gain / len(notes) ** .6, -.75 + singer * .5)

    def organ(self, notes, beat, beats, gain, ring=.6):
        """パイプオルガン。1オクターブ下の管まで重ねて、床から響く厚みを出す"""
        dur = beats * self.beat + ring
        t = np.arange(int(dur * SR)) / SR
        for i, m in enumerate(notes):
            f = freq(m)
            out = sum(np.sin(2 * np.pi * f * k * t + rng.uniform(0, 6)) * g for k, g in ((.5, .55), (1, 1), (2, .6), (3, .22), (4, .3), (6, .1), (8, .12)) if 34 < f * k < 7000)
            self.add(out * envelope(len(t), .03, ring * .9), beat, gain / len(notes), -.4 + .8 * i / max(1, len(notes) - 1))

    def roll(self, midi, beat, beats, gain):
        """ティンパニの連打。だんだん強くなる"""
        count = int(beats * self.beat / .058)
        for i in range(count):
            x = i / max(1, count - 1)
            self.timpani(midi, beat + beats * i / count, gain * (.18 + .82 * x ** 1.6))

    def gong(self, beat, gain):
        """銅鑼。低い響きから、遅れて高い響きがさわさわと広がる"""
        t = np.arange(int(3.6 * SR)) / SR
        for side in (-.6, .6):
            out = np.zeros_like(t)
            for f in np.concatenate([rng.uniform(62, 240, 10), rng.uniform(240, 1500, 34)]):
                rise = .02 + .16 * min(1, f / 900)
                out += np.sin(2 * np.pi * f * t + rng.uniform(0, 6)) * (1 - np.exp(-t / rise)) * np.exp(-t / (1.5 - .8 * min(1, f / 1500))) / (f / 100) ** .45
            self.add(out / 9 * envelope(len(t), .002, .5), beat, gain, side)

    def tubular(self, midi, beat, gain, pan=0.0):
        """教会の鐘（チューブラーベル）"""
        t = np.arange(int(3.2 * SR)) / SR
        f = freq(midi)
        out = sum(np.sin(2 * np.pi * f * k * t) * g * np.exp(-t / d) for k, g, d in ((.5, .3, 1.5), (1, 1, 1.2), (1.5, .28, .8), (2, .55, .8), (2.76, .25, .35), (4.07, .16, .2)) if f * k < 9000)
        self.add(out * envelope(len(t), .002, .3), beat, gain, pan)

    def drive(self, midi, beat, beats, gain):
        """低い弦の刻み（16分音符）。進んでいく力を出す"""
        for i in range(int(beats * 4)):
            t = np.arange(int(self.beat * .25 * SR + .05 * SR)) / SR
            f = freq(midi)
            out = sum(np.sin(2 * np.pi * f * k * t + rng.uniform(0, 6)) * .72 ** k for k in range(1, 12))
            self.add(np.tanh(out) * envelope(len(t), .006, .05) * np.exp(-t / .16), beat + i * .25, gain * (1 if i % 4 == 0 else .62 + .04 * (i % 4)), -.3 if i % 2 else .3)

    def timpani(self, midi, beat, gain):
        t = np.arange(int(.7 * SR)) / SR
        f = freq(midi)
        body = sum(np.sin(2 * np.pi * f * r * (t + .012 * (1 - np.exp(-t / .03)))) * g * np.exp(-t / d) for r, g, d in ((1, 1, .22), (1.5, .5, .15), (2, .3, .1)))
        self.add((np.tanh(body * 1.6) + rng.standard_normal(len(t)) * .25 * np.exp(-t / .008)) * envelope(len(t), .001, .1), beat, gain)

    def snare(self, beat, gain):
        self.add(snare(), beat, gain, .1)

    def cymbal(self, beat, gain, decay=.55):
        t = np.arange(int(1.8 * SR)) / SR
        noise = np.diff(rng.standard_normal(len(t) + 1)) * np.exp(-t / decay)
        for side in (-.5, .5):
            self.add(np.roll(noise, int(side * 400)) * envelope(len(t), .002, .3), beat, gain, side)

    def bell(self, midi, beat, gain, pan=0.0, decay=.5):
        self.add(bell(midi, decay), beat, gain, pan)

    def write(self, name, peak=.82, hall=False):
        finish(name, self.buf, peak, hall)


def snare():
    t = np.arange(int(.16 * SR)) / SR
    noise = np.diff(rng.standard_normal(len(t) + 1))
    return (noise * .5 * np.exp(-t / .035) + np.sin(2 * np.pi * 192 * t) * np.exp(-t / .03) * .7) * envelope(len(t), .001, .03)


def bell(midi, decay=.5):
    t = np.arange(int(decay * 4 * SR)) / SR
    f = freq(midi)
    out = sum(np.sin(2 * np.pi * f * r * t) * g * np.exp(-t / (decay * d)) for r, g, d in ((1, 1, 1), (2, .45, .7), (3, .2, .45), (4.2, .12, .2)) if f * r < 14000)
    return out * envelope(len(t), .002, .1)


def room_tail(hall):
    """残響の形。hall は大聖堂（長く、奥ほど高音が消える）、そうでなければ小さな部屋"""
    if not hall:
        t = np.arange(int(.9 * SR)) / SR
        return rng.standard_normal((len(t), 2)) * np.exp(-t / .2)[:, None]
    t = np.arange(int(2.6 * SR)) / SR
    white = rng.standard_normal((len(t), 2))
    dark = np.zeros_like(white)
    spec, f = np.fft.rfft(white, axis=0), np.fft.rfftfreq(len(t), 1 / SR)[:, None]
    # 高い音ほど早く消える: 帯域ごとに減り方を変えて足す
    for lo, hi, decay in ((0, 500, .72), (500, 2000, .55), (2000, 5000, .32), (5000, 9000, .16)):
        band = np.fft.irfft(spec * ((f >= lo) & (f < hi)), len(t), axis=0)
        dark += band * np.exp(-t / decay)[:, None]
    late = np.zeros_like(dark)
    delay = int(.024 * SR)
    late[delay:] = dark[:-delay]
    for ms, g in ((13, 2.4), (21, 2.0), (34, 1.6), (47, 1.2)):      # 壁からの最初の跳ね返り
        late[int(ms * SR / 1000), 0] += g * 2
        late[int((ms + 5) * SR / 1000), 1] += g * 2
    return late


def finish(name, buf, peak, hall):
    """残響を足し、刺さる高音を抑えて書き出す"""
    n = len(buf)
    room = room_tail(hall)
    size = 2 ** int(np.ceil(np.log2(n + len(room))))
    spec = np.fft.rfft(buf, size, axis=0)
    wet = np.fft.irfft(spec * np.fft.rfft(room, size, axis=0), size, axis=0)[:n]
    out = buf + wet * (.5 if hall else .32) * np.sqrt(np.mean(buf ** 2)) / (np.sqrt(np.mean(wet ** 2)) + 1e-9)
    spec = np.fft.rfft(out, axis=0)
    f = np.fft.rfftfreq(n, 1 / SR)[:, None]
    shine = 1 + (.9 if hall else 0) * f ** 2 / (f ** 2 + 1500 ** 2)      # 金管の輝き（広い響きに埋もれないように）
    out = np.fft.irfft(spec * shine / np.sqrt(1 + (f / 8500) ** 4) / np.sqrt(1 + (38 / np.maximum(f, 1)) ** 4), n, axis=0)
    out = np.tanh(out / np.max(np.abs(out)) * 1.5)
    out *= np.clip((n - np.arange(n)) / ((.7 if hall else .12) * SR), 0, 1)[:, None]
    out *= np.minimum(1, np.arange(n) / (.0015 * SR))[:, None]
    out *= peak / np.max(np.abs(out))
    path = os.path.join(OUT, name + ".ogg")
    with sf.SoundFile(path, "w", SR, 2, format="OGG", subtype="VORBIS") as file:
        for i in range(0, n, 8192):
            file.write(out[i:i + 8192])
    print("FANFARE", name, f"{n / SR:.2f}s")


def start(name, bpm, root, major):
    """主音 → 5度 → オクターブ。3度を入れず、結びは次の「パーン」まで待たせる"""
    s = Score(bpm, 60 / bpm * 2.6 + 1.6)
    low = root - 12
    for beat, beats, notes, gain in ((0, .46, (0, 7), .30), (.5, .2, (7, 12), .26), (.75, .2, (7, 12), .28), (1, 1.5, (12, 7, 0), .33)):
        ring = .5 if beat == 1 else 0
        for i, m in enumerate(notes):
            s.brass(root + m, beat, beats, gain * (1, .72, .5)[i], (-.2, .25, 0)[i], ring)
        s.brass(low + (0 if beat != .5 and beat != .75 else 7), beat, beats, gain * 1.05, ring=ring, warm=1)
        s.snare(beat, .10)
    s.drive(low, 0, 2.5, .13)
    s.roll(low, .5, .5, .34)
    s.timpani(low, 0, .62)
    s.timpani(low, 1, .72)
    s.gong(1, .15)
    s.organ([low, low + 7], 1, 1.5, .30)
    s.choir([root, root + 7, root + 12], 1, 1.5, .085, swell=.22)
    s.write(f"{name}_start", .66, hall=True)


def steps(major):
    """主和音の前の2つ（低音, 和音）。短調は VI → VII、長調は IV → V"""
    return ((5, (5, 9, 12)), (7, (7, 11, 14))) if major else ((-4, (8, 12, 15)), (-2, (10, 14, 17)))


def approach(s, at, gap, root, major, gain=1.0):
    """主和音へ向かう2つの和音"""
    for i, (bass, chord) in enumerate(steps(major)):
        b = at + i * gap
        for m in chord:
            s.brass(root + m - (12 if m > 15 else 0), b, gap * .86, .16 * gain, (m - 11) / 20)
        s.brass(root + bass - 12, b, gap * .9, .28 * gain, warm=1)
        s.organ([root + bass - 12, root + bass], b, gap * .8, .22 * gain, .25)
        s.choir([root + m - (12 if m > 15 else 0) for m in chord], b, gap * .8, .06 * gain, .35, .05)
        s.timpani(root + bass - 12, b, .5 * gain)
        s.snare(b, .15 * gain)


def tonic(s, at, long, root, major, high):
    """主和音。金管・合唱・オルガン・銅鑼・鐘をすべて重ね、上の声が英雄的に登る"""
    third = 4 if major else 3
    for m, g in ((0, .20), (7, .18), (12, .21), (12 + third, .11), *(((19, .22),) if high else ())):
        s.brass(root + m, at, long, g, (m - 9) / 22, ring=.9)
    s.brass(root - 12, at, long, .31, ring=.9, warm=1)
    s.brass(root - 5, at, long, .15, .2, .9, warm=1)
    # 上の声: 主音 → 5度 → （高い結びではオクターブ上へ）
    for m, b, d in ((12, .0, 1.0), (14, 1.0, .5), (12 + third, 1.5, .5), (19, 2.0, max(.5, long - 2))) if not high else ((19, 0, 1.0), (24, 1.0, max(.5, long - 1))):
        if b < long:
            s.brass(root + m, at + b, d, .20, .3, ring=.8 if b + d >= long else .06, warm=.25)
    s.organ([root - 12, root, root + 7, root + 12], at, long, .62, 1.0)
    s.strings([root, root + 7, root + 12, root + 12 + third], at, long, .42, 1.1)
    s.choir([root, root + 7, root + 12, root + 12 + third] + ([root + 19] if high else []), at, long, .13, 1.2, .07)
    s.timpani(root - 12, at, .85)
    s.timpani(root - 12, at + .75, .26)
    s.timpani(root - 12, at + 1, .42)
    s.gong(at, .30 if high else .22)
    s.cymbal(at, .12 if high else .085, .8)
    for i, m in enumerate((12, 19, 24) if not high else (24, 19, 12, 24, 19)):
        s.tubular(root + m, at + i * (1 if not high else .5), .11, -.4 + i * .25)


def reveal(name, bpm, root, major):
    s = Score(bpm, 60 / bpm * 3.6 + 2.0)
    approach(s, 0, .5, root, major)
    s.roll(root - 12, .5, .5, .3)
    tonic(s, 1, 2.6, root, major, False)
    s.drive(root - 12, 1, 2, .07)
    s.write(f"{name}_reveal", .82, hall=True)


def grand(name, bpm, root, major):
    """一度決めたあと、もう一度ゆっくり登りつめて、いちばん高い主和音で結ぶ"""
    s = Score(bpm, 60 / bpm * 7.6 + 2.3)
    approach(s, 0, .5, root, major)
    s.roll(root - 12, .5, .5, .3)
    tonic(s, 1, 1.6, root, major, False)
    approach(s, 2.75, .875, root, major, 1.05)
    s.drive(root - 12, 1, 3.5, .09)
    s.roll(root - 5, 3.25, 1.25, .5)
    scale = (12, 14, 16, 17, 19, 21, 23, 24) if major else (12, 14, 15, 17, 19, 20, 22, 24)
    for i, m in enumerate(scale):
        s.brass(root + m, 3.5 + i * .125, .11, .07 + .012 * i, -.4 + i * .1)
        s.snare(3.5 + i * .125, .05 + .016 * i)
    tonic(s, 4.5, 3.1, root, major, True)
    s.write(f"{name}_grand", .88, hall=True)


def chimes():
    """主音ラ。3度を入れないので、長調にも短調にも合う"""
    s = Score(120, .9)
    s.bell(81, 0, .5, 0, .22)
    s.bell(93, .04, .16, 0, .12)
    s.write("chime", .55)
    s = Score(120, 1.4)
    for i, m in enumerate((69, 76, 81, 88)):
        s.bell(m, i * .11, .3, -.5 + i * .33, .3)
    s.write("rare", .62)
    s = Score(120, 2.0)
    for i, m in enumerate((69, 76, 81, 88, 93, 100)):
        s.bell(m, i * .10, .28, -.6 + i * .24, .45)
        s.brass(m - 12, i * .10, .2, .05, .6 - i * .24)
    s.cymbal(.5, .06, .5)
    s.write("legend", .72)
    s = Score(120, .2)
    s.snare(0, .5)
    s.write("roll", .6)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    # 引数で曲を絞れる（曲ごとに乱数を決め直すので、分けて並列に作っても同じ音になる）
    for name in sys.argv[1:] or [*KEYS, "chimes"]:
        rng = np.random.default_rng(zlib.crc32(name.encode()))
        if name == "chimes":
            chimes()
            continue
        for make in (start, reveal, grand):
            make(name, *KEYS[name])
