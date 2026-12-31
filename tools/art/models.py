"""絵の設計図。name: (幅, 高さ, 組み立てる関数, 光の向きの強さ)"""
import math
from kit import poly, box, ring, cyl, tube, ball, rod, circle, mx, both
from card_models import card_body, emblem_weapon, emblem_skill, emblem_sp
import arsenal
import canopy
import bosses

def ship(accent="blue"):
    """accent は船の種類を表す差し色。部屋・砲座の位置はどの種類でも同じにする"""
    outer = [(-38, -95), (38, -95), (58, -72), (70, -34), (70, 40), (59, 70), (42, 88), (-42, 88), (-59, 70), (-70, 40), (-70, -34), (-58, -72)]
    inner = [(-30, -80), (30, -80), (45, -63), (55, -30), (55, 38), (46, 60), (32, 74), (-32, 74), (-46, 60), (-55, 38), (-55, -30), (-45, -63)]
    # 外板（下の縁と、一段高い青い帯）
    ring([(x * 1.0, y * 1.0) for x, y in outer], inner, 0, 12, "hull", 2.6)
    mid0 = [(x * .5 + a * .5, y * .5 + b * .5) for (x, y), (a, b) in zip(outer, inner)]
    b0 = [(m[0] * .72 + o[0] * .28, m[1] * .72 + o[1] * .28) for m, o in zip(mid0, outer)]
    b1 = [(m[0] * .72 + i[0] * .28, m[1] * .72 + i[1] * .28) for m, i in zip(mid0, inner)]
    ring(b0, b1, 11.5, 13.2, accent, 0.5)
    # 内壁の縁
    lip = [(x * .965, y * .975) for x, y in inner]
    ring(inner, lip, 1, 13.0, "steel", 0.4)
    # 床の下地
    poly(inner, 0, 1.2, "navy", 0)

    def inside(x, y):
        n, c = len(inner), False
        for i in range(n):
            (x1, y1), (x2, y2) = inner[i], inner[(i + 1) % n]
            if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1:
                c = not c
        return c
    # 床板（部屋ごとに色を変える）
    s = 7
    for iy in range(-12, 12):
        for ix in range(-9, 9):
            x, y = ix * s + 3.5, iy * s + 3.5
            if not all(inside(x + a, y + b) for a in (-3.4, 3.4) for b in (-3.4, 3.4)):
                continue
            r = math.hypot(x, y)
            if r < 27:
                continue
            if y < -48 and abs(x) < 20:
                mat = "blue"          # 艦橋
            elif y > 44 and abs(x) < 20:
                mat = "steel"         # 整備区画
            elif abs(x) < 8 or abs(y) < 8:
                mat = "steel"         # 通路
            else:
                mat = "navy"
            h = 2.0 + ((ix * 7 + iy * 13) % 3) * 0.12
            box(x - 3.2, y - 3.2, x + 3.2, y + 3.2, 1, h, mat, 0.45)
    # 中央のラボ（丸い壁と計器の輪）
    cyl(0, 0, 26, 1, 2.4, "teal", 0.3, n=48)
    tube(0, 0, 25, 28.5, 1, 10, "hull", 1.0, n=48)
    for i in range(12):
        a = i * math.tau / 12 + math.tau / 24
        x, y = 26.7 * math.cos(a), 26.7 * math.sin(a)
        cyl(x, y, 1.1, 9, 11, "gcyan", 0.2, n=10)
    # 部屋の仕切り
    W = dict(bevel=0.5)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(*sorted((sx * 9, sx * 22))[:1], sy * 46 - 1.2, sorted((sx * 9, sx * 22))[1], sy * 46 + 1.2, 1, 9, "hull", **W)
        x0, x1 = sorted((sx * 21, sx * 23.4))
        box(x0, -78, x1, -70, 1, 9, "hull", **W)
        box(x0, -56, x1, -45, 1, 9, "hull", **W)
        box(x0, 45, x1, 52, 1, 9, "hull", **W)
        box(x0, 64, x1, 73, 1, 9, "hull", **W)
        a0, a1 = sorted((sx * 38, sx * 54))
        box(a0, -30, a1, -27.6, 1, 9, "hull", **W)
        box(a0, 27.6, a1, 30, 1, 9, "hull", **W)
        # 動力管と貯蔵庫（左右の部屋）
        for k in (-14, 0, 14):
            cyl(sx * 46, k, 4.6, 1, 8, "gold" if k else "teal", 0.9)
            cyl(sx * 46, k, 2.2, 8, 9.2, "gorange" if k else "gcyan", 0.3)
        rod(sx * 46, -22, sx * 46, 22, 1.2, 3.2, "steel")
    # 持ち場の操作卓（クルーの立つ場所のすぐ外側）
    for sx in (-1, 1):
        for sy in (-1, 1):
            x0, x1 = sorted((sx * 26, sx * 37))
            y0, y1 = sorted((sy * 67.5, sy * 71.5))
            box(x0, y0, x1, y1, 1, 7, "steel", 0.7)
            box(x0 + 1.5, y0 + 1, x1 - 1.5, y1 - 1, 7, 7.8, "gcyan", 0.2)
            x0, x1 = sorted((sx * 30, sx * 35))
            box(x0, sy * 39 - 2.5, x1, sy * 39 + 2.5, 1, 6, "gold", 0.6)
    # 艦橋（操縦席と前方の窓）
    box(-13, -76, 13, -72, 1, 8, "steel", 0.8)
    for x in (-9, -3, 3, 9):
        box(x - 2, -75.2, x + 2, -72.8, 8, 8.9, "gcyan", 0.2)
    # 整備区画（作業台と工具箱）
    box(-14, 66, 14, 71, 1, 6, "steel", 0.7)
    for x, m in ((-10, "red"), (-4, "gold"), (3, "blue"), (9, "green")):
        box(x - 2, 67, x + 2, 70, 6, 8.5, m, 0.4)
    # 砲座
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl(sx * 45, sy * 77, 10.5, 0, 14.5, "hull", 1.4, n=8)
            cyl(sx * 45, sy * 77, 7.6, 14, 15.6, "steel", 0.7)
            cyl(sx * 45, sy * 77, 4.6, 15.2, 16.4, accent, 0.5)
    # 外板の細部（窓・通気口・航行灯）
    for sx in (-1, 1):
        for y in (-22, -8, 6, 20):
            x0, x1 = sorted((sx * 64.6, sx * 67.4))
            box(x0, y, x1, y + 6, 11, 12.8, "gcyan", 0.4)
        for y in (-34, 33):
            x0, x1 = sorted((sx * 56.5, sx * 68))
            box(x0, y, x1, y + 1.4, 11, 14.0, "steel", 0.3)
        both_x = sorted((sx * 14, sx * 26))
        for k in range(3):
            box(both_x[0], 79 + k * 2.6, both_x[1], 80.4 + k * 2.6, 11, 12.9, "steel", 0.2)
        cyl(sx * 33, -88, 1.6, 11, 14, "gred" if sx < 0 else "ggreen", 0.4, n=10)
    poly([(-10, -93), (10, -93), (14, -84), (-14, -84)], 11, 14, accent, 1.0)
    box(-7, -90.5, 7, -87.5, 14, 14.8, "gcyan", 0.5)
    # 左右の推進器
    for sx in (-1, 1):
        x0, x1 = sorted((sx * 66, sx * 80))
        box(x0, 32, x1, 66, -6, 9, accent, 3.4)
        x0, x1 = sorted((sx * 70, sx * 77))
        box(x0, 38, x1, 48, 8, 10.4, "hull", 0.9)
        box(x0, 51, x1, 53, 8, 10.4, "gcyan", 0.4)
        box(x0, 56, x1, 58, 8, 10.4, "gcyan", 0.4)
        cyl(sx * 64, 70, 8, -8, 5, "gold", 1.6, n=12)
        box(*sorted((sx * 56, sx * 71))[:1], 64, sorted((sx * 56, sx * 71))[1], 77, -8, 3, "gold", 1.6)
    # 中央の噴射口
    box(-15, 84, 15, 93, -6, 7, "steel", 1.8)
    box(-11, 90, 11, 95, -8, 4, "gold", 1.4)

def ship_heavy():
    """重装型: 舷側と艦首に、びょう留めの厚い装甲板を重ねる"""
    ship("teal")
    both(poly, [(57, -68), (69, -62), (80, -34), (80, 22), (72, 30), (64, 30), (64, -30)], -4, 15, "steel", 2.2)
    for y0, y1 in ((-40, -20), (-17, 3), (6, 25)):
        both(poly, [(67, y0), (77.4, y0 + 1.6), (77.4, y1 - 1.6), (67, y1)], 14.5, 17.5, "hull", 1.2)
        for sx in (-1, 1):
            for y in (y0 + 4, y1 - 4):
                cyl(sx * 72.4, y, 1.4, 17, 18.8, "gold", 0.4, n=8)
    poly([(-31, -98), (31, -98), (37, -87), (24, -82), (-24, -82), (-37, -87)], 6, 17, "steel", 1.8)
    for sx in (-1, 1):
        x0, x1 = sorted((sx * 11, sx * 27))
        box(x0, -95.5, x1, -86, 16.5, 19, "hull", 1.0)
        x0, x1 = sorted((sx * 17, sx * 39))
        box(x0, 79, x1, 90, 10, 16, "steel", 1.4)
        box(x0 + 3, 82, x1 - 3, 87, 15.5, 17.4, "teal", 0.6)
    box(-6, -94, 6, -91, 16.5, 18.4, "gcyan", 0.4)

def ship_assault():
    """強襲型: 後ろへ流れる翼と、前へ突き出した2本の刃"""
    ship("navy")
    both(poly, [(65, -30), (72, -14), (83.4, 30), (83.4, 74), (78, 60), (66, 32)], -2, 13, "hull", 1.8)
    both(poly, [(70, -8), (79.6, 31), (79.6, 52), (72, 32)], 12.5, 15, "navy", 0.8)
    both(poly, [(81, 28), (83, 34), (83, 66), (81, 56)], 12.5, 14.6, "gcyan", 0.2)
    both(poly, [(57, -74), (63, -99), (68, -70), (72, -40), (66, -40)], 0, 14, "hull", 1.6)
    both(poly, [(61.6, -72), (63.6, -90), (66, -68), (68, -48), (65.6, -48)], 13.6, 15.4, "gcyan", 0.2)
    poly([(-13, -90), (0, -99.6), (13, -90), (8, -82), (-8, -82)], 13, 17, "hull", 1.4)
    poly([(-4, -90), (0, -95.6), (4, -90), (0, -84)], 16.6, 18, "gorange", 0.3)
    for sx in (-1, 1):
        x0, x1 = sorted((sx * 18, sx * 36))
        box(x0, 80, x1, 90, 10, 14.6, "navy", 1.2)
        box(x0 + 3, 87, x1 - 3, 92, 6, 13, "gorange", 0.6)

def closed(build, style):
    """天井をかぶせた船"""
    def f():
        build()
        canopy.canopy(style)
    return f

def span(sx, a, b):
    """左右対称の部品の x 範囲（sx=-1 なら左側）"""
    return sorted((sx * a, sx * b))

def enemy_normal():
    """偵察機: 前へ張り出した2本の爪と、赤い単眼"""
    both(poly, [(2, -6), (8, -9), (11.4, -2), (10.4, 6), (7, 11), (6.2, 3), (3, 2)], 0, 5, "purple", 1.6)
    both(poly, [(6.6, -7), (9.6, -4), (9.4, 1), (7.4, -1)], 5, 6.6, "bone", 0.6)
    ball(0, -1, 3, 4.8, 7.6, 6.5, "purple")
    ball(0, -5, 5.5, 2.4, 3.0, 5, "bone")
    ball(0, 3.4, 6, 2.6, 2.6, 4, "gred")
    for sx in (-1, 1):
        x0, x1 = span(sx, 4.4, 6.2)
        box(x0, -10, x1, -7, 0, 4, "steel", 0.6)
        cyl(sx * 7.4, 8.6, 0.9, 3, 6, "gred", 0.2, n=8)

def enemy_boss():
    """旗艦: 幅の広い装甲翼・赤い炉心・4つの砲座"""
    # 翼: 下地 → 装甲板3枚 → 縁の発光
    both(poly, [(6, -14), (20, -25), (25, -22), (34, -8), (33, 6), (29, 18), (22, 27), (20.5, 12), (10, 9)], 0, 6, "red", 2.0)
    both(poly, [(12, -12), (20, -20), (23, -18), (20, -6), (12, -4)], 6, 9.5, "bone", 1.2)
    both(poly, [(22, -4), (25.5, -16), (31, -6), (30, 1), (22, 1)], 6, 9, "bone", 1.2)
    both(poly, [(12, -2), (20, -4), (20, 3), (12, 5)], 6, 8.6, "red", 1.0)
    both(poly, [(15, -10.5), (19.5, -15), (18, -8), (15, -7)], 9.5, 10.6, "red", 0.5)
    both(poly, [(25, -8), (27, -11), (28.6, -5), (25, -4)], 9, 10.2, "red", 0.5)
    for sx in (-1, 1):
        for k in range(3):
            x0, x1 = span(sx, 13 + k * 2.4, 14.4 + k * 2.4)
            box(x0, -1, x1, 2.6, 8.4, 9.6, "gorange", 0.2)
        rod(sx * 21, -14, sx * 21, 4, 0.9, 6.4, "steel")
        cyl(sx * 24, 13, 6, 4, 9, "steel", 1.0, n=8)
        cyl(sx * 24, 13, 3.4, 9, 11, "bone", 0.6, n=12)
        cyl(sx * 31.4, 7, 1.4, 5, 9, "gred", 0.4, n=10)
        x0, x1 = span(sx, 3, 9)
        box(x0, -31, x1, -23, 0, 7, "steel", 1.4)
        box(x0 + 1.2, -30, x1 - 1.2, -28.6, 7, 7.8, "gorange", 0.2)
        # 艦首の牙
        poly([(sx * 3, 22), (sx * 9, 17), (sx * 7, 30)][::sx], 2, 8, "bone", 0.9)
    # 胴体
    poly([(-9, -27), (9, -27), (13.5, -13), (12, 13), (5, 28), (-5, 28), (-12, 13), (-13.5, -13)], 0, 10, "red", 3.2)
    both(poly, [(2, -24), (7.4, -24), (10.6, -13), (9, -11.4), (2, -11.4)], 10, 12, "bone", 0.9)
    box(-1, -24, 1, -10, 10, 11, "steel", 0.3)
    for k in range(3):
        box(-5.5 + k, 14 + k * 2.6, 5.5 - k, 15.5 + k * 2.6, 9, 11.2, "steel", 0.3)
    # 炉心
    tube(0, 1, 6.6, 10, 9, 14.5, "bone", 1.1)
    for i in range(6):
        t = i * math.tau / 6 + math.tau / 12
        cyl(8.4 * math.cos(t), 1 + 8.4 * math.sin(t), 1.3, 14, 15.6, "steel", 0.3, n=8)
    ball(0, 1, 8.5, 6.4, 6.4, 6, "gred")
    cyl(0, 23, 3.4, 9, 13, "steel", 0.8, n=10)
    cyl(0, -14, 3.6, 11, 14.5, "steel", 0.8, n=10)

def enemy_barrage():
    """弾幕機: 花びらのように砲口が並ぶ円盤。中心の炉が輪を回す"""
    for i in range(8):
        t = i * math.tau / 8 + math.tau / 16
        c, d = math.cos(t), math.sin(t)
        def at(r, w):
            return (r * c - w * d, r * d + w * c)
        poly([at(16, -7), at(30, -9), at(37, -3), at(37, 3), at(30, 9), at(16, 7)], 0, 6, "purple", 1.8)
        poly([at(20, -4), at(29, -5), at(33, 0), at(29, 5), at(20, 4)], 6, 8.6, "bone", 0.9)
        cyl(*at(34, 0), 2.6, 4, 9.4, "steel", 0.6, n=12)
        cyl(*at(34, 0), 1.5, 9, 10.4, "gpurple", 0.2, n=10)
        rod(*at(17, 0), *at(27, 0), 0.9, 8.8, "steel")
    tube(0, 0, 13, 21, 2, 11, "purple", 2.0, n=40)
    tube(0, 0, 14.4, 17.4, 10.6, 13.4, "bone", 0.8, n=40)
    for i in range(16):
        t = i * math.tau / 16
        cyl(19.2 * math.cos(t), 19.2 * math.sin(t), 0.9, 10.6, 12.2, "gpurple", 0.2, n=8)
    cyl(0, 0, 13, 0, 7, "steel", 0.8, n=32)
    ball(0, 0, 7, 8.4, 8.4, 7, "gpurple")
    for a in (0, math.tau / 3, math.tau * 2 / 3):
        rod(12.6 * math.cos(a), 12.6 * math.sin(a), 7 * math.cos(a), 7 * math.sin(a), 1.5, 12, "steel")
    # 正面の目印（船の方を向く側）
    poly([(-5, 15), (5, 15), (2.6, 23), (-2.6, 23)], 11, 15, "red", 0.9)
    ball(0, 18.4, 14.6, 1.8, 2.2, 2, "gred")

def enemy_summoner():
    """母艦: 大きく開いた2つの格納口から群れを吐き出す"""
    both(poly, [(8, -28), (24, -31), (41, -18), (46, 2), (38, 20), (26, 27), (14, 22), (8, 10)], 0, 8, "green", 2.6)
    both(poly, [(12, -24), (23, -26.4), (31, -19), (29, -13), (12, -13)], 8, 11.4, "bone", 1.2)
    both(poly, [(34, -16), (42, -3), (41, 5), (36, 12), (35, -2)], 8, 11, "bone", 1.1)
    for sx in (-1, 1):
        # 格納口（暗い穴と、縁の灯り）
        x0, x1 = span(sx, 15, 31)
        box(x0, -9, x1, 15, 7, 10.4, "steel", 1.2)
        box(x0 + 2, -7, x1 - 2, 13, 10, 10.8, "navy", 0.2)
        for k in range(4):
            box(x0 + 3.4, -5.2 + k * 4.6, x1 - 3.4, -3.6 + k * 4.6, 10.6, 11.6, "ggreen", 0.2)
        for y in (-7.6, 13):
            box(x0 + 1, y, x1 - 1, y + 0.9, 10.2, 11.4, "gorange", 0.1)
        x0, x1 = span(sx, 14, 24)
        box(x0, -36, x1, -28, 0, 7, "steel", 1.5)
        box(x0 + 1.4, -35, x1 - 1.4, -33.4, 7, 7.8, "gorange", 0.2)
        cyl(sx * 38, 15, 3.2, 6, 10, "steel", 0.7, n=10)
        cyl(sx * 38, 15, 1.6, 10, 11.4, "gred", 0.2, n=10)
    poly([(-9, -33), (9, -33), (13, -18), (12, 14), (6, 31), (-6, 31), (-12, 14), (-13, -18)], 0, 12, "green", 3.4)
    both(poly, [(2, -29), (7, -29), (10, -18), (9, -12), (2, -12)], 12, 14, "bone", 0.9)
    for k in range(4):
        box(-6 + k * .6, 13 + k * 3, 6 - k * .6, 14.6 + k * 3, 11, 13.2, "steel", 0.3)
    tube(0, 0, 5.6, 9, 11, 15.6, "bone", 1.0, n=28)
    ball(0, 0, 11, 5.4, 5.4, 5, "ggreen")

def enemy_citadel():
    """要塞砲台の本体: 分厚い隔壁に守られた炉心"""
    poly([(-30, -30), (30, -30), (40, -16), (40, 12), (28, 26), (-28, 26), (-40, 12), (-40, -16)], 0, 9, "steel", 3.0)
    both(poly, [(14, -26), (28, -26), (36, -14), (36, 8), (26, 21), (16, 21), (22, 6), (22, -10)], 9, 14, "red", 1.6)
    both(poly, [(25, -22), (32, -12), (32, 5), (27, 13), (26.4, 0), (26.4, -12)], 14, 16.4, "bone", 0.9)
    for sx in (-1, 1):
        # 砲台をつなぐ腕の付け根
        x0, x1 = span(sx, 37, 46)
        box(x0, -10, x1, 6, 1, 8, "steel", 1.4)
        for y in (-6, 0):
            box(x0 + 1.4, y, x1 - 1.4, y + 2, 8, 9, "gorange", 0.1)
        x0, x1 = span(sx, 12, 23)
        box(x0, -37, x1, -28, 0, 8, "steel", 1.6)
        box(x0 + 1.6, -36, x1 - 1.6, -34.2, 8, 8.8, "gorange", 0.2)
        for y in (-18, -2, 12):
            cyl(sx * 18.4, y, 1.2, 13.4, 15.4, "gold", 0.3, n=8)
    box(-11, -27, 11, -15, 9, 13, "bone", 1.2)
    for k in range(3):
        box(-8, -25.4 + k * 3.2, 8, -23.8 + k * 3.2, 13, 14.2, "steel", 0.2)
    tube(0, 2, 10.6, 15.4, 8, 16, "bone", 1.4, n=8)
    cyl(0, 2, 10.6, 6, 10, "navy", 0.4, n=8)
    ball(0, 2, 10, 7.6, 7.6, 6, "gred")
    for i in range(8):
        t = i * math.tau / 8 + math.tau / 16
        cyl(13 * math.cos(t), 2 + 13 * math.sin(t), 1.3, 15.4, 17, "steel", 0.3, n=8)
    both(poly, [(3, 24), (12, 24), (9, 33), (5, 33)], 2, 9, "red", 1.0)

def citadel_turret():
    """要塞の砲台（左右共通）: 八角の台座と、2連の太い砲身"""
    poly(circle(0, -2, 14, 8, math.pi / 8), 0, 8, "steel", 2.2)
    poly(circle(0, -2, 10.6, 8, math.pi / 8), 8, 12, "red", 1.4)
    for sx in (-1, 1):
        x0, x1 = span(sx, 1.6, 6.4)
        box(x0, 2, x1, 17, 5, 11, "bone", 1.2)
        box(x0 - 0.5, 13.4, x1 + 0.5, 16.4, 4.6, 11.8, "steel", 0.7)
        box(x0 + 1.2, 17, x1 - 1.2, 18, 6, 10, "gorange", 0.1)
        cyl(sx * 9.4, -8.6, 1.4, 7, 9.6, "gred", 0.2, n=8)
    cyl(0, -4, 4.4, 12, 14.6, "bone", 0.9, n=16)
    ball(0, -4, 14, 2.2, 2.2, 2.2, "gred")

def citadel_turret_wreck():
    """壊れた砲台: 焦げた台座だけが残る"""
    poly([(-11, -8), (-4, -15), (6, -14), (13, -5), (10, 6), (2, 9), (-6, 6), (-13, 2)], 0, 5, "steel", 1.6)
    poly([(-6, -7), (2, -9), (6, -2), (1, 3), (-6, 1)], 5, 6.6, "navy", 0.6)
    poly([(2, 3), (7, 2), (9, 12), (5, 10)], 2, 7, "bone", 0.6)
    poly([(-8, 3), (-4, 2), (-6, 8)], 2, 6, "red", 0.5)
    rod(-3, -10, 4, -1, 0.8, 7, "steel")
    ball(-1, -3, 6, 1.5, 1.2, 1, "gorange")
    ball(3, -6, 5.6, 0.9, 0.9, 0.8, "gorange")

def enemy_sine():
    """波乗り機: エイのように広い翼。左右へ波打って進む"""
    both(poly, [(1, -5), (7, -7), (12, -3), (11.4, 0), (8, 0), (6, 3), (3, 7), (1, 8)], 0, 4, "green", 1.5)
    both(poly, [(5, -5), (9.4, -3.6), (9, -1.6), (5, -1)], 4, 5.4, "bone", 0.5)
    ball(0, 0.5, 3, 3.4, 7.5, 5, "green")
    ball(0, -3.4, 4.5, 2, 2.6, 4, "bone")
    ball(0, 4.2, 5, 1.9, 2.0, 4, "gorange")
    for sx in (-1, 1):
        cyl(sx * 11, -1.4, 0.9, 2, 5, "gorange", 0.2, n=8)
    box(-1.6, -9, 1.6, -6.4, 0, 4, "steel", 0.6)

def enemy_homing():
    """追尾機: 矢じり形の機体と大きな照準器"""
    poly([(0, 11), (5.4, 1), (10, -7), (6, -9.4), (0, -6), (-6, -9.4), (-10, -7), (-5.4, 1)], 0, 5, "orange", 1.6)
    both(poly, [(5, -2), (8.6, -7), (6, -8), (4, -4)], 5, 6.4, "red", 0.5)
    poly([(0, 9), (2.6, 2), (2.6, -4), (-2.6, -4), (-2.6, 2)], 5, 7.4, "bone", 0.8)
    tube(0, -0.6, 2.0, 3.6, 7, 9, "steel", 0.4, n=18)
    ball(0, -0.6, 7, 2.1, 2.1, 3, "gred")
    for sx in (-1, 1):
        x0, x1 = span(sx, 2.6, 5)
        box(x0, -11, x1, -7.6, 0, 4, "steel", 0.6)

def enemy_stopgo():
    """停止機: 六角形の装甲を持つ重い甲虫"""
    poly(circle(0, 0, 9.6, 6, math.pi / 6), 0, 6, "steel", 1.8)
    for i in range(6):
        t = i * math.tau / 6
        x, y = 6.6 * math.cos(t), 6.6 * math.sin(t)
        cyl(x, y, 2.0, 5.6, 7.4, "bone", 0.5, n=6)
    cyl(0, 0, 4.8, 6, 8.6, "green", 1.2, n=6)
    ball(0, 0, 8, 2.2, 2.2, 2.4, "ggreen")
    for sx in (-1, 1):
        poly([(sx * 5, 6), (sx * 8.4, 4), (sx * 6.6, 11)][::sx], 1, 5, "green", 0.7)
        x0, x1 = span(sx, 2.4, 5.4)
        box(x0, -11, x1, -8, 0, 4, "steel", 0.6)

def enemy_orbit():
    """周回機: 回転する輪の中に目がある円盤"""
    tube(0, 0, 7, 10.6, 0, 5, "purple", 1.4, n=30)
    for i in range(8):
        t = i * math.tau / 8 + math.tau / 16
        cyl(8.8 * math.cos(t), 8.8 * math.sin(t), 0.9, 4.6, 6.6, "gpurple", 0.2, n=8)
    box(-9, -1.4, 9, 1.4, 0.6, 3.4, "steel", 0.4)
    box(-1.4, -9, 1.4, 9, 0.6, 3.4, "steel", 0.4)
    ball(0, 0, 3, 4.4, 4.4, 5, "bone")
    ball(0, 1, 5, 2.2, 2.2, 4.4, "gpurple")

def enemy_swarm():
    """群れの小型機: 羽虫のような三角の機体"""
    both(poly, [(0.6, -3), (6, -5.6), (5.4, -1), (2, 2)], 0, 3, "green", 0.8)
    ball(0, 0, 2, 2.2, 5.2, 4, "green")
    ball(0, 2.8, 3.4, 1.4, 1.5, 3, "gred")
    ball(0, -2.4, 3.6, 1.2, 1.4, 2.6, "bone")

def enemy_kamikaze():
    """特攻機: 赤熱した弾頭と逆立つ刃"""
    both(poly, [(2, -8), (10, -10.4), (6, -3.6), (8.6, -2.4), (4, 2), (2, 2)], 0, 4, "red", 1.0)
    poly([(0, 11), (3.6, 5), (4, -6), (-4, -6), (-3.6, 5)], 0, 6, "red", 1.4)
    ball(0, 5, 4, 2.9, 4.6, 4.5, "gorange")
    box(-3.2, -3, 3.2, -1.4, 5.8, 7.2, "bone", 0.4)
    box(-3.2, -0.2, 3.2, 1.2, 5.8, 7.2, "bone", 0.4)
    box(-2.6, -10.6, 2.6, -5.6, 0, 5, "steel", 0.8)

def enemy_heavy():
    """重装機: 幅広の装甲板と2門の砲"""
    both(poly, [(4, -11), (14, -14), (19, -8), (19, 5), (14, 12), (8, 9), (4, 9)], 0, 6, "orange", 1.8)
    both(poly, [(8, -9), (14, -11), (16.6, -6), (16, -1), (8, -1)], 6, 9, "bone", 1.1)
    both(poly, [(9, 1.4), (16, 1.4), (15, 6), (12, 8.6), (9, 7)], 6, 8.4, "bone", 0.9)
    poly([(-5, -14), (5, -14), (7, -6), (6.4, 8), (3, 14), (-3, 14), (-6.4, 8), (-7, -6)], 0, 9, "orange", 2.4)
    box(-3.4, -11, 3.4, -6, 9, 11, "steel", 0.8)
    for k in range(3):
        box(-2.6, -10.2 + k * 1.6, 2.6, -9.4 + k * 1.6, 11, 11.6, "gorange", 0.1)
    tube(0, 2, 2.8, 4.8, 8.6, 11, "steel", 0.6, n=20)
    ball(0, 2, 8.6, 2.9, 2.9, 3.6, "gorange")
    for sx in (-1, 1):
        cyl(sx * 17, 5, 1.0, 5, 8, "gred", 0.2, n=8)
        x0, x1 = span(sx, 6, 11)
        box(x0, -16, x1, -11, 0, 5, "steel", 1.0)

def enemy_column():
    """縦列の狙撃機: 長い2本の軌条と充電球"""
    for sx in (-1, 1):
        x0, x1 = span(sx, 2.4, 5)
        box(x0, -7, x1, 11, 0, 5, "steel", 0.8)
        box(x0 + 0.8, 1, x1 - 0.8, 9.6, 5, 6, "gpurple", 0.2)
    both(poly, [(4, -8), (10.6, -9), (10, 0), (6, 4), (4, 4)], 0, 4.6, "purple", 1.4)
    both(poly, [(6, -6.6), (9, -7), (8.6, -2), (6, 0)], 4.6, 6, "bone", 0.5)
    poly(circle(0, -4.6, 4.6, 8, math.pi / 8), 0, 7, "purple", 1.6)
    ball(0, -4.6, 6.4, 2.3, 2.3, 3, "gpurple")
    box(-2.4, -11.4, 2.4, -8, 0, 4, "steel", 0.7)

def enemy_guardian():
    """盾持ち機: 幅の広い装甲の胴と、盾を張る2本の腕"""
    both(poly, [(6, -14), (15, -12), (20, -4), (21, 8), (17, 15), (13, 15), (14, 6), (8, 2)], 0, 6, "red", 1.8)
    both(poly, [(14, -8), (18, -3), (18.6, 7), (16, 11), (15.6, 4), (12, -2)], 6, 8.8, "bone", 1.0)
    poly([(-7, -15), (7, -15), (10, -7), (9, 5), (4, 11), (-4, 11), (-9, 5), (-10, -7)], 0, 9, "red", 2.4)
    poly([(-5, -8), (5, -8), (6, 1), (0, 7), (-6, 1)], 9, 11.4, "bone", 1.2)
    ball(0, -1, 11, 2.8, 2.8, 3, "gorange")
    for sx in (-1, 1):
        ball(sx * 15.4, 14.4, 5, 2.6, 2.6, 3.4, "gorange")
        tube(sx * 15.4, 14.4, 2.6, 3.8, 3, 7, "steel", 0.4, n=16)
        x0, x1 = span(sx, 3, 8)
        box(x0, -18, x1, -13, 0, 6, "steel", 1.0)

def enemy_squad():
    """編隊機: 細身の戦闘機。後ろへ引いた翼に赤い帯"""
    both(poly, [(2, 1), (10.6, -7), (10.6, -9.6), (7, -9.6), (2, -6)], 0, 3.6, "red", 1.0)
    both(poly, [(6.4, -5.2), (9.4, -8), (7.4, -8.6), (5, -6)], 3.6, 4.8, "bone", 0.4)
    poly([(0, 11.4), (2.4, 5), (3, -5), (1.8, -9), (-1.8, -9), (-3, -5), (-2.4, 5)], 0, 5.4, "bone", 1.2)
    ball(0, 2.4, 5, 1.5, 3.0, 2.6, "gred")
    box(-1.0, -7.6, 1.0, -3, 5, 6.2, "red", 0.3)
    for sx in (-1, 1):
        rod(sx * 6.2, -4, sx * 6.2, 3.4, 0.9, 2.6, "steel")
        x0, x1 = span(sx, 2.2, 4.2)
        box(x0, -11, x1, -8, 0, 3.6, "steel", 0.5)

def enemy_splitter():
    """分裂機: 3つの殻が、光る継ぎ目でくっついている"""
    ball(0, 0, 3, 3.6, 3.6, 6, "gpurple")
    for k in range(3):
        a = math.pi / 2 + k * math.tau / 3
        cx, cy = 7.8 * math.cos(a), 7.8 * math.sin(a)
        ball(cx, cy, 2, 7.4, 7.4, 6.4, "green")
        poly(circle(cx * 1.16, cy * 1.16, 3.6, 6, a), 6, 8.8, "bone", 1.0)
        ball(cx * 1.16, cy * 1.16, 8.4, 1.7, 1.7, 1.8, "gpurple")
        b = a + math.pi / 3
        rod(3.4 * math.cos(b), 3.4 * math.sin(b), 7.4 * math.cos(b), 7.4 * math.sin(b), 0.6, 6, "gpurple")

def enemy_fragment():
    """分裂体: 分裂機の殻1つ分"""
    ball(0, 0, 2, 5, 5, 5, "green")
    poly(circle(0, 0.4, 3, 6, math.pi / 2), 5, 7.6, "bone", 0.8)
    ball(0, 0.4, 7, 1.6, 1.6, 1.6, "gpurple")
    for sx in (-1, 1):
        box(*[v for pair in zip(span(sx, 2, 4), (-6.4, -3.4)) for v in pair], 0, 3, "steel", 0.5)

def enemy_lancer():
    """光線砲機: 船より長い砲身と、溜めた光を見せる充電筒"""
    both(poly, [(3, -14), (12, -12), (15, -4), (12, 4), (6, 5), (4, 0)], 0, 5.4, "purple", 1.6)
    both(poly, [(7, -10), (11, -9), (12.6, -3.4), (10, 1), (7, 0)], 5.4, 7.6, "bone", 0.8)
    box(-4.4, -13, 4.4, 4, 0, 8, "purple", 1.6)
    for sx in (-1, 1):
        x0, x1 = span(sx, 1.8, 4.6)
        box(x0, 2, x1, 19, 1, 6.4, "steel", 0.9)
        box(x0 + 0.3, 16, x1, 19.4, 1, 7.4, "bone", 0.5)
        x0, x1 = span(sx, 5, 10)
        box(x0, -17, x1, -12.6, 0, 4.6, "steel", 0.8)
    box(-0.9, 5, 0.9, 16, 3, 5, "gred", 0.2)
    tube(0, -5, 3.0, 5.0, 8, 10, "bone", 0.5, n=20)
    ball(0, -5, 8.4, 2.6, 2.6, 3.0, "gred")

def enemy_leech():
    """吸着機: 4本の爪で船体をつかみ、管で力を吸う"""
    for sx in (-1, 1):
        poly([(sx * 3, 1), (sx * 8.4, 2), (sx * 10, 7), (sx * 7, 11), (sx * 7.4, 7.6), (sx * 6, 5), (sx * 3, 5)][::sx], 1, 4.4, "steel", 0.8)
        poly([(sx * 3, -5), (sx * 9, -7), (sx * 11.4, -3), (sx * 10.6, 2), (sx * 9, -2), (sx * 7, -3.4), (sx * 3, -1)][::sx], 0, 3.6, "steel", 0.7)
    ball(0, -2, 3, 5.4, 6.6, 6, "purple")
    poly([(-3, -7), (3, -7), (2.4, -2), (-2.4, -2)], 6, 9, "bone", 0.8)
    tube(0, 2.6, 1.6, 3.0, 5, 8, "steel", 0.4, n=16)
    ball(0, 2.6, 5, 1.8, 1.8, 3, "gpurple")
    box(-1.2, 4, 1.2, 10.4, 1, 4, "gpurple", 0.4)
    for sx in (-1, 1):
        ball(sx * 3.0, -1.4, 7.4, 1.1, 1.1, 1.2, "gpurple")

def enemy_gatler():
    """速射機: 丸い弾倉を2つ抱え、束ねた砲身を前へ突き出す"""
    both(poly, [(4, -12), (10, -13), (13, -6), (12, 3), (8, 6), (4, 4)], 0, 5.6, "orange", 1.6)
    for sx in (-1, 1):
        cyl(sx * 9.4, -4, 4.6, 4, 9, "steel", 1.0, n=16)
        cyl(sx * 9.4, -4, 2.2, 9, 10.4, "gorange", 0.4, n=12)
        x0, x1 = span(sx, 3, 7)
        box(x0, -16, x1, -11.6, 0, 5, "steel", 0.8)
    poly([(-5, -13), (5, -13), (6, -4), (4.6, 5), (-4.6, 5), (-6, -4)], 0, 8.4, "orange", 2.0)
    box(-3, -10, 3, -5, 8.4, 10.4, "bone", 0.8)
    for x in (-2.6, 0, 2.6):
        box(x - 1.0, 4, x + 1.0, 15.4, 2, 6.4, "steel", 0.5)
    box(-4.2, 9, 4.2, 11, 1.6, 7.2, "bone", 0.5)
    ball(0, 0, 8, 2.2, 2.2, 2.6, "gorange")

def enemy_battery():
    """砲列機: 横に長い砲台。4門の砲を並べる"""
    poly([(-21, -8), (-17, -12), (17, -12), (21, -8), (21, 3), (17, 7), (-17, 7), (-21, 3)], 0, 6.4, "red", 2.0)
    for k in range(4):
        x = -15.6 + k * 10.4
        box(x - 4, -9, x + 4, 4, 6.4, 9, "bone", 1.0)
        box(x - 1.7, 1, x + 1.7, 13.4, 3, 7.6, "steel", 0.7)
        box(x - 2.3, 11, x + 2.3, 13.8, 2.6, 8, "bone", 0.4)
        box(x - 1.8, -6.4, x + 1.8, -4.6, 9, 10, "gred", 0.2)
    for sx in (-1, 1):
        x0, x1 = span(sx, 7, 13)
        box(x0, -15.4, x1, -11, 0, 5, "steel", 0.8)
    ball(0, -2.4, 8, 1.8, 1.8, 2.4, "gred")

def enemy_runner():
    """疾走機: 針のように細い胴と、後ろへ反った大きな推進器"""
    poly([(0, 14), (2.8, 5), (3.4, -6), (-3.4, -6), (-2.8, 5)], 0, 6, "green", 1.6)
    both(poly, [(2.6, 2), (10.6, -8), (11, -13.4), (7.4, -10), (3, -6)], 0, 4, "green", 1.0)
    both(poly, [(4.4, -2.4), (8.6, -8), (8.4, -9.4), (4.4, -5.6)], 4, 5.2, "bone", 0.4)
    ball(0, 4.6, 5, 1.4, 3.2, 2.6, "ggreen")
    box(-1.4, -5, 1.4, 0.4, 6, 7.2, "bone", 0.4)
    for sx in (-1, 1):
        x0, x1 = span(sx, 1, 4.4)
        box(x0, -14, x1, -6.4, 0, 5, "steel", 0.8)
        box(x0 + 0.6, -14.4, x1 - 0.6, -13, 1, 4, "ggreen", 0.2)

def enemy_spiral():
    """渦巻機: 3枚の曲がった羽を持つ風車"""
    for k in range(3):
        a = k * math.tau / 3 + 0.5
        def at(r, t):
            return (r * math.cos(a + t), r * math.sin(a + t))
        poly([at(3, -0.9), at(8.4, -0.6), at(12.8, 0.05), at(13.6, 0.95), at(10, 0.8), at(6, 0.95), at(3, 1.1)], 0, 5, "purple", 1.2)
        poly([at(6, -0.3), at(9.8, -0.1), at(11.6, 0.5), at(8.4, 0.5), at(6, 0.4)], 5, 6.2, "bone", 0.4)
        x, y = at(12.0, 0.86)
        cyl(x, y, 1.0, 4, 6.4, "gpurple", 0.2, n=8)
    ball(0, 0, 3, 4.8, 4.8, 5.4, "purple")
    tube(0, 0, 2.6, 4.0, 7, 9, "steel", 0.4, n=20)
    ball(0, 0, 7, 2.2, 2.2, 3, "gpurple")

def enemy_bulwark():
    """重殻機: 六角の殻を何枚も重ねた、岩のような塊"""
    poly(circle(0, 0, 19.6, 8, math.pi / 8), 0, 6, "steel", 2.4)
    for k in range(6):
        a = k * math.tau / 6 + math.pi / 6
        poly(circle(12.2 * math.cos(a), 12.2 * math.sin(a), 7.0, 6, a), 5, 10.4, "bone", 1.8)
        cyl(12.2 * math.cos(a), 12.2 * math.sin(a), 1.7, 10, 11.4, "steel", 0.4, n=6)
    poly(circle(0, 0, 8.4, 6, 0), 5, 13, "bone", 2.2)
    poly(circle(0, 0, 4.6, 6, 0), 13, 14.6, "red", 0.8)
    ball(0, 0, 14, 2.2, 2.2, 2.2, "gred")
    for k in range(6):
        a = k * math.tau / 6
        rod(7.6 * math.cos(a), 7.6 * math.sin(a), 17 * math.cos(a), 17 * math.sin(a), 0.6, 6.4, "gred")

def enemy_regenerator():
    """再生機: 脈打つ緑の核を、開いた4枚の殻が包む"""
    ball(0, 0, 2, 9.4, 9.4, 7, "green")
    for k in range(4):
        a = k * math.tau / 4 + math.pi / 4
        c, s = math.cos(a), math.sin(a)
        def at(r, w):
            return (r * c - w * s, r * s + w * c)
        poly([at(5.4, -4), at(11, -6.4), at(15.4, -3), at(15.4, 3), at(11, 6.4), at(5.4, 4)], 0, 8, "bone", 1.8)
        poly([at(8.4, -2.6), at(12.6, -2), at(12.6, 2), at(8.4, 2.6)], 8, 9.4, "green", 0.6)
    ball(0, 0, 6, 5, 5, 5.6, "ggreen")
    box(-1.2, -9.6, 1.2, 9.6, 4, 7.4, "ggreen", 0.4)
    box(-9.6, -1.2, 9.6, 1.2, 4, 7.4, "ggreen", 0.4)
    for sx in (-1, 1):
        x0, x1 = span(sx, 2, 5)
        box(x0, -14.6, x1, -8, 0, 4.6, "steel", 0.7)

def gun_normal():
    """通常砲: 短い二段の砲身。砲口は下"""
    box(-4.5, -8, 4.5, 1, 0, 6, "hull", 1.4)
    box(-3, -6.5, 3, -2.5, 6, 7.4, "blue", 0.6)
    box(-2.6, 0, 2.6, 9, 1, 5, "steel", 0.9)
    box(-3.2, 7.5, 3.2, 10, 0.6, 5.6, "gold", 0.6)
    box(-1.2, -1.5, 1.2, 0.2, 6, 7.2, "gcyan", 0.2)

def gun_small(length, mat):
    """敵の小さな砲"""
    def f():
        box(-2.5, -length * .5, 2.5, -length * .5 + 4, 0, 4, mat, 0.8)
        box(-1.3, -length * .5 + 3, 1.3, length * .5, 0.5, 3, "steel", 0.4)
    return f

def bullet(mat, w=3.0, h=9.0):
    def f():
        ball(0, 0, 0, w * .5, h * .5, 2, mat)
    return f

def _gun_base(body="hull", accent="blue"):
    """砲の共通の台座（回転軸は原点）"""
    box(-4.8, -9, 4.8, 1.6, 0, 6, body, 1.4)
    box(-3, -7.6, 3, -3.6, 6, 7.4, accent, 0.6)

def gun_penetrate():
    """貫通砲: 細く長い針の砲身"""
    _gun_base("hull", "purple")
    rod(0, 0, 0, 12, 1.5, 3, "steel")
    for y in (2.6, 5.4, 8.2):
        box(-2.4, y, 2.4, y + 1.1, 1, 5, "hull", 0.2)
    box(-1, 10.6, 1, 12.4, 1.6, 4.8, "gpurple", 0.2)

def gun_explosion():
    """榴弾砲: 太い筒"""
    _gun_base("hull", "gold")
    cyl(0, 3, 4.6, 0, 6.4, "gold", 1.0, n=12)
    box(-4, 2, 4, 10.6, 0, 7, "steel", 1.6)
    box(-4.8, 8.8, 4.8, 11.6, 0, 7.6, "gold", 0.9)
    box(-2.2, 9.6, 2.2, 11, 7.4, 8.2, "gorange", 0.2)

def gun_laser():
    """レーザー砲: 集光環が並ぶ"""
    _gun_base("hull", "blue")
    box(-1.6, 0, 1.6, 11, 1, 4.6, "blue", 0.6)
    for y, w in ((2, 4), (5, 3.6), (8, 3.2)):
        box(-w, y, w, y + 1.5, 0.6, 6, "hull", 0.3)
    ball(0, 10.8, 4, 1.8, 1.8, 2.6, "gred")
    box(-1, -6.6, 1, -4.6, 7.4, 8.2, "gred", 0.1)

def gun_piercing():
    """貫通レーザー砲: 2本の軌条に挟まれた光"""
    _gun_base("hull", "teal")
    for sx in (-1, 1):
        x0, x1 = span(sx, 1.8, 3.8)
        box(x0, 0, x1, 12, 0.6, 5.4, "hull", 0.6)
    box(-1.2, 1, 1.2, 11.4, 1, 4, "gcyan", 0.2)

def gun_flame():
    """火炎放射器: 燃料槽と広がる口"""
    _gun_base("steel", "orange")
    for sx in (-1, 1):
        ball(sx * 3.4, -5.4, 5, 2.2, 3.8, 3.4, "orange")
    box(-1.8, 0, 1.8, 7, 1, 5, "steel", 0.6)
    poly([(-1.8, 6.4), (1.8, 6.4), (4.2, 11.4), (-4.2, 11.4)], 0.6, 6, "orange", 0.8)
    box(-2.4, 9.8, 2.4, 11, 6, 6.8, "gorange", 0.1)

def gun_cold():
    """冷気砲: 霜の付いた放熱板"""
    _gun_base("hull", "teal")
    for sx in (-1, 1):
        ball(sx * 3.4, -5.4, 5, 2.2, 3.8, 3.4, "teal")
    box(-1.6, 0, 1.6, 8, 1, 5, "steel", 0.6)
    for y in (1.6, 3.8, 6.0):
        box(-3.6, y, 3.6, y + 1.0, 0.6, 5.6, "teal", 0.2)
    poly([(-2, 7.6), (2, 7.6), (4, 11.4), (-4, 11.4)], 0.6, 6, "hull", 0.8)
    box(-2.2, 9.8, 2.2, 11, 6, 6.8, "gcyan", 0.1)

def gun_scatter():
    """散弾砲: 扇に開いた3本の砲身"""
    _gun_base("hull", "gold")
    for a in (-0.34, 0, 0.34):
        rod(math.sin(a) * 1, 0, math.sin(a) * 12, math.cos(a) * 11, 1.5, 3, "steel")
        x, y = math.sin(a) * 11.6, math.cos(a) * 10.6
        cyl(x, y, 1.9, 1, 5.6, "gold", 0.4, n=10)
    box(-3.8, 1.2, 3.8, 3.2, 0.6, 6, "gold", 0.4)

def gun_swarm():
    """群れの小型機の砲"""
    rod(0, -1, 0, 4, 1.1, 2, "steel")
    ball(0, 3.4, 2.4, 1.1, 1.1, 1.6, "gred")

def bullet_lance(mat):
    """貫通弾: 細長い光の槍"""
    def f():
        ball(0, 0, 0, 1.9, 10.5, 2, mat)
        ball(0, 6, 0.4, 2.9, 3.4, 2, mat)
    return f

def bullet_bomb(mat, shell):
    """炸裂弾: 殻に入った光の玉"""
    def f():
        for i in range(4):
            t = i * math.tau / 4 + math.tau / 8
            poly([(6 * math.cos(t - .5), 6 * math.sin(t - .5)), (10 * math.cos(t), 10 * math.sin(t)), (6 * math.cos(t + .5), 6 * math.sin(t + .5))], 0, 3, shell, 0.5)
        tube(0, 0, 4.6, 7.6, 0, 5, shell, 1.2, n=24)
        ball(0, 0, 3, 5, 5, 5, mat)
    return f

def nut(x, y, r, z):
    """六角ナット（角を大きく落とし、斜めの面で光らせる）"""
    ring(circle(x, y, r, 6, .3), circle(x, y, r * .3, 6, .3), z, z + r * .8, "silver", r * .26)

def gear(x, y, r, z, teeth=8):
    """歯車（縁と軸受けを高くして、段差で光らせる）"""
    for i in range(teeth):
        a = i * math.tau / teeth
        c, s = math.cos(a), math.sin(a)
        px, py = x + r * .9 * c, y + r * .9 * s
        w = r * .25
        poly([(px - s * w - c * w, py + c * w - s * w), (px + s * w - c * w, py - c * w - s * w),
              (px + s * w + c * w, py - c * w + s * w), (px - s * w + c * w, py + c * w + s * w)], z, z + r * .5, "silver", 0.6)
    tube(x, y, r * .56, r * .9, z, z + r * .6, "silver", r * .16, n=20)
    tube(x, y, r * .2, r * .62, z, z + r * .3, "silver", 0.2, n=20)
    tube(x, y, r * .18, r * .42, z, z + r * .7, "silver", r * .1, n=12)

def scrap_small():
    """スクラップ（小）: ナット1つ"""
    nut(0, 0, 7.4, 0)

def scrap_medium():
    """スクラップ（中）: 歯車"""
    gear(0, 0, 8.8, 0)

def scrap_large():
    """スクラップ（大）: 割れた装甲板に、歯車とナットが付いた塊"""
    poly([(-13, -7), (-3, -12), (5, -10), (4, -2), (10, 3), (5, 11), (-6, 12), (-9, 5), (-14, 2)], 0, 3.6, "silver", 1.6, top=.9)
    for x, y in ((-9.6, -4.6), (-4, -8.4), (3.4, 7.6)):
        cyl(x, y, 1.3, 3, 5, "steel", 0.4, n=8)
    gear(5, -3.6, 8, 4)
    nut(-5.4, 5, 5.2, 3.6)

def orb(r, bands, shell="orb", light="ggold"):
    """エナジーコア（金）・リペアコア（緑）: 光を抱えた球。大きいほど、巻き付く輪が増える"""
    def f():
        ball(0, 0, 0, r, r, r, shell)
        ball(-r * .16, -r * .16, r * .42, r * .62, r * .62, r * .62, light)
        if bands >= 1:
            tube(0, 0, r * 1.14, r * 1.36, -1, 1.6, shell, 0.4)
        if bands >= 2:
            for i in range(4):
                a = i * math.tau / 4 + math.tau / 8
                ball(r * 1.25 * math.cos(a), r * 1.25 * math.sin(a), 2, 2.2, 2.2, 2.2, light)
    return f

MODELS = {
    **arsenal.MODELS,
    **bosses.MODELS,
    "ship": (168, 200, ship, 0.9),
    "enemy_normal": (24, 24, enemy_normal, 0.6),
    "enemy_boss": (70, 64, enemy_boss, 0.6),
    "enemy_barrage": (80, 80, enemy_barrage, 0.6),
    "enemy_summoner": (96, 74, enemy_summoner, 0.6),
    "enemy_citadel": (96, 76, enemy_citadel, 0.6),
    "citadel_turret": (32, 38, citadel_turret, 0.6),
    "citadel_turret_wreck": (32, 38, citadel_turret_wreck, 0.6),
    "gun_normal": (12, 22, gun_normal, 0.6),
    "enemy_sine": (26, 20, enemy_sine, 0.6),
    "enemy_homing": (22, 24, enemy_homing, 0.6),
    "enemy_stopgo": (22, 24, enemy_stopgo, 0.6),
    "enemy_orbit": (24, 24, enemy_orbit, 0.6),
    "enemy_swarm": (14, 14, enemy_swarm, 0.6),
    "enemy_kamikaze": (22, 24, enemy_kamikaze, 0.6),
    "enemy_heavy": (40, 34, enemy_heavy, 0.6),
    "enemy_column": (24, 24, enemy_column, 0.6),
    "enemy_guardian": (46, 40, enemy_guardian, 0.6),
    "enemy_squad": (24, 26, enemy_squad, 0.6),
    "enemy_splitter": (34, 34, enemy_splitter, 0.6),
    "enemy_fragment": (14, 16, enemy_fragment, 0.6),
    "enemy_lancer": (34, 42, enemy_lancer, 0.6),
    "enemy_leech": (26, 26, enemy_leech, 0.6),
    "enemy_gatler": (32, 34, enemy_gatler, 0.6),
    "enemy_battery": (46, 32, enemy_battery, 0.6),
    "enemy_runner": (26, 30, enemy_runner, 0.6),
    "enemy_spiral": (30, 30, enemy_spiral, 0.6),
    "enemy_bulwark": (44, 44, enemy_bulwark, 0.6),
    "enemy_regenerator": (36, 38, enemy_regenerator, 0.6),
    "gun_penetrate": (14, 28, gun_penetrate, 0.6),
    "gun_explosion": (14, 26, gun_explosion, 0.6),
    "gun_laser": (14, 28, gun_laser, 0.6),
    "gun_piercing": (14, 28, gun_piercing, 0.6),
    "gun_flame": (14, 26, gun_flame, 0.6),
    "gun_cold": (14, 26, gun_cold, 0.6),
    "gun_scatter": (16, 28, gun_scatter, 0.6),
    "bullet_lance_player": (8, 24, bullet_lance("gcyan"), 0.0),
    "bullet_lance_enemy": (8, 24, bullet_lance("gred"), 0.0),
    "bullet_bomb_player": (22, 22, bullet_bomb("gcyan", "blue"), 0.6),
    "bullet_bomb_enemy": (22, 22, bullet_bomb("gorange", "red"), 0.6),
    "scrap_small": (18, 18, scrap_small, 0.8),
    "scrap_medium": (22, 22, scrap_medium, 0.8),
    "scrap_large": (32, 28, scrap_large, 0.8),
    "energy_core_small": (14, 14, orb(5.8, 0), 0.7),
    "energy_core_medium": (22, 22, orb(7.2, 1), 0.7),
    "energy_core_large": (32, 32, orb(10, 2), 0.7),
    "repair_core_small": (14, 14, orb(5.8, 0, "rorb", "ggreen"), 0.7),
    "repair_core_medium": (22, 22, orb(7.2, 1, "rorb", "ggreen"), 0.7),
    "repair_core_large": (32, 32, orb(10, 2, "rorb", "ggreen"), 0.7),
    "gun_swarm": (4, 12, gun_swarm, 0.6),
    # タイトルのデモ用の縮小版（最後の値が倍率）
    "ship_icon": (72, 84, ship, 0.9, 0.42),
    "ship_small": (118, 144, closed(ship, canopy.STANDARD), 0.9, 0.55),
    "ship_heavy": (168, 200, ship_heavy, 0.9),
    "ship_heavy_icon": (72, 84, ship_heavy, 0.9, 0.42),
    "ship_assault": (168, 200, ship_assault, 0.9),
    "ship_assault_icon": (72, 84, ship_assault, 0.9, 0.42),
    "gun_normal_small": (10, 18, gun_normal, 0.6, 0.75),
    "gun_laser_small": (12, 22, gun_laser, 0.6, 0.75),
    "gun_explosion_small": (12, 20, gun_explosion, 0.6, 0.75),
    "gun_flame_small": (12, 20, gun_flame, 0.6, 0.75),
    "gun_enemy": (6, 10, gun_small(9, "bone"), 0.6),
    "gun_boss": (10, 16, gun_small(15, "bone"), 0.6),
    "bullet_player": (6, 14, bullet("gcyan", 3.4, 12), 0.0),
    "bullet_enemy": (6, 14, bullet("gred", 3.4, 12), 0.0),
    # 研究カード（本体と、窓に浮かぶ紋章）
    "card_common": (124, 244, card_body("common"), 0.9),
    "card_rare": (124, 244, card_body("rare"), 0.9),
    "card_epic": (124, 244, card_body("epic"), 0.9),
    "card_legendary": (124, 244, card_body("legendary"), 0.9),
    "card_evolution": (124, 244, card_body("evolution"), 0.9),
    "emblem_ship": (54, 64, ship, 0.9, 0.31),
    "emblem_weapon": (54, 60, emblem_weapon, 0.9),
    "emblem_skill": (60, 60, emblem_skill, 0.9),
    "emblem_sp": (60, 60, emblem_sp, 0.9),
}
