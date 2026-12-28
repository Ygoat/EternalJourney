"""BGM（assets/bgm/*.ogg）を音の合成だけで作るスクリプト。

外部の音源や既存の曲は使っていない。曲を直したいときはここを編集して作り直す。
    pip install numpy soundfile
    python tools/bgm/generate_bgm.py assets/bgm
"""
import sys
import numpy as np
import soundfile as sf

SR = 44100
rng = np.random.default_rng(7)


def freq(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


def envelope(n, attack, release):
    env = np.ones(n)
    a, r = min(n, int(attack * SR)), min(n, int(release * SR))
    if a:
        env[:a] = np.linspace(0, 1, a)
    if r:
        env[-r:] *= np.linspace(1, 0, r) ** 1.5
    return env


def tone(midi, dur, harmonics, detune=0.0):
    """倍音を足して作る音。harmonics は倍音ごとの強さ"""
    t = np.arange(int(dur * SR)) / SR
    f = freq(midi) * 2 ** (detune / 1200)
    out = np.zeros_like(t)
    for k, amp in enumerate(harmonics, 1):
        if f * k < SR * 0.4:
            out += amp * np.sin(2 * np.pi * f * k * t + rng.uniform(0, 2 * np.pi))
    return out


class Song:
    """小節の繰り返しで作るループ曲。曲の終わりをはみ出した余韻は曲の頭に重ねる（継ぎ目をなくす）"""

    def __init__(self, bpm, bars):
        self.beat = 60 / bpm
        self.bars = bars
        self.n = int(round(bars * 4 * self.beat * SR))
        self.buf = np.zeros((self.n, 2))

    def add(self, sig, beat, gain, pan=0.0):
        start = int(beat * self.beat * SR)
        idx = (start + np.arange(len(sig))) % self.n
        left, right = np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)
        np.add.at(self.buf, (idx, 0), sig * gain * left)
        np.add.at(self.buf, (idx, 1), sig * gain * right)

    def pad(self, notes, beat, beats, gain, bright=0.35):
        dur = beats * self.beat + 1.2
        harm = [bright ** k / (k + 1) for k in range(6)]
        for i, m in enumerate(notes):
            for det, pan in ((-6, -0.6), (6, 0.6)):
                s = tone(m, dur, harm, det)
                self.add(s * envelope(len(s), 0.9, 1.4), beat, gain / len(notes), pan)

    def pluck(self, midi, beat, gain, pan=0.0, decay=0.35, bright=0.5, echo=True):
        s = tone(midi, decay * 4, [bright ** k for k in range(7)])
        s *= np.exp(-np.arange(len(s)) / SR / decay)
        s *= envelope(len(s), 0.004, 0.05)
        self.add(s, beat, gain, pan)
        if echo:
            for i in range(1, 4):
                self.add(s, beat + 0.75 * i, gain * 0.38 ** i, pan if i % 2 else -pan)

    def bass(self, midi, beat, beats, gain, bright=0.55):
        s = tone(midi, beats * self.beat * 0.95, [bright ** k for k in range(9)])
        s *= np.exp(-np.arange(len(s)) / SR / 0.45) * 0.7 + 0.3
        self.add(np.tanh(s * 1.3) * envelope(len(s), 0.004, 0.04), beat, gain)

    def kick(self, beat, gain):
        t = np.arange(int(0.32 * SR)) / SR
        phase = 2 * np.pi * (46 * t + (130 / 28) * (1 - np.exp(-28 * t)))
        self.add(np.sin(phase) * np.exp(-t / 0.10) * envelope(len(t), 0.001, 0.03), beat, gain)

    def snare(self, beat, gain):
        t = np.arange(int(0.24 * SR)) / SR
        noise = np.diff(rng.standard_normal(len(t) + 1))
        s = noise * 0.4 * np.exp(-t / 0.06) + np.sin(2 * np.pi * 185 * t) * np.exp(-t / 0.05) * 0.6
        self.add(s * envelope(len(t), 0.001, 0.03), beat, gain)

    def hat(self, beat, gain, pan=0.2):
        t = np.arange(int(0.06 * SR)) / SR
        noise = np.diff(np.diff(rng.standard_normal(len(t) + 2)))
        self.add(noise * 0.25 * np.exp(-t / 0.014), beat, gain, pan)

    def write(self, path, rms_db):
        # 耳に刺さる高音を抑える（ループの継ぎ目が切れないよう、周波数領域で一周分まとめて処理する）
        spec = np.fft.rfft(self.buf, axis=0)
        f = np.fft.rfftfreq(self.n, 1 / SR)[:, None]
        spec *= 1 / np.sqrt(1 + (f / 7500) ** 4)
        spec[f[:, 0] < 28] = 0
        out = np.fft.irfft(spec, self.n, axis=0)
        # 平均の大きさをそろえてから、突出した山だけをなめらかに潰す
        out *= 10 ** (rms_db / 20) / np.sqrt(np.mean(out ** 2))
        out = np.tanh(out / 0.8) * 0.8
        with sf.SoundFile(path, 'w', SR, 2, format='OGG', subtype='VORBIS') as file:
            for i in range(0, self.n, 8192):
                file.write(out[i:i + 8192])
        rms = 20 * np.log10(np.sqrt(np.mean(out ** 2)))
        print(f'{path}: {self.n / SR:.1f}s peak={np.abs(out).max():.2f} rms={rms:.1f}dB '
              f'seam={np.abs(out[0] - out[-1]).max():.4f} step95={np.percentile(np.abs(np.diff(out[:, 0])), 95):.4f}')


def title(path):
    """静かな宇宙。長い和音と、まばらな粒の音"""
    song = Song(76, 16)
    chords = [[57, 64, 71, 72], [53, 60, 67, 69], [48, 55, 64, 71], [55, 62, 66, 69]]
    roots = [33, 41, 36, 43]
    for bar in range(16):
        c, b = chords[(bar // 2) % 4], bar * 4
        if bar % 2 == 0:
            song.pad(c, b, 8, 0.55, 0.3)
            song.pad([roots[(bar // 2) % 4] + 12], b, 8, 0.3, 0.25)
        pattern = [0, 2, 1, 3, 2, 1, 3, 2]
        for i, p in enumerate(pattern):
            if bar >= 8 or i % 2 == 0:
                song.pluck(c[p] + 12, b + i * 0.5, 0.10, -0.5 if i % 2 else 0.5, 0.45, 0.32)
        if bar in (3, 7, 11, 15):
            song.pluck(c[3] + 24, b + 3, 0.07, 0.0, 0.8, 0.25)
    song.write(path, -22)


def battle(path):
    """作業の邪魔をしない、淡々と前へ進む曲"""
    song = Song(116, 24)
    chords = [[57, 60, 64], [53, 57, 60], [55, 59, 62], [52, 55, 59]]
    roots = [33, 29, 31, 28]
    melody = {0: 76, 1.5: 74, 3: 72, 4: 71, 5.5: 72, 7: 67}
    for bar in range(24):
        i, b = (bar // 2) % 4, bar * 4
        section = bar // 8
        c = chords[i]
        if bar % 2 == 0:
            song.pad(c, b, 8, 0.32, 0.3)
        for k in range(8):
            song.bass(roots[i] + (12 if k % 4 == 3 else 0), b + k * 0.5, 0.5, 0.20)
        arp = [0, 1, 2, 1, 0, 2, 1, 2]
        for k, p in enumerate(arp):
            song.pluck(c[p] + 12 + (12 if section == 1 and k % 4 == 2 else 0), b + k * 0.5, 0.075,
                       0.45 if k % 2 else -0.45, 0.16, 0.45)
        for k in range(4):
            song.kick(b + k, 0.42)
            song.hat(b + k + 0.5, 0.10)
        song.snare(b + 1, 0.15)
        song.snare(b + 3, 0.15)
        if section == 2 and bar % 2 == 0:
            for off, m in melody.items():
                song.pluck(m + (0 if i in (0, 1) else -1 if m == 72 and i == 2 else 0), b + off, 0.10, 0.1, 0.5, 0.4)
    song.write(path, -21)


def boss(path):
    """半音の動きと細かい低音で、危険が迫る感じを出す"""
    song = Song(138, 16)
    roots = [28, 28, 29, 27]
    for bar in range(16):
        i, b = bar % 4, bar * 4
        r = roots[i]
        if bar % 2 == 0:
            song.pad([r + 24, r + 31, r + 36], b, 8, 0.30, 0.45)
        for k in range(16):
            song.bass(r + (12 if k % 8 in (3, 6) else 0), b + k * 0.25, 0.25, 0.21, 0.62)
        for beat in (0, 0.75, 1.5, 2, 2.75, 3.5):
            song.kick(b + beat, 0.42)
        song.snare(b + 1, 0.18)
        song.snare(b + 3, 0.18)
        if bar % 4 == 3:
            for k in range(4):
                song.snare(b + 3 + k * 0.25, 0.09 + 0.03 * k)
        for k in range(8):
            song.hat(b + k * 0.5, 0.09, 0.3 if k % 2 else -0.3)
        riff = [36, 39, 43, 42, 36, 39, 37, 34]
        if bar >= 4:
            for k, m in enumerate(riff):
                song.pluck(m + 28 + (r - 28), b + k * 0.5, 0.085, -0.35 if k % 2 else 0.35, 0.18, 0.55)
        # 2拍ごとの警報のような2音
        if bar >= 8 and bar % 2 == 0:
            song.pluck(r + 48, b, 0.10, 0, 0.6, 0.5)
            song.pluck(r + 47, b + 2, 0.10, 0, 0.6, 0.5)
    song.write(path, -20)


def nebula(path):
    """ガスの海を漂う、6拍子の揺れる曲。きらめく粒を多めにする"""
    song = Song(104, 24)
    chords = [[57, 61, 64, 68], [54, 57, 61, 64], [50, 57, 61, 66], [52, 59, 62, 68]]
    roots = [33, 30, 26, 28]
    for bar in range(24):
        i, b = (bar // 2) % 4, bar * 4
        section = bar // 8
        c = chords[i]
        if bar % 2 == 0:
            song.pad(c, b, 8, 0.44, 0.28)
        # 3つずつの塊で動く低音と粒（4拍を 3+3+2 に割る）
        for off, length in ((0, 1.5), (1.5, 1.5), (3, 1)):
            song.bass(roots[i] + (12 if off == 3 else 0), b + off, length, 0.20, 0.45)
            song.kick(b + off, 0.34)
        for k, p in enumerate([0, 1, 2, 3, 2, 1, 2, 3]):
            up = 24 if section == 1 and k % 3 == 0 else 12
            song.pluck(c[p] + up, b + k * 0.5, 0.08, -0.6 if k % 2 else 0.6, 0.28, 0.34)
            song.hat(b + k * 0.5, 0.05 if k % 3 else 0.09, 0.3 if k % 2 else -0.3)
        song.snare(b + 3, 0.12)
        if section == 2 and bar % 2 == 0:
            for off, p, up in ((0, 3, 12), (1.5, 2, 12), (3, 1, 12), (4, 2, 12), (6, 0, 12), (7, 1, 12)):
                song.pluck(c[p] + up, b + off, 0.11, 0.0, 0.7, 0.3)
    song.write(path, -21)


def graveyard(path):
    """廃船の墓場。遅い足取りと、がらんとした空間に落ちる金属の音"""
    song = Song(92, 20)
    chords = [[50, 53, 57], [46, 53, 58], [43, 50, 58], [45, 49, 52]]
    roots = [26, 34, 31, 33]
    for bar in range(20):
        i, b = (bar // 2) % 4, bar * 4
        c = chords[i]
        if bar % 2 == 0:
            song.pad(c, b, 8, 0.46, 0.4)
        for off in (0, 0.75, 2, 2.5):
            song.bass(roots[i], b + off, 0.6, 0.24, 0.5)
        song.kick(b, 0.44)
        song.kick(b + 1.75, 0.26)
        song.kick(b + 2.5, 0.36)
        song.snare(b + 1, 0.10)
        song.snare(b + 3, 0.17)
        for k in range(4):
            song.hat(b + k + 0.5, 0.06, 0.4 if k % 2 else -0.4)
        # 半音でずれた2音を重ねた、鐘のような響き
        if bar % 2 == 1:
            for m, g in ((c[2] + 24, 0.07), (c[2] + 25, 0.03)):
                song.pluck(m, b + 1.5, g, 0.5 if bar % 4 == 1 else -0.5, 1.1, 0.6)
        if bar >= 8:
            for off, p in ((0, 0), (1, 1), (2, 2), (3, 1)):
                song.pluck(c[p] + 12, b + off, 0.085, -0.3, 0.4, 0.4)
        if bar >= 12 and bar % 2 == 0:
            for off, m in ((0, 69), (1.5, 68), (3, 65), (5, 64), (6.5, 62)):
                song.pluck(m, b + off, 0.10, 0.2, 0.7, 0.35)
    song.write(path, -21)


def fortress(path):
    """敵要塞。行進のような太鼓と、短く刻む低音で押し込む"""
    song = Song(126, 24)
    chords = [[52, 55, 59], [48, 55, 60], [50, 53, 57], [47, 51, 54]]
    roots = [28, 24, 26, 23]
    for bar in range(24):
        i, b = (bar // 2) % 4, bar * 4
        section = bar // 8
        c = chords[i]
        if bar % 2 == 0:
            song.pad([m + 12 for m in c], b, 8, 0.28, 0.5)
        for k in range(16):
            if k % 4 != 1:
                song.bass(roots[i] + (12 if k in (6, 14) else 0), b + k * 0.25, 0.22, 0.19, 0.6)
        for off in (0, 1, 2, 3):
            song.kick(b + off, 0.42)
        for off, g in ((1, 0.18), (1.75, 0.07), (2.25, 0.07), (3, 0.18), (3.5, 0.09), (3.75, 0.11)):
            song.snare(b + off, g)
        for k in range(8):
            song.hat(b + k * 0.5 + 0.25, 0.06, 0.35 if k % 2 else -0.35)
        if section >= 1:
            for k, p in enumerate([0, 2, 1, 2, 0, 2, 1, 0]):
                song.pluck(c[p] + 12, b + k * 0.5, 0.075, 0.4 if k % 2 else -0.4, 0.15, 0.55)
        # 低い金管のような主題
        if section == 2 and bar % 2 == 0:
            for off, m in ((0, 64), (1, 64), (1.5, 67), (3, 66), (4, 64), (5.5, 62), (6, 59)):
                song.pluck(m - (2 if i == 3 else 0), b + off, 0.13, 0.0, 0.5, 0.6)
    song.write(path, -21)


SONGS = {'title': title, 'battle': battle, 'boss': boss, 'nebula': nebula, 'graveyard': graveyard, 'fortress': fortress}

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else 'assets/bgm'
    # 曲名を続けて書くと、その曲だけを作り直す
    for name in sys.argv[2:] or SONGS:
        SONGS[name](f'{out}/{name}.ogg')
