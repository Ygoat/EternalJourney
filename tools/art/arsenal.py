"""増えた武器の砲と弾の設計図。砲口は下（+y）、弾は上（-y）が進む向き"""
import math
from kit import poly, box, ring, cyl, tube, ball, rod, circle, mx, both

def base(body="hull", accent="blue"):
    """砲の共通の台座（回転軸は原点）"""
    box(-4.8, -9, 4.8, 1.6, 0, 6, body, 1.4)
    box(-3, -7.6, 3, -3.6, 6, 7.4, accent, 0.6)

def pair(sx, a, b):
    return sorted((sx * a, sx * b))

# ---- 弾を撃つ砲 ----

def gun_gatling():
    """ガトリング: 束ねた細い砲身と、丸い弾倉"""
    base("steel", "blue")
    cyl(0, -1, 5.4, 0, 7, "blue", 1.0, n=16)
    for x in (-2.7, 0, 2.7):
        rod(x, 1, x, 12, 1.05, 3 + (x == 0) * 1.4, "hull")
    box(-4.2, 4, 4.2, 5.6, 0.6, 6.2, "steel", 0.3)
    box(-4.2, 9.4, 4.2, 11, 0.6, 6.2, "gold", 0.3)

def gun_sniper():
    """狙撃砲: とても長い砲身と照準器"""
    base("steel", "red")
    rod(0, 0, 0, 14, 1.3, 3, "hull")
    box(-2.4, 11.4, 2.4, 13.8, 1, 5, "red", 0.4)
    box(-1.4, -2, 1.4, 3.6, 6, 8.4, "steel", 0.5)
    box(-0.9, 2.4, 0.9, 3.6, 8.4, 9, "gcyan", 0.1)

def gun_homing():
    """追尾砲: 目玉のような探知器"""
    base("hull", "green")
    box(-2.8, 0, 2.8, 9, 1, 5, "green", 0.8)
    ball(0, 9.4, 3, 3.4, 3, 3.4, "hull")
    ball(0, 10.4, 4.6, 1.8, 1.6, 2.4, "ggreen")

def gun_boomerang():
    """ブーメラン砲: くの字の刃を挟む腕"""
    base("hull", "gold")
    for sx in (-1, 1):
        x0, x1 = pair(sx, 2.8, 4.8)
        box(x0, 0, x1, 10, 0.6, 5, "steel", 0.6)
    poly([(-6, 6), (0, 12), (6, 6), (4, 4.6), (0, 8.4), (-4, 4.6)], 4, 6.4, "gold", 0.5)

def gun_wave():
    """波動砲: 大きく開いた音叉"""
    base("hull", "teal")
    for sx in (-1, 1):
        rod(sx * 1.6, 1, sx * 4.6, 5, 1.2, 3, "teal")
        rod(sx * 4.6, 5, sx * 3.6, 12, 1.2, 3, "teal")
    ball(0, 7, 3, 1.8, 3.4, 2.4, "gcyan")

def gun_ricochet():
    """跳弾砲: 円盤を並べた短い砲"""
    base("steel", "orange")
    box(-3.6, 0, 3.6, 7, 0.6, 5.4, "hull", 1.0)
    cyl(0, 3, 2.6, 5, 6.8, "orange", 0.4, n=14)
    box(-4.6, 7, 4.6, 10.6, 0.6, 5.8, "orange", 0.8)
    box(-2.8, 9.6, 2.8, 10.8, 5.6, 6.4, "gorange", 0.1)

def gun_virus():
    """ウイルス砲: 緑の培養槽"""
    base("steel", "green")
    ball(0, 2.6, 4, 4.2, 4.2, 4.4, "ggreen")
    for sx in (-1, 1):
        x0, x1 = pair(sx, 3.6, 5)
        box(x0, -1, x1, 7, 0, 6.6, "steel", 0.4)
    rod(0, 6, 0, 12, 1.6, 3, "green")
    box(-2.2, 10.6, 2.2, 12, 1, 5, "steel", 0.3)

def gun_leech():
    """吸血砲: 赤い管と牙"""
    base("steel", "red")
    box(-2.2, 0, 2.2, 8, 1, 5, "red", 0.8)
    for sx in (-1, 1):
        rod(sx * 3.4, -4, sx * 3.4, 5, 0.9, 5, "gred")
        poly([(sx * 1, 7.4), (sx * 4.6, 7.4), (sx * 2.4, 12.4)][::sx], 1, 5, "bone", 0.5)

def gun_thunder():
    """雷撃砲: 絶縁碍子の付いた電極"""
    base("hull", "gold")
    for y in (1, 3.6, 6.2):
        cyl(0, y + 1, 3.3, 0.6, 5.4, "bone", 0.5, n=14)
    rod(0, 6, 0, 11, 1.2, 3, "steel")
    ball(0, 11, 3, 2, 2, 2.6, "ggold")

# ---- 爆発する弾の砲 ----

def gun_missile():
    """ミサイル発射器: 2本のミサイルを抱えた箱"""
    base("hull", "red")
    box(-5.4, -1, 5.4, 9, 0, 6, "hull", 1.0)
    for sx in (-1, 1):
        rod(sx * 2.6, 2, sx * 2.6, 9.4, 1.6, 6, "steel")
        ball(sx * 2.6, 10, 6, 1.6, 2.6, 1.6, "red")

def gun_multimissile():
    """多連装ミサイル: 4つの穴が並ぶ箱"""
    base("steel", "red")
    box(-6, -1, 6, 10, 0, 6.6, "steel", 1.0)
    for x in (-3, 3):
        for y in (2, 7):
            cyl(x, y, 2.2, 6, 7.4, "hull", 0.3, n=12)
            ball(x, y, 7.2, 1.2, 1.2, 1.4, "gorange")

def gun_mine():
    """機雷敷設器: 丸い機雷を押し出す樋"""
    base("steel", "gold")
    for sx in (-1, 1):
        x0, x1 = pair(sx, 3.6, 5.2)
        box(x0, 0, x1, 11, 0.6, 5, "gold", 0.5)
    ball(0, 5.6, 3.4, 3.2, 3.2, 3.4, "steel")
    ball(0, 5.6, 6, 1.1, 1.1, 1.4, "gred")

def gun_cluster():
    """クラスター砲: 太い筒に小さな弾の束"""
    base("hull", "orange")
    cyl(0, 6, 5.6, 0, 6.4, "orange", 1.0, n=16)
    for i in range(6):
        t = i * math.tau / 6
        ball(3.2 * math.cos(t), 6 + 3.2 * math.sin(t), 6.4, 1.2, 1.2, 1.2, "gorange")
    ball(0, 6, 6.4, 1.4, 1.4, 1.6, "gred")

def gun_napalm():
    """ナパーム砲: 燃料樽と太い砲口"""
    base("steel", "orange")
    for sx in (-1, 1):
        ball(sx * 4, -3, 4, 2.6, 5, 3.4, "red")
    box(-3, 0, 3, 9, 0.6, 5.6, "steel", 1.0)
    cyl(0, 10, 3.6, 0.6, 6, "orange", 0.6, n=14)
    ball(0, 10.4, 6, 1.9, 1.9, 1.2, "gorange")

def gun_cryo():
    """冷凍弾砲: 氷の結晶が付いた臼砲"""
    base("hull", "teal")
    box(-3.8, 0, 3.8, 9.6, 0, 6, "hull", 1.4)
    for sx in (-1, 1):
        poly([(sx * 3.4, 2), (sx * 6.4, 5), (sx * 3.4, 8)][::sx], 1, 6, "teal", 0.6)
    box(-4.6, 8.4, 4.6, 11, 0, 6.8, "teal", 0.8)
    box(-2.4, 9.2, 2.4, 10.6, 6.6, 7.4, "gcyan", 0.1)

def gun_plasma():
    """プラズマ球砲: 紫の球を挟む爪"""
    base("steel", "purple")
    for sx in (-1, 1):
        rod(sx * 3, 0, sx * 5.4, 5, 1.2, 3, "steel")
        rod(sx * 5.4, 5, sx * 3, 11, 1.2, 3, "steel")
    ball(0, 6, 3, 3.4, 3.4, 3.6, "gpurple")

# ---- レーザー砲 ----

def gun_freeze():
    """凍結レーザー: 氷の針"""
    base("hull", "teal")
    poly([(-3, 0), (3, 0), (1.4, 12.6), (-1.4, 12.6)], 0.6, 5, "teal", 0.8)
    for y, w in ((2, 4.6), (5.4, 3.8)):
        poly([(-w, y), (w, y), (w - 1, y + 1.6), (-w + 1, y + 1.6)], 0.6, 6, "hull", 0.3)
    box(-0.8, 1, 0.8, 12, 5, 6, "gcyan", 0.1)

def gun_corrosion():
    """腐食レーザー: 薬液の管が巻き付く"""
    base("steel", "green")
    box(-1.8, 0, 1.8, 11, 1, 4.8, "steel", 0.6)
    for y in (1.4, 4.4, 7.4):
        rod(-3, y, 3, y + 1.6, 1.0, 5, "ggreen")
    ball(0, 11, 3.6, 2, 1.8, 2.6, "ggreen")

def gun_tesla():
    """テスラ砲: 輪が重なるコイル"""
    base("steel", "blue")
    for y, r in ((1, 4.6), (3.6, 3.9), (6.2, 3.2), (8.6, 2.6)):
        cyl(0, y + 0.6, r, 1, 5, "gold", 0.5, n=18)
        cyl(0, y + 0.6, r * .5, 5, 6, "steel", 0.2, n=12)
    ball(0, 11, 3.4, 2.3, 2.3, 3, "gcyan")

def gun_mega():
    """極太ビーム砲: 四角く大きな砲口"""
    base("hull", "red")
    box(-6, -2, 6, 10, 0, 6.4, "hull", 1.4)
    for sx in (-1, 1):
        x0, x1 = pair(sx, 4, 6.8)
        box(x0, 1, x1, 12, 0, 7.4, "red", 0.8)
    box(-3.4, 1, 3.4, 11, 6, 7.2, "gred", 0.2)

# ---- 放射する砲 ----

def gun_toxic():
    """毒霧: 広く開いた噴霧口"""
    base("steel", "green")
    for sx in (-1, 1):
        ball(sx * 3.4, -5, 5, 2.4, 4, 3.6, "green")
    box(-1.8, 0, 1.8, 6, 1, 5, "steel", 0.6)
    poly([(-2, 5), (2, 5), (6.6, 11), (-6.6, 11)], 0.6, 5.6, "green", 0.8)
    for x in (-4, 0, 4):
        cyl(x, 9.6, 1.1, 5, 6.6, "ggreen", 0.1, n=10)

def gun_torch():
    """プラズマ火炎: 細く絞った噴射口"""
    base("hull", "purple")
    box(-2.6, 0, 2.6, 6, 0.6, 5.6, "steel", 1.0)
    poly([(-2.6, 5.6), (2.6, 5.6), (1.2, 13), (-1.2, 13)], 0.6, 5, "purple", 0.6)
    ball(0, 12, 3, 1.3, 1.6, 2.4, "gpurple")
    for sx in (-1, 1):
        rod(sx * 3.8, -4, sx * 3.0, 4, 0.9, 4.6, "gpurple")

# ---- 弾 ----

def shot_dart():
    """追尾弾: 羽の付いた緑の矢"""
    both(poly, [(0.6, 1), (4.2, 6), (1, 5)], 0, 2, "green", 0.3)
    ball(0, -1, 1, 2, 6.4, 2.4, "ggreen")

def shot_boomerang():
    """ブーメラン: 柄から2枚の光の刃が伸びる、くの字のレーザーブレード"""
    both(poly, [(3, -8.4), (10, -8), (16, -2.6), (19.4, 5), (19, 13), (14, 7), (8.6, 2.6), (3, 0)], 0, 4, "gorange", 0.2)
    both(poly, [(3, -7.2), (9.6, -6.9), (15.2, -1.9), (18.3, 5), (18.4, 11), (13.8, 5.4), (8.6, 1.4), (3, -1.2)], 3.8, 6, "ggold", 0.2)
    both(poly, [(3, -5.8), (9.2, -5.5), (14, -1.2), (17, 5), (17.4, 8), (13.4, 3.4), (8.8, -0.2), (3, -2.6)], 5.8, 8, "gwhite", 0.2)
    for sx in (-1, 1):
        rod(sx * 1.6, -5, sx * 5.4, -4.4, 3.4, 8, "steel")
        rod(sx * 5, -4.5, sx * 6.4, -4.2, 4, 8.6, "gold")
    ball(0, -5.4, 7, 4, 4, 6, "steel")
    ball(0, -5.4, 12, 2, 2, 2.4, "gcyan")

def shot_wave():
    """波動弾: 三日月の光"""
    poly([(-9, 5), (-6, -2), (0, -5), (6, -2), (9, 5), (4.6, 1), (0, -0.6), (-4.6, 1)], 0, 3, "gcyan", 0.8)

def shot_disc():
    """跳弾: 回る円盤"""
    tube(0, 0, 2.4, 6.2, 0, 3, "orange", 0.8, n=20)
    ball(0, 0, 2, 2.6, 2.6, 2.6, "gorange")

def shot_virus():
    """ウイルス弾: 先のとがったガラスのアンプル。中の薬液に病原体が浮く"""
    box(-2.6, 11.4, 2.6, 13.6, 0, 5, "steel", 0.8)
    box(-4.8, -3.4, 4.8, 12, 0, 6, "hull", 2.4)
    box(-3.4, -1.4, 3.4, 10.4, 4, 7.4, "ggreen", 1.6)
    for x, y in ((-1.5, 7.5), (1.5, 4.5), (-1.5, 1.5)):
        box(x - 1, y - 1, x + 1, y + 1, 7, 8.6, "green", 0)
    poly([(-4.4, -2.6), (4.4, -2.6), (2.6, -5.4), (-2.6, -5.4)], 0, 5, "hull", 0.6)
    box(-3.6, -6.4, 3.6, -4.6, 0.6, 6, "green", 0.4)
    poly([(-3, -6), (3, -6), (0.6, -15.6), (-0.6, -15.6)], 0, 4, "hull", 0.9)
    poly([(-1.4, -6.4), (1.4, -6.4), (0.4, -11), (-0.4, -11)], 3.8, 5.4, "ggreen", 0.1)

def shot_drop():
    """吸血弾: 赤いしずく"""
    poly([(0, 8), (-3.6, 0), (3.6, 0)], 0, 3, "red", 0.6)
    ball(0, -1.6, 1.6, 3.6, 3.8, 3, "gred")

def shot_bolt():
    """雷撃弾: 電極の先がとがった電池。胴の稲妻と先端が光る"""
    box(-2.4, 11.6, 2.4, 13.6, 0, 5, "steel", 0.6)
    box(-5, -4, 5, 12, 0, 7, "blue", 1.2)
    box(-5, -4.6, 5, -1.4, 0, 7.6, "gold", 0.8)
    box(-5, 10, 5, 12, 0, 7.6, "hull", 0.8)
    poly([(0.6, 0.6), (-3, 5.6), (-0.6, 5.6), (-1.6, 9.6), (3, 4), (0.8, 4), (2.8, 0.6)], 6.8, 8.4, "ggold", 0.1)
    poly([(-3.8, -4.4), (3.8, -4.4), (3.2, -6.6), (-3.2, -6.6)], 0, 6, "steel", 0.6)
    poly([(-3, -6.4), (3, -6.4), (0.6, -15.6), (-0.6, -15.6)], 0.6, 5, "ggold", 1.2)

def shot_missile():
    """ミサイル: 翼と炎"""
    both(poly, [(1.6, 3), (5.4, 8), (5.4, 10), (1.6, 8)], 0, 2.4, "red", 0.5)
    box(-2.4, -5, 2.4, 8, 0, 4.4, "hull", 1.6)
    ball(0, -6, 2, 2.4, 4.6, 2.4, "red")
    ball(0, 10, 2, 1.8, 3, 2, "gorange")

def shot_minimissile():
    """小型ミサイル"""
    box(-1.6, -3, 1.6, 4, 0, 3, "steel", 0.9)
    ball(0, -3.6, 1.6, 1.7, 2.8, 1.8, "gred")
    ball(0, 5, 1.4, 1.4, 2.2, 1.6, "gorange")

def shot_mine():
    """機雷: とげの付いた球"""
    for i in range(8):
        a = i * math.tau / 8
        rod(5 * math.cos(a), 5 * math.sin(a), 9.6 * math.cos(a), 9.6 * math.sin(a), 0.9, 2, "steel")
    ball(0, 0, 1, 7, 7, 5, "steel")
    tube(0, 0, 2.6, 4.2, 5, 6.6, "gold", 0.4, n=18)
    ball(0, 0, 5.4, 2.2, 2.2, 2.2, "gred")

def shot_cluster():
    """クラスター弾: 小さな玉の束"""
    ball(0, 0, 1, 5, 5, 4, "orange")
    for i in range(6):
        a = i * math.tau / 6
        ball(5.4 * math.cos(a), 5.4 * math.sin(a), 2, 2.6, 2.6, 2.6, "gorange")
    ball(0, 0, 4, 2.8, 2.8, 2.4, "gred")

def shot_napalm():
    """ナパーム弾: 燃える樽"""
    box(-4.4, -6, 4.4, 6, 0, 6, "red", 2.0)
    for y in (-3.6, 2.2):
        box(-4.8, y, 4.8, y + 1.4, 0.4, 6.8, "steel", 0.3)
    ball(0, 6.6, 3, 3.4, 3.2, 3, "gorange")

def shot_cryo():
    """冷凍弾: 六角の氷の結晶"""
    for i in range(6):
        a = i * math.tau / 6
        c, s = math.cos(a), math.sin(a)
        poly([(2 * c - 2 * s, 2 * s + 2 * c), (2 * c + 2 * s, 2 * s - 2 * c), (9.6 * c, 9.6 * s)][::-1], 0, 3.4, "teal", 0.5)
    ball(0, 0, 2, 4.2, 4.2, 4, "gcyan")

def shot_plasma():
    """プラズマ球: 輪をまとう紫の球"""
    tube(0, 0, 9.2, 11, 0, 2, "purple", 0.5, n=30)
    ball(0, 0, 1, 7.6, 7.6, 6, "gpurple")

GUNS = {f"gun_{n}": (w, h, globals()[f"gun_{n}"], 0.6) for n, w, h in (
    ("gatling", 14, 26), ("sniper", 14, 30), ("homing", 14, 28), ("boomerang", 16, 28), ("wave", 14, 28), ("ricochet", 14, 26),
    ("virus", 14, 28), ("leech", 14, 28), ("thunder", 14, 28), ("missile", 16, 28), ("multimissile", 16, 26), ("mine", 14, 26),
    ("cluster", 16, 28), ("napalm", 16, 30), ("cryo", 16, 28), ("plasma", 16, 28), ("freeze", 14, 28), ("corrosion", 14, 28),
    ("tesla", 14, 28), ("mega", 18, 28), ("toxic", 16, 26), ("torch", 14, 30))}
SHOTS = {f"shot_{n}": (w, h, globals()[f"shot_{n}"], s, *zoom) for n, w, h, s, *zoom in (
    ("dart", 12, 18, 0.0), ("boomerang", 24, 20, 0.6, 0.55), ("wave", 22, 14, 0.0), ("disc", 16, 16, 0.6), ("virus", 10, 22, 0.6, 0.68),
    ("drop", 10, 20, 0.0), ("bolt", 10, 22, 0.6, 0.68), ("missile", 14, 28, 0.6), ("minimissile", 8, 18, 0.6), ("mine", 24, 24, 0.6),
    ("cluster", 20, 20, 0.6), ("napalm", 14, 22, 0.6), ("cryo", 22, 22, 0.3), ("plasma", 26, 26, 0.0))}
MODELS = {**GUNS, **SHOTS}
