"""ドット絵を assets/pixel/ に置き、色と法線をまとめた CanvasTexture（.tres）を作る"""
import os, shutil, sys
px, dst = sys.argv[1:3]
os.makedirs(dst, exist_ok=True)
for f in sorted(os.listdir(px)):
    shutil.copyfile(f"{px}/{f}", f"{dst}/{f}")
for f in sorted(os.listdir(px)):
    n = f[:-4]
    if n[-2:] in ("_n", "_g") or not os.path.exists(f"{px}/{n}_n.png"):
        continue
    with open(f"{dst}/{n}.tres", "w", encoding="utf-8", newline="\n") as o:
        o.write(f'''[gd_resource type="CanvasTexture" load_steps=3 format=3]

[ext_resource type="Texture2D" path="res://assets/pixel/{n}.png" id="1_color"]
[ext_resource type="Texture2D" path="res://assets/pixel/{n}_n.png" id="2_normal"]

[resource]
diffuse_texture = ExtResource("1_color")
normal_texture = ExtResource("2_normal")
''')
