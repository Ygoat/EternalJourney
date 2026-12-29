"""研究カードの立体モデル。本体（レアリティごと）と、窓に浮かべる紋章（強化対象ごと）。
本体は 108×216 ドット。原点はカードの中心で、冠や翼は外へはみ出す"""
import math
from kit import poly, box, ring, cyl, tube, ball, rod

HW, HH = 54, 108                    # 本体の半分の幅・高さ
WINDOW = (-43, -84, 43, -10)        # 窓（中は絵を描かず、ゲーム側で背景を動かす）
NAME = (-49, -10, 49, 13)           # 名前の板
PANEL = (-46, 17, 46, 82)           # 効果の板
PLATE = (-34, 86, 34, 103)          # レアリティの板

# 面・枠・縁・灯
LOOK = {
    "common": ("navy", "steel", "hull", "gcyan"),
    "rare": ("navy", "blue", "hull", "gcyan"),
    "epic": ("navy", "purple", "gold", "gpurple"),
    "legendary": ("navy", "gold", "hull", "gorange"),
    "evolution": ("navy", "teal", "gold", "ggreen"),
}
PIPS = {"common": 1, "rare": 2, "epic": 3, "legendary": 4, "evolution": 5}

def cut(x0, y0, x1, y1, c):
    """角を斜めに落とした四角"""
    return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]

def frame(x0, y0, x1, y1, c, w, z0, z1, mat, bevel=1.0):
    ring(cut(x0, y0, x1, y1, c), cut(x0 + w, y0 + w, x1 - w, y1 - w, max(0.5, c - w * .59)), z0, z1, mat, bevel)

def gem(x, y, r, z, mat):
    poly([(x, y - r), (x + r, y), (x, y + r), (x - r, y)], z, z + r, mat, 0.4, top=0.45)

def card_body(rarity):
    face, metal, trim, glow = LOOK[rarity]
    rank = PIPS[rarity]
    def f():
        x0, y0, x1, y1 = WINDOW
        # 台: 窓の所だけ空ける（上・下・左右の4枚）
        poly([(-HW + 7, -HH), (HW - 7, -HH), (HW, -HH + 7), (HW, y0), (-HW, y0), (-HW, -HH + 7)], 0, 4, face, 0.8)
        poly([(-HW, y1), (HW, y1), (HW, HH - 7), (HW - 7, HH), (-HW + 7, HH), (-HW, HH - 7)], 0, 4, face, 0.8)
        box(-HW, y0, x0, y1, 0, 4, face, 0.3)
        box(x1, y0, HW, y1, 0, 4, face, 0.3)
        # 外枠は二段
        frame(-HW, -HH, HW, HH, 7, 5, 0, 10, metal, 1.6)
        frame(-HW + 5, -HH + 5, HW - 5, HH - 5, 5, 1.6, 3, 7, trim, 0.5)
        # 窓枠
        frame(x0 - 3, y0 - 3, x1 + 3, y1 + 3, 6, 4, 3, 9, metal, 1.2)
        frame(x0, y0, x1, y1, 5, 1.4, 3, 7, trim, 0.4)
        # 名前の板（窓の下端に重なる）
        a, b, c, d = NAME
        poly([(a + 6, b), (c - 6, b), (c, (b + d) / 2), (c - 6, d), (a + 6, d), (a, (b + d) / 2)], 6, 13, metal, 1.4)
        poly([(a + 9, b + 3), (c - 9, b + 3), (c - 5, (b + d) / 2), (c - 9, d - 3), (a + 9, d - 3), (a + 5, (b + d) / 2)], 13, 13.4, face, 0.2)
        # 効果の板（くぼみ）
        frame(*PANEL, 4, 2, 3, 6, metal, 0.7)
        # レアリティの板と、珍しさの数だけ並ぶ灯
        a, b, c, d = PLATE
        poly(cut(a, b, c, d, 5), 4, 10, metal, 1.2)
        poly(cut(a + 3, b + 3, c - 3, d - 3, 3), 10, 10.4, face, 0.2)
        for i in range(5):
            for s in (-1, 1):
                y = 95 - i * 3.6
                box(s * 42 - 3.4, y - 1.2, s * 42 + 3.4, y + 1.2, 3, 6, glow if i < rank else "steel", 0.3)
        # 対象の札
        poly(cut(-26, -103, 26, -89, 4), 4, 9, metal, 1.0)
        poly(cut(-23.5, -100.5, 23.5, -91.5, 2), 9, 9.4, face, 0.2)
        ORNAMENT[rarity](metal, trim, glow)
    return f

def corners(fn):
    for sx in (-1, 1):
        for sy in (-1, 1):
            fn(sx, sy)

def _common(metal, trim, glow):
    corners(lambda sx, sy: cyl(sx * (HW - 6), sy * (HH - 6), 2.6, 9, 12, trim, 0.6, n=10))

def _claw(sx, sy, mat, k=1.0):
    """角を包む金具"""
    x, y = sx * (HW + 1), sy * (HH + 1)
    p = [(x, y - sy * 8), (x - sx * 8, y), (x - sx * 24 * k, y), (x - sx * 19 * k, y - sy * 6),
         (x - sx * 10, y - sy * 7), (x - sx * 7, y - sy * 10), (x - sx * 6, y - sy * 19 * k), (x, y - sy * 24 * k)]
    poly(p, 8, 14, mat, 1.0)

def _rare(metal, trim, glow):
    corners(lambda sx, sy: _claw(sx, sy, trim, .8))
    corners(lambda sx, sy: gem(sx * (HW - 8), sy * (HH - 8), 4, 11, glow))

def _epic(metal, trim, glow):
    corners(lambda sx, sy: _claw(sx, sy, trim, 1.1))
    corners(lambda sx, sy: gem(sx * (HW - 8), sy * (HH - 8), 5, 12, glow))
    # 頂の刃と宝石
    for s in (-1, 1):
        poly([(s * 4, -107), (s * 8, -117), (s * 13, -110), (s * 27, -113), (s * 21, -104), (s * 6, -103)], 8, 14, trim, 1.0)
    gem(0, -108, 8, 11, glow)
    for s in (-1, 1):                       # 横の刃
        poly([(s * 53, -56), (s * 59, -47), (s * 53, -38)], 6, 11, trim, 0.8)

def _legendary(metal, trim, glow):
    corners(lambda sx, sy: _claw(sx, sy, trim, 1.25))
    corners(lambda sx, sy: gem(sx * (HW - 8), sy * (HH - 8), 5, 12, "gred"))
    # 左右に開いた翼と王冠
    for s in (-1, 1):
        for i, (dx, top) in enumerate(((15, -116), (26, -119), (38, -118))):
            poly([(s * (dx - 9), -104), (s * dx, top + 5), (s * (dx + 9), top), (s * (dx + 6), -108), (s * (dx + 1), -102)],
                 13 - i * 1.5, 18 - i * 1.5, metal if i % 2 else trim, 0.9)
    poly([(-13, -103), (-14, -117), (-7, -110), (0, -121), (7, -110), (14, -117), (13, -103)], 13, 20, metal, 1.0)
    gem(0, -107, 5, 20, "gred")
    for s in (-1, 1):
        gem(s * 8.6, -106, 2.4, 20, glow)
        poly([(s * 53, -60), (s * 60, -47), (s * 53, -34)], 6, 12, trim, 0.8)
        gem(s * 54, -47, 3.4, 12, glow)

def _evolution(metal, trim, glow):
    corners(lambda sx, sy: _claw(sx, sy, trim, 1.25))
    corners(lambda sx, sy: gem(sx * (HW - 8), sy * (HH - 8), 5, 12, glow))
    # 二重らせん（進化）が両脇を走る
    for s in (-1, 1):
        for i in range(28):
            y = 24 + i * 2.1
            for ph in (0, math.pi):
                x = s * 50.6 + 2.3 * math.sin(i * .62 + ph)
                ball(x, y, 11 + 1.4 * math.cos(i * .62 + ph), 1.15, 1.25, 1.2, glow if ph else "hull")
    # 芽吹く葉の形の冠
    for s in (-1, 1):
        poly([(s * 3, -104), (s * 9, -120), (s * 20, -117), (s * 17, -107), (s * 8, -102)], 11, 17, trim, 1.0)
        poly([(s * 14, -104), (s * 26, -115), (s * 38, -110), (s * 30, -103)], 9, 14, metal, 1.0)
        poly([(s * 53, -60), (s * 60, -52), (s * 60, -42), (s * 53, -34)], 6, 12, trim, 0.8)
    tube(0, -109, 5.5, 9, 14, 19, trim, 0.8, n=16)
    ball(0, -109, 16, 5.6, 5.6, 4, glow)

ORNAMENT = {"common": _common, "rare": _rare, "epic": _epic, "legendary": _legendary, "evolution": _evolution}

# ---- 紋章（窓の中に浮かぶ） ----

def emblem_weapon():
    """上を向いた連装砲"""
    cyl(0, 14, 17, 0, 6, "steel", 1.4, n=8, top=.92)
    cyl(0, 14, 12.5, 6, 11, "hull", 1.4, n=8)
    for s in (-1, 1):
        rod(s * 6.5, 12, s * 6.5, -18, 4, 13, "steel")
        box(s * 6.5 - 5, -8, s * 6.5 + 5, -1, 8, 18, "blue", 1.0)
        box(s * 6.5 - 5, -23, s * 6.5 + 5, -16, 8, 18, "hull", 1.0)
        ball(s * 6.5, -24, 13, 3.6, 4.6, 3, "gorange")
        box(s * 15 - 3, 8, s * 15 + 3, 21, 5, 11, "blue", 1.0)
    box(-8, 7, 8, 20, 11, 20, "hull", 2.2)
    gem(0, 13, 4.6, 20, "gcyan")

def emblem_skill():
    """輪に収まった、切り出した宝石"""
    tube(0, 0, 21, 25, 0, 6, "steel", 1.2, n=16)
    for i in range(4):
        a = i * math.tau / 4 + math.pi / 4
        x, y = math.cos(a), math.sin(a)
        poly([(x * 19 - y * 4, y * 19 + x * 4), (x * 28 - y * 3, y * 28 + x * 3), (x * 28 + y * 3, y * 28 - x * 3), (x * 19 + y * 4, y * 19 - x * 4)],
             4, 10, "hull", 0.8)
    out = [(-8, -13), (8, -13), (16, -4), (0, 17), (-16, -4)]
    poly(out, 6, 14, "gcyan", 0.5, top=.62)
    for a, b in zip(out, out[1:] + out[:1]):
        rod(a[0], a[1], b[0], b[1], 1.1, 8, "hull")
    rod(-16, -4, 16, -4, .8, 12, "blue")

def emblem_sp():
    """光をまとった星"""
    def star(r0, r1, n=5, turn=-math.pi / 2):
        return [((r0 if i % 2 == 0 else r1) * math.cos(turn + i * math.pi / n), (r0 if i % 2 == 0 else r1) * math.sin(turn + i * math.pi / n))
                for i in range(n * 2)]
    for i in range(5):
        a = math.pi / 2 + i * math.tau / 5
        x, y = math.cos(a), math.sin(a)
        poly([(x * 14 - y * 3, y * 14 + x * 3), (x * 27, y * 27), (x * 14 + y * 3, y * 14 - x * 3)], 0, 5, "red", 0.8)
    poly(star(27, 12), 3, 14, "gold", 1.2, top=.7)
    poly(star(15, 7), 14, 18, "gorange", 0.6, top=.6)

