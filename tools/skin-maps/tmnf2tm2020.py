#!/usr/bin/env python3
"""
tmnf2tm2020 - TMNF/TMUF StadiumCar skins -> Trackmania (2020) CarSport skins.

Die beiden Autos haben verschiedene 3D-Modelle und komplett verschiedene
UV-Layouts. Ein Skin laesst sich deshalb nicht 1:1 kopieren. Dieses Tool
uebertraegt die Lackierung ueber die 3D-Oberflaeche:

  1. Fuer jedes Texel der CarSport-Skin-Textur wird per Blender-Bake die
     3D-Position und Normale auf dem neuen Auto bestimmt.
  2. Das alte Auto wird per Bounding-Box auf das neue gelegt.
  3. Fuer jedes Texel wird der naechste passende Punkt (Position + Normale)
     auf dem alten Auto gesucht und dessen Farbe aus der alten Textur gelesen.
  4. Ergebnis wird als Skin_B.dds (BC1) + Skin_R.dds (BC5) + Icon.tga gezippt.

Benoetigt: bpy (pip install bpy), numpy, scipy, pillow, quicktex.

Beispiele:
  python3 tmnf2tm2020.py inspect carsport.fbx
  python3 tmnf2tm2020.py convert --skin MeinTMNFSkin.zip \
      --src-mesh StadiumCar.obj --dst-mesh CarSport.fbx \
      --dst-filter "Skin" --out MeinSkin_TM2020.zip --preview vorschau.png
"""
import argparse
import io
import math
import os
import re
import sys
import tempfile
import zipfile

import numpy as np
from PIL import Image

import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

# --------------------------------------------------------------------------
# Blender helpers
# --------------------------------------------------------------------------


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 1
    sc.render.bake.margin = 0
    try:
        sc.view_settings.view_transform = "Standard"
    except Exception:
        pass
    return sc


def import_mesh(path, up="auto"):
    """Import a mesh file, return the list of new mesh objects."""
    before = set(bpy.data.objects)
    ext = os.path.splitext(path)[1].lower()
    if ext == ".obj":
        kw = {}
        if up.upper() == "Z":
            kw = dict(forward_axis="Y", up_axis="Z")
        bpy.ops.wm.obj_import(filepath=path, **kw)
    elif ext == ".fbx":
        try:
            bpy.ops.import_scene.fbx(filepath=path)
        except Exception:
            bpy.ops.wm.fbx_import(filepath=path)
    elif ext in (".glb", ".gltf"):
        bpy.ops.import_scene.gltf(filepath=path)
    elif ext == ".blend":
        with bpy.data.libraries.load(path, link=False) as (src, dst):
            dst.objects = src.objects
        for o in dst.objects:
            if o is not None:
                bpy.context.scene.collection.objects.link(o)
    else:
        raise SystemExit(f"Unbekanntes Mesh-Format: {ext}")
    new = [o for o in bpy.data.objects if o not in before]
    return [o for o in new if o.type == "MESH"]


def slot_names(o):
    return [(s.material.name if s.material else "") for s in o.material_slots] or [""]


def collect(objs, pattern, name, remove=True):
    """Copy all faces whose 'object/material' matches the regex into one object."""
    rx = re.compile(pattern, re.I) if pattern else None
    parts = []
    for o in objs:
        names = slot_names(o)
        me = o.data.copy()
        # keep only the first (render) UV layer, named consistently
        if len(me.uv_layers) == 0:
            continue
        keep = me.uv_layers.active_render if hasattr(me.uv_layers, "active_render") else me.uv_layers[0]
        keep = keep or me.uv_layers[0]
        for l in [l for l in me.uv_layers if l.name != keep.name]:
            me.uv_layers.remove(l)
        me.uv_layers[0].name = "UVMap"
        if rx:
            bm = bmesh.new()
            bm.from_mesh(me)
            kill = [f for f in bm.faces
                    if not rx.search(f"{o.name}/{names[min(f.material_index, len(names) - 1)]}")]
            bmesh.ops.delete(bm, geom=kill, context="FACES")
            bm.to_mesh(me)
            bm.free()
        if len(me.polygons) == 0:
            continue
        no = bpy.data.objects.new(o.name + "_part", me)
        no.matrix_world = o.matrix_world.copy()
        bpy.context.scene.collection.objects.link(no)
        parts.append(no)
    if not parts:
        listing = "\n".join(f"  {o.name}/{n}" for o in objs for n in slot_names(o))
        raise SystemExit(f"Filter '{pattern}' passt auf keine Flaeche. Vorhanden:\n{listing}")
    # bake transforms into the mesh data
    for p in parts:
        p.data.transform(p.matrix_world)
        p.matrix_world = Matrix.Identity(4)
    with bpy.context.temp_override(active_object=parts[0], object=parts[0],
                                   selected_objects=parts, selected_editable_objects=parts):
        if len(parts) > 1:
            bpy.ops.object.join()
    obj = parts[0]
    obj.name = name
    obj.data.materials.clear()
    if remove:
        for o in objs:
            bpy.data.objects.remove(o, do_unlink=True)
    return obj


def new_float_image(name, size):
    img = bpy.data.images.new(name, size, size, alpha=True, float_buffer=True)
    img.colorspace_settings.name = "Non-Color"
    img.generated_color = (0.0, 0.0, 0.0, 0.0)
    return img


def bake_geometry(obj, size):
    """Bake world-space position + normal of obj into its UV space.
    Returns pos (H,W,3), nrm (H,W,3), mask (H,W) - top-down row order."""
    sc = bpy.context.scene
    mat = bpy.data.materials.new("GeoBake")
    try:
        mat.use_nodes = True
    except Exception:
        pass
    nt = mat.node_tree
    nt.nodes.clear()
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    emi = nt.nodes.new("ShaderNodeEmission")
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    tex = nt.nodes.new("ShaderNodeTexImage")
    nt.links.new(emi.outputs["Emission"], out.inputs["Surface"])
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    for o in bpy.data.objects:
        o.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    results = []
    for socket in ("Position", "Normal", None):
        img = new_float_image(f"bake_{socket}", size)
        tex.image = img
        nt.nodes.active = tex
        for l in list(emi.inputs["Color"].links):
            nt.links.remove(l)
        if socket:
            nt.links.new(geo.outputs[socket], emi.inputs["Color"])
        else:
            emi.inputs["Color"].default_value = (1, 1, 1, 1)  # coverage
        bpy.ops.object.bake(type="EMIT", margin=0, use_clear=True)
        a = np.empty(size * size * 4, np.float32)
        img.pixels.foreach_get(a)
        results.append(a.reshape(size, size, 4)[::-1].copy())
    pos, nrm, cov = results
    mask = cov[..., 0] > 0.5
    return pos[..., :3], nrm[..., :3], mask


def mesh_triangles(obj):
    me = obj.data
    me.calc_loop_triangles()
    n = len(me.loop_triangles)
    loops = np.empty(n * 3, np.int32)
    verts = np.empty(n * 3, np.int32)
    me.loop_triangles.foreach_get("loops", loops)
    me.loop_triangles.foreach_get("vertices", verts)
    co = np.empty(len(me.vertices) * 3, np.float32)
    me.vertices.foreach_get("co", co)
    uv = np.empty(len(me.loops) * 2, np.float32)
    me.uv_layers[0].data.foreach_get("uv", uv)
    P = co.reshape(-1, 3)[verts].reshape(n, 3, 3)
    T = uv.reshape(-1, 2)[loops].reshape(n, 3, 2)
    return P.astype(np.float64), T.astype(np.float64)


def bbox(points):
    lo, hi = points.min(0), points.max(0)
    return (lo + hi) / 2, np.maximum(hi - lo, 1e-6)


# --------------------------------------------------------------------------
# Texture helpers
# --------------------------------------------------------------------------


def load_image_any(path_or_bytes):
    im = Image.open(path_or_bytes if isinstance(path_or_bytes, str) else io.BytesIO(path_or_bytes))
    im.load()
    return im.convert("RGBA")


def read_tmnf_skin(zip_path, tex_name):
    """Return (diffuse RGBA image, icon image or None, list of names)."""
    z = zipfile.ZipFile(zip_path)
    names = z.namelist()
    def find(rx):
        for n in names:
            if re.search(rx, os.path.basename(n), re.I):
                return n
        return None
    dn = find(tex_name)
    if not dn:
        raise SystemExit(f"Keine Textur '{tex_name}' im Zip. Inhalt: {names}")
    diffuse = load_image_any(z.read(dn))
    icon_n = find(r"^icon\.(dds|tga|png|jpg)$")
    icon = load_image_any(z.read(icon_n)) if icon_n else None
    return diffuse, icon, names


def sample_bilinear(img, uv, flip_v=False):
    """img: (H,W,C) float array top-down, uv: (N,2) Blender convention (v up)."""
    H, W = img.shape[:2]
    u = np.mod(uv[:, 0], 1.0)
    v = np.mod(uv[:, 1], 1.0)
    if flip_v:
        v = 1.0 - v
    x = u * W - 0.5
    y = (1.0 - v) * H - 0.5
    x0 = np.floor(x).astype(np.int64)
    y0 = np.floor(y).astype(np.int64)
    fx = (x - x0)[:, None]
    fy = (y - y0)[:, None]
    x0m, x1m = np.mod(x0, W), np.mod(x0 + 1, W)
    y0m, y1m = np.mod(y0, H), np.mod(y0 + 1, H)
    c00 = img[y0m, x0m]; c10 = img[y0m, x1m]
    c01 = img[y1m, x0m]; c11 = img[y1m, x1m]
    return (c00 * (1 - fx) + c10 * fx) * (1 - fy) + (c01 * (1 - fx) + c11 * fx) * fy


def dilate(img, mask):
    from scipy import ndimage
    if mask.all():
        return img
    _, (iy, ix) = ndimage.distance_transform_edt(~mask, return_indices=True)
    return img[iy, ix]


def write_dds(pil_img, path, kind):
    import quicktex.dds as qdds
    from quicktex.s3tc.bc1 import BC1Encoder
    from quicktex.s3tc.bc4 import BC4Encoder
    from quicktex.s3tc.bc5 import BC5Encoder
    if kind == "BC1":
        f = qdds.encode(pil_img.convert("RGBA"), BC1Encoder(8), "DXT1")
    elif kind == "BC5":
        f = qdds.encode(pil_img.convert("RGBA"), BC5Encoder(0, 1), "ATI2")
    elif kind == "BC4":
        f = qdds.encode(pil_img.convert("RGBA"), BC4Encoder(0), "ATI1")
    else:
        raise ValueError(kind)
    f.save(path)


# --------------------------------------------------------------------------
# Transfer
# --------------------------------------------------------------------------


def parse_vec(s):
    return [float(x) for x in s.split(",")] if s else None


def correspondence(src_obj, dst_obj, args, log=print):
    """For every texel of the target UV map: matching UV on the source mesh.
    Returns (src_uv (N,2) for masked texels, mask, spatial distance, diag, align)."""
    ns = argparse.Namespace(**vars(args))
    sink = []
    col_dummy = np.zeros((4, 4, 4), np.uint8)
    res = {}

    def grab(su, mask, spatial, diag, align):
        res.update(su=su, mask=mask, spatial=spatial, diag=diag, align=align)
    transfer(src_obj, col_dummy, dst_obj, ns, log=log, _grab=grab)
    return res


def write_lut(path, su, mask, size, flip_v, test=False):
    """Zuordnungstabelle fuer die Exe: je Texel (u, t) als uint16, t = Bildzeile von oben.
    Delta-kodiert je Zeile, Ebenen getrennt, raw deflate."""
    import struct, zlib
    from scipy import ndimage
    u = np.zeros((size, size), np.float64)
    v = np.zeros((size, size), np.float64)
    u[mask] = su[:, 0]
    v[mask] = su[:, 1]
    _, (iy, ix) = ndimage.distance_transform_edt(~mask, return_indices=True)
    u, v = u[iy, ix], v[iy, ix]
    u = np.mod(u, 1.0)
    v = np.mod(v, 1.0)
    t = v if flip_v else np.mod(1.0 - v, 1.0)
    planes = []
    for a in (u, t):
        q = np.minimum(np.floor(a * 65536.0), 65535).astype(np.int64)
        d = np.diff(q, axis=1, prepend=0) % 65536
        planes.append(d.astype("<u2").tobytes())
    co = zlib.compressobj(9, zlib.DEFLATED, -15)
    payload = co.compress(b"".join(planes)) + co.flush()
    with open(path, "wb") as f:
        f.write(b"SSLT" + struct.pack("<HHHH", 1, size, 1 if test else 0, 0))
        f.write(payload)
    return len(payload)


def transfer(src_obj, src_img, dst_obj, args, log=print, _grab=None):
    size = args.size
    log(f"[1/4] Backe Position/Normale des Zielmodells ({size}x{size}) ...")
    pos_t, nrm_t, mask = bake_geometry(dst_obj, size)
    log(f"      {mask.sum()} von {size*size} Texeln liegen auf dem Modell")

    log("[2/4] Tastet Oberflaeche des alten Modells ab ...")
    P, T = mesh_triangles(src_obj)
    # optional rotation of the source (degrees, XYZ euler)
    if args.src_rot:
        R = np.array(Euler([math.radians(a) for a in parse_vec(args.src_rot)]).to_matrix())
        P = P @ R.T
    e1, e2 = P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]
    cr = np.cross(e1, e2)
    area = np.linalg.norm(cr, axis=1)
    keep = area > 1e-12
    P, T, cr, area = P[keep], T[keep], cr[keep], area[keep]
    fn = cr / area[:, None]
    rng = np.random.default_rng(1)
    M = args.samples
    idx = rng.choice(len(P), M, p=area / area.sum())
    r1, r2 = rng.random(M), rng.random(M)
    s = np.sqrt(r1)
    b = np.stack([1 - s, s * (1 - r2), s * r2], 1)
    sp = np.einsum("mk,mkd->md", b, P[idx])
    su = np.einsum("mk,mkd->md", b, T[idx])
    sn = fn[idx]
    # add triangle corners so small triangles are never missed
    sp = np.concatenate([sp, P.reshape(-1, 3)])
    su = np.concatenate([su, T.reshape(-1, 2)])
    sn = np.concatenate([sn, np.repeat(fn, 3, axis=0)])

    # alignment: source bbox -> target bbox
    ct, et = bbox(pos_t[mask])
    cs, es = bbox(sp)
    # feste Karosserie-Boxen (ohne Raeder/Kotfluegel) statt der Gesamtbox
    def box(s):
        v = np.array(parse_vec(s)); lo, hi = v[:3], v[3:]
        return (lo + hi) / 2, hi - lo
    if getattr(args, "dst_bbox", None):
        ct, et = box(args.dst_bbox)
    if getattr(args, "src_bbox", None):
        cs, es = box(args.src_bbox)
    if args.align == "bbox":
        scale = et / es
    elif args.align == "uniform":
        scale = np.full(3, (et / es).mean())
    else:
        scale = np.ones(3)
        ct = cs
    if args.src_offset:
        ct = ct + np.array(parse_vec(args.src_offset))
    sp = (sp - cs) * scale + ct
    sn = sn / scale
    sn /= np.linalg.norm(sn, axis=1, keepdims=True) + 1e-12
    log(f"      Skalierung alt->neu je Achse: {np.round(scale, 3).tolist()}")

    log("[3/4] Suche fuer jedes Texel den passenden Punkt auf dem alten Auto ...")
    from scipy.spatial import cKDTree
    diag = float(np.linalg.norm(et))
    k = args.normal_weight * diag
    tree = cKDTree(np.hstack([sp, sn * k]))
    qp = pos_t[mask].astype(np.float64)
    qn = nrm_t[mask].astype(np.float64)
    qn /= np.linalg.norm(qn, axis=1, keepdims=True) + 1e-12
    dist, nn = tree.query(np.hstack([qp, qn * k]), workers=-1)
    spatial = np.linalg.norm(qp - sp[nn], axis=1)
    log(f"      Abstand altes->neues Modell: Median {np.median(spatial)/diag*100:.1f}% , "
        f"95% {np.percentile(spatial, 95)/diag*100:.1f}% der Autogroesse")
    if _grab:
        _grab(su[nn], mask, spatial, diag, (cs, ct, scale))
        return None

    src = np.asarray(src_img, dtype=np.float32) / 255.0
    col = sample_bilinear(src, su[nn], flip_v=args.src_flip_v)

    out = np.zeros((size, size, 4), np.float32)
    out[mask] = col
    if args.max_dist and args.fill_color:
        far = spatial > args.max_dist * diag
        fc = np.array([int(args.fill_color[i:i + 2], 16) / 255 for i in (0, 2, 4)] + [1.0])
        sub = out[mask]
        sub[far] = fc
        out[mask] = sub
        log(f"      {far.sum()} Texel ohne Gegenstueck mit #{args.fill_color} gefuellt")
    out = dilate(out, mask)
    return out, mask, (cs, ct, scale)


# --------------------------------------------------------------------------
# Preview rendering
# --------------------------------------------------------------------------


def image_from_array(name, arr):
    h, w = arr.shape[:2]
    img = bpy.data.images.new(name, w, h, alpha=True)
    rgba = np.ones((h, w, 4), np.float32)
    rgba[..., :arr.shape[2]] = arr
    img.pixels.foreach_set(rgba[::-1].ravel())
    img.pack()
    return img


def paint_material(name, img):
    mat = bpy.data.materials.new(name)
    try:
        mat.use_nodes = True
    except Exception:
        pass
    nt = mat.node_tree
    nt.nodes.clear()
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = 0.45
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def render_preview(src_obj, src_img_arr, dst_obj, dst_img_arr, path, align, flip_v):
    sc = bpy.context.scene
    sc.cycles.samples = 24
    try:
        sc.cycles.use_denoising = False
    except Exception:
        pass
    sc.render.resolution_x, sc.render.resolution_y = 520, 340
    sc.render.film_transparent = False
    world = bpy.data.worlds.new("W")
    sc.world = world
    try:
        world.use_nodes = True
    except Exception:
        pass
    bg = world.node_tree.nodes.get("Background") or world.node_tree.nodes.new("ShaderNodeBackground")
    bg.inputs["Color"].default_value = (0.75, 0.77, 0.8, 1)
    bg.inputs["Strength"].default_value = 0.9
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy = 3.0
    sun.rotation_euler = (math.radians(40), math.radians(10), math.radians(30))
    sc.collection.objects.link(sun)

    # place source on top of target (same alignment as the transfer)
    cs, ct, scale = align
    src_obj.data.transform(Matrix.Translation(Vector(-cs)))
    src_obj.data.transform(Matrix.Diagonal(Vector(list(scale) + [1.0])))
    src_obj.data.transform(Matrix.Translation(Vector(ct)))
    if flip_v:
        for d in src_obj.data.uv_layers[0].data:
            d.uv[1] = 1.0 - d.uv[1]

    src_obj.data.materials.clear()
    src_obj.data.materials.append(paint_material("SrcPaint", image_from_array("srcimg", src_img_arr)))
    dst_obj.data.materials.clear()
    dst_obj.data.materials.append(paint_material("DstPaint", image_from_array("dstimg", dst_img_arr)))

    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.lens = 40
    sc.collection.objects.link(cam)
    sc.camera = cam

    pts = np.array([v.co[:] for v in dst_obj.data.vertices])
    c, e = bbox(pts)
    diag = float(np.linalg.norm(e))
    length_axis = int(np.argmax(e[:2]))
    side_axis = 1 - length_axis
    views = []
    for la, sa, z in ((1, -1, 0.55), (-1, 1, 0.55), (0, -1, 0.0), (0.0001, 0, 1)):
        d = np.zeros(3)
        d[length_axis] = la
        d[side_axis] = sa * 1.1
        d[2] = z
        views.append(d / np.linalg.norm(d))

    tmp = tempfile.mkdtemp()
    tiles = []
    for vi, d in enumerate(views):
        row = []
        for obj, label in ((src_obj, "src"), (dst_obj, "dst")):
            src_obj.hide_render = obj is not src_obj
            dst_obj.hide_render = obj is not dst_obj
            loc = Vector(c + d * diag * (1.6 if abs(d[2]) > 0.9 else 1.35))
            cam.location = loc
            cam.rotation_euler = (Vector(c) - loc).to_track_quat("-Z", "Y").to_euler()
            sc.render.filepath = os.path.join(tmp, f"{vi}_{label}.png")
            bpy.ops.render.render(write_still=True)
            row.append(Image.open(sc.render.filepath).convert("RGB"))
        tiles.append(row)
    W, H = tiles[0][0].size
    from PIL import ImageDraw
    sheet = Image.new("RGB", (W * 2, H * len(tiles) + 30), (30, 30, 30))
    dr = ImageDraw.Draw(sheet)
    dr.text((10, 8), "TMNF (Original)", fill=(255, 255, 255))
    dr.text((W + 10, 8), "TM2020 CarSport (konvertiert)", fill=(255, 255, 255))
    for r, row in enumerate(tiles):
        for cidx, t in enumerate(row):
            sheet.paste(t, (cidx * W, 30 + r * H))
    sheet.save(path)
    return sheet


# --------------------------------------------------------------------------
# Commands
# --------------------------------------------------------------------------


def cmd_inspect(args):
    reset_scene()
    objs = import_mesh(args.mesh, args.up)
    for o in objs:
        me = o.data
        pts = np.array([o.matrix_world @ v.co for v in me.vertices]) if len(me.vertices) else np.zeros((1, 3))
        c, e = bbox(pts)
        print(f"{o.name}: {len(me.vertices)} Vertices, {len(me.polygons)} Flaechen, "
              f"UV={[l.name for l in me.uv_layers]}, Materialien={slot_names(o)}, "
              f"Groesse={np.round(e, 3).tolist()}, Mitte={np.round(c, 3).tolist()}")


def cmd_convert(args):
    reset_scene()
    # --- source texture
    icon = None
    if args.skin:
        diffuse, icon, names = read_tmnf_skin(args.skin, args.src_tex_name)
        print(f"TMNF-Skin: {os.path.basename(args.skin)} -> {names}")
    else:
        diffuse = load_image_any(args.src_tex)
    if args.icon:
        icon = load_image_any(args.icon)

    # --- meshes
    src_obj = collect(import_mesh(args.src_mesh, args.src_up), args.src_filter, "SRC")
    dst_obj = collect(import_mesh(args.dst_mesh, args.dst_up), args.dst_filter, "DST")
    src_obj.hide_render = True

    out, mask, align = transfer(src_obj, diffuse, dst_obj, args)

    print("[4/4] Schreibe TM2020-Skin ...")
    os.makedirs(args.workdir, exist_ok=True)
    rgb = (np.clip(out[..., :3], 0, 1) * 255 + 0.5).astype(np.uint8)
    skin_b = Image.fromarray(rgb, "RGB")
    skin_b.save(os.path.join(args.workdir, "Skin_B.png"))
    files = {}
    p = os.path.join(args.workdir, "Skin_B.dds"); write_dds(skin_b, p, "BC1"); files["Skin_B.dds"] = p

    # Skin_R: R = roughness, G = metalness
    rough = np.full(rgb.shape[:2], args.roughness, np.float32)
    if args.rough_from_alpha:
        a = np.clip(out[..., 3], 0, 1)
        rough = args.roughness + (0.12 - args.roughness) * a
    metal = np.full(rgb.shape[:2], args.metal, np.float32)
    r_img = np.stack([rough, metal, np.zeros_like(rough)], -1)
    r_img = Image.fromarray((np.clip(r_img, 0, 1) * 255 + 0.5).astype(np.uint8), "RGB")
    p = os.path.join(args.workdir, "Skin_R.dds"); write_dds(r_img, p, "BC5"); files["Skin_R.dds"] = p

    if args.preview or icon is None:
        sheet = render_preview(src_obj, np.asarray(diffuse, np.float32) / 255.0,
                               dst_obj, out, args.preview or os.path.join(args.workdir, "preview.png"),
                               align, args.src_flip_v)
        print(f"Vorschau: {args.preview or os.path.join(args.workdir, 'preview.png')}")
        if icon is None:
            W, H = sheet.size[0] // 2, (sheet.size[1] - 30) // 4
            tile = sheet.crop((W, 30, 2 * W, 30 + H))
            s = min(tile.size)
            icon = tile.crop(((tile.size[0] - s) // 2, 0, (tile.size[0] + s) // 2, s))
    icon = icon.convert("RGB").resize((128, 128), Image.LANCZOS)
    p = os.path.join(args.workdir, "Icon.tga"); icon.save(p, format="TGA"); files["Icon.tga"] = p

    with zipfile.ZipFile(args.out, "w", zipfile.ZIP_DEFLATED) as z:
        for arc, fp in files.items():
            z.write(fp, arc)
    print(f"Fertig: {args.out}  ({', '.join(files)})")
    if args.install_dir:
        import shutil
        os.makedirs(args.install_dir, exist_ok=True)
        shutil.copy(args.out, args.install_dir)
        print(f"Kopiert nach {args.install_dir}")


def cmd_make_lut(args):
    reset_scene()
    src_obj = collect(import_mesh(args.src_mesh, args.src_up), args.src_filter, "SRC")
    dst_obj = collect(import_mesh(args.dst_mesh, args.dst_up), args.dst_filter, "DST")
    r = correspondence(src_obj, dst_obj, args)
    n = write_lut(args.out, r["su"], r["mask"], args.size, args.src_flip_v, test=args.test)
    print(f"Zuordnung geschrieben: {args.out} ({n/1e6:.1f} MB)")


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)

    pi = sub.add_parser("inspect", help="Objekte/Materialien/UVs einer Mesh-Datei auflisten")
    pi.add_argument("mesh")
    pi.add_argument("--up", default="auto", help="OBJ: Y (Standard) oder Z")

    pc = sub.add_parser("convert", help="TMNF-Skin -> TM2020-Skin")
    g = pc.add_mutually_exclusive_group(required=True)
    g.add_argument("--skin", help="TMNF-Skin .zip (enthaelt Diffuse.dds)")
    g.add_argument("--src-tex", help="alternativ direkt die alte Textur (dds/png/tga)")
    pc.add_argument("--src-tex-name", default=r"^diffuse\.(dds|tga|png)$",
                    help="Regex fuer die Karosserie-Textur im Zip")
    pc.add_argument("--src-mesh", required=True, help="altes StadiumCar-Modell (obj/fbx/glb/blend)")
    pc.add_argument("--dst-mesh", required=True, help="CarSport-Modell aus Nadeos Skin-Kit (fbx/obj)")
    pc.add_argument("--src-filter", default="", help="Regex auf 'Objekt/Material' (nur Karosserie)")
    pc.add_argument("--dst-filter", default="", help="Regex auf 'Objekt/Material', z.B. 'Skin'")
    pc.add_argument("--src-up", default="auto"); pc.add_argument("--dst-up", default="auto")
    pc.add_argument("--src-rot", help="Drehung des alten Modells in Grad 'x,y,z'")
    pc.add_argument("--src-offset", help="Verschiebung nach dem Ausrichten 'x,y,z' (Meter)")
    pc.add_argument("--src-flip-v", action="store_true", help="V-Koordinate der alten UVs spiegeln")
    pc.add_argument("--align", choices=["bbox", "uniform", "none"], default="bbox")
    pc.add_argument("--src-bbox", help="Karosserie-Box altes Auto 'minx,miny,minz,maxx,maxy,maxz'")
    pc.add_argument("--dst-bbox", help="Karosserie-Box neues Auto 'minx,miny,minz,maxx,maxy,maxz'")
    pc.add_argument("--normal-weight", type=float, default=0.03)
    pc.add_argument("--samples", type=int, default=1_500_000)
    pc.add_argument("--size", type=int, default=2048)
    pc.add_argument("--max-dist", type=float, default=0.0,
                    help="Anteil der Autogroesse, ab dem ein Texel als 'kein Gegenstueck' gilt")
    pc.add_argument("--fill-color", default="", help="Farbe fuer Texel ohne Gegenstueck, z.B. 202020")
    pc.add_argument("--roughness", type=float, default=0.35)
    pc.add_argument("--metal", type=float, default=0.0)
    pc.add_argument("--rough-from-alpha", action="store_true",
                    help="Alpha der alten Diffuse als Glanzmaske verwenden")
    pc.add_argument("--icon", help="eigenes Icon (sonst aus dem TMNF-Zip oder gerendert)")
    pc.add_argument("--preview", help="Vorschau-PNG (alt vs. neu)")
    pc.add_argument("--out", required=True, help="Ziel-Zip fuer Skins\\Models\\CarSport")
    pc.add_argument("--workdir", default="tm2020_skin_work")
    pc.add_argument("--install-dir", help="Zip zusaetzlich hierhin kopieren")

    pl = sub.add_parser("make-lut", help="Zuordnungstabelle fuer Second Skin erzeugen")
    for a in ("--src-mesh", "--dst-mesh", "--out"):
        pl.add_argument(a, required=True)
    for a, d in (("--src-filter", ""), ("--dst-filter", ""), ("--src-up", "auto"), ("--dst-up", "auto"),
                 ("--src-rot", None), ("--src-offset", None)):
        pl.add_argument(a, default=d)
    pl.add_argument("--src-flip-v", action="store_true")
    pl.add_argument("--align", choices=["bbox", "uniform", "none"], default="bbox")
    pl.add_argument("--src-bbox"); pl.add_argument("--dst-bbox")
    pl.add_argument("--normal-weight", type=float, default=0.03)
    pl.add_argument("--samples", type=int, default=1_500_000)
    pl.add_argument("--size", type=int, default=2048)
    pl.add_argument("--test", action="store_true", help="als Platzhalter markieren")

    args = ap.parse_args(argv)
    {"inspect": cmd_inspect, "convert": cmd_convert, "make-lut": cmd_make_lut}[args.cmd](args)


if __name__ == "__main__":
    main()
