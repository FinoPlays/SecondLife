// Second Skin 2.4 - Skins zwischen TMNF, TM2 und TM2020 umrechnen, mit ManiaPark-Suche.
// Oberflaeche: ui.xaml (eingebettet, zur Laufzeit geladen). Kern: Core.cs.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SecondSkin
{
    // ------------------------------------------------------------------ Texte
    static class L
    {
        public static string Lang = "de";
        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            { "tagline", new[] { "Skins zwischen TMNF, TM2 und TM2020 – zweites Leben.", "Skins between TMNF, TM2 and TM2020 – second life." } },
            { "refresh", new[] { "Neu einlesen", "Rescan" } },
            { "theme", new[] { "Hell / Dunkel", "Light / dark" } },
            { "settings", new[] { "Einstellungen", "Settings" } },
            { "tabLocal", new[] { "Meine Skins", "My skins" } },
            { "tabPark", new[] { "ManiaPark", "ManiaPark" } },
            { "target", new[] { "Ziel", "Target" } },
            { "show", new[] { "Zeigen", "Show" } },
            { "add", new[] { "Zip hinzufügen", "Add zip" } },
            { "openTarget", new[] { "Zielordner öffnen", "Open target folder" } },
            { "emptyTitle", new[] { "Keine Skins gefunden", "No skins found" } },
            { "emptyText", new[] { "Zieh Skins (.zip) hierher, schalte oben weitere Spiele ein oder hol dir welche im Reiter ManiaPark.", "Drop skins (.zip) here, enable more games above or grab some in the ManiaPark tab." } },
            { "drop", new[] { "Loslassen zum Hinzufügen", "Release to add" } },
            { "selectAll", new[] { "Alle auswählen", "Select all" } },
            { "selectNone", new[] { "Auswahl aufheben", "Select none" } },
            { "convert", new[] { "Konvertieren", "Convert" } },
            { "language", new[] { "Sprache", "Language" } },
            { "paint", new[] { "Lack", "Paint" } },
            { "gloss", new[] { "Glanz", "Gloss" } },
            { "metal", new[] { "Metallic", "Metallic" } },
            { "alpha", new[] { "Glanzmaske aus dem alten Skin", "Gloss mask from the old skin" } },
            { "alphaHint", new[] { "Nur nach TM2020: nutzt den Alpha-Kanal der alten Diffuse.dds, helle Stellen glänzen stärker.", "TM2020 only: uses the alpha channel of the old Diffuse.dds, bright areas get shinier." } },
            { "done", new[] { "Fertig", "Done" } },
            { "chipReady", new[] { "Bereit", "Ready" } },
            { "chipExists", new[] { "Schon konvertiert", "Already converted" } },
            { "chipSame", new[] { "Schon im Zielspiel", "Already in target game" } },
            { "chipCustom", new[] { "Eigenes 3D-Modell", "Custom 3D model" } },
            { "chipNoDiffuse", new[] { "Keine Lackierung", "No paint texture" } },
            { "chipBadZip", new[] { "Zip beschädigt", "Broken zip" } },
            { "chipQueued", new[] { "Wartet", "Queued" } },
            { "chipWorking", new[] { "Wird umgerechnet", "Converting" } },
            { "chipLoading", new[] { "Lädt …", "Downloading …" } },
            { "chipDone", new[] { "Fertig ✓", "Done ✓" } },
            { "chipSaved", new[] { "Gespeichert ✓", "Saved ✓" } },
            { "chipError", new[] { "Fehler", "Error" } },
            { "chipOtherCar", new[] { "Anderes Auto?", "Other car?" } },
            { "tipOtherCar", new[] { "Der Name klingt nach einem anderen Auto als dem Stadium-Auto/CarSport. Prüf das Vorschaubild – Skins für andere Autos passen nicht.", "The name sounds like a car other than the stadium car/CarSport. Check the preview – skins for other cars won't fit." } },
            { "tipCustom", new[] { "Dieser Skin bringt ein eigenes 3D-Modell mit, das Second Skin nicht umbauen kann (nur eigene TMNF-Modelle lassen sich nach TM2020 bringen).", "This skin ships its own 3D model that Second Skin can't rebuild (only custom TMNF models can be brought to TM2020)." } },
            { "back", new[] { "Zurück zum Menü", "Back to menu" } },
            { "tipCustomPort", new[] { "Eigenes TMNF-3D-Modell: Wähl oben TM2020 als Ziel, dann baut Second Skin das Modell für TM2020 um.", "Custom TMNF 3D model: pick TM2020 as target above and Second Skin rebuilds the model for TM2020." } },
            { "detailModel", new[] { "Eigenes 3D-Modell → wird für TM2020 umgebaut", "Custom 3D model → rebuilt for TM2020" } },
            { "chipModel", new[] { "Bereit (3D)", "Ready (3D)" } },
            { "stepModel", new[] { "Baue das 3D-Modell für TM2020 um …", "Rebuilding the 3D model for TM2020 …" } },
            { "stepUpscale", new[] { "Rechne Texturen per KI in HD hoch …", "Upscaling textures to HD with AI …" } },
            { "hd", new[] { "Eigene Modelle: Texturen per KI in HD", "Custom models: AI HD textures" } },
            { "hdHint", new[] { "Rechnet alte 1024er-Texturen auf 2048 hoch (Real-ESRGAN). Dauert je Skin etwa 1–3 Minuten.", "Upscales old 1024 textures to 2048 (Real-ESRGAN). Takes about 1–3 minutes per skin." } },
            { "tipSame", new[] { "Dieser Skin ist schon für das gewählte Zielspiel. Wähl oben ein anderes Ziel.", "This skin is already for the chosen target game. Pick another target above." } },
            { "tipNoDiffuse", new[] { "Im Zip fehlt die Lackierung (Diffuse.dds bzw. Skin_B.dds).", "The zip has no paint texture (Diffuse.dds or Skin_B.dds)." } },
            { "tipBadZip", new[] { "Die Datei lässt sich nicht als Zip öffnen.", "The file cannot be opened as a zip." } },
            { "detailTex", new[] { "Lackierung {0}×{1}", "Paint {0}×{1}" } },
            { "detailOut", new[] { " · wird zu „{0}“", " · becomes “{0}”" } },
            { "statusCount", new[] { "{0} Skins, {1} ausgewählt", "{0} skins, {1} selected" } },
            { "statusWorking", new[] { "Rechne {0} von {1} um …", "Converting {0} of {1} …" } },
            { "statusDone2020", new[] { "{0} Skins fertig. In Trackmania: Garage → Skin hochladen → Models\\CarSport.", "{0} skins done. In Trackmania: Garage → Upload skin → Models\\CarSport." } },
            { "statusDoneOld", new[] { "{0} Skins fertig. Im Spiel unter Profil → Auto auswählen (ggf. Spiel neu starten).", "{0} skins done. In game: Profile → choose car (restart the game if needed)." } },
            { "statusDoneErr", new[] { "{0} fertig, {1} mit Fehler (Details im Tooltip).", "{0} done, {1} failed (see tooltip)." } },
            { "bannerLutErr", new[] { "Eine eingebaute Zuordnung konnte nicht geladen werden: {0}", "A built-in mapping could not be loaded: {0}" } },
            { "lutInfo", new[] { "Eingebaute Zuordnungen: StadiumCar (TMNF/TM2) ↔ CarSport (TM2020), je {0}×{0} Pixel, mit neuem Icon im Stil des Zielspiels. TMNF ↔ TM2 nutzen dasselbe Auto und werden nur umgepackt.", "Built-in mappings: StadiumCar (TMNF/TM2) ↔ CarSport (TM2020), {0}×{0} pixels each, with a new icon in the target game's style. TMNF ↔ TM2 share the same car and are just repacked." } },
            { "credits", new[] { "Automodelle für die Zuordnung: „trackmania stadium car“ und „trackmania 2020 carsport“ von amogusstrikesback2 (Sketchfab, CC BY 4.0). Modell-Pakete (ManiaPark): altes Auto in TM2020 von bmx22c & DRUNUB („TMNF USA Skin (for TM2020)“), CarSport in TMNF/TM2 von JustSpeeding („CarSport“). Eigene Modelle: Vorlage „TMNF USA Skin (for TM2020)“ von bmx22c & DRUNUB, GBX.NET von BigBang1112 (MIT). HD-Texturen: Real-ESRGAN von Xintao Wang u. a. (BSD-3-Clause). Skins auf ManiaPark gehören ihren jeweiligen Autoren.", "Car models used for the mapping: “trackmania stadium car” and “trackmania 2020 carsport” by amogusstrikesback2 (Sketchfab, CC BY 4.0). Model packages (ManiaPark): classic car in TM2020 by bmx22c & DRUNUB (“TMNF USA Skin (for TM2020)”), CarSport in TMNF/TM2 by JustSpeeding (“CarSport”). Custom models: template “TMNF USA Skin (for TM2020)” by bmx22c & DRUNUB, GBX.NET by BigBang1112 (MIT). HD textures: Real-ESRGAN by Xintao Wang et al. (BSD-3-Clause). Skins on ManiaPark belong to their authors." } },
            { "zipFilter", new[] { "Skins (*.zip)|*.zip", "Skins (*.zip)|*.zip" } },
            { "searchHint", new[] { "Name suchen … (oder @Autor)", "Search name … (or @author)" } },
            { "search", new[] { "Suchen", "Search" } },
            { "sortTop", new[] { "Beliebt", "Popular" } },
            { "sortNew", new[] { "Neu", "New" } },
            { "more", new[] { "Mehr laden", "Load more" } },
            { "tm1Tip", new[] { "Trackmania 1: Nations/United Forever und ältere. Enthält auch Skins für andere Autos (Desert, Snow, …).", "Trackmania 1: Nations/United Forever and older. Also contains skins for other cars (Desert, Snow, …)." } },
            { "parkDetail", new[] { "von {0} · {1} Downloads", "by {0} · {1} downloads" } },
            { "parkGet", new[] { "Laden", "Get" } },
            { "parkConvert", new[] { "Laden → {0}", "Get → {0}" } },
            { "parkBusy", new[] { "…", "…" } },
            { "parkSearching", new[] { "Suche auf ManiaPark …", "Searching ManiaPark …" } },
            { "parkNone", new[] { "Nichts gefunden. Probier einen anderen Namen oder ein anderes Spiel.", "Nothing found. Try another name or game." } },
            { "parkStart", new[] { "Such nach Skins auf ManiaPark. Ein Klick lädt den Skin und rechnet ihn ins oben gewählte Zielspiel um.", "Search for skins on ManiaPark. One click downloads the skin and converts it to the target game chosen above." } },
            { "parkFound", new[] { "{0} Skins geladen", "{0} skins loaded" } },
            { "parkError", new[] { "ManiaPark nicht erreichbar: {0}", "ManiaPark not reachable: {0}" } },
            { "parkSaved", new[] { "„{0}“ gespeichert in {1}", "“{0}” saved to {1}" } },
            { "oldCar", new[] { "Altes Auto", "Classic car" } },
            { "newCar", new[] { "Neues Auto", "New car" } },
            { "oldCarTip", new[] { "Das alte Stadium-Auto (TMNF/TM2). Im Zielspiel TM2020 kommt es als Modell-Paket von bmx22c & DRUNUB, das beim ersten Mal von ManiaPark geladen wird. Skins vom alten Auto werden dabei 1:1 übernommen.", "The classic stadium car (TMNF/TM2). In TM2020 it comes as a model package by bmx22c & DRUNUB, downloaded from ManiaPark on first use. Classic-car skins are carried over 1:1." } },
            { "carSportTip", new[] { "Das TM2020-Auto (CarSport). In TMNF/TM2 kommt es als Modell-Paket von JustSpeeding, das beim ersten Mal von ManiaPark geladen wird. TM2020-Skins werden dabei 1:1 übernommen.", "The TM2020 car (CarSport). In TMNF/TM2 it comes as a model package by JustSpeeding, downloaded from ManiaPark on first use. TM2020 skins are carried over 1:1." } },
            { "baseLoading", new[] { "Lade das Modell-Paket „{0}“ von ManiaPark …", "Downloading model package “{0}” from ManiaPark …" } },
            { "baseError", new[] { "Das Modell-Paket konnte nicht geladen werden: {0}", "Could not download the model package: {0}" } },
            { "detailPkg", new[] { "Modell: {0}", "Model: {0}" } },
            { "stepPrepare", new[] { "Bereite vor …", "Preparing …" } },
            { "stepWait", new[] { "Wartet, bis es dran ist …", "Waiting for its turn …" } },
            { "stepRead", new[] { "Lese Lackierung …", "Reading paint …" } },
            { "stepCopy", new[] { "Übernehme Lackierung 1:1 …", "Carrying paint over 1:1 …" } },
            { "stepMap", new[] { "Rechne Lackierung aufs andere Auto um …", "Mapping paint onto the other car …" } },
            { "stepEncode", new[] { "Komprimiere Texturen …", "Compressing textures …" } },
            { "stepIcon", new[] { "Rendere Garagen-Icon …", "Rendering garage icon …" } },
            { "stepPack", new[] { "Packe Skin …", "Packing skin …" } },
            { "stepDone", new[] { "Fertig", "Done" } },
            { "stepConnect", new[] { "Verbinde mit ManiaPark …", "Connecting to ManiaPark …" } },
            { "stepDownload", new[] { "Lade von ManiaPark … {0} / {1} MB", "Downloading from ManiaPark … {0} / {1} MB" } },
            { "stepDownloadN", new[] { "Lade von ManiaPark … {0} MB", "Downloading from ManiaPark … {0} MB" } },
            { "stepDetect", new[] { "Prüfe Skin …", "Checking skin …" } },
            { "stepSave", new[] { "Speichere …", "Saving …" } },
            { "progTitle", new[] { "Konvertiere {0} von {1}: {2}", "Converting {0} of {1}: {2}" } },
            { "progDone", new[] { "Fertig – {0} Skin(s) konvertiert", "Done – {0} skin(s) converted" } },
            { "progDoneErr", new[] { "{0} fertig, {1} mit Fehler", "{0} done, {1} failed" } },
            { "progErrHint", new[] { "Fahr mit der Maus über die rote Karte, dann siehst du den Grund.", "Hover the red card to see why." } },
            { "progFailed", new[] { "Hat nicht geklappt", "That didn't work" } },
            { "progSaved", new[] { "„{0}“ gespeichert", "“{0}” saved" } },
            { "progCustom", new[] { "Eigenes 3D-Modell – lässt sich nicht umrechnen", "Custom 3D model – can't be converted" } },
            { "hint2020", new[] { "In Trackmania: Garage → Skin hochladen → Models\\CarSport.", "In Trackmania: Garage → Upload skin → Models\\CarSport." } },
            { "hintOld", new[] { "Im Spiel unter Profil → Auto auswählen (ggf. Spiel neu starten).", "In game: Profile → choose car (restart the game if needed)." } },
        };

        public static string S(string key)
        {
            string[] v;
            if (!T.TryGetValue(key, out v)) return key;
            return Lang == "en" ? v[1] : v[0];
        }

        public static void Apply(ResourceDictionary r)
        {
            foreach (var k in T.Keys) r["t." + k] = S(k);
        }
    }

    // ------------------------------------------------------------------ Farben
    static class Theme
    {
        public static bool Dark = true;
        static ResourceDictionary res;

        static readonly Dictionary<string, string[]> C = new Dictionary<string, string[]>
        {
            { "Bg", new[] { "#111418", "#F3F5F8" } },
            { "Panel", new[] { "#171B21", "#FFFFFF" } },
            { "Card", new[] { "#1C2128", "#FFFFFF" } },
            { "CardHover", new[] { "#222832", "#F7F9FB" } },
            { "Line", new[] { "#2A323D", "#DDE2E9" } },
            { "Txt", new[] { "#E8ECF1", "#161A1F" } },
            { "TxtSoft", new[] { "#C3CBD5", "#3A434E" } },
            { "Muted", new[] { "#8B96A4", "#6B7685" } },
            { "Accent", new[] { "#2BD67B", "#17A85C" } },
            { "AccentFg", new[] { "#08140D", "#FFFFFF" } },
            { "AccentSoft", new[] { "#1A2BD67B", "#1A17A85C" } },
            { "Danger", new[] { "#FF6363", "#D93A3A" } },
            { "Info", new[] { "#5AA9FF", "#2D7DD2" } },
            { "Warn", new[] { "#F2B33D", "#C98A12" } },
            { "WarnSoft", new[] { "#26F2B33D", "#22F2B33D" } },
            { "TrackOff", new[] { "#2F3742", "#D5DBE3" } },
            { "Overlay", new[] { "#B3000000", "#66000000" } },
        };

        public static void Apply(ResourceDictionary r, Window w)
        {
            res = r;
            foreach (var kv in C)
            {
                var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(kv.Value[Dark ? 0 : 1]));
                b.Freeze();
                r[kv.Key] = b;
            }
            if (w != null) DarkTitleBar(w, Dark);
        }

        public static Brush B(string key) { return res != null && res.Contains(key) ? (Brush)res[key] : Brushes.Gray; }

        public static Brush Tint(string key, byte alpha)
        {
            var c = ((SolidColorBrush)B(key)).Color;
            var b = new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
            b.Freeze();
            return b;
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public static void DarkTitleBar(Window w, bool dark)
        {
            try
            {
                var h = new WindowInteropHelper(w).Handle;
                if (h == IntPtr.Zero) return;
                int v = dark ? 1 : 0;
                if (DwmSetWindowAttribute(h, 20, ref v, 4) != 0) DwmSetWindowAttribute(h, 19, ref v, 4);
            }
            catch { }
        }

        public static bool SystemPrefersDark()
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    return v is int && (int)v == 0;
                }
            }
            catch { return true; }
        }

        // Chip-Farben: Schluessel -> (Vordergrund, Hintergrund, Rand)
        public static Brush ChipFg(string key) { return B(key); }
        public static Brush ChipBg(string key) { return Tint(key, (byte)(Dark ? 30 : 24)); }
        public static Brush ChipLine(string key) { return Tint(key, (byte)(Dark ? 70 : 80)); }
    }

    // ------------------------------------------------------------------ Einstellungen
    sealed class Settings
    {
        public string Lang = "de";
        public string Theme = "auto";
        public int Gloss = 65, Metal = 0;
        public bool GlossFromAlpha;
        public bool Hd = true;
        public Target Target = Target.TM2020;
        public bool ShowTmnf = true, ShowTm2 = true, ShowT2020 = true;
        public int ParkGame = 0;
        public bool ParkTop = true;
        public string Tab = "local";
        public SkinKind CarTm2020 = SkinKind.CarSport, CarTmnf = SkinKind.StadiumCar, CarTm2 = SkinKind.StadiumCar;
        public SkinKind CarFor(Target t) { return t == Target.TM2020 ? CarTm2020 : t == Target.TMNF ? CarTmnf : CarTm2; }
        public void SetCar(Target t, SkinKind k) { if (t == Target.TM2020) CarTm2020 = k; else if (t == Target.TMNF) CarTmnf = k; else CarTm2 = k; }

        static string PathFile
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SecondSkin", "settings.txt"); }
        }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(PathFile))
                {
                    s.Lang = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de" ? "de" : "en";
                    return s;
                }
                foreach (var line in File.ReadAllLines(PathFile, Encoding.UTF8))
                {
                    int i = line.IndexOf('='); if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    int n; Target t;
                    switch (k)
                    {
                        case "lang": s.Lang = v == "en" ? "en" : "de"; break;
                        case "theme": s.Theme = v; break;
                        case "gloss": if (int.TryParse(v, out n)) s.Gloss = Math.Max(0, Math.Min(100, n)); break;
                        case "metal": if (int.TryParse(v, out n)) s.Metal = Math.Max(0, Math.Min(100, n)); break;
                        case "glossFromAlpha": s.GlossFromAlpha = v == "1"; break;
                        case "hd": s.Hd = v != "0"; break;
                        case "target": if (Enum.TryParse(v, out t)) s.Target = t; break;
                        case "showTmnf": s.ShowTmnf = v != "0"; break;
                        case "showTm2": s.ShowTm2 = v != "0"; break;
                        case "showT2020": s.ShowT2020 = v != "0"; break;
                        case "parkGame": if (int.TryParse(v, out n) && n >= 0 && n <= 2) s.ParkGame = n; break;
                        case "parkTop": s.ParkTop = v != "0"; break;
                        case "tab": s.Tab = v == "park" ? "park" : "local"; break;
                        case "oldCar": if (v == "1") s.CarTm2020 = SkinKind.StadiumCar; break;
                        case "carTM2020": s.CarTm2020 = v == "StadiumCar" ? SkinKind.StadiumCar : SkinKind.CarSport; break;
                        case "carTMNF": s.CarTmnf = v == "CarSport" ? SkinKind.CarSport : SkinKind.StadiumCar; break;
                        case "carTM2": s.CarTm2 = v == "CarSport" ? SkinKind.CarSport : SkinKind.StadiumCar; break;
                    }
                }
            }
            catch (Exception ex) { App.Log("Einstellungen laden: " + ex.Message); }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PathFile));
                File.WriteAllLines(PathFile, new[]
                {
                    "lang=" + Lang, "theme=" + Theme, "gloss=" + Gloss, "metal=" + Metal,
                    "glossFromAlpha=" + (GlossFromAlpha ? "1" : "0"), "hd=" + (Hd ? "1" : "0"), "target=" + Target,
                    "showTmnf=" + (ShowTmnf ? "1" : "0"), "showTm2=" + (ShowTm2 ? "1" : "0"), "showT2020=" + (ShowT2020 ? "1" : "0"),
                    "parkGame=" + ParkGame, "parkTop=" + (ParkTop ? "1" : "0"), "tab=" + Tab, "carTM2020=" + CarTm2020, "carTMNF=" + CarTmnf, "carTM2=" + CarTm2
                }, Encoding.UTF8);
            }
            catch (Exception ex) { App.Log("Einstellungen speichern: " + ex.Message); }
        }
    }

    // ------------------------------------------------------------------ Listeneintrag (lokal)
    enum State { Ready, Exists, Same, Custom, NoDiffuse, BadZip, Queued, Working, Done, Error }

    abstract class Notify : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        protected void Raise(string p) { var h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs(p)); }
        public void RaiseAll() { Raise(null); }

        // Weicher Fortschritt: die Anzeige gleitet zum Ziel und kriecht danach langsam
        // Richtung "Decke" (naechster Schritt), damit lange Schritte nicht stehen bleiben.
        double shown, goal, ceil;
        public double Progress { get { return shown; } set { SetGoal(value, value); } }
        public void SetGoal(double g, double c)
        {
            goal = Math.Max(goal, Clamp(g));
            ceil = Math.Max(goal, Clamp(c));
            Smooth.Add(this);
        }
        public void ResetProgress() { shown = goal = ceil = 0; Raise("Progress"); }
        public void Freeze() { goal = ceil = shown; }
        static double Clamp(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

        internal bool Tick(double dt)
        {
            bool catchUp = shown < goal - 0.001;
            double t = catchUp ? goal : ceil;
            double nv = shown + (t - shown) * (1 - Math.Exp(-(catchUp ? 9.0 : 0.6) * dt));
            if (catchUp && goal - nv < 0.0015) nv = goal;
            if (nv != shown) { shown = nv; Raise("Progress"); }
            return shown < ceil - 0.0015;
        }
    }

    static class Smooth
    {
        static readonly List<Notify> active = new List<Notify>();
        static readonly Stopwatch clock = new Stopwatch();
        static bool hooked;
        static double last;

        public static void Add(Notify n)
        {
            if (!active.Contains(n)) active.Add(n);
            if (hooked) return;
            hooked = true; clock.Restart(); last = 0;
            CompositionTarget.Rendering += OnFrame;
        }

        static void OnFrame(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds, dt = Math.Min(0.1, now - last);
            last = now;
            for (int i = active.Count - 1; i >= 0; i--)
                if (!active[i].Tick(dt)) active.RemoveAt(i);
            if (active.Count == 0) { CompositionTarget.Rendering -= OnFrame; hooked = false; }
        }
    }

    sealed class Overall : Notify { }

    sealed class SkinItem : Notify
    {
        public SkinInfo Info;
        public Target Game;          // Herkunftsspiel
        public string OutPath = "";
        public string ErrorText = "";
        State state;
        bool selected;
        string step = "";
        ImageSource icon;

        public string Name { get { return Info.Name; } }
        public string GameText { get { return App.GameLabel(Game); } }
        public ImageSource Icon { get { return icon; } set { icon = value; Raise("Icon"); } }
        public State St { get { return state; } set { state = value; if (!CanSelect) selected = false; RaiseAll(); } }
        public string Step { set { step = value ?? ""; Raise("StepText"); Raise("ShowStep"); Raise("ShowDetail"); } }
        public string StepText { get { return step; } }
        // eigenes TMNF-Modell, das in diesem Durchgang nach TM2020 umgebaut wird
        public bool IsModel { get { return Info.Portable && Game != Target.TM2020 && App.CurrentTarget == Target.TM2020; } }
        public bool ShowStep { get { return (state == State.Working || state == State.Queued) && step.Length > 0; } }
        public bool ShowDetail { get { return !ShowStep; } }
        public bool IsWorking { get { return state == State.Working; } }
        public bool IsDone { get { return state == State.Done; } }

        public bool Selected
        {
            get { return selected; }
            set { if (selected == value) return; selected = value && CanSelect; RaiseAll(); if (SelectionChanged != null) SelectionChanged(); }
        }
        public static Action SelectionChanged;

        public bool CanSelect { get { return state == State.Ready || state == State.Exists || state == State.Done || state == State.Error; } }

        public string Detail
        {
            get
            {
                string d = Info.TexW > 0 ? string.Format(L.S("detailTex"), Info.TexW, Info.TexH) : "";
                if (Info.Package) d += " · " + string.Format(L.S("detailPkg"), Info.PackageTitle);
                if (IsModel) d += " · " + L.S("detailModel");
                if (CanSelect && OutPath.Length > 0) d += string.Format(L.S("detailOut"), Path.GetFileName(OutPath));
                return d.TrimStart(' ', '·');
            }
        }

        public string Tip
        {
            get
            {
                switch (state)
                {
                    case State.Custom: return L.S(Info.Portable ? "tipCustomPort" : "tipCustom");
                    case State.Same: return L.S("tipSame");
                    case State.NoDiffuse: return L.S("tipNoDiffuse");
                    case State.BadZip: return L.S("tipBadZip");
                    case State.Error: return ErrorText;
                    default: return Info.Path;
                }
            }
        }

        public string ChipText
        {
            get
            {
                switch (state)
                {
                    case State.Ready: return L.S(IsModel ? "chipModel" : "chipReady");
                    case State.Exists: return L.S("chipExists");
                    case State.Same: return L.S("chipSame");
                    case State.Custom: return L.S("chipCustom");
                    case State.NoDiffuse: return L.S("chipNoDiffuse");
                    case State.BadZip: return L.S("chipBadZip");
                    case State.Queued: return L.S("chipQueued");
                    case State.Working: return L.S("chipWorking");
                    case State.Done: return L.S("chipDone");
                    default: return L.S("chipError");
                }
            }
        }

        string ChipKey
        {
            get
            {
                switch (state)
                {
                    case State.Done: case State.Ready: return "Accent";
                    case State.Working: case State.Queued: return "Info";
                    case State.Custom: case State.Exists: return "Warn";
                    case State.Same: return "Muted";
                    default: return "Danger";
                }
            }
        }

        public Brush ChipFg { get { return Theme.ChipFg(ChipKey); } }
        public Brush ChipBg { get { return Theme.ChipBg(ChipKey); } }
        public Brush ChipLine { get { return Theme.ChipLine(ChipKey); } }
        public Brush CheckLine { get { return selected ? Theme.B("Accent") : Theme.B("Line"); } }
        public Brush CheckFill { get { return selected ? Theme.B("Accent") : Brushes.Transparent; } }
        public bool ShowProgress { get { return state == State.Working || state == State.Queued; } }
        public Brush BarBrush { get { return Theme.B("Info"); } }
    }

    // ------------------------------------------------------------------ ManiaPark-Eintrag
    enum PState { Ready, Loading, Working, Done, Saved, Custom, Error }

    sealed class ParkItem : Notify
    {
        public string AssetId, ImageId, Author, RawName;
        public int Downloads;
        public Target Game;
        public bool OtherCar;
        public string ErrorText = "";
        PState state;
        string step = "";
        ImageSource image;

        public string Name { get { return RawName; } }
        public string GameText { get { return App.GameLabel(Game); } }
        public ImageSource Image { get { return image; } set { image = value; Raise("Image"); } }
        public PState St { get { return state; } set { state = value; RaiseAll(); } }
        public string Step { set { step = value ?? ""; Raise("StepText"); Raise("ShowStep"); Raise("ShowDetail"); } }
        public string StepText { get { return step; } }
        public bool ShowStep { get { return (state == PState.Loading || state == PState.Working) && step.Length > 0; } }
        public bool ShowDetail { get { return !ShowStep; } }
        public bool IsWorking { get { return state == PState.Loading || state == PState.Working; } }
        public bool IsDone { get { return state == PState.Done || state == PState.Saved; } }
        public string Detail { get { return string.Format(L.S("parkDetail"), Author, Downloads.ToString("N0")); } }
        public bool CanAct { get { return state != PState.Loading && state != PState.Working; } }
        public bool ShowProgress { get { return state == PState.Loading || state == PState.Working; } }

        public string ActionText
        {
            get
            {
                if (!CanAct) return L.S("parkBusy");
                return Game == App.CurrentTarget && !App.NonNativeCar ? L.S("parkGet") : string.Format(L.S("parkConvert"), App.TargetText);
            }
        }

        public bool ShowChip { get { return state != PState.Ready || OtherCar; } }

        public string ChipText
        {
            get
            {
                switch (state)
                {
                    case PState.Loading: return L.S("chipLoading");
                    case PState.Working: return L.S("chipWorking");
                    case PState.Done: return L.S("chipDone");
                    case PState.Saved: return L.S("chipSaved");
                    case PState.Custom: return L.S("chipCustom");
                    case PState.Error: return L.S("chipError");
                    default: return OtherCar ? L.S("chipOtherCar") : "";
                }
            }
        }

        string ChipKey
        {
            get
            {
                switch (state)
                {
                    case PState.Loading: case PState.Working: return "Info";
                    case PState.Done: case PState.Saved: return "Accent";
                    case PState.Error: return "Danger";
                    default: return "Warn";
                }
            }
        }

        public string Tip
        {
            get
            {
                if (state == PState.Error) return ErrorText;
                if (state == PState.Custom) return L.S("tipCustom");
                return OtherCar ? L.S("tipOtherCar") : null;
            }
        }

        public Brush ChipFg { get { return Theme.ChipFg(ChipKey); } }
        public Brush ChipBg { get { return Theme.ChipBg(ChipKey); } }
        public Brush ChipLine { get { return Theme.ChipLine(ChipKey); } }
    }

    // ------------------------------------------------------------------ App
    public static class App
    {
        public const string Version = "2.4.1";
        const string Park = "https://maniapark.com";
        static string logPath;
        static Window win;
        static Settings settings;
        static readonly List<string> loadErrors = new List<string>();
        static readonly ObservableCollection<SkinItem> items = new ObservableCollection<SkinItem>();
        static readonly ObservableCollection<ParkItem> parkItems = new ObservableCollection<ParkItem>();
        static readonly List<string> manualZips = new List<string>();
        static bool busy;
        static HttpClient http;
        static string parkLastId;
        static int parkSearchToken;
        static readonly SemaphoreSlim convertGate = new SemaphoreSlim(1);
        static readonly SemaphoreSlim imageGate = new SemaphoreSlim(4);

        internal static Target CurrentTarget { get { return settings.Target; } }
        internal static SkinKind CurrentCar { get { return settings.CarFor(settings.Target); } }
        internal static bool NonNativeCar { get { return CurrentCar != Converter.NativeCar(settings.Target); } }
        internal static string TargetText
        {
            get { return GameLabel(settings.Target) + (NonNativeCar ? " (" + L.S(CurrentCar == SkinKind.StadiumCar ? "oldCar" : "newCar") + ")" : ""); }
        }

        static FrameworkElement root;
        static T F<T>(string name) where T : class { return root.FindName(name) as T; }

        // Einbettung in Second Life: Rueckweg ins Menue und gemeinsames Hell/Dunkel + Sprache
        public static Action OnBack;
        public static Action<bool> ThemeToggled;
        public static Action<string> LangToggled;
        public static bool Busy { get { return busy; } }

        public static void Log(string msg)
        {
            try
            {
                if (logPath == null)
                {
                    string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SecondSkin");
                    Directory.CreateDirectory(dir);
                    logPath = Path.Combine(dir, "secondskin.log");
                }
                File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }

        static Stream Res(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }

        // GBX.NET & Co. stecken gepackt in der Exe und werden bei Bedarf geladen
        static readonly Dictionary<string, Assembly> libs = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);
        static App() { AppDomain.CurrentDomain.AssemblyResolve += ResolveLib; }

        static Assembly ResolveLib(object sender, ResolveEventArgs e)
        {
            string name = new AssemblyName(e.Name).Name;
            lock (libs)
            {
                Assembly a;
                if (libs.TryGetValue(name, out a)) return a;
                using (var s = Res("lib." + name + ".dll"))
                {
                    if (s == null) return null;
                    using (var z = new DeflateStream(s, CompressionMode.Decompress))
                    using (var ms = new MemoryStream()) { z.CopyTo(ms); a = Assembly.Load(ms.ToArray()); }
                }
                libs[name] = a;
                return a;
            }
        }

        static Upscaler upscaler;
        static Upscaler GetUpscaler()
        {
            lock (libs)
            {
                if (upscaler == null)
                    using (var s = Res("upscale_v3.bin")) upscaler = Upscaler.Load(s);
                return upscaler;
            }
        }

        // ---------------------------------------------------------- Pfade
        static string Docs { get { return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments); } }
        static string TmSkins { get { return Path.Combine(Docs, "Trackmania", "Skins"); } }
        static string MpSkins { get { return Path.Combine(Docs, "ManiaPlanet", "Skins"); } }
        static string CacheDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SecondSkin", "cache"); } }

        internal static string GameLabel(Target g) { return g == Target.TM2020 ? "TM2020" : g == Target.TMNF ? "TMNF" : "TM2"; }

        static string SrcDir(Target g)
        {
            switch (g)
            {
                case Target.TMNF: return Path.Combine(TmSkins, "Vehicles", "StadiumCar");
                case Target.TM2: return Path.Combine(MpSkins, "Vehicles", "StadiumCar");
                default: return Path.Combine(TmSkins, "Models", "CarSport");
            }
        }

        static string TargetDir(Target t) { return SrcDir(t); }
        static string TargetDir(Target t, SkinKind car)
        {
            if (t == Target.TM2 && car == SkinKind.CarSport) return Path.Combine(MpSkins, "Models", "StadiumCar");
            return SrcDir(t);
        }

        static readonly Regex tagRx = new Regex(@"\s*\((TMNF|TM2|TM2020|TM1)(, (StadiumCar|CarSport|3D))?\)$|\s*\((StadiumCar|CarSport)\)$", RegexOptions.IgnoreCase);
        static readonly Regex tmCodes = new Regex(@"\$([0-9a-fA-F]{3}|[0-9a-fA-F]{1,2}(?![0-9a-fA-F])|[gGiIlLmMnNoOsStTwWzZ<>\[\]]|\$)");

        static string CleanName(string n)
        {
            n = tmCodes.Replace(n ?? "", m => m.Value == "$$" ? "$" : "");
            foreach (var c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_');
            n = n.Trim().TrimEnd('.');
            if (n.Length > 80) n = n.Substring(0, 80).Trim();
            return n.Length == 0 ? "Skin" : n;
        }

        static string OutFor(string name, Target srcGame, Target target, SkinKind car)
        {
            string tag = GameLabel(srcGame) + (car != Converter.NativeCar(target) ? ", " + (car == SkinKind.StadiumCar ? "StadiumCar" : "CarSport") : "");
            return Path.Combine(TargetDir(target, car), tagRx.Replace(CleanName(name), "") + " (" + tag + ").zip");
        }

        static string OutForModel(string name, Target srcGame)
        {
            return Path.Combine(TargetDir(Target.TM2020), tagRx.Replace(CleanName(name), "") + " (" + GameLabel(srcGame) + ", 3D).zip");
        }

        // Modell-Paket sicherstellen (einmalig von ManiaPark laden)
        static async Task<bool> EnsurePackage(Target t, SkinKind car, Action<string> onStep = null)
        {
            var spec = Converter.SpecFor(t, car);
            if (spec == null) return true;
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SecondSkin", "base");
            string path = Path.Combine(dir, "pkg_" + spec.Asset + ".zip");
            Func<string, bool> valid = p =>
            {
                try
                {
                    using (var z = System.IO.Compression.ZipFile.OpenRead(p))
                        return spec.Paint.All(n => z.Entries.Any(e => e.Name.Equals(n, StringComparison.OrdinalIgnoreCase)))
                            && z.Entries.Any(e => e.Name.EndsWith(".gbx", StringComparison.OrdinalIgnoreCase));
                }
                catch { return false; }
            };
            if (File.Exists(path) && valid(path)) { Converter.PackagePaths[spec.Asset] = path; return true; }
            F<TextBlock>("txtStatus").Text = string.Format(L.S("baseLoading"), spec.Title);
            if (onStep != null) onStep(F<TextBlock>("txtStatus").Text);
            try
            {
                Directory.CreateDirectory(dir);
                var bytes = await http.GetByteArrayAsync(Park + "/skin/" + spec.Asset + "/download");
                File.WriteAllBytes(path + ".part", bytes);
                if (!valid(path + ".part")) throw new InvalidDataException("Paket unvollständig");
                if (File.Exists(path)) File.Delete(path);
                File.Move(path + ".part", path);
                Converter.PackagePaths[spec.Asset] = path;
                Log("Modell-Paket geladen: " + spec.Title + " -> " + path);
                return true;
            }
            catch (Exception ex)
            {
                Log("Modell-Paket " + spec.Asset + ": " + ex);
                F<TextBlock>("txtStatus").Text = string.Format(L.S("baseError"), ex.Message);
                return false;
            }
        }

        static readonly string[] otherCars = { "canyon", "valley", "lagoon", "rally", "snow", "desert", "coast", "bay", "island", "speedcar", "sportcar", "american", "pickup" };

        // ---------------------------------------------------------- Start
        // Eigenstaendig (ohne Second Life)
        [STAThread]
        public static int Main(string[] args)
        {
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Fatal(e.ExceptionObject as Exception);
            try
            {
                var app = new Application();
                app.DispatcherUnhandledException += (s, e) => { Fatal(e.Exception); e.Handled = true; };
                var w = new Window { Title = "Second Skin", Width = 1000, Height = 780, MinWidth = 760, MinHeight = 580, WindowStartupLocation = WindowStartupLocation.CenterScreen };
                w.Content = Create(w, args, null);
                w.Icon = Logo();
                w.SourceInitialized += (s, e) => Theme.DarkTitleBar(w, Theme.Dark);
                return app.Run(w);
            }
            catch (Exception ex) { Fatal(ex); return 1; }
        }

        static BitmapImage logoImg;
        public static BitmapImage Logo()
        {
            if (logoImg != null) return logoImg;
            var logo = new BitmapImage();
            using (var s = Res("logo.png"))
            {
                var ms = new MemoryStream(); s.CopyTo(ms); ms.Position = 0;
                logo.BeginInit(); logo.CacheOption = BitmapCacheOption.OnLoad; logo.StreamSource = ms; logo.EndInit(); logo.Freeze();
            }
            return logoImg = logo;
        }

        // Baut die Oberflaeche und gibt sie zurueck (Second Life setzt sie in sein Fenster)
        public static FrameworkElement Create(Window host, string[] args, Action onBack)
        {
            win = host;
            OnBack = onBack;
            settings = Settings.Load();
            L.Lang = settings.Lang;
            Theme.Dark = settings.Theme == "auto" ? Theme.SystemPrefersDark() : settings.Theme == "dark";
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)12288; } catch { }
            http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("SecondSkin/" + Version + " (by FinoE5)");

            string xaml;
            using (var r = new StreamReader(Res("ui.xaml"), Encoding.UTF8)) xaml = r.ReadToEnd();
            root = (FrameworkElement)XamlReader.Parse(xaml);
            Theme.Apply(root.Resources, null);
            L.Apply(root.Resources);
            F<Image>("imgLogo").Source = Logo();
            if (onBack != null)
            {
                var back = F<Button>("btnBack");
                back.Visibility = Visibility.Visible;
                back.Click += (s, e) => { settings.Save(); OnBack(); };
            }

            Converter.ExtraDecoder = DecodeWpf;
            LoadMappings();
            Wire();
            if (args != null) foreach (var a in args) if (File.Exists(a) && a.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) { manualZips.Add(a); }
            Scan();
            return root;
        }

        // von Second Life aufgerufen, wenn ein anderes Werkzeug Hell/Dunkel oder die Sprache umgestellt hat
        public static void SetTheme(bool dark)
        {
            if (root == null) return;
            Theme.Dark = dark;
            settings.Theme = dark ? "dark" : "light"; settings.Save();
            Theme.Apply(root.Resources, win);
            RefreshAll();
        }

        public static void SetLanguage(string lang)
        {
            if (root == null || L.Lang == lang) return;
            SetLang(lang, false);
        }

        public static void SaveSettings() { if (settings != null) settings.Save(); }

        static void Fatal(Exception ex)
        {
            Log("FEHLER: " + ex);
            MessageBox.Show((L.Lang == "en" ? "Something went wrong:\n\n" : "Da ist etwas schiefgelaufen:\n\n") + (ex == null ? "?" : ex.Message) +
                            "\n\nDetails: " + logPath, "Second Skin", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        static void LoadMappings()
        {
            Func<string, Lut> lut = n => { using (var s = Res(n)) return Lut.Load(s); };
            Func<string, IconTemplate> ic = n => { using (var s = Res(n)) return IconTemplate.Load(s); };
            try { Converter.StToCs = lut("lut_st2cs.bin"); } catch (Exception ex) { loadErrors.Add("StadiumCar→CarSport: " + ex.Message); }
            try { Converter.CsToSt = lut("lut_cs2st.bin"); } catch (Exception ex) { loadErrors.Add("CarSport→StadiumCar: " + ex.Message); }
            try { Converter.Icon = ic("icon_cs.bin"); } catch (Exception ex) { Log("Icon-Vorlage CarSport: " + ex.Message); }
            try { Converter.IconSt = ic("icon_st.bin"); } catch (Exception ex) { Log("Icon-Vorlage StadiumCar: " + ex.Message); }
            foreach (var e in loadErrors) Log("Zuordnung: " + e);
            ModelConverter.GetUpscaler = GetUpscaler;
            ModelConverter.Log = Log;
        }

        static void UpdateBanner()
        {
            var b = F<Border>("banner");
            if (loadErrors.Count > 0) { F<TextBlock>("txtBanner").Text = string.Format(L.S("bannerLutErr"), string.Join("; ", loadErrors)); b.Visibility = Visibility.Visible; }
            else b.Visibility = Visibility.Collapsed;
            F<TextBlock>("txtVersion").Text = "Second Skin " + Version;
            int size = Converter.StToCs != null ? Converter.StToCs.Size : 2048;
            F<TextBlock>("txtLutInfo").Text = string.Format(L.S("lutInfo"), size) + "\n\n" + L.S("credits");
        }

        // ---------------------------------------------------------- Verdrahtung
        static void Wire()
        {
            F<ItemsControl>("list").ItemsSource = items;
            F<ItemsControl>("parkList").ItemsSource = parkItems;
            SkinItem.SelectionChanged = UpdateFooter;
            UpdateBanner();

            F<Button>("btnRefresh").Click += (s, e) => Scan();
            F<Button>("btnTheme").Click += (s, e) =>
            {
                Theme.Dark = !Theme.Dark;
                settings.Theme = Theme.Dark ? "dark" : "light"; settings.Save();
                Theme.Apply(root.Resources, win);
                RefreshAll();
                if (ThemeToggled != null) ThemeToggled(Theme.Dark);
            };
            F<Button>("btnSettings").Click += (s, e) => ShowSettings(true);
            F<Button>("btnSettingsDone").Click += (s, e) => ShowSettings(false);
            F<Button>("btnOpenAfter").Click += (s, e) => OpenFolder(TargetDir(settings.Target));
            F<Button>("btnAdd").Click += (s, e) => PickZips();
            F<Button>("btnAll").Click += (s, e) =>
            {
                bool any = items.Any(i => i.CanSelect && !i.Selected);
                foreach (var it in items) it.Selected = any;
                UpdateFooter();
            };
            F<Button>("btnConvert").Click += async (s, e) => await ConvertSelected();

            // Reiter
            var rbL = F<RadioButton>("rbTabLocal"); var rbP = F<RadioButton>("rbTabPark");
            rbL.IsChecked = settings.Tab != "park"; rbP.IsChecked = settings.Tab == "park";
            rbL.Checked += (s, e) => SetTab("local");
            rbP.Checked += (s, e) => SetTab("park");

            // Ziel
            var tb = new Dictionary<Target, RadioButton> { { Target.TM2020, F<RadioButton>("rbT2020") }, { Target.TMNF, F<RadioButton>("rbTnf") }, { Target.TM2, F<RadioButton>("rbTm2") } };
            foreach (var kv in tb)
            {
                kv.Value.IsChecked = settings.Target == kv.Key;
                var t = kv.Key;
                kv.Value.Checked += (s, e) =>
                {
                    settings.Target = t; settings.Save();
                    SyncCarButtons();
                    Reevaluate();
                };
            }

            // Modell bei TM2020
            SyncCarButtons();
            F<RadioButton>("rbCarSport").Checked += (s, e) => { if (syncing) return; settings.SetCar(settings.Target, SkinKind.CarSport); settings.Save(); Reevaluate(); };
            F<RadioButton>("rbOldCar").Checked += (s, e) => { if (syncing) return; settings.SetCar(settings.Target, SkinKind.StadiumCar); settings.Save(); Reevaluate(); };

            // Filter
            var ft = new[] { Tuple.Create("fTmnf", Target.TMNF), Tuple.Create("fTm2", Target.TM2), Tuple.Create("fT2020", Target.TM2020) };
            foreach (var f in ft)
            {
                var b = F<ToggleButton>(f.Item1);
                b.IsChecked = ShowGame(f.Item2);
                var g = f.Item2;
                b.Checked += (s, e) => { SetShow(g, true); Scan(); };
                b.Unchecked += (s, e) => { SetShow(g, false); Scan(); };
            }

            // Sprache, Lack
            var rbDe = F<RadioButton>("rbDe"); var rbEn = F<RadioButton>("rbEn");
            rbDe.IsChecked = L.Lang != "en"; rbEn.IsChecked = L.Lang == "en";
            rbDe.Checked += (s, e) => SetLang("de");
            rbEn.Checked += (s, e) => SetLang("en");
            var slG = F<Slider>("slGloss"); var slM = F<Slider>("slMetal"); var cb = F<CheckBox>("cbAlpha");
            slG.Value = settings.Gloss; slM.Value = settings.Metal; cb.IsChecked = settings.GlossFromAlpha;
            F<TextBlock>("txtGloss").Text = settings.Gloss + " %"; F<TextBlock>("txtMetal").Text = settings.Metal + " %";
            slG.ValueChanged += (s, e) => { settings.Gloss = (int)slG.Value; F<TextBlock>("txtGloss").Text = settings.Gloss + " %"; };
            slM.ValueChanged += (s, e) => { settings.Metal = (int)slM.Value; F<TextBlock>("txtMetal").Text = settings.Metal + " %"; };
            cb.Checked += (s, e) => settings.GlossFromAlpha = true;
            cb.Unchecked += (s, e) => settings.GlossFromAlpha = false;
            var cbHd = F<CheckBox>("cbHd");
            cbHd.IsChecked = settings.Hd;
            cbHd.Checked += (s, e) => settings.Hd = true;
            cbHd.Unchecked += (s, e) => settings.Hd = false;

            // ManiaPark
            var txt = F<TextBox>("txtSearch");
            txt.TextChanged += (s, e) => F<TextBlock>("txtSearchHint").Visibility = txt.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            txt.KeyDown += async (s, e) => { if (e.Key == Key.Enter) await ParkSearch(false); };
            F<Button>("btnSearch").Click += async (s, e) => await ParkSearch(false);
            F<Button>("btnMore").Click += async (s, e) => await ParkSearch(true);
            var pg = new[] { F<RadioButton>("rbGTm1"), F<RadioButton>("rbGTm2"), F<RadioButton>("rbG2020") };
            for (int i = 0; i < 3; i++)
            {
                pg[i].IsChecked = settings.ParkGame == i;
                int gi = i;
                pg[i].Checked += async (s, e) => { settings.ParkGame = gi; settings.Save(); if (settings.Tab == "park") await ParkSearch(false); };
            }
            F<RadioButton>("rbSortTop").IsChecked = settings.ParkTop;
            F<RadioButton>("rbSortNew").IsChecked = !settings.ParkTop;
            F<RadioButton>("rbSortTop").Checked += async (s, e) => { settings.ParkTop = true; settings.Save(); await ParkSearch(false); };
            F<RadioButton>("rbSortNew").Checked += async (s, e) => { settings.ParkTop = false; settings.Save(); await ParkSearch(false); };
            F<ItemsControl>("parkList").AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnParkClick));

            // Ziehen und Ablegen
            root.DragOver += (s, e) =>
            {
                bool ok = HasZips(e) && !busy;
                e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
                F<Border>("dropHint").Visibility = ok ? Visibility.Visible : Visibility.Collapsed;
                e.Handled = true;
            };
            root.DragLeave += (s, e) => F<Border>("dropHint").Visibility = Visibility.Collapsed;
            root.Drop += (s, e) =>
            {
                F<Border>("dropHint").Visibility = Visibility.Collapsed;
                if (busy) return;
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files == null) return;
                if (settings.Tab != "local") F<RadioButton>("rbTabLocal").IsChecked = true;
                foreach (var f in files)
                {
                    if (Directory.Exists(f)) foreach (var z in Directory.GetFiles(f, "*.zip")) AddManual(z);
                    else if (f.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) AddManual(f);
                }
                UpdateFooter();
            };
            win.Closing += (s, e) => settings.Save();
            WireFooter();
            root.Loaded += (s, e) => FadeIn(F<Grid>("mainGrid"), 0, 14, 380);
            SetTab(settings.Tab);
        }

        static bool syncing;
        static void SyncCarButtons()
        {
            syncing = true;
            F<RadioButton>("rbCarSport").IsChecked = CurrentCar == SkinKind.CarSport;
            F<RadioButton>("rbOldCar").IsChecked = CurrentCar == SkinKind.StadiumCar;
            syncing = false;
        }

        static bool ShowGame(Target g) { return g == Target.TMNF ? settings.ShowTmnf : g == Target.TM2 ? settings.ShowTm2 : settings.ShowT2020; }
        static void SetShow(Target g, bool v)
        {
            if (g == Target.TMNF) settings.ShowTmnf = v; else if (g == Target.TM2) settings.ShowTm2 = v; else settings.ShowT2020 = v;
            settings.Save();
        }

        static void SetTab(string tab)
        {
            settings.Tab = tab; settings.Save();
            bool local = tab == "local";
            F<Grid>("localPanel").Visibility = local ? Visibility.Visible : Visibility.Collapsed;
            F<Grid>("parkPanel").Visibility = local ? Visibility.Collapsed : Visibility.Visible;
            FadeIn(F<Grid>(local ? "localPanel" : "parkPanel"), local ? -16 : 16, 0, 260);
            F<Button>("btnAll").Visibility = local ? Visibility.Visible : Visibility.Collapsed;
            F<Button>("btnConvert").Visibility = local ? Visibility.Visible : Visibility.Collapsed;
            if (!local && parkItems.Count == 0)
            {
                F<TextBlock>("txtParkEmpty").Text = L.S("parkStart");
                F<Border>("parkEmpty").Visibility = Visibility.Visible;
                var _ = ParkSearch(false);
            }
            UpdateFooter();
        }

        static bool HasZips(DragEventArgs e)
        {
            var f = e.Data.GetData(DataFormats.FileDrop) as string[];
            return f != null && f.Any(x => Directory.Exists(x) || x.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
        }

        static int settingsAnim;
        static void ShowSettings(bool show)
        {
            var ov = F<Grid>("settingsOverlay");
            var sc = F<Border>("settingsCard").RenderTransform as ScaleTransform;
            int token = ++settingsAnim;
            if (show)
            {
                ov.Visibility = Visibility.Visible;
                ov.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, Ms(180)));
                if (sc != null && !sc.IsFrozen)
                {
                    var a = new DoubleAnimation(0.92, 1, Ms(300)) { EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 } };
                    sc.BeginAnimation(ScaleTransform.ScaleXProperty, a);
                    sc.BeginAnimation(ScaleTransform.ScaleYProperty, a);
                }
            }
            else
            {
                var fade = new DoubleAnimation(0, Ms(160));
                fade.Completed += (s, e) => { if (token == settingsAnim) ov.Visibility = Visibility.Collapsed; };
                ov.BeginAnimation(UIElement.OpacityProperty, fade);
                if (sc != null && !sc.IsFrozen)
                {
                    var a = new DoubleAnimation(0.95, Ms(160)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
                    sc.BeginAnimation(ScaleTransform.ScaleXProperty, a);
                    sc.BeginAnimation(ScaleTransform.ScaleYProperty, a);
                }
                settings.Save();
            }
        }

        // ---------------------------------------------------------- Animationen
        static Duration Ms(double ms) { return new Duration(TimeSpan.FromMilliseconds(ms)); }

        static void FadeIn(UIElement el, double dx, double dy, double ms)
        {
            if (el == null) return;
            var tt = el.RenderTransform as TranslateTransform;
            if (tt == null || tt.IsFrozen) { tt = new TranslateTransform(); el.RenderTransform = tt; }
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            el.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, Ms(ms)));
            tt.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(dx, 0, Ms(ms + 80)) { EasingFunction = ease });
            tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(dy, 0, Ms(ms + 80)) { EasingFunction = ease });
        }

        static void FadeOut(UIElement el, double ms, Action done)
        {
            var a = new DoubleAnimation(0, Ms(ms));
            a.Completed += (s, e) => done();
            el.BeginAnimation(UIElement.OpacityProperty, a);
        }

        // ---------------------------------------------------------- Fortschritt im Fuss
        static readonly Overall overall = new Overall();
        static int footJob;
        static string footKey;
        static DispatcherTimer footTimer;
        const double RingLen = 2 * Math.PI * 18 / 4;   // Umfang in Strichstaerken (40px, Strich 4)

        static void WireFooter()
        {
            overall.PropertyChanged += (s, e) =>
            {
                double p = overall.Progress;
                F<System.Windows.Shapes.Ellipse>("ring").StrokeDashArray = new DoubleCollection { Math.Max(0.001, p * RingLen - 1.0), 100 };
                F<TextBlock>("ringText").Text = Math.Round(p * 100).ToString("0") + "%";
            };
        }

        static int FootBegin(string title, string step)
        {
            int job = ++footJob;
            if (footTimer != null) footTimer.Stop();
            overall.ResetProgress();
            F<TextBlock>("progTitle").Text = title;
            footKey = null;
            SetFootStep(step, "begin");
            var dot = F<System.Windows.Shapes.Ellipse>("doneDot");
            dot.BeginAnimation(UIElement.OpacityProperty, null); dot.Opacity = 0;
            var tick = F<TextBlock>("doneTick");
            tick.BeginAnimation(UIElement.OpacityProperty, null); tick.Opacity = 0;
            var rt = F<TextBlock>("ringText");
            rt.BeginAnimation(UIElement.OpacityProperty, null); rt.Opacity = 1;
            var panel = F<StackPanel>("progressPanel");
            var left = F<StackPanel>("footLeft");
            left.BeginAnimation(UIElement.OpacityProperty, null);
            left.Visibility = Visibility.Collapsed;
            panel.Visibility = Visibility.Visible;
            FadeIn(panel, 0, 10, 220);
            return job;
        }

        static void FootTitle(int job, string title) { if (job == footJob) F<TextBlock>("progTitle").Text = title; }

        static void FootUpdate(int job, double goal, double ceil, string step, string key)
        {
            if (job != footJob) return;
            overall.SetGoal(goal, ceil);
            if (step != null) SetFootStep(step, key);
        }

        static void SetFootStep(string text, string key)
        {
            var t = F<TextBlock>("progStep");
            t.Text = text;
            if (key == footKey) return;
            footKey = key;
            t.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.25, 1, Ms(220)));
        }

        static void FootDone(int job, bool good, string title, string step)
        {
            if (job != footJob) return;
            if (good) overall.Progress = 1; else overall.Freeze();
            F<TextBlock>("progTitle").Text = title;
            SetFootStep(step, "done");
            var dot = F<System.Windows.Shapes.Ellipse>("doneDot");
            dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, good ? "Accent" : "Warn");
            var tick = F<TextBlock>("doneTick");
            tick.Text = good ? "\uE73E" : "\uE7BA";
            var sc = dot.RenderTransform as ScaleTransform;
            if (sc != null && !sc.IsFrozen)
            {
                var pop = new DoubleAnimation(0.4, 1, Ms(480)) { EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.6 } };
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
            }
            dot.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, Ms(200)));
            tick.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, Ms(260)) { BeginTime = TimeSpan.FromMilliseconds(140) });
            F<TextBlock>("ringText").BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, Ms(150)));
            if (footTimer == null)
            {
                footTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4.5) };
                footTimer.Tick += (s, e) =>
                {
                    footTimer.Stop();
                    int j = footJob;
                    FadeOut(F<StackPanel>("progressPanel"), 220, () =>
                    {
                        if (j != footJob) return;
                        F<StackPanel>("progressPanel").Visibility = Visibility.Collapsed;
                        var left = F<StackPanel>("footLeft");
                        left.Visibility = Visibility.Visible;
                        FadeIn(left, 0, 8, 220);
                    });
                };
            }
            footTimer.Stop();
            footTimer.Start();
        }

        static string StepLabel(string st)
        {
            if (string.IsNullOrEmpty(st)) return "";
            return L.S("step" + char.ToUpperInvariant(st[0]) + st.Substring(1));
        }

        // grobe Schaetzung, wo der naechste Schritt beginnt (fuer das Kriechen)
        static double StepCeil(string st, double p)
        {
            switch (st)
            {
                case "read": return 0.14;
                case "copy": case "map": return 0.37;
                case "encode": return Math.Max(p, 0.6);
                case "icon": return Math.Max(p, 0.78);
                case "pack": return 0.97;
                case "model": return Math.Max(p, 0.22);
                case "upscale": return Math.Min(0.8, p + 0.04);
                default: return p;
            }
        }

        static void UpdateGlow()
        {
            var btn = F<Button>("btnConvert");
            var fx = btn.Effect as DropShadowEffect;
            if (fx == null || fx.IsFrozen) return;
            var acc = Theme.B("Accent") as SolidColorBrush;
            if (acc != null && fx.Color != acc.Color) fx.Color = acc.Color;
            fx.BeginAnimation(DropShadowEffect.OpacityProperty, new DoubleAnimation(btn.IsEnabled ? 0.45 : 0, Ms(250)));
        }

        static void SetLang(string lang) { SetLang(lang, true); }
        static void SetLang(string lang, bool broadcast)
        {
            L.Lang = lang; settings.Lang = lang; settings.Save();
            L.Apply(root.Resources);
            var rb = F<RadioButton>(lang == "en" ? "rbEn" : "rbDe");
            if (rb != null && rb.IsChecked != true) rb.IsChecked = true;
            UpdateBanner();
            RefreshAll();
            UpdateFooter();
            if (broadcast && LangToggled != null) LangToggled(lang);
        }

        static void RefreshAll()
        {
            foreach (var it in items) it.RaiseAll();
            foreach (var it in parkItems) it.RaiseAll();
        }

        static void OpenFolder(string dir)
        {
            try { Directory.CreateDirectory(dir); Process.Start("explorer.exe", "\"" + dir + "\""); }
            catch (Exception ex) { Log("Ordner oeffnen: " + ex.Message); }
        }

        static void PickZips()
        {
            var d = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Filter = L.S("zipFilter"), InitialDirectory = Directory.Exists(TmSkins) ? TmSkins : Docs };
            if (d.ShowDialog(win) == true) { foreach (var f in d.FileNames) AddManual(f); UpdateFooter(); }
        }

        // ---------------------------------------------------------- Lokale Skins
        static void Scan()
        {
            if (busy) return;
            items.Clear();
            foreach (var g in new[] { Target.TMNF, Target.TM2, Target.TM2020 })
            {
                if (!ShowGame(g)) continue;
                var dirs = new List<string> { SrcDir(g) };
                if (g == Target.TMNF) dirs.Add(Path.Combine(TmSkins, "Vehicles", "CarCommon"));
                if (g == Target.TM2) dirs.Add(Path.Combine(MpSkins, "Models", "StadiumCar"));
                foreach (var d in dirs)
                {
                    try { if (Directory.Exists(d)) foreach (var z in Directory.GetFiles(d, "*.zip").OrderBy(x => x, StringComparer.OrdinalIgnoreCase)) AddZip(z, g, false); }
                    catch (Exception ex) { Log("Ordner lesen: " + ex.Message); }
                }
            }
            foreach (var m in manualZips.ToList()) if (File.Exists(m)) AddZip(m, null, false);
            F<Button>("btnOpenAfter").Visibility = Visibility.Visible;
            UpdateFooter();
        }

        static void AddManual(string path)
        {
            if (!manualZips.Any(m => string.Equals(m, path, StringComparison.OrdinalIgnoreCase))) manualZips.Add(path);
            AddZip(path, null, true);
        }

        static void AddZip(string path, Target? game, bool select)
        {
            if (items.Any(i => string.Equals(i.Info.Path, path, StringComparison.OrdinalIgnoreCase))) return;
            var info = Converter.Inspect(path, false);
            Target g = game ?? (info.Kind == SkinKind.CarSport && !info.Package ? Target.TM2020 : info.Kind == SkinKind.StadiumCar && info.Package ? Target.TM2020 : Target.TMNF);
            var it = new SkinItem { Info = info, Game = g };
            Evaluate(it);
            items.Add(it);
            if (select && it.CanSelect) it.Selected = true;
            LoadIconAsync(it);
        }

        static void Evaluate(SkinItem it)
        {
            var t = settings.Target;
            it.OutPath = "";
            if (it.Info.Problem == "badZip") it.St = State.BadZip;
            else if (it.Info.Problem == "noDiffuse") it.St = State.NoDiffuse;
            else if (it.Info.CustomModel)
            {
                if (it.IsModel)
                {
                    it.OutPath = OutForModel(it.Info.Name, it.Game);
                    it.St = File.Exists(it.OutPath) ? State.Exists : State.Ready;
                }
                else it.St = State.Custom;
            }
            else if (it.Game == t && it.Info.Kind == CurrentCar)
                it.St = State.Same;
            else
            {
                it.OutPath = OutFor(it.Info.Name, it.Game, t, CurrentCar);
                it.St = File.Exists(it.OutPath) ? State.Exists : State.Ready;
            }
        }

        static void Reevaluate()
        {
            if (!busy) foreach (var it in items) { bool sel = it.Selected; Evaluate(it); if (sel && it.CanSelect) it.Selected = true; }
            foreach (var p in parkItems) p.RaiseAll();
            UpdateFooter();
        }

        static void LoadIconAsync(SkinItem it)
        {
            Task.Run(() =>
            {
                try
                {
                    Img img = null;
                    if (it.OutPath.Length > 0 && File.Exists(it.OutPath) && settings.Target == Target.TM2020)
                    {
                        try
                        {
                            using (var z = System.IO.Compression.ZipFile.OpenRead(it.OutPath))
                            {
                                var e = z.GetEntry("Icon.tga");
                                if (e != null) using (var s = e.Open()) using (var m = new MemoryStream()) { s.CopyTo(m); img = Tga.Read(m.ToArray()); }
                            }
                        }
                        catch { img = null; }
                    }
                    var si = Converter.Inspect(it.Info.Path, img == null);
                    if (img == null) img = si.Icon;
                    if (img == null && si.DiffuseEntry != null)
                    {
                        using (var z = System.IO.Compression.ZipFile.OpenRead(si.Path))
                        using (var s = z.GetEntry(si.DiffuseEntry).Open())
                        using (var m = new MemoryStream())
                        {
                            s.CopyTo(m);
                            img = Converter.Resize(Converter.DecodeAny(si.DiffuseEntry, m.ToArray()), 96, 96);
                        }
                    }
                    if (img == null) return;
                    var bs = ToBitmap(img);
                    win.Dispatcher.BeginInvoke(new Action(() => it.Icon = bs));
                }
                catch (Exception ex) { Log("Icon " + it.Name + ": " + ex.Message); }
            });
        }

        static BitmapSource ToBitmap(Img img)
        {
            var bgra = new byte[img.Px.Length];
            for (int i = 0; i < img.W * img.H; i++)
            {
                bgra[i * 4] = img.Px[i * 4 + 2]; bgra[i * 4 + 1] = img.Px[i * 4 + 1];
                bgra[i * 4 + 2] = img.Px[i * 4]; bgra[i * 4 + 3] = 255;
            }
            var bs = BitmapSource.Create(img.W, img.H, 96, 96, PixelFormats.Bgra32, null, bgra, img.W * 4);
            bs.Freeze();
            return bs;
        }

        static Img DecodeWpf(byte[] data)
        {
            var dec = BitmapDecoder.Create(new MemoryStream(data), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var f = new FormatConvertedBitmap(dec.Frames[0], PixelFormats.Bgra32, null, 0);
            var img = new Img(f.PixelWidth, f.PixelHeight);
            f.CopyPixels(img.Px, img.W * 4, 0);
            for (int i = 0; i < img.W * img.H; i++) { byte t = img.Px[i * 4]; img.Px[i * 4] = img.Px[i * 4 + 2]; img.Px[i * 4 + 2] = t; }
            return img;
        }

        static void UpdateFooter()
        {
            int sel = items.Count(i => i.Selected);
            var btn = F<Button>("btnConvert");
            btn.Content = L.S("convert") + " → " + TargetText + (sel > 0 ? " (" + sel + ")" : "");
            btn.IsEnabled = !busy && sel > 0;
            UpdateGlow();
            F<Button>("btnAll").Content = items.Any(i => i.CanSelect && !i.Selected) ? L.S("selectAll") : L.S("selectNone");
            F<Button>("btnAll").IsEnabled = !busy && items.Any(i => i.CanSelect);
            F<Border>("emptyState").Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (!busy && settings.Tab == "local") F<TextBlock>("txtStatus").Text = string.Format(L.S("statusCount"), items.Count, sel);
        }

        static ModelOptions MakeModelOptions() { return new ModelOptions { Hd = settings.Hd }; }

        static Options MakeOptions()
        {
            return new Options
            {
                Roughness = 1.0 - settings.Gloss / 100.0 * 0.9,
                Metal = settings.Metal / 100.0,
                RoughFromAlpha = settings.GlossFromAlpha,
                IconSize = 256,
                StadiumAlpha = (byte)Math.Round(settings.Gloss / 100.0 * 200)
            };
        }

        static async Task ConvertSelected()
        {
            var todo = items.Where(i => i.Selected).ToList();
            if (todo.Count == 0) return;
            var target = settings.Target; var car = CurrentCar;
            busy = true;
            foreach (var b in new[] { "btnRefresh", "btnAdd", "btnAll", "btnConvert" }) F<Button>(b).IsEnabled = false;
            UpdateGlow();
            int job = FootBegin(string.Format(L.S("progTitle"), 1, todo.Count, todo[0].Name), L.S("stepPrepare"));
            bool needModel = todo.Any(i => i.IsModel), needPaint = todo.Any(i => !i.IsModel);
            if ((needPaint && !await EnsurePackage(target, car, s => FootUpdate(job, 0, 0.03, s, "pkg")))
                || (needModel && !await EnsurePackage(Target.TM2020, SkinKind.StadiumCar, s => FootUpdate(job, 0, 0.03, s, "pkg"))))
            {
                busy = false;
                foreach (var b in new[] { "btnRefresh", "btnAdd" }) F<Button>(b).IsEnabled = true;
                string why = F<TextBlock>("txtStatus").Text;
                UpdateFooter();
                F<TextBlock>("txtStatus").Text = why;
                FootDone(job, false, L.S("progFailed"), why);
                return;
            }
            foreach (var it in todo) { it.St = State.Queued; it.ResetProgress(); it.Step = L.S("stepWait"); }
            var opt = MakeOptions();
            int ok = 0, bad = 0, count = todo.Count;
            for (int i = 0; i < count; i++)
            {
                var item = todo[i];
                int idx = i;
                F<TextBlock>("txtStatus").Text = string.Format(L.S("statusWorking"), i + 1, count);
                FootTitle(job, string.Format(L.S("progTitle"), i + 1, count, item.Name));
                item.St = State.Working;
                item.Step = L.S("stepRead");
                FootUpdate(job, (double)idx / count, (idx + 0.03) / count, item.StepText, "read" + idx);
                try
                {
                    await convertGate.WaitAsync();
                    try
                    {
                        Action<double, string> rep = (p, st) => win.Dispatcher.BeginInvoke(new Action(() =>
                        {
                            double c = StepCeil(st, p);
                            item.SetGoal(p, c);
                            item.Step = StepLabel(st);
                            FootUpdate(job, (idx + p) / count, (idx + c) / count, item.StepText, st + idx);
                        }));
                        if (item.IsModel)
                        {
                            var mo = MakeModelOptions();
                            string tpl = Converter.PackagePaths[ModelConverter.TemplateAsset];
                            await Task.Run(() => ModelConverter.Convert(item.Info, tpl, item.OutPath, mo, rep));
                        }
                        else await Task.Run(() => Converter.Convert(item.Info, target, car, item.OutPath, opt, rep));
                    }
                    finally { convertGate.Release(); }
                    item.Progress = 1;
                    item.St = State.Done; ok++;
                    Log("Konvertiert: " + item.Info.Path + " -> " + item.OutPath);
                    LoadIconAsync(item);
                }
                catch (Exception ex)
                {
                    item.Freeze();
                    item.ErrorText = ex.Message; item.St = State.Error; bad++;
                    Log("Fehler bei " + item.Info.Path + ": " + ex);
                }
            }
            busy = false;
            foreach (var b in new[] { "btnRefresh", "btnAdd" }) F<Button>(b).IsEnabled = true;
            UpdateFooter();
            string doneKey = target == Target.TM2020 ? "statusDone2020" : "statusDoneOld";
            F<TextBlock>("txtStatus").Text = bad == 0 ? string.Format(L.S(doneKey), ok) : string.Format(L.S("statusDoneErr"), ok, bad);
            F<TextBlock>("txtStatus").ToolTip = F<TextBlock>("txtStatus").Text;
            if (bad == 0) FootDone(job, true, string.Format(L.S("progDone"), ok), L.S(target == Target.TM2020 ? "hint2020" : "hintOld"));
            else FootDone(job, false, string.Format(L.S("progDoneErr"), ok, bad), L.S("progErrHint"));
        }

        // ---------------------------------------------------------- ManiaPark
        static int GameId(Target g) { return g == Target.TMNF ? 0 : g == Target.TM2 ? 1 : 2; }
        static Target GameOf(int id) { return id == 0 ? Target.TMNF : id == 1 ? Target.TM2 : Target.TM2020; }

        static async Task ParkSearch(bool more)
        {
            int token = ++parkSearchToken;
            if (!more) { parkItems.Clear(); parkLastId = null; }
            F<Button>("btnMore").Visibility = Visibility.Collapsed;
            F<Border>("parkEmpty").Visibility = parkItems.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            F<TextBlock>("txtParkEmpty").Text = L.S("parkSearching");
            F<TextBlock>("txtStatus").Text = L.S("parkSearching");
            string q = F<TextBox>("txtSearch").Text.Trim();
            var url = new StringBuilder(Park + "/api/search?asset=2&count=20&game=" + settings.ParkGame);
            if (settings.ParkTop) url.Append("&order1=14");
            if (q.StartsWith("@") && q.Length > 1) url.Append("&author=" + Uri.EscapeDataString(q.Substring(1)));
            else if (q.Length > 0) url.Append("&name=" + Uri.EscapeDataString(q));
            if (more && parkLastId != null) url.Append("&after=" + Uri.EscapeDataString(parkLastId));
            try
            {
                string json = await http.GetStringAsync(url.ToString());
                if (token != parkSearchToken) return;
                var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var root = js.Deserialize<Dictionary<string, object>>(json);
                var results = root.ContainsKey("Results") ? root["Results"] as IList : null;
                bool hasMore = root.ContainsKey("More") && root["More"] is bool && (bool)root["More"];
                if (results != null)
                    foreach (var ro in results)
                    {
                        var r = ro as Dictionary<string, object>;
                        if (r == null) continue;
                        var p = new ParkItem
                        {
                            AssetId = Str(r, "AssetId"),
                            RawName = Str(r, "Name"),
                            Downloads = Int(r, "DownloadCount", 0),
                            Game = GameOf(Int(r, "Game", settings.ParkGame)),
                        };
                        var user = r.ContainsKey("User") ? r["User"] as Dictionary<string, object> : null;
                        p.Author = user != null ? Str(user, "Name") : "?";
                        var imgs = r.ContainsKey("Images") ? r["Images"] as IList : null;
                        var img0 = imgs != null && imgs.Count > 0 ? imgs[0] as Dictionary<string, object> : null;
                        if (img0 != null) p.ImageId = Str(img0, "Id");
                        string low = (p.RawName ?? "").ToLowerInvariant();
                        p.OtherCar = otherCars.Any(k => low.Contains(k)) && !low.Contains("stadium");
                        parkItems.Add(p);
                        parkLastId = p.AssetId;
                        LoadParkImage(p);
                    }
                F<Button>("btnMore").Visibility = hasMore ? Visibility.Visible : Visibility.Collapsed;
                F<Border>("parkEmpty").Visibility = parkItems.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                F<TextBlock>("txtParkEmpty").Text = L.S("parkNone");
                F<TextBlock>("txtStatus").Text = string.Format(L.S("parkFound"), parkItems.Count);
            }
            catch (Exception ex)
            {
                if (token != parkSearchToken) return;
                Log("ManiaPark-Suche: " + ex);
                F<Border>("parkEmpty").Visibility = parkItems.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                F<TextBlock>("txtParkEmpty").Text = string.Format(L.S("parkError"), ex.Message);
                F<TextBlock>("txtStatus").Text = string.Format(L.S("parkError"), ex.Message);
            }
        }

        static string Str(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? v.ToString() : ""; }
        static int Int(Dictionary<string, object> d, string k, int def)
        {
            object v;
            if (!d.TryGetValue(k, out v) || v == null) return def;
            try { return System.Convert.ToInt32(v, System.Globalization.CultureInfo.InvariantCulture); } catch { return def; }
        }

        static async void LoadParkImage(ParkItem p)
        {
            if (string.IsNullOrEmpty(p.ImageId)) return;
            await imageGate.WaitAsync();
            try
            {
                var bytes = await http.GetByteArrayAsync(Park + "/image/" + Uri.EscapeDataString(p.ImageId) + "?hq=false");
                var bi = new BitmapImage();
                bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.DecodePixelWidth = 320; bi.StreamSource = new MemoryStream(bytes); bi.EndInit(); bi.Freeze();
                p.Image = bi;
            }
            catch (Exception ex) { Log("Vorschaubild " + p.AssetId + ": " + ex.Message); }
            finally { imageGate.Release(); }
        }

        static async void OnParkClick(object sender, RoutedEventArgs e)
        {
            var fe = e.OriginalSource as FrameworkElement;
            var p = fe == null ? null : fe.DataContext as ParkItem;
            if (p == null || !p.CanAct) return;
            e.Handled = true;
            var target = settings.Target;
            p.ResetProgress(); p.St = PState.Loading;
            p.Step = L.S("stepConnect");
            // ein laufender Stapel "Meine Skins" behaelt den Fuss
            int job = busy ? -1 : FootBegin(p.Name, p.StepText);
            Action<double, double, string, string> show = (g, c, text, key) =>
            {
                p.SetGoal(g, c);
                if (text != null) p.Step = text;
                FootUpdate(job, g, c, text, key);
            };
            show(0.02, 0.06, null, null);
            try
            {
                Directory.CreateDirectory(CacheDir);
                string cache = Path.Combine(CacheDir, CleanName(p.AssetId) + ".zip");
                if (!File.Exists(cache) || new FileInfo(cache).Length == 0)
                {
                    using (var resp = await http.GetAsync(Park + "/skin/" + Uri.EscapeDataString(p.AssetId) + "/download", HttpCompletionOption.ResponseHeadersRead))
                    {
                        resp.EnsureSuccessStatusCode();
                        long total = resp.Content.Headers.ContentLength ?? -1;
                        string tmp = cache + ".part";
                        using (var src = await resp.Content.ReadAsStreamAsync())
                        using (var dst = new FileStream(tmp, FileMode.Create))
                        {
                            var buf = new byte[81920]; long got = 0; int r; string lastText = null;
                            while ((r = await src.ReadAsync(buf, 0, buf.Length)) > 0)
                            {
                                await dst.WriteAsync(buf, 0, r); got += r;
                                string text = total > 0
                                    ? string.Format(L.S("stepDownload"), (got / 1048576.0).ToString("0.0"), (total / 1048576.0).ToString("0.0"))
                                    : string.Format(L.S("stepDownloadN"), (got / 1048576.0).ToString("0.0"));
                                double g = total > 0 ? 0.5 * got / total : 0.1;
                                show(g, total > 0 ? g : 0.45, text == lastText ? null : text, "download");
                                lastText = text;
                            }
                        }
                        if (File.Exists(cache)) File.Delete(cache);
                        File.Move(tmp, cache);
                    }
                }
                show(0.5, 0.52, L.S("stepDetect"), "detect");
                var si = await Task.Run(() => Converter.Inspect(cache, false));
                si.Name = CleanName(p.RawName);
                if (si.Problem == "badZip") throw new InvalidDataException(L.S("tipBadZip"));
                var car = CurrentCar;
                bool convertible = !si.CustomModel && si.Problem == null && si.Kind != SkinKind.Unknown;
                bool same = p.Game == target && (!convertible || si.Kind == car);
                if (same)
                {
                    show(0.8, 0.95, L.S("stepSave"), "save");
                    // TM2-Skins mit eigenem Modell gehoeren nach Skins\Models\StadiumCar
                    string sdir = target == Target.TM2 && (si.Package || si.CustomModel) ? Path.Combine(MpSkins, "Models", "StadiumCar") : TargetDir(target);
                    string dst = Path.Combine(sdir, si.Name + ".zip");
                    Directory.CreateDirectory(sdir);
                    File.Copy(cache, dst, true);
                    p.Progress = 1; p.St = PState.Saved;
                    F<TextBlock>("txtStatus").Text = string.Format(L.S("parkSaved"), Path.GetFileName(dst), sdir);
                    FootDone(job, true, string.Format(L.S("progSaved"), Path.GetFileNameWithoutExtension(dst)), sdir);
                    Log("ManiaPark gespeichert: " + p.AssetId + " -> " + dst);
                    return;
                }
                if (si.CustomModel && si.Portable && target == Target.TM2020 && p.Game != Target.TM2020)
                {
                    string mz = OutForModel(si.Name, p.Game);
                    if (!await EnsurePackage(Target.TM2020, SkinKind.StadiumCar, s => show(0.5, 0.53, s, "pkg"))) throw new InvalidOperationException(F<TextBlock>("txtStatus").Text);
                    p.St = PState.Working;
                    show(0.5, 0.52, L.S("stepRead"), "read");
                    var mo = MakeModelOptions();
                    string tpl = Converter.PackagePaths[ModelConverter.TemplateAsset];
                    await convertGate.WaitAsync();
                    try
                    {
                        await Task.Run(() => ModelConverter.Convert(si, tpl, mz, mo,
                            (x, st) => win.Dispatcher.BeginInvoke(new Action(() =>
                                show(0.5 + 0.5 * x, 0.5 + 0.5 * StepCeil(st, x), StepLabel(st), st)))));
                    }
                    finally { convertGate.Release(); }
                    p.Progress = 1;
                    p.St = PState.Done;
                    F<TextBlock>("txtStatus").Text = string.Format(L.S("parkSaved"), Path.GetFileName(mz), TargetDir(Target.TM2020));
                    FootDone(job, true, string.Format(L.S("progSaved"), Path.GetFileNameWithoutExtension(mz)), L.S("hint2020"));
                    Log("ManiaPark Modell umgebaut: " + p.AssetId + " -> " + mz);
                    return;
                }
                if (si.CustomModel)
                {
                    p.Freeze(); p.St = PState.Custom;
                    FootDone(job, false, p.Name, L.S("progCustom"));
                    return;
                }
                if (si.Problem != null) throw new InvalidDataException(L.S("tipNoDiffuse"));
                string outZip = OutFor(si.Name, p.Game, target, car);
                if (!await EnsurePackage(target, car, s => show(0.5, 0.53, s, "pkg"))) throw new InvalidOperationException(F<TextBlock>("txtStatus").Text);
                p.St = PState.Working;
                show(0.5, 0.52, L.S("stepRead"), "read");
                var opt = MakeOptions();
                await convertGate.WaitAsync();
                try
                {
                    await Task.Run(() => Converter.Convert(si, target, car, outZip, opt,
                        (x, st) => win.Dispatcher.BeginInvoke(new Action(() =>
                            show(0.5 + 0.5 * x, 0.5 + 0.5 * StepCeil(st, x), StepLabel(st), st)))));
                }
                finally { convertGate.Release(); }
                p.Progress = 1;
                p.St = PState.Done;
                F<TextBlock>("txtStatus").Text = string.Format(L.S("parkSaved"), Path.GetFileName(outZip), TargetDir(target, car));
                FootDone(job, true, string.Format(L.S("progSaved"), Path.GetFileNameWithoutExtension(outZip)),
                    L.S(target == Target.TM2020 ? "hint2020" : "hintOld"));
                Log("ManiaPark konvertiert: " + p.AssetId + " -> " + outZip);
            }
            catch (Exception ex)
            {
                p.Freeze();
                p.ErrorText = ex.Message; p.St = PState.Error;
                FootDone(job, false, p.Name, ex.Message);
                Log("ManiaPark " + p.AssetId + ": " + ex);
            }
        }
    }
}
