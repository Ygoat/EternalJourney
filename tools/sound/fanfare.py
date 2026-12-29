"""研究のファンファーレ（assets/sounds/fanfare/）を音の合成だけで作るスクリプト。

曲ごとに BGM（tools/bgm/generate_bgm.py）と同じ調・同じテンポで作り、背景の曲とぶつからないようにする。
  pip install numpy soundfile
  python tools/sound/fanfare.py

曲ごとに3つ書き出す
  {曲}_start.ogg   研究の始まり（金管の呼びかけ「タ・タタ・ター」）
  {曲}_reveal.ogg  カードが出る（VI → VII → 主和音へ駆け上がる「パ・パ・パーン」）
  {曲}_grand.ogg   レジェンド以上が出る（reveal に、駆け上がりともう一段高い結びを足したもの）
曲によらず使うもの（主音ラで作り、鳴らすときに高さを合わせる）
  chime.ogg カードをめくる ／ rare.ogg・legend.ogg 珍しいカード ／ roll.ogg 溜めの小太鼓
"""
import os
import sys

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

    def brass(self, midi, beat, beats, gain, pan=0.0, ring=0.0):
        """金管。吹き込むと明るくなり、3人がわずかにずれて吹く"""
        dur = beats * self.beat + ring
        t = np.arange(int(dur * SR)) / SR
        for player, (det, late, side) in enumerate(((-5, 0, -.25), (0, .006, 0), (6, .011, .25))):
            f = freq(midi) * 2 ** (det / 1200)
            # 出だしの音程のしゃくりと、伸ばした音のビブラート
            bend = -.35 * np.exp(-t / .018) + .07 * np.sin(2 * np.pi * 5.3 * t + player) * np.clip((t - .22) / .3, 0, 1)
            phase = 2 * np.pi * np.cumsum(f * 2 ** (bend / 12)) / SR
            open_ = 1 - np.exp(-t / .022)
            bright = (.42 + .34 * np.exp(-t / .16)) * open_ + .12      # 倍音の残り方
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

    def write(self, name, peak=.82):
        finish(name, self.buf, peak)


def snare():
    t = np.arange(int(.16 * SR)) / SR
    noise = np.diff(rng.standard_normal(len(t) + 1))
    return (noise * .5 * np.exp(-t / .035) + np.sin(2 * np.pi * 192 * t) * np.exp(-t / .03) * .7) * envelope(len(t), .001, .03)


def bell(midi, decay=.5):
    t = np.arange(int(decay * 4 * SR)) / SR
    f = freq(midi)
    out = sum(np.sin(2 * np.pi * f * r * t) * g * np.exp(-t / (decay * d)) for r, g, d in ((1, 1, 1), (2, .45, .7), (3, .2, .45), (4.2, .12, .2)) if f * r < 14000)
    return out * envelope(len(t), .002, .1)


def finish(name, buf, peak):
    """短い残響を足し、刺さる高音を抑えて書き出す"""
    n = len(buf)
    wet = np.zeros((n, 2))
    t = np.arange(int(.9 * SR)) / SR
    room = rng.standard_normal((len(t), 2)) * np.exp(-t / .2)[:, None]
    size = 2 ** int(np.ceil(np.log2(n + len(t))))
    spec = np.fft.rfft(buf, size, axis=0)
    wet = np.fft.irfft(spec * np.fft.rfft(room, size, axis=0), size, axis=0)[:n]
    out = buf + wet * .16 * np.sqrt(np.mean(buf ** 2)) / (np.sqrt(np.mean(wet ** 2)) + 1e-9) * 2
    spec = np.fft.rfft(out, axis=0)
    f = np.fft.rfftfreq(n, 1 / SR)[:, None]
    out = np.fft.irfft(spec / np.sqrt(1 + (f / 8500) ** 4) / np.sqrt(1 + (45 / np.maximum(f, 1)) ** 4), n, axis=0)
    out = np.tanh(out / np.max(np.abs(out)) * 1.5)
    out *= np.clip((n - np.arange(n)) / (.12 * SR), 0, 1)[:, None]
    out *= np.minimum(1, np.arange(n) / (.0015 * SR))[:, None]
    out *= peak / np.max(np.abs(out))
    path = os.path.join(OUT, name + ".ogg")
    with sf.SoundFile(path, "w", SR, 2, format="OGG", subtype="VORBIS") as file:
        for i in range(0, n, 8192):
            file.write(out[i:i + 8192])
    print("FANFARE", name, f"{n / SR:.2f}s")


def start(name, bpm, root, major):
    """5度の音で呼びかけて、主音へ上がる手前で止める（次の「パーン」を待たせる）"""
    s = Score(bpm, 1.7)
    fifth = root + 7
    for beat, beats, gain in ((0, .22, .30), (.5, .16, .26), (.75, .16, .28), (1, .75, .34)):
        s.brass(fifth, beat, beats, gain, ring=.25 if beat == 1 else 0)
        s.brass(root, beat, beats, gain * .6, ring=.25 if beat == 1 else 0)
        s.snare(beat, .12)
    s.timpani(root - 12, 0, .5)
    s.timpani(root - 12, 1, .4)
    s.write(f"{name}_start", .62)


def ending(s, at, root, major, long, high):
    """VI → VII → 主和音。8分音符2つで駆け上がり、主和音を伸ばす"""
    third = 4 if major else 3
    if major:                                             # 長調は IV → V → I
        steps = ((5, (5, 9, 12)), (7, (7, 11, 14)))
    else:
        steps = ((-4, (8, 12, 15)), (-2, (10, 14, 17)))
    for i, (bass, chord) in enumerate(steps):
        b = at + i * .5
        for m in chord:
            s.brass(root + m - (12 if m > 12 and not high else 0), b, .4, .17, (m - 11) / 20)
        s.brass(root + bass - 12, b, .4, .24)
        s.timpani(root + bass - 12, b, .42)
        s.snare(b, .16)
        s.snare(b + .25, .10)
    b = at + 1
    top = (12, 12 + 7) if high else (7, 12)
    for m, g in ((0, .22), (7, .18), (12, .20), (12 + third, .11), (top[1], .24)):
        s.brass(root + m, b, long, g, (m - 9) / 22, ring=.75)
    s.brass(root - 12, b, long, .28, ring=.6)
    s.strings([root, root + 7, root + 12, root + 12 + third], b, long, .5, 1.0)
    s.timpani(root - 12, b, .7)
    s.timpani(root - 12, b + .5, .25)
    s.cymbal(b, .11 if high else .08)
    for i, m in enumerate((12, 19, 24, 24 + third if high else 24)):
        s.bell(root + 12 + m, b + i * .25, .07, -.5 + i * .33, .4)


def reveal(name, bpm, root, major):
    s = Score(bpm, 60 / bpm * 2.6 + 1.0)
    ending(s, 0, root, major, 1.5, False)
    s.write(f"{name}_reveal", .80)


def grand(name, bpm, root, major):
    """一度決めたあと、音階で駆け上がり、もう一段高く結ぶ"""
    s = Score(bpm, 60 / bpm * 6.0 + 1.2)
    ending(s, 0, root, major, .8, False)
    scale = (12, 14, 16, 17, 19, 21, 23, 24) if major else (12, 14, 15, 17, 19, 20, 22, 24)
    for i, m in enumerate(scale):
        b = 2 + i * .125
        s.brass(root + m, b, .11, .10 + .012 * i, -.4 + i * .1)
        s.bell(root + 12 + m, b, .035 + .005 * i, .5 - i * .12, .25)
        s.snare(b, .05 + .014 * i)
    ending(s, 3, root, major, 2.0, True)
    s.write(f"{name}_grand", .86)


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
    for name, key in KEYS.items():
        start(name, *key)
        reveal(name, *key)
        grand(name, *key)
    chimes()
