"""増えたスキルとSPスキルのアイコン（18×18）。描く道具は ui.py の Icon を受け取って使う"""
import math

def build(I, W, G, N, star, bullet, ship, gun, shield, cross):
    """名前: 絵 の辞書を返す"""
    up = lambda i, x, y, c=W: i.poly((x, y), (x + 3, y - 3), (x + 6, y), c=c).box(x + 2, y, x + 4, y + 3, c)

    def clear(i, x0=8, y0=8):
        return i.box(x0, y0, 17, 17, N)

    def aim(i, c=W):                       # 照準
        return i.oval(1, 1, 16, 16, c).oval(3, 3, 14, 14, N).box(8, 0, 9, 5, c).box(8, 12, 9, 17, c).box(0, 8, 5, 9, c).box(12, 8, 17, 9, c)

    def skull(i, x=2, y=1, c=W):           # どくろ
        return i.oval(x, y, x + 13, y + 11, c).box(x + 3, y + 10, x + 10, y + 14, c).box(x + 3, y + 5, x + 5, y + 7, N) \
            .box(x + 8, y + 5, x + 10, y + 7, N).box(x + 6, y + 9, x + 7, y + 10, N).box(x + 5, y + 12, x + 5, y + 14, N).box(x + 8, y + 12, x + 8, y + 14, N)

    def drop(i, x, y, r, c=W):             # しずく
        return i.poly((x, y), (x - r, y + r * 1.7), (x + r, y + r * 1.7), c=c).oval(x - r, y + r, x + r, y + r * 3, c)

    def bolt(i, x=0, c=W):                 # 稲妻
        return i.poly((x + 10, 0), (x + 3, 9), (x + 8, 9), (x + 6, 17), (x + 15, 7), (x + 10, 7), (x + 13, 0), c=c)

    def flame(i, x=8.5, c=W, s=1.0):       # 炎
        return i.poly((x, 0), (x + 5 * s, 7), (x + 6 * s, 12), (x + 3 * s, 17), (x - 3 * s, 17), (x - 6 * s, 12), (x - 4 * s, 7), (x - 2 * s, 9), c=c)

    def flake(i, c=W):                     # 雪の結晶
        for k in range(3):
            a = k * math.pi / 3 + math.pi / 2
            x, y = 8 * math.cos(a), 8 * math.sin(a)
            i.line(8.5 - x, 8.5 - y, 8.5 + x, 8.5 + y, c=c)
        return i.oval(5, 5, 12, 12, G).oval(7, 7, 10, 10)

    def arcs(i, n, c=W):                   # 広がる波
        for k in range(n):
            r = 5 + k * 5
            i.d.arc((8.5 - r, 16 - r, 8.5 + r, 16 + r), 205, 335, fill=(W if k % 2 == 0 else G), width=2)
        return i.oval(6, 13, 11, 17, c)

    def meteor(i, x, y, r, c=W):           # 尾を引く隕石
        return i.line(x, y, x + r * 2.4, y - r * 2.4, c=G, w=max(1, round(r))).oval(x - r, y - r, x + r, y + r, c)

    def gear(i, c=W):
        for a in range(8):
            x, y = 8.5 + 7 * math.cos(a * math.pi / 4), 8.5 + 7 * math.sin(a * math.pi / 4)
            i.box(round(x - 1.5), round(y - 1.5), round(x + 1.5), round(y + 1.5), c)
        return i.oval(3, 3, 14, 14, c).oval(6, 6, 11, 11, N)

    def loop(i):                           # 回る矢印
        i.oval(1, 1, 16, 16).oval(4, 4, 13, 13, N).box(9, 0, 17, 6, N)
        return i.poly((8, 0), (8, 7), (14, 3))

    def crown(i, y=2, c=W):                # 王冠（ボス）
        return i.poly((1, y), (5, y + 5), (8.5, y - 1), (12, y + 5), (16, y), (15, y + 11), (2, y + 11), c=c).box(2, y + 9, 15, y + 11, G)

    def shot(i, x, y, c=W):                # 小さな弾
        return i.poly((x + 1, y), (x + 2, y), (x + 3, y + 3), (x + 3, y + 7), (x, y + 7), (x, y + 3), c=c)

    def fang(i):                           # 牙
        return i.poly((0, 2), (17, 2), (17, 6), (15, 6), (13, 13), (10, 6), (7, 6), (4, 13), (2, 6), (0, 6)).box(0, 2, 17, 3, G)

    o = {}
    # ---- スキル ----
    o["skill_critical"] = aim(I()).poly(*star(8.5, 8.5, 5, 2, 4))
    o["skill_boss"] = crown(I(), 1).box(7, 13, 10, 17).box(4, 15, 13, 16, G)
    o["skill_last_stand"] = flame(I(), c=G).poly((8.5, 5), (12, 10), (11, 15), (6, 15), (5, 10))
    o["skill_reload"] = clear(loop(I()), 5, 6).poly((4, 14), (9, 14), (6, 17), c=N).box(6, 6, 7, 12).box(9, 6, 10, 12, G).box(12, 6, 12, 10)
    o["skill_overdrive"] = I().oval(0, 1, 17, 18).oval(2, 3, 15, 16, N).box(0, 13, 17, 17, N).line(8, 12, 13, 5, w=2).oval(6, 10, 10, 14).box(2, 10, 3, 11, G).box(14, 10, 15, 11, G).box(8, 3, 9, 5, G)
    o["skill_berserk"] = I().line(1, 1, 15, 15, w=3).line(16, 1, 2, 15, w=3, c=G).line(1, 11, 6, 16, w=2).line(16, 11, 11, 16, w=2, c=G)
    ms = I()
    for x, y, c in ((0, 7, G), (7, 1, W), (14, 7, G)):
        shot(ms, x, y, c).box(x, y + 8, x + 3, y + 9, c)
    o["skill_multi_shot"] = ms
    o["skill_big_shot"] = I().poly((7, 0), (10, 0), (15, 6), (15, 13), (2, 13), (2, 6)).box(12, 6, 15, 13, G).box(2, 15, 15, 17, G).box(5, 5, 6, 9, G)
    o["skill_long_range"] = I().box(0, 7, 12, 10).poly((11, 3), (17, 8.5), (11, 14)).box(0, 3, 1, 14, G).box(4, 10, 11, 10, G)
    o["skill_blast"] = I().oval(0, 0, 17, 17, G).oval(2, 2, 15, 15, N).poly(*star(8.5, 8.5, 7, 3.4, 8)).oval(7, 7, 10, 10, N)
    o["skill_venom"] = drop(drop(I(), 6, 0, 5), 14, 6, 3, G).box(4, 9, 5, 11, N).box(7, 9, 8, 11, N).box(5, 13, 7, 13, N)
    o["skill_chain"] = I().poly(*star(5, 5, 5.5, 2.4, 8)).poly(*star(13, 7, 4.4, 2, 8), c=G).poly(*star(7, 13, 4.6, 2, 8))
    o["skill_evolve_shot"] = up(up(shot(I(), 7, 9), 0, 6), 11, 6).poly((8.5, 0), (12, 4), (5, 4)).box(8, 4, 9, 8).box(7, 13, 10, 16, G)
    ev = I().box(7, 7, 10, 17).line(8, 8, 1, 1, w=2).line(9, 8, 16, 1, w=2).line(8, 8, 8, 0, w=2)
    o["skill_evolve_beam"] = ev.oval(0, 0, 4, 4, G).oval(13, 0, 17, 4, G).oval(6, 0, 11, 4)
    o["skill_shield"] = shield(I()).box(5, 5, 6, 10, N).box(11, 5, 12, 10, N).box(5, 5, 12, 6, N).box(5, 10, 12, 11, N)
    jam = I().box(8, 7, 9, 17).box(5, 16, 12, 17, G)
    for r in (4, 8):
        jam.d.arc((8.5 - r, 6 - r, 8.5 + r, 6 + r), 140, 220, fill=W, width=2)
        jam.d.arc((8.5 - r, 6 - r, 8.5 + r, 6 + r), -40, 40, fill=W, width=2)
    o["skill_jammer"] = jam.oval(6, 3, 11, 8).line(1, 17, 16, 2, c=N, w=3).line(1, 16, 15, 2, c=G, w=1)
    o["skill_emergency"] = I().poly((8.5, 0), (17, 16), (0, 16)).box(7, 6, 10, 14, N).box(5, 8, 12, 12, N).box(8, 7, 9, 13).box(6, 9, 11, 11)
    o["skill_vampire"] = drop(fang(I()), 8.5, 10, 2.4, G)
    o["skill_scrap"] = gear(I()).oval(7, 7, 10, 10, G)
    o["skill_sp_charge"] = I().box(1, 3, 13, 15).box(14, 6, 16, 12, G).box(3, 5, 11, 13, N).poly((8, 4), (4, 9.5), (7, 9.5), (6, 14), (11, 8), (8, 8))
    # ---- SPスキル: 攻撃 ----
    o["sp_triple_wave"] = arcs(I(), 3)
    o["sp_meteor"] = meteor(meteor(I(), 5, 12, 4.5), 13, 14, 2.4)
    carpet = I()
    for x, y, c in ((1, 0, W), (7, 3, G), (13, 0, W)):
        carpet.box(x, y, x + 3, y + 5, c).poly((x, y + 5), (x + 3, y + 5), (x + 1.5, y + 8), c=c)
    o["sp_carpet"] = carpet.poly(*star(4, 14, 4, 1.8, 6), c=G).poly(*star(13, 14, 4, 1.8, 6))
    o["sp_boss_breaker"] = crown(I(), 4).line(16, 0, 1, 17, c=N, w=5).line(16, 0, 2, 16, w=2)
    o["sp_vampire"] = fang(arcs(I(), 1).box(0, 13, 17, 17, N)).oval(6, 12, 11, 17, G)
    storm = gear(I()).box(9, 9, 17, 17, N)
    o["sp_scrap_storm"] = storm.oval(10, 10, 17, 17, G).oval(12, 12, 15, 15, N)
    o["sp_critical"] = I().poly(*star(8.5, 8.5, 9.5, 2.4, 4)).poly(*star(8.5, 8.5, 7, 3, 4, math.pi / 4), c=G).oval(6, 6, 11, 11)
    solar = I()
    for k in range(8):
        a = k * math.pi / 4
        solar.line(8.5 + 6 * math.cos(a), 8.5 + 6 * math.sin(a), 8.5 + 9 * math.cos(a), 8.5 + 9 * math.sin(a), w=2, c=W if k % 2 else G)
    o["sp_solar"] = solar.oval(4, 4, 13, 13).oval(9, 9, 12, 12, G)
    o["sp_shatter"] = I().poly((8, 0), (15, 4), (15, 13), (8, 17), (2, 13), (2, 4)).line(8, 0, 6, 7, 11, 10, 8, 17, c=N, w=2).poly((9, 1), (15, 4), (11, 8), c=G).line(2, 9, 7, 8, c=N, w=1)
    # ---- SPスキル: 妨害 ----
    o["sp_plague"] = skull(I())
    o["sp_zero"] = flake(I())
    o["sp_thunder"] = bolt(bolt(I(), 4, G), -3)
    virus = I()
    for k in range(8):
        a = k * math.pi / 4
        x, y = 8.5 + 7 * math.cos(a), 8.5 + 7 * math.sin(a)
        virus.line(8.5, 8.5, x, y, w=1).box(round(x - 1), round(y - 1), round(x), round(y), G)
    o["sp_virus"] = virus.oval(4, 4, 13, 13).box(6, 6, 7, 7, N).box(10, 8, 11, 9, N).box(7, 10, 8, 11, N)
    o["sp_jam"] = I().oval(0, 0, 17, 17).oval(3, 3, 14, 14, N).line(3, 14, 14, 3, w=3).oval(7, 7, 10, 10, G)
    # ---- SPスキル: 強化・守り ----
    o["sp_repair"] = shield(I(), ).box(7, 3, 10, 13, N).box(4, 6, 13, 9, N).box(8, 4, 9, 12).box(5, 7, 12, 8)
    fort = I().box(1, 6, 16, 17).box(7, 10, 10, 17, N)
    for x in (1, 7, 13):
        fort.box(x, 2, x + 3, 6)
    o["sp_fortress"] = fort.box(1, 9, 16, 9, G).box(1, 16, 5, 17, G).box(12, 16, 16, 17, G)
    o["sp_overclock"] = I().oval(0, 0, 17, 17).oval(2, 2, 15, 15, N).box(8, 3, 9, 9).box(8, 8, 13, 9).box(8, 0, 9, 1, N).poly((2, 16), (0, 11), (6, 14), c=G)
    o["sp_surge"] = up(up(I(), 1, 4, G), 11, 4, G).poly((8.5, 0), (15, 7), (11, 7), (11, 13), (6, 13), (6, 7), (2, 7)).box(6, 15, 11, 17, G)
    bs = I()
    for x, y, c in ((0, 5, G), (4, 1, W), (10, 1, W), (14, 5, G), (7, 8, W)):
        shot(bs, x, y, c)
    o["sp_bullet_storm"] = bs
    o["sp_giant"] = I().oval(0, 0, 17, 17).oval(9, 8, 16, 16, G).box(4, 4, 7, 5, G).box(4, 4, 5, 7, G)
    o["sp_evolve"] = I().poly((8.5, 0), (15, 6), (2, 6)).poly((8.5, 5), (15, 11), (2, 11), c=G).poly((8.5, 10), (15, 16), (2, 16)).poly((8.5, 13), (12, 16.5), (5, 16.5), c=N)
    o["sp_ammo"] = I().oval(0, 5, 8, 13).oval(9, 5, 17, 13).oval(2, 7, 6, 11, N).oval(11, 7, 15, 11, N).box(7, 8, 10, 10, G)
    o["sp_refresh"] = loop(I()).poly((9, 11), (9, 17), (3, 14), c=G).oval(7, 7, 10, 10)
    return o

def build_support(I, W, G, N, star, bullet, ship, gun, shield, cross):
    """状態異常・援護のスキルと、砲塔を増やす研究（後から足したので、ui.py の末尾に置く）"""
    o = {}
    # 起爆: 導火線に火のついた爆弾
    o["skill_ignite"] = I().oval(0, 5, 12, 17).box(8, 3, 12, 7).line(11, 4, 14, 2, c=G, w=2).poly(*star(14.5, 3, 3.8, 1.5, 4)).box(3, 8, 4, 11, G).box(4, 7, 6, 8, G)
    # 固着: 減らないように留めたゲージ
    o["skill_hold"] = I().box(0, 9, 17, 16).box(2, 11, 15, 14, N).box(2, 11, 12, 14, G).box(6, 6, 11, 12).box(7, 0, 10, 6, N).oval(5, 0, 12, 8).oval(7, 2, 10, 6, N).box(6, 6, 11, 13).box(8, 8, 9, 11, N)
    # 拡散: 1つの粒から、まわりへ散る粒
    sc = I()
    for k in range(6):
        a = k * math.pi / 3 + math.pi / 6
        x, y = 8.5 + 7 * math.cos(a), 8.5 + 7 * math.sin(a)
        sc.line(8.5, 8.5, x, y, c=G, w=1).oval(round(x) - 2, round(y) - 2, round(x) + 1, round(y) + 1, W if k % 2 else G)
    o["skill_scatter"] = sc.oval(5, 5, 12, 12)
    # 旋光: 船から伸びて回る光線
    sw = I()
    sw.d.arc((0, 0, 17, 17), 300, 40, fill=G, width=2)
    sw.d.arc((0, 0, 17, 17), 120, 220, fill=G, width=2)
    o["skill_sweep"] = sw.line(2, 15, 15, 2, w=3).oval(5, 5, 12, 12).oval(7, 7, 10, 10, N)
    # 僚機: 編隊を組む4機
    def jet(i, x, y, c=W):
        return i.poly((x + 3, y), (x + 4, y), (x + 7, y + 6), (x + 4, y + 5), (x + 3, y + 5), (x, y + 6), c=c)
    wing = I()
    for x, y, c in ((5, 0, W), (0, 6, G), (10, 6, G), (5, 11, W)):
        jet(wing, x, y, c)
    o["skill_wingmen"] = wing
    # 防衛機: 三脚に載った小型砲
    o["skill_sentry"] = I().box(8, 4, 17, 6).box(2, 2, 10, 9).box(4, 4, 6, 6, N).box(5, 10, 7, 11, G).line(6, 10, 1, 17, w=2).line(6, 10, 11, 17, w=2).box(5, 11, 7, 17, G)
    # 報復: 当たった弾を、輪になって跳ね返す
    rt = I().oval(4, 4, 13, 13).oval(6, 6, 11, 11, N).oval(7, 7, 10, 10, G)
    for a in range(4):
        x, y = 8.5 + 8 * math.cos(a * math.pi / 2), 8.5 + 8 * math.sin(a * math.pi / 2)
        dx, dy = math.cos(a * math.pi / 2), math.sin(a * math.pi / 2)
        rt.poly((x + dx, y + dy), (x - 3 * dx + 3 * dy, y - 3 * dy + 3 * dx), (x - 3 * dx - 3 * dy, y - 3 * dy - 3 * dx))
    o["skill_retaliate"] = rt
    # 外殻: 船を包む六角の殻
    o["skill_shell"] = I().poly((8, 0), (9, 0), (17, 4), (17, 13), (9, 17), (8, 17), (0, 13), (0, 4)).poly((8.5, 3), (14, 6), (14, 11), (8.5, 14), (3, 11), (3, 6), c=N).poly((8.5, 5), (12, 11), (5, 11)).box(13, 5, 16, 12, G)
    # 鈍化: 時計
    o["skill_slow"] = I().oval(0, 0, 17, 17).oval(2, 2, 15, 15, N).box(8, 4, 9, 9).line(8, 9, 12, 12, w=2).box(8, 2, 9, 2, G).box(8, 15, 9, 15, G).box(2, 8, 2, 9, G).box(15, 8, 15, 9, G)
    # 追加砲塔: 砲と足す印
    o["skill_turret"] = gun(I()).box(10, 9, 17, 17, N).box(13, 10, 14, 17).box(10, 13, 17, 14)
    # 護衛機: 船のまわりを回る1機
    es = I()
    es.d.arc((1, 1, 16, 16), 0, 360, fill=G, width=1)
    o["skill_escort"] = jet(es.box(9, 0, 17, 7, N).oval(5, 7, 11, 13), 10, 0)
    # 刃輪: 回る刃
    bl = I()
    for k in range(6):
        a = k * math.pi / 3
        tip = (8.5 + 9.5 * math.cos(a + .5), 8.5 + 9.5 * math.sin(a + .5))
        bl.poly((8.5 + 6 * math.cos(a - .5), 8.5 + 6 * math.sin(a - .5)), tip, (8.5 + 5 * math.cos(a + .5), 8.5 + 5 * math.sin(a + .5)))
    o["skill_blade"] = bl.oval(2, 2, 15, 15).oval(5, 5, 12, 12, N).oval(5, 5, 12, 12, N)
    # 成長弾: 進むほど大きくなる弾
    o["skill_growth"] = I().oval(0, 13, 4, 17, G).oval(3, 8, 9, 14, G).oval(7, 0, 17, 10).oval(9, 2, 12, 5, G)
    # 分身弾: 当たった所から、別の向きへ分かれる弾
    o["skill_clone"] = I().box(7, 9, 10, 17, G).poly(*star(8.5, 9, 4.5, 2, 4)).line(8, 8, 3, 3, w=1, c=G).line(9, 8, 14, 3, w=1, c=G).oval(0, 0, 5, 5).oval(12, 0, 17, 5, G)
    return o
