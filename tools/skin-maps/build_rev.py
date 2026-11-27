"""Zuordnung TM2020 CarSport -> StadiumCar (TMNF/TM2) per Projektion.
Karosserie+Helm <- 6 UV-Ansichten der CarSport-Karosserie, Kotfluegel <- Seitenansicht der passenden Radkappe."""
import argparse, io, os, struct, sys, zipfile, zlib
import numpy as np
from PIL import Image
import bpy, bmesh
from mathutils import Matrix, Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import tmnf2tm2020 as T
import project as PR

ap = argparse.ArgumentParser()
ap.add_argument("--size", type=int, default=2048)
ap.add_argument("--lut"); ap.add_argument("--outdir", default="out_rev")
ap.add_argument("--skin", action="append", default=[], help="TM2020-Skin-Zip fuer Vorschau")
ap.add_argument("--sharpness", type=float, default=4.0)
a = ap.parse_args()
os.makedirs(a.outdir, exist_ok=True)
MODELS = os.environ.get("SECONDSKIN_MODELS", os.path.join(os.path.dirname(os.path.abspath(__file__)), "models"))
ST = os.path.join(MODELS, "st_src/source/Stadium.fbx")
CS = os.path.join(MODELS, "cs_src/nadeo/StadiumCAR2020_OffsetFix.fbx")
ST_BODY = np.array([-0.823, -2.134, 0.162, 0.823, 1.768, 1.052])
CS_BODY = np.array([-0.872, -2.151, 0.141, 0.872, 1.618, 0.864])

T.reset_scene()
st = T.import_mesh(ST)
parts = {
    "body": T.collect(st, r"^Unassigned_0_ 4/", "D_body", remove=False),
    "helmet": T.collect(st, r"^1PilHead/", "D_helmet", remove=False),
    "LF": T.collect(st, r"^Unassigned_0/", "D_LF", remove=False),
    "RF": T.collect(st, r"^Unassigned_0_ 1/", "D_RF", remove=False),
    "LR": T.collect(st, r"^Unassigned_0_ 2/", "D_LR", remove=False),
    "RR": T.collect(st, r"^Unassigned_0_ 3/", "D_RR", remove=False),
}
for o in st:
    o.hide_render = True

# --- Zielgeometrie je Teil backen
S = a.size
pos = np.zeros((S, S, 3)); nrm = np.zeros((S, S, 3)); mask = np.zeros((S, S), bool); part = np.full((S, S), "", object)
for name, o in parts.items():
    p, n, m = T.bake_geometry(o, S)
    ov = (mask & m).sum()
    pos[m] = p[m]; nrm[m] = n[m]; mask |= m; part[m] = name
    print(f"  Teil {name}: {m.sum()} Texel (ueberlappt {ov})")
    o.hide_render = True

# --- Quelle: CarSport-Karosserie und 4 Radkappen
cs = T.import_mesh(CS)
skin = T.collect(cs, r"/Skin$", "S_skin", remove=True)


def split(obj, keep, name):
    me = obj.data.copy()
    bm = bmesh.new(); bm.from_mesh(me)
    kill = [f for f in bm.faces if not keep(np.mean([v.co[:] for v in f.verts], axis=0))]
    bmesh.ops.delete(bm, geom=kill, context="FACES"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    return o


ymid = -0.27
src_body = split(skin, lambda c: abs(c[0]) < 0.9, "S_body")
covers = {
    "LF": split(skin, lambda c: c[0] > 0.9 and c[1] < ymid, "S_LF"),
    "RF": split(skin, lambda c: c[0] < -0.9 and c[1] < ymid, "S_RF"),
    "LR": split(skin, lambda c: c[0] > 0.9 and c[1] >= ymid, "S_LR"),
    "RR": split(skin, lambda c: c[0] < -0.9 and c[1] >= ymid, "S_RR"),
}
skin.hide_render = True

# CarSport-Karosserie in den StadiumCar-Raum legen (Karosserie-Box auf Karosserie-Box)
cs_c, cs_e = (CS_BODY[:3] + CS_BODY[3:]) / 2, CS_BODY[3:] - CS_BODY[:3]
st_c, st_e = (ST_BODY[:3] + ST_BODY[3:]) / 2, ST_BODY[3:] - ST_BODY[:3]
scale = st_e / cs_e
src_body.data.transform(Matrix.Translation(Vector(-cs_c)))
src_body.data.transform(Matrix.Diagonal(Vector(list(scale) + [1.0])))
src_body.data.transform(Matrix.Translation(Vector(st_c)))
print("  Skalierung CarSport->StadiumCar:", np.round(scale, 3).tolist())

# --- Karosserie + Helm per Projektion
sel = mask & np.isin(part, ["body", "helmet"])
P = pos[sel]; N = nrm[sel] / (np.linalg.norm(nrm[sel], axis=1, keepdims=True) + 1e-12)
V = np.array([v.co[:] for v in src_body.data.vertices])
lo = np.minimum(P.min(0), V.min(0)); hi = np.maximum(P.max(0), V.max(0))
views = PR.render_views(src_body, lo, hi, px_size=0.002)
D = np.array(PR.DIRS, float)
Wt = np.clip(N @ D.T, 0, None) ** a.sharpness
Wt[Wt.sum(1) == 0, 4] = 1.0
order = np.argsort(-Wt, axis=1); i1, i2 = order[:, 0], order[:, 1]
w1 = Wt[np.arange(len(Wt)), i1]; w2 = Wt[np.arange(len(Wt)), i2]
w = w1 / np.maximum(w1 + w2, 1e-12)
uv1 = np.zeros((len(P), 2)); uv2 = np.zeros((len(P), 2))
for k, v in enumerate(views):
    s1 = i1 == k; s2 = i2 == k
    if s1.any(): uv1[s1] = PR.lookup(v, P[s1])
    if s2.any(): uv2[s2] = PR.lookup(v, P[s2])
UV1 = np.zeros((S, S, 2)); UV2 = np.zeros((S, S, 2)); WF = np.ones((S, S))
UV1[sel] = uv1; UV2[sel] = uv2; WF[sel] = w

# --- Kotfluegel <- Radkappen (Aussenseite), Box auf Box in (y, z)
for key, cov in covers.items():
    fsel = mask & (part == key)
    if not fsel.any():
        continue
    side = 1.0 if key[0] == "L" else -1.0
    C = np.array([v.co[:] for v in cov.data.vertices]); clo, chi = C.min(0), C.max(0)
    view = PR.render_side(cov, side, clo, chi)
    Q = pos[fsel]; qlo, qhi = Q.min(0), Q.max(0)
    t = (Q - qlo) / np.maximum(qhi - qlo, 1e-6)
    q = clo + t * (chi - clo); q[:, 0] = (clo[0] + chi[0]) / 2
    uv = PR.lookup(view, q)
    UV1[fsel] = uv; UV2[fsel] = uv; WF[fsel] = 1.0
    print(f"  Kotfluegel {key}: {fsel.sum()} Texel <- Radkappe")

# --- auffuellen und schreiben
from scipy import ndimage
_, (iy, ix) = ndimage.distance_transform_edt(~mask, return_indices=True)
UV1, UV2, WF = UV1[iy, ix], UV2[iy, ix], WF[iy, ix]
if a.lut:
    planes = []
    for uv in (UV1, UV2):
        u = np.mod(uv[..., 0], 1.0); t = np.mod(1.0 - np.mod(uv[..., 1], 1.0), 1.0)
        for p in (u, t):
            q = np.minimum(np.floor(p * 65536.0), 65535).astype(np.int64)
            planes.append((np.diff(q, axis=1, prepend=0) % 65536).astype("<u2").tobytes())
    wq = np.clip(np.round(WF * 255), 0, 255).astype(np.int64)
    planes.append((np.diff(wq, axis=1, prepend=0) % 256).astype("u1").tobytes())
    co = zlib.compressobj(9, zlib.DEFLATED, -15)
    payload = co.compress(b"".join(planes)) + co.flush()
    with open(a.lut, "wb") as f:
        f.write(b"SSLT" + struct.pack("<HHHH", 2, S, 0, 0)); f.write(payload)
    print(f"Zuordnung: {a.lut} ({len(payload)/1e6:.1f} MB)")

# --- Vorschau: TM2020-Skin auf dem StadiumCar
for zp in a.skin:
    name = os.path.splitext(os.path.basename(zp))[0]
    src = np.asarray(Image.open(io.BytesIO(zipfile.ZipFile(zp).read("Skin_B.dds"))).convert("RGBA"), np.float32) / 255.0
    c1 = T.sample_bilinear(src, UV1.reshape(-1, 2)); c2 = T.sample_bilinear(src, UV2.reshape(-1, 2))
    wv = WF.reshape(-1, 1)
    col = (c1 * wv + c2 * (1 - wv)).reshape(S, S, 4); col[..., 3] = 1.0
    Image.fromarray((np.clip(col[..., :3], 0, 1) * 255 + 0.5).astype(np.uint8)).save(f"{a.outdir}/{name}_Diffuse.png")
    print("Diffuse:", f"{a.outdir}/{name}_Diffuse.png")
