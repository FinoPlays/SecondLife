# Startanimation Second Life: Second Lap + Second Skin verschmelzen zu Second Life.
# Rendert Einzelbilder (FR x FR) mit Bewegungsunschaerfe.
import sys, math, os
import numpy as np, cv2, cairo
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from assets import *
from paths import build, nearest_s

FR = 900; FPS = 40; T_END = 3.6; SUB = 5; SHUTTER = 0.5
BGC = np.array([0x0A, 0x16, 0x20], np.float32) / 255           # Rand = Fensterhintergrund der Animation
GREEN = (0x5F/255, 0xE3/255, 0xA0/255)

LAP = lap(); LIFE, LIFE_E = life(); SK, SK_BG, CAR, PIV, CBOX = skin()
cLAP, cLIFE, cLIFE_E, cSK_BG, cCAR = map(to_cairo, (LAP, LIFE, LIFE_E, SK_BG, CAR))
Q, S = build(); LEN = S[-1]
def at(s):
    s = min(max(s, 0), LEN); i = np.searchsorted(S, s)
    i = min(max(i, 1), len(S) - 1)
    p = Q[i]; d = Q[min(i + 3, len(S) - 1)] - Q[max(i - 3, 0)]
    return p, math.atan2(d[1], d[0])
S_ARROW = nearest_s(Q[S < 900], S[S < 900], (612, 410))
S_B0 = nearest_s(Q[S < 900], S[S < 900], (440, 590))
S_LAND = 85.0
CAR_LEN = 165.0                       # Autolaenge in Kachel-Einheiten (Kachel = 1024)
CAR_SC = CAR_LEN / (CBOX[3] - CBOX[1])
print('len', LEN, 'arrow', S_ARROW, 'b0', S_B0)

# ---------------- Zeitkurven
def clamp(x): return max(0.0, min(1.0, x))
def lin(t, a, b): return clamp((t - a) / (b - a))
def e_out3(u): return 1 - (1 - u) ** 3
def e_io3(u): return 4*u*u*u if u < .5 else 1 - (-2*u + 2) ** 3 / 2
def e_back(u, k=1.7): u -= 1; return 1 + (k + 1) * u**3 + k * u**2
def smooth(u): return u*u*(3 - 2*u)
def mix(a, b, u): return a + (b - a) * u

T_DRIVE0, T_DRIVE1 = 1.02, 2.95
def car_s(t):
    u = lin(t, T_DRIVE0, T_DRIVE1)
    f = smooth(u) * 0.6 + u * 0.4 if u < 1 else 1
    return S_LAND + (LEN - S_LAND) * f
# Zeitpunkt, an dem das Auto die Pfeilspitze erreicht
ts = np.linspace(T_DRIVE0, T_DRIVE1, 4000)
T_ARROW = float(ts[np.searchsorted([car_s(x) for x in ts], S_ARROW - 30)])
print('t_arrow', T_ARROW)

def tile_xf(t):
    """Mitte und Bildgroesse (Kachelbild 1024 -> Pixel) der Hauptkachel."""
    if t < 0.48:
        c = (FR/2 - 178, FR/2); size = 340 * mix(0.62, 1, e_back(lin(t, 0, 0.42)))
    elif t < 1.0:
        u = e_io3(lin(t, 0.48, 1.0)); c = (mix(FR/2 - 178, FR/2, u), FR/2); size = mix(340, 600, u)
    elif t < 3.0:
        c = (FR/2, FR/2); size = mix(600, 640, lin(t, 1.0, 2.95))
    else:
        u = e_io3(lin(t, 3.0, 3.42)); c = (FR/2, mix(FR/2, 383, u)); size = mix(640, 478, u)
    return c, size

def tile_to_frame(p, c, size):
    return (c[0] + (p[0] / 1024 - 0.5) * size, c[1] + (p[1] / 1024 - 0.5) * size)

# Hintergrund (radialer Verlauf, aussen exakt BGC)
yy, xx = np.mgrid[0:FR, 0:FR].astype(np.float32)
rr = np.sqrt((xx - FR/2) ** 2 + (yy - FR/2) ** 2) / (FR / 2)
k = np.clip(1 - rr / 0.95, 0, 1) ** 1.6
centre = np.array([0x10, 0x34, 0x36], np.float32) / 255
BG = np.ones((FR, FR, 4), np.float32); BG[..., :3] = BGC + (centre - BGC) * k[..., None]

# Bruecke (fuer "unten durch"): weiche Maske entlang des oberen Strangs
def stroke_mask(pts, width, blur, size=1024, scale=1.0):
    surf = cairo.ImageSurface(cairo.FORMAT_A8, size, size)
    ctx = cairo.Context(surf); ctx.scale(scale, scale)
    ctx.set_line_width(width); ctx.set_line_cap(cairo.LINE_CAP_ROUND); ctx.set_line_join(cairo.LINE_JOIN_ROUND)
    ctx.move_to(*pts[0])
    for p in pts[1:]: ctx.line_to(*p)
    ctx.stroke(); surf.flush()
    a = np.ndarray((size, surf.get_stride()), np.uint8, surf.get_data())[:, :size].astype(np.float32) / 255
    if blur: a = cv2.GaussianBlur(a, (0, 0), blur)
    return a
sb1 = nearest_s(Q[S > 2000], S[S > 2000], (470, 556)); sb2 = nearest_s(Q[S > 2000], S[S > 2000], (550, 452))
BRIDGE = stroke_mask([Q[i] for i in range(np.searchsorted(S, sb1), np.searchsorted(S, sb2), 4)], 150, 6)
s_u1 = nearest_s(Q[(S > 900) & (S < 1900)], S[(S > 900) & (S < 1900)], (560, 580))
s_u2 = nearest_s(Q[(S > 900) & (S < 1900)], S[(S > 900) & (S < 1900)], (455, 430))
print('under', s_u1, s_u2)

def reveal_mask(s0, s1):
    if s1 <= s0: return np.zeros((1024, 1024), np.float32)
    i0, i1 = np.searchsorted(S, s0), np.searchsorted(S, s1)
    pts = [Q[i] for i in range(i0, i1 + 1, 3)]
    if len(pts) < 2: return np.zeros((1024, 1024), np.float32)
    m = stroke_mask([(p[0] / 2, p[1] / 2) for p in pts], 120, 9, size=512)
    return cv2.resize(m, (1024, 1024), interpolation=cv2.INTER_LINEAR)

TY, TX = np.mgrid[0:1024, 0:1024].astype(np.float32)
P0 = (696, 387)
DIST0 = np.sqrt((TX - P0[0]) ** 2 + (TY - P0[1]) ** 2)

def sprite(ctx, surf, pivot, pos, scale, ang, alpha=1.0):
    ctx.save(); ctx.translate(*pos); ctx.rotate(ang); ctx.scale(scale, scale); ctx.translate(-pivot[0], -pivot[1])
    ctx.set_source_surface(surf, 0, 0); ctx.get_source().set_filter(cairo.FILTER_GOOD)
    ctx.paint_with_alpha(alpha); ctx.restore()

def glow(ctx, pos, r, col, a):
    if a <= 0.002: return
    g = cairo.RadialGradient(pos[0], pos[1], 0, pos[0], pos[1], r)
    g.add_color_stop_rgba(0, *col, a); g.add_color_stop_rgba(1, *col, 0)
    ctx.set_source(g); ctx.arc(pos[0], pos[1], r, 0, 2 * math.pi); ctx.fill()

def ring(ctx, pos, r, w, col, a):
    if a <= 0.002 or r <= 0: return
    ctx.set_source_rgba(*col, a); ctx.set_line_width(w); ctx.arc(pos[0], pos[1], r, 0, 2 * math.pi); ctx.stroke()

def tile_layer(t):
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, 1024, 1024); ctx = cairo.Context(surf)
    ctx.set_source_surface(cLAP); ctx.paint()
    s_car = car_s(t) if t >= T_DRIVE0 else S_LAND
    # Wechsel zur Second-Life-Kachel: Kreiswelle ab der Pfeilspitze
    if t >= T_ARROW:
        R = 1500 * e_out3(lin(t, T_ARROW, T_ARROW + 0.5))
        w = np.clip((R - DIST0) / 40 + 0.5, 0, 1).astype(np.float32)
        m = reveal_mask(S_B0, s_car)
        full = smooth(lin(t, 2.82, 3.05))
        mm = np.maximum(np.maximum(m, 0.13), full)
        mixed = LIFE_E * (1 - mm[..., None]) + LIFE * mm[..., None]
        cur = from_cairo(surf)
        res = cur * (1 - w[..., None] * mixed[..., 3:4]) + mixed * w[..., None]
        # leuchtender Rand der Welle
        fade = (1 - lin(t, T_ARROW, T_ARROW + 0.5)) ** 1.4
        band = np.exp(-((DIST0 - R) / 16) ** 2) * fade * 0.85 * LIFE[..., 3]
        res[..., :3] = res[..., :3] * (1 - band[..., None]) + np.array([0.75, 1, 0.86], np.float32) * band[..., None]
        surf = to_cairo(res); ctx = cairo.Context(surf)
    # Lichtspur hinter dem Auto
    if T_DRIVE0 <= t < 3.15:
        tail = 340
        fadeall = 1 - lin(t, 2.92, 3.15)
        trail = cairo.ImageSurface(cairo.FORMAT_ARGB32, 1024, 1024); tc = cairo.Context(trail)
        tc.set_line_cap(cairo.LINE_CAP_ROUND)
        segs = 26
        for j in range(segs):
            a0 = max(S_LAND, s_car - tail * (1 - j / segs)); a1 = max(S_LAND, s_car - tail * (1 - (j + 1) / segs))
            if a1 <= a0: continue
            p0, _ = at(a0); p1, _ = at(a1); a = ((j + 1) / segs) ** 1.6 * fadeall
            tc.set_source_rgba(*GREEN, 0.55 * a); tc.set_line_width(34); tc.move_to(*p0); tc.line_to(*p1); tc.stroke()
        tr = from_cairo(trail); tr = cv2.GaussianBlur(tr, (0, 0), 9)
        core = cairo.ImageSurface(cairo.FORMAT_ARGB32, 1024, 1024); cc = cairo.Context(core); cc.set_line_cap(cairo.LINE_CAP_ROUND)
        for j in range(segs):
            a0 = max(S_LAND, s_car - tail * 0.7 * (1 - j / segs)); a1 = max(S_LAND, s_car - tail * 0.7 * (1 - (j + 1) / segs))
            if a1 <= a0: continue
            p0, _ = at(a0); p1, _ = at(a1); a = ((j + 1) / segs) ** 2 * fadeall
            cc.set_source_rgba(0.88, 1, 0.94, 0.9 * a); cc.set_line_width(7); cc.move_to(*p0); cc.line_to(*p1); cc.stroke()
        tr = tr + from_cairo(core) * (1 - tr[..., 3:4])
        under = s_u1 - 60 <= s_car <= s_u2 + 160 and t >= T_ARROW
        if under: tr *= (1 - BRIDGE * 0.85)[..., None]
        base = from_cairo(surf); base = tr + base * (1 - tr[..., 3:4])
        surf = to_cairo(base); ctx = cairo.Context(surf)
    # Staubring beim Aufsetzen
    if 0.98 <= t <= 1.4:
        u = lin(t, 0.98, 1.4); p, _ = at(S_LAND)
        ring(ctx, p, mix(40, 150, e_out3(u)), mix(10, 2, u), GREEN, 0.8 * (1 - u))
    # Blitz an der Pfeilspitze
    if T_ARROW - 0.05 <= t <= T_ARROW + 0.45:
        u = lin(t, T_ARROW - 0.05, T_ARROW + 0.45)
        a = (u / 0.2 if u < 0.2 else (1 - (u - 0.2) / 0.8) ** 2)
        glow(ctx, P0, 260, (0.85, 1, 0.92), 0.75 * a)
    # Auto
    if t >= 0.98:
        p, ang = at(s_car)
        a = 1 - smooth(lin(t, 2.95, 3.15)); sc = CAR_SC * mix(1, 1.5, e_out3(lin(t, 2.95, 3.15)))
        if t < 1.08:   # kleiner Federweg beim Aufsetzen
            sc *= 1 + 0.06 * math.sin(lin(t, 0.98, 1.08) * math.pi)
        if a > 0.003:
            cs = cairo.ImageSurface(cairo.FORMAT_ARGB32, 1024, 1024); c2 = cairo.Context(cs)
            glow(c2, (p[0], p[1]), 120, GREEN, 0.38 * a)
            sprite(c2, cCAR, PIV, (p[0], p[1]), sc, ang + math.pi / 2, a)
            car = from_cairo(cs)
            if s_u1 - 60 <= s_car <= s_u2 + 160 and t >= T_ARROW:
                car *= (1 - BRIDGE)[..., None]
            base = from_cairo(surf); base = car + base * (1 - car[..., 3:4])
            surf = to_cairo(base); ctx = cairo.Context(surf)
        if 2.95 <= t <= 3.3:
            u = lin(t, 2.95, 3.3)
            glow(ctx, (p[0], p[1]), mix(120, 380, e_out3(u)), (0.85, 1, 0.92), 0.7 * (1 - u) ** 1.5)
    # Glanz ueber das fertige Logo
    if 3.12 <= t <= 3.6:
        u = smooth(lin(t, 3.12, 3.58)); pos = mix(-0.25, 1.25, u)
        b = np.clip(1 - np.abs((TX + TY) / 2048 - pos) / 0.09, 0, 1) * 0.42
        base = from_cairo(surf); al = base[..., 3]
        add = (b * al)[..., None]
        base[..., :3] = base[..., :3] * (1 - add) + add * al[..., None]
        surf = to_cairo(base)
    return surf

def skin_xf(t):
    c, size = tile_xf(t)
    start = (FR / 2 + 178, FR / 2)
    pop = e_back(lin(t, 0.08, 0.5)); sa = clamp((t - 0.08) / 0.16)
    s_tile0 = 340 * (976 / 1024) / 512 * mix(0.62, 1, pop)
    p_land, ang_land = at(S_LAND)
    target = tile_to_frame(p_land, c, size)
    u = e_io3(lin(t, 0.48, 0.98))
    ctrl = ((start[0] + target[0]) / 2 + 40, min(start[1], target[1]) - 190)
    pos = ((1 - u) ** 2 * start[0] + 2 * (1 - u) * u * ctrl[0] + u * u * target[0],
           (1 - u) ** 2 * start[1] + 2 * (1 - u) * u * ctrl[1] + u * u * target[1])
    s_end = CAR_SC * size / 1024
    scl = math.exp(mix(math.log(s_tile0), math.log(s_end), u))
    rot = mix(0, ang_land + math.pi / 2 - 2 * math.pi * (1 if ang_land + math.pi / 2 > math.pi else 0), e_io3(lin(t, 0.55, 0.98)))
    return pos, scl, rot, s_tile0, sa

def keypoints(t):
    """Bildpunkte, deren Bewegung die noetige Zahl an Zwischenbildern bestimmt."""
    c, size = tile_xf(t)
    pts = [(c[0] - size / 2, c[1] - size / 2), (c[0] + size / 2, c[1] + size / 2)]
    if t < 0.98:
        pos, scl, rot, _, _ = skin_xf(t)
        for dx, dy in ((0, -200), (0, 200), (130, 0)):
            pts.append((pos[0] + scl * (dx * math.cos(rot) - dy * math.sin(rot)), pos[1] + scl * (dx * math.sin(rot) + dy * math.cos(rot))))
    else:
        p, ang = at(car_s(t))
        for k in (-0.5, 0.0, 0.5):
            q = (p[0] + math.cos(ang) * CAR_LEN * k, p[1] + math.sin(ang) * CAR_LEN * k)
            pts.append(tile_to_frame(q, c, size))
    return np.array(pts)

def n_sub(t):
    h = SHUTTER / FPS / 2
    d = np.linalg.norm(keypoints(t + h) - keypoints(max(0, t - h)), axis=1).max()
    return int(min(40, max(1, math.ceil(d / 1.0) + 1)))

def frame(t):
    fs = to_cairo(BG); ctx = cairo.Context(fs)
    c, size = tile_xf(t)
    # Glow hinter dem fertigen Logo
    if t >= 2.95:
        u = lin(t, 2.95, 3.6); a = (u / 0.25 if u < 0.25 else 1 - (u - 0.25) / 0.75 * 0.55)
        glow(ctx, c, size * 0.95, GREEN, 0.28 * a)
    # Second-Skin-Kachel (vor dem Aufsetzen) – Schatten + Kachel + Auto als Gruppe
    skin_on = t < 0.98
    tl = tile_layer(t)
    pop_a = clamp(t / 0.16)
    # Schatten der Hauptkachel
    sh = cairo.ImageSurface(cairo.FORMAT_ARGB32, FR, FR); sc = cairo.Context(sh)
    sc.translate(c[0] - size / 2, c[1] - size / 2 + 16); sc.scale(size / 1024, size / 1024)
    sc.set_source_surface(tl); sc.get_source().set_filter(cairo.FILTER_GOOD); sc.paint()
    sha = from_cairo(sh)[..., 3]; sha = cv2.GaussianBlur(sha, (0, 0), 18) * 0.5 * pop_a
    base = from_cairo(fs); base[..., :3] *= (1 - sha[..., None]); fs = to_cairo(base); ctx = cairo.Context(fs)
    ctx.save(); ctx.translate(c[0] - size / 2, c[1] - size / 2); ctx.scale(size / 1024, size / 1024)
    ctx.set_source_surface(tl); ctx.get_source().set_filter(cairo.FILTER_GOOD); ctx.paint_with_alpha(pop_a); ctx.restore()
    if skin_on:
        pos, scl, rot, s_tile0, sa = skin_xf(t)
        u = e_io3(lin(t, 0.48, 0.98))
        bga = 1 - smooth(lin(t, 0.6, 0.88))
        lift = math.sin(u * math.pi)
        # Schatten der fliegenden Gruppe
        sh = cairo.ImageSurface(cairo.FORMAT_ARGB32, FR, FR); s2 = cairo.Context(sh)
        sprite(s2, cSK_BG, PIV, (pos[0], pos[1] + 14 + 30 * lift), scl, rot, bga * sa)
        sprite(s2, cCAR, PIV, (pos[0], pos[1] + 14 + 30 * lift), scl, rot, sa)
        sha = cv2.GaussianBlur(from_cairo(sh)[..., 3], (0, 0), 14 + 10 * lift) * 0.5
        base = from_cairo(fs); base[..., :3] *= (1 - sha[..., None]); fs = to_cairo(base); ctx = cairo.Context(fs)
        sprite(ctx, cSK_BG, PIV, pos, scl, rot, bga * sa)
        glow(ctx, pos, 200 * scl / s_tile0 + 30, GREEN, 0.25 * (1 - bga) * sa)
        sprite(ctx, cCAR, PIV, pos, scl, rot, sa)
    fs.flush()
    return from_cairo(fs)[..., :3]

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    only = [float(x) for x in sys.argv[2:]]
    times = only if only else [i / FPS for i in range(int(T_END * FPS) + 1)]
    for k, t in enumerate(times):
        acc = np.zeros((FR, FR, 3), np.float32)
        n = n_sub(t)
        subs = ([t + (j / (n - 1) - 0.5) * SHUTTER / FPS for j in range(n)] if n > 1 else [t]) if not only else [t]
        for st in subs: acc += frame(max(0, st))
        img = np.clip(acc / len(subs) * 255 + 0.5, 0, 255).astype(np.uint8)
        name = f'{out}/f{k:03d}.png' if not only else f'{out}/t{t:.2f}.png'
        cv2.imwrite(name, img[..., ::-1])
        print(name, flush=True)
