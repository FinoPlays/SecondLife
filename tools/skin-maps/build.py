"""Baut die Zuordnung StadiumCar -> CarSport (Projektion) und optional eine Vorschau mit einem echten Skin."""
import argparse, os, struct, sys, zlib, zipfile, io
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import tmnf2tm2020 as T
import project as PR
import bpy

ap = argparse.ArgumentParser()
ap.add_argument("--src-mesh", required=True); ap.add_argument("--dst-mesh", required=True)
ap.add_argument("--src-filter", default=""); ap.add_argument("--dst-filter", default="")
ap.add_argument("--src-bbox"); ap.add_argument("--dst-bbox")
ap.add_argument("--align", default="bbox")
ap.add_argument("--size", type=int, default=2048)
ap.add_argument("--px-size", type=float, default=0.002)
ap.add_argument("--sharpness", type=float, default=4.0)
ap.add_argument("--lut"); ap.add_argument("--test", action="store_true")
ap.add_argument("--skin", action="append", default=[]); ap.add_argument("--outdir", default="out")
ap.add_argument("--preview", action="store_true")
ap.add_argument("--fenders", default="", help="LF=regex;RF=regex;LR=regex;RR=regex")
a = ap.parse_args()
os.makedirs(a.outdir, exist_ok=True)

T.reset_scene()
imported = T.import_mesh(a.src_mesh)
fenders = {}
if a.fenders:
    for spec in a.fenders.split(";"):
        key, rx = spec.split("=", 1)
        side = 1 if key[0] == "L" else -1
        fenders[(side, key[1] == "F")] = T.collect(imported, rx, "FEN_" + key, remove=False)
src = T.collect(imported, a.src_filter, "SRC")
dst = T.collect(T.import_mesh(a.dst_mesh), a.dst_filter, "DST")
r = PR.correspondence(src, dst, a)
if fenders:
    PR.wheels(r, r["pos"], fenders)
    for f in fenders.values():
        f.hide_render = True
mask, size = r["mask"], a.size

def full(arr):
    from scipy import ndimage
    out = np.zeros((size, size) + arr.shape[1:], arr.dtype)
    out[mask] = arr
    _, (iy, ix) = ndimage.distance_transform_edt(~mask, return_indices=True)
    return out[iy, ix]

UV1, UV2, Wf = full(r["uv1"]), full(r["uv2"]), full(r["w"])

if a.lut:
    planes = []
    for uv in (UV1, UV2):
        u = np.mod(uv[..., 0], 1.0); t = np.mod(1.0 - np.mod(uv[..., 1], 1.0), 1.0)
        for p in (u, t):
            q = np.minimum(np.floor(p * 65536.0), 65535).astype(np.int64)
            planes.append((np.diff(q, axis=1, prepend=0) % 65536).astype("<u2").tobytes())
    wq = np.clip(np.round(Wf * 255), 0, 255).astype(np.int64)
    planes.append((np.diff(wq, axis=1, prepend=0) % 256).astype("u1").tobytes())
    co = zlib.compressobj(9, zlib.DEFLATED, -15)
    payload = co.compress(b"".join(planes)) + co.flush()
    with open(a.lut, "wb") as f:
        f.write(b"SSLT" + struct.pack("<HHHH", 2, size, 1 if a.test else 0, 0)); f.write(payload)
    print(f"Zuordnung: {a.lut} ({len(payload)/1e6:.1f} MB)")

for skin in a.skin:
    name = os.path.splitext(os.path.basename(skin))[0]
    dif, icon, _ = T.read_tmnf_skin(skin, r"^diffuse\.(dds|tga|png)$")
    src_img = np.asarray(dif, np.float32) / 255.0
    c1 = T.sample_bilinear(src_img, UV1.reshape(-1, 2)); c2 = T.sample_bilinear(src_img, UV2.reshape(-1, 2))
    w = Wf.reshape(-1, 1)
    col = (c1 * w + c2 * (1 - w)).reshape(size, size, 4)
    col[..., 3] = 1.0
    Image.fromarray((np.clip(col[..., :3], 0, 1) * 255 + 0.5).astype(np.uint8)).save(f"{a.outdir}/{name}_Skin_B.png")
    if a.preview:
        sc = bpy.context.scene
        sc.cycles.max_bounces = 8; sc.cycles.filter_width = 1.5; sc.render.film_transparent = False
        sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_depth = "8"
        src_rgb = src_img.copy(); src_rgb[..., 3] = 1.0
        T.render_preview(src, src_rgb, dst, col, f"{a.outdir}/{name}_preview.png",
                         (np.zeros(3), np.zeros(3), np.ones(3)), False)
        print("Vorschau:", f"{a.outdir}/{name}_preview.png")
