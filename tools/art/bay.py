"""格納庫の見た目の枠を作る（9分割）。
武器やスキルのタイルは「格納庫の1区画」に見立てる: 天井の照明・波板の壁・床の警戒色。
未解放の区画は巻き上げ戸が閉まる。辺の模様は8ドットでくり返すので、どの大きさでも崩れない"""
from PIL import Image
from buttons import BAYER, TILE, inside, mix, rgb

LINE = "0a1030"
STEEL, IRON, GOLD = ("a3b3cc", "6b7a9e", "3a4468"), ("6b7a9e", "4c5374", "2a3052"), ("fff09a", "ffc93c", "dc9420")
ICE = ("ffffff", "d0f4ff", "8adcff")

# 枠: 明・中・暗  壁: 面・溝・山  灯: 芯・光  照り: 照明が壁を照らす色と強さ  床: 明・暗  警戒色: 明・暗
BAY = {
    "normal": dict(edge=STEEL, wall=("1a2850", "121a3c", "24366a"), lamp=("5cb8fa", "2a5a9e"), glow=("2f62b0", .55),
                   deck=("4c5374", "2f3350"), hazard=("a8761c", "1a1c30")),
    "hover": dict(edge=ICE, wall=("20407c", "16285a", "2c549c"), lamp=("ffffff", "5cb8fa"), glow=("4a90e0", .8),
                  deck=("6b7a9e", "4c5374"), hazard=("dc9420", "1a1c30")),
    "pressed": dict(edge=GOLD, wall=("1f56a8", "163c80", "3278d0"), lamp=("ffffff", "fff09a"), glow=("ffe08c", .95),
                    deck=("a3b3cc", "6b7a9e"), hazard=("ffc93c", "2a1c14")),
    "disabled": dict(edge=IRON, wall=("1a1c30", "12142a", "22253e"), lamp=("2f3350", "22253e"), glow=("22253e", .2),
                     deck=("2f3350", "22253e"), hazard=("4c5374", "1a1c30")),
}
SIDE, TOP, BOTTOM = 12, 16, 14

def frame(im, w, h, edge, cut=3, claw=7):
    """鋼の枠。四隅は当て板とリベット"""
    for y in range(h):
        for x in range(w):
            if not inside(x, y, w, h, cut, 0):
                im.putpixel((x, y), (0, 0, 0, 0)); continue
            ring = max(i for i in range(5) if inside(x, y, w, h, cut, i))
            corner = min(x, w - 1 - x) < claw and min(y, h - 1 - y) < claw
            lit = y + x < h - 1 - y + w - 1 - x and (y < h / 2 or x < 4)
            if ring == 0 or (ring == 3 and not corner):
                im.putpixel((x, y), rgb(LINE))
            elif ring == 1:
                im.putpixel((x, y), rgb(edge[0 if lit else 1]))
            elif ring == 2:
                im.putpixel((x, y), rgb(edge[1 if lit else 2]))
            elif corner:
                a, b = min(x, w - 1 - x), min(y, h - 1 - y)
                if a + b < claw + 3:                       # 当て板は斜めに切る
                    im.putpixel((x, y), rgb(edge[1] if a + b < claw + 2 else LINE))
    for x in (4, w - 5):
        for y in (4, h - 5):
            im.putpixel((x, y), rgb(edge[0])); im.putpixel((x, y + 1), rgb(LINE))

def hazard(x, y, light, dark):
    return rgb(light if (x + y) % 8 < 4 else dark)

def bay(state):
    k = BAY[state]
    w, h = SIDE * 2 + TILE, TOP + TILE + BOTTOM
    im = Image.new("RGBA", (w, h))
    wall, groove, ridge = k["wall"]
    tint, power = k["glow"]
    floor = h - 11
    for y in range(h):
        for x in range(w):
            n = (BAYER[y % 4][x % 4] + .5) / 16
            if y < 5:                                      # 天井の梁
                c = rgb(LINE)
            elif y < 8:                                    # 天井の照明（6ドットの灯が並ぶ）
                on = x % 8 not in (3, 4) and 9 <= x < w - 9
                c = rgb(k["lamp"][0] if y == 5 else k["lamp"][1]) if on and y < 7 else rgb(LINE)
            elif y < floor:                                # 波板の壁
                c = rgb(groove if x % 8 == 3 else ridge if x % 8 == 4 else wall)
                fall = power * (1 - (y - 8) / (TOP - 8)) if y < TOP else 0
                if n < fall:
                    c = mix(wall, tint, .7 if y < 11 else .45)
                elif y >= floor - 3 and n < (y - floor + 4) / 5:
                    c = rgb(groove)
            elif y == floor:                               # 床の縁
                c = rgb(k["deck"][0])
            elif y < floor + 3:
                c = rgb(k["deck"][1] if x % 8 != 7 else LINE)
            elif y == floor + 3:
                c = rgb(LINE)
            else:                                          # 前縁の警戒色
                c = hazard(x, y, *k["hazard"])
            im.putpixel((x, y), c)
    frame(im, w, h, k["edge"])
    return im

def shutter(state):
    """まだ手に入れていない区画: 巻き上げ戸が閉まっている"""
    lit = state == "hover"
    edge = STEEL if lit else IRON if state == "normal" else GOLD
    slat = ("5a6488", "434b6c", "2f3554") if lit else ("454d6e", "353c5a", "252b46")
    w, h = SIDE * 2 + TILE, TOP + TILE + BOTTOM
    im = Image.new("RGBA", (w, h))
    for y in range(h):
        for x in range(w):
            if y < 8:                                      # 巻き取り箱
                c = rgb(slat[1] if y < 7 else LINE)
            elif y >= h - 9:                               # 下端の座板
                c = rgb(LINE) if y == h - 9 else hazard(x, y, "7a5c24", "1a1c30")
            else:                                          # 4ドットごとの羽根板
                c = rgb((slat[0], slat[1], slat[1], slat[2])[y % 4])
            if 8 <= y < h - 9 and min(x, w - 1 - x) < 6:   # 左右の案内溝
                c = rgb(slat[2] if min(x, w - 1 - x) < 5 else LINE)
            im.putpixel((x, y), c)
    frame(im, w, h, edge)
    return im

TAB = {
    "normal": (IRON, ("3a4468", "2f3658", "262c4a"), ("16408c", "1d6fd0"), "6b5a2c"),
    "hover": (STEEL, ("4c5a88", "3f4a72", "2f3658"), ("38a4f5", "8adcff"), "a8761c"),
    "pressed": (GOLD, ("3278d0", "1f56a8", "163c80"), ("fff09a", "ffffff"), "ffc93c"),
    "disabled": (IRON, ("2f3350", "22253e", "1a1c30"), ("1a1c30", "2f3350"), "2f3350"),
}

def tab(state):
    """区画の見出し板。左に警戒色、右に表示灯"""
    edge, face, lamp, warn = TAB[state]
    side, top, bottom = 12, 10, 9
    w, h = side * 2 + TILE, top + TILE + bottom
    im = Image.new("RGBA", (w, h))
    for y in range(h):
        for x in range(w):
            c = rgb(face[0] if y < 5 else face[2] if y > h - 7 else face[1])
            if x < 8:
                c = hazard(x, y, warn, "1a1c30")
            elif x == 8:
                c = rgb(LINE)
            im.putpixel((x, y), c)
    frame(im, w, h, edge, claw=5)
    for y in range(5, 10):                                 # 表示灯（右上）
        for x in range(w - 10, w - 5):
            rim = x in (w - 10, w - 6) or y in (5, 9)
            if not (x in (w - 10, w - 6) and y in (5, 9)):
                im.putpixel((x, y), rgb(LINE if rim else lamp[1] if (x, y) == (w - 9, 6) else lamp[0]))
    return im

def rack():
    """区画をまとめる鉄骨の枠。上は梁、左右は柱、下は警戒色の踏み板"""
    m, w = 14, 14 * 2 + 16
    im = Image.new("RGBA", (w, w))
    for y in range(w):
        for x in range(w):
            a, b = min(x, w - 1 - x), min(y, w - 1 - y)
            c = rgb("0c1430", 214)                         # 奥の暗がり
            if (x + 2) % 8 == 0 and a >= 9 and b >= 9:
                c = rgb("121c40", 214)
            if a < 9 or b < 9:
                d = a if a < b else b                      # 外側からの深さ
                along = y if a < b else x
                c = rgb((LINE, "8494b4", "5a688c", "3a4468", "3a4468", "3a4468", "2f3658", "4c5a7e", LINE)[d])
                if 3 <= d <= 6:                            # 鉄骨の斜めの筋かい
                    if (along + d) % 8 in (0, 1) or (along - d) % 8 in (2, 3):
                        c = rgb("5a688c" if d < 5 else "4c5a7e")
                    else:
                        c = rgb("1a2140")
                if y > w - 9 and 2 <= w - 1 - y <= 6 and x >= 9 and x < w - 9:
                    c = hazard(x, y, "dc9420" if w - 1 - y > 3 else "a8761c", "1a1c30")
            im.putpixel((x, y), c)
    for x0 in (0, w - 12):                                 # 四隅の当て板とボルト
        for y0 in (0, w - 12):
            for y in range(12):
                for x in range(12):
                    e = min(x, y, 11 - x, 11 - y)
                    im.putpixel((x0 + x, y0 + y), rgb((LINE, "a3b3cc" if x + y < 11 else "5a688c")[e] if e < 2 else "6b7a9e"))
            for x, y in ((3, 3), (8, 3), (3, 8), (8, 8)):
                im.putpixel((x0 + x, y0 + y), rgb("d5dfea")); im.putpixel((x0 + x, y0 + y + 1), rgb("2f3350"))
    for p in ((0, 0), (w - 1, 0), (0, w - 1), (w - 1, w - 1)):
        im.putpixel(p, (0, 0, 0, 0))
    return im

def deck():
    """船を停める甲板。滑り止めの床板と、黄色い停止線"""
    w = 14 * 2 + 16
    im = Image.new("RGBA", (w, w))
    for y in range(w):
        for x in range(w):
            d = min(x, y, w - 1 - x, w - 1 - y)
            seam = x % 16 == 6 or y % 16 == 6
            c = rgb("161c34" if seam else "2a3252")
            if not seam and (x + 1) % 16 != 7 and (x % 4, y % 4) in ((0, 1), (2, 3)):
                c = rgb("353f64")
            if d == 0:
                c = rgb(LINE)
            elif d == 1:
                c = rgb("6b7a9e" if x + y < w else "3a4468")
            elif d == 2:
                c = rgb(LINE)
            elif d in (5, 6):
                c = rgb("c08a20" if (x * 7 + y * 5) % 11 else "7a5c24")
            im.putpixel((x, y), c)
    return im

def build(ui, save):
    for state in BAY:
        save(bay(state), f"{ui}/bay_{state}.png")
        save(tab(state), f"{ui}/bay_tab_{state}.png")
    for state in ("normal", "hover", "pressed"):
        save(shutter(state), f"{ui}/bay_shutter_{state}.png")
    save(rack(), f"{ui}/bay_rack.png")
    save(deck(), f"{ui}/bay_deck.png")
