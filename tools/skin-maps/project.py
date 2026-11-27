"""Projektions-Zuordnung (statt naechster Punkt): Das alte Auto wird von 6 Seiten
orthografisch 'fotografiert' (UV-Koordinaten statt Farben). Jedes Texel des neuen
Autos nimmt je nach Flaechenrichtung die 2 passendsten Ansichten und blendet sie."""
import math, os, tempfile
import numpy as np
import bpy
from mathutils import Matrix, Vector
import tmnf2tm2020 as T

DIRS = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)]


def uv_material():
    m = bpy.data.materials.new("UVEmit")
    nt = m.node_tree
    nt.nodes.clear()
    tc = nt.nodes.new("ShaderNodeTexCoord")
    em = nt.nodes.new("ShaderNodeEmission")
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(tc.outputs["UV"], em.inputs["Color"])
    nt.links.new(em.outputs["Emission"], out.inputs["Surface"])
    return m


def render_views(src_obj, lo, hi, px_size=0.002, log=print):
    """Rendert 6 orthografische UV-Ansichten des (bereits ausgerichteten) alten Autos.
    Gibt Liste von dicts mit uv (H,W,2), mask (H,W), Kamera-Daten zurueck."""
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 1
    try:
        sc.cycles.use_denoising = False
    except Exception:
        pass
    sc.cycles.pixel_filter_type = "BOX"
    sc.cycles.filter_width = 0.01
    sc.cycles.max_bounces = 0
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "OPEN_EXR"
    sc.render.image_settings.color_depth = "32"
    sc.view_settings.view_transform = "Standard"
    sc.world = None
    src_obj.data.materials.clear()
    src_obj.data.materials.append(uv_material())
    src_obj.hide_render = False
    for o in bpy.data.objects:
        if o is not src_obj and o.type == "MESH":
            o.hide_render = True
    cam = bpy.data.objects.new("UVCam", bpy.data.cameras.new("UVCam"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type = "ORTHO"
    c = (lo + hi) / 2
    ext = (hi - lo) + 0.1
    tmp = tempfile.mkdtemp()
    views = []
    for d in DIRS:
        d = np.array(d, float)
        up = np.array([0, 1.0, 0]) if abs(d[2]) > 0.5 else np.array([0, 0, 1.0])
        right = np.cross(up, d)  # camera looks along -d; right = up x back
        # image axes in world: right, up
        wr = float(np.abs(right) @ ext)
        hu = float(np.abs(up) @ ext)
        W = int(math.ceil(wr / px_size)); H = int(math.ceil(hu / px_size))
        sc.render.resolution_x, sc.render.resolution_y = W, H
        sc.render.resolution_percentage = 100
        cam.data.sensor_fit = "AUTO"
        cam.data.ortho_scale = max(W, H) * px_size
        cam.data.clip_start = 0.01
        cam.data.clip_end = 100
        loc = c + d * 20
        R = np.stack([right, up, d], 1)  # columns: camera x, y, z(back)
        M = Matrix.Identity(4)
        for i in range(3):
            for j in range(3):
                M[i][j] = R[i, j]
            M[i][3] = loc[i]
        cam.matrix_world = M
        path = os.path.join(tmp, f"v{len(views)}.exr")
        sc.render.filepath = path
        bpy.ops.render.render(write_still=True)
        img = bpy.data.images.load(path)
        a = np.empty(W * H * 4, np.float32)
        img.pixels.foreach_get(a)
        a = a.reshape(H, W, 4)  # Zeile 0 = unten
        bpy.data.images.remove(img)
        mask = a[..., 3] > 0.5
        uv = a[..., :2].copy()
        if mask.any() and not mask.all():
            from scipy import ndimage
            _, (iy, ix) = ndimage.distance_transform_edt(~mask, return_indices=True)
            uv = uv[iy, ix]
        views.append(dict(d=d, right=right, up=up, c=c, W=W, H=H, half_w=W * px_size / 2,
                          half_h=H * px_size / 2, uv=uv, mask=mask))
        log(f"      Ansicht {tuple(int(x) for x in d)}: {W}x{H}, {mask.mean()*100:.0f}% Auto")
    bpy.data.objects.remove(cam, do_unlink=True)
    return views


def lookup(view, P):
    """UV der Ansicht fuer Weltpunkte P (N,3)."""
    rel = P - view["c"]
    x = rel @ view["right"]; y = rel @ view["up"]
    col = (x / (2 * view["half_w"]) + 0.5) * view["W"]
    row = (y / (2 * view["half_h"]) + 0.5) * view["H"]
    ci = np.clip(np.floor(col).astype(int), 0, view["W"] - 1)
    ri = np.clip(np.floor(row).astype(int), 0, view["H"] - 1)
    return view["uv"][ri, ci].astype(np.float64)


def correspondence(src_obj, dst_obj, args, log=print):
    size = args.size
    log(f"[1/4] Backe Position/Normale des Zielmodells ({size}x{size}) ...")
    pos_t, nrm_t, mask = T.bake_geometry(dst_obj, size)
    log(f"      {mask.sum()} von {size*size} Texeln liegen auf dem Modell")

    # Ausrichtung altes -> neues Auto (Karosserie-Boxen)
    P = np.array([v.co[:] for v in src_obj.data.vertices])
    cs, es = T.bbox(P)
    ct, et = T.bbox(pos_t[mask])
    def box(s):
        v = np.array(T.parse_vec(s)); lo, hi = v[:3], v[3:]
        return (lo + hi) / 2, hi - lo
    if args.dst_bbox:
        ct, et = box(args.dst_bbox)
    if args.src_bbox:
        cs, es = box(args.src_bbox)
    scale = et / es
    if args.align == "uniform":
        scale = np.full(3, (et / es).mean())
    src_obj.data.transform(Matrix.Translation(Vector(-cs)))
    src_obj.data.transform(Matrix.Diagonal(Vector(list(scale) + [1.0])))
    src_obj.data.transform(Matrix.Translation(Vector(ct)))
    log(f"      Skalierung alt->neu je Achse: {np.round(scale, 3).tolist()}")

    log("[2/4] Fotografiert das alte Auto von 6 Seiten (UV-Ansichten) ...")
    Pt = pos_t[mask].astype(np.float64)
    lo = np.minimum(Pt.min(0), np.array([v.co[:] for v in src_obj.data.vertices]).min(0))
    hi = np.maximum(Pt.max(0), np.array([v.co[:] for v in src_obj.data.vertices]).max(0))
    views = render_views(src_obj, lo, hi, px_size=args.px_size, log=log)

    log("[3/4] Ordnet jedes Texel den passenden Ansichten zu ...")
    N = nrm_t[mask].astype(np.float64)
    N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12
    D = np.array(DIRS, float)
    Wt = np.clip(N @ D.T, 0, None) ** args.sharpness  # (n,6)
    Wt[Wt.sum(1) == 0, 4] = 1.0
    order = np.argsort(-Wt, axis=1)
    i1, i2 = order[:, 0], order[:, 1]
    w1 = Wt[np.arange(len(Wt)), i1]; w2 = Wt[np.arange(len(Wt)), i2]
    w = w1 / np.maximum(w1 + w2, 1e-12)
    uv1 = np.zeros((len(Pt), 2)); uv2 = np.zeros((len(Pt), 2))
    for k, v in enumerate(views):
        s1 = i1 == k; s2 = i2 == k
        if s1.any(): uv1[s1] = lookup(v, Pt[s1])
        if s2.any(): uv2[s2] = lookup(v, Pt[s2])
    log(f"      eindeutig (>90% eine Ansicht): {(w > 0.9).mean()*100:.0f}% der Texel")
    return dict(uv1=uv1, uv2=uv2, w=w, mask=mask, align=(cs, ct, scale), pos=pos_t)


def render_side(obj, sign, lo, hi, px_size=0.002):
    """Eine Seitenansicht (+x oder -x) genau ueber die Box lo..hi."""
    sc = bpy.context.scene
    for o in bpy.data.objects:
        if o.type == "MESH":
            o.hide_render = o is not obj
    obj.data.materials.clear(); obj.data.materials.append(uv_material())
    cam = bpy.data.objects.new("SideCam", bpy.data.cameras.new("SideCam"))
    sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = "ORTHO"; cam.data.sensor_fit = "AUTO"
    d = np.array([sign, 0.0, 0.0]); up = np.array([0, 0, 1.0]); right = np.cross(up, d)
    c = (lo + hi) / 2; ext = hi - lo
    wr = float(np.abs(right) @ ext); hu = float(np.abs(up) @ ext)
    W = max(8, int(math.ceil(wr / px_size))); H = max(8, int(math.ceil(hu / px_size)))
    sc.render.resolution_x, sc.render.resolution_y = W, H
    cam.data.ortho_scale = max(W, H) * px_size
    loc = c + d * 20
    M = Matrix.Identity(4)
    R = np.stack([right, up, d], 1)
    for i in range(3):
        for j in range(3):
            M[i][j] = R[i, j]
        M[i][3] = loc[i]
    cam.matrix_world = M
    path = os.path.join(tempfile.mkdtemp(), "side.exr")
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path)
    a = np.empty(W * H * 4, np.float32); img.pixels.foreach_get(a); a = a.reshape(H, W, 4)
    bpy.data.images.remove(img); bpy.data.objects.remove(cam, do_unlink=True)
    mask = a[..., 3] > 0.5; uv = a[..., :2].copy()
    if mask.any() and not mask.all():
        from scipy import ndimage
        _, (iy, ix) = ndimage.distance_transform_edt(~mask, return_indices=True)
        uv = uv[iy, ix]
    return dict(d=d, right=right, up=up, c=c, W=W, H=H, half_w=W * px_size / 2, half_h=H * px_size / 2, uv=uv, mask=mask)


def wheels(r, pos_t, fenders, wheel_x=0.9, log=print):
    """Radkappen des neuen Autos (|x| > wheel_x) bekommen das Design des passenden alten Kotfluegels.
    fenders: dict {(side, front): blender object}; side = +1/-1 (x), front = True/False."""
    mask = r["mask"]
    P = pos_t[mask].astype(np.float64)
    wheel = np.abs(P[:, 0]) > wheel_x
    ymid = float(np.median(P[:, 1]))
    n = 0
    for (side, front), fo in fenders.items():
        sel = wheel & (np.sign(P[:, 0]) == side) & ((P[:, 1] < ymid) == front)
        if not sel.any():
            continue
        V = np.array([v.co[:] for v in fo.data.vertices])
        flo, fhi = V.min(0), V.max(0)
        view = render_side(fo, side, flo, fhi)
        Q = P[sel]
        dlo, dhi = Q.min(0), Q.max(0)
        t = (Q - dlo) / np.maximum(dhi - dlo, 1e-6)
        q = flo + t * (fhi - flo)
        q[:, 0] = (flo[0] + fhi[0]) / 2
        uv = lookup(view, q)
        r["uv1"][sel] = uv; r["uv2"][sel] = uv; r["w"][sel] = 1.0
        n += sel.sum()
    log(f"      Radkappen: {n} Texel bekommen das Kotfluegel-Design")
