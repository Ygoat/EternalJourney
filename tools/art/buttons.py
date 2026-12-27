"""ボタンと研究カードの枠を作る（9分割）。
角の金具は固定、辺の発光ラインと面の模様はくり返して伸ばすので、どの大きさでもドットが崩れない"""
from PIL import Image

LIP = 3                 # 下端の厚み（押すと消える）
TILE = 8                # くり返す部分の幅と高さ

def rgb(h, a=255):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)

def mix(a, b, t):
    a, b = rgb(a), rgb(b)
    return tuple(round(p + (q - p) * t) for p, q in zip(a, b))

def inside(x, y, w, h, cut, i):
    """角を斜めに落とした形を、i ドット内側に縮めた範囲に入っているか"""
    c = max(0, cut - round(i * .59))
    x0, y0, x1, y1 = x - i, y - i, w - 1 - i - x, h - 1 - i - y
    return min(x0, y0, x1, y1) >= 0 and min(x0 + y0, x1 + y0, x0 + y1, x1 + y1) >= c

# 枠: 明・中・暗  金具: 明・中・暗  面: 上の照り・面・下の影・模様  灯: 光・芯・消  厚み: 明・暗
STEEL, GOLD = ("d5dfea", "a3b3cc", "6b7a9e"), ("fff09a", "ffc93c", "dc9420")
BLUE, ICE = ("8adcff", "38a4f5", "1d6fd0"), ("ffffff", "d0f4ff", "8adcff")
DULL, DIM = ("737d9c", "4c5374", "2f3350"), ("a4afc6", "737d9c", "4c5374")
LOOK = {
    # 通常: 船体と同じ金属枠
    ("normal", "normal"): dict(edge=STEEL, claw=ICE, face=("38a4f5", "1d6fd0", "16408c", "2a7ede"), lamp=("3cd8ff", "ffffff"), lip=("4c5374", "2f3350")),
    ("normal", "hover"): dict(edge=ICE, claw=("ffffff",) * 3, face=("8adcff", "38a4f5", "1d6fd0", "5cb8fa"), lamp=("d0f4ff", "ffffff"), lip=("6b7a9e", "4c5374")),
    ("normal", "pressed"): dict(edge=GOLD, claw=("ffffff", "fff09a", "ffc93c"), face=("ffc93c", "dc9420", "9a5618", "e8a634"), lamp=("fff09a", "ffffff"), lip=("9a5618", "5a2c14")),
    # 決定: 金の金具
    ("primary", "normal"): dict(edge=GOLD, claw=("ffffff", "fff09a", "ffc93c"), face=("8adcff", "2a86e4", "1a56ae", "4aa2f2"), lamp=("fff09a", "ffffff"), lip=("9a5618", "5a2c14")),
    ("primary", "hover"): dict(edge=("ffffff", "fff09a", "ffc93c"), claw=("ffffff",) * 3, face=("d0f4ff", "4ab0f8", "1d6fd0", "7ccafc"), lamp=("ffffff", "ffffff"), lip=("dc9420", "9a5618")),
    ("primary", "pressed"): dict(edge=("ffffff", "fff09a", "ffc93c"), claw=("ffffff",) * 3, face=("fff09a", "ffb42c", "dc9420", "ffc654"), lamp=("ffffff", "ffffff"), lip=("9a5618", "5a2c14")),
    # 選択タイル: 暗い面。選ぶと金具と灯が点く
    ("tile", "normal"): dict(edge=BLUE, claw=ICE, face=("1d6fd0", "15398a", "12204e", "1c4aa4"), lamp=("16408c", "1d6fd0"), lip=("16408c", "12204e")),
    ("tile", "hover"): dict(edge=ICE, claw=("ffffff",) * 3, face=("38a4f5", "1a56ae", "16408c", "2468c4"), lamp=("38a4f5", "8adcff"), lip=("1d6fd0", "16408c")),
    ("tile", "pressed"): dict(edge=GOLD, claw=("ffffff", "fff09a", "ffc93c"), face=("8adcff", "1d6fd0", "16408c", "2a7ede"), lamp=("fff09a", "ffffff"), lip=("9a5618", "5a2c14")),
}
for k in ("normal", "primary", "tile"):
    LOOK[k, "disabled"] = dict(edge=DULL, claw=DIM, face=("4c5374", "2f3350", "1a1c30", "383d5e"), lamp=("1a1c30", "2f3350"), lip=("2f3350", "1a1c30"))

# 9分割の余白（ドット）: 左右・上・下。どれも最小のボタン（64×48px）に収まる
MARGIN = {"normal": (12, 10, 14), "primary": (14, 10, 14), "tile": (12, 14, 20)}
# 市松より細かい濃淡（4×4 の組織的ディザ）
BAYER = ((0, 8, 2, 10), (12, 4, 14, 6), (3, 11, 1, 9), (15, 7, 13, 5))

def margin(kind, state):
    """押した状態は板が下がるぶん、上下の余白をずらす"""
    side, top, bottom = MARGIN[kind]
    return (side, top + LIP, bottom - LIP) if state == "pressed" else (side, top, bottom)

def button(kind, state):
    k = LOOK[kind, state]
    side, top, bottom = MARGIN[kind]
    w, full = side * 2 + TILE, top + TILE + bottom
    down = LIP if state == "pressed" else 0
    h = full - LIP                          # 厚みを除いた板の高さ
    cut, claw = (5, 9) if kind != "tile" else (4, 9)
    im = Image.new("RGBA", (w, full))
    line = rgb("0a1030")
    def put(x, y, c):
        im.putpixel((x, y + down), c if isinstance(c, tuple) else rgb(c))
    if not down:                            # 厚み: 板の形を下へずらした部分
        solid = {(x, y + dy) for y in range(h) for x in range(w) for dy in range(LIP + 1) if inside(x, y, w, h, cut, 0)}
        for x, y in solid:
            rim = any(q not in solid for q in ((x - 1, y), (x + 1, y), (x, y + 1)))
            above = any(inside(x, y - n, w, h, cut, 0) for n in (0, 1) if y >= n)
            im.putpixel((x, y), line if rim else rgb(k["lip"][0 if above else 1]))
    hi, face, low, dot = k["face"]
    for y in range(h):
        for x in range(w):
            if not inside(x, y, w, h, cut, 0):
                continue
            ring = max(i for i in range(6) if inside(x, y, w, h, cut, i))
            corner = min(x, w - 1 - x) < claw and min(y, h - 1 - y) < claw - 1
            lit = y + x < h - 1 - y + w - 1 - x and (y < h / 2 or x < 4)   # 左上から光が当たる
            if ring == 0:
                put(x, y, line)
            elif ring == 1:
                put(x, y, (k["claw"] if corner else k["edge"])[0 if lit else 1])
            elif ring == 2:
                put(x, y, (k["claw"] if corner else k["edge"])[1 if lit else 2])
            elif ring == 3:
                put(x, y, k["claw"][2] if corner else line)
            else:                           # 面: 上は照り、下は影。境目は市松で馴染ませる
                d, u = y - 4, h - 5 - y
                c = rgb(face)
                n = (BAYER[y % 4][x % 4] + .5) / 16
                gt, gb = top - 5, bottom - LIP - 4                      # 濃淡をつける幅（余白の中で終わらせる）
                if d == 0:
                    c = rgb(hi)
                elif d < gt and n < (1 - d / gt) * .8:
                    c = mix(face, hi, .55)
                elif u == 0 or (u < gb and n < (1 - u / gb) * 1.1):
                    c = rgb(low)
                elif (x + y) % 4 == 0 and (x - y) % 4 == 0:
                    c = rgb(dot)
                put(x, y, c)
    lamp, core = k["lamp"]
    if kind == "primary":                   # 左右の斜線（縦にくり返す）
        for y in range(5, h - 5):
            for i in range(5):
                for x, t in ((5 + i, y + i), (w - 6 - i, y + i)):
                    if inside(x, y, w, h, cut, 5):
                        put(x, y, k["edge"][1] if t % 8 < 4 else k["lip"][1])
            for x in (10, w - 11):
                put(x, y, line)
    elif kind == "normal":                  # 左右の発光ライン（縦にくり返す）
        for y in range(top - 1, h - (bottom - LIP) + 1):
            for x in (6, w - 7):
                on = y % 4 != 1
                put(x, y, core if on and y % 4 == 3 else lamp if on else low)
                put(x + (1 if x < w / 2 else -1), y, low)
        for cx in (8, w - 9):               # 金具のねじ
            for cy in (5, h - 7):
                put(cx, cy, k["claw"][0]); put(cx, cy + 1, line)
    else:                                   # 右上の灯と、角の目印
        for y in range(5, 10):
            for x in range(w - 10, w - 5):
                edge = x in (w - 10, w - 6) or y in (5, 9)
                if not (x in (w - 10, w - 6) and y in (5, 9)):
                    put(x, y, line if edge else core if (x, y) == (w - 9, 6) else lamp)
        for i in range(3):                  # 左下の斜線
            for j in range(3):
                put(6 + i * 2 + (0 if j == 2 else 1 if j == 1 else 2) - 1, h - 9 + j, k["edge"][2])
    return im

def slim(state):
    """ゲージと並べる薄いボタン（高さ18ドットで使う）。色は決定ボタンと同じで、枠を1本に減らす"""
    k = LOOK["primary", state]
    lip, side, full = 2, 8, 18
    w, h = side * 2 + TILE, full - lip
    down = lip if state == "pressed" else 0
    im = Image.new("RGBA", (w, full))
    line = rgb("0a1030")
    if not down:                            # 厚み
        for y in range(lip, full):
            for x in range(w):
                if inside(x, y - lip, w, h, 3, 0):
                    im.putpixel((x, y), line if y == full - 1 or not inside(x, y - lip, w, h, 3, 1) else rgb(k["lip"][0]))
    hi, face, low, dot = k["face"]
    for y in range(h):
        for x in range(w):
            if not inside(x, y, w, h, 3, 0):
                continue
            ring = max(i for i in range(4) if inside(x, y, w, h, 3, i))
            end = min(x, w - 1 - x) < 5     # 左右の端は金具
            if ring == 0:
                c = line
            elif ring == 1:
                c = rgb((k["claw"] if end else k["edge"])[0 if y < h / 2 else 1])
            elif ring == 2:
                c = rgb(k["claw"][2]) if end else line
            elif y == 3:
                c = rgb(hi)
            elif y == h - 4:
                c = rgb(low)
            else:
                c = rgb(dot if (x + y) % 4 == 0 and (x - y) % 4 == 0 else face)
            im.putpixel((x, y + down), c)
    return im

def card(level):
    """研究カードの枠（白黒。レアリティの色を掛けて使う）。level が高いほど飾りが増える"""
    m = 14
    s = m * 2 + TILE
    im = Image.new("RGBA", (s, s))
    a, b, c = rgb("ffffff"), rgb("a3b3cc"), rgb("4c5374")
    for y in range(s):
        for x in range(s):
            if not inside(x, y, s, s, 4, 0):
                continue
            ring = max(i for i in range(5) if inside(x, y, s, s, 4, i))
            ex, ey = min(x, s - 1 - x), min(y, s - 1 - y)
            corner = ex < 9 and ey < 9
            if ring == 0:
                im.putpixel((x, y), rgb("0a1030"))
            elif ring == 1:
                im.putpixel((x, y), a if corner else b)
            elif ring == 2 and corner:
                im.putpixel((x, y), b)
            elif ring == 3 and (ex + ey) % 2 == 0 and not corner:
                im.putpixel((x, y), rgb("4c5374", 150))
            if level >= 1 and ex + ey == 11 and ex > 3 and ey > 3:      # 角の斜め線
                im.putpixel((x, y), b)
            if level >= 2:
                gx, gy = abs(ex - 5), abs(ey - 5)                       # 角の宝石
                if gx + gy <= 2:
                    im.putpixel((x, y), a if gx + gy <= 1 else c)
    return im

def build(ui, save):
    for (kind, state) in LOOK:
        save(button(kind, state), f"{ui}/button_{kind}_{state}.png")
    for state in ("normal", "hover", "pressed", "disabled"):
        save(slim(state), f"{ui}/button_slim_{state}.png")
    for i in range(3):
        save(card(i), f"{ui}/card_{i}.png")
