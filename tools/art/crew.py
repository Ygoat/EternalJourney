"""クルー12人のドット絵を作る。1人につき横6コマ（待機2・歩行2・作業2）の画像と、選択画面用の拡大版を書き出す"""
import os
import sys
from PIL import Image

CELL_W, CELL_H, FACE_SCALE = 16, 20, 3

SKIN = {"a": ("ffe2bc", "f0b888", "94543e"), "b": ("f0b888", "cc865c", "5a3038"), "c": ("cc865c", "94543e", "35283c")}
LINE = "1a1c30"
# 個性の色（スカーフ・肩章）: 臆病=水色 / 普通=白 / 勇敢=橙
TRIM = {"coward": "7ce8ff", "steady": "d5dfea", "brave": "ff9438"}

#        髪(明,暗)              服(明,暗)              髪型       体格      肌   個性      小物
CREW = {
    1:  (("a4afc6", "737d9c"), ("2a4080", "1c2c62"), "short",    "normal", "a", "coward", "cap"),
    2:  (("4c5374", "2f3350"), ("b0283a", "701430"), "side",     "normal", "a", "steady", "cap"),
    3:  (("e85048", "b0283a"), ("d5dfea", "a3b3cc"), "long",     "slim",   "a", "brave",  "cap"),
    4:  (("737d9c", "4c5374"), ("4c5374", "2f3350"), "bald",     "wide",   "b", "steady", "beard"),
    11: (("9a5618", "5a2c14"), ("1d6fd0", "16408c"), "spiky",    "normal", "b", "brave",  "band"),
    12: (("62bc4c", "2c8444"), ("a3b3cc", "6b7a9e"), "bob",      "slim",   "a", "coward", "ribbon"),
    13: (("2f3350", "1a1c30"), ("cc5c1c", "8a3418"), "mohawk",   "wide",   "c", "brave",  "none"),
    14: (("ffc93c", "dc9420"), ("643a9c", "3c1f66"), "ponytail", "slim",   "a", "steady", "none"),
    15: (("8adcff", "38a4f5"), ("147a86", "0d4a5e"), "bob",      "slim",   "a", "coward", "phones"),
    16: (("5a2c14", "35283c"), ("dc9420", "9a5618"), "short",    "normal", "b", "steady", "goggles"),
    17: (("ffffff", "a3b3cc"), ("701430", "3a0c24"), "side",     "slim",   "c", "brave",  "none"),
    18: (("9562cc", "643a9c"), ("2c8444", "185038"), "bowl",     "normal", "a", "coward", "none"),
}

def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)

class Canvas:
    def __init__(self):
        self.px = {}

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.px[x, y] = c

    def dots(self, c, *points):
        for p in points:
            self.px[p] = c

    def clear(self, *points):
        for p in points:
            self.px.pop(p, None)

    def image(self):
        im = Image.new("RGBA", (CELL_W, CELL_H))
        for (x, y) in list(self.px):  # 輪郭線
            for d in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                q = (x + d[0], y + d[1])
                if q not in self.px and 0 <= q[0] < CELL_W and 0 <= q[1] < CELL_H:
                    im.putpixel(q, rgb(LINE))
        for (x, y), c in self.px.items():
            if 0 <= x < CELL_W and 0 <= y < CELL_H:
                im.putpixel((x, y), rgb(c))
        return im

def draw(spec, frame):
    (hair, hair_d), (suit, suit_d), style, build, skin, mind, gear = spec
    sk, sk_d, eye = SKIN[skin]
    trim = TRIM[mind]
    c = Canvas()
    walk = {2: -1, 3: 1}.get(frame, 0)
    work = {4: 1, 5: 2}.get(frame, 0)
    dy = 1 if frame in (1, 5) else 0          # 呼吸・踏ん張りで体が1ドット沈む
    wide = {"wide": 1, "normal": 0, "slim": 0}[build]
    bx0, bx1 = 5 - wide, 10 + wide            # 胴の左右
    # 脚（歩きは左右を交互に上げる）
    for side, x in ((-1, 5), (1, 9)):
        up = 1 if walk == side else 0
        c.rect(x, 15, x + 1, 17 - up, suit_d)
        c.rect(x, 18 - up, x + 1, 18 - up, "35283c")
    # 胴
    c.rect(bx0, 11 + dy, bx1, 15, suit)
    c.rect(bx0, 14 + dy, bx1, 15, suit_d)
    c.rect(7, 11 + dy, 8, 12 + dy, trim)
    c.dots("ffc93c", (6, 14 + dy), (7, 14 + dy))
    # 腕
    lx, rx = bx0 - 1, bx1 + 1
    if work == 0:
        swing = walk
        c.rect(lx, 11 + dy, lx, 13 + dy, suit_d); c.dots(sk, (lx, 14 + dy - max(0, swing)))
        c.rect(rx, 11 + dy, rx, 13 + dy, suit_d); c.dots(sk, (rx, 14 + dy + min(0, swing)))
    else:
        # 工具を振る（上げる・下ろす）
        c.rect(lx, 11 + dy, lx, 13 + dy, suit_d); c.dots(sk, (lx, 14 + dy))
        top = 8 if work == 1 else 12
        c.dots(suit_d, (rx, 11 + dy), (rx + 1, 11 + dy)); c.dots(sk, (rx + 1, 10 + dy if work == 1 else 12))
        c.rect(rx + 1, top - 2 if work == 1 else 13, rx + 1, top if work == 1 else 15, "a4afc6")
        c.dots("ffffff", (rx + 1, top - 3) if work == 1 else (rx + 1, 16), (rx, top - 3) if work == 1 else (rx, 16))
    # 頭（幅8・高さ7の丸みのある箱）
    y0 = 3 + dy
    c.rect(4, y0, 11, y0 + 7, sk)
    c.clear((4, y0), (11, y0), (4, y0 + 7), (11, y0 + 7))
    c.rect(5, y0 + 7, 10, y0 + 7, sk_d)
    ey = y0 + 5
    if frame == 1:
        c.dots(sk_d, (6, ey), (9, ey))        # まばたき
    else:
        c.rect(6, ey - 1, 6, ey, eye); c.rect(9, ey - 1, 9, ey, eye)
    # 髪
    if style != "bald":
        c.rect(4, y0 - 1, 11, y0 + 2, hair)
        c.clear((4, y0 - 1), (11, y0 - 1))
        c.dots(hair_d, (4, y0 + 3), (11, y0 + 3), (6, y0 + 2), (9, y0 + 2))
        c.dots(sk, (7, y0 + 2), (8, y0 + 2))
    if style == "spiky":
        c.dots(hair, (4, y0 - 2), (6, y0 - 2), (7, y0 - 2), (9, y0 - 2), (11, y0 - 2), (3, y0), (12, y0))
        c.dots(hair_d, (5, y0 - 1), (8, y0 - 1), (10, y0 - 1))
    elif style == "side":
        c.dots(hair, (5, y0 + 3), (4, y0 + 3), (5, y0 - 2), (6, y0 - 2), (7, y0 - 2), (8, y0 - 2)); c.dots(hair_d, (4, y0 + 4))
    elif style == "bob":
        c.rect(3, y0 + 1, 4, y0 + 6, hair); c.rect(11, y0 + 1, 12, y0 + 6, hair)
        c.dots(hair_d, (3, y0 + 6), (4, y0 + 6), (11, y0 + 6), (12, y0 + 6))
    elif style == "long":
        c.rect(3, y0 + 1, 4, y0 + 9, hair); c.rect(11, y0 + 1, 12, y0 + 9, hair)
        c.rect(3, y0 + 8, 3, y0 + 10, hair_d); c.rect(12, y0 + 8, 12, y0 + 10, hair_d)
    elif style == "ponytail":
        c.rect(12, y0, 13, y0 + 4, hair); c.dots(hair_d, (13, y0 + 5), (13, y0 + 6), (12, y0 + 1)); c.dots(trim, (12, y0))
    elif style == "bowl":
        c.rect(4, y0 + 2, 11, y0 + 3, hair); c.dots(hair_d, *((x, y0 + 3) for x in range(4, 12)))
    elif style == "mohawk":
        c.rect(4, y0, 11, y0 + 2, sk); c.clear((4, y0 - 1), (5, y0 - 1), (10, y0 - 1), (11, y0 - 1), (4, y0), (11, y0))
        c.dots(sk, (6, y0 + 2), (9, y0 + 2), (4, y0 + 3), (11, y0 + 3))
        c.rect(7, y0 - 3, 8, y0 + 1, "e85048"); c.dots("701430", (7, y0 + 1), (8, y0 + 1)); c.dots("e85048", (6, y0 - 1), (9, y0 - 1))
    # 小物
    if gear == "cap":                         # 指揮官の制帽と肩章
        c.rect(4, y0 - 2, 11, y0, suit); c.rect(4, y0 + 1, 11, y0 + 1, LINE)
        c.rect(5, y0 - 3, 10, y0 - 3, suit); c.dots("ffc93c", (7, y0 - 1), (8, y0 - 1), (7, y0 - 2), (8, y0 - 2))
        c.dots("ffc93c", (bx0, 11 + dy), (bx1, 11 + dy))
    elif gear == "beard":
        c.rect(4, y0 + 5, 11, y0 + 7, hair); c.rect(5, y0 + 8, 10, y0 + 8, hair_d); c.rect(6, ey - 1, 6, ey, eye); c.rect(9, ey - 1, 9, ey, eye)
        c.dots(sk, (7, y0 + 5), (8, y0 + 5)); c.dots("ffc93c", (bx0, 11 + dy), (bx1, 11 + dy))
        c.dots(sk, (5, y0), (6, y0)); c.dots("ffffff", (6, y0 + 1))
    elif gear == "band":
        c.rect(4, y0 + 2, 11, y0 + 2, trim); c.dots(trim, (12, y0 + 3), (12, y0 + 4))
    elif gear == "ribbon":
        c.dots("e85048", (10, y0 - 1), (12, y0 - 1), (10, y0 + 1), (12, y0 + 1), (11, y0)); c.dots("ffa080", (10, y0), (12, y0))
    elif gear == "phones":
        c.rect(3, y0 + 3, 3, y0 + 5, "ffc93c"); c.rect(12, y0 + 3, 12, y0 + 5, "ffc93c"); c.rect(5, y0 - 2, 10, y0 - 2, "4c5374")
    elif gear == "goggles":
        c.rect(4, y0 + 1, 11, y0 + 1, "35283c"); c.rect(5, y0, 6, y0 + 1, "7cf0ff"); c.rect(9, y0, 10, y0 + 1, "7cf0ff")
    return c.image()

if __name__ == "__main__":
    dst = sys.argv[1]
    os.makedirs(dst, exist_ok=True)
    for cid, spec in CREW.items():
        sheet = Image.new("RGBA", (CELL_W * 6, CELL_H))
        for f in range(6):
            sheet.paste(draw(spec, f), (CELL_W * f, 0))
        sheet.save(f"{dst}/{cid:02}.png")
        face = draw(spec, 0)
        face.resize((CELL_W * FACE_SCALE, CELL_H * FACE_SCALE), Image.NEAREST).save(f"{dst}/{cid:02}_icon.png")
    print("CREW", len(CREW))
