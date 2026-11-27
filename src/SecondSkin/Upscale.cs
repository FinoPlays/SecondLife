// KI-Hochrechnen von Texturen: Real-ESRGAN "realesr-general-x4v3" (SRVGGNetCompact, BSD-3-Clause, Xintao Wang u. a.),
// Gewichte 20 % general / 80 % wdn gemischt (milde Entrauschung). Rechnet x4 und verkleinert auf x2 (2x2-Mittel).
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace SecondSkin
{
    public sealed class Upscaler
    {
        sealed class Layer { public bool Conv; public int Cin, Cout; public float[] W, B, A; }

        readonly List<Layer> layers = new List<Layer>();
        public static bool Simd { get { return Vector.IsHardwareAccelerated; } }

        public static Upscaler Load(Stream s)
        {
            var head = new byte[10];
            if (s.Read(head, 0, 10) != 10 || head[0] != 'S' || head[1] != 'S' || head[2] != 'U' || head[3] != 'P') throw new InvalidDataException("Upscaler-Daten ungültig");
            var u = new Upscaler();
            using (var z = new DeflateStream(s, CompressionMode.Decompress))
            using (var br = new BinaryReader(z))
            {
                while (true)
                {
                    int kind;
                    try { kind = br.ReadByte(); } catch (EndOfStreamException) { break; }
                    int ci = br.ReadUInt16(), co = br.ReadUInt16();
                    var L = new Layer { Conv = kind == 0, Cin = ci, Cout = co };
                    if (L.Conv)
                    {
                        int n = 9 * ci * co;
                        var raw = br.ReadBytes(n * 2);
                        L.W = new float[n];
                        for (int i = 0; i < n; i++) L.W[i] = Half(raw[i * 2] | (raw[i * 2 + 1] << 8));
                        L.B = new float[co];
                        for (int i = 0; i < co; i++) L.B[i] = br.ReadSingle();
                    }
                    else
                    {
                        L.A = new float[co];
                        for (int i = 0; i < co; i++) L.A[i] = br.ReadSingle();
                    }
                    u.layers.Add(L);
                }
            }
            return u;
        }

        static float Half(int h)
        {
            int s = (h >> 15) & 1, e = (h >> 10) & 31, m = h & 1023;
            float v;
            if (e == 0) v = (float)(m * Math.Pow(2, -24));
            else if (e == 31) v = m == 0 ? float.PositiveInfinity : float.NaN;
            else v = (float)((1 + m / 1024.0) * Math.Pow(2, e - 15));
            return s == 1 ? -v : v;
        }

        // Ergebnis: doppelte Kantenlaenge, RGBA (Alpha klassisch mitskaliert)
        public Img Run(Img src, Action<double> progress = null, int tile = 160, int pad = 12)
        {
            int W = src.W, H = src.H;
            var dst = new Img(W * 2, H * 2);
            var tiles = new List<int[]>();
            for (int ty = 0; ty < H; ty += tile)
                for (int tx = 0; tx < W; tx += tile) tiles.Add(new[] { tx, ty });
            int done = 0;
            var opt = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount) };
            Parallel.ForEach(tiles, opt, () => new Work(), (t, st, w) =>
            {
                Tile(src, dst, t[0], t[1], tile, pad, w);
                int d = Interlocked.Increment(ref done);
                if (progress != null) progress((double)d / tiles.Count);
                return w;
            }, w => { });
            // Alpha: einfach bilinear verdoppeln
            for (int y = 0; y < H * 2; y++)
                for (int x = 0; x < W * 2; x++)
                {
                    double fx = (x + 0.5) / 2 - 0.5, fy = (y + 0.5) / 2 - 0.5;
                    int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
                    double ax = fx - x0, ay = fy - y0;
                    Func<int, int, int> A = (xx, yy) => src.Px[((Math.Min(Math.Max(yy, 0), H - 1)) * W + Math.Min(Math.Max(xx, 0), W - 1)) * 4 + 3];
                    double v = (A(x0, y0) * (1 - ax) + A(x0 + 1, y0) * ax) * (1 - ay) + (A(x0, y0 + 1) * (1 - ax) + A(x0 + 1, y0 + 1) * ax) * ay;
                    dst.Px[(y * W * 2 + x) * 4 + 3] = (byte)Math.Round(v);
                }
            return dst;
        }

        sealed class Work { public float[] A, B, In; public Vector<float>[] Acc; }

        void Tile(Img src, Img dst, int tx, int ty, int tile, int pad, Work w)
        {
            int W = src.W, H = src.H;
            int x0 = Math.Max(tx - pad, 0), y0 = Math.Max(ty - pad, 0);
            int x1 = Math.Min(tx + tile + pad, W), y1 = Math.Min(ty + tile + pad, H);
            int tw = x1 - x0, th = y1 - y0, n = tw * th;
            if (w.A == null || w.A.Length < n * 64) { w.A = new float[n * 64]; w.B = new float[n * 64]; w.In = new float[n * 3]; }
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    int s = ((y0 + y) * W + x0 + x) * 4, d = (y * tw + x) * 3;
                    w.In[d] = src.Px[s] / 255f; w.In[d + 1] = src.Px[s + 1] / 255f; w.In[d + 2] = src.Px[s + 2] / 255f;
                }
            float[] cur = w.In, nxt = w.A;
            int curC = 3;
            for (int li = 0; li < layers.Count; li++)
            {
                var L = layers[li];
                if (L.Conv)
                {
                    Conv(cur, nxt, tw, th, L, w);
                    curC = L.Cout;
                    cur = nxt; nxt = ReferenceEquals(cur, w.A) ? w.B : w.A;
                }
                else PRelu(cur, n, curC, L.A);
            }
            // PixelShuffle x4 + Eingang (naechster Nachbar), dann 2x2 mitteln -> x2
            int ix0 = tx - x0, iy0 = ty - y0, iw = Math.Min(tile, W - tx), ih = Math.Min(tile, H - ty);
            int DW = W * 2;
            for (int oy = 0; oy < ih * 2; oy++)
                for (int ox = 0; ox < iw * 2; ox++)
                {
                    int x = ix0 + ox / 2, y = iy0 + oy / 2;     // Quellpixel
                    int bi = (oy % 2) * 2, bj = (ox % 2) * 2;    // Lage im 4x4-Block
                    int p = (y * tw + x);
                    for (int c = 0; c < 3; c++)
                    {
                        float baseV = w.In[p * 3 + c];
                        int o = p * 48 + c * 16;
                        float v = (Cl(cur[o + bi * 4 + bj] + baseV) + Cl(cur[o + bi * 4 + bj + 1] + baseV) + Cl(cur[o + (bi + 1) * 4 + bj] + baseV) + Cl(cur[o + (bi + 1) * 4 + bj + 1] + baseV)) * 0.25f;
                        int b = (int)Math.Round(v * 255);
                        dst.Px[((ty * 2 + oy) * DW + tx * 2 + ox) * 4 + c] = (byte)(b < 0 ? 0 : b > 255 ? 255 : b);
                    }
                }
        }

        static float Cl(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

        static void PRelu(float[] a, int n, int c, float[] s)
        {
            for (int p = 0; p < n; p++)
            {
                int o = p * c;
                for (int k = 0; k < c; k++) { float v = a[o + k]; if (v < 0) a[o + k] = v * s[k]; }
            }
        }

        static void Conv(float[] inp, float[] outp, int tw, int th, Layer L, Work w)
        {
            int Cin = L.Cin, Cout = L.Cout, VC = Vector<float>.Count;
            if (Cout % VC != 0) { ConvScalar(inp, outp, tw, th, L); return; }
            int nv = Cout / VC;
            if (w.Acc == null || w.Acc.Length < nv) w.Acc = new Vector<float>[Math.Max(nv, 16)];
            var acc = w.Acc; var Wt = L.W; var B = L.B;
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    for (int k = 0; k < nv; k++) acc[k] = new Vector<float>(B, k * VC);
                    for (int ky = 0; ky < 3; ky++)
                    {
                        int yy = y + ky - 1;
                        if (yy < 0 || yy >= th) continue;
                        for (int kx = 0; kx < 3; kx++)
                        {
                            int xx = x + kx - 1;
                            if (xx < 0 || xx >= tw) continue;
                            int ib = (yy * tw + xx) * Cin, wb = (ky * 3 + kx) * Cin * Cout;
                            if (nv == 8)
                            {
                                Vector<float> a0 = acc[0], a1 = acc[1], a2 = acc[2], a3 = acc[3], a4 = acc[4], a5 = acc[5], a6 = acc[6], a7 = acc[7];
                                for (int ci = 0; ci < Cin; ci++, wb += Cout)
                                {
                                    var v = new Vector<float>(inp[ib + ci]);
                                    a0 += v * new Vector<float>(Wt, wb);
                                    a1 += v * new Vector<float>(Wt, wb + VC);
                                    a2 += v * new Vector<float>(Wt, wb + 2 * VC);
                                    a3 += v * new Vector<float>(Wt, wb + 3 * VC);
                                    a4 += v * new Vector<float>(Wt, wb + 4 * VC);
                                    a5 += v * new Vector<float>(Wt, wb + 5 * VC);
                                    a6 += v * new Vector<float>(Wt, wb + 6 * VC);
                                    a7 += v * new Vector<float>(Wt, wb + 7 * VC);
                                }
                                acc[0] = a0; acc[1] = a1; acc[2] = a2; acc[3] = a3; acc[4] = a4; acc[5] = a5; acc[6] = a6; acc[7] = a7;
                            }
                            else
                            {
                                for (int ci = 0; ci < Cin; ci++, wb += Cout)
                                {
                                    var v = new Vector<float>(inp[ib + ci]);
                                    for (int k = 0; k < nv; k++) acc[k] += v * new Vector<float>(Wt, wb + k * VC);
                                }
                            }
                        }
                    }
                    int ob = (y * tw + x) * Cout;
                    for (int k = 0; k < nv; k++) acc[k].CopyTo(outp, ob + k * VC);
                }
        }

        static void ConvScalar(float[] inp, float[] outp, int tw, int th, Layer L)
        {
            int Cin = L.Cin, Cout = L.Cout;
            var acc = new float[Cout];
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    Array.Copy(L.B, acc, Cout);
                    for (int ky = 0; ky < 3; ky++)
                    {
                        int yy = y + ky - 1; if (yy < 0 || yy >= th) continue;
                        for (int kx = 0; kx < 3; kx++)
                        {
                            int xx = x + kx - 1; if (xx < 0 || xx >= tw) continue;
                            int ib = (yy * tw + xx) * Cin, wb = (ky * 3 + kx) * Cin * Cout;
                            for (int ci = 0; ci < Cin; ci++, wb += Cout)
                            {
                                float v = inp[ib + ci];
                                for (int k = 0; k < Cout; k++) acc[k] += v * L.W[wb + k];
                            }
                        }
                    }
                    Array.Copy(acc, 0, outp, (y * tw + x) * Cout, Cout);
                }
        }
    }
}
