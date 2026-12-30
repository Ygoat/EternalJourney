"""出撃ムービーの色の表・煙と雲のドット絵を作る。
  python launch.py <assets/launch の絶対パス>"""
import math
import os
import random
import sys
from PIL import Image
from palette import LAUNCH, MATERIALS

# 地形などの色（暗い順に5色）。船の材質（palette.py）の後ろに続けて並べる
EXTRA = {
    "sand":     ("4a2438", "8a4438", "c87844", "eeb060", "ffe0a0"),
    "strata":   ("341a34", "642c3a", "9c4a3c", "cc7448", "f0a868"),
    "dust":     ("2c2438", "56425a", "8a6c72", "bc9c8c", "e8d0b0"),
    "ash":      ("1c1c2c", "383a4c", "5c6070", "888c96", "bcc0c0"),
    "concrete": ("1a1e30", "343c50", "586478", "8896a0", "c4ccc8"),
    "rust":     ("2c1420", "5a2828", "94482c", "c87840", "eeb478"),
    "basalt":   ("120e1c", "241c2e", "3c3042", "5c4a58", "886e74"),
    "lava":     ("b0281c", "e8501c", "ff8a24", "ffc848", "fff4b0"),
    "grass":    ("123430", "1e5a3c", "3a8a44", "74b84c", "bce070"),
    "leaf":     ("0e2c34", "165040", "2a7c44", "5cb04c", "a8dc64"),
    "pine":     ("0a2030", "103c40", "1c6048", "3c8a50", "7cbc60"),
    "trunk":    ("20142c", "442c38", "6c4a40", "946c50", "c49c70"),
    "sea":      ("0a2a8c", "0f48c0", "1a6ce8", "3c9cff", "9cdcff"),
    "cloud":    ("6c8cc8", "98b8e4", "c4dcf8", "e8f4ff", "ffffff"),
    "smoke":    ("4c4460", "7c7088", "aca0ac", "d8ccc8", "fff8ec"),
}
GLOW = {"lava"}

def _rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))

def ramps(dst):
    rows = [(c, glow) for c, glow in (MATERIALS[n] for n in LAUNCH)] + [([_rgb(h) for h in c], n in GLOW) for n, c in EXTRA.items()]
    im = Image.new("RGBA", (5, len(rows)))
    for y, (colors, glow) in enumerate(rows):
        for x, c in enumerate(colors):
            im.putpixel((x, y), tuple(c) + (128 if glow else 255,))      # 透明度が半分の行は自分で光る
    im.save(f"{dst}/ramps.png")
    return {n: len(LAUNCH) + i for i, n in enumerate(EXTRA)}

def blobs(w, h, count, spread, r0, r1, seed, flat=1.0):
    """丸を集めたもくもく。明るさ（0〜4）を赤に入れる"""
    rng = random.Random(seed)
    balls = []
    for i in range(count):
        a, d = rng.uniform(0, math.tau), math.sqrt(rng.random()) * spread
        balls.append((w / 2 + math.cos(a) * d * w / 2, h * (.56 if flat < 1 else .5) + math.sin(a) * d * h / 2 * flat, rng.uniform(r0, r1)))
    # 枠からはみ出すと端が直線に切れるので、はみ出さない大きさに抑える
    balls = [(x, y, max(0, min(r, x - 1, w - x - 1, y - 1, h - y - 1))) for x, y, r in balls]
    im = Image.new("RGBA", (w, h))
    for y in range(h):
        for x in range(w):
            best = None
            for bx, by, r in balls:
                dx, dy = x + .5 - bx, y + .5 - by
                q = dx * dx + dy * dy
                if q < r * r:
                    z = math.sqrt(r * r - q)
                    if best is None or z + r * .3 > best[0]:
                        n = (-dx - dy * 1.5) / r * .55 + z / r * .55
                        best = (z + r * .3, n)
            if best:
                tone = max(0, min(4, int(best[1] * 3.4 + 1.5 + ((x + y) % 2) * .4)))
                im.putpixel((x, y), (tone * 50 + 25, 0, 0, 255))
    return im

if __name__ == "__main__":
    dst = sys.argv[1]
    os.makedirs(dst, exist_ok=True)
    rows = ramps(dst)
    sheet = Image.new("RGBA", (24 * 4, 24))
    for i in range(4):
        sheet.paste(blobs(24, 24, 9, .5, 4, 7, 10 + i), (24 * i, 0))
    sheet.save(f"{dst}/puff.png")
    sheet = Image.new("RGBA", (112 * 3, 64))
    for i in range(3):
        sheet.paste(blobs(112, 64, 26, .72, 9, 19, 40 + i, .55), (112 * i, 0))
    sheet.save(f"{dst}/cloud.png")
    print("LAUNCH", rows)
