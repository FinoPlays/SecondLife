# Bausteine fuer die Startanimation: Kacheln, leere Kacheln, Auto, Masken (alles 'premultiplied' float32 RGBA)
import os
import numpy as np, cv2
HERE = os.path.dirname(os.path.abspath(__file__))
from PIL import Image
from scipy import ndimage

def load(p):
    a = np.array(Image.open(p).convert('RGBA')).astype(np.float32) / 255
    a[..., :3] *= a[..., 3:4]
    return a

def fit_fill(img, use_mask, alpha):
    """Farbverlauf (quadratisch in x,y) aus den Pixeln use_mask schaetzen, mit alpha als Kachelform."""
    h, w = alpha.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    X = np.stack([np.ones_like(xx), xx/w, yy/h, (xx/w)**2, (yy/h)**2, xx*yy/(w*h)], -1)
    sel = use_mask
    out = np.zeros((h, w, 4), np.float32)
    for c in range(3):
        col = img[..., c] / np.maximum(img[..., 3], 1e-6)
        coef, *_ = np.linalg.lstsq(X[sel], col[sel], rcond=None)
        out[..., c] = np.clip(X @ coef, 0, 1) * alpha
    out[..., 3] = alpha
    return out

def lap():
    return load(os.path.join(HERE, 'input', 'second-lap-1024.png'))

def life():
    L = load(os.path.join(HERE, 'input', 'second-life-1024.png'))
    raw = np.array(Image.open(os.path.join(HERE, 'input', 'second-life-1024.png')).convert('RGBA')).astype(int)
    white = (raw[..., 0] > 205) & (raw[..., 1] > 205) & (raw[..., 2] > 205) & (raw[..., 3] > 200)
    shape = ndimage.binary_fill_holes(white)
    shape = cv2.dilate(shape.astype(np.uint8), np.ones((3, 3), np.uint8), iterations=45) > 0
    use = (~shape) & (L[..., 3] > 0.99)
    empty = fit_fill(L, use, L[..., 3])
    return L, empty

def skin():
    S = load(os.path.join(HERE, 'input', 'second-skin-512.png'))
    raw = np.array(Image.open(os.path.join(HERE, 'input', 'second-skin-512.png')).convert('RGBA')).astype(int)
    r, g, b = raw[..., 0], raw[..., 1], raw[..., 2]
    fg = ((r > 120) & (g > 120) & (b > 120)) | ((g > 150) & (r < 140))
    fg = cv2.morphologyEx(fg.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8)) > 0
    lab, n = ndimage.label(fg)
    sizes = ndimage.sum(fg, lab, range(1, n + 1))
    keep = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s > 500])
    solid = ndimage.binary_fill_holes(keep)
    core = cv2.erode(solid.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    lum = raw[..., :3].mean(-1)
    bgl = 40.0
    soft = np.clip((lum - bgl) / (238 - bgl), 0, 1)
    ring = cv2.dilate(solid.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    alpha = np.where(core, 1.0, np.where(ring, soft, 0.0)).astype(np.float32)
    car = np.zeros_like(S)
    straight = np.array(Image.open(os.path.join(HERE, 'input', 'second-skin-512.png')).convert('RGB')).astype(np.float32) / 255
    col = np.where(core[..., None], straight, np.array([0.933, 0.945, 0.96], np.float32))
    car[..., :3] = col * alpha[..., None]; car[..., 3] = alpha
    ys, xs = np.where(alpha > 0.05)
    box = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
    pivot = ((box[0] + box[2]) / 2, (box[1] + box[3]) / 2)
    use = (~cv2.dilate(solid.astype(np.uint8), np.ones((5, 5), np.uint8), iterations=3).astype(bool)) & (S[..., 3] > 0.99)
    bg = fit_fill(S, use, S[..., 3])
    return S, bg, car, pivot, box

def to_cairo(a):
    import cairo
    h, w = a.shape[:2]
    u = np.clip(a * 255 + 0.5, 0, 255).astype(np.uint8)
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, w, h)
    st = surf.get_stride()
    buf = np.ndarray((h, st // 4, 4), np.uint8, surf.get_data())
    buf[:, :w] = u[..., [2, 1, 0, 3]]
    surf.mark_dirty()
    return surf

def from_cairo(surf):
    h, w = surf.get_height(), surf.get_width()
    buf = np.ndarray((h, surf.get_stride() // 4, 4), np.uint8, surf.get_data())[:, :w]
    return buf[..., [2, 1, 0, 3]].astype(np.float32) / 255
