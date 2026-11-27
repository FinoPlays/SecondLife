// Second Skin - Kern ohne Oberflaeche.
// Liest TMNF/TMUF-Skins (Zip mit Diffuse.dds), rechnet sie ueber eine eingebettete
// Zuordnungstabelle auf das UV-Layout des TM2020-CarSport um und schreibt einen
// TM2020-Skin (Skin_B.dds BC1, Skin_R.dds BC5, Icon.tga) als Zip.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SecondSkin
{
    public sealed class Img
    {
        public int W, H;
        public byte[] Px; // RGBA, Zeile 0 = oben
        public Img(int w, int h) { W = w; H = h; Px = new byte[w * h * 4]; }
    }

    // ------------------------------------------------------------------ DDS lesen
    public static class Dds
    {
        public static Img Read(byte[] d)
        {
            if (d.Length < 128 || d[0] != 'D' || d[1] != 'D' || d[2] != 'S' || d[3] != ' ')
                throw new InvalidDataException("Keine DDS-Datei");
            int h = BitConverter.ToInt32(d, 12), w = BitConverter.ToInt32(d, 16);
            int pfFlags = BitConverter.ToInt32(d, 80);
            string four = Encoding.ASCII.GetString(d, 84, 4);
            int bits = BitConverter.ToInt32(d, 88);
            uint rm = BitConverter.ToUInt32(d, 92), gm = BitConverter.ToUInt32(d, 96);
            uint bm = BitConverter.ToUInt32(d, 100), am = BitConverter.ToUInt32(d, 104);
            int off = 128;
            var img = new Img(w, h);
            if ((pfFlags & 4) != 0)
            {
                if (four == "DX10")
                {
                    int fmt = BitConverter.ToInt32(d, 128);
                    off += 20;
                    if (fmt == 71 || fmt == 72) four = "DXT1";
                    else if (fmt == 74 || fmt == 75) four = "DXT3";
                    else if (fmt == 77 || fmt == 78) four = "DXT5";
                    else if (fmt == 80) four = "ATI1";
                    else if (fmt == 83) four = "ATI2";
                    else if (fmt == 87 || fmt == 91) { ReadRaw(d, off, img, 32, 0x00FF0000, 0x0000FF00, 0x000000FF, 0xFF000000); return img; }
                    else if (fmt == 28 || fmt == 29) { ReadRaw(d, off, img, 32, 0x000000FF, 0x0000FF00, 0x00FF0000, 0xFF000000); return img; }
                    else throw new InvalidDataException("DDS-Format DXGI " + fmt + " wird nicht unterstuetzt");
                }
                switch (four)
                {
                    case "DXT1": Blocks(d, off, img, 8, (s, o, p) => Color(s, o, p, false)); break;
                    case "DXT2":
                    case "DXT3": Blocks(d, off, img, 16, (s, o, p) => { Color(s, o + 8, p, true); Alpha4(s, o, p); }); break;
                    case "DXT4":
                    case "DXT5": Blocks(d, off, img, 16, (s, o, p) => { Color(s, o + 8, p, true); Alpha8(s, o, p, 3); }); break;
                    case "ATI1":
                    case "BC4U": Blocks(d, off, img, 8, (s, o, p) => { Alpha8(s, o, p, 0); for (int i = 0; i < 16; i++) { p[i * 4 + 1] = p[i * 4 + 2] = p[i * 4]; p[i * 4 + 3] = 255; } }); break;
                    case "ATI2":
                    case "BC5U": Blocks(d, off, img, 16, (s, o, p) => { Alpha8(s, o, p, 0); Alpha8(s, o + 8, p, 1); for (int i = 0; i < 16; i++) { p[i * 4 + 2] = 0; p[i * 4 + 3] = 255; } }); break;
                    default: throw new InvalidDataException("DDS-Format " + four + " wird nicht unterstuetzt");
                }
                return img;
            }
            ReadRaw(d, off, img, bits, rm, gm, bm, (pfFlags & 1) != 0 ? am : 0);
            return img;
        }

        static void ReadRaw(byte[] d, int off, Img img, int bits, uint rm, uint gm, uint bm, uint am)
        {
            int bpp = bits / 8;
            if (bpp < 2 || bpp > 4) throw new InvalidDataException("DDS mit " + bits + " Bit wird nicht unterstuetzt");
            int pitch = img.W * bpp;
            for (int y = 0; y < img.H; y++)
                for (int x = 0; x < img.W; x++)
                {
                    int o = off + y * pitch + x * bpp;
                    uint v = 0;
                    for (int b = 0; b < bpp; b++) v |= (uint)d[o + b] << (8 * b);
                    int t = (y * img.W + x) * 4;
                    img.Px[t] = Ch(v, rm); img.Px[t + 1] = Ch(v, gm); img.Px[t + 2] = Ch(v, bm);
                    img.Px[t + 3] = am == 0 ? (byte)255 : Ch(v, am);
                }
        }

        static byte Ch(uint v, uint mask)
        {
            if (mask == 0) return 0;
            int shift = 0; while (((mask >> shift) & 1) == 0) shift++;
            uint m = mask >> shift; uint x = (v & mask) >> shift;
            return (byte)(x * 255 / m);
        }

        delegate void BlockFn(byte[] src, int off, byte[] px16);

        static void Blocks(byte[] d, int off, Img img, int bytes, BlockFn fn)
        {
            int bw = Math.Max(1, (img.W + 3) / 4), bh = Math.Max(1, (img.H + 3) / 4);
            if (off + (long)bw * bh * bytes > d.Length) throw new InvalidDataException("DDS-Datei ist zu kurz");
            Parallel.For(0, bh, by =>
            {
                var px = new byte[64];
                for (int bx = 0; bx < bw; bx++)
                {
                    fn(d, off + (by * bw + bx) * bytes, px);
                    for (int j = 0; j < 4; j++)
                    {
                        int y = by * 4 + j; if (y >= img.H) break;
                        for (int i = 0; i < 4; i++)
                        {
                            int x = bx * 4 + i; if (x >= img.W) break;
                            Buffer.BlockCopy(px, (j * 4 + i) * 4, img.Px, (y * img.W + x) * 4, 4);
                        }
                    }
                }
            });
        }

        static void C565(int c, out int r, out int g, out int b)
        {
            r = (c >> 11) & 31; g = (c >> 5) & 63; b = c & 31;
            r = (r << 3) | (r >> 2); g = (g << 2) | (g >> 4); b = (b << 3) | (b >> 2);
        }

        static void Color(byte[] s, int o, byte[] p, bool four)
        {
            int c0 = s[o] | (s[o + 1] << 8), c1 = s[o + 2] | (s[o + 3] << 8);
            int r0, g0, b0, r1, g1, b1;
            C565(c0, out r0, out g0, out b0); C565(c1, out r1, out g1, out b1);
            var pal = new int[16];
            pal[0] = r0; pal[1] = g0; pal[2] = b0; pal[3] = 255;
            pal[4] = r1; pal[5] = g1; pal[6] = b1; pal[7] = 255;
            if (four || c0 > c1)
            {
                pal[8] = (2 * r0 + r1) / 3; pal[9] = (2 * g0 + g1) / 3; pal[10] = (2 * b0 + b1) / 3; pal[11] = 255;
                pal[12] = (r0 + 2 * r1) / 3; pal[13] = (g0 + 2 * g1) / 3; pal[14] = (b0 + 2 * b1) / 3; pal[15] = 255;
            }
            else
            {
                pal[8] = (r0 + r1) / 2; pal[9] = (g0 + g1) / 2; pal[10] = (b0 + b1) / 2; pal[11] = 255;
                pal[12] = 0; pal[13] = 0; pal[14] = 0; pal[15] = 0;
            }
            uint idx = BitConverter.ToUInt32(s, o + 4);
            for (int i = 0; i < 16; i++)
            {
                int k = (int)((idx >> (2 * i)) & 3) * 4;
                p[i * 4] = (byte)pal[k]; p[i * 4 + 1] = (byte)pal[k + 1]; p[i * 4 + 2] = (byte)pal[k + 2]; p[i * 4 + 3] = (byte)pal[k + 3];
            }
        }

        static void Alpha4(byte[] s, int o, byte[] p)
        {
            for (int i = 0; i < 16; i++)
            {
                int v = (s[o + i / 2] >> ((i & 1) * 4)) & 15;
                p[i * 4 + 3] = (byte)(v * 17);
            }
        }

        static void Alpha8(byte[] s, int o, byte[] p, int ch)
        {
            int a0 = s[o], a1 = s[o + 1];
            var pal = new int[8];
            pal[0] = a0; pal[1] = a1;
            if (a0 > a1) for (int i = 1; i < 7; i++) pal[i + 1] = ((7 - i) * a0 + i * a1) / 7;
            else { for (int i = 1; i < 5; i++) pal[i + 1] = ((5 - i) * a0 + i * a1) / 5; pal[6] = 0; pal[7] = 255; }
            ulong bitsv = 0;
            for (int i = 0; i < 6; i++) bitsv |= (ulong)s[o + 2 + i] << (8 * i);
            for (int i = 0; i < 16; i++) p[i * 4 + ch] = (byte)pal[(int)((bitsv >> (3 * i)) & 7)];
        }
    }

    // ------------------------------------------------------------------ DDS schreiben
    public static class DdsWriter
    {
        static readonly float[] ToLin = new float[256];
        static DdsWriter()
        {
            for (int i = 0; i < 256; i++)
            {
                double c = i / 255.0;
                ToLin[i] = (float)(c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4));
            }
        }
        static byte ToSrgb(float l)
        {
            double c = l <= 0.0031308 ? l * 12.92 : 1.055 * Math.Pow(l, 1 / 2.4) - 0.055;
            int v = (int)Math.Round(c * 255); return (byte)(v < 0 ? 0 : v > 255 ? 255 : v);
        }

        public static Img Half(Img s, bool srgb)
        {
            int w = Math.Max(1, s.W / 2), h = Math.Max(1, s.H / 2);
            var o = new Img(w, h);
            Parallel.For(0, h, y =>
            {
                int y0 = Math.Min(s.H - 1, y * 2), y1 = Math.Min(s.H - 1, y * 2 + 1);
                for (int x = 0; x < w; x++)
                {
                    int x0 = Math.Min(s.W - 1, x * 2), x1 = Math.Min(s.W - 1, x * 2 + 1);
                    int a = (y0 * s.W + x0) * 4, b = (y0 * s.W + x1) * 4, c = (y1 * s.W + x0) * 4, e = (y1 * s.W + x1) * 4;
                    int t = (y * w + x) * 4;
                    for (int k = 0; k < 4; k++)
                    {
                        if (srgb && k < 3)
                            o.Px[t + k] = ToSrgb((ToLin[s.Px[a + k]] + ToLin[s.Px[b + k]] + ToLin[s.Px[c + k]] + ToLin[s.Px[e + k]]) * 0.25f);
                        else
                            o.Px[t + k] = (byte)((s.Px[a + k] + s.Px[b + k] + s.Px[c + k] + s.Px[e + k] + 2) / 4);
                    }
                }
            });
            return o;
        }

        public static byte[] Write(Img top, string four, bool srgb)
        {
            int blockBytes = four == "DXT1" || four == "ATI1" ? 8 : 16;
            var levels = new List<Img> { top };
            while (levels[levels.Count - 1].W > 1 || levels[levels.Count - 1].H > 1)
                levels.Add(Half(levels[levels.Count - 1], srgb));
            var ms = new MemoryStream();
            var bw = new BinaryWriter(ms);
            bw.Write(Encoding.ASCII.GetBytes("DDS "));
            bw.Write(124);
            bw.Write(0x1 | 0x2 | 0x4 | 0x1000 | 0x20000 | 0x80000);
            bw.Write(top.H); bw.Write(top.W);
            bw.Write(Math.Max(1, (top.W + 3) / 4) * Math.Max(1, (top.H + 3) / 4) * blockBytes);
            bw.Write(0); bw.Write(levels.Count);
            for (int i = 0; i < 11; i++) bw.Write(0);
            bw.Write(32); bw.Write(0x4); bw.Write(Encoding.ASCII.GetBytes(four));
            for (int i = 0; i < 5; i++) bw.Write(0);
            bw.Write(0x1000 | 0x400000 | 0x8);
            bw.Write(0); bw.Write(0); bw.Write(0); bw.Write(0);
            foreach (var lv in levels) bw.Write(EncodeLevel(lv, four, blockBytes));
            bw.Flush();
            return ms.ToArray();
        }

        static byte[] EncodeLevel(Img img, string four, int blockBytes)
        {
            int bwid = Math.Max(1, (img.W + 3) / 4), bhei = Math.Max(1, (img.H + 3) / 4);
            var outb = new byte[bwid * bhei * blockBytes];
            Parallel.For(0, bhei, by =>
            {
                var px = new byte[64];
                for (int bx = 0; bx < bwid; bx++)
                {
                    for (int j = 0; j < 4; j++)
                        for (int i = 0; i < 4; i++)
                        {
                            int x = Math.Min(img.W - 1, bx * 4 + i), y = Math.Min(img.H - 1, by * 4 + j);
                            Buffer.BlockCopy(img.Px, (y * img.W + x) * 4, px, (j * 4 + i) * 4, 4);
                        }
                    int o = (by * bwid + bx) * blockBytes;
                    if (four == "DXT1") Bc1.Encode(px, outb, o);
                    else if (four == "DXT5") { Bc4.Encode(px, 3, outb, o); Bc1.Encode(px, outb, o + 8); }
                    else if (four == "ATI2") { Bc4.Encode(px, 0, outb, o); Bc4.Encode(px, 1, outb, o + 8); }
                    else if (four == "ATI1") Bc4.Encode(px, 0, outb, o);
                    else throw new NotSupportedException(four);
                }
            });
            return outb;
        }
    }

    static class Bc4
    {
        public static void Encode(byte[] px, int ch, byte[] o, int off)
        {
            int mn = 255, mx = 0;
            for (int i = 0; i < 16; i++) { int v = px[i * 4 + ch]; if (v < mn) mn = v; if (v > mx) mx = v; }
            o[off] = (byte)mx; o[off + 1] = (byte)mn;
            ulong bits = 0;
            if (mx > mn)
            {
                var pal = new int[8];
                pal[0] = mx; pal[1] = mn;
                for (int i = 1; i < 7; i++) pal[i + 1] = ((7 - i) * mx + i * mn) / 7;
                for (int i = 0; i < 16; i++)
                {
                    int v = px[i * 4 + ch], best = 0, bd = int.MaxValue;
                    for (int k = 0; k < 8; k++) { int dd = Math.Abs(pal[k] - v); if (dd < bd) { bd = dd; best = k; } }
                    bits |= (ulong)best << (3 * i);
                }
            }
            for (int i = 0; i < 6; i++) o[off + 2 + i] = (byte)(bits >> (8 * i));
        }
    }

    static class Bc1
    {
        static int Q565(double r, double g, double b)
        {
            int R = (int)Math.Round(Clamp(r) * 31 / 255.0), G = (int)Math.Round(Clamp(g) * 63 / 255.0), B = (int)Math.Round(Clamp(b) * 31 / 255.0);
            return (R << 11) | (G << 5) | B;
        }
        static double Clamp(double v) { return v < 0 ? 0 : v > 255 ? 255 : v; }
        static void Expand(int c, int[] p, int at)
        {
            int r = (c >> 11) & 31, g = (c >> 5) & 63, b = c & 31;
            p[at] = (r << 3) | (r >> 2); p[at + 1] = (g << 2) | (g >> 4); p[at + 2] = (b << 3) | (b >> 2);
        }

        // Fehler und Indizes fuer zwei 565-Endpunkte (4-Farben-Modus, c0 > c1)
        static long Fit(byte[] px, int c0, int c1, out uint idx)
        {
            var p = new int[12];
            Expand(c0, p, 0); Expand(c1, p, 3);
            for (int k = 0; k < 3; k++) { p[6 + k] = (2 * p[k] + p[3 + k]) / 3; p[9 + k] = (p[k] + 2 * p[3 + k]) / 3; }
            idx = 0; long err = 0;
            for (int i = 0; i < 16; i++)
            {
                int r = px[i * 4], g = px[i * 4 + 1], b = px[i * 4 + 2];
                int best = 0; long bd = long.MaxValue;
                for (int k = 0; k < 4; k++)
                {
                    int dr = r - p[k * 3], dg = g - p[k * 3 + 1], db = b - p[k * 3 + 2];
                    long dd = 3L * dr * dr + 4L * dg * dg + 2L * db * db;
                    if (dd < bd) { bd = dd; best = k; }
                }
                err += bd;
                idx |= (uint)best << (2 * i);
            }
            return err;
        }

        static void Emit(byte[] o, int off, int c0, int c1, uint idx)
        {
            o[off] = (byte)c0; o[off + 1] = (byte)(c0 >> 8); o[off + 2] = (byte)c1; o[off + 3] = (byte)(c1 >> 8);
            o[off + 4] = (byte)idx; o[off + 5] = (byte)(idx >> 8); o[off + 6] = (byte)(idx >> 16); o[off + 7] = (byte)(idx >> 24);
        }

        static long Try(byte[] px, int c0, int c1, ref int bc0, ref int bc1, ref uint bidx, long besterr)
        {
            if (c0 == c1) return besterr;
            if (c0 < c1) { int t = c0; c0 = c1; c1 = t; }
            uint idx; long e = Fit(px, c0, c1, out idx);
            if (e < besterr) { bc0 = c0; bc1 = c1; bidx = idx; return e; }
            return besterr;
        }

        public static void Encode(byte[] px, byte[] o, int off)
        {
            double mr = 0, mg = 0, mb = 0;
            for (int i = 0; i < 16; i++) { mr += px[i * 4]; mg += px[i * 4 + 1]; mb += px[i * 4 + 2]; }
            mr /= 16; mg /= 16; mb /= 16;
            double crr = 0, crg = 0, crb = 0, cgg = 0, cgb = 0, cbb = 0;
            for (int i = 0; i < 16; i++)
            {
                double r = px[i * 4] - mr, g = px[i * 4 + 1] - mg, b = px[i * 4 + 2] - mb;
                crr += r * r; crg += r * g; crb += r * b; cgg += g * g; cgb += g * b; cbb += b * b;
            }
            if (crr + cgg + cbb < 1e-3)
            {
                // einfarbig: beide Endpunkte so waehlen, dass die Mischung die Farbe trifft
                int q = Q565(mr, mg, mb);
                int b0 = q, b1 = q; uint bi = 0; long be = long.MaxValue;
                for (int d = 1; d <= 2; d++)
                    be = Try(px, Q565(mr + 4 * d, mg + 2 * d, mb + 4 * d), Q565(mr - 4 * d, mg - 2 * d, mb - 4 * d), ref b0, ref b1, ref bi, be);
                // nur nehmen, wenn es genauer ist als die reine 565-Farbe
                var pq = new int[3]; Expand(q, pq, 0);
                long qe = 0;
                for (int i = 0; i < 16; i++)
                {
                    int dr = px[i * 4] - pq[0], dg = px[i * 4 + 1] - pq[1], db = px[i * 4 + 2] - pq[2];
                    qe += 3L * dr * dr + 4L * dg * dg + 2L * db * db;
                }
                if (be < qe) Emit(o, off, b0, b1, bi); else Emit(o, off, q, q, 0);
                return;
            }
            double ax = 1, ay = 1, az = 1;
            for (int it = 0; it < 8; it++)
            {
                double nx = crr * ax + crg * ay + crb * az, ny = crg * ax + cgg * ay + cgb * az, nz = crb * ax + cgb * ay + cbb * az;
                double n = Math.Sqrt(nx * nx + ny * ny + nz * nz); if (n < 1e-12) break;
                ax = nx / n; ay = ny / n; az = nz / n;
            }
            double mn = double.MaxValue, mx = double.MinValue;
            for (int i = 0; i < 16; i++)
            {
                double t = (px[i * 4] - mr) * ax + (px[i * 4 + 1] - mg) * ay + (px[i * 4 + 2] - mb) * az;
                if (t < mn) mn = t; if (t > mx) mx = t;
            }
            double inset = (mx - mn) / 16.0;
            mx -= inset; mn += inset;
            int e0 = Q565(mr + ax * mx, mg + ay * mx, mb + az * mx), e1 = Q565(mr + ax * mn, mg + ay * mn, mb + az * mn);
            int B0 = e0, B1 = e1; uint BI = 0; long BE = long.MaxValue;
            BE = Try(px, e0, e1, ref B0, ref B1, ref BI, BE);
            // Verfeinerung: Endpunkte per kleinster Quadrate aus den Indizes
            for (int pass = 0; pass < 2 && BE != long.MaxValue; pass++)
            {
                double a2 = 0, b2 = 0, ab = 0; double[] ax2 = new double[3], bx2 = new double[3];
                for (int i = 0; i < 16; i++)
                {
                    int k = (int)((BI >> (2 * i)) & 3);
                    double w = k == 0 ? 1 : k == 1 ? 0 : k == 2 ? 2.0 / 3 : 1.0 / 3;
                    double v = 1 - w;
                    a2 += w * w; b2 += v * v; ab += w * v;
                    for (int c = 0; c < 3; c++) { ax2[c] += w * px[i * 4 + c]; bx2[c] += v * px[i * 4 + c]; }
                }
                double det = a2 * b2 - ab * ab;
                if (Math.Abs(det) < 1e-9) break;
                var A = new double[3]; var Bv = new double[3];
                for (int c = 0; c < 3; c++) { A[c] = (ax2[c] * b2 - bx2[c] * ab) / det; Bv[c] = (bx2[c] * a2 - ax2[c] * ab) / det; }
                BE = Try(px, Q565(A[0], A[1], A[2]), Q565(Bv[0], Bv[1], Bv[2]), ref B0, ref B1, ref BI, BE);
            }
            if (BE == long.MaxValue) { int q = Q565(mr, mg, mb); Emit(o, off, q, q, 0); return; }
            Emit(o, off, B0, B1, BI);
        }
    }

    // ------------------------------------------------------------------ TGA
    public static class Tga
    {
        public static byte[] Write(Img img)
        {
            var o = new byte[18 + img.W * img.H * 4];
            o[2] = 2; o[12] = (byte)img.W; o[13] = (byte)(img.W >> 8); o[14] = (byte)img.H; o[15] = (byte)(img.H >> 8);
            o[16] = 32; o[17] = 0x28;
            for (int i = 0; i < img.W * img.H; i++)
            {
                o[18 + i * 4] = img.Px[i * 4 + 2]; o[19 + i * 4] = img.Px[i * 4 + 1];
                o[20 + i * 4] = img.Px[i * 4]; o[21 + i * 4] = img.Px[i * 4 + 3];
            }
            return o;
        }

        public static Img Read(byte[] d)
        {
            int idLen = d[0], cmap = d[1], type = d[2];
            int w = d[12] | (d[13] << 8), h = d[14] | (d[15] << 8), bpp = d[16], desc = d[17];
            if (cmap != 0 || (type != 2 && type != 10 && type != 3 && type != 11) || (bpp != 24 && bpp != 32 && bpp != 8))
                throw new InvalidDataException("TGA-Variante wird nicht unterstuetzt");
            int bytes = bpp / 8, p = 18 + idLen;
            int cmLen = (d[5] | (d[6] << 8)) * ((d[7] + 7) / 8); p += cmLen;
            var raw = new byte[w * h * bytes];
            if (type == 2 || type == 3) Buffer.BlockCopy(d, p, raw, 0, raw.Length);
            else
            {
                int q = 0;
                while (q < raw.Length)
                {
                    int hdr = d[p++], n = (hdr & 127) + 1;
                    if ((hdr & 128) != 0) { for (int i = 0; i < n && q < raw.Length; i++) { Buffer.BlockCopy(d, p, raw, q, bytes); q += bytes; } p += bytes; }
                    else { int len = Math.Min(n * bytes, raw.Length - q); Buffer.BlockCopy(d, p, raw, q, len); q += len; p += n * bytes; }
                }
            }
            var img = new Img(w, h);
            bool top = (desc & 0x20) != 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int s = ((top ? y : h - 1 - y) * w + x) * bytes, t = (y * w + x) * 4;
                    if (bytes == 1) { img.Px[t] = img.Px[t + 1] = img.Px[t + 2] = raw[s]; img.Px[t + 3] = 255; }
                    else { img.Px[t] = raw[s + 2]; img.Px[t + 1] = raw[s + 1]; img.Px[t + 2] = raw[s]; img.Px[t + 3] = bytes == 4 ? raw[s + 3] : (byte)255; }
                }
            return img;
        }
    }

    // ------------------------------------------------------------------ Zuordnungstabelle
    // Version 1: je Texel eine Stelle (u, t) im alten Skin.
    // Version 2: je Texel zwei Stellen + Mischgewicht (Projektion aus zwei Ansichten).
    public sealed class Lut
    {
        public int Size, Version;
        public bool IsPlaceholder;
        public ushort[] U, T, U2, T2;
        public byte[] Wt;

        public static Lut Load(Stream s)
        {
            var hdr = new byte[12];
            if (s.Read(hdr, 0, 12) != 12 || Encoding.ASCII.GetString(hdr, 0, 4) != "SSLT")
                throw new InvalidDataException("Zuordnungstabelle ist beschaedigt");
            var l = new Lut();
            l.Version = BitConverter.ToUInt16(hdr, 4);
            l.Size = BitConverter.ToUInt16(hdr, 6);
            l.IsPlaceholder = (BitConverter.ToUInt16(hdr, 8) & 1) != 0;
            if (l.Version != 1 && l.Version != 2) throw new InvalidDataException("Unbekannte Zuordnungs-Version " + l.Version);
            int n = l.Size * l.Size, planes = l.Version == 1 ? 2 : 4;
            var raw = new byte[n * 2 * planes + (l.Version == 2 ? n : 0)];
            using (var z = new DeflateStream(s, CompressionMode.Decompress))
            {
                int got = 0, r;
                while (got < raw.Length && (r = z.Read(raw, got, raw.Length - got)) > 0) got += r;
                if (got != raw.Length) throw new InvalidDataException("Zuordnungstabelle ist unvollstaendig");
            }
            var arr = new ushort[planes][];
            for (int p = 0; p < planes; p++) arr[p] = new ushort[n];
            int size = l.Size;
            if (l.Version == 2) l.Wt = new byte[n];
            Parallel.For(0, size, y =>
            {
                for (int p = 0; p < planes; p++)
                {
                    int acc = 0, baseOff = p * n * 2;
                    for (int x = 0; x < size; x++)
                    {
                        int i = y * size + x;
                        acc = (acc + BitConverter.ToUInt16(raw, baseOff + i * 2)) & 0xFFFF;
                        arr[p][i] = (ushort)acc;
                    }
                }
                if (l.Wt != null)
                {
                    int acc = 0, baseOff = planes * n * 2;
                    for (int x = 0; x < size; x++)
                    {
                        int i = y * size + x;
                        acc = (acc + raw[baseOff + i]) & 0xFF;
                        l.Wt[i] = (byte)acc;
                    }
                }
            });
            l.U = arr[0]; l.T = arr[1];
            if (planes == 4) { l.U2 = arr[2]; l.T2 = arr[3]; }
            return l;
        }

        static void Sample(Img src, ushort u, ushort t, double[] c)
        {
            int W = src.W, H = src.H;
            double fx = u / 65536.0 * W - 0.5, fy = t / 65536.0 * H - 0.5;
            int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
            double ax = fx - x0, ay = fy - y0;
            int xa = ((x0 % W) + W) % W, xb = (xa + 1) % W, ya = ((y0 % H) + H) % H, yb = (ya + 1) % H;
            int p00 = (ya * W + xa) * 4, p10 = (ya * W + xb) * 4, p01 = (yb * W + xa) * 4, p11 = (yb * W + xb) * 4;
            for (int k = 0; k < 4; k++)
                c[k] = (src.Px[p00 + k] * (1 - ax) + src.Px[p10 + k] * ax) * (1 - ay)
                     + (src.Px[p01 + k] * (1 - ax) + src.Px[p11 + k] * ax) * ay;
        }

        public Img Apply(Img src)
        {
            int size = Size;
            var o = new Img(size, size);
            Parallel.For(0, size, y =>
            {
                var c1 = new double[4]; var c2 = new double[4];
                for (int x = 0; x < size; x++)
                {
                    int i = y * size + x;
                    Sample(src, U[i], T[i], c1);
                    double w = 1;
                    if (Wt != null && Wt[i] < 255)
                    {
                        w = Wt[i] / 255.0;
                        Sample(src, U2[i], T2[i], c2);
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        double v = w >= 1 ? c1[k] : c1[k] * w + c2[k] * (1 - w);
                        o.Px[i * 4 + k] = (byte)(v < 0 ? 0 : v > 255 ? 255 : v + 0.5);
                    }
                }
            });
            return o;
        }
    }

    // ------------------------------------------------------------------ Skins
    public enum SkinKind { Unknown, StadiumCar, CarSport }
    public enum Target { TM2020, TMNF, TM2 }

    public sealed class SkinInfo
    {
        public string Path, Name;
        public string DiffuseEntry, IconEntry;   // DiffuseEntry: Diffuse.dds (StadiumCar) bzw. Skin_B.dds (CarSport)
        public SkinKind Kind;
        public bool CustomModel;
        public string ModelEntry;     // TMNF-Modell (MainBodyHigh.Solid.Gbx / MainBody.Solid.Gbx)
        public bool Portable;         // eigenes TMNF-Modell, das nach TM2020 umgebaut werden kann
        public bool Package;          // bekanntes Modell-Paket (Auto des anderen Spiels)
        public string PackageTitle;
        public string Problem;
        public int TexW, TexH;
        public Img Icon;
    }

    public sealed class Options
    {
        public double Roughness = 0.35, Metal = 0.0;
        public bool RoughFromAlpha;
        public int IconSize = 128;
        public byte StadiumAlpha = 120;   // Alpha der TMNF/TM2-Diffuse (Glanzmaske)
        public bool OldCar;               // Ziel TM2020: altes StadiumCar-Modell statt CarSport
    }

    public static class Converter
    {
        // Fuer PNG/JPG-Icons; setzt die Oberflaeche (WPF).
        public static Func<byte[], Img> ExtraDecoder;
        // Wenn gesetzt, wird das Garagen-Icon aus dieser CarSport-Vorlage erzeugt.
        public static IconTemplate Icon;
        // Zuordnungen und Icon-Vorlage fuer die Gegenrichtung (CarSport -> StadiumCar)
        public static Lut StToCs, CsToSt;
        public static IconTemplate IconSt;

        static string Base(string n) { int i = n.LastIndexOfAny(new[] { '/', '\\' }); return i >= 0 ? n.Substring(i + 1) : n; }

        public static Img DecodeAny(string name, byte[] data)
        {
            string ext = System.IO.Path.GetExtension(name).ToLowerInvariant();
            if (ext == ".dds") return Dds.Read(data);
            if (ext == ".tga") return Tga.Read(data);
            if (ExtraDecoder != null) return ExtraDecoder(data);
            throw new InvalidDataException("Bildformat " + ext + " wird nicht unterstuetzt");
        }

        public static SkinInfo Inspect(string zipPath, bool loadIcon)
        {
            var si = new SkinInfo { Path = zipPath, Name = System.IO.Path.GetFileNameWithoutExtension(zipPath) };
            try
            {
                using (var z = ZipFile.OpenRead(zipPath))
                {
                    string st = null, cs = null;
                    foreach (var e in z.Entries)
                    {
                        string b = Base(e.FullName).ToLowerInvariant();
                        if (b.Length == 0) continue;
                        if (b == "diffuse.dds" || b == "diffuse.tga") st = st ?? e.FullName;
                        else if (b == "skin_b.dds") cs = cs ?? e.FullName;
                        else if (b.StartsWith("icon.")) si.IconEntry = si.IconEntry ?? e.FullName;
                        else if (b.EndsWith(".gbx"))
                        {
                            si.CustomModel = true;
                            if (b == "mainbodyhigh.solid.gbx") si.ModelEntry = e.FullName;
                            else if (b == "mainbody.solid.gbx" && si.ModelEntry == null) si.ModelEntry = e.FullName;
                        }
                    }
                    if (cs != null) { si.Kind = SkinKind.CarSport; si.DiffuseEntry = cs; }
                    else if (st != null) { si.Kind = SkinKind.StadiumCar; si.DiffuseEntry = st; }
                    if (si.CustomModel) Recognize(z, si);
                    si.Portable = si.CustomModel && si.ModelEntry != null;
                    if (si.DiffuseEntry == null) { if (!si.Portable) si.Problem = "noDiffuse"; }
                    else
                    {
                        var de = z.GetEntry(si.DiffuseEntry);
                        var head = new byte[128];
                        using (var s = de.Open()) { int got = 0, r; while (got < 128 && (r = s.Read(head, got, 128 - got)) > 0) got += r; }
                        if (head[0] == 'D' && head[1] == 'D' && head[2] == 'S') { si.TexH = BitConverter.ToInt32(head, 12); si.TexW = BitConverter.ToInt32(head, 16); }
                    }
                    if (loadIcon)
                    {
                        try
                        {
                            if (si.IconEntry != null) si.Icon = DecodeAny(si.IconEntry, ReadEntry(z, si.IconEntry));
                        }
                        catch { si.Icon = null; }
                    }
                }
            }
            catch (Exception ex) { si.Problem = "badZip"; System.Diagnostics.Debug.WriteLine(ex); }
            return si;
        }

        // Bekannte Modelle: das Auto des einen Spiels als eigenes Modell im anderen
        sealed class KnownModel { public string Entry, Sha1, Paint, Title; public long Size; public SkinKind Car; }
        static readonly KnownModel[] Known =
        {
            new KnownModel { Entry = "mainbodyhigh.solid.gbx", Size = 3250857, Sha1 = "28d0ad4bffd11e0e51aad1202cbd50519724f938", Car = SkinKind.CarSport, Paint = "diffuse.dds", Title = "CarSport (JustSpeeding)" },
            new KnownModel { Entry = "model.pack.gbx", Size = 24775880, Sha1 = "624f4bc04a08fac4b18a1b4c18bc220af65c83fc", Car = SkinKind.CarSport, Paint = "skindiffuse.dds", Title = "CarSport (JustSpeeding)" },
            new KnownModel { Entry = "mainbody.mesh.gbx", Size = 2787390, Sha1 = "90964a30e237bc484100551b9b19ae367199f477", Car = SkinKind.StadiumCar, Paint = "skin_d.dds", Title = "StadiumCar (bmx22c & DRUNUB)" },
            new KnownModel { Entry = "mainbody.mesh.gbx", Size = 2501719, Sha1 = "10a9c080b5e99b346df3867489c0697b45cd4fc4", Car = SkinKind.StadiumCar, Paint = "skin_b.dds", Title = "StadiumCar Mk II (||SQ)" },
        };

        static void Recognize(ZipArchive z, SkinInfo si)
        {
            foreach (var e in z.Entries)
            {
                string b = Base(e.FullName).ToLowerInvariant();
                foreach (var km in Known)
                {
                    if (b != km.Entry || e.Length != km.Size) continue;
                    string h;
                    using (var s = e.Open())
                    using (var sha = System.Security.Cryptography.SHA1.Create())
                        h = BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "").ToLowerInvariant();
                    if (h != km.Sha1) continue;
                    var paint = z.Entries.FirstOrDefault(x => Base(x.FullName).ToLowerInvariant() == km.Paint);
                    if (paint == null) continue;
                    si.Kind = km.Car; si.DiffuseEntry = paint.FullName; si.CustomModel = false; si.Package = true; si.PackageTitle = km.Title;
                    return;
                }
            }
        }

        static byte[] ReadEntry(ZipArchive z, string name)
        {
            using (var s = z.GetEntry(name).Open())
            using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
        }

        public static Img Resize(Img s, int w, int h)
        {
            var o = new Img(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // Flaechenmittel (Verkleinern) bzw. bilinear (Vergroessern)
                    double sx0 = (double)x * s.W / w, sx1 = (double)(x + 1) * s.W / w;
                    double sy0 = (double)y * s.H / h, sy1 = (double)(y + 1) * s.H / h;
                    int ix0 = (int)sx0, ix1 = Math.Max(ix0 + 1, (int)Math.Ceiling(sx1)), iy0 = (int)sy0, iy1 = Math.Max(iy0 + 1, (int)Math.Ceiling(sy1));
                    double[] acc = new double[4]; int n = 0;
                    for (int yy = iy0; yy < iy1 && yy < s.H; yy++)
                        for (int xx = ix0; xx < ix1 && xx < s.W; xx++)
                        { int p = (yy * s.W + xx) * 4; for (int c = 0; c < 4; c++) acc[c] += s.Px[p + c]; n++; }
                    for (int c = 0; c < 4; c++) o.Px[(y * w + x) * 4 + c] = (byte)(acc[c] / Math.Max(1, n) + 0.5);
                }
            return o;
        }

        static Img MakeIcon(Img src, int size)
        {
            int s = Math.Min(src.W, src.H);
            var sq = new Img(s, s);
            int ox = (src.W - s) / 2, oy = (src.H - s) / 2;
            for (int y = 0; y < s; y++) Buffer.BlockCopy(src.Px, ((y + oy) * src.W + ox) * 4, sq.Px, y * s * 4, s * 4);
            var r = Resize(sq, size, size);
            for (int i = 0; i < size * size; i++) r.Px[i * 4 + 3] = 255;
            return r;
        }

        static void WriteZip(string outZip, IEnumerable<KeyValuePair<string, byte[]>> files)
        {
            string dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(outZip));
            Directory.CreateDirectory(dir);
            string tmp = outZip + ".tmp";
            using (var fs = new FileStream(tmp, FileMode.Create))
            using (var z = new ZipArchive(fs, ZipArchiveMode.Create))
                foreach (var kv in files)
                {
                    var e = z.CreateEntry(kv.Key, CompressionLevel.Optimal);
                    using (var s = e.Open()) s.Write(kv.Value, 0, kv.Value.Length);
                }
            if (File.Exists(outZip)) File.Delete(outZip);
            File.Move(tmp, outZip);
        }

        static KeyValuePair<string, byte[]> KV(string k, byte[] v) { return new KeyValuePair<string, byte[]>(k, v); }

        // ---------------- Pakete: Auto des einen Spiels als eigenes Modell im anderen Spiel
        public sealed class PackageSpec
        {
            public string Asset, Title;       // ManiaPark-Asset und Name
            public string[] Paint;            // Eintraege, die die Lackierung tragen
            public string Icon;               // Name des Icons im Paket
            public bool IconTga;
            public int IconSize;
            public byte[] Bg;
            public SkinKind Car;              // Auto des Pakets (Layout der Lackierung)
        }

        public static readonly Dictionary<string, string> PackagePaths = new Dictionary<string, string>();

        public static PackageSpec SpecFor(Target t, SkinKind car)
        {
            if (t == Target.TM2020 && car == SkinKind.StadiumCar)
                return new PackageSpec { Asset = "KgB9OyDQqkWYv8Hi7peZyg", Title = "TMNF USA Skin (for TM2020) – bmx22c & DRUNUB", Paint = new[] { "Skin_D.dds" }, Icon = "Icon.tga", IconTga = true, IconSize = 256, Bg = new byte[] { 27, 30, 36 }, Car = SkinKind.StadiumCar };
            if (t == Target.TMNF && car == SkinKind.CarSport)
                return new PackageSpec { Asset = "SbqI8wPZlkejzrBt3D0F_A", Title = "CarSport (TMUF) – JustSpeeding", Paint = new[] { "Diffuse.dds" }, Icon = "Icon.dds", IconSize = 256, Bg = new byte[] { 0, 0, 0 }, Car = SkinKind.CarSport };
            if (t == Target.TM2 && car == SkinKind.CarSport)
                return new PackageSpec { Asset = "uYFhzWtO50mlHcnoF3RlpA", Title = "CarSport (TM2) – JustSpeeding", Paint = new[] { "SkinDiffuse.dds", "Diffuse.dds" }, Icon = "Icon.dds", IconSize = 256, Bg = new byte[] { 0, 0, 0 }, Car = SkinKind.CarSport };
            return null;
        }

        public static SkinKind NativeCar(Target t) { return t == Target.TM2020 ? SkinKind.CarSport : SkinKind.StadiumCar; }

        // Kann dieser Skin in Spiel+Auto? null = ja, sonst Grund
        public static string CannotConvert(SkinInfo si, Target target, SkinKind car)
        {
            if (si.Problem != null) return si.Problem;
            if (si.CustomModel || si.Kind == SkinKind.Unknown) return "custom";
            if (si.Kind == SkinKind.StadiumCar && car == SkinKind.CarSport && StToCs == null) return "noLut";
            if (si.Kind == SkinKind.CarSport && car == SkinKind.StadiumCar && CsToSt == null) return "noLut";
            var spec = SpecFor(target, car);
            if (spec != null && (!PackagePaths.ContainsKey(spec.Asset) || !File.Exists(PackagePaths[spec.Asset]))) return "noPackage";
            return null;
        }

        public static string CannotConvert(SkinInfo si, Target target) { return CannotConvert(si, target, NativeCar(target)); }

        static bool IsLegacyDds(byte[] raw)
        {
            if (raw.Length <= 128 || raw[0] != 'D' || raw[1] != 'D' || raw[2] != 'S') return false;
            string four = Encoding.ASCII.GetString(raw, 84, 4);
            return four == "DXT5" || four == "DXT3";
        }

        // Lackierung im Layout von 'car'. raw = Originaldatei, falls sie unveraendert passt.
        static Img Paint(SkinInfo si, SkinKind car, Options opt, out byte[] raw, Action<double, string> report)
        {
            byte[] src;
            using (var z = ZipFile.OpenRead(si.Path)) src = ReadEntry(z, si.DiffuseEntry);
            var img = DecodeAny(si.DiffuseEntry, src);
            report?.Invoke(0.15, si.Kind == car ? "copy" : "map");
            raw = null;
            if (si.Kind == car)
            {
                if (car == SkinKind.StadiumCar || si.Package) raw = IsLegacyDds(src) ? src : null;
                if (car == SkinKind.CarSport && !si.Package)
                    for (int i = 0; i < img.W * img.H; i++) img.Px[i * 4 + 3] = opt.StadiumAlpha;   // TM2020-Skin_B hat kein sinnvolles Alpha
            }
            else if (si.Kind == SkinKind.StadiumCar) img = StToCs.Apply(img);
            else
            {
                img = CsToSt.Apply(img);
                for (int i = 0; i < img.W * img.H; i++) img.Px[i * 4 + 3] = opt.StadiumAlpha;
            }
            // leerer Alpha-Kanal (im Spiel gemalt) -> Glanzwert
            long asum = 0; int n = img.W * img.H;
            for (int i = 0; i < n; i++) asum += img.Px[i * 4 + 3];
            if (asum < 8L * n) { for (int i = 0; i < n; i++) img.Px[i * 4 + 3] = opt.StadiumAlpha; raw = null; }
            return img;
        }

        static Img Cap(Img img, int max)
        {
            if (img.W <= max && img.H <= max) return img;
            double f = (double)max / Math.Max(img.W, img.H);
            return Resize(img, Math.Max(1, (int)(img.W * f)), Math.Max(1, (int)(img.H * f)));
        }

        static Img IconFor(SkinKind car, Img paint, byte[] bg, int size)
        {
            IconTemplate t = car == SkinKind.StadiumCar ? IconSt : Icon;
            Img ic = t != null ? t.Compose(paint, bg) : MakeIcon(paint, size);
            if (ic.W != size) ic = Resize(ic, size, size);
            for (int i = 0; i < ic.W * ic.H; i++) ic.Px[i * 4 + 3] = 255;
            return ic;
        }

        // Konvertiert einen Skin in Zielspiel + Auto. Gibt die Groesse der Ausgabe-Zip zurueck.
        // report(Fortschritt 0..1, Schritt): read, copy, map, encode, icon, pack, done
        public static long Convert(SkinInfo si, Target target, SkinKind car, string outZip, Options opt, Action<double, string> report = null)
        {
            string why = CannotConvert(si, target, car);
            if (why != null) throw new InvalidOperationException(why);
            report?.Invoke(0.03, "read");
            byte[] raw;
            var paint = Paint(si, car, opt, out raw, report);
            report?.Invoke(0.38, "encode");
            var spec = SpecFor(target, car);
            if (spec != null) WritePackage(spec, paint, raw, outZip, report);
            else if (target == Target.TM2020) WriteTm2020Native(paint, outZip, opt, report);
            else WriteStadiumNative(si, paint, raw, target, outZip, report);
            report?.Invoke(1.0, "done");
            return new FileInfo(outZip).Length;
        }

        // altes API: Ziel mit Standard-Auto (bzw. OldCar fuer TM2020)
        public static long Convert(SkinInfo si, Target target, string outZip, Options opt, Action<double> progress = null)
        {
            var car = target == Target.TM2020 && opt.OldCar ? SkinKind.StadiumCar : NativeCar(target);
            if (target == Target.TM2020 && car == SkinKind.CarSport && si.Kind == SkinKind.CarSport && !si.Package)
            { CopyFile(si.Path, outZip); return new FileInfo(outZip).Length; }
            return Convert(si, target, car, outZip, opt, progress == null ? null : (Action<double, string>)((p, st) => progress(p)));
        }

        static void WritePackage(PackageSpec spec, Img paint, byte[] raw, string outZip, Action<double, string> report)
        {
            if (raw == null || paint.W > 2048) { paint = Cap(paint, 2048); raw = DdsWriter.Write(paint, "DXT5", true); }
            report?.Invoke(0.68, "icon");
            var ic = IconFor(spec.Car, paint, spec.Bg, spec.IconSize);
            report?.Invoke(0.8, "pack");
            var files = new List<KeyValuePair<string, byte[]>>();
            var paintNames = new HashSet<string>(spec.Paint, StringComparer.OrdinalIgnoreCase);
            using (var bz = ZipFile.OpenRead(PackagePaths[spec.Asset]))
                foreach (var e in bz.Entries)
                {
                    string b = Base(e.FullName);
                    string low = b.ToLowerInvariant();
                    if (b.Length == 0 || paintNames.Contains(b) || low.StartsWith("icon.") || low.EndsWith(".txt")) continue;
                    files.Add(KV(b, ReadEntry(bz, e.FullName)));
                }
            foreach (var p in spec.Paint) files.Add(KV(p, raw));
            files.Add(KV(spec.Icon, spec.IconTga ? Tga.Write(ic) : DdsWriter.Write(ic, "DXT1", true)));
            WriteZip(outZip, files);
        }

        static void WriteStadiumNative(SkinInfo si, Img paint, byte[] raw, Target target, string outZip, Action<double, string> report)
        {
            if (raw == null || paint.W > 2048) { paint = Cap(paint, 2048); raw = DdsWriter.Write(paint, "DXT5", true); }
            report?.Invoke(0.7, "icon");
            var files = new List<KeyValuePair<string, byte[]>> { KV("Diffuse.dds", raw) };
            byte[] icon = null;
            if (si.Kind == SkinKind.StadiumCar && !si.Package && si.IconEntry != null)
                using (var z = ZipFile.OpenRead(si.Path)) { icon = ReadEntry(z, si.IconEntry); files.Add(KV("Icon" + System.IO.Path.GetExtension(si.IconEntry), icon)); }
            if (icon == null)
            {
                var ic = IconFor(SkinKind.StadiumCar, paint, new byte[] { 0, 0, 0 }, target == Target.TMNF ? 128 : 512);
                files.Add(KV("Icon.dds", DdsWriter.Write(ic, "DXT1", true)));
            }
            report?.Invoke(0.88, "pack");
            WriteZip(outZip, files);
        }

        static void WriteTm2020Native(Img b, string outZip, Options opt, Action<double, string> report)
        {
            var r = new Img(b.W, b.H);
            byte rough = (byte)Math.Round(Math.Max(0, Math.Min(1, opt.Roughness)) * 255);
            byte metal = (byte)Math.Round(Math.Max(0, Math.Min(1, opt.Metal)) * 255);
            var bb = new Img(b.W, b.H);
            for (int i = 0; i < b.W * b.H; i++)
            {
                byte rr = rough;
                if (opt.RoughFromAlpha)
                {
                    double a = b.Px[i * 4 + 3] / 255.0;
                    rr = (byte)Math.Round((opt.Roughness + (0.12 - opt.Roughness) * a) * 255);
                }
                r.Px[i * 4] = rr; r.Px[i * 4 + 1] = metal; r.Px[i * 4 + 2] = 0; r.Px[i * 4 + 3] = 255;
                bb.Px[i * 4] = b.Px[i * 4]; bb.Px[i * 4 + 1] = b.Px[i * 4 + 1]; bb.Px[i * 4 + 2] = b.Px[i * 4 + 2]; bb.Px[i * 4 + 3] = 255;
            }
            var skinB = DdsWriter.Write(bb, "DXT1", true);
            report?.Invoke(0.62, "encode");
            var skinR = DdsWriter.Write(r, "ATI2", false);
            report?.Invoke(0.78, "icon");
            var ic = IconFor(SkinKind.CarSport, bb, null, opt.IconSize);
            report?.Invoke(0.9, "pack");
            WriteZip(outZip, new[] { KV("Skin_B.dds", skinB), KV("Skin_R.dds", skinR), KV("Icon.tga", Tga.Write(ic)) });
        }

        static void CopyFile(string src, string dst)
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(dst)));
            if (!string.Equals(System.IO.Path.GetFullPath(src), System.IO.Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase))
                File.Copy(src, dst, true);
        }

        // Konvertiert einen StadiumCar-Skin mit der gegebenen Zuordnung nach TM2020 (CarSport).
        public static long Convert(SkinInfo si, string outZip, Lut lut, Options opt, Action<double> progress = null)
        {
            Img d;
            using (var z = ZipFile.OpenRead(si.Path)) d = DecodeAny(si.DiffuseEntry, ReadEntry(z, si.DiffuseEntry));
            var b = lut.Apply(d);
            WriteTm2020Native(b, outZip, opt, progress == null ? null : (Action<double, string>)((p, st) => progress(p)));
            return new FileInfo(outZip).Length;
        }
    }
}

namespace SecondSkin
{
    // Vorgerenderte CarSport-Ansicht: Licht/Schatten fertig, die Lackierung wird eingesetzt.
    public sealed class IconTemplate
    {
        public int Size;
        ushort[] O, S, UV;
        byte[] Bg = new byte[3];
        static readonly double[] ToLin = new double[256];
        static IconTemplate()
        {
            for (int i = 0; i < 256; i++) { double c = i / 255.0; ToLin[i] = c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); }
        }

        public static IconTemplate Load(Stream s)
        {
            var hdr = new byte[8];
            if (s.Read(hdr, 0, 8) != 8 || Encoding.ASCII.GetString(hdr, 0, 4) != "SSIC") throw new InvalidDataException("Icon-Vorlage beschaedigt");
            var t = new IconTemplate { Size = BitConverter.ToUInt16(hdr, 6) };
            int n = t.Size * t.Size;
            var raw = new byte[n * 8 + n * 8 + n * 4 + 3];
            using (var z = new DeflateStream(s, CompressionMode.Decompress))
            {
                int got = 0, r;
                while (got < raw.Length && (r = z.Read(raw, got, raw.Length - got)) > 0) got += r;
                if (got != raw.Length) throw new InvalidDataException("Icon-Vorlage unvollstaendig");
            }
            t.O = new ushort[n * 4]; t.S = new ushort[n * 4]; t.UV = new ushort[n * 2];
            Buffer.BlockCopy(raw, 0, t.O, 0, n * 8);
            Buffer.BlockCopy(raw, n * 8, t.S, 0, n * 8);
            Buffer.BlockCopy(raw, n * 16, t.UV, 0, n * 4);
            Buffer.BlockCopy(raw, n * 20, t.Bg, 0, 3);
            return t;
        }

        static byte Srgb(double l)
        {
            if (l < 0) l = 0;
            double c = l <= 0.0031308 ? l * 12.92 : 1.055 * Math.Pow(l, 1 / 2.4) - 0.055;
            int v = (int)Math.Round(c * 255); return (byte)(v < 0 ? 0 : v > 255 ? 255 : v);
        }

        public Img Compose(Img skin) { return Compose(skin, null); }

        public Img Compose(Img skin, byte[] bgOverride)
        {
            int n = Size * Size, W = skin.W, H = skin.H;
            var o = new Img(Size, Size);
            var bgc = bgOverride ?? Bg;
            double[] bg = { ToLin[bgc[0]], ToLin[bgc[1]], ToLin[bgc[2]] };
            for (int i = 0; i < n; i++)
            {
                double oa = O[i * 4 + 3] / 65535.0, sa = S[i * 4 + 3] / 4096.0;
                double[] sk = new double[3];
                if (sa > 0)
                {
                    double fx = UV[i * 2] / 65536.0 * W - 0.5, fy = UV[i * 2 + 1] / 65536.0 * H - 0.5;
                    int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
                    double ax = fx - x0, ay = fy - y0;
                    int xa = ((x0 % W) + W) % W, xb = (xa + 1) % W, ya = ((y0 % H) + H) % H, yb = (ya + 1) % H;
                    for (int k = 0; k < 3; k++)
                        sk[k] = (ToLin[skin.Px[(ya * W + xa) * 4 + k]] * (1 - ax) + ToLin[skin.Px[(ya * W + xb) * 4 + k]] * ax) * (1 - ay)
                              + (ToLin[skin.Px[(yb * W + xa) * 4 + k]] * (1 - ax) + ToLin[skin.Px[(yb * W + xb) * 4 + k]] * ax) * ay;
                }
                double cover = Math.Min(1.0, oa + sa);
                for (int k = 0; k < 3; k++)
                {
                    // Lack-Schattierung wurde mit grauem Lack (0.8) gerendert
                    double v = O[i * 4 + k] / 65535.0 + sk[k] / 0.8 * (S[i * 4 + k] / 4096.0) + bg[k] * (1 - cover);
                    o.Px[i * 4 + k] = Srgb(v);
                }
                o.Px[i * 4 + 3] = 255;
            }
            return o;
        }
    }
}
