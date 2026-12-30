"""Blender 側の部品。座標はドット単位、画像と同じ向き（x 右、y 下）、z は手前。"""
import math
import bpy
import bmesh
from palette import NAMES

_mats = {}

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _mats.clear()

def _mat(name):
    if name not in _mats:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        _mats[name] = m
    return _mats[name]

def _finish(bm, mat, bevel, segments=2, smooth=False):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=[e for e in bm.edges if e.calc_face_angle(0) > 0.6], offset=bevel,
                        segments=segments, profile=0.5, affect='EDGES', clamp_overlap=True)
    mesh = bpy.data.meshes.new("m")
    bm.to_mesh(mesh)
    bm.free()
    if smooth:
        for p in mesh.polygons:
            p.use_smooth = True
    mesh.materials.append(_mat(mat))
    o = bpy.data.objects.new("o", mesh)
    bpy.context.scene.collection.objects.link(o)
    return o

def poly(points, z0, z1, mat, bevel=0.8, top=1.0):
    """多角形の柱。top<1 で上面をすぼめる"""
    bm = bmesh.new()
    cx = sum(p[0] for p in points) / len(points)
    cy = sum(p[1] for p in points) / len(points)
    lo = [bm.verts.new((x, -y, z0)) for x, y in points]
    hi = [bm.verts.new((cx + (x - cx) * top, -(cy + (y - cy) * top), z1)) for x, y in points]
    bm.faces.new(lo)
    bm.faces.new(hi)
    n = len(points)
    for i in range(n):
        bm.faces.new((lo[i], lo[(i + 1) % n], hi[(i + 1) % n], hi[i]))
    return _finish(bm, mat, bevel)

def box(x0, y0, x1, y1, z0, z1, mat, bevel=0.6, top=1.0):
    return poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], z0, z1, mat, bevel, top)

def ring(outer, inner, z0, z1, mat, bevel=1.0):
    """外周と内周（同じ点数）の間を埋めた枠"""
    bm = bmesh.new()
    n = len(outer)
    v = [[bm.verts.new((x, -y, z)) for x, y in pts] for pts, z in ((outer, z0), (outer, z1), (inner, z1), (inner, z0))]
    for i in range(n):
        j = (i + 1) % n
        for a in range(4):
            b = (a + 1) % 4
            bm.faces.new((v[a][i], v[a][j], v[b][j], v[b][i]))
    return _finish(bm, mat, bevel)

def circle(cx, cy, r, n=32, phase=0.0):
    return [(cx + r * math.cos(phase + i * math.tau / n), cy + r * math.sin(phase + i * math.tau / n)) for i in range(n)]

def cyl(cx, cy, r, z0, z1, mat, bevel=0.6, n=24, top=1.0):
    return poly(circle(cx, cy, r, n), z0, z1, mat, bevel, top)

def tube(cx, cy, r0, r1, z0, z1, mat, bevel=0.6, n=32):
    return ring(circle(cx, cy, r1, n), circle(cx, cy, r0, n), z0, z1, mat, bevel)

def ball(cx, cy, z, rx, ry, rz, mat, rot=0.0):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=28, v_segments=16, radius=1.0)
    c, s = math.cos(-rot), math.sin(-rot)
    for v in bm.verts:
        x, y = v.co.x * rx, v.co.y * ry
        v.co = (cx + x * c - y * s, -cy + x * s + y * c, z + v.co.z * rz)
    return _finish(bm, mat, 0, smooth=True)

def rod(x0, y0, x1, y1, r, z, mat):
    """寝かせた円柱（砲身・配管）"""
    bm = bmesh.new()
    n = 14
    dx, dy = x1 - x0, y1 - y0
    length = math.hypot(dx, dy)
    nx, ny = -dy / length, dx / length
    rings = []
    for px, py in ((x0, y0), (x1, y1)):
        rings.append([bm.verts.new((px + nx * r * math.cos(a), -(py + ny * r * math.cos(a)), z + r * math.sin(a)))
                      for a in (i * math.tau / n for i in range(n))])
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((rings[0][i], rings[0][j], rings[1][j], rings[1][i]))
    bm.faces.new(rings[0])
    bm.faces.new(rings[1])
    o = _finish(bm, mat, 0, smooth=False)
    return o

def _skin(rings, mat, bevel=0):
    """同じ点数の輪をつないで立体にし、両端をふさぐ"""
    bm = bmesh.new()
    v = [[bm.verts.new((x, -y, z)) for x, y, z in pts] for pts in rings]
    n = len(v[0])
    for a, b in zip(v, v[1:]):
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((a[i], a[j], b[j], b[i]))
    bm.faces.new(v[0])
    bm.faces.new(v[-1])
    return _finish(bm, mat, bevel)

def prism(points, offset, mat, bevel=0):
    """空間の多角形（x, y, z）を offset の向きに押し出した板。傾いた装甲板や翼に使う"""
    dx, dy, dz = offset
    return _skin([points, [(x + dx, y + dy, z + dz) for x, y, z in points]], mat, bevel)

def loft(sections, mat, bevel=0):
    """断面（y, [(x, z), ...]）を前から後ろへつないだ胴体"""
    return _skin([[(x, y, z) for x, z in shape] for y, shape in sections], mat, bevel)

def mx(points):
    """左右反転"""
    return [(-x, y) for x, y in reversed(points)]

def both(fn, points, *a, **k):
    fn(points, *a, **k)
    fn(mx(points), *a, **k)

# ---- 描き出し ----

def _wire(kind, ao):
    for name, m in _mats.items():
        t = m.node_tree
        t.nodes.clear()
        out = t.nodes.new("ShaderNodeOutputMaterial")
        em = t.nodes.new("ShaderNodeEmission")
        t.links.new(em.outputs[0], out.inputs[0])
        if kind == "id":
            v = (NAMES.index(name) + 1) * 8 / 255
            em.inputs[0].default_value = (v, v, v, 1)
        elif kind == "normal":
            g = t.nodes.new("ShaderNodeNewGeometry")
            mul = t.nodes.new("ShaderNodeVectorMath")
            mul.operation = 'MULTIPLY_ADD'
            mul.inputs[1].default_value = (.5, .5, .5)
            mul.inputs[2].default_value = (.5, .5, .5)
            t.links.new(g.outputs["Normal"], mul.inputs[0])
            t.links.new(mul.outputs[0], em.inputs[0])
        else:
            a = t.nodes.new("ShaderNodeAmbientOcclusion")
            a.samples = 8
            a.inputs["Distance"].default_value = ao
            t.links.new(a.outputs["AO"], em.inputs["Strength"])

def render(path, w, h, scale=4, ao=6.0, zoom=1.0):
    sc = bpy.context.scene
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = max(w, h) / zoom  # zoom < 1 で同じモデルの縮小版を描く
    cam.data.clip_end = 1000
    cam.location = (0, 0, 300)
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.use_denoising = False
    sc.cycles.pixel_filter_type = 'BOX'
    sc.render.resolution_x, sc.render.resolution_y = w * scale, h * scale
    sc.render.film_transparent = True
    sc.view_settings.view_transform = 'Raw'
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA'
    for kind, samples, width in (("id", 1, 0.01), ("normal", 1, 0.01), ("ao", 12, 1.0)):
        _wire(kind, ao)
        sc.cycles.samples = samples
        sc.cycles.filter_width = width
        sc.render.filepath = f"{path}_{kind}.png"
        bpy.ops.render.render(write_still=True)
