"""Rendert eine Icon-Vorlage des CarSport fuer Second Skin.
Ausgabe icon.bin: 'SSIC' + u16 Version, u16 Groesse, dann raw-deflate von
  O (RGBA8, alles ausser Lack, vormultipliert), S (RGB, u16, Lack-Schattierung *4096, vormultipliert),
  UV (u16 u, u16 t), Hintergrund RGB8."""
import math, os, sys, struct, tempfile, zlib
import numpy as np
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import tmnf2tm2020 as T
import project as PR

MODELS = os.environ.get("SECONDSKIN_MODELS", os.path.join(os.path.dirname(os.path.abspath(__file__)), "models"))
FBX = os.path.join(MODELS, "st_src/source/Stadium.fbx")
TEX = os.path.join(MODELS, "st_src/textures/")
OUT = sys.argv[1]
SIZE = 512
BG = (0, 0, 0)

T.reset_scene()
sc = bpy.context.scene
objs = T.import_mesh(FBX)
by = {
    "Skin": T.collect(objs, r"StadiumCarSkin", "Skin", remove=False),
    "Details": T.collect(objs, r"StadiumCarDetails", "Details", remove=False),
    "Wheels": T.collect(objs, r"StadiumCarPilot", "Wheels", remove=False),
    "Glass": T.collect(objs, r"StadiumCarGlass", "Glass", remove=False),
}
for o in objs:
    bpy.data.objects.remove(o, do_unlink=True)


def pbr(name, tex=None, color=(1, 1, 1), rough=0.4, metal=0.0, alpha=1.0):
    m = bpy.data.materials.new(name)
    nt = m.node_tree; nt.nodes.clear()
    b = nt.nodes.new("ShaderNodeBsdfPrincipled")
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    b.inputs["Base Color"].default_value = (*color, 1)
    if alpha < 1:
        b.inputs["Alpha"].default_value = alpha
    o = nt.nodes.new("ShaderNodeOutputMaterial")
    if tex:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(TEX + tex)
        nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    nt.links.new(b.outputs["BSDF"], o.inputs["Surface"])
    return m


def holdout(name="Hold"):
    m = bpy.data.materials.new(name); nt = m.node_tree; nt.nodes.clear()
    h = nt.nodes.new("ShaderNodeHoldout"); o = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(h.outputs["Holdout"], o.inputs["Surface"])
    return m


def setmat(o, m):
    o.data.materials.clear(); o.data.materials.append(m)


lit = {
    "Skin": pbr("SkinWhite", color=(0.8, 0.8, 0.8), rough=0.35),
    "Details": pbr("Details", "StadiumCarDetails.png", rough=0.5),
    "Wheels": pbr("Wheels", "StadiumCarPilot.png", rough=0.6),
    "Glass": pbr("Glass", color=(0.02, 0.02, 0.025), rough=0.05),
}
for k, m in lit.items():
    setmat(by[k], m)

# Licht + Kamera
world = bpy.data.worlds.new("W"); sc.world = world
bg = world.node_tree.nodes.get("Background")
bg.inputs["Color"].default_value = (0.6, 0.62, 0.68, 1); bg.inputs["Strength"].default_value = 0.7
for rot, en in (((50, 0, 40), 3.2), ((60, 0, 200), 1.0)):
    s = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); s.data.energy = en
    s.rotation_euler = tuple(math.radians(r) for r in rot); sc.collection.objects.link(s)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 47
center = Vector((0.0, -0.3, 0.5))
d = Vector((1.05, -1.25, 0.62)).normalized()
cam.location = center + d * 6.6
cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
sc.render.resolution_x = sc.render.resolution_y = SIZE
sc.render.resolution_percentage = 100
sc.render.film_transparent = True
sc.view_settings.view_transform = "Standard"
sc.render.image_settings.file_format = "OPEN_EXR"; sc.render.image_settings.color_depth = "32"
tmp = tempfile.mkdtemp()


def render(name, samples, filt=1.5, bounces=6):
    sc.cycles.samples = samples
    sc.cycles.filter_width = filt
    sc.cycles.max_bounces = bounces
    try:
        sc.cycles.use_denoising = False
    except Exception:
        pass
    p = os.path.join(tmp, name + ".exr"); sc.render.filepath = p
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(p)
    a = np.empty(SIZE * SIZE * 4, np.float32); img.pixels.foreach_get(a)
    bpy.data.images.remove(img)
    return a.reshape(SIZE, SIZE, 4)[::-1].copy()  # Zeile 0 = oben


hold = holdout()
# Pass O: alles ausser Lack
setmat(by["Skin"], hold)
O = render("O", 96)
# Pass S: nur Lack (weiss), Rest ausgestanzt
setmat(by["Skin"], lit["Skin"])
for k in ("Details", "Wheels", "Glass"):
    setmat(by[k], hold)
S = render("S", 96)
# Pass UV: Lack-UVs ohne Kantenglaettung
setmat(by["Skin"], PR.uv_material())
UVp = render("UV", 1, filt=0.01, bounces=0)

# Vorschau der Vorlage mit grauem Lack
def to_srgb(x):
    x = np.clip(x, 0, None)
    return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(x, 1 / 2.4) - 0.055)
bgc = np.array(BG, np.float32) / 255.0
bg_lin = np.where(bgc <= 0.04045, bgc / 12.92, ((bgc + 0.055) / 1.055) ** 2.4)
prev = O[..., :3] + S[..., :3] * np.array([0.9, 0.3, 0.2]) + bg_lin * (1 - np.clip(O[..., 3] + S[..., 3], 0, 1))[..., None]
from PIL import Image
Image.fromarray((np.clip(to_srgb(prev), 0, 1) * 255 + 0.5).astype(np.uint8)).save(OUT + ".preview.png")

# speichern: O in sRGB-vormultipliert? -> linear halten, Exe rechnet linear
mask = UVp[..., 3] > 0.5
u = np.where(mask, np.mod(UVp[..., 0], 1.0), 0); t = np.where(mask, np.mod(1 - np.mod(UVp[..., 1], 1.0), 1.0), 0)
from scipy import ndimage
if mask.any():
    _, (iy, ix) = ndimage.distance_transform_edt(~mask, return_indices=True)
    u, t = u[iy, ix], t[iy, ix]
o8 = (np.clip(O, 0, 1) * 65535 + 0.5).astype("<u2")      # linear, vormultipliert, 16 bit
s16 = (np.clip(S[..., :4], 0, 15.99) * 4096 + 0.5).astype("<u2")
uv16 = np.stack([np.minimum(np.floor(u * 65536), 65535), np.minimum(np.floor(t * 65536), 65535)], -1).astype("<u2")
payload = o8.tobytes() + s16.tobytes() + uv16.tobytes() + bytes(BG)
co = zlib.compressobj(9, zlib.DEFLATED, -15)
data = co.compress(payload) + co.flush()
with open(OUT, "wb") as f:
    f.write(b"SSIC" + struct.pack("<HH", 1, SIZE)); f.write(data)
print("icon.bin", len(data))
