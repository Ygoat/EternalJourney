"""画面の切り替えで閉まる、格納庫の扉を作る。
上下2枚で画面いっぱい（360×640ドット）。合わせ目に警戒色の帯と、噛み合う錠の円盤を置く"""
from math import atan2, hypot, pi
from PIL import Image
from buttons import BAYER, rgb
from bay import LINE, hazard

W, H = 360, 640
MID = H // 2
RIB, RAIL = 40, 20              # 横の板1枚の高さと、左右の柱の幅
LOCK, HUB, CORE = 58, 34, 15    # 錠の円盤・内側の輪・中央の灯の半径
PLATE = dict(top="5a688e", face="2f3a5e", shade="222b4a", low="161d36")
STEEL = ("a3b3cc", "6b7a9e", "3a4468")

def lock(x, y):
    """合わせ目の中央の錠。左上から光が当たる"""
    dx, dy = x - W / 2 + .5, y - MID + .5
    r = hypot(dx, dy)
    if r > LOCK:
        return None
    light = -(dx + dy) / (r + .01)
    turn = (atan2(dy, dx) / pi * 4) % 1                     # 45度ごとの歯
    if r > LOCK - 2 or HUB - 2 < r <= HUB or CORE < r <= CORE + 2:
        return rgb(LINE)
    if r > LOCK - 5:
        return rgb(STEEL[0 if light > .5 else 1 if light > -.6 else 2])
    if r > HUB:
        if .44 < turn < .56:                                # 歯の切れ目
            return rgb(LINE)
        return rgb("4c5a80" if light > .3 else "3a4468" if light > -.6 else "2a3052")
    if r > CORE + 2:
        return rgb("fff09a" if light > .9 else "ffc93c" if light > 0 else "dc9420")
    return rgb("ffffff" if hypot(dx + 4, dy + 4) < 4 else "b8f0ff" if r < 8 else "5cb8fa" if r < 12 else "2f62b0")

def seam(x, y):
    """合わせ目の帯。外側から、鋼の縁・灯の列・警戒色・合わせ目の影"""
    d = MID - 1 - y if y < MID else y - MID
    if d > 25:
        return None
    if d == 0:
        return rgb(LINE)
    if d <= 14:
        return hazard(x * 2 // 5, (y if y < MID else -y) * 2 // 5, "ffc93c" if d > 2 else "a8761c", "1a1c30")
    if d <= 16 or d == 25:
        return rgb(LINE)
    if d <= 20 and x % 24 in range(9, 15):                  # 灯
        return rgb("ffffff" if d in (18, 19) and x % 24 in (11, 12) else "5cb8fa")
    return rgb(STEEL[0] if d == (24 if y < MID else 17) else STEEL[1] if d > 20 else "4c5374")

def plate(x, y):
    """横長の鋼板を重ねた面。左右は柱とリベット"""
    n = (BAYER[y % 4][x % 4] + .5) / 16
    side = min(x, W - 1 - x)
    if side < RAIL:
        if side == RAIL - 1:
            return rgb(LINE)
        cx, cy = side - 8, y % RIB - RIB // 2
        if abs(cx) + abs(cy) <= 3:
            return rgb(STEEL[0] if cx + cy < 0 else STEEL[1])
        if abs(cx) + abs(cy) == 4:
            return rgb(LINE)
        return rgb(STEEL[1] if x in (0, W - RAIL + 1) else "3a4468" if side < RAIL - 3 else "2a3052")
    row = y % RIB
    if row == 0:
        return rgb(LINE)
    if row <= 2:
        return rgb(PLATE["top"])
    if row >= RIB - 3:
        return rgb(PLATE["low"])
    if x % 90 in (0, 1):                                    # 板の継ぎ目
        return rgb(LINE if x % 90 == 0 else PLATE["top"])
    if 14 <= row <= 26 and 34 <= x % 90 <= 58 and (y // RIB + x // 90) % 2 == 0:   # 通風口
        return rgb(LINE if row % 4 < 2 else PLATE["shade"])
    fall = (row - 3) / (RIB - 6)
    return rgb(PLATE["shade"] if n < fall * .9 else PLATE["face"])

def door():
    im = Image.new("RGB", (W, H))
    for y in range(H):
        for x in range(W):
            im.putpixel((x, y), (lock(x, y) or seam(x, y) or plate(x, y))[:3])
    return im

def build(ui, save):
    im = door()
    save(im.crop((0, 0, W, MID)), f"{ui}/door_upper.png")
    save(im.crop((0, MID, W, H)), f"{ui}/door_lower.png")
