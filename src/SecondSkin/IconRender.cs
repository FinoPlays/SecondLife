// Kleiner Software-Rasterizer fuer Garagen-Icons eigener Modelle (3/4-Ansicht von vorn rechts).
using System;
using System.Collections.Generic;
using System.Linq;
using GBX.NET;

namespace SecondSkin
{
    public static class IconRender
    {
        public static Img Render(List<PortPart> parts, Img skin, Img details, int size, byte[] bg)
        {
            int S = size * 2;   // 2x ueberabgetastet
            var col = new float[S * S * 3];
            var cov = new float[S * S];
            var zb = new float[S * S];
            for (int i = 0; i < zb.Length; i++) zb[i] = float.MaxValue;

            var use = parts.Where(p => p.Mat != PortMat.Skip && p.Idx.Length >= 3).ToList();
            if (use.Count == 0) return Fill(size, bg);
            double lx = double.MaxValue, ly = lx, lz = lx, hx = double.MinValue, hy = hx, hz = hx;
            foreach (var p in use) foreach (var v in p.P) { lx = Math.Min(lx, v.X); ly = Math.Min(ly, v.Y); lz = Math.Min(lz, v.Z); hx = Math.Max(hx, v.X); hy = Math.Max(hy, v.Y); hz = Math.Max(hz, v.Z); }
            double cx = (lx + hx) / 2, cy = (ly + hy) / 2, cz = (lz + hz) / 2;
            double rad = Math.Sqrt((hx - lx) * (hx - lx) + (hy - ly) * (hy - ly) + (hz - lz) * (hz - lz)) / 2;

            // Kamera: Modell Y oben, +Z vorn, +X links -> vorn rechts, leicht von oben
            double a = -35 * Math.PI / 180, e = 22 * Math.PI / 180, d = rad * 2.8;
            double ex = cx + d * Math.Cos(e) * Math.Sin(a), ey = cy + d * Math.Sin(e), ez = cz + d * Math.Cos(e) * Math.Cos(a);
            double fx = cx - ex, fy = cy - ey, fz = cz - ez; Nrm(ref fx, ref fy, ref fz);
            double rx = fy * 0 - fz * 1, ry = fz * 0 - fx * 0, rz = fx * 1 - fy * 0; Nrm(ref rx, ref ry, ref rz);   // f x up
            double ux = ry * fz - rz * fy, uy = rz * fx - rx * fz, uz = rx * fy - ry * fx;

            // Projektion vorbereiten + Ausschnitt einpassen
            Func<Vec3, double[]> cam = v =>
            {
                double px = v.X - ex, py = v.Y - ey, pz = v.Z - ez;
                double z = px * fx + py * fy + pz * fz;
                return new[] { (px * rx + py * ry + pz * rz) / z, (px * ux + py * uy + pz * uz) / z, z };
            };
            double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue;
            foreach (var p in use) foreach (var v in p.P) { var c = cam(v); minX = Math.Min(minX, c[0]); maxX = Math.Max(maxX, c[0]); minY = Math.Min(minY, c[1]); maxY = Math.Max(maxY, c[1]); }
            double ox = (minX + maxX) / 2, oy = (minY + maxY) / 2, half = Math.Max(maxX - minX, maxY - minY) / 2 / 0.86;

            // Licht in Kamerarichtung: oben links vorn + schwaches Gegenlicht
            double l1x = -0.45 * rx + 0.65 * ux - 0.6 * fx, l1y = -0.45 * ry + 0.65 * uy - 0.6 * fy, l1z = -0.45 * rz + 0.65 * uz - 0.6 * fz; Nrm(ref l1x, ref l1y, ref l1z);
            double l2x = 0.7 * rx + 0.2 * ux - 0.3 * fx, l2y = 0.7 * ry + 0.2 * uy - 0.3 * fy, l2z = 0.7 * rz + 0.2 * uz - 0.3 * fz; Nrm(ref l2x, ref l2y, ref l2z);

            foreach (var p in use)
            {
                var tex = p.Mat == PortMat.Skin ? skin : details;
                int n = p.P.Length;
                var sx = new double[n]; var sy = new double[n]; var sz = new double[n];
                for (int i = 0; i < n; i++)
                {
                    var c = cam(p.P[i]);
                    sx[i] = ((c[0] - ox) / half * 0.5 + 0.5) * S;
                    sy[i] = (0.5 - (c[1] - oy) / half * 0.5) * S;
                    sz[i] = c[2];
                }
                for (int t = 0; t + 2 < p.Idx.Length; t += 3)
                {
                    int i0 = p.Idx[t], i1 = p.Idx[t + 1], i2 = p.Idx[t + 2];
                    if (sz[i0] <= 0.01 || sz[i1] <= 0.01 || sz[i2] <= 0.01) continue;
                    double area = (sx[i1] - sx[i0]) * (sy[i2] - sy[i0]) - (sx[i2] - sx[i0]) * (sy[i1] - sy[i0]);
                    if (Math.Abs(area) < 1e-9) continue;
                    int bx0 = Math.Max(0, (int)Math.Floor(Math.Min(sx[i0], Math.Min(sx[i1], sx[i2])))), bx1 = Math.Min(S - 1, (int)Math.Ceiling(Math.Max(sx[i0], Math.Max(sx[i1], sx[i2]))));
                    int by0 = Math.Max(0, (int)Math.Floor(Math.Min(sy[i0], Math.Min(sy[i1], sy[i2])))), by1 = Math.Min(S - 1, (int)Math.Ceiling(Math.Max(sy[i0], Math.Max(sy[i1], sy[i2]))));
                    double w0i = 1 / sz[i0], w1i = 1 / sz[i1], w2i = 1 / sz[i2];
                    for (int y = by0; y <= by1; y++)
                        for (int x = bx0; x <= bx1; x++)
                        {
                            double px = x + 0.5, py = y + 0.5;
                            double b0 = ((sx[i1] - px) * (sy[i2] - py) - (sx[i2] - px) * (sy[i1] - py)) / area;
                            double b1 = ((sx[i2] - px) * (sy[i0] - py) - (sx[i0] - px) * (sy[i2] - py)) / area;
                            double b2 = 1 - b0 - b1;
                            if (b0 < 0 || b1 < 0 || b2 < 0) continue;
                            // perspektivisch korrekt
                            double q0 = b0 * w0i, q1 = b1 * w1i, q2 = b2 * w2i, qs = q0 + q1 + q2;
                            q0 /= qs; q1 /= qs; q2 /= qs;
                            float depth = (float)(q0 * sz[i0] + q1 * sz[i1] + q2 * sz[i2]);
                            int k = y * S + x;
                            if (depth >= zb[k]) continue;
                            zb[k] = depth;
                            double u = q0 * p.UV[i0].X + q1 * p.UV[i1].X + q2 * p.UV[i2].X;
                            double v = q0 * p.UV[i0].Y + q1 * p.UV[i1].Y + q2 * p.UV[i2].Y;
                            double nx = q0 * p.N[i0].X + q1 * p.N[i1].X + q2 * p.N[i2].X;
                            double ny = q0 * p.N[i0].Y + q1 * p.N[i1].Y + q2 * p.N[i2].Y;
                            double nz = q0 * p.N[i0].Z + q1 * p.N[i1].Z + q2 * p.N[i2].Z;
                            Nrm(ref nx, ref ny, ref nz);
                            if (nx * fx + ny * fy + nz * fz > 0) { nx = -nx; ny = -ny; nz = -nz; }   // beidseitig
                            double sh = 0.38 + 0.72 * Math.Max(0, nx * l1x + ny * l1y + nz * l1z) + 0.25 * Math.Max(0, nx * l2x + ny * l2y + nz * l2z);
                            double r, g, b;
                            Sample(tex, u, v, out r, out g, out b);
                            col[k * 3] = (float)Math.Min(255, r * sh); col[k * 3 + 1] = (float)Math.Min(255, g * sh); col[k * 3 + 2] = (float)Math.Min(255, b * sh);
                            cov[k] = 1;
                        }
                }
            }
            // verkleinern + auf Hintergrund
            var o = new Img(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    double r = 0, g = 0, b = 0, c = 0;
                    for (int j = 0; j < 2; j++)
                        for (int i = 0; i < 2; i++)
                        {
                            int k = (y * 2 + j) * S + x * 2 + i;
                            r += col[k * 3] * cov[k]; g += col[k * 3 + 1] * cov[k]; b += col[k * 3 + 2] * cov[k]; c += cov[k];
                        }
                    int q = (y * size + x) * 4;
                    o.Px[q] = (byte)Math.Round(r / 4 + bg[0] * (1 - c / 4));
                    o.Px[q + 1] = (byte)Math.Round(g / 4 + bg[1] * (1 - c / 4));
                    o.Px[q + 2] = (byte)Math.Round(b / 4 + bg[2] * (1 - c / 4));
                    o.Px[q + 3] = 255;
                }
            return o;
        }

        static Img Fill(int size, byte[] bg)
        {
            var o = new Img(size, size);
            for (int i = 0; i < size * size; i++) { o.Px[i * 4] = bg[0]; o.Px[i * 4 + 1] = bg[1]; o.Px[i * 4 + 2] = bg[2]; o.Px[i * 4 + 3] = 255; }
            return o;
        }

        static void Nrm(ref double x, ref double y, ref double z)
        {
            double l = Math.Sqrt(x * x + y * y + z * z);
            if (l < 1e-12) { x = 0; y = 1; z = 0; return; }
            x /= l; y /= l; z /= l;
        }

        // bilinear, wiederholend; Zeile von oben = (1 - v) * H (wie in TMNF gespeichert)
        static void Sample(Img t, double u, double v, out double r, out double g, out double b)
        {
            double fx = (u - Math.Floor(u)) * t.W - 0.5, fy = ((1 - v) - Math.Floor(1 - v)) * t.H - 0.5;
            int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
            double ax = fx - x0, ay = fy - y0;
            r = g = b = 0;
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < 2; i++)
                {
                    int xx = ((x0 + i) % t.W + t.W) % t.W, yy = ((y0 + j) % t.H + t.H) % t.H;
                    double w = (i == 0 ? 1 - ax : ax) * (j == 0 ? 1 - ay : ay);
                    int k = (yy * t.W + xx) * 4;
                    r += t.Px[k] * w; g += t.Px[k + 1] * w; b += t.Px[k + 2] * w;
                }
        }
    }
}
