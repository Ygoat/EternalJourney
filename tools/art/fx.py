"""爆発・煙・光などの効果の絵を作る（512px）。
ドットの大きさは assets/pixel/fx/*.tres のシェーダーが表示倍率に合わせて 2px に揃えるので、
ここでは段階のはっきりした平らな形だけを描く"""
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

N = 512
Y, X = np.mgrid[0:N, 0:N].astype(float) - (N - 1) / 2
R = np.hypot(X, Y)
A = np.arctan2(Y, X)

def rng(seed):
    return np.random.default_rng(seed)

def layers(*pairs):
    """(形, 明るさ(1つか3色), 不透明度) を下から重ねる"""
    c, a = np.ones((N, N, 3)), np.zeros((N, N))
    for mask, tone, alpha in pairs:
        c[mask] = tone
        a[mask] = alpha
    return np.dstack([c, a])

def blob(seed, r, lobes, depth):
    """波打つ円"""
    g = rng(seed)
    edge = np.full_like(R, r)
    for k in range(3):
        edge += r * depth / (k + 1) * np.sin(A * (lobes + 2 * k) + g.uniform(0, math.tau))
    return R < edge

def puffs(seed, count, spread, r0, r1):
    g = rng(seed)
    m = np.zeros((N, N), bool)
    lit = np.zeros((N, N), bool)
    for _ in range(count):
        t, d, r = g.uniform(0, math.tau), spread * math.sqrt(g.uniform()), g.uniform(r0, r1)
        x, y = d * math.cos(t), d * math.sin(t)
        c = np.hypot(X - x, Y - y) < r
        lit = (lit & ~c) | (np.hypot(X - x + r * .25, Y - y + r * .3) < r * .62)
        m |= c
    return m, lit & m

def lines(paths, width):
    im = Image.new("L", (N, N))
    d = ImageDraw.Draw(im)
    for p in paths:
        q = [(x + N / 2, y + N / 2) for x, y in p]
        d.line(q, fill=255, width=width, joint="curve")
    return np.asarray(im) > 127

def star(r, sharp, turn=0.0):
    x, y = X * math.cos(turn) - Y * math.sin(turn), X * math.sin(turn) + Y * math.cos(turn)
    return (np.abs(x) / r) ** sharp + (np.abs(y) / r) ** sharp < 1

def ring(r0, r1):
    return (R >= r0) & (R < r1)

def hex_edges(size, width):
    """六角形の網目"""
    s = math.sqrt(3)
    best = np.full((2, N, N), 1e9)
    for ox, oy in ((0, 0), (0.5 * size, 0.5 * s * size)):
        dx = (X - ox + size / 2) % size - size / 2
        dy = (Y - oy + s * size / 2) % (s * size) - s * size / 2
        best = np.sort(np.concatenate([best, np.hypot(dx, dy)[None]]), 0)[:2]
    return best[1] - best[0] < width

def build():
    fx = {}
    fx["light"] = np.dstack([np.ones((N, N, 3)), np.clip(1 - R / 225, 0, 1) ** 2.2])
    fx["spark"] = layers((lines([[(40, -240), (-50, -70), (45, -20), (-40, 235)]], 62), 1, 1))
    fx["flash"] = layers((R < 165, 1, .4), (R < 128, 1, 1))
    fx["ring"] = layers((ring(178, 204), 1, .35), (ring(204, 232), 1, 1))
    f = puffs(5, 13, 95, 50, 78)[0]
    g = puffs(6, 9, 62, 36, 58)[0]
    h = puffs(7, 5, 34, 24, 40)[0]
    fx["fire"] = layers((f, (.86, .5, .35), .95), (g, (1, .86, .7), 1), (h, 1, 1))
    m, lit = puffs(11, 15, 118, 58, 92)
    fx["smoke"] = layers((m, .72, .8), (lit, 1, .8))
    turn = (A + R / 95) % (math.tau / 3) / (math.tau / 3)
    arm = (R > 55) & (R < 245)
    w = .52 * (1 - np.abs(R - 160) / 110)
    fx["swirl"] = layers((arm & (turn < w), 1, .35), (arm & (turn < w * .55), 1, .85))
    fx["dash_ring"] = layers((ring(158, 192) & (np.sin(A * 16) > -.2), 1, .4))
    fx["star"] = layers((star(150, .5), 1, .5), (star(112, .52), 1, 1))
    rays = star(140, .42) | star(92, .42, math.pi / 4)
    fx["flare"] = layers((R < 62, 1, .35), (rays, 1, .7), (R < 32, 1, 1))
    def tongue(k, y0):
        y = (Y + y0) / (215 * k)
        half = 118 * k * np.sqrt(np.clip(1 - y, 0, 1)) * np.clip(1 + y, 0, 1) ** .8
        return np.abs(X + 24 * k * np.sin(Y / 52)) < half
    fx["flame"] = layers((tongue(1, 0), (.86, .55, .4), .2), (tongue(.68, -34), (1, .85, .7), .4), (tongue(.38, -66), 1, .6))
    def jet(k):
        y = (200 - Y) / (430 * k)
        half = np.where((y >= 0) & (y < 1), 78 * k * np.clip(1 - y, 0, 1) ** .55, 0)
        half += np.where((y >= 0) & (y < .16), 95 * k * (1 - y / .16), 0)
        return np.abs(X) < half
    fx["muzzle"] = layers((jet(1), 1, .6), (jet(.7), 1, 1))
    dome = R < 232
    edge = hex_edges(62, 5)
    fx["barrier_glow"] = layers((dome, 1, .16), (dome & (R > 165), 1, .32), (dome & edge, 1, .75))
    fx["barrier_rim"] = layers((ring(214, 236), 1, .35), (ring(224, 234), 1, 1),
                               (ring(196, 206) & (np.abs(A + 2.3) < .55), 1, .9))
    # 4枚刃のレーザーブレード（時計回りに回る。刃の後ろに光の尾を引く）
    behind = (-A) % (math.tau / 4)
    along = np.clip((R - 40) / 205, 0, 1)
    side = R * np.sin(np.minimum(behind, math.tau / 4 - behind))
    blade = (R > 40) & (R < 245) & (np.minimum(behind, math.tau / 4 - behind) < .8)
    taper = np.sqrt(np.clip(1 - along ** 3, 0, 1))
    blue = (.2, .55, 1)
    fx["rotor"] = layers(*[((R > 60) & (R < 236) & (behind < t), blue, a) for t, a in ((.95, .2), (.6, .4), (.3, .6))],
                         (blade & (side < 60 * taper), blue, .85), (blade & (side < 25 * taper), 1, 1),
                         (R < 90, blue, .85), (R < 52, 1, 1))
    b = blob(31, 226, 9, .07)
    fx["blast"] = layers((b, (.8, .45, .3), .75), (blob(32, 188, 8, .09), (1, .72, .5), .9),
                         (blob(33, 132, 7, .12), (1, .95, .85), 1), (blob(34, 70, 6, .15), (.95, .55, .3), .75))
    return fx

def lab_ring(n=60):
    """研究室の輪（_Draw で文字と一緒に描くので、シェーダーを通さず実寸で作る）"""
    y, x = np.mgrid[0:n, 0:n] - (n - 1) / 2
    r, a = np.hypot(x, y), np.arctan2(y, x)
    on = (r >= 23) & (r < 26) | (r >= 26) & (r < 29) & (np.cos(a * 8) > .55)
    return np.dstack([np.where((r >= 23) & (r < 24), .6, 1.0)[..., None].repeat(3, -1), on.astype(float)])

# 敵の損傷（hull_damage.gdshader が読む）。機体と同じ大きさのドットで、色ではなく役割を書き込む
#   R: 0=無傷 85=焦げ 170=めくれた縁 255=裂け目 / G: 255=大破寸前だけに出る / B: 裂け目の奥の熱さ
SCORCH, LIP, GASH = 85, 170, 255

def gash(cell, seed, hits):
    """弾の当たった穴と、そこから走る亀裂。hits は (x, y, 穴の半径, 亀裂の長さ, 本数, 大破寸前だけか)"""
    g = rng(seed)
    out = np.zeros((cell, cell, 3), np.uint8)
    y, x = np.mgrid[0:cell, 0:cell].astype(float)
    for hx, hy, radius, length, count, late in hits:
        cut, heat = np.zeros((cell, cell), bool), np.zeros((cell, cell))
        angle = np.arctan2(y - hy, x - hx)
        d = np.hypot(x - hx, y - hy)
        rim = radius * (1 + .3 * np.sin(angle * 3 + g.uniform(0, math.tau)) + .15 * np.sin(angle * 5 + g.uniform(0, math.tau)))
        cut |= d < rim
        heat[d < rim] = np.clip(1.25 - d / radius * .5, .6, 1)[d < rim]
        def run(px, py, a, left, wide, forks):
            """折れながら進み、先ほど細くなる1本の亀裂"""
            total, side = left, g.choice([-1, 1])
            while left > 0:
                step = min(left, g.uniform(2.5, 5.5))
                side = -side
                turn = a + side * g.uniform(.25, .7)
                for t in np.arange(0, step, .5):
                    qx, qy = px + math.cos(turn) * t, py + math.sin(turn) * t
                    near = (left - t) / total
                    for ox, oy in ((0, 0), (1, 0)) if near > 1 - wide else ((0, 0),):
                        ix, iy = round(qx) + ox, round(qy) + oy
                        if 0 <= ix < cell and 0 <= iy < cell:
                            cut[iy, ix] = True
                            heat[iy, ix] = max(heat[iy, ix], near * .7)
                px, py, left = px + math.cos(turn) * step, py + math.sin(turn) * step, left - step
                if forks > 0 and left > 3 and g.uniform() < .4:
                    forks -= 1
                    run(px, py, a + g.choice([-1, 1]) * g.uniform(.8, 1.2), left * .6, 0, 0)
        first = g.uniform(0, math.tau)
        for k in range(count):
            a = first + k * math.tau / count + g.uniform(-.3, .3)
            run(hx + math.cos(a) * radius * .6, hy + math.sin(a) * radius * .6, a, length * (1.25 if k == 0 else g.uniform(.5, .8)), .3 if radius > 2 else 0, 1)
        # 裂け目の下側のふちだけ、めくれて光を受ける（上から光が当たるので、溝に見える）
        lip = np.roll(cut, 1, 0) & ~cut
        lip[0] = False
        burnt = (d < radius * 1.9 + .6 + g.uniform(-.8, .8, d.shape)) & ~cut & ~lip
        fresh = out[..., 0] < GASH
        for mask, tone in ((burnt & (out[..., 0] == 0), SCORCH), (lip & fresh, LIP), (cut & fresh, GASH)):
            out[mask] = np.dstack([np.full((cell, cell), tone), np.full((cell, cell), 255 * late), heat * 255 * (tone == GASH)])[mask]
    return out

def hull_damage():
    """小さい機体（28ドットまで）・中くらい（56ドットまで）・大きい機体の3種を、1枚に並べる"""
    sheet = np.zeros((144, 96, 3), np.uint8)
    sheet[0:96, 0:96] = gash(96, 5, ((33, 36, 3, 24, 4, 0), (64, 60, 2.6, 18, 3, 0), (62, 30, 2.8, 20, 4, 1), (34, 66, 3.2, 20, 4, 1)))
    sheet[96:144, 0:48] = gash(48, 8, ((17, 20, 1.9, 13, 4, 0), (31, 29, 2.3, 12, 4, 1)))
    sheet[96:120, 48:72] = gash(24, 3, ((9, 10, 1.1, 7, 3, 0), (15, 14, 1.4, 6, 3, 1)))
    return sheet

if __name__ == "__main__":
    dst = sys.argv[1]
    os.makedirs(dst, exist_ok=True)
    for name, im in {**build(), "lab_ring": lab_ring()}.items():
        Image.fromarray(np.rint(im * 255).astype(np.uint8)).save(f"{dst}/{name}.png", optimize=True)
        print("FX", name)
    Image.fromarray(hull_damage()).save(f"{dst}/hull_damage.png", optimize=True)
