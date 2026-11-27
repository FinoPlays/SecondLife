// Second Lap 1.2 (in Second Life) - TMX-Suche + Nations Converter 2 mit neuer Oberflaeche (WPF).
// Die Oberflaeche steht in ui.xaml (eingebettet), die Logik hier.
// Gebaut mit dem C#-Compiler von Windows (siehe "Installer bauen.bat").

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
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
using Microsoft.Win32;


namespace NcTmx
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12;
            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e)
            {
                try { File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "secondlap.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  CRASH " + e.Exception + Environment.NewLine); } catch { }
                MessageBox.Show(e.Exception.Message, "Second Lap", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
            MainWindow w = new MainWindow();
            app.Run(w);
        }
    }

    // ------------------------------------------------------------ Sprachen
    static class L
    {
        public static int Lang = 0; // 0 de, 1 en, 2 fr

        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            { "settings", new[] { "Einstellungen", "Settings", "Réglages" } },
            { "backMenu", new[] { "Zurück zum Menü", "Back to menu", "Retour au menu" } },
            { "help", new[] { "Anleitung", "Guide", "Guide" } },
            { "colorNames", new[] { "Farbige Map-Namen", "Colored map names", "Noms de map en couleur" } },
            { "colorNamesDesc", new[] { "Farben und Schrift aus den Map-Dateien anzeigen. Dafür wird der Anfang jeder Map von TMX geladen.", "Show colors and styles from the map files. This loads the start of each map from TMX.", "Afficher couleurs et styles des fichiers de map. Le début de chaque map est chargé depuis TMX." } },
            { "asText", new[] { "Als Textdatei öffnen", "Open as text file", "Ouvrir en texte" } },
            { "helpMissing", new[] { "Die Anleitung wurde nicht gefunden:", "The guide was not found:", "Le guide est introuvable :" } },
            { "searchHint", new[] { "Author, Map-Name oder TMX-Link einfügen", "Author, map name or paste a TMX link", "Auteur, nom de map ou lien TMX" } },
            { "search", new[] { "Suchen", "Search", "Rechercher" } },
            { "results", new[] { "Ergebnisse", "Results", "Résultats" } },
            { "progress", new[] { "Fortschritt", "Progress", "Progression" } },
            { "resultsOn", new[] { "{0} Maps auf {1}", "{0} maps on {1}", "{0} maps sur {1}" } },
            { "all", new[] { "Alle", "All", "Toutes" } },
            { "none", new[] { "Keine", "None", "Aucune" } },
            { "emptyTitle", new[] { "Maps suchen", "Find maps", "Chercher des maps" } },
            { "emptyText", new[] { "Gib oben einen Author oder Map-Namen ein, oder füge einen TMX-Link ein – z. B. eine Suche, eine Map-Seite oder Track-IDs.", "Enter an author or map name above, or paste a TMX link – a search, a map page or track IDs.", "Saisissez un auteur ou un nom de map, ou collez un lien TMX – une recherche, une page de map ou des IDs." } },
            { "convertTitle", new[] { "Konvertieren", "Convert", "Convertir" } },
            { "outFolder", new[] { "ZIELORDNER", "OUTPUT FOLDER", "DOSSIER DE SORTIE" } },
            { "change", new[] { "Ändern", "Change", "Modifier" } },
            { "openFolder", new[] { "Ordner öffnen", "Open folder", "Ouvrir le dossier" } },
            { "valid", new[] { "Validiert", "Validated", "Validée" } },
            { "validDesc", new[] { "Medaillenzeiten vom Original übernehmen", "Keep the original medal times", "Garder les temps des médailles d'origine" } },
            { "play", new[] { "Direkt spielbar", "Directly playable", "Jouable directement" } },
            { "playDesc", new[] { "Ohne Editor-Speichern und ohne Schattenberechnung", "No saving in the editor, no shadow computing", "Sans enregistrer dans l'éditeur ni calculer les ombres" } },
            { "validHint", new[] { "Ohne „Validiert“ musst du jede Map im Editor durchfahren, bevor du sie spielen kannst.", "Without \"Validated\" you must drive every map in the editor before you can play it.", "Sans « Validée », il faut rouler chaque map dans l'éditeur avant de pouvoir la jouer." } },
            { "selected", new[] { "Ausgewählt", "Selected", "Sélection" } },
            { "mapsN", new[] { "{0} Maps", "{0} maps", "{0} maps" } },
            { "maps1", new[] { "1 Map", "1 map", "1 map" } },
            { "convertN", new[] { "{0} Maps konvertieren", "Convert {0} maps", "Convertir {0} maps" } },
            { "convert1", new[] { "1 Map konvertieren", "Convert 1 map", "Convertir 1 map" } },
            { "convert0", new[] { "Maps auswählen", "Select maps", "Choisir des maps" } },
            { "total", new[] { "Gesamt", "Total", "Total" } },
            { "finished", new[] { "Fertig", "Finished", "Terminé" } },
            { "mapsDone", new[] { "Maps fertig", "maps done", "maps terminées" } },
            { "loaded", new[] { "Geladen", "Downloaded", "Téléchargées" } },
            { "converted", new[] { "Konvertiert", "Converted", "Converties" } },
            { "errors", new[] { "Fehler", "Errors", "Erreurs" } },
            { "cancel", new[] { "Abbrechen", "Cancel", "Annuler" } },
            { "back", new[] { "Zurück", "Back", "Retour" } },
            { "ready", new[] { "Bereit", "Ready", "Prêt" } },
            { "convertingTo", new[] { "Konvertiere {0} Maps nach {1}", "Converting {0} maps to {1}", "Conversion de {0} maps vers {1}" } },
            { "searching", new[] { "Suche auf TMX …", "Searching TMX …", "Recherche sur TMX …" } },
            { "searchProgress", new[] { "Suche … {0} Maps gefunden", "Searching … {0} maps found", "Recherche … {0} maps trouvées" } },
            { "searchDone", new[] { "{0} Maps gefunden", "{0} maps found", "{0} maps trouvées" } },
            { "searchFailed", new[] { "TMX-Suche fehlgeschlagen:", "TMX search failed:", "La recherche TMX a échoué :" } },
            { "doneSummary", new[] { "Fertig: {0} konvertiert, {1} Fehler", "Done: {0} converted, {1} errors", "Terminé : {0} converties, {1} erreurs" } },
            { "cancelled", new[] { "Abgebrochen", "Cancelled", "Annulé" } },
            { "nc2Ok", new[] { "NC2-Items installiert", "NC2 items installed", "Items NC2 installés" } },
            { "nc2Missing", new[] { "NC2-Items fehlen", "NC2 items missing", "Items NC2 manquants" } },
            { "nc2OkLong", new[] { "Im Trackmania-Ordner installiert", "Installed in the Trackmania folder", "Installés dans le dossier Trackmania" } },
            { "nc2MissingLong", new[] { "Nicht im Trackmania-Ordner gefunden", "Not found in the Trackmania folder", "Introuvables dans le dossier Trackmania" } },
            { "language", new[] { "Sprache", "Language", "Langue" } },
            { "auto", new[] { "Automatisch", "Automatic", "Automatique" } },
            { "appearance", new[] { "Darstellung", "Appearance", "Apparence" } },
            { "themeSystem", new[] { "Wie Windows", "Like Windows", "Comme Windows" } },
            { "themeLight", new[] { "Hell", "Light", "Clair" } },
            { "themeDark", new[] { "Dunkel", "Dark", "Sombre" } },
            { "delay", new[] { "Pause zwischen Downloads", "Pause between downloads", "Pause entre les téléchargements" } },
            { "batch", new[] { "Maps pro Converter-Durchgang", "Maps per converter run", "Maps par passage du convertisseur" } },
            { "checkUpdates", new[] { "Nach Updates suchen", "Check for updates", "Rechercher des mises à jour" } },
            { "nc2", new[] { "NC2-Blöcke und -Items", "NC2 blocks and items", "Blocs et items NC2" } },
            { "copyAgain", new[] { "Neu kopieren", "Copy again", "Recopier" } },
            { "done", new[] { "Fertig", "Done", "Terminé" } },
            { "timeLabel", new[] { "AUTHOR-ZEIT", "AUTHOR TIME", "TEMPS AUTEUR" } },
            { "stNew", new[] { "Neu", "New", "Nouvelle" } },
            { "stExists", new[] { "Schon konvertiert", "Already converted", "Déjà convertie" } },
            { "stWaiting", new[] { "Wartet", "Waiting", "En attente" } },
            { "stLoading", new[] { "Lade von TMX …", "Downloading …", "Téléchargement …" } },
            { "stConverting", new[] { "Konvertiere …", "Converting …", "Conversion …" } },
            { "stPatching", new[] { "Mache spielbar …", "Making playable …", "Rend jouable …" } },
            { "stDone", new[] { "Fertig", "Done", "Terminée" } },
            { "stDonePlay", new[] { "Fertig · direkt spielbar", "Done · directly playable", "Terminée · jouable" } },
            { "stError", new[] { "Fehler", "Error", "Erreur" } },
            { "stNoOutput", new[] { "Keine Ausgabe", "No output", "Aucune sortie" } },
            { "logLoaded", new[] { "↓  {0} von {1} geladen", "↓  {0} downloaded from {1}", "↓  {0} téléchargée depuis {1}" } },
            { "logConv", new[] { "⟳  Nations Converter läuft ({0} Maps) …", "⟳  Nations Converter running ({0} maps) …", "⟳  Nations Converter en cours ({0} maps) …" } },
            { "logDone", new[] { "✓  {0}", "✓  {0}", "✓  {0}" } },
            { "logPlay", new[] { "✓  {0} → direkt spielbar", "✓  {0} → directly playable", "✓  {0} → jouable" } },
            { "logError", new[] { "✗  {0}: {1}", "✗  {0}: {1}", "✗  {0} : {1}" } },
            { "notGbx", new[] { "Antwort ist keine Gbx-Datei", "Response is not a Gbx file", "La réponse n'est pas un fichier Gbx" } },
            { "noExe", new[] { "NationsConverterCLI.exe wurde nicht gefunden in:", "NationsConverterCLI.exe was not found in:", "NationsConverterCLI.exe est introuvable dans :" } },
            { "pickOut", new[] { "Zielordner für konvertierte Maps", "Output folder for converted maps", "Dossier de sortie des maps converties" } },
            { "convFailed", new[] { "Fehler beim Konvertieren:", "Conversion failed:", "Échec de la conversion :" } },
            { "updChecking", new[] { "Suche nach Converter-Updates …", "Checking for converter updates …", "Recherche de mises à jour …" } },
            { "updNone", new[] { "Auf GitHub wurde kein passendes Release gefunden.\nGeprüfte Repos: {0}", "No matching release was found on GitHub.\nRepos checked: {0}", "Aucune version correspondante trouvée sur GitHub.\nDépôts vérifiés : {0}" } },
            { "updCurrent", new[] { "Der Converter ist aktuell (Version {0}).", "The converter is up to date (version {0}).", "Le convertisseur est à jour (version {0})." } },
            { "updAsk", new[] { "Installiert: {0}\nNeuestes Release: {1} ({2})\n\nDatei: {3} ({4} MB)\nQuelle: {5}\n\nJetzt herunterladen und installieren?", "Installed: {0}\nLatest release: {1} ({2})\n\nFile: {3} ({4} MB)\nSource: {5}\n\nDownload and install now?", "Installée : {0}\nDernière version : {1} ({2})\n\nFichier : {3} ({4} Mo)\nSource : {5}\n\nTélécharger et installer maintenant ?" } },
            { "updTitle", new[] { "Converter-Update", "Converter update", "Mise à jour du convertisseur" } },
            { "updDownloading", new[] { "Lade {0} …", "Downloading {0} …", "Téléchargement de {0} …" } },
            { "updNoExe", new[] { "Im Download ist keine NationsConverterCLI.exe enthalten.", "The download does not contain NationsConverterCLI.exe.", "Le téléchargement ne contient pas NationsConverterCLI.exe." } },
            { "updDone", new[] { "Converter aktualisiert auf {0}.\n\nFalls sich Blöcke/Items geändert haben: einmal „Neu kopieren“ bei den NC2-Items klicken.", "Converter updated to {0}.\n\nIf blocks/items changed: click \"Copy again\" for the NC2 items once.", "Convertisseur mis à jour vers {0}.\n\nSi les blocs/items ont changé : cliquez une fois sur « Recopier »." } },
            { "updFailed", new[] { "Update fehlgeschlagen:", "Update failed:", "Échec de la mise à jour :" } },
            { "itemsNoSrc", new[] { "Ordner „UserData“ fehlt im Programmordner.", "Folder \"UserData\" is missing in the program folder.", "Le dossier « UserData » est absent du dossier du programme." } },
            { "itemsPick", new[] { "Trackmania-Benutzerordner wählen (enthält Maps, Items, Blocks …)", "Choose the Trackmania user folder (contains Maps, Items, Blocks …)", "Choisissez le dossier utilisateur Trackmania (Maps, Items, Blocks …)" } },
            { "itemsAsk", new[] { "Die NC2-Blöcke und -Items werden kopiert nach\n{0}\n\nFortfahren?", "The NC2 blocks and items will be copied to\n{0}\n\nContinue?", "Les blocs et items NC2 seront copiés vers\n{0}\n\nContinuer ?" } },
            { "itemsDone", new[] { "NC2-Items nach {0} kopiert.", "NC2 items copied to {0}.", "Items NC2 copiés vers {0}." } },
            { "itemsFailed", new[] { "Kopieren fehlgeschlagen:", "Copy failed:", "Échec de la copie :" } },
        };

        public static string S(string key)
        {
            string[] v;
            if (!T.TryGetValue(key, out v)) return key;
            return v[Math.Max(0, Math.Min(Lang, v.Length - 1))];
        }
    }

    // ------------------------------------------------------------ Farben
    static class Theme
    {
        public static bool Dark = true;

        static readonly string[][] Keys = new string[][]
        {
            //            key          dark         light
            new[] { "Bg",         "#15171C", "#F5F6F8" },
            new[] { "TopBar",     "#181B21", "#FFFFFF" },
            new[] { "StatusBar",  "#13151A", "#EEF0F3" },
            new[] { "Field",      "#1C1F26", "#FFFFFF" },
            new[] { "Card",       "#1C1F27", "#FFFFFF" },
            new[] { "CardSel",    "#20252E", "#EEF7F2" },
            new[] { "CardHover",  "#262B36", "#F1F3F6" },
            new[] { "Line",       "#262A34", "#E3E6EB" },
            new[] { "LineStrong", "#343B49", "#CDD2DA" },
            new[] { "Txt",        "#ECEEF3", "#15171C" },
            new[] { "TxtSoft",    "#C9CFDA", "#3A404D" },
            new[] { "Muted",      "#9AA3B2", "#5A6372" },
            new[] { "Faint",      "#8C95A5", "#6B7482" },
            new[] { "Accent",     "#5EE0A0", "#168A56" },
            new[] { "AccentFg",   "#0B2A1C", "#FFFFFF" },
            new[] { "TrackOff",   "#3A404D", "#C9CED6" },
            new[] { "TrackBar",   "#262B35", "#E3E6EB" },
            new[] { "Raised",     "#2A303C", "#FFFFFF" },
            new[] { "Seg",        "#0F1115", "#E9ECF0" },
            new[] { "Info",       "#7CC4FF", "#2F7FD0" },
            new[] { "InfoBg",     "#297CC4FF", "#1F2F7FD0" },
            new[] { "Warn",       "#F5B65A", "#B7791F" },
            new[] { "WarnBg",     "#1AF5B65A", "#14B7791F" },
            new[] { "WarnLine",   "#47F5B65A", "#44B7791F" },
            new[] { "WarnText",   "#F2D3A2", "#7A5212" },
            new[] { "Danger",     "#FF7A7A", "#D64545" },
            new[] { "Log",        "#111317", "#F0F2F5" },
            new[] { "Dim",        "#8C08090C", "#66101216" },
            new[] { "Sheet",      "#1E2128", "#FFFFFF" },
            new[] { "CheckOff",   "#4A5160", "#AEB5C0" },
        };

        public static Brush B(string key)
        {
            foreach (string[] k in Keys) if (k[0] == key) return Make(Dark ? k[1] : k[2]);
            return Brushes.Magenta;
        }

        public static Brush Make(string hex)
        {
            SolidColorBrush b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        public static ResourceDictionary Target;   // Second Life: Ressourcen der eingebetteten Oberflaeche

        public static void Apply(bool dark)
        {
            Dark = dark;
            foreach (ResourceDictionary r in new ResourceDictionary[] { Application.Current.Resources, Target })
            {
                if (r == null) continue;
                foreach (string[] k in Keys) r[k[0]] = Make(dark ? k[1] : k[2]);
            }
        }

        public static bool WindowsUsesDark()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    return v is int && (int)v == 0;
                }
            }
            catch { return false; }
        }
    }

    // ------------------------------------------------------------ Datenmodelle
    abstract class Notifier : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        protected void Changed(string name)
        {
            PropertyChangedEventHandler h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }
        public void RefreshAll() { Changed(""); }
    }

    // Zeigt einen Trackmania-Namen mit $-Formatierung (Farben, fett, kursiv, Grossbuchstaben) an.
    // Raw = "<D|L><1|0>|<name>": Theme (dunkel/hell), Farben an/aus, dann der Name.
    public class TmText : TextBlock
    {
        public static readonly DependencyProperty RawProperty =
            DependencyProperty.Register("Raw", typeof(string), typeof(TmText), new PropertyMetadata(null, OnRawChanged));

        public string Raw
        {
            get { return (string)GetValue(RawProperty); }
            set { SetValue(RawProperty, value); }
        }

        static void OnRawChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((TmText)d).Rebuild((string)e.NewValue);
        }

        class Fmt
        {
            public Color? Color;
            public bool Bold, Italic, Upper;
            public Fmt Clone() { return (Fmt)MemberwiseClone(); }
        }

        void Rebuild(string raw)
        {
            Inlines.Clear();
            if (string.IsNullOrEmpty(raw)) return;
            bool dark = raw.Length > 0 && raw[0] == 'D';
            bool colors = raw.Length > 1 && raw[1] == '1';
            int bar = raw.IndexOf('|');
            string text = bar >= 0 ? raw.Substring(bar + 1) : raw;
            text = text.Replace("\uFEFF", "");
            if (!colors) { Inlines.Add(new System.Windows.Documents.Run(Strip(text))); return; }

            Fmt cur = new Fmt();
            Stack<Fmt> stack = new Stack<Fmt>();
            StringBuilder buf = new StringBuilder();
            Fmt bufFmt = cur.Clone();
            Action flush = delegate
            {
                if (buf.Length == 0) return;
                string t = bufFmt.Upper ? buf.ToString().ToUpperInvariant() : buf.ToString();
                System.Windows.Documents.Run r = new System.Windows.Documents.Run(t);
                if (bufFmt.Color.HasValue)
                {
                    SolidColorBrush b = new SolidColorBrush(Readable(bufFmt.Color.Value, dark));
                    b.Freeze();
                    r.Foreground = b;
                }
                if (bufFmt.Bold) r.FontWeight = FontWeights.ExtraBold;
                if (bufFmt.Italic) r.FontStyle = FontStyles.Italic;
                Inlines.Add(r);
                buf.Clear();
            };

            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c != '$' || i + 1 >= text.Length) { buf.Append(c); i++; continue; }
                char n = text[i + 1];
                if (n == '$') { buf.Append('$'); i += 2; continue; }
                flush();
                i += 2;
                if (IsHex(n))
                {
                    string hex = n.ToString();
                    while (hex.Length < 3 && i < text.Length && IsHex(text[i])) { hex += text[i]; i++; }
                    while (hex.Length < 3) hex += "0";
                    cur.Color = Color.FromRgb((byte)(Hex(hex[0]) * 17), (byte)(Hex(hex[1]) * 17), (byte)(Hex(hex[2]) * 17));
                }
                else
                {
                    switch (char.ToLowerInvariant(n))
                    {
                        case 'g': cur.Color = null; break;
                        case 'z': cur = new Fmt(); break;
                        case 'o': cur.Bold = true; break;
                        case 'i': cur.Italic = true; break;
                        case 't': cur.Upper = true; break;
                        case '<': stack.Push(cur.Clone()); break;
                        case '>': if (stack.Count > 0) cur = stack.Pop(); break;
                        case 'l':
                        case 'h':
                        case 'p':
                            if (i < text.Length && text[i] == '[')
                            {
                                int end = text.IndexOf(']', i);
                                i = end < 0 ? text.Length : end + 1;
                            }
                            break;
                        default: break; // $w $n $s $m usw. ohne Wirkung
                    }
                }
                bufFmt = cur.Clone();
            }
            flush();
        }

        static bool IsHex(char c) { return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'); }
        static int Hex(char c) { return Convert.ToInt32(c.ToString(), 16); }

        // Farben so anpassen, dass sie auf dem Hintergrund lesbar bleiben
        static Color Readable(Color c, bool dark)
        {
            double l = (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;
            if (dark && l < 0.45)
            {
                double t = (0.45 - l) / (1 - l);
                return Color.FromRgb(Mix(c.R, 255, t), Mix(c.G, 255, t), Mix(c.B, 255, t));
            }
            if (!dark && l > 0.5)
            {
                double t = (l - 0.5) / l;
                return Color.FromRgb(Mix(c.R, 0, t), Mix(c.G, 0, t), Mix(c.B, 0, t));
            }
            return c;
        }

        static byte Mix(byte a, int b, double t) { return (byte)Math.Max(0, Math.Min(255, Math.Round(a + (b - a) * t))); }

        public static string Strip(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string r = Regex.Replace(s, @"\$[lhp]\[[^\]]*\]", "");
            r = Regex.Replace(r, @"\$(?:[0-9a-fA-F]{1,3}|[^$])", "");
            return r.Replace("$$", "$").Trim();
        }

        // Liest den (formatierten) Map-Namen aus dem Anfang einer .Gbx-Datei
        public static string ReadGbxName(byte[] d, int len)
        {
            if (len < 30 || d[0] != (byte)'G' || d[1] != (byte)'B' || d[2] != (byte)'X') return null;
            int ver = BitConverter.ToUInt16(d, 3);
            if (ver < 6) return null;
            if (BitConverter.ToUInt32(d, 9) != 0x03043000) return null;
            int n = BitConverter.ToInt32(d, 17);
            if (n <= 0 || n > 64) return null;
            int q = 21 + 8 * n, c3 = -1;
            for (int i = 0; i < n; i++)
            {
                uint cid = BitConverter.ToUInt32(d, 21 + 8 * i);
                int sz = (int)(BitConverter.ToUInt32(d, 25 + 8 * i) & 0x7FFFFFFF);
                if (cid == 0x03043003) { c3 = q; break; }
                q += sz;
            }
            if (c3 < 0 || c3 + 32 > len) return null;
            int o = c3 + 1;
            if (BitConverter.ToInt32(d, o) != 3) return null;
            o += 4;
            for (int k = 0; k < 3; k++)
            {
                if (o + 4 > len) return null;
                uint v = BitConverter.ToUInt32(d, o);
                o += 4;
                if (v != 0xFFFFFFFF && (v & 0xC0000000) != 0 && (v & 0x3FFFFFFF) == 0)
                {
                    int sl = BitConverter.ToInt32(d, o);
                    if (sl < 0 || sl > 1024) return null;
                    o += 4 + sl;
                }
            }
            if (o + 4 > len) return null;
            int nl = BitConverter.ToInt32(d, o);
            if (nl <= 0 || nl > 2048 || o + 4 + nl > len) return null;
            return Encoding.UTF8.GetString(d, o + 4, nl);
        }
    }

    enum Phase { Idle, Waiting, Loading, Converting, Patching, Done, Error }
    enum Chip { Neutral, Info, Good, Bad }

    class MapItem : Notifier
    {
        public string Site = "";
        public string Id = "";
        public string Name { get; set; }
        public string Author { get; set; }
        public string RawName;                // mit $-Formatierung, aus der Map-Datei
        public static bool ColorNames = true;
        public string NameKey
        {
            get
            {
                bool colored = ColorNames && !string.IsNullOrEmpty(RawName);
                return (Theme.Dark ? "D" : "L") + (colored ? "1" : "0") + "|" + (colored ? RawName : Name);
            }
        }
        public long TimeMs;
        public Action SelectionChanged;

        bool selected;
        public bool Selected
        {
            get { return selected; }
            set { if (selected == value) return; selected = value; Changed("Selected"); if (SelectionChanged != null) SelectionChanged(); }
        }

        public bool Busy;              // Liste ist im Konvertier-Modus
        public Phase Phase = Phase.Idle;
        public string StatusKey = "stNew";
        public string Message = "";
        public Chip ChipKind = Chip.Info;
        public double TargetProgress;
        double shown;
        public double ShownProgress { get { return shown; } }

        public bool StepProgress()
        {
            double d = TargetProgress - shown;
            if (Math.Abs(d) < 0.3) { if (shown != TargetProgress) { shown = TargetProgress; Changed("ShownProgress"); } return false; }
            shown += d * 0.12;
            Changed("ShownProgress");
            return true;
        }
        public void ResetProgress() { shown = 0; TargetProgress = 0; Changed("ShownProgress"); }

        public string Time { get { return TimeMs > 0 ? FormatTime(TimeMs) : "–"; } }
        public string TimeLabel { get { return L.S("timeLabel"); } }
        public bool ShowCheck { get { return !Busy; } }
        public bool ShowProgress { get { return Busy && Phase != Phase.Idle; } }
        public bool IsWaiting { get { return Busy && Phase == Phase.Waiting; } }
        public bool IsActive { get { return Busy && (Phase == Phase.Loading || Phase == Phase.Converting || Phase == Phase.Patching); } }
        public bool IsDone { get { return Busy && Phase == Phase.Done; } }
        public bool IsError { get { return Busy && Phase == Phase.Error; } }
        public string StatusText
        {
            get
            {
                string s = L.S(StatusKey);
                if (Phase == Phase.Error && Message.Length > 0) s += ": " + Message;
                return s;
            }
        }
        public Brush BarBrush { get { return Theme.B(Phase == Phase.Done ? "Accent" : (Phase == Phase.Error ? "Danger" : "Info")); } }
        public Brush ChipFg { get { return ChipColor(0); } }
        public Brush ChipBg { get { return ChipColor(1); } }
        public Brush ChipLine { get { return ChipColor(2); } }

        Brush ChipColor(int part)
        {
            string key = ChipKind == Chip.Good ? "Accent" : (ChipKind == Chip.Bad ? "Danger" : (ChipKind == Chip.Info ? "Info" : "Muted"));
            Color c = ((SolidColorBrush)Theme.B(key)).Color;
            if (part == 0) return Theme.B(key);
            SolidColorBrush b = new SolidColorBrush(Color.FromArgb((byte)(part == 1 ? (Theme.Dark ? 30 : 24) : (Theme.Dark ? 64 : 70)), c.R, c.G, c.B));
            b.Freeze();
            return b;
        }

        public void Set(Phase p, string statusKey, Chip chip, double progress)
        {
            Phase = p;
            StatusKey = statusKey;
            ChipKind = chip;
            if (progress >= 0) TargetProgress = progress;
            RefreshAll();
        }

        public static string FormatTime(long ms)
        {
            long min = ms / 60000;
            long sec = (ms % 60000) / 1000;
            long cs = (ms % 1000) / 10;
            return min + ":" + sec.ToString("00") + "." + cs.ToString("00");
        }
    }

    class ViewModel : Notifier
    {
        public string this[string key] { get { return L.S(key); } }

        readonly ObservableCollection<MapItem> maps = new ObservableCollection<MapItem>();
        public ObservableCollection<MapItem> Maps { get { return maps; } }
        public readonly ObservableCollection<string> LogLinesCol = new ObservableCollection<string>();

        public string SiteName = "TMUF-X";
        public bool Busy;
        public bool ShowResultPanel;
        public bool Finished;
        public int Loaded, Converted, Errors, Total, DoneCount;
        public string OutDirValue = "";
        public string Status = "";
        public Brush StatusBrush;
        public string ConverterVer = "-";
        public bool ItemsOk;
        public int Delay = 250;
        public int Batch = 20;
        bool keep = true, play = true;
        public Action SettingsChanged;

        // Bindings
        public string ListTitle { get { return ShowResultPanel ? L.S("progress") : L.S("results"); } }
        public string CountText { get { return Maps.Count == 0 ? "" : string.Format(L.S("resultsOn"), Maps.Count, SiteName); } }
        public bool CanSelect { get { return !ShowResultPanel && Maps.Count > 0; } }
        public bool IsEmpty { get { return Maps.Count == 0; } }
        public bool ShowLog { get { return ShowResultPanel && LogLinesCol.Count > 0; } }
        public ObservableCollection<string> LogLines { get { return LogLinesCol; } }
        public bool ShowSetup { get { return !ShowResultPanel; } }
        public bool ShowTotal { get { return ShowResultPanel; } }
        public string OutDir { get { return OutDirValue; } }
        public string OutShort
        {
            get
            {
                string maps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Trackmania\\Maps\\");
                if (OutDirValue.StartsWith(maps, StringComparison.OrdinalIgnoreCase)) return "Maps\\" + OutDirValue.Substring(maps.Length);
                string name = Path.GetFileName(OutDirValue.TrimEnd('\\'));
                return name.Length > 0 ? name : OutDirValue;
            }
        }
        public bool KeepTimes
        {
            get { return keep; }
            set { keep = value; if (!keep) play = false; RefreshAll(); if (SettingsChanged != null) SettingsChanged(); }
        }
        public bool Playable
        {
            get { return play; }
            set { play = value; if (play) keep = true; RefreshAll(); if (SettingsChanged != null) SettingsChanged(); }
        }
        public bool ShowValidHint { get { return !keep; } }
        public int SelectedCount { get { int n = 0; foreach (MapItem m in Maps) if (m.Selected) n++; return n; } }
        public string SelectedText { get { int n = SelectedCount; return n == 1 ? L.S("maps1") : string.Format(L.S("mapsN"), n); } }
        public string ConvertLabel { get { int n = SelectedCount; return n == 0 ? L.S("convert0") : (n == 1 ? L.S("convert1") : string.Format(L.S("convertN"), n)); } }
        public bool CanConvert { get { return !Busy && SelectedCount > 0; } }
        public string TotalTitle { get { return Finished ? L.S("finished") : L.S("total"); } }
        public string RingText { get { return DoneCount + "/" + Total; } }
        public int LoadedCount { get { return Loaded; } }
        public int ConvertedCount { get { return Converted; } }
        public int ErrorCount { get { return Errors; } }
        public string CancelLabel { get { return Busy ? L.S("cancel") : L.S("back"); } }
        public Brush StatusDot { get { return StatusBrush ?? Theme.B("Accent"); } }
        public string StatusText { get { return Status.Length > 0 ? Status : L.S("ready"); } }
        public string ConverterVersion { get { return ConverterVer; } }
        public string ConverterVersionText { get { return "Nations Converter " + ConverterVer; } }
        public string ItemsText { get { return ItemsOk ? L.S("nc2Ok") : L.S("nc2Missing"); } }
        public string ItemsDetail { get { return ItemsOk ? L.S("nc2OkLong") : L.S("nc2MissingLong"); } }
        public Brush ItemsDetailBrush { get { return Theme.B(ItemsOk ? "Accent" : "Warn"); } }
        public double DelayMs { get { return Delay; } set { Delay = (int)value; Changed("DelayMs"); Changed("DelayText"); if (SettingsChanged != null) SettingsChanged(); } }
        public string DelayText { get { return Delay + " ms"; } }
        public Action ColorNamesChanged;
        public bool ColoredNames
        {
            get { return MapItem.ColorNames; }
            set
            {
                MapItem.ColorNames = value;
                foreach (MapItem m in Maps) m.RefreshAll();
                Changed("ColoredNames");
                if (SettingsChanged != null) SettingsChanged();
                if (ColorNamesChanged != null) ColorNamesChanged();
            }
        }
        public double BatchSize { get { return Batch; } set { Batch = Math.Max(1, (int)value); Changed("BatchSize"); if (SettingsChanged != null) SettingsChanged(); } }

        public void SetKeepPlay(bool k, bool p) { keep = k || p; play = p; }
    }

    class Track
    {
        public string Site = "", Id = "", Name = "", Author = "";
        public long TimeMs;
    }

    // ------------------------------------------------------------ Gbx-Umstellung ("direkt spielbar")
    static class GbxPatch
    {
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr LoadLibrary(string path);

        [DllImport("liblzo2.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int lzo1x_decompress_safe(byte[] src, UIntPtr srcLen, byte[] dst, ref UIntPtr dstLen, IntPtr wrkmem);

        [DllImport("liblzo2.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int lzo1x_1_compress(byte[] src, UIntPtr srcLen, byte[] dst, ref UIntPtr dstLen, byte[] wrkmem);

        static bool ready = false;
        static readonly object initLock = new object();

        public static void Init(string dllPath)
        {
            lock (initLock)
            {
                if (ready) return;
                if (!Environment.Is64BitProcess) throw new Exception("64-bit process required");
                if (!File.Exists(dllPath)) throw new Exception("liblzo2.dll not found: " + dllPath);
                if (LoadLibrary(dllPath) == IntPtr.Zero) throw new Exception("liblzo2.dll could not be loaded: " + dllPath);
                ready = true;
            }
        }

        static int IndexOf(byte[] hay, byte[] needle, int limit)
        {
            int end = Math.Min(hay.Length, limit) - needle.Length;
            for (int i = 0; i <= end; i++)
            {
                int j = 0;
                while (j < needle.Length && hay[i + j] == needle[j]) j++;
                if (j == needle.Length) return i;
            }
            return -1;
        }

        static int LastIndexOf(byte[] hay, byte[] needle)
        {
            for (int i = hay.Length - needle.Length; i >= 0; i--)
            {
                int j = 0;
                while (j < needle.Length && hay[i + j] == needle[j]) j++;
                if (j == needle.Length) return i;
            }
            return -1;
        }

        static byte[] ChunkKey(byte id)
        {
            return new byte[] { id, 0x30, 0x04, 0x03, (byte)'P', (byte)'I', (byte)'K', (byte)'S' };
        }

        static int SkipString(byte[] d, int o) { return o + 4 + BitConverter.ToInt32(d, o); }

        static int SkipId(byte[] d, int o)
        {
            uint v = BitConverter.ToUInt32(d, o);
            o += 4;
            if (v != 0xFFFFFFFF && (v & 0xC0000000) != 0 && (v & 0x3FFFFFFF) == 0) o = SkipString(d, o);
            return o;
        }

        // Map-Typ 6 -> 8, Lightmap-Kennung + Version 8 im Kopf, leerer Lightmap-Chunk 0x0304305B.
        public static string MakePlayable(string path)
        {
            byte[] d = File.ReadAllBytes(path);
            if (d.Length < 30 || d[0] != (byte)'G' || d[1] != (byte)'B' || d[2] != (byte)'X') throw new Exception("not a Gbx file");
            if (BitConverter.ToUInt16(d, 3) != 6) throw new Exception("unknown Gbx version");
            if (d[7] != (byte)'C') throw new Exception("uncompressed map is not supported");
            if (BitConverter.ToUInt32(d, 9) != 0x03043000) throw new Exception("not a map");
            int userDataSize = BitConverter.ToInt32(d, 13);
            int p = 17 + userDataSize;
            if (BitConverter.ToInt32(d, p + 4) != 0) throw new Exception("map with external references is not supported");
            p += 8;

            int n = BitConverter.ToInt32(d, 17);
            int q = 21 + 8 * n;
            int c3 = -1;
            for (int i = 0; i < n; i++)
            {
                uint cid = BitConverter.ToUInt32(d, 21 + 8 * i);
                int sz = (int)(BitConverter.ToUInt32(d, 25 + 8 * i) & 0x7FFFFFFF);
                if (cid == 0x03043003) c3 = q;
                q += sz;
            }
            if (c3 < 0) throw new Exception("header chunk missing");
            int o = c3 + 1;
            if (BitConverter.ToInt32(d, o) != 3) throw new Exception("unexpected header layout");
            o += 4;
            for (int k = 0; k < 3; k++) o = SkipId(d, o);
            o = SkipString(d, o);
            int hk = o;
            o += 1 + 4;
            o = SkipString(d, o);
            for (int k = 0; k < 3; k++) o = SkipId(d, o);
            o += 32;
            o = SkipString(d, o);
            o = SkipString(d, o);
            int lo = o;
            if (lo + 9 > p) throw new Exception("unexpected header layout");

            if (d[hk] == 8) return "already playable";
            if (d[hk] != 6) throw new Exception("unexpected map kind " + d[hk]);

            int rawSize = BitConverter.ToInt32(d, p);
            int compSize = BitConverter.ToInt32(d, p + 4);
            if (p + 8 + compSize != d.Length) throw new Exception("unexpected file length");
            byte[] comp = new byte[compSize];
            Buffer.BlockCopy(d, p + 8, comp, 0, compSize);
            byte[] body = new byte[rawSize];
            UIntPtr outLen = (UIntPtr)(uint)rawSize;
            int r = lzo1x_decompress_safe(comp, (UIntPtr)(uint)compSize, body, ref outLen, IntPtr.Zero);
            if (r != 0 || outLen.ToUInt64() != (ulong)rawSize) throw new Exception("LZO decompression failed (" + r + ")");
            int len = body.Length;
            if (len < 4 || body[len - 4] != 0x01 || body[len - 3] != 0xDE || body[len - 2] != 0xCA || body[len - 1] != 0xFA)
                throw new Exception("unexpected end of map data");

            int i18 = IndexOf(body, ChunkKey(0x18), len);
            if (i18 < 8 || body[i18 - 8] != 0x01 || body[i18 - 7] != 0xDE || body[i18 - 6] != 0xCA || body[i18 - 5] != 0xFA
                || BitConverter.ToInt32(body, i18 - 4) != 6)
                throw new Exception("map kind not found in map data");

            byte[] xmlOld = Encoding.ASCII.GetBytes("lightmap=\"0\"");
            int xi = IndexOf(d, xmlOld, p);

            ulong h = 0xcbf29ce484222325UL;
            for (int i = 0; i < p - 8; i++) { h ^= d[i]; h *= 0x100000001b3UL; }
            if (h == 0) h = 1;
            d[hk] = 8;
            body[i18 - 4] = 8;
            bool uidEmpty = true;
            for (int i = 0; i < 9; i++) { if (d[lo + i] != 0) uidEmpty = false; }
            if (uidEmpty)
            {
                Buffer.BlockCopy(BitConverter.GetBytes(h), 0, d, lo, 8);
                d[lo + 8] = 8;
            }
            if (xi > 0) d[xi + 10] = (byte)'8';

            byte[] nb = body;
            if (IndexOf(body, ChunkKey(0x5B), len) < 0)
            {
                int ip = len - 4;
                for (int id = 0x5C; id < 0x80; id++)
                {
                    int pos = LastIndexOf(body, ChunkKey((byte)id));
                    if (pos >= 0 && pos < ip) ip = pos;
                }
                nb = new byte[len + 28];
                Buffer.BlockCopy(body, 0, nb, 0, ip);
                Buffer.BlockCopy(ChunkKey(0x5B), 0, nb, ip, 8);
                nb[ip + 8] = 16;
                Buffer.BlockCopy(body, ip, nb, ip + 28, len - ip);
            }

            byte[] outBuf = new byte[nb.Length + nb.Length / 16 + 64 + 3];
            byte[] wrk = new byte[16384 * 8];
            UIntPtr cLen = (UIntPtr)(uint)outBuf.Length;
            r = lzo1x_1_compress(nb, (UIntPtr)(uint)nb.Length, outBuf, ref cLen, wrk);
            if (r != 0) throw new Exception("LZO compression failed (" + r + ")");
            int cl = (int)cLen.ToUInt64();

            string tmp = path + ".nctmp";
            using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
            {
                fs.Write(d, 0, p);
                fs.Write(BitConverter.GetBytes(nb.Length), 0, 4);
                fs.Write(BitConverter.GetBytes(cl), 0, 4);
                fs.Write(outBuf, 0, cl);
            }
            File.Delete(path);
            File.Move(tmp, path);
            return "ok";
        }
    }

    // ------------------------------------------------------------ Hauptfenster
    class MainWindow : Window
    {
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        const string UA = "SecondLap/1.2 (TMX search frontend for NationsConverterCLI)";
        const string Fields = "TrackId,TrackName,Uploader.Name,Environment,AuthorTime";
        const string AssetPrefix = "NationsConverterCLI-win-x64";
        static readonly string[] RepoCandidates = new string[] { "bigbang1112/nations-converter", "bigbang1112-cz/nations-converter" };
        static readonly string[] SiteNames = new string[] { "TMUF-X", "TMNF-X", "Nations", "Sunrise", "Original" };
        static readonly string[] SiteHosts = new string[] { "tmuf.exchange", "tmnf.exchange", "nations.tm-exchange.com", "sunrise.tm-exchange.com", "original.tm-exchange.com" };

        readonly string toolDir, exePath, settingsPath, cliOutputDir, logPath;
        readonly ViewModel vm = new ViewModel();
        Grid root, mainContent, settingsOverlay;
        Border sheet;
        System.Windows.Shapes.Ellipse ring;
        System.Windows.Shapes.Rectangle dim;
        TextBox txtSearch;
        TextBlock searchHint;
        RadioButton[] siteButtons = new RadioButton[5];
        RadioButton[] langButtons = new RadioButton[4];
        RadioButton[] themeButtons = new RadioButton[3];
        DispatcherTimer tween;
        int site = 0;
        int uiLanguage = 0; // 0 auto, 1 de, 2 en, 3 fr
        int themeMode = 0;  // 0 Windows, 1 hell, 2 dunkel
        string repo = "";
        bool loading = true;
        bool cancelRequested;
        Process currentConverter;
        double ringLen;

        // Second Life: Oberflaeche wird in dessen Fenster gezeigt
        readonly Window host;
        readonly Action onBack;
        Window Shell { get { return host ?? this; } }
        public FrameworkElement Root { get { return root; } }
        public bool IsBusy { get { return vm.Busy; } }
        public static Action<bool> ThemeToggled;
        public static Action<string> LangToggled;

        public MainWindow() : this(null, null) { }

        public MainWindow(Window hostWindow, Action back)
        {
            host = hostWindow;
            onBack = back;
            toolDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            exePath = Path.Combine(toolDir, "NationsConverterCLI.exe");
            settingsPath = Path.Combine(toolDir, "secondlap.settings.json");
            cliOutputDir = Path.Combine(toolDir, "Output");
            logPath = Path.Combine(toolDir, "secondlap.log");

            LoadSettings();
            ApplyLanguage();
            Theme.Apply(ResolveDark());

            if (host == null)
            {
                Title = "Second Lap";
                Width = 1200;
                Height = 780;
                MinWidth = 1000;
                MinHeight = 640;
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
                SetResourceReference(BackgroundProperty, "Bg");
                UseLayoutRounding = true;
                TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            }

            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("lap.ui.xaml"))
            {
                root = (Grid)XamlReader.Load(s);
            }
            if (host == null) Content = root;
            else
            {
                Theme.Target = root.Resources;
                Theme.Apply(ResolveDark());
                TextOptions.SetTextFormattingMode(root, TextFormattingMode.Display);
            }
            root.DataContext = vm;
            if (onBack != null)
            {
                Button b = (Button)root.FindName("btnBack");
                b.Visibility = Visibility.Visible;
                b.ToolTip = L.S("backMenu");
                b.Click += delegate
                {
                    if (settingsOverlay.Visibility == Visibility.Visible) ShowSettings(false);
                    SaveSettings();
                    onBack();
                };
            }

            mainContent = (Grid)root.FindName("mainContent");
            settingsOverlay = (Grid)root.FindName("settingsOverlay");
            sheet = (Border)root.FindName("sheet");
            ring = (System.Windows.Shapes.Ellipse)root.FindName("ring");
            dim = (System.Windows.Shapes.Rectangle)root.FindName("dim");
            txtSearch = (TextBox)root.FindName("txtSearch");
            searchHint = (TextBlock)root.FindName("searchHint");

            BitmapImage logo = LoadLogo();
            if (logo != null)
            {
                ((Image)root.FindName("logo")).Source = logo;
                ((Image)root.FindName("logoBig")).Source = logo;
                ((Image)root.FindName("helpLogo")).Source = logo;
                Icon = logo;
            }

            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                siteButtons[i] = (RadioButton)root.FindName("site" + i);
                siteButtons[i].Checked += delegate { if (loading) return; site = idx; vm.SiteName = SiteNames[idx]; vm.RefreshAll(); SaveSettings(); };
            }
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                langButtons[i] = (RadioButton)root.FindName("lang" + i);
                langButtons[i].Checked += delegate { if (loading) return; uiLanguage = idx; ApplyLanguage(); RefreshTexts(); SaveSettings(); BackTip(); if (LangToggled != null) LangToggled(L.Lang == 0 ? "de" : (L.Lang == 2 ? "fr" : "en")); };
            }
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                themeButtons[i] = (RadioButton)root.FindName("theme" + i);
                themeButtons[i].Checked += delegate { if (loading) return; themeMode = idx; Theme.Apply(ResolveDark()); SetTitleBar(); RefreshTexts(); SaveSettings(); if (ThemeToggled != null) ThemeToggled(Theme.Dark); };
            }
            siteButtons[site].IsChecked = true;
            langButtons[uiLanguage].IsChecked = true;
            themeButtons[themeMode].IsChecked = true;
            vm.SiteName = SiteNames[site];

            Btn("btnSearch").Click += delegate { DoSearch(); };
            Btn("btnAll").Click += delegate { foreach (MapItem m in vm.Maps) m.Selected = true; };
            Btn("btnNone").Click += delegate { foreach (MapItem m in vm.Maps) m.Selected = false; };
            Btn("btnConvert").Click += delegate { DoConvert(); };
            Btn("btnCancel").Click += delegate { CancelOrBack(); };
            Btn("btnChangeOut").Click += delegate { ChangeOutDir(); };
            Btn("btnOpenOut").Click += delegate { OpenOutDir(); };
            Btn("btnOpenOut2").Click += delegate { OpenOutDir(); };
            Btn("btnSettings").Click += delegate { ShowSettings(true); };
            Btn("btnCloseSettings").Click += delegate { ShowSettings(false); };
            Btn("btnSettingsDone").Click += delegate { ShowSettings(false); };
            Btn("btnHelp").Click += delegate { ShowHelp(true); };
            Btn("btnCloseHelp").Click += delegate { ShowHelp(false); };
            Btn("btnHelpFile").Click += delegate { OpenHelp(); };
            ((System.Windows.Shapes.Rectangle)root.FindName("helpDim")).MouseLeftButtonDown += delegate { ShowHelp(false); };
            Btn("btnUpdate").Click += delegate { DoUpdate(); };
            Btn("btnItems").Click += delegate { DoInstallItems(); };
            dim.MouseLeftButtonDown += delegate { ShowSettings(false); };

            txtSearch.TextChanged += delegate { searchHint.Visibility = txtSearch.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
            txtSearch.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; DoSearch(); } };
            UIElement keyTarget = host == null ? (UIElement)this : root;
            keyTarget.PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape && ((Grid)root.FindName("helpOverlay")).Visibility == Visibility.Visible) { ShowHelp(false); e.Handled = true; }
                else if (e.Key == Key.Escape && settingsOverlay.Visibility == Visibility.Visible) { ShowSettings(false); e.Handled = true; }
                else if (e.Key == Key.F1) { ShowHelp(true); e.Handled = true; }
            };

            vm.SettingsChanged = delegate { if (!loading) SaveSettings(); };
            vm.ColorNamesChanged = delegate { if (MapItem.ColorNames) StartNameFetch(); };
            LoadNameCache();
            vm.Maps.CollectionChanged += delegate { vm.RefreshAll(); };
            vm.ConverterVer = GetLocalVersion();
            vm.ItemsOk = ItemsInstalled();
            vm.StatusBrush = null;

            ringLen = Math.PI * (180 - 12) / 12.0;
            ring.StrokeDashArray = new DoubleCollection(new double[] { ringLen, ringLen });
            ring.StrokeDashOffset = ringLen;
            ring.Opacity = 0;

            tween = new DispatcherTimer(DispatcherPriority.Render);
            tween.Interval = TimeSpan.FromMilliseconds(16);
            tween.Tick += delegate
            {
                bool any = false;
                foreach (MapItem m in vm.Maps) if (m.StepProgress()) any = true;
                if (!any && !vm.Busy) tween.Stop();
            };

            SourceInitialized += delegate { SetTitleBar(); };
            Shell.Closing += delegate(object s, CancelEventArgs e)
            {
                if (vm.Busy)
                {
                    e.Cancel = true;
                    return;
                }
                SaveSettings();
            };
            if (host == null) Loaded += delegate { txtSearch.Focus(); };
            else root.Loaded += delegate { txtSearch.Focus(); };

            loading = false;
            vm.RefreshAll();
            if (!File.Exists(exePath)) SetStatus(L.S("noExe") + " " + toolDir, "Danger");
        }

        Button Btn(string name) { return (Button)root.FindName(name); }

        BitmapImage LoadLogo()
        {
            try
            {
                Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("lap.logo.png");
                if (s == null) return null;
                BitmapImage b = new BitmapImage();
                b.BeginInit();
                b.StreamSource = s;
                b.CacheOption = BitmapCacheOption.OnLoad;
                b.EndInit();
                b.Freeze();
                return b;
            }
            catch { return null; }
        }

        void SetTitleBar()
        {
            try
            {
                IntPtr h = new WindowInteropHelper(Shell).Handle;
                if (h == IntPtr.Zero) return;
                int v = Theme.Dark ? 1 : 0;
                if (DwmSetWindowAttribute(h, 20, ref v, 4) != 0) DwmSetWindowAttribute(h, 19, ref v, 4);
            }
            catch { }
        }

        void BackTip()
        {
            Button b = root == null ? null : (Button)root.FindName("btnBack");
            if (b != null) b.ToolTip = L.S("backMenu");
        }

        // von Second Life: Hell/Dunkel und Sprache der anderen Werkzeuge uebernehmen
        public void SetDarkFromShell(bool dark)
        {
            if (themeMode != 0 && ResolveDark() == dark) return;
            loading = true;
            themeMode = dark ? 2 : 1;
            themeButtons[themeMode].IsChecked = true;
            loading = false;
            Theme.Apply(dark); SetTitleBar(); RefreshTexts(); SaveSettings();
        }

        public void SetLangFromShell(string l)
        {
            int idx = l == "de" ? 1 : (l == "fr" ? 3 : 2);
            if (uiLanguage == idx) return;
            loading = true;
            uiLanguage = idx;
            langButtons[idx].IsChecked = true;
            loading = false;
            ApplyLanguage(); RefreshTexts(); SaveSettings(); BackTip();
        }

        public bool UsesFrench { get { return uiLanguage == 3; } }

        bool ResolveDark()
        {
            if (themeMode == 1) return false;
            if (themeMode == 2) return true;
            return Theme.WindowsUsesDark();
        }

        void ApplyLanguage()
        {
            if (uiLanguage == 1) L.Lang = 0;
            else if (uiLanguage == 2) L.Lang = 1;
            else if (uiLanguage == 3) L.Lang = 2;
            else
            {
                string two = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                L.Lang = two == "de" ? 0 : (two == "fr" ? 2 : 1);
            }
        }

        void RefreshTexts()
        {
            vm.RefreshAll();
            foreach (MapItem m in vm.Maps) m.RefreshAll();
        }

        void SetStatus(string text, string brushKey)
        {
            vm.Status = text;
            vm.StatusBrush = brushKey == null ? null : Theme.B(brushKey);
            vm.RefreshAll();
        }

        void Log(string line)
        {
            try { File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + Environment.NewLine, Encoding.UTF8); } catch { }
        }

        void UiLog(string line)
        {
            vm.LogLinesCol.Add(line);
            while (vm.LogLinesCol.Count > 4) vm.LogLinesCol.RemoveAt(0);
            vm.RefreshAll();
        }

        void Err(string msg) { MessageBox.Show(Shell, msg, "Second Lap", MessageBoxButton.OK, MessageBoxImage.Error); }

        // ---------------------------------------------------------- Einstellungen
        static string GetTmUserDir()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            foreach (string n in new string[] { "Trackmania", "Trackmania2020" })
            {
                string p = Path.Combine(docs, n);
                if (Directory.Exists(p)) return p;
            }
            return null;
        }

        static bool ItemsInstalled()
        {
            string tm = GetTmUserDir();
            return tm != null && Directory.Exists(Path.Combine(tm, "Items\\NC2"));
        }

        static object J(object o, string key)
        {
            Dictionary<string, object> d = o as Dictionary<string, object>;
            if (d == null) return null;
            object v;
            return d.TryGetValue(key, out v) ? v : null;
        }

        static List<object> Arr(object o)
        {
            List<object> list = new List<object>();
            IEnumerable e = o as IEnumerable;
            if (e == null || o is string) return list;
            foreach (object x in e) list.Add(x);
            return list;
        }

        static string Str(object o) { return o == null ? "" : Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture); }

        static long Num(object o)
        {
            if (o == null) return 0;
            try { return Convert.ToInt64(o, System.Globalization.CultureInfo.InvariantCulture); } catch { return 0; }
        }

        static JavaScriptSerializer NewJson()
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            return js;
        }

        void LoadSettings()
        {
            string outDir = "";
            string siteHost = "tmuf.exchange";
            bool keep = true, play = true;
            try
            {
                string src = settingsPath;
                string legacy = Path.Combine(toolDir, "nc-tmx.settings.json");
                if (!File.Exists(src) && File.Exists(legacy)) src = legacy;
                if (File.Exists(src))
                {
                    object r = NewJson().DeserializeObject(File.ReadAllText(src, Encoding.UTF8));
                    if (Str(J(r, "OutputDir")).Length > 0) outDir = Str(J(r, "OutputDir"));
                    if (Str(J(r, "Site")).Length > 0) siteHost = Str(J(r, "Site"));
                    repo = Str(J(r, "Repo"));
                    if (J(r, "KeepMedalTimes") is bool) keep = (bool)J(r, "KeepMedalTimes");
                    if (J(r, "NoLightmaps") is bool) play = (bool)J(r, "NoLightmaps");
                    if (J(r, "UiLanguage") != null) uiLanguage = (int)Num(J(r, "UiLanguage"));
                    else if (J(r, "Language") != null) uiLanguage = (int)Num(J(r, "Language")) + 1;
                    if (J(r, "Theme") != null) themeMode = (int)Num(J(r, "Theme"));
                    else if (J(r, "Dark") is bool) themeMode = (bool)J(r, "Dark") ? 2 : 1;
                    if (J(r, "DelayMs") != null) vm.Delay = (int)Num(J(r, "DelayMs"));
                    if (J(r, "BatchSize") != null) vm.Batch = Math.Max(1, (int)Num(J(r, "BatchSize")));
                    if (J(r, "ColoredNames") is bool) MapItem.ColorNames = (bool)J(r, "ColoredNames");
                }
            }
            catch { }
            if (uiLanguage < 0 || uiLanguage > 3) uiLanguage = 0;
            if (themeMode < 0 || themeMode > 2) themeMode = 0;
            if (outDir.Length == 0)
            {
                string tm = GetTmUserDir();
                outDir = tm != null ? Path.Combine(tm, "Maps\\Second Lap") : Path.Combine(toolDir, "Converted");
            }
            for (int i = 0; i < SiteHosts.Length; i++) if (SiteHosts[i] == siteHost) site = i;
            vm.OutDirValue = outDir;
            vm.SetKeepPlay(keep, play);
        }

        void SaveSettings()
        {
            try
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["Site"] = SiteHosts[site];
                d["OutputDir"] = vm.OutDirValue;
                d["Repo"] = repo;
                d["KeepMedalTimes"] = vm.KeepTimes;
                d["NoLightmaps"] = vm.Playable;
                d["UiLanguage"] = uiLanguage;
                d["Theme"] = themeMode;
                d["DelayMs"] = vm.Delay;
                d["BatchSize"] = vm.Batch;
                d["ColoredNames"] = MapItem.ColorNames;
                File.WriteAllText(settingsPath, NewJson().Serialize(d), new UTF8Encoding(false));
            }
            catch { }
        }

        // ---------------------------------------------------------- Einstellungs-Dialog
        void ShowSettings(bool show)
        {
            if (show)
            {
                vm.ItemsOk = ItemsInstalled();
                vm.ConverterVer = GetLocalVersion();
                vm.RefreshAll();
            }
            else SaveSettings();
            AnimateOverlay("settingsOverlay", "sheet", "dim", "sheetMove", "sheetScale", show);
        }

        void ShowHelp(bool show)
        {
            if (show)
            {
                if (settingsOverlay.Visibility == Visibility.Visible) return;
                BuildHelp();
            }
            AnimateOverlay("helpOverlay", "helpSheet", "helpDim", "helpMove", "helpScale", show);
        }

        void AnimateOverlay(string overlayName, string sheetName, string dimName, string moveName, string scaleName, bool show)
        {
            Grid overlay = (Grid)root.FindName(overlayName);
            FrameworkElement sh = (FrameworkElement)root.FindName(sheetName);
            FrameworkElement dm = (FrameworkElement)root.FindName(dimName);
            TranslateTransform move = (TranslateTransform)root.FindName(moveName);
            ScaleTransform scale = (ScaleTransform)root.FindName(scaleName);
            Duration fast = new Duration(TimeSpan.FromMilliseconds(220));
            Duration slow = new Duration(TimeSpan.FromMilliseconds(340));
            CubicEase ease = new CubicEase();
            ease.EasingMode = EasingMode.EaseOut;

            if (show)
            {
                overlay.Visibility = Visibility.Visible;
                BlurEffect blur = new BlurEffect();
                blur.Radius = 0;
                mainContent.Effect = blur;
                blur.BeginAnimation(BlurEffect.RadiusProperty, new DoubleAnimation(0, 4, fast));
                dm.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, fast));
                DoubleAnimation a = new DoubleAnimation(0, 1, slow); a.EasingFunction = ease;
                sh.BeginAnimation(OpacityProperty, a);
                DoubleAnimation m = new DoubleAnimation(14, 0, slow); m.EasingFunction = ease;
                move.BeginAnimation(TranslateTransform.YProperty, m);
                DoubleAnimation sx = new DoubleAnimation(0.98, 1, slow); sx.EasingFunction = ease;
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, sx);
            }
            else
            {
                if (overlay.Visibility != Visibility.Visible) return;
                BlurEffect blur = mainContent.Effect as BlurEffect;
                if (blur != null) blur.BeginAnimation(BlurEffect.RadiusProperty, new DoubleAnimation(0, fast));
                dm.BeginAnimation(OpacityProperty, new DoubleAnimation(0, fast));
                move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, fast));
                DoubleAnimation a = new DoubleAnimation(0, fast);
                a.Completed += delegate
                {
                    overlay.Visibility = Visibility.Collapsed;
                    mainContent.Effect = null;
                };
                sh.BeginAnimation(OpacityProperty, a);
            }
        }

        // ---------------------------------------------------------- Anleitung im Programm
        StackPanel helpBody, helpNav;
        ScrollViewer helpScroll;
        List<FrameworkElement> helpSections = new List<FrameworkElement>();
        List<Button> helpNavButtons = new List<Button>();
        DispatcherTimer helpScrollTimer;
        double helpScrollTarget;

        void BuildHelp()
        {
            helpBody = (StackPanel)root.FindName("helpBody");
            helpNav = (StackPanel)root.FindName("helpNav");
            helpScroll = (ScrollViewer)root.FindName("helpScroll");
            helpBody.Children.Clear();
            helpNav.Children.Clear();
            helpSections.Clear();
            helpNavButtons.Clear();
            helpScroll.ScrollToTop();

            string file = Path.Combine(toolDir, L.Lang == 0 ? "LIESMICH.txt" : "README.txt");
            if (!File.Exists(file)) file = Path.Combine(toolDir, "LIESMICH.txt");
            if (!File.Exists(file))
            {
                helpBody.Children.Add(Para(L.S("helpMissing") + " " + file));
                return;
            }
            string[] lines = File.ReadAllText(file, Encoding.UTF8).Replace("\r\n", "\n").Split('\n');

            Regex secRe = new Regex(@"^(\d+)\.\s+(.+)$");
            Regex itemRe = new Regex(@"^(\s*)(•|–|-|\d+\.|[a-z]\))\s+(.*)$");
            Regex subRe = new Regex(@"^\s+(\S.*?)\s{2,}–\s+(.*)$");
            StringBuilder para = new StringBuilder();
            StackPanel list = null;
            TextBlock lastItem = null;
            int lastIndent = 0;
            bool inHeader = true;

            Action flushPara = delegate
            {
                if (para.Length > 0) { helpBody.Children.Add(Para(para.ToString().Trim())); para.Clear(); }
            };
            Action endList = delegate { list = null; lastItem = null; };

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd();
                string next = i + 1 < lines.Length ? lines[i + 1].Trim() : "";
                bool underline = next.Length > 2 && next.Trim('-').Length == 0 || next.Length > 2 && next.Trim('=').Length == 0;

                // Titel ganz oben
                if (inHeader && underline && next.Trim('=').Length == 0)
                {
                    TextBlock t = new TextBlock();
                    t.Text = line.Trim();
                    t.FontSize = 26;
                    t.FontWeight = FontWeights.Bold;
                    t.Margin = new Thickness(0, 0, 0, 10);
                    t.TextWrapping = TextWrapping.Wrap;
                    helpBody.Children.Add(t);
                    i++;
                    continue;
                }
                // Abschnitt
                Match sm = secRe.Match(line.Trim());
                if (underline && sm.Success && next.Trim('-').Length == 0)
                {
                    flushPara(); endList();
                    inHeader = false;
                    AddSection(sm.Groups[1].Value, sm.Groups[2].Value.Trim());
                    i++;
                    continue;
                }
                if (line.Trim().Length == 0) { flushPara(); endList(); continue; }

                bool indented = line.StartsWith(" ");
                Match sub = subRe.Match(line);
                Match im = itemRe.Match(line);
                if (indented && sub.Success && !im.Success)
                {
                    flushPara();
                    if (list == null) { list = NewList(); }
                    list.Children.Add(KeyValue(sub.Groups[1].Value.Trim(), sub.Groups[2].Value.Trim(), line.Length - line.TrimStart().Length > 4));
                    lastItem = null;
                    continue;
                }
                if (indented && im.Success)
                {
                    flushPara();
                    if (list == null) { list = NewList(); }
                    int indent = im.Groups[1].Value.Length;
                    lastItem = Item(list, im.Groups[2].Value, im.Groups[3].Value.Trim(), indent > 4);
                    lastIndent = indent;
                    continue;
                }
                if (indented && lastItem != null)
                {
                    AppendText(lastItem, " " + line.Trim());
                    continue;
                }
                if (!indented && line.EndsWith(":") && line.Length < 60)
                {
                    flushPara(); endList();
                    TextBlock lbl = new TextBlock();
                    lbl.Text = line;
                    lbl.FontWeight = FontWeights.SemiBold;
                    lbl.Margin = new Thickness(0, 14, 0, 4);
                    helpBody.Children.Add(lbl);
                    continue;
                }
                endList();
                para.Append(line.Trim()).Append(' ');
            }
            flushPara();
            UpdateHelpNav(0);
        }

        void AddSection(string num, string title)
        {
            StackPanel head = new StackPanel();
            head.Orientation = Orientation.Horizontal;
            head.Margin = new Thickness(0, helpSections.Count == 0 ? 18 : 34, 0, 10);
            Border pill = new Border();
            pill.CornerRadius = new CornerRadius(8);
            pill.MinWidth = 28;
            pill.Height = 28;
            pill.Margin = new Thickness(0, 0, 12, 0);
            pill.SetResourceReference(Border.BackgroundProperty, "Accent");
            TextBlock n = new TextBlock();
            n.Text = num;
            n.FontWeight = FontWeights.Bold;
            n.HorizontalAlignment = HorizontalAlignment.Center;
            n.VerticalAlignment = VerticalAlignment.Center;
            n.SetResourceReference(TextBlock.ForegroundProperty, "AccentFg");
            pill.Child = n;
            TextBlock t = new TextBlock();
            t.Text = Nice(title);
            t.FontSize = 19;
            t.FontWeight = FontWeights.Bold;
            t.VerticalAlignment = VerticalAlignment.Center;
            head.Children.Add(pill);
            head.Children.Add(t);
            helpBody.Children.Add(head);
            helpSections.Add(head);

            int idx = helpSections.Count - 1;
            Button b = new Button();
            b.Style = (Style)root.FindResource("NavItem");
            StackPanel c = new StackPanel();
            c.Orientation = Orientation.Horizontal;
            TextBlock nn = new TextBlock();
            nn.Text = num;
            nn.Width = 22;
            nn.FontWeight = FontWeights.SemiBold;
            nn.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
            TextBlock tt = new TextBlock();
            tt.Text = Nice(title);
            tt.TextTrimming = TextTrimming.CharacterEllipsis;
            tt.MaxWidth = 160;
            c.Children.Add(nn);
            c.Children.Add(tt);
            b.Content = c;
            b.Click += delegate { ScrollHelpTo(idx); };
            helpNav.Children.Add(b);
            helpNavButtons.Add(b);
        }

        // "OPENPLANET-PLUGIN \"BATCH MAP UPLOAD\"" -> "Openplanet-Plugin \"Batch Map Upload\""; Woerter mit Ziffern bleiben
        static string Nice(string title)
        {
            if (title != title.ToUpperInvariant()) return title;
            StringBuilder sb = new StringBuilder();
            foreach (string w in title.Split(' '))
            {
                if (sb.Length > 0) sb.Append(' ');
                if (Regex.IsMatch(w, @"\d") || w.Length <= 2) { sb.Append(w); continue; }
                StringBuilder ww = new StringBuilder();
                bool start = true;
                foreach (char ch in w)
                {
                    if (char.IsLetter(ch)) { ww.Append(start ? ch : char.ToLowerInvariant(ch)); start = false; }
                    else { ww.Append(ch); start = ch == '-' || ch == '"' || ch == '„' || ch == '/'; }
                }
                sb.Append(ww.ToString());
            }
            return sb.ToString();
        }

        StackPanel NewList()
        {
            StackPanel sp = new StackPanel();
            sp.Margin = new Thickness(0, 4, 0, 6);
            helpBody.Children.Add(sp);
            return sp;
        }

        TextBlock Para(string text)
        {
            TextBlock t = new TextBlock();
            t.TextWrapping = TextWrapping.Wrap;
            t.LineHeight = 21;
            t.Margin = new Thickness(0, 4, 0, 8);
            t.SetResourceReference(TextBlock.ForegroundProperty, "TxtSoft");
            AppendText(t, text);
            return t;
        }

        TextBlock Item(StackPanel list, string marker, string text, bool sub)
        {
            Grid g = new Grid();
            g.Margin = new Thickness(sub ? 26 : 2, 3, 0, 3);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            FrameworkElement mark;
            if (marker == "•" || marker == "–" || marker == "-")
            {
                System.Windows.Shapes.Ellipse dot = new System.Windows.Shapes.Ellipse();
                dot.Width = 6; dot.Height = 6;
                dot.Margin = new Thickness(4, 8, 0, 0);
                dot.HorizontalAlignment = HorizontalAlignment.Left;
                dot.VerticalAlignment = VerticalAlignment.Top;
                dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, marker == "•" ? "Accent" : "Faint");
                mark = dot;
            }
            else
            {
                TextBlock m = new TextBlock();
                m.Text = marker;
                m.FontWeight = FontWeights.SemiBold;
                m.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
                mark = m;
            }
            TextBlock t = new TextBlock();
            t.TextWrapping = TextWrapping.Wrap;
            t.LineHeight = 21;
            t.SetResourceReference(TextBlock.ForegroundProperty, "TxtSoft");
            AppendText(t, text);
            Grid.SetColumn(t, 1);
            g.Children.Add(mark);
            g.Children.Add(t);
            list.Children.Add(g);
            return t;
        }

        FrameworkElement KeyValue(string key, string value, bool sub)
        {
            Grid g = new Grid();
            g.Margin = new Thickness(sub ? 28 : 2, 3, 0, 3);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Border chip = new Border();
            chip.CornerRadius = new CornerRadius(6);
            chip.Padding = new Thickness(8, 2, 8, 3);
            chip.HorizontalAlignment = HorizontalAlignment.Left;
            chip.VerticalAlignment = VerticalAlignment.Top;
            chip.SetResourceReference(Border.BackgroundProperty, "Raised");
            TextBlock k = new TextBlock();
            k.Text = key;
            k.FontSize = 12;
            k.FontWeight = FontWeights.SemiBold;
            k.TextWrapping = TextWrapping.Wrap;
            chip.Child = k;
            TextBlock v = new TextBlock();
            v.TextWrapping = TextWrapping.Wrap;
            v.LineHeight = 21;
            v.Margin = new Thickness(10, 0, 0, 0);
            v.SetResourceReference(TextBlock.ForegroundProperty, "TxtSoft");
            AppendText(v, value);
            Grid.SetColumn(v, 1);
            g.Children.Add(chip);
            g.Children.Add(v);
            return g;
        }

        // Text in Anfuehrungszeichen hervorheben
        static void AppendText(TextBlock t, string text)
        {
            Regex q = new Regex("(\"[^\"]+\"|„[^“\"]+[“\"]|«[^»]+»)");
            int pos = 0;
            foreach (Match m in q.Matches(text))
            {
                if (m.Index > pos) t.Inlines.Add(new System.Windows.Documents.Run(text.Substring(pos, m.Index - pos)));
                System.Windows.Documents.Run r = new System.Windows.Documents.Run(m.Value);
                r.FontWeight = FontWeights.SemiBold;
                r.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Txt");
                t.Inlines.Add(r);
                pos = m.Index + m.Length;
            }
            if (pos < text.Length) t.Inlines.Add(new System.Windows.Documents.Run(text.Substring(pos)));
        }

        void ScrollHelpTo(int idx)
        {
            if (idx < 0 || idx >= helpSections.Count) return;
            Point p = helpSections[idx].TransformToAncestor(helpBody).Transform(new Point(0, 0));
            helpScrollTarget = Math.Max(0, Math.Min(p.Y - 8, helpScroll.ScrollableHeight));
            UpdateHelpNav(idx);
            if (helpScrollTimer == null)
            {
                helpScrollTimer = new DispatcherTimer(DispatcherPriority.Render);
                helpScrollTimer.Interval = TimeSpan.FromMilliseconds(16);
                helpScrollTimer.Tick += delegate
                {
                    double cur = helpScroll.VerticalOffset;
                    double d = helpScrollTarget - cur;
                    if (Math.Abs(d) < 1) { helpScroll.ScrollToVerticalOffset(helpScrollTarget); helpScrollTimer.Stop(); return; }
                    helpScroll.ScrollToVerticalOffset(cur + d * 0.2);
                };
            }
            helpScrollTimer.Start();
        }

        void UpdateHelpNav(int active)
        {
            for (int i = 0; i < helpNavButtons.Count; i++) helpNavButtons[i].Tag = i == active ? "active" : null;
        }

        // ---------------------------------------------------------- allgemeine Helfer
        static string HttpGet(string url)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = UA;
            req.Accept = "application/json";
            req.Timeout = 30000;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (WebResponse resp = req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                return sr.ReadToEnd();
            }
        }

        static void HttpDownload(string url, string file, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = UA;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            using (WebResponse resp = req.GetResponse())
            using (Stream s = resp.GetResponseStream())
            using (FileStream fs = new FileStream(file, FileMode.Create, FileAccess.Write))
            {
                s.CopyTo(fs);
            }
        }

        static string RemoveTmFormat(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return Regex.Replace(s, @"\$(?:[0-9a-fA-F]{3}|[lhpLHP](?:\[[^\]]*\])?|.)?", "").Trim();
        }

        static string SafeName(string s)
        {
            string n = RemoveTmFormat(s);
            foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_');
            n = n.Replace('"', '_').Replace('%', '_').Trim(' ', '.');
            if (n.Length > 80) n = n.Substring(0, 80).Trim();
            if (n.Length == 0) n = "Track";
            return n;
        }

        string GetLocalVersion()
        {
            try
            {
                if (!File.Exists(exePath)) return "-";
                string v = FileVersionInfo.GetVersionInfo(exePath).ProductVersion;
                if (string.IsNullOrEmpty(v)) return "-";
                return v.Split('+')[0].Trim();
            }
            catch { return "-"; }
        }

        void OpenOutDir()
        {
            try
            {
                Directory.CreateDirectory(vm.OutDirValue);
                Process.Start("explorer.exe", "\"" + vm.OutDirValue + "\"");
            }
            catch (Exception ex) { Err(ex.Message); }
        }

        void ChangeOutDir()
        {
            using (System.Windows.Forms.FolderBrowserDialog dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                dlg.Description = L.S("pickOut");
                if (Directory.Exists(vm.OutDirValue)) dlg.SelectedPath = vm.OutDirValue;
                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    vm.OutDirValue = dlg.SelectedPath;
                    vm.RefreshAll();
                    MarkExisting();
                    SaveSettings();
                }
            }
        }

        void OpenHelp()
        {
            string readme = Path.Combine(toolDir, L.Lang == 0 ? "LIESMICH.txt" : "README.txt");
            if (!File.Exists(readme)) readme = Path.Combine(toolDir, "LIESMICH.txt");
            try { Process.Start(readme); } catch (Exception ex) { Err(ex.Message); }
        }

        // ---------------------------------------------------------- TMX-Suche
        List<Track> TmxSearch(string host, string query, Action<int> progress)
        {
            List<Track> all = new List<Track>();
            string after = null;
            for (int page = 0; page < 30; page++)
            {
                string url = "https://" + host + "/api/tracks?count=100&fields=" + Uri.EscapeDataString(Fields) + query + (after != null ? "&after=" + after : "");
                object r = NewJson().DeserializeObject(HttpGet(url));
                int cnt = 0;
                string last = null;
                foreach (object it in Arr(J(r, "Results")))
                {
                    Track t = new Track();
                    t.Site = host;
                    t.Id = Str(J(it, "TrackId"));
                    t.Name = RemoveTmFormat(Str(J(it, "TrackName")));
                    t.Author = Str(J(J(it, "Uploader"), "Name"));
                    t.TimeMs = Num(J(it, "AuthorTime"));
                    if (t.Id.Length == 0) continue;
                    all.Add(t);
                    cnt++;
                    last = t.Id;
                }
                if (progress != null) progress(all.Count);
                bool more = (J(r, "More") is bool) && (bool)J(r, "More");
                if (!more || cnt == 0) break;
                after = last;
            }
            return all;
        }

        string ExpectedOutput(MapItem m)
        {
            return Path.Combine(vm.OutDirValue, SafeName(m.Name) + ".Map.Gbx");
        }

        void MarkExisting()
        {
            foreach (MapItem m in vm.Maps)
            {
                if (m.Phase != Phase.Idle) continue;
                bool exists = File.Exists(ExpectedOutput(m));
                m.StatusKey = exists ? "stExists" : "stNew";
                m.ChipKind = exists ? Chip.Good : Chip.Info;
                m.RefreshAll();
            }
        }

        async void DoSearch()
        {
            if (vm.Busy) return;
            string text = txtSearch.Text.Trim();
            if (text.Length == 0) { txtSearch.Focus(); return; }

            for (int i = 0; i < SiteHosts.Length; i++)
                if (text.IndexOf(SiteHosts[i], StringComparison.OrdinalIgnoreCase) >= 0) siteButtons[i].IsChecked = true;
            string host = SiteHosts[site];

            string authorQ = null, nameQ = null;
            List<string> ids = new List<string>();
            Match ms = Regex.Match(text, @"tracksearch\?(.*)$");
            if (ms.Success)
            {
                string query = "";
                foreach (string part in ms.Groups[1].Value.Split('&'))
                    if (part.StartsWith("query=")) query = Uri.UnescapeDataString(part.Substring(6).Replace('+', ' '));
                text = query;
            }
            foreach (Match m in Regex.Matches(text, @"(?:trackshow|trackgbx|tracks)/(\d+)")) ids.Add(m.Groups[1].Value);
            if (ids.Count == 0 && Regex.IsMatch(text, @"^[\d\s,;]+$"))
                foreach (Match m in Regex.Matches(text, @"\d+")) ids.Add(m.Value);
            if (ids.Count == 0)
            {
                Match ma = Regex.Match(text, "author:\\s*\"([^\"]+)\"");
                if (!ma.Success) ma = Regex.Match(text, @"author:\s*(\S+)");
                if (ma.Success) { authorQ = ma.Groups[1].Value; text = text.Replace(ma.Value, ""); }
                text = Regex.Replace(text, "\\b\\w+:\\s*(\"[^\"]*\"|\\S+)", "").Trim();
                if (text.Length > 0) nameQ = text;
            }

            vm.Busy = true;
            SetStatus(L.S("searching"), "Info");
            try
            {
                List<Track> tracks;
                Action<int> prog = delegate(int n) { Dispatcher.BeginInvoke(new Action(delegate { SetStatus(string.Format(L.S("searchProgress"), n), "Info"); })); };
                if (ids.Count > 0)
                {
                    string q = "&id=" + string.Join(",", ids.ToArray());
                    tracks = await Task.Run(delegate() { return TmxSearch(host, q, prog); });
                }
                else if (authorQ != null)
                {
                    string q = "&author=" + Uri.EscapeDataString(authorQ) + (nameQ != null ? "&name=" + Uri.EscapeDataString(nameQ) : "");
                    tracks = await Task.Run(delegate() { return TmxSearch(host, q, prog); });
                }
                else
                {
                    // Freitext: erst als Author, sonst als Map-Name
                    string qa = "&author=" + Uri.EscapeDataString(nameQ ?? "");
                    tracks = await Task.Run(delegate() { return TmxSearch(host, qa, prog); });
                    if (tracks.Count == 0)
                    {
                        string qn = "&name=" + Uri.EscapeDataString(nameQ ?? "");
                        tracks = await Task.Run(delegate() { return TmxSearch(host, qn, prog); });
                    }
                }

                vm.ShowResultPanel = false;
                vm.Finished = false;
                vm.LogLinesCol.Clear();
                vm.Maps.Clear();
                foreach (Track t in tracks)
                {
                    MapItem m = new MapItem();
                    m.Site = t.Site; m.Id = t.Id; m.Name = t.Name.Length > 0 ? t.Name : "Track " + t.Id; m.Author = t.Author; m.TimeMs = t.TimeMs;
                    m.SelectionChanged = delegate { vm.RefreshAll(); };
                    vm.Maps.Add(m);
                }
                MarkExisting();
                foreach (MapItem m in vm.Maps) m.Selected = m.StatusKey != "stExists";
                SetStatus(string.Format(L.S("searchDone"), tracks.Count), null);
                StartNameFetch();
            }
            catch (Exception ex)
            {
                SetStatus(L.S("searchFailed") + " " + ex.Message, "Danger");
                Log("Search: " + ex);
            }
            finally
            {
                vm.Busy = false;
                vm.RefreshAll();
            }
        }

        // ---------------------------------------------------------- formatierte Namen von TMX
        Dictionary<string, string> nameCache = new Dictionary<string, string>();
        int nameGeneration;
        string NameCachePath { get { return Path.Combine(toolDir, "secondlap.names.json"); } }

        void LoadNameCache()
        {
            try
            {
                if (!File.Exists(NameCachePath)) return;
                Dictionary<string, object> d = NewJson().DeserializeObject(File.ReadAllText(NameCachePath, Encoding.UTF8)) as Dictionary<string, object>;
                if (d == null) return;
                foreach (KeyValuePair<string, object> kv in d) nameCache[kv.Key] = Str(kv.Value);
            }
            catch { }
        }

        void SaveNameCache()
        {
            try { File.WriteAllText(NameCachePath, NewJson().Serialize(nameCache), new UTF8Encoding(false)); } catch { }
        }

        static string FetchGbxName(string host, string id)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create("https://" + host + "/trackgbx/" + id);
            req.UserAgent = UA;
            req.Timeout = 20000;
            req.ReadWriteTimeout = 20000;
            req.AddRange(0, 16383);
            using (WebResponse resp = req.GetResponse())
            using (Stream s = resp.GetResponseStream())
            {
                byte[] buf = new byte[16384];
                int len = 0, r;
                while (len < buf.Length && (r = s.Read(buf, len, buf.Length - len)) > 0) len += r;
                req.Abort();
                return TmText.ReadGbxName(buf, len);
            }
        }

        async void StartNameFetch()
        {
            int gen = ++nameGeneration;
            if (!MapItem.ColorNames) return;
            List<MapItem> items = new List<MapItem>(vm.Maps);
            int fetched = 0;
            foreach (MapItem m in items)
            {
                if (gen != nameGeneration || !MapItem.ColorNames) return;
                string key = m.Site + "/" + m.Id;
                string cached;
                if (nameCache.TryGetValue(key, out cached))
                {
                    if (cached.Length > 0) { m.RawName = cached; m.RefreshAll(); }
                    continue;
                }
                // waehrend des Konvertierens TMX nicht zusaetzlich belasten
                while (vm.Busy && vm.ShowResultPanel) { await Task.Delay(500); if (gen != nameGeneration) return; }
                string host = m.Site, id = m.Id;
                string name = null;
                try { name = await Task.Run(delegate() { return FetchGbxName(host, id); }); }
                catch (Exception ex) { Log("Name " + key + ": " + ex.Message); }
                if (gen != nameGeneration) return;
                nameCache[key] = name ?? "";
                if (!string.IsNullOrEmpty(name)) { m.RawName = name; m.RefreshAll(); }
                if (++fetched % 20 == 0) SaveNameCache();
                await Task.Delay(Math.Max(150, vm.Delay / 2));
            }
            if (fetched > 0) SaveNameCache();
        }

        // ---------------------------------------------------------- Konvertieren
        void SetKeepMedalTimes(bool on)
        {
            string dir = Path.Combine(toolDir, "Config\\Default");
            string file = Path.Combine(dir, "Config.yml");
            string val = on ? "true" : "false";
            if (!File.Exists(file))
            {
                if (!on) return;
                Directory.CreateDirectory(dir);
                File.WriteAllText(file, "KeepMedalTimes: true\r\n", new UTF8Encoding(false));
                return;
            }
            string text = File.ReadAllText(file);
            if (Regex.IsMatch(text, "(?m)^KeepMedalTimes:"))
                text = Regex.Replace(text, "(?m)^KeepMedalTimes:[^\\r\\n]*", "KeepMedalTimes: " + val);
            else if (on)
                text = text.TrimEnd() + "\r\nKeepMedalTimes: true\r\n";
            else
                return;
            File.WriteAllText(file, text, new UTF8Encoding(false));
        }

        void UpdateRing()
        {
            double p = vm.Total > 0 ? (double)vm.DoneCount / vm.Total : 0;
            ring.Opacity = p > 0 ? 1 : 0;
            DoubleAnimation a = new DoubleAnimation(ringLen * (1 - p), new Duration(TimeSpan.FromMilliseconds(600)));
            CubicEase e = new CubicEase(); e.EasingMode = EasingMode.EaseOut;
            a.EasingFunction = e;
            ring.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty, a);
            vm.RefreshAll();
        }

        void SetBusyList(bool busy)
        {
            foreach (MapItem m in vm.Maps) { m.Busy = busy; m.RefreshAll(); }
        }

        void CancelOrBack()
        {
            if (vm.Busy)
            {
                cancelRequested = true;
                try { if (currentConverter != null && !currentConverter.HasExited) currentConverter.Kill(); } catch { }
                return;
            }
            // zurueck zur Auswahl
            vm.ShowResultPanel = false;
            vm.Finished = false;
            vm.LogLinesCol.Clear();
            foreach (MapItem m in vm.Maps)
            {
                bool done = m.Phase == Phase.Done;
                bool failed = m.Phase == Phase.Error;
                m.Phase = Phase.Idle;
                m.Busy = false;
                m.ResetProgress();
                if (done) { m.StatusKey = "stExists"; m.ChipKind = Chip.Good; m.Selected = false; }
                else if (failed) { m.ChipKind = Chip.Bad; m.StatusKey = "stError"; }
                m.RefreshAll();
            }
            MarkExistingKeepErrors();
            SetStatus("", null);
        }

        void MarkExistingKeepErrors()
        {
            foreach (MapItem m in vm.Maps)
            {
                if (m.StatusKey == "stError") continue;
                bool exists = File.Exists(ExpectedOutput(m));
                m.StatusKey = exists ? "stExists" : "stNew";
                m.ChipKind = exists ? Chip.Good : Chip.Info;
                m.RefreshAll();
            }
        }

        async void DoConvert()
        {
            if (vm.Busy) return;
            if (!File.Exists(exePath)) { Err(L.S("noExe") + "\n" + toolDir); return; }
            List<MapItem> todo = new List<MapItem>();
            foreach (MapItem m in vm.Maps) if (m.Selected) todo.Add(m);
            if (todo.Count == 0) return;
            string outDir = vm.OutDirValue;
            bool makePlayable = vm.Playable;
            bool keepTimes = vm.KeepTimes;
            SaveSettings();

            // Liste auf die gewaehlten Maps reduzieren (Reihenfolge bleibt)
            List<MapItem> others = new List<MapItem>();
            foreach (MapItem m in vm.Maps) if (!m.Selected) others.Add(m);
            foreach (MapItem m in others) vm.Maps.Remove(m);

            cancelRequested = false;
            vm.Busy = true;
            vm.ShowResultPanel = true;
            vm.Finished = false;
            vm.Loaded = vm.Converted = vm.Errors = vm.DoneCount = 0;
            vm.Total = todo.Count;
            vm.LogLinesCol.Clear();
            foreach (MapItem m in todo) { m.ResetProgress(); m.Set(Phase.Waiting, "stWaiting", Chip.Neutral, 0); }
            SetBusyList(true);
            UpdateRing();
            tween.Start();
            SetStatus(string.Format(L.S("convertingTo"), todo.Count, Path.GetFileName(outDir.TrimEnd('\\'))), "Info");

            string tmp = Path.Combine(Path.GetTempPath(), "secondlap-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                Directory.CreateDirectory(outDir);
                Directory.CreateDirectory(tmp);
                Directory.CreateDirectory(cliOutputDir);
                SetKeepMedalTimes(keepTimes);
                if (makePlayable) GbxPatch.Init(Path.Combine(toolDir, "liblzo2.dll"));
                int chunkSize = Math.Max(1, vm.Batch);
                int delay = Math.Max(0, vm.Delay);

                for (int start = 0; start < todo.Count && !cancelRequested; start += chunkSize)
                {
                    int end = Math.Min(start + chunkSize, todo.Count);
                    List<string> files = new List<string>();
                    List<MapItem> okItems = new List<MapItem>();

                    // 1) von TMX laden
                    for (int i = start; i < end && !cancelRequested; i++)
                    {
                        MapItem m = todo[i];
                        string baseName = SafeName(m.Name);
                        string file = Path.Combine(tmp, baseName + ".Challenge.Gbx");
                        if (File.Exists(file)) file = Path.Combine(tmp, baseName + "_" + m.Id + ".Challenge.Gbx");
                        m.Set(Phase.Loading, "stLoading", Chip.Info, 30);
                        try
                        {
                            string url = "https://" + m.Site + "/trackgbx/" + m.Id;
                            string target = file;
                            await Task.Run(delegate() { HttpDownload(url, target, 60000); });
                            byte[] head = new byte[3];
                            using (FileStream fs = File.OpenRead(file)) fs.Read(head, 0, 3);
                            if (head[0] != (byte)'G' || head[1] != (byte)'B' || head[2] != (byte)'X') throw new Exception(L.S("notGbx"));
                            files.Add(file);
                            okItems.Add(m);
                            vm.Loaded++;
                            m.Set(Phase.Waiting, "stWaiting", Chip.Neutral, 45);
                            UiLog(string.Format(L.S("logLoaded"), m.Name, m.Site));
                        }
                        catch (Exception ex)
                        {
                            vm.Errors++;
                            vm.DoneCount++;
                            m.Message = ex.Message;
                            m.Set(Phase.Error, "stError", Chip.Bad, 100);
                            UiLog(string.Format(L.S("logError"), m.Name, ex.Message));
                            Log("Download " + m.Id + " (" + m.Name + "): " + ex.Message);
                            try { if (File.Exists(file)) File.Delete(file); } catch { }
                            UpdateRing();
                        }
                        if (delay > 0) await Task.Delay(delay);
                    }
                    if (files.Count == 0 || cancelRequested) continue;

                    // 2) Converter
                    foreach (MapItem m in okItems) m.Set(Phase.Converting, "stConverting", Chip.Info, 85);
                    UiLog(string.Format(L.S("logConv"), files.Count));
                    DateTime stamp = DateTime.Now.AddSeconds(-2);
                    StringBuilder args = new StringBuilder();
                    foreach (string f in files) args.Append('"').Append(f).Append("\" ");
                    args.Append("--no-pause --skip-intro --disable-update-check");
                    ProcessStartInfo psi = new ProcessStartInfo(exePath, args.ToString());
                    psi.WorkingDirectory = toolDir;
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    currentConverter = Process.Start(psi);
                    Process proc = currentConverter;
                    await Task.Run(delegate() { proc.WaitForExit(); });
                    currentConverter = null;

                    // 3) Ergebnisse verschieben und umstellen
                    List<string> produced = new List<string>();
                    foreach (string f in Directory.GetFiles(cliOutputDir, "*", SearchOption.AllDirectories))
                        if (File.GetLastWriteTime(f) >= stamp) produced.Add(f);

                    // Ausgaben den Maps zuordnen: erst ueber den Namen, Rest in Reihenfolge
                    produced.Sort(delegate(string a, string b2) { return File.GetLastWriteTime(a).CompareTo(File.GetLastWriteTime(b2)); });
                    Dictionary<MapItem, string> assign = new Dictionary<MapItem, string>();
                    foreach (MapItem m in okItems)
                    {
                        string expectStem = SafeName(m.Name);
                        foreach (string f in produced)
                        {
                            if (assign.ContainsValue(f)) continue;
                            if (Path.GetFileName(f).StartsWith(expectStem + ".", StringComparison.OrdinalIgnoreCase)) { assign[m] = f; break; }
                        }
                    }
                    List<string> rest = new List<string>();
                    foreach (string f in produced) if (!assign.ContainsValue(f) && f.EndsWith(".Map.Gbx", StringComparison.OrdinalIgnoreCase)) rest.Add(f);
                    foreach (MapItem m in okItems)
                    {
                        if (assign.ContainsKey(m) || rest.Count == 0) continue;
                        assign[m] = rest[0];
                        rest.RemoveAt(0);
                    }

                    foreach (MapItem m in okItems)
                    {
                        string match = assign.ContainsKey(m) ? assign[m] : null;
                        if (match == null)
                        {
                            m.Message = L.S("stNoOutput");
                            m.Set(Phase.Error, "stError", Chip.Bad, 100);
                            vm.Errors++;
                            vm.DoneCount++;
                            UiLog(string.Format(L.S("logError"), m.Name, L.S("stNoOutput")));
                            UpdateRing();
                            continue;
                        }
                        produced.Remove(match);
                        string dest = Path.Combine(outDir, Path.GetFileName(match));
                        try
                        {
                            if (File.Exists(dest)) File.Delete(dest);
                            File.Move(match, dest);
                            bool patched = false;
                            if (makePlayable && dest.EndsWith(".Gbx", StringComparison.OrdinalIgnoreCase))
                            {
                                m.Set(Phase.Patching, "stPatching", Chip.Info, 95);
                                string target = dest;
                                string res = await Task.Run(delegate() { return GbxPatch.MakePlayable(target); });
                                Log("Playable " + Path.GetFileName(dest) + ": " + res);
                                patched = true;
                            }
                            vm.Converted++;
                            vm.DoneCount++;
                            m.Set(Phase.Done, patched ? "stDonePlay" : "stDone", Chip.Good, 100);
                            UiLog(string.Format(L.S(patched ? "logPlay" : "logDone"), m.Name));
                        }
                        catch (Exception ex)
                        {
                            m.Message = ex.Message;
                            m.Set(Phase.Error, "stError", Chip.Bad, 100);
                            vm.Errors++;
                            vm.DoneCount++;
                            UiLog(string.Format(L.S("logError"), m.Name, ex.Message));
                            Log("Convert " + m.Name + ": " + ex);
                        }
                        UpdateRing();
                    }
                    // uebrige Ausgaben (z. B. mehrere Dateien pro Map) trotzdem ablegen
                    foreach (string f in produced)
                    {
                        try
                        {
                            string dest = Path.Combine(outDir, Path.GetFileName(f));
                            if (File.Exists(dest)) File.Delete(dest);
                            File.Move(f, dest);
                        }
                        catch { }
                    }
                    foreach (string f in files) { try { File.Delete(f); } catch { } }
                }

                if (cancelRequested)
                {
                    foreach (MapItem m in todo)
                        if (m.Phase != Phase.Done && m.Phase != Phase.Error) { m.Message = L.S("cancelled"); m.Set(Phase.Error, "stError", Chip.Bad, 0); }
                    SetStatus(L.S("cancelled"), "Warn");
                }
                else
                {
                    SetStatus(string.Format(L.S("doneSummary"), vm.Converted, vm.Errors), vm.Errors > 0 ? "Warn" : null);
                }
            }
            catch (Exception ex)
            {
                SetStatus(L.S("convFailed") + " " + ex.Message, "Danger");
                Log("Convert: " + ex);
                Err(L.S("convFailed") + "\n" + ex.Message);
            }
            finally
            {
                try { Directory.Delete(tmp, true); } catch { }
                vm.Busy = false;
                vm.Finished = true;
                vm.ItemsOk = ItemsInstalled();
                vm.RefreshAll();
            }
        }

        // ---------------------------------------------------------- Converter-Update
        static void CopyDir(string src, string dst, List<string> skipped)
        {
            Directory.CreateDirectory(dst);
            foreach (string f in Directory.GetFiles(src))
            {
                string target = Path.Combine(dst, Path.GetFileName(f));
                try { File.Copy(f, target, true); }
                catch (Exception) { if (skipped != null) skipped.Add(Path.GetFileName(f)); }
            }
            foreach (string d in Directory.GetDirectories(src))
                CopyDir(d, Path.Combine(dst, Path.GetFileName(d)), skipped);
        }

        async void DoUpdate()
        {
            if (vm.Busy) return;
            Button b = Btn("btnUpdate");
            b.IsEnabled = false;
            try
            {
                SetStatus(L.S("updChecking"), "Info");
                List<string> repos = new List<string>();
                if (repo.Length > 0) repos.Add(repo);
                foreach (string r in RepoCandidates) if (!repos.Contains(r)) repos.Add(r);

                string[] found = await Task.Run(delegate()
                {
                    foreach (string r in repos)
                    {
                        string json;
                        try { json = HttpGet("https://api.github.com/repos/" + r + "/releases?per_page=10"); }
                        catch { continue; }
                        foreach (object rel in Arr(NewJson().DeserializeObject(json)))
                            foreach (object a in Arr(J(rel, "assets")))
                            {
                                string an = Str(J(a, "name"));
                                if (an.StartsWith(AssetPrefix, StringComparison.OrdinalIgnoreCase) && an.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                                    return new string[] { r, Str(J(rel, "tag_name")), an, Str(J(a, "browser_download_url")), Num(J(a, "size")).ToString() };
                            }
                    }
                    return null;
                });
                if (found == null)
                {
                    SetStatus(L.S("updFailed"), "Danger");
                    Err(string.Format(L.S("updNone"), string.Join(", ", repos.ToArray())));
                    return;
                }
                repo = found[0];
                SaveSettings();
                string local = GetLocalVersion();
                string remote = found[1].TrimStart('v');
                if (local == remote)
                {
                    SetStatus(string.Format(L.S("updCurrent"), local), null);
                    MessageBox.Show(Shell, string.Format(L.S("updCurrent"), local), "Second Lap", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                string sizeMb = (long.Parse(found[4]) / 1048576.0).ToString("0.0");
                string ask = string.Format(L.S("updAsk"), local, remote, found[0], found[2], sizeMb, found[3]);
                if (MessageBox.Show(Shell, ask, L.S("updTitle"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                {
                    SetStatus("", null);
                    return;
                }
                SetStatus(string.Format(L.S("updDownloading"), found[2]), "Info");
                string tmp = Path.Combine(Path.GetTempPath(), "nc-update-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                string dir = toolDir;
                List<string> skipped = new List<string>();
                try
                {
                    await Task.Run(delegate()
                    {
                        Directory.CreateDirectory(tmp);
                        string zip = Path.Combine(tmp, found[2]);
                        HttpDownload(found[3], zip, 600000);
                        string ex = Path.Combine(tmp, "x");
                        ZipFile.ExtractToDirectory(zip, ex);
                        string[] exes = Directory.GetFiles(ex, "NationsConverterCLI.exe", SearchOption.AllDirectories);
                        if (exes.Length == 0) throw new Exception(L.S("updNoExe"));
                        CopyDir(Path.GetDirectoryName(exes[0]), dir, skipped);
                    });
                }
                finally
                {
                    try { Directory.Delete(tmp, true); } catch { }
                }
                foreach (string s in skipped) Log("Update: could not replace " + s);
                vm.ConverterVer = GetLocalVersion();
                SetStatus(string.Format(L.S("updDone"), vm.ConverterVer).Split('\n')[0], null);
                MessageBox.Show(Shell, string.Format(L.S("updDone"), vm.ConverterVer), "Second Lap", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                SetStatus(L.S("updFailed") + " " + ex.Message, "Danger");
                Log("Update: " + ex);
                Err(L.S("updFailed") + "\n" + ex.Message);
            }
            finally
            {
                b.IsEnabled = true;
                vm.RefreshAll();
            }
        }

        // ---------------------------------------------------------- NC2-Items
        async void DoInstallItems()
        {
            if (vm.Busy) return;
            string src = Path.Combine(toolDir, "UserData");
            if (!Directory.Exists(src)) { Err(L.S("itemsNoSrc")); return; }
            string tm = GetTmUserDir();
            if (tm == null)
            {
                using (System.Windows.Forms.FolderBrowserDialog dlg = new System.Windows.Forms.FolderBrowserDialog())
                {
                    dlg.Description = L.S("itemsPick");
                    if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                    tm = dlg.SelectedPath;
                }
            }
            if (MessageBox.Show(Shell, string.Format(L.S("itemsAsk"), tm), L.S("nc2"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            Button b = Btn("btnItems");
            b.IsEnabled = false;
            try
            {
                string target = tm;
                await Task.Run(delegate() { CopyDir(src, target, null); });
                vm.ItemsOk = ItemsInstalled();
                SetStatus(string.Format(L.S("itemsDone"), tm), null);
            }
            catch (Exception ex)
            {
                Err(L.S("itemsFailed") + "\n" + ex.Message);
            }
            finally
            {
                b.IsEnabled = true;
                vm.RefreshAll();
            }
        }
    }
}
