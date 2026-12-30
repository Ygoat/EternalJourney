"""出撃ムービー用に、船の立体モデルを glb で書き出す（Blender で実行する）。
バトル中は中が見えるように天井を外して見せているだけなので、ムービーの船には天井（canopy.py）を付ける。
材質はパレットの行番号として UV の x に入れ、色はゲーム側のシェーダーが ramps.png から引く。
  blender -b -P launch_ship.py -- <書き出し先の絶対パスのフォルダ>"""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import kit
from kit import box, cyl, poly, ring
from palette import LAUNCH
import canopy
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

def remove_interior():
    """天井で隠れる床・壁・設備を捨てる"""
    for o in list(bpy.context.scene.objects):
        if all(abs(v.co.x) < 56 and -75 < v.co.y < 81 and v.co.z < 11.5 for v in o.data.vertices):
            bpy.data.objects.remove(o)

def main(path, build, style):
    kit.reset()
    finish = kit._finish
    # 低い解像度で描くので、面取りは大きな外板だけに残す
    kit._finish = lambda bm, mat, bevel, segments=2, smooth=False: finish(bm, mat, bevel if bevel >= 1.0 else 0, 1, smooth)
    build()
    kit._finish = finish
    remove_interior()
    belly()
    trim()
    canopy.canopy(style)
    for o in bpy.context.scene.objects:
        mesh = o.data
        row = (LAUNCH.index(mesh.materials[0].name) + .5) / len(LAUNCH)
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
for name, build, style in (("ship", models.ship, canopy.STANDARD), ("ship_heavy", models.ship_heavy, canopy.HEAVY), ("ship_assault", models.ship_assault, canopy.ASSAULT)):
    main(f"{folder}/{name}.glb", build, style)
