"""出撃ムービー用に、船の立体モデルを glb で書き出す（Blender で実行する）。
バトル中は中が見えるように天井を外して見せているだけなので、ムービーの船には天井を付ける。
材質はパレットの行番号として UV の x に入れ、色はゲーム側のシェーダーが ramps.png から引く。
  blender -b -P launch_ship.py -- <書き出し先の絶対パスのフォルダ>"""
import math
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import kit
from kit import ball, box, cyl, poly, ring, rod, tube
from palette import NAMES
import models

SCALE = 1 / 30          # 1ドットあたりの長さ。船の全長がおよそ 6 になる

def belly():
    """上から見た絵には出てこない船底と噴射口"""
    outer = [(-38, -95), (38, -95), (58, -72), (70, -34), (70, 40), (59, 70), (42, 88), (-42, 88), (-59, 70), (-70, 40), (-70, -34), (-58, -72)]
    poly(outer, -7, 0, "hull", 0)
    poly([(x * .86, y * .88) for x, y in outer], -13, -7, "steel", 0)
    poly([(x * .56, y * .72) for x, y in outer], -19, -13, "blue", 0)
    for y in (-46, 0, 46):
        box(-24, y - 3, 24, y + 3, -20.5, -19, "gcyan", 0)
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl(sx * 38, sy * 52, 9, -18, -12, "gold", 0, n=10)       # 離陸用の下向き噴射口
            cyl(sx * 38, sy * 52, 6, -18.6, -17.9, "gorange", 0, n=10)
    # 推進器の奥の光
    for x, y in ((-64, 78.2), (64, 78.2)):
        box(x - 5, y - 1, x + 5, y + .6, -6, 3, "gorange", 0)
    box(-9, 95.2, 9, 96, -6, 3, "gorange", 0)

def trim():
    """横から見たときに見える、外板の帯と窓（上から見た絵では縁に隠れる）"""
    edge = [(-38, -95), (38, -95), (58, -72), (70, -34), (70, 40), (59, 70), (42, 88), (-42, 88), (-59, 70), (-70, 40), (-70, -34), (-58, -72)]
    ring([(x * 1.008, y * 1.008) for x, y in edge], [(x * .97, y * .97) for x, y in edge], .4, 2.4, "blue", 0)
    ring([(x * 1.012, y * 1.012) for x, y in edge], [(x * .97, y * .97) for x, y in edge], -4.4, -3.2, "gold", 0)
    for i in range(5):                      # 艦首の窓
        box(-27 + i * 11.4, -96.2, -18.6 + i * 11.4, -94, 4.6, 8, "gcyan", 0)
    for sx in (-1, 1):
        for i in range(6):                  # 舷側の窓
            x0, x1 = sorted((sx * 69, sx * 71))
            box(x0, -30 + i * 10.4, x1, -23.6 + i * 10.4, 5, 7.6, "gcyan", 0)
        for y in (-32, 28):                 # 継ぎ目
            x0, x1 = sorted((sx * 69, sx * 71.4))
            box(x0, y, x1, y + 1.6, -6.5, 10.5, "steel", 0)

INNER = [(-30, -80), (30, -80), (45, -63), (55, -30), (55, 38), (46, 60), (32, 74), (-32, 74), (-46, 60), (-55, 38), (-55, -30), (-45, -63)]

def remove_interior():
    """天井で隠れる床・壁・設備を捨てる"""
    for o in list(bpy.context.scene.objects):
        if all(abs(v.co.x) < 56 and -75 < v.co.y < 81 and v.co.z < 11.5 for v in o.data.vertices):
            bpy.data.objects.remove(o)

def clip(points, x0, y0, x1, y1):
    """凸多角形を長方形で切り抜く"""
    for axis, limit, sign in ((0, x0, 1), (0, x1, -1), (1, y0, 1), (1, y1, -1)):
        out = []
        for a, b in zip(points, points[1:] + points[:1]):
            da, db = (a[axis] - limit) * sign, (b[axis] - limit) * sign
            if da >= 0:
                out.append(a)
            if da * db < 0:
                t = da / (da - db)
                out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
        points = out
    return points

def roof():
    """天井: 装甲板・艦橋・中央のドーム・背骨・排気口・アンテナ"""
    poly([(x * 1.02, y * 1.02) for x, y in INNER], 10, 14.5, "steel", 1.0, top=.96)
    deck = [(x * .93, y * .94) for x, y in INNER]
    rows = ((-76, -44, "hull"), (-42, -22, "blue"), (-20, 20, "hull"), (22, 44, "hull"), (46, 72, "blue"))
    for sx in (-1, 1):
        for y0, y1, mat in rows:
            for a, b in ((11, 33), (34.6, 54)):
                x0, x1 = sorted((sx * a, sx * b))
                plate = clip(deck, x0, y0, x1, y1)
                if len(plate) > 2:
                    poly(plate, 14, 16.4 if a < 20 else 15.8, mat, 0)
        for y in (-32, 33):                                  # 板の継ぎ目の灯り
            box(*sorted((sx * 40, sx * 48))[:1], y - 1, sorted((sx * 40, sx * 48))[1], y + 1, 15, 16.8, "gcyan", 0)
        for k in range(4):                                   # 後ろの排気口
            box(*sorted((sx * 15, sx * 29))[:1], 49 + k * 4, sorted((sx * 15, sx * 29))[1], 51.2 + k * 4, 16, 18, "steel" if k % 2 else "gorange", 0)
        rod(sx * 31, -20, sx * 31, 20, 1.6, 17, "gold")      # 配管
    # 背骨
    box(-9, 24, 9, 74, 14, 20, "hull", 1.2, top=.86)
    box(-3.4, 30, 3.4, 70, 19.5, 21, "blue", 0)
    for y in (36, 46, 56):
        box(-1.6, y, 1.6, y + 4, 21, 21.8, "gcyan", 0)
    box(-9, -46, 9, -24, 14, 19, "hull", 1.2, top=.9)
    # 艦橋（窓が帯のように前と横を囲む）
    bridge = [(-17, -76), (17, -76), (25, -62), (20, -44), (-20, -44), (-25, -62)]
    middle = lambda k: [(x * k, -60 + (y + 60) * k) for x, y in bridge]
    poly(bridge, 14, 19, "hull", 1.0)
    poly(middle(.94), 19, 23, "gcyan", 0, top=.94)
    poly(middle(.98), 23, 26, "blue", 1.0, top=.86)
    box(-8, -66, 8, -52, 26, 28, "hull", 0, top=.8)
    # 中央のドーム
    cyl(0, 0, 28, 14, 18.5, "hull", 1.2, n=24)
    tube(0, 0, 21.5, 24, 18, 20, "gold", 0, n=24)
    ball(0, 0, 18.5, 21.5, 21.5, 9.5, "blue")
    for a in (0, 1, 2):                                      # ドームの骨
        ball(0, 0, 18.5, 1.5, 22.2, 10.3, "hull", rot=math.pi * a / 3)
    cyl(0, 0, 5, 26, 30, "hull", 0, n=12)
    cyl(0, 0, 2.6, 30, 31, "gcyan", 0, n=10)
    # アンテナ
    cyl(-24, 40, 3.4, 16, 19, "steel", 0, n=8)
    cyl(-24, 40, .9, 19, 38, "steel", 0, n=6)
    cyl(-24, 40, 1.6, 38, 40.5, "gred", 0, n=6)
    cyl(24, 40, 6.5, 19, 21, "hull", 0, n=12, top=1.25)
    cyl(24, 40, 2, 16, 19, "steel", 0, n=8)

def main(path, build):
    kit.reset()
    finish = kit._finish
    # 低い解像度で描くので、面取りは大きな外板だけに残す
    kit._finish = lambda bm, mat, bevel, segments=2, smooth=False: finish(bm, mat, bevel if bevel >= 1.0 else 0, 1, smooth)
    build()
    kit._finish = finish
    remove_interior()
    belly()
    trim()
    roof()
    for o in bpy.context.scene.objects:
        mesh = o.data
        row = (NAMES.index(mesh.materials[0].name) + .5) / len(NAMES)
        layer = mesh.uv_layers.new(name="UVMap")
        for loop in layer.data:
            loop.uv = (row, .5)
        mesh.materials.clear()
        o.select_set(True)
    bpy.context.view_layer.objects.active = bpy.context.scene.objects[0]
    bpy.ops.object.join()
    ship = bpy.context.view_layer.objects.active
    ship.name = ship.data.name = "LaunchShip"
    ship.scale = (SCALE,) * 3
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_apply=True, export_materials='NONE', export_animations=False)
    print("RENDERED", os.path.basename(path), len(ship.data.polygons), flush=True)

folder = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
for name, build in (("ship", models.ship), ("ship_heavy", models.ship_heavy), ("ship_assault", models.ship_assault)):
    main(f"{folder}/{name}.glb", build)
