"""UI の枠・ゲージ・アイコン・ロゴを作る。
9分割の枠とアイコンは等倍で表示されるため、2倍に拡大した画像（1ドット = 2px）で書き出す"""
import math
import os
import sys
from PIL import Image, ImageChops, ImageDraw
import arsenal_icons
import bay
import buttons
import door

DOT = 2
W, G = (255, 255, 255, 255), (176, 186, 208, 255)   # アイコンの明部と影（テーマの文字色を掛ける）
N = (0, 0, 0, 0)

def rgb(h, a=255):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)

def save(im, path):
    im.resize((im.width * DOT, im.height * DOT), Image.NEAREST).save(path)

# ---- 9分割の枠 ----

def panel(size=24):
    im = Image.new("RGBA", (size, size), rgb("101a3c", 236))
    d = ImageDraw.Draw(im)
    s = size - 1
    d.rectangle((0, 0, s, s), outline=rgb("0a1030"))
    d.rectangle((1, 1, s - 1, s - 1), outline=rgb("3f5da2"))
    d.rectangle((2, 2, s - 2, s - 2), outline=rgb("1c2c62"))
    d.line((2, 1, s - 2, 1), fill=rgb("6b8fd6"))
    for x, y in ((0, 0), (s, 0), (0, s), (s, s)):
        im.putpixel((x, y), N)
    for x in (3, s - 4):                       # 角の金具
        for y in (3, s - 4):
            d.rectangle((x, y, x + 1, y + 1), fill=rgb("6b7a9e"))
            im.putpixel((x, y), rgb("d5dfea"))
    return im

def bar(size, line, light, body, dark):
    im = Image.new("RGBA", (size, 11))
    d = ImageDraw.Draw(im)
    s = size - 1
    d.rectangle((0, 0, s, 10), fill=rgb(line))
    d.rectangle((1, 1, s - 1, 9), fill=rgb(body))
    d.rectangle((1, 1, s - 1, 2), fill=rgb(light))
    d.rectangle((1, 7, s - 1, 9), fill=rgb(dark))
    for x in (0, s):
        for y in (0, 10):
            im.putpixel((x, y), N)
    return im

def check(on):
    """入切の切り替え"""
    im = Image.new("RGBA", (26, 14))
    d = ImageDraw.Draw(im)
    d.rectangle((1, 1, 24, 12), fill=rgb("0a1030"))
    d.rectangle((2, 2, 23, 11), fill=rgb("1d6fd0" if on else "2f3350"))
    d.rectangle((2, 2, 23, 3), fill=rgb("16408c" if on else "1a1c30"))
    x = 14 if on else 2
    d.rectangle((x, 1, x + 9, 12), fill=rgb("0a1030"))
    d.rectangle((x + 1, 2, x + 8, 11), fill=rgb("ffffff" if on else "a4afc6"))
    d.rectangle((x + 1, 9, x + 8, 11), fill=rgb("a3b3cc" if on else "737d9c"))
    if on:
        d.rectangle((x + 4, 4, x + 5, 7), fill=rgb("3cd8ff"))
    return im

# ---- アイコン（18×18） ----

class Icon:
    def __init__(self):
        self.im = Image.new("RGBA", (18, 18))
        self.d = ImageDraw.Draw(self.im)

    def box(self, x0, y0, x1, y1, c=W):
        self.d.rectangle((x0, y0, x1, y1), fill=c); return self

    def poly(self, *p, c=W):
        self.d.polygon(p, fill=c); return self

    def line(self, *p, c=W, w=2):
        self.d.line(p, fill=c, width=w); return self

    def oval(self, x0, y0, x1, y1, c=W):
        self.d.ellipse((x0, y0, x1, y1), fill=c); return self

    def art(self, x, y, rows, c=W):
        for j, r in enumerate(rows):
            for i, ch in enumerate(r):
                if ch != ".":
                    self.im.putpixel((x + i, y + j), {"#": c, "o": G, " ": N, "x": N}[ch])
        return self

BADGE = {
    "atk": ["......##", ".....###", "....###.", "#..###..", "##oo#...", ".oo#....", "o.##....", "........"],
    "def": ["#######.", "#ooo###.", "#ooo###.", "#ooo###.", ".#o###..", "..###...", "...#....", "........"],
    "spd": ["#...#...", "##..##..", ".##..##.", "..##..##", ".##..##.", "##..##..", "#...#...", "........"],
    "down": ["..###...", "..###...", "..###...", "#######.", ".#####..", "..###...", "...#....", "........"],
}

def bullet(i):
    return i.poly((7, 0), (10, 0), (12, 4), (12, 10), (5, 10), (5, 4)).box(10, 4, 12, 10, G).box(5, 12, 12, 13).box(5, 15, 12, 16, G)

def ship(i):
    return i.poly((8, 0), (9, 0), (12, 5), (12, 12), (5, 12), (5, 5)).poly((4, 7), (4, 14), (0, 14), (0, 11), c=G) \
        .poly((13, 7), (13, 14), (17, 14), (17, 11), c=G).box(7, 4, 10, 6, N).box(6, 14, 7, 16, G).box(10, 14, 11, 16, G)

def gun(i):
    return i.box(7, 0, 10, 8).box(6, 0, 11, 1).box(10, 2, 10, 8, G).box(3, 8, 14, 14).box(3, 13, 14, 14, G).box(6, 10, 11, 11, N).box(5, 15, 12, 17, G)

def shield(i):
    return i.poly((2, 2), (8, 0), (9, 0), (15, 2), (15, 9), (9, 17), (8, 17), (2, 9)).poly((9, 3), (13, 4), (13, 8), (9, 13), c=G)

def cross(i, x=3, y=3):
    return i.box(x + 4, y, x + 7, y + 11).box(x, y + 4, x + 11, y + 7).box(x + 4, y + 10, x + 7, y + 11, G).box(x, y + 7, x + 3, y + 7, G).box(x + 8, y + 7, x + 11, y + 7, G)

def badge(i, kind):
    """右下に小さな印を重ねる（周りを1ドット空ける）"""
    i.box(8, 8, 17, 17, N)
    return i.art(10, 10, BADGE[kind])

def star_pts(cx, cy, r0, r1, n, turn=-math.pi / 2):
    return [(cx + (r0 if k % 2 == 0 else r1) * math.cos(turn + k * math.pi / n), cy + (r0 if k % 2 == 0 else r1) * math.sin(turn + k * math.pi / n)) for k in range(2 * n)]

def icons():
    I = Icon
    o = {}
    loop = I().oval(1, 1, 16, 16).oval(4, 4, 13, 13, N).box(8, 0, 17, 5, N).box(0, 12, 9, 17, N)   # 2本の矢印が回る輪
    o["auto"] = loop.poly((9, 0), (9, 7), (14, 3)).poly((8, 17), (8, 10), (3, 14), c=G)
    o["back"] = I().poly((8, 1), (8, 16), (0, 8.5)).box(8, 6, 17, 11).box(8, 11, 17, 11, G)
    o["home"] = I().poly((8, 1), (9, 1), (17, 9), (0, 9)).box(3, 9, 14, 16).box(3, 15, 14, 16, G).box(7, 11, 10, 16, N)
    o["menu"] = I().box(1, 2, 16, 4).box(1, 7, 16, 9).box(1, 12, 16, 14).box(1, 4, 16, 4, G).box(1, 9, 16, 9, G).box(1, 14, 16, 14, G)
    dice = I().box(1, 1, 16, 16).box(1, 15, 16, 16, G).box(15, 1, 16, 16, G)
    for x, y in ((4, 4), (11, 4), (7, 7), (4, 11), (11, 11)):
        dice.box(x, y, x + 1 + (x == 7), y + 1 + (x == 7), N)
    o["random"] = dice
    o["result"] = I().box(4, 1, 13, 8).poly((4, 8), (13, 8), (9, 12), (8, 12)).box(11, 1, 13, 8, G).box(1, 2, 3, 3).box(1, 3, 2, 6).box(2, 6, 3, 7) \
        .box(14, 2, 16, 3).box(15, 3, 16, 6).box(14, 6, 15, 7).box(8, 12, 9, 14).box(5, 14, 12, 16, G)
    o["resume"] = I().poly((3, 1), (3, 16), (16, 8.5)).poly((3, 12), (3, 16), (10, 12), c=G)
    for k in ("atk", "def", "spd"):
        o[f"skill_bullet_{k}"] = badge(bullet(I()), k)
        o[f"skill_ship_{k}"] = badge(ship(I()), k)
    o["skill_weapon_atk"], o["skill_weapon_spd"] = badge(gun(I()), "atk"), badge(gun(I()), "spd")
    o["skill_heal"] = cross(I())
    regen = I().oval(0, 0, 17, 17).oval(2, 2, 15, 15, N).box(12, 0, 17, 5, N).poly((11, 0), (17, 5), (11, 7))
    o["skill_regen"] = regen.box(7, 5, 10, 12).box(5, 7, 12, 10)
    o["sp_attack_down"] = badge(I().line(15, 0, 6, 9, w=3).line(16, 1, 7, 10, c=G, w=1).line(2, 6, 9, 13, w=2).line(5, 11, 1, 15, w=3), "down")
    o["sp_barrier"] = shield(I())
    o["sp_big_damage"] = I().poly(*star_pts(8.5, 8.5, 9.5, 4.6, 8)).poly(*star_pts(8.5, 8.5, 5, 2.5, 8), c=N).box(7, 7, 10, 10)
    o["sp_fire_rate_down"] = badge(gun(I()), "down")
    chip = I().box(4, 4, 13, 13).box(6, 6, 11, 11, N).box(7, 7, 10, 10, G)
    for k in (5, 8, 11):
        for a, b in ((0, 2), (15, 17)):
            chip.box(k, a, k + 1, b).box(a, k, b, k + 1)
    o["sp_hack"] = chip
    o["sp_spark"] = I().poly((10, 0), (3, 9), (8, 9), (6, 17), (15, 7), (10, 7), (13, 0)).poly((9, 9), (6, 17), (13, 9), c=G)
    stun = I()
    for x, y, r, col in ((5, 5, 5.5, W), (13.5, 7, 4.2, G), (8, 13.5, 4.6, W)):
        stun.poly(*star_pts(x, y, r, r * .42, 5), c=col)
    o["sp_stun"] = stun
    o["target_ship"], o["target_weapon"] = ship(I()), gun(I())
    o["target_skill"] = I().poly((5, 2), (12, 2), (17, 7), (8.5, 17), (0, 7)).poly((9, 7), (15, 7), (9, 15), c=G).line(1, 7, 16, 7, c=N, w=1).line(5, 7, 8, 3, c=N, w=1).line(12, 7, 9, 3, c=N, w=1)
    o["target_sp"] = I().poly(*star_pts(8.5, 9, 9.5, 4, 5)).poly((9, 9), (12, 16), (9, 13), c=G)
    o["volume"] = I().box(1, 6, 4, 11).poly((4, 6), (9, 1), (9, 16), (4, 11)).box(8, 3, 9, 15, G).line(12, 6, 13, 8, 13, 9, 12, 11, w=1).line(14, 3, 16, 7, 16, 10, 14, 14, w=2)
    o["hangar"] = I().poly((8, 0), (9, 0), (17, 5), (17, 16), (0, 16), (0, 5)).box(3, 7, 14, 16, N).box(5, 9, 12, 10).box(5, 12, 12, 13, G).box(3, 15, 14, 16)
    o["codex"] = I().poly((0, 3), (7, 1), (8, 3), (9, 3), (10, 1), (17, 3), (17, 15), (10, 14), (9, 16), (8, 16), (7, 14), (0, 15)).box(8, 3, 9, 14, N) \
        .box(2, 6, 5, 6, N).box(2, 9, 5, 9, N).box(12, 6, 15, 6, N).box(12, 9, 15, 9, N).box(11, 12, 16, 13, G).box(1, 12, 6, 13, G)
    o["hull"] = ship(I()).box(7, 7, 10, 12, N).box(8, 7, 9, 12).box(6, 9, 11, 10)
    o["armor"] = shield(I()).box(8, 4, 9, 13, N).box(5, 7, 12, 8, N)
    magnet = I().oval(1, 0, 16, 15).oval(5, 4, 12, 11, N).box(1, 8, 16, 17, N)
    o["magnet"] = magnet.box(1, 7, 5, 13).box(12, 7, 16, 13).box(1, 14, 5, 16, G).box(12, 14, 16, 16, G)
    gear = I().oval(3, 3, 14, 14)                 # 歯車
    for a in range(8):
        x, y = 8.5 + 7.2 * math.cos(a * math.pi / 4), 8.5 + 7.2 * math.sin(a * math.pi / 4)
        gear.box(round(x - 1.5), round(y - 1.5), round(x + 1.5), round(y + 1.5))
    o["options"] = gear.box(4, 13, 13, 14, G).oval(6, 6, 11, 11, N)
    o.update(arsenal_icons.build(I, W, G, N, star_pts, bullet, ship, gun, shield, cross))
    # 後から足したものは末尾に置く（並びを変えると、ほかのアイコンの切り出し位置もすべて変わる）
    o["quick"] = I().poly((1, 2), (1, 15), (8, 8.5)).poly((9, 2), (9, 15), (16, 8.5)).poly((1, 11), (1, 15), (5, 11), c=G).poly((9, 11), (9, 15), (13, 11), c=G)
    o["quit"] = I().box(1, 1, 10, 16).box(3, 3, 8, 14, N).box(8, 6, 10, 11, N).box(5, 7, 12, 10).poly((12, 4), (12, 13), (17, 8.5)).box(1, 15, 10, 16, G)
    o["save"] = I().box(1, 1, 16, 16).box(14, 1, 16, 2, N).box(4, 1, 12, 6, G).box(9, 2, 10, 5).box(4, 9, 13, 16, N).box(5, 10, 12, 16).box(6, 12, 11, 12, N).box(6, 14, 11, 14, N)
    chev = lambda i, x, c=W: i.poly((x, 1), (x + 4, 1), (x + 10, 8.5), (x + 4, 16), (x, 16), (x + 6, 8.5), c=c)
    o["next"] = chev(I(), 4)
    o["prev"] = I(); o["prev"].im = o["next"].im.transpose(Image.FLIP_LEFT_RIGHT)
    o.update(arsenal_icons.build_support(I, W, G, N, star_pts, bullet, ship, gun, shield, cross))
    return o

def lock():
    """未解放のタイルに重ねる鍵（12×14）"""
    im = Image.new("RGBA", (12, 14))
    d = ImageDraw.Draw(im)
    d.rectangle((1, 5, 10, 13), fill=rgb("0a1030"))
    d.rectangle((2, 0, 9, 6), fill=rgb("0a1030"))
    d.rectangle((3, 1, 8, 6), fill=rgb("d5dfea"))
    d.rectangle((5, 3, 6, 6), fill=rgb("0a1030"))
    d.rectangle((2, 6, 9, 12), fill=rgb("ffc93c"))
    d.rectangle((2, 6, 9, 6), fill=rgb("fff09a"))
    d.rectangle((2, 11, 9, 12), fill=rgb("9a5618"))
    d.rectangle((5, 8, 6, 10), fill=rgb("5a2c14"))
    return im

def core():
    """持ち帰る資源「コア」（金の枠にはまった、青く光る結晶。16×16）"""
    im = Image.new("RGBA", (16, 16))
    d = ImageDraw.Draw(im)
    d.polygon(((7, 0), (8, 0), (15, 7), (15, 8), (8, 15), (7, 15), (0, 8), (0, 7)), fill=rgb("5a2c14"))
    d.polygon(((7, 1), (8, 1), (14, 7), (14, 8), (8, 14), (7, 14), (1, 8), (1, 7)), fill=rgb("ffc93c"))
    d.polygon(((7, 1), (1, 7), (3, 7), (7, 3)), fill=rgb("fff09a"))
    d.polygon(((7, 4), (8, 4), (11, 7), (11, 8), (8, 11), (7, 11), (4, 8), (4, 7)), fill=rgb("1cb4e8"))
    d.polygon(((7, 4), (4, 7), (7, 7)), fill=rgb("c0fbff"))
    d.rectangle((7, 6, 8, 8), fill=rgb("7cf0ff"))
    return im

def portrait(px, enemy):
    """図鑑に載せる敵の絵（発光を重ね、要塞には左右の砲台を付ける）"""
    im = lit(f"{px}/enemy_{enemy}")
    if enemy == "citadel":
        gun = lit(f"{px}/citadel_turret")
        # 砲台の位置は 13_CitadelBoss.tscn に合わせる（中心から左右に 54 ドット、前に 7 ドット）
        wide = Image.new("RGBA", (108 + gun.width, im.height))
        wide.alpha_composite(im, ((wide.width - im.width) // 2, 0))
        for x in (0, wide.width - gun.width):
            wide.alpha_composite(gun, (x, (im.height - gun.height) // 2 + 7))
        im = wide
    return im

def lit(path):
    """絵に発光部分（_g）を加算で重ねる"""
    im = Image.open(path + ".png").convert("RGBA")
    if os.path.exists(path + "_g.png"):
        glow = Image.open(path + "_g.png").convert("RGBA").resize(im.size)
        r = ImageChops.add(im.convert("RGB"), Image.composite(glow.convert("RGB"), Image.new("RGB", im.size), glow.getchannel("A")))
        r.putalpha(im.getchannel("A"))
        im = r
    return im

def logo(src, dst):
    """元のロゴを画面のドット（336×112）に落とし、色数を絞る"""
    im = Image.open(src).convert("RGBA").resize((336, 112), Image.BOX)
    a = im.getchannel("A").point(lambda v: 255 if v > 110 else 0)
    im.convert("RGB").quantize(40, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB").save(dst)
    out = Image.open(dst).convert("RGBA"); out.putalpha(a); out.save(dst)

if __name__ == "__main__":
    root = sys.argv[1]                         # リポジトリの場所
    ui = f"{root}/assets/pixel/ui"
    os.makedirs(ui, exist_ok=True)
    buttons.build(ui, save)
    bay.build(ui, save)
    door.build(ui, save)
    save(panel(), f"{ui}/panel.png")
    save(bar(12, "0a1030", "0a1030", "1a2448", "24305c"), f"{ui}/bar_back.png")
    for n, c in {"blue": ("8adcff", "38a4f5", "1d6fd0"), "green": ("c0ec7c", "62bc4c", "2c8444"), "yellow": ("fff09a", "ffc93c", "dc9420"), "red": ("ffa080", "e85048", "b0283a")}.items():
        save(bar(12, "0a1030", *c), f"{ui}/bar_{n}.png")
    save(check(True), f"{ui}/check_on.png"); save(check(False), f"{ui}/check_off.png")
    drawn = icons()
    sheet = Image.new("RGBA", (18 * 6, 18 * math.ceil(len(drawn) / 6)))
    for k, (name, ic) in enumerate(drawn.items()):
        x, y = k % 6 * 18, k // 6 * 18
        sheet.paste(ic.im, (x, y))
        with open(f"{root}/assets/icons/ui/{name}.tres", "w", encoding="utf-8", newline="\n") as o:
            o.write(f'''[gd_resource type="AtlasTexture" load_steps=2 format=3]

[ext_resource type="Texture2D" path="res://assets/pixel/ui/icons.png" id="1_sheet"]

[resource]
atlas = ExtResource("1_sheet")
region = Rect2({x * DOT}, {y * DOT}, {18 * DOT}, {18 * DOT})
''')
    save(sheet, f"{ui}/icons.png")
    for g in ("normal", "penetrate", "explosion", "laser", "piercing", "flame", "cold", "scatter",
              "gatling", "sniper", "homing", "boomerang", "wave", "ricochet", "virus", "leech", "thunder", "missile", "multimissile",
              "mine", "cluster", "napalm", "cryo", "plasma", "freeze", "corrosion", "tesla", "mega", "toxic", "torch"):
        save(Image.open(f"{root}/assets/pixel/gun_{g}.png").convert("RGBA"), f"{ui}/gun_{g}.png")
    for kind in ("", "_heavy", "_assault"):
        save(Image.open(f"{root}/assets/pixel/ship{kind}_icon.png").convert("RGBA"), f"{ui}/ship{kind}.png")
    for enemy in ("normal", "sine", "stopgo", "homing", "orbit", "swarm", "kamikaze", "heavy", "column",
                  "guardian", "squad", "splitter", "fragment", "lancer", "leech", "gatler", "battery", "runner", "spiral", "bulwark", "regenerator", "boss", "barrage", "summoner", "citadel",
                  "burner", "miner", "prism", "storm", "reaper", "plague", "cannon", "emperor"):
        save(portrait(f"{root}/assets/pixel", enemy), f"{ui}/enemy_{enemy}.png")
    save(lock(), f"{ui}/lock.png")
    save(core(), f"{ui}/core.png")
    save(Icon().box(4, 1, 13, 16, rgb("0a1030")).box(5, 2, 12, 15).box(5, 13, 12, 15, rgb("a3b3cc")).box(8, 5, 9, 10, rgb("1d6fd0")).im, f"{ui}/knob.png")
    logo(f"{root}/assets/logo/EternalJourney.png", f"{ui}/logo.png")
    print("UI OK", len(icons()))
