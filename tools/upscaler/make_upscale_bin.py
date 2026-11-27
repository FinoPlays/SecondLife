"""Erzeugt upscale_v3.bin (Gewichte fuer den KI-Hochrechner von Second Skin) aus den offiziellen
Real-ESRGAN-Gewichten realesr-general-x4v3.pth und realesr-general-wdn-x4v3.pth (BSD-3-Clause).

Mischung wie Real-ESRGAN mit --denoise_strength 0.2:  W = 0.2 * general + 0.8 * wdn
Format: 'SSUP' u16 Version(1) u16 Faktor(4) u16 0, danach raw-deflate:
  je Schicht: u8 Art (0 = 3x3-Faltung, 1 = PReLU), u16 Eingaenge, u16 Ausgaenge,
  Faltung: Gewichte als float16 in der Reihenfolge [ky][kx][ein][aus], dann Bias float32
  PReLU:   Steigungen float32
Aufruf: python make_upscale_bin.py realesr-general-x4v3.pth realesr-general-wdn-x4v3.pth upscale_v3.bin [0.2]"""
import struct, sys, zlib
import numpy as np
import torch

def load(p):
    d = torch.load(p, map_location="cpu")
    for k in ("params_ema", "params"):
        if isinstance(d, dict) and k in d: d = d[k]; break
    return {k: v.float().numpy() for k, v in d.items()}

gen, wdn = load(sys.argv[1]), load(sys.argv[2])
s = float(sys.argv[4]) if len(sys.argv) > 4 else 0.2
keys = sorted({k.rsplit(".", 1)[0] for k in gen}, key=lambda k: int(k.split(".")[1]))
out = bytearray()
for k in keys:
    if k + ".bias" in gen:   # Faltung
        w = s * gen[k + ".weight"] + (1 - s) * wdn[k + ".weight"]
        b = s * gen[k + ".bias"] + (1 - s) * wdn[k + ".bias"]
        co, ci = w.shape[0], w.shape[1]
        out += struct.pack("<BHH", 0, ci, co) + w.transpose(2, 3, 1, 0).astype("<f2").tobytes() + b.astype("<f4").tobytes()
    else:                    # PReLU
        a = s * gen[k + ".weight"] + (1 - s) * wdn[k + ".weight"]
        out += struct.pack("<BHH", 1, a.size, a.size) + a.astype("<f4").tobytes()
c = zlib.compressobj(9, zlib.DEFLATED, -15)
open(sys.argv[3], "wb").write(b"SSUP" + struct.pack("<HHH", 1, 4, 0) + c.compress(bytes(out)) + c.flush())
print("geschrieben", sys.argv[3])
