"""描き出し（ID・法線・AO）を、縮小 → 共通パレットの色 → 輪郭線の順でドット絵にする"""
import os
import sys
import numpy as np
from PIL import Image, ImageFilter
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from palette import MATERIALS, NAMES
from models_meta import META

S = 4
LIGHT = np.array([-0.50, 0.62, 0.60])
# 回転するもの（敵・砲）は、どの向きでも破綻しないよう左右対称の光にする
LIGHT_TURNING = np.array([0.0, 0.75, 0.66])

def load(p):
    return np.asarray(Image.open(p).convert("RGBA")).astype(np.float32)

def blocks(a, h, w):
    return a.reshape(h, S, w, S, *a.shape[2:]).swapaxes(1, 2).reshape(h, w, S * S, *a.shape[2:])

def thin(solid):
    """横幅か縦幅が2ドット以下の部分"""
    def run(m):
        wide = np.zeros_like(m)
        core = m[:, :-2] & m[:, 1:-1] & m[:, 2:]
        for k in range(3):
            wide[:, k:m.shape[1] - 2 + k] |= core
        return m & ~wide
    return run(solid) | run(solid.T).T

GLOW_PAD = 12

def bloom(rgb, mask, path):
    """発光ドットのにじみを焼き込む（加算で重ねる。四辺に GLOW_PAD ドットの余白を足す）"""
    base = np.pad(rgb * mask[..., None], ((GLOW_PAD, GLOW_PAD), (GLOW_PAD, GLOW_PAD), (0, 0))).astype(np.uint8)
    im = Image.fromarray(base)
    acc = np.zeros(base.shape, float)
    for radius, gain in ((1.5, 0.9), (3.5, 1.1), (6.5, 1.0)):
        acc += np.asarray(im.filter(ImageFilter.GaussianBlur(radius))).astype(float) * gain
    acc = np.clip(acc, 0, 255)
    peak = acc.max(-1, keepdims=True)
    # 色はそのまま、強さをアルファに持たせる
    color = np.where(peak > 0, acc / np.maximum(peak, 1) * 255, 0)
    Image.fromarray(np.dstack([color, peak * 0.8]).astype(np.uint8)).save(path)

def convert(raw, name, out, strength):
    idi, nrm, ao = (load(f"{raw}/{name}_{k}.png") for k in ("id", "normal", "ao"))
    H, W = idi.shape[0] // S, idi.shape[1] // S
    ids = np.where(idi[..., 3] > 127, np.rint(idi[..., 0] / 8), 0).astype(int)
    b = blocks(ids, H, W)
    # 多数決で1ドットの材質を決める（発光は小さくても残す）
    count = np.stack([(b == k).sum(-1) for k in range(len(NAMES) + 1)], -1).astype(float)
    for k, n in enumerate(NAMES):
        if MATERIALS[n][1]:
            count[..., k + 1] *= 1.6
    solid = (b > 0).mean(-1) >= 0.5
    count[..., 0] = 0
    mid = np.where(solid, count.argmax(-1), 0)
    same = (b == mid[..., None])[..., None]
    n = (blocks(nrm[..., :3], H, W) / 255 * 2 - 1) * same
    n = n.sum(2)
    n /= np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-5)
    a = (blocks(ao[..., 0], H, W) / 255 * same[..., 0]).sum(-1) / np.maximum(same[..., 0].sum(-1), 1)

    up = np.array([0, 0, 1.0])
    L = (LIGHT if strength >= 0.8 else LIGHT_TURNING) * strength + up * (1 - strength)
    L /= np.linalg.norm(L)
    lam = np.clip((n * L).sum(-1), 0, 1)
    flat = L[2]  # 真上を向いた面の明るさを中間色に合わせる
    v = 0.53 + (lam - flat) * 1.25
    v *= 0.45 + 0.55 * np.clip(a * 1.15, 0, 1)
    level = np.clip(np.floor(v * 5), 0, 4).astype(int)
    if strength == 0:  # 弾: 中心ほど明るく
        level = np.clip(np.floor(np.clip(n[..., 2], 0, 1) ** 1.5 * 5), 1, 4).astype(int)

    ramps = np.array([MATERIALS[k][0] for k in NAMES])
    rgb = ramps[np.maximum(mid - 1, 0), level]
    glow = np.array([False] + [MATERIALS[k][1] for k in NAMES])[mid]

    # 輪郭線: 外側に接するドットを、その材質の最も暗い色にする
    pad = np.pad(solid, 1)
    edge = solid & ~(pad[:-2, 1:-1] & pad[2:, 1:-1] & pad[1:-1, :-2] & pad[1:-1, 2:])
    edge &= ~thin(solid)
    if strength > 0:
        rgb = np.where((edge & ~glow)[..., None], ramps[np.maximum(mid - 1, 0), 0], rgb)
    alpha = np.where(solid, 255, 0)
    os.makedirs(out, exist_ok=True)
    save = lambda c, al, suf: Image.fromarray(np.dstack([c, al]).astype(np.uint8)).save(f"{out}/{name}{suf}.png")
    save(rgb, alpha, "")
    nn = np.where(solid[..., None], n, up)
    save(np.rint((nn * 0.5 + 0.5) * 255), np.full((H, W), 255), "_n")
    if (glow & solid).any():
        bloom(rgb, glow & solid, f"{out}/{name}_g.png")

if __name__ == "__main__":
    raw, out = sys.argv[1:3]
    for n in sys.argv[3:] or list(META):
        convert(raw, n, out, META[n])
        print("PIXELIZED", n)
