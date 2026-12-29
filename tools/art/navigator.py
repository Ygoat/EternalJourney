"""指揮官用AIの顔。元の絵（source/navigator.png）から背景を抜き、粗いドットに打ち直す。

使い方: python navigator.py <assets/pixel/navigator>
"""
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SIZE = 44                       # 仕上がりの一辺（ドット）
CELL = 3                        # 元の絵の何ドットを1ドットにまとめるか
LEFT, TOP = 54, 24              # 切り取る場所の左上
COLORS = 20
NEAR = 26                       # 背景とみなす色の差

def islands(mask):
    """つながっている点のまとまりに分ける"""
    seen = np.zeros_like(mask)
    h, w = mask.shape
    for y, x in zip(*np.nonzero(mask)):
        if seen[y, x]:
            continue
        seen[y, x] = True
        stack, found = [(y, x)], []
        while stack:
            v, u = stack.pop()
            found.append((v, u))
            for q, p in ((v + 1, u), (v - 1, u), (v, u + 1), (v, u - 1)):
                if 0 <= q < h and 0 <= p < w and mask[q, p] and not seen[q, p]:
                    seen[q, p] = True
                    stack.append((q, p))
        yield np.array(found)

def cut(im):
    a = np.asarray(im.convert("RGB")).astype(int)
    h, w, _ = a.shape
    # 背景は縦のグラデーション。行ごとに左右の端から色を取る（下のほうは服が端まで届くので決め打ち）
    row = np.array([np.median(np.concatenate([a[max(0, y - 3):y + 4, :18].reshape(-1, 3), a[max(0, y - 3):y + 4, -18:].reshape(-1, 3)]), 0)
                    if y < 205 else [214, 215, 232] for y in range(h)])
    diff = np.abs(a - row[:, None, :]).max(2)
    back = np.zeros((h, w), bool)
    for isle in islands(diff < NEAR):
        y, x = isle.mean(0)
        edge = isle[:, 1].min() == 0 or isle[:, 1].max() == w - 1 or isle[:, 0].min() == 0
        # 髪の毛に囲まれた隙間（目の白・肩当ても似た色なので、場所で見分ける）
        gap = len(isle) >= 4 and (y < 30 or (y < 162 and (x < 62 or x > 178)) or (138 < y < 160 and x < 120))
        if edge or gap:
            back[isle[:, 0], isle[:, 1]] = True
    # 輪郭の外側に残る、背景とまざった明るい点を1周だけ落とす
    ring = np.zeros_like(back)
    ring[1:] |= back[:-1]; ring[:-1] |= back[1:]; ring[:, 1:] |= back[:, :-1]; ring[:, :-1] |= back[:, 1:]
    back |= ring & ~back & (a.min(2) > 118) & (a.max(2) - a.min(2) < 75)
    # 背景の星（離れた小さな点）を消す
    for isle in islands(~back):
        if len(isle) < 60:
            back[isle[:, 0], isle[:, 1]] = True
    return Image.fromarray(np.dstack([a, np.where(back, 0, 255)]).astype("uint8"), "RGBA")

# 縮めるとつぶれる目と口は、手で打ったドットを重ねる（1文字 = 1ドット、. は元のまま）
INKS = {"L": "1c1040", "l": "3a2070", "w": "f4f0ff", "s": "ffeee4", "p": "f6c4c4", "m": "b85a70", "n": "eec0b8", "d": "140c38", "H": "ffffff",
        "a": "2c2f8e", "b": "4a74e0", "c": "90dcff", "e": "4a2496", "f": "8450dc", "g": "d0a4ff"}
PARTS = [
    (25, 20, ["..LLLLLL.", ".LLLLLLLL", "LLwaaaawL", ".wHHadawL", ".wHbddbw.", ".sbbccbw.", "..sbccs..", "..slll..."]),   # 青い目
    (11, 26, ["..LLLLL.", ".LeeeeLs", "LwHHdews", ".wHddfws", ".wfggfss", ".ssggsss", "..lllsss"]),                         # 紫の目
    (20, 30, ["n"]), (22, 34, ["ssss", ".mmm", "..p."]), (28, 28, ["ppp"]), (13, 33, ["pp"]),
]

def face(im):
    """顔のまわりを、3×3 ドットごとに代表の色1つへまとめて粗くする"""
    a = np.asarray(im.crop((LEFT, TOP, LEFT + CELL * SIZE, TOP + CELL * SIZE)))
    solid = a[..., 3] > 0
    q = Image.fromarray(a[..., :3]).quantize(COLORS, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    index = np.asarray(q)
    colors = np.array(q.getpalette()[:COLORS * 3]).reshape(-1, 3)
    light = colors @ [0.3, 0.59, 0.11]
    weight = 1 + 0.4 * (light < 75) + 0.24 * (light > 205)      # 線と艶を残す
    out = np.zeros((SIZE, SIZE, 4), "uint8")
    for y in range(SIZE):
        for x in range(SIZE):
            here = np.s_[y * CELL:(y + 1) * CELL, x * CELL:(x + 1) * CELL]
            if solid[here].sum() >= 5:
                out[y, x, :3] = colors[(np.bincount(index[here][solid[here]], minlength=COLORS) * weight).argmax()]
                out[y, x, 3] = 255
    face = Image.fromarray(out, "RGBA")
    for left, top, rows in PARTS:
        for y, row in enumerate(rows):
            for x, ink in enumerate(row):
                if ink != ".":
                    face.putpixel((left + x, top + y), tuple(bytes.fromhex(INKS[ink])) + (255,))
    return face

if __name__ == "__main__":
    dst = sys.argv[1]
    os.makedirs(dst, exist_ok=True)
    face(cut(Image.open(f"{HERE}/source/navigator.png"))).save(f"{dst}/navigator.png")
    print("NAVIGATOR")
