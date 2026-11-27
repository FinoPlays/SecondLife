// Eigene TMNF-Automodelle (MainBodyHigh.Solid.Gbx) nach TM2020 (MainBody.Mesh.gbx) umschreiben.
// Vorlage: "TMNF USA Skin (for TM2020)" von bmx22c & DRUNUB (Skelett, Materialien, Detailstufen).
// Liest/schreibt mit GBX.NET (MIT, BigBang1112); TMNF-Dateien werden mit ManagedLzo entpackt.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using GBX.NET;
using GBX.NET.Engines.Plug;

namespace SecondSkin
{
    public enum PortMat { Skip, Skin, Details, Wheels }

    public sealed class PortPart
    {
        public string Name, Joint;
        public PortMat Mat;
        public Vec3[] P, N;
        public Vec2[] UV;
        public int[] Idx;
        public Vec3 Pivot;            // Drehpunkt des Teils in TMNF (Raeder drehen sich darum)
        public bool HasPivot;
    }

    public sealed class ModelOptions
    {
        public bool Hd = true;                    // 1024er-Texturen per KI auf 2048
        public double Saturation = 1.18, Contrast = 1.06;
        public double SkinRough = 0.30, SkinMetal = 0.0;
        public double DetailsRough = 0.40, DetailsMetal = 0.15;
        public double WheelsRough = 0.60, WheelsMetal = 0.0;
        public byte[] IconBg = { 27, 30, 36 };
    }

    public static class ModelConverter
    {
        public const string TemplateAsset = "KgB9OyDQqkWYv8Hi7peZyg";
        public static Func<Upscaler> GetUpscaler;      // setzt die Oberflaeche (Gewichte aus der Exe)
        public static Action<string> Log = s => { };

        static bool lzoSet;
        static void Init()
        {
            if (lzoSet) return;
            Gbx.LZO = new ManagedLzo();
            lzoSet = true;
        }

        static string Base(string n) { int i = n.LastIndexOfAny(new[] { '/', '\\' }); return i >= 0 ? n.Substring(i + 1) : n; }

        static byte[] Entry(ZipArchive z, string baseName)
        {
            var e = z.Entries.FirstOrDefault(x => Base(x.FullName).Equals(baseName, StringComparison.OrdinalIgnoreCase));
            if (e == null) return null;
            using (var s = e.Open()) using (var ms = new MemoryStream()) { s.CopyTo(ms); return ms.ToArray(); }
        }

        static Img Decode(byte[] data, string name)
        {
            if (data == null) return null;
            try { return Converter.DecodeAny(name, data); } catch (Exception ex) { Log("Textur " + name + ": " + ex.Message); return null; }
        }

        static Img Solid(int w, int h, byte r, byte g, byte b, byte a)
        {
            var img = new Img(w, h);
            for (int i = 0; i < w * h; i++) { img.Px[i * 4] = r; img.Px[i * 4 + 1] = g; img.Px[i * 4 + 2] = b; img.Px[i * 4 + 3] = a; }
            return img;
        }

        static byte B(double v) { return (byte)Math.Max(0, Math.Min(255, Math.Round(v * 255))); }

        // report(Fortschritt, Schritt): read, model, upscale, encode, icon, pack, done
        public static long Convert(SkinInfo si, string templateZip, string outZip, ModelOptions o, Action<double, string> report)
        {
            Init();
            report?.Invoke(0.02, "read");
            byte[] hi, lo, tpl, horn;
            byte[] difB, detB, illB;
            string difN, detN, illN;
            using (var z = ZipFile.OpenRead(si.Path))
            {
                hi = Entry(z, "MainBodyHigh.Solid.Gbx"); lo = Entry(z, "MainBody.Solid.Gbx");
                if (hi == null) { hi = lo; lo = null; }
                difN = FirstExisting(z, "Diffuse.dds", "Diffuse.tga"); difB = difN != null ? Entry(z, difN) : null;
                detN = FirstExisting(z, "Details.dds", "Details.tga"); detB = detN != null ? Entry(z, detN) : null;
                illN = FirstExisting(z, "Illum.dds", "Illum.tga"); illB = illN != null ? Entry(z, illN) : null;
                horn = Entry(z, "horn.wav");
            }
            if (hi == null) throw new InvalidDataException("Kein TMNF-Modell (MainBody.Solid.Gbx) im Skin");
            using (var z = ZipFile.OpenRead(templateZip)) tpl = Entry(z, "MainBody.Mesh.gbx");
            if (tpl == null) throw new InvalidDataException("Vorlage ohne MainBody.Mesh.gbx");

            // ---- Modell
            report?.Invoke(0.06, "model");
            var solidHi = Gbx.ParseNode<CPlugSolid>(new MemoryStream(hi));
            CPlugSolid solidLo = null;
            if (lo != null) { try { solidLo = Gbx.ParseNode<CPlugSolid>(new MemoryStream(lo)); } catch (Exception ex) { Log("Niedrige Detailstufe nicht lesbar: " + ex.Message); } }
            var gbx = Gbx.Parse<CPlugSolid2Model>(new MemoryStream(tpl));
            var m = gbx.Node;
            var partsHi = ModelPort.ReadTmnf(solidHi);
            ModelPort.Classify(partsHi, m.Joints);
            if (!partsHi.Any(p => p.Mat != PortMat.Skip)) throw new InvalidDataException("Im Modell wurden keine Teile erkannt (keine s…/d…-Namen)");
            List<PortPart> partsLo = null;
            if (solidLo != null)
            {
                partsLo = ModelPort.ReadTmnf(solidLo);
                ModelPort.Classify(partsLo, m.Joints);
            }
            ModelPort.Align(partsHi, partsLo, m.Skel);
            foreach (var p in partsHi) Log(string.Format("  {0,-12} {1,-8} {2} ({3} Punkte)", p.Name, p.Mat, p.Joint, p.P.Length));
            ModelPort.Fill(m, partsHi, partsLo);
            var mesh = ModelPort.Save(gbx, tpl);
            report?.Invoke(0.22, "model");

            // ---- Texturen
            var dif = Decode(difB, difN) ?? Solid(256, 256, 128, 128, 128, 120);
            var det = Decode(detB, detN) ?? Solid(256, 256, 90, 90, 90, 255);
            var ill = Decode(illB, illN);
            var up = o.Hd && GetUpscaler != null ? GetUpscaler() : null;
            if (up != null)
            {
                bool d1 = Math.Max(dif.W, dif.H) <= 1024, d2 = Math.Max(det.W, det.H) <= 1024;
                if (d1) dif = up.Run(dif, f => report?.Invoke(0.25 + 0.27 * f, "upscale"));
                if (d2) det = up.Run(det, f => report?.Invoke(0.52 + 0.27 * f, "upscale"));
            }
            report?.Invoke(0.8, "encode");
            Boost(dif, o.Saturation, o.Contrast);
            Boost(det, o.Saturation, o.Contrast);
            var files = new List<KeyValuePair<string, byte[]>>();
            Action<string, byte[]> Add = (n, d) => files.Add(new KeyValuePair<string, byte[]>(n, d));
            Add("MainBody.Mesh.gbx", mesh);
            Add("Skin_D.dds", DdsWriter.Write(dif, "DXT5", true));
            var detDds = DdsWriter.Write(det, "DXT1", true);
            Add("Details_B.dds", detDds);
            Add("Wheels_B.dds", detDds);
            if (ill != null)
            {
                if (ill.W != det.W || ill.H != det.H) ill = Converter.Resize(ill, det.W, det.H);
                for (int i = 3; i < ill.Px.Length; i += 4) ill.Px[i] = 255;   // Rolle "immer an" wie in der Vorlage
                Add("Details_I.dds", DdsWriter.Write(ill, "DXT5", true));
            }
            // _R: Rot = Rauheit, Gruen = Metall (laut Nadeo); Glanzlack ohne Metall wirkt nicht milchig
            Add("Skin_R.dds", DdsWriter.Write(Solid(64, 64, B(o.SkinRough), B(o.SkinMetal), 0, 255), "ATI2", false));
            Add("Details_R.dds", DdsWriter.Write(Solid(64, 64, B(o.DetailsRough), B(o.DetailsMetal), 0, 255), "ATI2", false));
            Add("Wheels_R.dds", DdsWriter.Write(Solid(64, 64, B(o.WheelsRough), B(o.WheelsMetal), 0, 255), "ATI2", false));
            // Schmutzmasken schwarz: die Standardmasken passen nicht zum fremden Modell
            var dirt = DdsWriter.Write(Solid(64, 64, 0, 0, 0, 255), "ATI1", false);
            Add("Skin_DirtMask.dds", dirt); Add("Details_DirtMask.dds", dirt); Add("Wheels_DirtMask.dds", dirt);

            report?.Invoke(0.88, "icon");
            var icon = IconRender.Render(partsHi, dif, det, 256, o.IconBg);
            Add("Icon.tga", Tga.Write(icon));
            if (horn != null) Add("horn.wav", horn);

            report?.Invoke(0.94, "pack");
            Directory.CreateDirectory(Path.GetDirectoryName(outZip));
            string tmp = outZip + ".tmp";
            using (var fs = File.Create(tmp))
            using (var z = new ZipArchive(fs, ZipArchiveMode.Create))
                foreach (var f in files)
                {
                    var e = z.CreateEntry(f.Key, CompressionLevel.Optimal);
                    using (var s = e.Open()) s.Write(f.Value, 0, f.Value.Length);
                }
            if (File.Exists(outZip)) File.Delete(outZip);
            File.Move(tmp, outZip);
            report?.Invoke(1.0, "done");
            return new FileInfo(outZip).Length;
        }

        static string FirstExisting(ZipArchive z, params string[] names)
        {
            foreach (var n in names)
                if (z.Entries.Any(x => Base(x.FullName).Equals(n, StringComparison.OrdinalIgnoreCase))) return n;
            return null;
        }

        // wie PIL ImageEnhance: Saettigung gegen Grau, Kontrast gegen mittleres Grau
        static void Boost(Img img, double sat, double con)
        {
            if (Math.Abs(sat - 1) < 1e-6 && Math.Abs(con - 1) < 1e-6) return;
            var px = img.Px; int n = img.W * img.H;
            double sum = 0;
            for (int i = 0; i < n; i++)
            {
                int k = i * 4;
                double r = px[k], g = px[k + 1], b = px[k + 2], l = 0.299 * r + 0.587 * g + 0.114 * b;
                r = l + (r - l) * sat; g = l + (g - l) * sat; b = l + (b - l) * sat;
                px[k] = Cl(r); px[k + 1] = Cl(g); px[k + 2] = Cl(b);
                sum += 0.299 * px[k] + 0.587 * px[k + 1] + 0.114 * px[k + 2];
            }
            double mean = Math.Round(sum / n);
            for (int i = 0; i < n; i++)
            {
                int k = i * 4;
                for (int c = 0; c < 3; c++) px[k + c] = Cl(mean + (px[k + c] - mean) * con);
            }
        }

        static byte Cl(double v) { return (byte)(v < 0 ? 0 : v > 255 ? 255 : Math.Round(v)); }
    }

    public static class ModelPort
    {
        // ------------------------------------------------------------ TMNF lesen
        struct Xf
        {
            public double[] R; public double TX, TY, TZ;
            public static Xf Id { get { return new Xf { R = new double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 } }; } }
            public static Xf From(Iso4 L) { return new Xf { R = new double[] { L.XX, L.XY, L.XZ, L.YX, L.YY, L.YZ, L.ZX, L.ZY, L.ZZ }, TX = L.TX, TY = L.TY, TZ = L.TZ }; }
            // erst this (lokal), dann parent
            public Xf Then(Xf parent)
            {
                var a = parent.R; var b = R; var r = new double[9];
                for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) r[i * 3 + j] = a[i * 3] * b[j] + a[i * 3 + 1] * b[3 + j] + a[i * 3 + 2] * b[6 + j];
                return new Xf
                {
                    R = r,
                    TX = a[0] * TX + a[1] * TY + a[2] * TZ + parent.TX,
                    TY = a[3] * TX + a[4] * TY + a[5] * TZ + parent.TY,
                    TZ = a[6] * TX + a[7] * TY + a[8] * TZ + parent.TZ
                };
            }
            public Vec3 P(Vec3 p) { return new Vec3((float)(R[0] * p.X + R[1] * p.Y + R[2] * p.Z + TX), (float)(R[3] * p.X + R[4] * p.Y + R[5] * p.Z + TY), (float)(R[6] * p.X + R[7] * p.Y + R[8] * p.Z + TZ)); }
            public Vec3 N(Vec3 n) { return Norm(new Vec3((float)(R[0] * n.X + R[1] * n.Y + R[2] * n.Z), (float)(R[3] * n.X + R[4] * n.Y + R[5] * n.Z), (float)(R[6] * n.X + R[7] * n.Y + R[8] * n.Z))); }
        }

        static Vec3 Norm(Vec3 v) { double l = Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z); return l < 1e-12 ? new Vec3(0, 1, 0) : new Vec3((float)(v.X / l), (float)(v.Y / l), (float)(v.Z / l)); }

        public static List<PortPart> ReadTmnf(CPlugSolid solid)
        {
            var parts = new List<PortPart>();
            Walk(solid.Tree, Xf.Id, parts, 0);
            return parts;
        }

        static void Walk(CPlugTree t, Xf parent, List<PortPart> parts, int depth)
        {
            if (t == null || depth > 32) return;
            var xf = t.Location.HasValue ? Xf.From(t.Location.Value).Then(parent) : parent;
            var v = t.Visual as CPlugVisualIndexedTriangles;
            if (v != null && v.Vertices != null && v.IndexBuffer != null && v.IndexBuffer.Indices != null && v.Vertices.Length > 0)
            {
                var p = new PortPart { Name = t.Name ?? "", Pivot = new Vec3((float)xf.TX, (float)xf.TY, (float)xf.TZ) };
                p.HasPivot = Math.Abs(xf.TY) + Math.Abs(xf.TZ) > 0.05;
                p.P = v.Vertices.Select(x => xf.P(x.Position)).ToArray();
                p.N = v.Vertices.Select(x => xf.N(x.Normal ?? new Vec3(0, 1, 0))).ToArray();
                var tc = v.TexCoords != null && v.TexCoords.Length > 0 ? v.TexCoords[0].TexCoords : null;
                p.UV = tc != null && tc.Length == p.P.Length ? tc.Select(x => x.UV).ToArray() : new Vec2[p.P.Length];
                p.Idx = v.IndexBuffer.Indices.Where(i => i >= 0).ToArray();
                if (p.Idx.Any(i => i >= p.P.Length)) p.Idx = new int[0];
                Weld(p);
                parts.Add(p);
            }
            if (t.Children != null) foreach (var c in t.Children) Walk(c, xf, parts, depth + 1);
        }

        // gleiche Punkte (Lage, Normale, UV) zusammenfassen; manche Modelle sind reine Dreieckssuppe
        static void Weld(PortPart p)
        {
            var map = new Dictionary<VKey, int>();
            var remap = new int[p.P.Length];
            var P = new List<Vec3>(); var N = new List<Vec3>(); var UV = new List<Vec2>();
            for (int i = 0; i < p.P.Length; i++)
            {
                var k = new VKey(p.P[i], p.N[i], p.UV[i]);
                int j;
                if (!map.TryGetValue(k, out j)) { j = P.Count; map[k] = j; P.Add(p.P[i]); N.Add(p.N[i]); UV.Add(p.UV[i]); }
                remap[i] = j;
            }
            if (P.Count == p.P.Length) return;
            p.P = P.ToArray(); p.N = N.ToArray(); p.UV = UV.ToArray();
            p.Idx = p.Idx.Select(i => remap[i]).ToArray();
        }

        struct VKey : IEquatable<VKey>
        {
            readonly int a, b, c, d, e, f, g, h;
            public VKey(Vec3 p, Vec3 n, Vec2 uv)
            {
                a = Bits(p.X); b = Bits(p.Y); c = Bits(p.Z);
                d = (int)Math.Round(n.X * 1000); e = (int)Math.Round(n.Y * 1000); f = (int)Math.Round(n.Z * 1000);
                g = Bits(uv.X); h = Bits(uv.Y);
            }
            static int Bits(float v) { return BitConverter.ToInt32(BitConverter.GetBytes(v), 0); }
            public bool Equals(VKey o) { return a == o.a && b == o.b && c == o.c && d == o.d && e == o.e && f == o.f && g == o.g && h == o.h; }
            public override bool Equals(object o) { return o is VKey && Equals((VKey)o); }
            public override int GetHashCode() { unchecked { int x = a; x = x * 397 ^ b; x = x * 397 ^ c; x = x * 397 ^ d; x = x * 397 ^ e; x = x * 397 ^ f; x = x * 397 ^ g; x = x * 397 ^ h; return x; } }
        }

        // ------------------------------------------------------------ Teile einordnen
        static readonly string[] corners = { "FL", "FR", "RL", "RR" };

        static readonly string[] keywords = { "ArmBot", "ArmTop", "Cardan", "Guard", "Wheel", "Susp", "Hub" };

        public static void Classify(List<PortPart> parts, IList<string> joints)
        {
            foreach (var p in parts)
            {
                string n = p.Name ?? "";
                p.Mat = PortMat.Skip;
                if (n.Length < 2 || p.Idx.Length < 3 || n.IndexOf("Light", StringComparison.OrdinalIgnoreCase) >= 0 || n.StartsWith("ProjShad", StringComparison.OrdinalIgnoreCase)) continue;
                char mat; string b;
                if ("sdg".IndexOf(n[0]) >= 0 && char.IsUpper(n[1])) { mat = n[0]; b = n.Substring(1); }                       // sBody, dFLWheel
                else if ("sdg".IndexOf(n[n.Length - 1]) >= 0 && char.IsUpper(n[n.Length - 2])) { mat = n[n.Length - 1]; b = n.Substring(0, n.Length - 1); }   // WheelFLs
                else if (n.Equals("Skin", StringComparison.OrdinalIgnoreCase) || n.Equals("Body", StringComparison.OrdinalIgnoreCase)) { mat = 's'; b = "Body"; }
                else if (n.Equals("Details", StringComparison.OrdinalIgnoreCase)) { mat = 'd'; b = "Body"; }
                else continue;   // Glas, Helfer usw.
                if (mat == 'g') continue;
                if (b.StartsWith("PilHead", StringComparison.OrdinalIgnoreCase) || b.IndexOf("Pilot", StringComparison.OrdinalIgnoreCase) >= 0) continue;   // alter Fahrer(kopf): TM2020 hat einen eigenen

                p.Joint = FindJoint(b, joints);
                if (mat == 's') p.Mat = PortMat.Skin;
                else p.Mat = p.Joint.EndsWith("Wheel") ? PortMat.Wheels : PortMat.Details;
            }
        }

        static string FindJoint(string b, IList<string> joints)
        {
            string j = joints.FirstOrDefault(x => x.Equals(b, StringComparison.OrdinalIgnoreCase));
            if (j != null) return j;
            string c = corners.FirstOrDefault(x => b.IndexOf(x, StringComparison.Ordinal) >= 0);
            if (c != null)
            {
                string kw = keywords.FirstOrDefault(k => b.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) ?? "Hub";
                j = joints.FirstOrDefault(x => x.Equals(c + kw, StringComparison.OrdinalIgnoreCase))
                    ?? joints.FirstOrDefault(x => x.Equals(c + "Hub", StringComparison.OrdinalIgnoreCase));
                if (j != null) return j;
            }
            return joints.FirstOrDefault(x => x.Equals("Body", StringComparison.OrdinalIgnoreCase)) ?? "Body";
        }

        // Drehmitte eines Rads (y, z): TMNF-Drehpunkt, sonst Mitte der Huelle
        static Vec2 WheelCenter(PortPart p)
        {
            float y0 = p.P.Min(v => v.Y), y1 = p.P.Max(v => v.Y), z0 = p.P.Min(v => v.Z), z1 = p.P.Max(v => v.Z);
            var box = new Vec2((y0 + y1) / 2, (z0 + z1) / 2);
            if (p.HasPivot && Math.Abs(p.Pivot.Y - box.X) < 0.1 && Math.Abs(p.Pivot.Z - box.Y) < 0.1) return new Vec2(p.Pivot.Y, p.Pivot.Z);
            return box;
        }

        // Modell so verschieben, dass seine Achsen auf den TM2020-Achsen liegen (Physik!),
        // dann Reste je Ecke ueber das Skelett ausgleichen, damit jedes Rad um seine eigene Mitte dreht.
        public static void Align(List<PortPart> hi, List<PortPart> lo, CPlugSkel skel)
        {
            if (skel == null) return;
            var wheels = hi.Where(x => x.Mat == PortMat.Wheels && x.Joint.EndsWith("Wheel")).ToList();
            var pairs = new List<KeyValuePair<PortPart, CPlugSkel.Joint>>();
            foreach (var w in wheels)
            {
                var j = skel.Joints.FirstOrDefault(x => x.Name == w.Joint);
                if (j != null && !pairs.Any(q => q.Value == j)) pairs.Add(new KeyValuePair<PortPart, CPlugSkel.Joint>(w, j));
            }
            if (pairs.Count == 0) return;
            double dy = 0, dz = 0;
            foreach (var q in pairs) { var c = WheelCenter(q.Key); dy += q.Value.U02.TY - c.X; dz += q.Value.U02.TZ - c.Y; }
            dy /= pairs.Count; dz /= pairs.Count;
            if (Math.Abs(dy) > 0.6 || Math.Abs(dz) > 1.5) { ModelConverter.Log("  Achsen zu weit weg, Modell bleibt wo es ist"); dy = dz = 0; }
            float fy = (float)dy, fz = (float)dz;
            if (Math.Abs(fy) + Math.Abs(fz) > 0.0005)
            {
                ModelConverter.Log(string.Format("  Modell verschoben: dy={0:0} mm, dz={1:0} mm", fy * 1000, fz * 1000));
                foreach (var list in new[] { hi, lo })
                {
                    if (list == null) continue;
                    foreach (var p in list)
                    {
                        for (int i = 0; i < p.P.Length; i++) p.P[i] = new Vec3(p.P[i].X, p.P[i].Y + fy, p.P[i].Z + fz);
                        p.Pivot = new Vec3(p.Pivot.X, p.Pivot.Y + fy, p.Pivot.Z + fz);
                    }
                }
            }
            foreach (var q in pairs)
            {
                var c = WheelCenter(q.Key);
                float ry = c.X - q.Value.U02.TY, rz = c.Y - q.Value.U02.TZ;
                if (Math.Abs(ry) < 0.004 && Math.Abs(rz) < 0.004) continue;
                string corner = q.Value.Name.Substring(0, 2);
                if (Math.Abs(ry) > 0.3 || Math.Abs(rz) > 0.5) { ModelConverter.Log("  Ecke " + corner + ": Rad liegt zu weit weg, Gelenke bleiben"); continue; }
                ModelConverter.Log(string.Format("  Ecke {0}: Gelenke um dy={1:0} mm, dz={2:0} mm angepasst", corner, ry * 1000, rz * 1000));
                foreach (var jt in skel.Joints)
                    if (jt.Name.StartsWith(corner, StringComparison.Ordinal))
                    {
                        var before = jt.GlobalTransform;
                        jt.U02 = Shift(jt.U02, ry, rz);
                        // je nach GBX.NET-Version spiegelt GlobalTransform U02 schon mit
                        if (Math.Abs(jt.GlobalTransform.TY - before.TY - ry) > 1e-5 || Math.Abs(jt.GlobalTransform.TZ - before.TZ - rz) > 1e-5)
                            jt.GlobalTransform = Shift(before, ry, rz);
                    }
            }
        }

        static Iso4 Shift(Iso4 m, float dy, float dz)
        {
            return new Iso4(m.XX, m.XY, m.XZ, m.YX, m.YY, m.YZ, m.ZX, m.ZY, m.ZZ, m.TX, m.TY + dy, m.TZ + dz);
        }

        // ------------------------------------------------------------ TM2020 schreiben
        static PortMat MatOf(string id)
        {
            if (id.EndsWith("_Skin", StringComparison.OrdinalIgnoreCase)) return PortMat.Skin;
            if (id.EndsWith("_Details", StringComparison.OrdinalIgnoreCase)) return PortMat.Details;
            if (id.EndsWith("_Wheels", StringComparison.OrdinalIgnoreCase)) return PortMat.Wheels;
            return PortMat.Skip;
        }

        public static void Fill(CPlugSolid2Model m, List<PortPart> high, List<PortPart> low)
        {
            var jointIdx = new Dictionary<string, int>();
            for (int i = 0; i < m.Joints.Length; i++) if (!jointIdx.ContainsKey(m.Joints[i])) jointIdx[m.Joints[i]] = i;
            foreach (var g in m.ShadedGeoms)
            {
                var mat = MatOf(m.MaterialIds[g.MaterialIndex]);
                if (mat == PortMat.Skip) continue;
                var src = (g.Lod >= 4 && low != null && low.Any(x => x.Mat == mat)) ? low : high;
                var parts = src.Where(x => x.Mat == mat).ToList();
                if (parts.Sum(x => x.P.Length) > 65535 && low != null && low.Any(x => x.Mat == mat))
                {
                    ModelConverter.Log("  " + mat + ": hohe Detailstufe zu gross, nehme die niedrige");
                    parts = low.Where(x => x.Mat == mat).ToList();
                }
                var v = (CPlugVisualIndexedTriangles)m.Visuals[g.VisualIndex];
                var st = v.VertexStreams[0];
                bool tangents = st.DataDecls.Any(d => d.Semantic == CPlugVertexStream.EPlugVDcl.TangentU);

                var P = new List<Vec3>(); var N = new List<Vec3>(); var UV = new List<Vec2>(); var BI = new List<int>(); var IX = new List<int>();
                foreach (var p in parts)
                {
                    int b = P.Count, jj;
                    int ji = jointIdx.TryGetValue(p.Joint, out jj) ? jj : 0;
                    P.AddRange(p.P); N.AddRange(p.N); UV.AddRange(p.UV);
                    for (int i = 0; i < p.P.Length; i++) BI.Add(ji);
                    IX.AddRange(p.Idx.Select(i => i + b));
                }
                int n = P.Count;
                if (n == 0) { P.Add(new Vec3()); N.Add(new Vec3(0, 1, 0)); UV.Add(new Vec2()); BI.Add(0); IX.AddRange(new[] { 0, 0, 0 }); n = 1; }
                if (n > 65535) throw new InvalidDataException("Zu viele Punkte in einem Teil des Modells: " + n);

                if (tangents)
                {
                    float[] sign;
                    st.TangentUs = Tangents(P, N, UV, IX, out sign);
                    for (int i = 0; i < n; i++) BI[i] = (BI[i] & 0xFF) | (sign[i] < 0 ? unchecked((int)0xBF800000) : 0x3F800000);
                }
                st.Positions = P.ToArray(); st.Normals = N.ToArray(); st.BlendIndices = BI.ToArray();
                st.UVs[0] = UV.ToArray();
                st.VertexCount = n;
                foreach (var d in st.DataDecls) { d.VertexCount = n; d.Data = null; }
                v.VertexCount = n;
                if (v.SkinData != null) v.SkinData.VertexCount = n;
                v.IndexBuffer.Indices = IX.ToArray();
                float x0 = P.Min(q => q.X), x1 = P.Max(q => q.X), y0 = P.Min(q => q.Y), y1 = P.Max(q => q.Y), z0 = P.Min(q => q.Z), z1 = P.Max(q => q.Z);
                v.BoundingBox = new BoxAligned((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2, (x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2);
                ModelConverter.Log(string.Format("  Visual {0} ({1}, LOD {2}): {3} Teile, {4} Punkte, {5} Dreiecke", g.VisualIndex, m.MaterialIds[g.MaterialIndex], g.Lod, parts.Count, n, IX.Count / 3));
            }
        }

        static Vec3[] Tangents(List<Vec3> P, List<Vec3> N, List<Vec2> UV, List<int> IX, out float[] sign)
        {
            int n = P.Count;
            var t = new double[n * 3]; var bt = new double[n * 3];
            for (int i = 0; i + 2 < IX.Count; i += 3)
            {
                int a = IX[i], b = IX[i + 1], c = IX[i + 2];
                double e1x = P[b].X - P[a].X, e1y = P[b].Y - P[a].Y, e1z = P[b].Z - P[a].Z;
                double e2x = P[c].X - P[a].X, e2y = P[c].Y - P[a].Y, e2z = P[c].Z - P[a].Z;
                double du1 = UV[b].X - UV[a].X, dv1 = UV[b].Y - UV[a].Y, du2 = UV[c].X - UV[a].X, dv2 = UV[c].Y - UV[a].Y;
                double det = du1 * dv2 - du2 * dv1;
                if (Math.Abs(det) < 1e-14) continue;
                double r = 1 / det;
                double tx = (e1x * dv2 - e2x * dv1) * r, ty = (e1y * dv2 - e2y * dv1) * r, tz = (e1z * dv2 - e2z * dv1) * r;
                double bx = (e2x * du1 - e1x * du2) * r, by = (e2y * du1 - e1y * du2) * r, bz = (e2z * du1 - e1z * du2) * r;
                foreach (int k in new[] { a, b, c })
                {
                    t[k * 3] += tx; t[k * 3 + 1] += ty; t[k * 3 + 2] += tz;
                    bt[k * 3] += bx; bt[k * 3 + 1] += by; bt[k * 3 + 2] += bz;
                }
            }
            var res = new Vec3[n]; sign = new float[n];
            for (int k = 0; k < n; k++)
            {
                double nx = N[k].X, ny = N[k].Y, nz = N[k].Z;
                double tx = t[k * 3], ty = t[k * 3 + 1], tz = t[k * 3 + 2];
                double d = nx * tx + ny * ty + nz * tz;
                tx -= nx * d; ty -= ny * d; tz -= nz * d;
                double l = Math.Sqrt(tx * tx + ty * ty + tz * tz);
                if (l < 1e-9)
                {
                    if (Math.Abs(nx) < 0.9) { tx = 0; ty = -nz; tz = ny; } else { tx = nz; ty = 0; tz = -nx; }
                    l = Math.Sqrt(tx * tx + ty * ty + tz * tz);
                }
                tx /= l; ty /= l; tz /= l;
                res[k] = new Vec3((float)tx, (float)ty, (float)tz);
                double cx = ny * tz - nz * ty, cy = nz * tx - nx * tz, cz = nx * ty - ny * tx;
                sign[k] = (cx * bt[k * 3] + cy * bt[k * 3 + 1] + cz * bt[k * 3 + 2]) < 0 ? -1 : 1;
            }
            return res;
        }

        // ------------------------------------------------------------ Speichern
        public static byte[] Save(Gbx<CPlugSolid2Model> gbx, byte[] templateBytes)
        {
            byte[] outB;
            using (var ms = new MemoryStream()) { gbx.Save(ms); outB = ms.ToArray(); }
            // GBX.NET haengt einen eigenen "Signatur"-Chunk an; den lassen wir weg
            var sig = new byte[] { 0x00, 0x12, 0x11, 0xBB, (byte)'P', (byte)'I', (byte)'K', (byte)'S' };
            int at = LastIndexOf(outB, sig);
            if (at > 0 && outB.Length - at < 4096)
            {
                var cut = new byte[at + 4];
                Buffer.BlockCopy(outB, 0, cut, 0, at);
                Buffer.BlockCopy(outB, outB.Length - 4, cut, at, 4);
                outB = cut;
            }
            // Knotenzahl wie in der Vorlage (der Spielparser reserviert danach)
            int udsT = BitConverter.ToInt32(templateBytes, 13), udsO = BitConverter.ToInt32(outB, 13);
            int nT = BitConverter.ToInt32(templateBytes, 17 + udsT), nO = BitConverter.ToInt32(outB, 17 + udsO);
            if (nT > nO) Buffer.BlockCopy(BitConverter.GetBytes(nT), 0, outB, 17 + udsO, 4);
            return outB;
        }

        static int LastIndexOf(byte[] h, byte[] n)
        {
            for (int i = h.Length - n.Length; i >= 0; i--)
            {
                int k = 0;
                while (k < n.Length && h[i + k] == n[k]) k++;
                if (k == n.Length) return i;
            }
            return -1;
        }
    }
}
