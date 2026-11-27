"""Rendert je Skin: Original auf CarSport | Ergebnis auf StadiumCar (oder umgekehrt)."""
import io, math, os, sys, zipfile
import numpy as np
from PIL import Image
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import tmnf2tm2020 as T

MODELS = os.environ.get("SECONDSKIN_MODELS", os.path.join(os.path.dirname(os.path.abspath(__file__)), "models"))
ST = os.path.join(MODELS, "st_src/source/Stadium.fbx")
STX = os.path.join(MODELS, "st_src/textures/")
CS = os.path.join(MODELS, "cs_src/nadeo/StadiumCAR2020_OffsetFix.fbx")
CSX = os.path.join(MODELS, "cs_src/nadeo/")
out = sys.argv[1]
pairs = [p.split("|") for p in sys.argv[2:]]  # cs_skin_png|st_diffuse_png|label
tmp = out + "_tmp"; os.makedirs(tmp, exist_ok=True)


def mat(name, path, rough=0.45):
    m = bpy.data.materials.new(name); nt = m.node_tree; nt.nodes.clear()
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(path)
    b = nt.nodes.new("ShaderNodeBsdfPrincipled"); b.inputs["Roughness"].default_value = rough
    o = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); nt.links.new(b.outputs["BSDF"], o.inputs["Surface"])
    return m


T.reset_scene(); sc = bpy.context.scene
st = T.import_mesh(ST)
st_skin = T.collect(st, r"StadiumCarSkin", "ST_SKIN", remove=False)
st_det = T.collect(st, r"StadiumCarDetails", "ST_DET", remove=False)
st_pil = T.collect(st, r"StadiumCarPilot", "ST_PIL", remove=False)
st_gl = T.collect(st, r"StadiumCarGlass", "ST_GL", remove=False)
for o in st: bpy.data.objects.remove(o, do_unlink=True)
st_det.data.materials.append(mat("std", STX + "StadiumCarDetails.png"))
st_pil.data.materials.append(mat("stp", STX + "StadiumCarPilot.png"))
st_gl.data.materials.append(mat("stg", STX + "StadiumCarDetails.png"))
cs = T.import_mesh(CS)
by = {o.name.split("_")[0]: o for o in cs}
by["Details"].data.materials.clear(); by["Details"].data.materials.append(mat("csd", CSX + "Details_B.dds"))
by["Wheels"].data.materials.clear(); by["Wheels"].data.materials.append(mat("csw", CSX + "Wheels_B.dds", 0.8))
by["Glass"].data.materials.clear(); by["Glass"].data.materials.append(mat("csg", CSX + "Glass_T.png", 0.05))
cs_objs = list(by.values()); st_objs = [st_skin, st_det, st_pil, st_gl]

sc.cycles.samples = 24
sc.render.resolution_x, sc.render.resolution_y = 560, 360
w = bpy.data.worlds.new("W"); sc.world = w
bg = w.node_tree.nodes["Background"]; bg.inputs["Color"].default_value = (0.62, 0.65, 0.7, 1); bg.inputs["Strength"].default_value = 0.9
sun = bpy.data.objects.new("S", bpy.data.lights.new("S", "SUN")); sun.data.energy = 2.6
sun.rotation_euler = (math.radians(45), 0, math.radians(35)); sc.collection.objects.link(sun)
cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 45
c = Vector((0, -0.25, 0.45))
dirs = [(1.0, -1.3, 0.75), (-1.1, 1.0, 0.55)]
rows = []
for cs_png, st_png, label in pairs:
    by["Skin"].data.materials.clear(); by["Skin"].data.materials.append(mat("cs" + label, cs_png, 0.35))
    st_skin.data.materials.clear(); st_skin.data.materials.append(mat("st" + label, st_png, 0.4))
    tiles = []
    for car, objs, others in (("cs", cs_objs, st_objs), ("st", st_objs, cs_objs)):
        for o in objs: o.hide_render = False
        for o in others: o.hide_render = True
        for i, d in enumerate(dirs):
            cam.location = c + Vector(d).normalized() * 7.2
            cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
            sc.render.filepath = f"{tmp}/{label}_{car}_{i}.png"; bpy.ops.render.render(write_still=True)
            tiles.append(Image.open(sc.render.filepath).convert("RGB"))
    row = Image.new("RGB", (560 * 4, 360))
    for i, t in enumerate(tiles): row.paste(t, (i * 560, 0))
    rows.append(row)
sheet = Image.new("RGB", (560 * 4, 360 * len(rows)))
for i, r in enumerate(rows): sheet.paste(r, (0, i * 360))
sheet = sheet.resize((sheet.width // 2, sheet.height // 2), Image.LANCZOS)
sheet.save(out); print("ok", out)
