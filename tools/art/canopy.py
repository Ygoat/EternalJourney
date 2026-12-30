"""船の天井。バトル中は中が見えるように外して見せている船に、上から装甲をかぶせる。
出撃ムービーの立体モデル（launch_ship.py）と、タイトル画面のドット絵（models.py）で同じ形を使う。
座標は kit.py と同じ（x 右、y 下、z 手前）。砲座は (±45, ±77)、推進器は (±64, 70) と (0, 90) にあるので、その上は空けておく"""
import math
from dataclasses import dataclass
from kit import ball, box, cyl, loft, poly, prism

INNER = [(-30, -80), (30, -80), (45, -63), (55, -30), (55, 38), (46, 60), (32, 74), (-32, 74), (-46, 60), (-55, 38), (-55, -30), (-45, -63)]

@dataclass(frozen=True)
class Style:
    """船の種類ごとの違い"""
    accent: str = "blue"
    glow: str = "gcyan"
    prow: float = 124       # 艦首の先端までの長さ
    fin: float = 44         # 尾翼の高さ
    wing: float = 101       # 主翼の先端までの幅（0 なら翼なし）
    armored: bool = False   # 肩の装甲をもう一段重ねる
    twin: bool = False      # 艦首を二股の刃にする

STANDARD = Style()
HEAVY = Style(accent="teal", prow=112, fin=36, wing=0, armored=True)
ASSAULT = Style(accent="navy", glow="gorange", prow=128, fin=52, wing=106, twin=True)

def cut(points, edge):
    """凸多角形を、もう1つの凸多角形（時計回り）の内側だけに切り抜く"""
    for (ax, ay), (bx, by) in zip(edge, edge[1:] + edge[:1]):
        side = lambda p: (bx - ax) * (p[1] - ay) - (by - ay) * (p[0] - ax)
        out = []
        for p, q in zip(points, points[1:] + points[:1]):
            dp, dq = side(p), side(q)
            if dp >= 0:
                out.append(p)
            if dp * dq < 0:
                t = dp / (dp - dq)
                out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
        points = out
        if not points:
            break
    return points

def sides(points):
    """右側の形と、左右を返した形"""
    return points, [(-p[0], *p[1:]) for p in reversed(points)]

def scale(y0, y1, mat, a, b, height, sweep=.42):
    """後ろへ流れる肩の装甲板。後ろの縁ほど高く、うろこのように重なって見える"""
    deck = [(x * .97, y * .97) for x, y in INNER]
    shape = cut([(a, y0 + (a - 14) * sweep), (b, y0 + (b - 14) * sweep), (b, y1 + (b - 14) * sweep), (a, y1 + (a - 14) * sweep)], deck)
    if len(shape) < 3:
        return
    top = lambda x, y: height - (x - 14) * .09 + ((y - (x - 14) * sweep - y0) / (y1 - y0) - .5) * 2.4
    for points in sides([(x, y, top(x, y)) for x, y in shape]):
        prism(points, (0, 0, -5), mat)

def armour(s):
    """肩: 敷板・V字に並ぶ装甲板・継ぎ目の光"""
    poly([(x * 1.02, y * 1.02) for x, y in INNER], 10, 14, "steel", 1.0, top=.97)
    rows = ((-74, -55, "hull"), (-52, -38, s.accent), (-35, -9, "hull"), (-6, 18, "hull"), (21, 34, s.accent), (37, 58, "hull"))
    for y0, y1, mat in rows:
        if y1 - y0 > 23:                                    # 広い板は縦に割り、内側を一段高くする
            scale(y0, y1, mat, 14, 34, 19.6)
            scale(y0 + 1, y1 + .6, mat, 36, 60, 18)
        else:
            scale(y0, y1, mat, 14, 60, 18.5)
    if not s.armored:                                       # 点検口と小さな灯り
        for y in (-22, 5):
            scale(y, y + 8, "steel", 39, 48, 19.4)
            scale(y + 2.6, y + 5.4, s.glow, 41, 46, 20)
            scale(y - 3, y + 9, s.accent, 27, 30.4, 21)
    for y in (-36.5, 19.5):                                 # 継ぎ目の光
        for points in sides([(24, y + 3.4, 17.4), (52, y + 15.2, 15.6), (52, y + 17.4, 15.6), (24, y + 5.6, 17.4)]):
            prism(points, (0, 0, -3), s.glow)
    if s.armored:                                           # 重装型は、びょう留めの板をもう1枚
        for y0, y1 in ((-32, -12), (-3, 15)):
            scale(y0, y1, "steel", 26, 50, 22)
            scale(y0 + 3, y1 - 3, s.accent, 30, 46, 23.6)

def cheeks(s, tip):
    """艦首の頬当て。強襲型は刃の光と重ならないよう、金の縁を付けない"""
    for points in sides([(8, tip, 9), (27, -100, 12), (37, -86, 13.4), (30, -79, 14.6), (14, -86, 17)]):
        prism(points, (0, 0, -13), s.accent)
    if s.twin:
        return
    for points in sides([(7.6, tip - 3, 9.6), (28.6, -101.4, 12.6), (39, -86, 14), (36, -85, 14.4), (26, -98, 13.2), (8, tip + 2, 11)]):
        prism(points, (0, 0, -5), "gold")

def fuselage(s):
    """艦首から艦尾まで通る、稜線のある背骨"""
    def section(y, w, z, low, flat=.42):
        return y, [(-w, low), (-w, low + (z - low) * .45), (-w * flat, z), (w * flat, z), (w, low + (z - low) * .45), (w, low)]
    nose = -s.prow
    loft([section(nose, 2, 7, 1), section(nose + 16, 9, 14, -3), section(-88, 17, 20, -3), section(-60, 20, 25, 8),
          section(-24, 17, 27, 8), section(26, 17, 27, 8), section(58, 14, 25, 8), section(84, 10, 19, 8)], "hull")
    # 艦首の頬当てと、金の縁
    if s.armored:                                           # 重装型は、体当たりできる分厚い艦首
        poly([(-20, -106), (20, -106), (33, -92), (30, -84), (-30, -84), (-33, -92)], -4, 13, s.accent, 1.6, top=.95)
        for points in sides([(9, -109, 15), (21, -105, 14), (36, -90, 16), (31, -86, 18), (18, -97, 18), (9, -99, 18)]):
            prism(points, (0, 0, -16), "steel")
        for points in sides([(11, -106.4, 16.4), (20, -103, 15.6), (31, -91, 17.4), (28, -90, 18.6), (18, -99.6, 18.8), (11, -102, 18.8)]):
            prism(points, (0, 0, -4), "gold")
    else:
        cheeks(s, nose + 9)
    if s.twin:                                              # 強襲型は、艦首の両脇から刃が前へ伸びる
        for points in sides([(17, -84, 18), (15, -116, 12), (20, nose - 3, 9), (25, -110, 12), (32, -84, 16)]):
            prism(points, (0, 0, -8), "hull")
        for points in sides([(22, -88, 18.4), (19, nose + 8, 12), (21.4, nose + 8, 12), (26, -88, 18.4)]):
            prism(points, (0, 0, -1), s.glow)
    # 艦首の稜線と、艦尾へ流れる光の溝
    prism([(-2, nose + 14, 14.6), (2, nose + 14, 14.6), (5, -74, 23.6), (-5, -74, 23.6)], (0, 0, -2.5), s.accent)
    prism([(-5.4, 24, 28), (5.4, 24, 28), (4.4, 82, 21), (-4.4, 82, 21)], (0, 0, -3), "navy")
    for i in range(5):
        y = 27 + i * 10.6
        z = 28.8 - (y - 24) * .12
        w = 3 - i * .22
        prism([(-w, y + 2.6, z), (0, y, z), (w, y + 2.6, z), (w, y + 7.4, z), (0, y + 4.8, z), (-w, y + 7.4, z)], (0, 0, -1.6), s.glow)

def bridge(s):
    """艦橋: V字の風防を深い庇（ひさし）の下に入れ、にらむような顔にする"""
    base = [(0, -73), (15, -58), (18, -36), (11, -25), (-11, -25), (-18, -36), (-15, -58)]
    poly(base, 20, 29, "hull", 1.0, top=.92)
    visor = [(0, -69.4), (13.4, -55.6), (15.6, -40), (-15.6, -40), (-13.4, -55.6)]
    poly(visor, 28.4, 32.4, s.glow, 0, top=.95)
    prism([(0, -61, 33), (12.6, -48, 33), (15.4, -37, 34), (9.4, -26.6, 35), (-9.4, -26.6, 35), (-15.4, -37, 34), (-12.6, -48, 33)], (0, 0, -7), "hull")
    prism([(0, -54.6, 36.2), (7.8, -45.6, 36.4), (6.6, -29.4, 37), (-6.6, -29.4, 37), (-7.8, -45.6, 36.4)], (0, 0, -3), s.accent)
    box(-1.4, -72, 1.4, -57, 31, 34.4, "gold", 0)           # 風防の柱
    for sx in (-1, 1):                                      # 両脇の灯り
        cyl(sx * 14, -33, 1.8, 28, 32, "gred" if sx < 0 else "ggreen", 0, n=8)

def reactor(s):
    """中央の炉心。研究コアの真上にあたる窓を、前後左右の爪が押さえる"""
    turn = [math.tau / 8 + i * math.tau / 4 for i in range(4)]
    plate = lambda r: [(r * math.cos(a), r * math.sin(a)) for a in (i * math.tau / 8 + math.tau / 16 for i in range(8))]
    poly(plate(27), 14, 25.6, "hull", 1.2, top=.88)
    poly(plate(19.4), 25, 28.4, "gold", 0, top=.94)
    poly(plate(15.8), 27, 29, "navy", 0)
    ball(0, 0, 27, 12.4, 12.4, 7, s.glow)
    for a in turn:
        c, n = math.cos(a), math.sin(a)
        at = lambda r, w, z: (c * r - n * w, n * r + c * w, z)
        prism([at(25, -5, 26.4), at(25, 5, 26.4), at(16.5, 3.4, 31.4), at(10.4, 0, 33), at(16.5, -3.4, 31.4)], (0, 0, -5), s.accent)

def stern(s):
    """艦尾: 排気の格子・尾翼・主翼"""
    for sx in (-1, 1):
        x0, x1 = sorted((sx * 15, sx * 33))
        box(x0, 56, x1, 79, 12, 18.5, "steel", 1.0, top=.92)
        for k in range(4):
            box(x0 + 2.6, 59 + k * 4.6, x1 - 2.6, 61.6 + k * 4.6, 18, 19.4, "gorange", 0)
    lean = lambda y, z, out=0: (24 + (z - 14) * .3 + out, y, z)
    for flip in (1, -1):
        m = lambda p: (p[0] * flip, p[1], p[2])
        fin = [lean(30, 14), lean(84, 14), lean(99, s.fin), lean(80, s.fin)]
        prism([m(p) for p in fin], (3.2 * flip, 0, 0), s.accent)
        edge = [lean(26, 14, -.6), lean(33, 14, -.6), lean(83, s.fin + .8, -.6), lean(77, s.fin + .8, -.6)]
        prism([m(p) for p in edge], (4.6 * flip, 0, 0), "hull")
        tip = [lean(82, s.fin - 1.6, -.4), lean(100, s.fin - 1.6, -.4), lean(101, s.fin + 1.4, -.4), lean(82, s.fin + 1.4, -.4)]
        prism([m(p) for p in tip], (4.4 * flip, 0, 0), s.glow)
    if s.wing:
        w = s.wing
        for points in sides([(76, 20, 6), (w, 66, 3), (w, 84, 3), (76, 66, 6)]):
            prism(points, (0, 0, -4), "hull")
        for points in sides([(79, 32, 7), (w - 4, 67, 4.2), (w - 4, 76, 4.2), (79, 58, 7)]):
            prism(points, (0, 0, -2), s.accent)
        for points in sides([(w - 2.4, 60, 5), (w + 1.6, 66, 5), (w + 1.6, 92, 5), (w - 2.4, 86, 5)]):
            prism(points, (0, 0, -5), s.glow)

def canopy(s):
    armour(s)
    fuselage(s)
    reactor(s)
    bridge(s)
    stern(s)
