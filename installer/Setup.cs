// Second Life Setup 1.2 - eigenstaendiger Installer im neuen Design (WPF).
// Enthaelt alle Programmdateien als eingebettete payload.zip, die Oberflaeche als setup.xaml.
// Installiert ins Benutzerprofil, keine Admin-Rechte noetig.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

[assembly: AssemblyTitle("Second Life Setup")]
[assembly: AssemblyDescription("Installer for Second Life (Second Lap + Second Skin)")]
[assembly: AssemblyProduct("Second Life")]
[assembly: AssemblyCompany("FinoE5")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

namespace NcTmxSetup
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application app = new Application();
            app.Run(new SetupWindow());
        }
    }

    static class L
    {
        public static int Lang = 1;

        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            { "title", new[] { "Second Life Setup", "Second Life Setup", "Installation de Second Life" } },
            { "step1", new[] { "Ordner & Optionen", "Folder & options", "Dossier & options" } },
            { "step2", new[] { "Openplanet-Plugin", "Openplanet plugin", "Plugin Openplanet" } },
            { "step3", new[] { "Fertig", "Done", "Terminé" } },
            { "dark", new[] { "Dunkel", "Dark", "Sombre" } },
            { "p1Title", new[] { "Wohin soll Second Life?", "Where should Second Life go?", "Où installer Second Life ?" } },
            { "intro", new[] { "Second Lap (TMX-Maps suchen und mit dem Nations Converter 2 konvertieren) und Second Skin (Skins zwischen TMNF, TM2 und TM2020) in einem Programm. Keine Admin-Rechte nötig.", "Second Lap (search TMX maps and convert them with Nations Converter 2) and Second Skin (skins between TMNF, TM2 and TM2020) in one program. No admin rights needed.", "Second Lap (rechercher des maps TMX et les convertir avec Nations Converter 2) et Second Skin (skins entre TMNF, TM2 et TM2020) dans un seul programme. Aucun droit administrateur requis." } },
            { "folder", new[] { "Installationsordner", "Install folder", "Dossier d'installation" } },
            { "browse", new[] { "Durchsuchen", "Browse", "Parcourir" } },
            { "pickFolder", new[] { "Ordner für Second Life wählen", "Choose a folder for Second Life", "Choisir un dossier pour Second Life" } },
            { "existing", new[] { "Second Life ist hier schon installiert ({0}) und wird aktualisiert. Deine Einstellungen bleiben erhalten.", "Second Life is already installed here ({0}) and will be updated. Your settings are kept.", "Second Life est déjà installé ici ({0}) et sera mis à jour. Vos réglages sont conservés." } },
            { "optDesktop", new[] { "Verknüpfung auf dem Desktop", "Desktop shortcut", "Raccourci sur le bureau" } },
            { "optStart", new[] { "Eintrag im Startmenü", "Start menu entry", "Entrée dans le menu Démarrer" } },
            { "optItems", new[] { "NC2-Blöcke und -Items in den Trackmania-Ordner kopieren", "Copy NC2 blocks and items into the Trackmania folder", "Copier les blocs et items NC2 dans le dossier Trackmania" } },
            { "optLaunch", new[] { "Second Life nach der Installation starten", "Launch Second Life after installation", "Lancer Second Life après l'installation" } },
            { "p2Title", new[] { "Plugin dazu installieren?", "Install the plugin too?", "Installer aussi le plugin ?" } },
            { "plDesc", new[] { "„Batch Map Upload“ lädt alle Maps aus einem Ordner auf einmal zu den Nadeo-Servern hoch und zeigt, welche noch validiert oder gespeichert werden müssen.", "\"Batch Map Upload\" uploads all maps from a folder to the Nadeo servers at once and shows which still need to be validated or saved.", "« Batch Map Upload » envoie toutes les maps d'un dossier vers les serveurs Nadeo et indique celles qui doivent encore être validées ou enregistrées." } },
            { "requirements", new[] { "Voraussetzungen", "Requirements", "Prérequis" } },
            { "opFound", new[] { "Openplanet gefunden", "Openplanet found", "Openplanet trouvé" } },
            { "opMissing", new[] { "Openplanet nicht gefunden – erst Openplanet installieren, dann das Setup erneut starten", "Openplanet not found – install Openplanet first, then run the setup again", "Openplanet introuvable – installez d'abord Openplanet, puis relancez l'installation" } },
            { "reqDev", new[] { "Signature Mode „Developer“ selbst aktivieren (F3 › Developer)", "Turn on Signature Mode \"Developer\" yourself (F3 › Developer)", "Activez vous-même le Signature Mode « Developer » (F3 › Developer)" } },
            { "reqClub", new[] { "Zum Hochladen ist Club-Zugang nötig", "Uploading requires Club access", "L'envoi nécessite l'accès Club" } },
            { "plOld", new[] { "Eine ältere Version (BulkMapUploader) liegt noch im Plugins-Ordner. Bitte löschen, sonst lädt Openplanet beide.", "An older version (BulkMapUploader) is still in the Plugins folder. Please delete it, otherwise Openplanet loads both.", "Une ancienne version (BulkMapUploader) est encore dans le dossier Plugins. Supprimez-la, sinon Openplanet charge les deux." } },
            { "next", new[] { "Weiter", "Next", "Suivant" } },
            { "back", new[] { "Zurück", "Back", "Retour" } },
            { "cancel", new[] { "Abbrechen", "Cancel", "Annuler" } },
            { "install", new[] { "Installieren", "Install", "Installer" } },
            { "installPlugin", new[] { "Mit Plugin installieren", "Install with plugin", "Installer avec le plugin" } },
            { "update", new[] { "Aktualisieren", "Update", "Mettre à jour" } },
            { "close", new[] { "Schließen", "Close", "Fermer" } },
            { "readme", new[] { "Anleitung öffnen", "Open guide", "Ouvrir le guide" } },
            { "installing", new[] { "Wird installiert …", "Installing …", "Installation …" } },
            { "stExtract", new[] { "Entpacke Dateien … {0} / {1}", "Extracting files … {0} / {1}", "Extraction des fichiers … {0} / {1}" } },
            { "stShortcuts", new[] { "Lege Verknüpfungen an …", "Creating shortcuts …", "Création des raccourcis …" } },
            { "stRegister", new[] { "Trage Second Life unter „Apps“ ein …", "Registering Second Life under \"Apps\" …", "Enregistrement dans « Applications » …" } },
            { "stItems", new[] { "Kopiere NC2-Blöcke und -Items …", "Copying NC2 blocks and items …", "Copie des blocs et items NC2 …" } },
            { "stPlugin", new[] { "Installiere Openplanet-Plugin …", "Installing Openplanet plugin …", "Installation du plugin Openplanet …" } },
            { "doneTitle", new[] { "Second Life ist installiert", "Second Life is installed", "Second Life est installé" } },
            { "doneText", new[] { "Installiert in {0}. Deinstallieren geht über Windows-Einstellungen › Apps.", "Installed in {0}. Uninstall via Windows Settings › Apps.", "Installé dans {0}. Désinstallation via Paramètres Windows › Applications." } },
            { "noTm", new[] { "Kein Trackmania-Ordner gefunden – NC2-Items übersprungen. Du kannst sie später in Second Life › Second Lap kopieren.", "No Trackmania folder found – NC2 items skipped. You can copy them later in Second Lap.", "Aucun dossier Trackmania trouvé – items NC2 ignorés. Vous pourrez les copier plus tard dans Second Lap." } },
            { "plDone", new[] { "Plugin installiert. Im Spiel: F3 › Developer › Signature Mode „Developer“, dann das Spiel neu starten.", "Plugin installed. In game: F3 › Developer › Signature Mode \"Developer\", then restart the game.", "Plugin installé. En jeu : F3 › Developer › Signature Mode « Developer », puis redémarrez le jeu." } },
            { "failedTitle", new[] { "Installation fehlgeschlagen", "Installation failed", "Échec de l'installation" } },
            { "noPayload", new[] { "Diese Setup-Datei enthält keine Programmdateien. Bitte mit „Installer bauen.bat“ neu erstellen.", "This setup file contains no program files. Please rebuild it with \"Installer bauen.bat\".", "Ce fichier ne contient aucun fichier du programme. Recréez-le avec « Installer bauen.bat »." } },
            { "notWritable", new[] { "In diesen Ordner kann nicht geschrieben werden. Bitte einen Ordner in deinem Benutzerprofil wählen.", "This folder is not writable. Please choose a folder inside your user profile.", "Impossible d'écrire dans ce dossier. Choisissez un dossier dans votre profil." } },
            { "running", new[] { "Second Life (oder Second Lap / Second Skin) läuft noch. Bitte schließen und erneut versuchen.", "Second Life (or Second Lap / Second Skin) is still running. Please close it and try again.", "Second Life (ou Second Lap / Second Skin) est encore ouvert. Fermez-le et réessayez." } },
            { "shortcutDesc", new[] { "Second Lap und Second Skin", "Second Lap and Second Skin", "Second Lap et Second Skin" } },
            { "replaced", new[] { "Die bisherige Second-Lap-Installation wurde durch Second Life ersetzt; Einstellungen und Namens-Cache sind übernommen.", "The previous Second Lap installation was replaced by Second Life; settings and name cache were kept.", "L'ancienne installation de Second Lap a été remplacée par Second Life ; réglages et cache conservés." } },
            { "unConfirm", new[] { "Second Life wird entfernt (Programmordner, Verknüpfungen, Eintrag unter Apps).\nKonvertierte Maps und das Openplanet-Plugin bleiben erhalten.\n\nFortfahren?", "Second Life will be removed (program folder, shortcuts, Apps entry).\nConverted maps and the Openplanet plugin are kept.\n\nContinue?", "Second Life va être supprimé (dossier, raccourcis, entrée Applications).\nLes maps converties et le plugin Openplanet sont conservés.\n\nContinuer ?" } },
            { "unDone", new[] { "Second Life wurde entfernt.", "Second Life has been removed.", "Second Life a été supprimé." } },
        };

        public static string S(string key)
        {
            string[] v;
            if (!T.TryGetValue(key, out v)) return key;
            return v[Math.Max(0, Math.Min(Lang, v.Length - 1))];
        }
    }

    static class Theme
    {
        public static bool Dark = true;
        static readonly string[][] Keys = new string[][]
        {
            new[] { "Bg",         "#15171C", "#F5F6F8" },
            new[] { "TopBar",     "#181B21", "#FFFFFF" },
            new[] { "Field",      "#1C1F26", "#FFFFFF" },
            new[] { "Card",       "#1C1F27", "#FFFFFF" },
            new[] { "Line",       "#262A34", "#E3E6EB" },
            new[] { "LineStrong", "#343B49", "#CDD2DA" },
            new[] { "Txt",        "#ECEEF3", "#15171C" },
            new[] { "TxtSoft",    "#C9CFDA", "#3A404D" },
            new[] { "Muted",      "#9AA3B2", "#5A6372" },
            new[] { "Faint",      "#8C95A5", "#6B7482" },
            new[] { "Accent",     "#5EE0A0", "#168A56" },
            new[] { "AccentFg",   "#0B2A1C", "#FFFFFF" },
            new[] { "AccentBg",   "#2E5EE0A0", "#22168A56" },
            new[] { "TrackOff",   "#3A404D", "#C9CED6" },
            new[] { "TrackBar",   "#262B35", "#E3E6EB" },
            new[] { "Raised",     "#2A303C", "#FFFFFF" },
            new[] { "Seg",        "#0F1115", "#E9ECF0" },
            new[] { "Info",       "#7CC4FF", "#2F7FD0" },
            new[] { "InfoBg",     "#297CC4FF", "#1F2F7FD0" },
            new[] { "Warn",       "#F5B65A", "#B7791F" },
            new[] { "WarnBg",     "#29F5B65A", "#22B7791F" },
            new[] { "Danger",     "#FF7A7A", "#D64545" },
            new[] { "DangerBg",   "#29FF7A7A", "#22D64545" },
            new[] { "CheckOff",   "#4A5160", "#AEB5C0" },
        };

        public static Brush B(string key)
        {
            foreach (string[] k in Keys) if (k[0] == key) return Make(Dark ? k[1] : k[2]);
            return Brushes.Magenta;
        }

        static Brush Make(string hex)
        {
            SolidColorBrush b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        public static void Apply(bool dark)
        {
            Dark = dark;
            foreach (string[] k in Keys) Application.Current.Resources[k[0]] = Make(dark ? k[1] : k[2]);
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

    class Texts : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        public string this[string key] { get { return L.S(key); } }
        public string VersionText { get { return "Version 1.2.0"; } }
        public void Refresh()
        {
            PropertyChangedEventHandler h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(""));
        }
    }

    class SetupWindow : Window
    {
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        const string AppName = "Second Life";
        const string AppVersion = "1.0.1";
        const string Publisher = "FinoE5";
        const string UninstKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SecondLife";
        const string LapKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SecondLap";

        readonly Texts texts = new Texts();
        readonly string opDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "OpenplanetNext");
        Grid root;
        int page = 1;
        bool busy, finished, failed;
        string installedDir = "";

        public SetupWindow()
        {
            string two = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            L.Lang = two == "de" ? 0 : (two == "fr" ? 2 : 1);
            Theme.Apply(Theme.WindowsUsesDark());

            Title = L.S("title");
            Width = 780;
            Height = 560;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            SetResourceReference(BackgroundProperty, "Bg");
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("setup.xaml"))
            {
                root = (Grid)XamlReader.Load(s);
            }
            Content = root;
            root.DataContext = texts;

            BitmapImage logo = LoadLogo();
            if (logo != null) { Img("logo").Source = logo; Icon = logo; }

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                RadioButton rb = (RadioButton)root.FindName("lang" + i);
                if (i == L.Lang) rb.IsChecked = true;
                rb.Checked += delegate { L.Lang = idx; Title = L.S("title"); UpdateTexts(); };
            }
            CheckBox chkDark = Chk("chkDark");
            chkDark.IsChecked = Theme.Dark;
            chkDark.Checked += delegate { Theme.Apply(true); SetTitleBar(); UpdateTexts(); };
            chkDark.Unchecked += delegate { Theme.Apply(false); SetTitleBar(); UpdateTexts(); };

            Txt("txtFolder").Text = DefaultFolder();
            Txt("txtFolder").TextChanged += delegate { UpdateTexts(); };
            Btn("btnBrowse").Click += delegate { Browse(); };
            Btn("btnNext").Click += delegate { Next(); };
            Btn("btnBack").Click += delegate { Back(); };
            Btn("btnCancel").Click += delegate { Close(); };

            CheckBox chkPlugin = Chk("chkPlugin");
            chkPlugin.IsChecked = Directory.Exists(opDir);
            chkPlugin.IsEnabled = Directory.Exists(opDir);
            chkPlugin.Checked += delegate { UpdateTexts(); };
            chkPlugin.Unchecked += delegate { UpdateTexts(); };

            SourceInitialized += delegate { SetTitleBar(); };
            Closing += delegate(object s, CancelEventArgs e) { if (busy) e.Cancel = true; };

            ShowPage(1, false);
        }

        Button Btn(string n) { return (Button)root.FindName(n); }
        CheckBox Chk(string n) { return (CheckBox)root.FindName(n); }
        TextBox Txt(string n) { return (TextBox)root.FindName(n); }
        TextBlock Tb(string n) { return (TextBlock)root.FindName(n); }
        Image Img(string n) { return (Image)root.FindName(n); }
        FrameworkElement El(string n) { return (FrameworkElement)root.FindName(n); }

        BitmapImage LoadLogo()
        {
            try
            {
                Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png");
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
                IntPtr h = new WindowInteropHelper(this).Handle;
                if (h == IntPtr.Zero) return;
                int v = Theme.Dark ? 1 : 0;
                if (DwmSetWindowAttribute(h, 20, ref v, 4) != 0) DwmSetWindowAttribute(h, 19, ref v, 4);
            }
            catch { }
        }

        static string DefaultFolder()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(UninstKey))
                {
                    string loc = k == null ? null : k.GetValue("InstallLocation") as string;
                    if (!string.IsNullOrEmpty(loc) && Directory.Exists(loc)) return loc;
                }
            }
            catch { }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs\\Second Life");
        }

        string Dest() { return Txt("txtFolder").Text.Trim().TrimEnd('\\'); }

        string ExistingVersion()
        {
            try
            {
                string exe = Path.Combine(Dest(), "SecondLife.exe");
                if (File.Exists(exe)) return FileVersionInfo.GetVersionInfo(exe).FileVersion ?? "?";
            }
            catch { }
            return null;
        }

        string OldPluginNote()
        {
            string plugins = Path.Combine(opDir, "Plugins");
            if (File.Exists(Path.Combine(plugins, "BulkMapUploader.op")) || Directory.Exists(Path.Combine(plugins, "BulkMapUploader")))
                return L.S("plOld");
            return "";
        }

        void UpdateTexts()
        {
            texts.Refresh();
            string v = ExistingVersion();
            Tb("lblExisting").Text = v != null ? string.Format(L.S("existing"), v) : "";
            Tb("lblExisting").Visibility = v != null ? Visibility.Visible : Visibility.Collapsed;

            bool op = Directory.Exists(opDir);
            Tb("lblOp").Text = op ? L.S("opFound") : L.S("opMissing");
            ((Border)root.FindName("opBadge")).Background = Theme.B(op ? "AccentBg" : "DangerBg");
            Tb("opBadgeText").Text = op ? "✓" : "✗";
            Tb("opBadgeText").Foreground = Theme.B(op ? "Accent" : "Danger");
            string old = OldPluginNote();
            Tb("lblOld").Text = old;
            Tb("lblOld").Visibility = old.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

            bool plugin = Chk("chkPlugin").IsChecked == true && op;
            ((Border)root.FindName("pluginCard")).BorderBrush = Theme.B(plugin ? "Accent" : "Line");

            Button next = Btn("btnNext");
            if (finished) next.Content = L.S("close");
            else if (page == 1) next.Content = L.S("next") + "  →";
            else if (page == 2) next.Content = v != null ? L.S("update") : (plugin ? L.S("installPlugin") : L.S("install"));
            Button back = Btn("btnBack");
            back.Content = finished && !failed ? L.S("readme") : "← " + L.S("back");
            back.Visibility = (page == 2 && !busy) || (finished && !failed) ? Visibility.Visible : Visibility.Hidden;
            Btn("btnCancel").Visibility = finished || busy ? Visibility.Collapsed : Visibility.Visible;
            next.Visibility = busy ? Visibility.Hidden : Visibility.Visible;

            for (int i = 1; i <= 3; i++)
            {
                bool current = i == page;
                bool done = i < page || (finished && !failed);
                ((System.Windows.Shapes.Ellipse)root.FindName("stepRing" + i)).Visibility = done ? Visibility.Collapsed : Visibility.Visible;
                ((System.Windows.Shapes.Ellipse)root.FindName("stepFill" + i)).Visibility = current && !done ? Visibility.Visible : Visibility.Collapsed;
                ((System.Windows.Shapes.Ellipse)root.FindName("stepFill" + i)).Fill = Theme.B("Accent");
                Tb("stepNum" + i).Visibility = done ? Visibility.Collapsed : Visibility.Visible;
                Tb("stepNum" + i).Foreground = Theme.B(current ? "AccentFg" : "Muted");
                El("stepTick" + i).Visibility = done ? Visibility.Visible : Visibility.Collapsed;
                Tb("stepText" + i).Foreground = Theme.B(current ? "Txt" : "Muted");
                Tb("stepText" + i).FontWeight = current ? FontWeights.SemiBold : FontWeights.Normal;
            }
        }

        void ShowPage(int p, bool animate)
        {
            page = p;
            for (int i = 1; i <= 3; i++) El("page" + i).Visibility = i == p ? Visibility.Visible : Visibility.Collapsed;
            if (animate)
            {
                FrameworkElement el = El("page" + p);
                TranslateTransform t = new TranslateTransform();
                el.RenderTransform = t;
                CubicEase e = new CubicEase(); e.EasingMode = EasingMode.EaseOut;
                DoubleAnimation x = new DoubleAnimation(16, 0, new Duration(TimeSpan.FromMilliseconds(350))); x.EasingFunction = e;
                t.BeginAnimation(TranslateTransform.XProperty, x);
                el.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(300))));
            }
            UpdateTexts();
        }

        void Browse()
        {
            using (System.Windows.Forms.FolderBrowserDialog dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                dlg.Description = L.S("pickFolder");
                try
                {
                    string parent = Path.GetDirectoryName(Dest());
                    if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent)) dlg.SelectedPath = parent;
                }
                catch { }
                if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                string sel = dlg.SelectedPath;
                if (!string.Equals(Path.GetFileName(sel.TrimEnd('\\')), "Second Life", StringComparison.OrdinalIgnoreCase)) sel = Path.Combine(sel, "Second Life");
                Txt("txtFolder").Text = sel;
            }
        }

        void Back()
        {
            if (finished && !failed)
            {
                string readme = Path.Combine(installedDir, L.Lang == 0 ? "LIESMICH.txt" : "README.txt");
                if (!File.Exists(readme)) readme = Path.Combine(installedDir, "LIESMICH.txt");
                try { if (File.Exists(readme)) Process.Start(readme); } catch { }
                return;
            }
            if (page == 2 && !busy) ShowPage(1, true);
        }

        void Next()
        {
            if (busy) return;
            if (finished) { Close(); return; }
            if (page == 1)
            {
                string dest = Dest();
                if (dest.Length == 0 || !IsWritable(dest)) { Warn(L.S("notWritable")); return; }
                ShowPage(2, true);
                return;
            }
            if (page == 2) DoInstall();
        }

        void Warn(string msg) { MessageBox.Show(this, msg, L.S("title"), MessageBoxButton.OK, MessageBoxImage.Warning); }

        static bool IsWritable(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                string probe = Path.Combine(dir, ".nc-tmx-probe-" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probe, "x");
                File.Delete(probe);
                return true;
            }
            catch { return false; }
        }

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

        static void CopyDir(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (string f in Directory.GetFiles(src)) File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
            foreach (string d in Directory.GetDirectories(src)) CopyDir(d, Path.Combine(dst, Path.GetFileName(d)));
        }

        static void CreateShortcut(string lnkPath, string target, string workDir, string desc)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            try
            {
                object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                Type lt = lnk.GetType();
                lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { target });
                lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { workDir });
                lt.InvokeMember("Description", BindingFlags.SetProperty, null, lnk, new object[] { desc });
                lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, lnk, new object[] { target + ",0" });
                lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
                Marshal.FinalReleaseComObject(lnk);
            }
            finally { Marshal.FinalReleaseComObject(shell); }
        }

        static string PsQuote(string s) { return "'" + s.Replace("'", "''") + "'"; }

        void Progress(string text, double percent)
        {
            Tb("lblDoneText").Text = text;
            ProgressBar bar = (ProgressBar)root.FindName("bar");
            bar.BeginAnimation(ProgressBar.ValueProperty, new DoubleAnimation(percent, new Duration(TimeSpan.FromMilliseconds(250))));
        }

        async void DoInstall()
        {
            string dest = Dest();
            if (Process.GetProcessesByName("SecondLife").Length > 0 || Process.GetProcessesByName("SecondLap").Length > 0 || Process.GetProcessesByName("SecondSkin").Length > 0 || Process.GetProcessesByName("NC-TMX").Length > 0) { Warn(L.S("running")); return; }
            if (Assembly.GetExecutingAssembly().GetManifestResourceInfo("payload.zip") == null) { Warn(L.S("noPayload")); return; }

            bool desktop = Chk("chkDesktop").IsChecked == true;
            bool start = Chk("chkStart").IsChecked == true;
            bool items = Chk("chkItems").IsChecked == true;
            bool launch = Chk("chkLaunch").IsChecked == true;
            bool plugin = Chk("chkPlugin").IsChecked == true && Directory.Exists(opDir);
            bool darkNow = Theme.Dark;
            int lang = L.Lang;

            busy = true;
            ShowPage(3, true);
            Tb("lblDoneTitle").Text = L.S("installing");
            El("spinner").Visibility = Visibility.Visible;
            RotateTransform rot = (RotateTransform)root.FindName("spinRot");
            DoubleAnimation spin = new DoubleAnimation(0, 360, new Duration(TimeSpan.FromMilliseconds(900)));
            spin.RepeatBehavior = RepeatBehavior.Forever;
            rot.BeginAnimation(RotateTransform.AngleProperty, spin);
            ((ProgressBar)root.FindName("bar")).Visibility = Visibility.Visible;

            List<string> notes = new List<string>();
            try
            {
                string exePath = Path.Combine(dest, "SecondLife.exe");
                bool keepSettings = File.Exists(Path.Combine(dest, "secondlap.settings.json"));

                // 1) Dateien entpacken
                await Task.Run(delegate()
                {
                    using (Stream payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
                    using (ZipArchive zip = new ZipArchive(payload, ZipArchiveMode.Read))
                    {
                        int total = zip.Entries.Count, n = 0;
                        string full = Path.GetFullPath(dest) + "\\";
                        foreach (ZipArchiveEntry entry in zip.Entries)
                        {
                            n++;
                            string rel = entry.FullName.Replace('/', '\\');
                            string target = Path.GetFullPath(Path.Combine(dest, rel));
                            if (!target.StartsWith(full, StringComparison.OrdinalIgnoreCase)) continue;
                            if (rel.EndsWith("\\")) { Directory.CreateDirectory(target); continue; }
                            if (keepSettings && string.Equals(rel, "secondlap.settings.json", StringComparison.OrdinalIgnoreCase)) continue;
                            Directory.CreateDirectory(Path.GetDirectoryName(target));
                            entry.ExtractToFile(target, true);
                            if (n % 10 == 0 || n == total)
                            {
                                int nn = n;
                                Dispatcher.BeginInvoke(new Action(delegate { Progress(string.Format(L.S("stExtract"), nn, total), 5 + 65.0 * nn / Math.Max(1, total)); }));
                            }
                        }
                    }
                });

                // Alte NC-TMX-Installation abloesen (Einstellungen uebernehmen, Verknuepfungen und Eintrag entfernen)
                MigrateOld(dest);
                if (MigrateSecondLap(dest)) notes.Add(L.S("replaced"));

                // 2) Verknuepfungen
                Progress(L.S("stShortcuts"), 74);
                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Second Life.lnk");
                string startLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Second Life.lnk");
                if (desktop) CreateShortcut(desktopLnk, exePath, dest, L.S("shortcutDesc"));
                else if (File.Exists(desktopLnk)) File.Delete(desktopLnk);
                if (start) CreateShortcut(startLnk, exePath, dest, L.S("shortcutDesc"));
                else if (File.Exists(startLnk)) File.Delete(startLnk);

                // 3) Deinstallation + Eintrag unter "Apps"
                Progress(L.S("stRegister"), 82);
                StringBuilder ps = new StringBuilder();
                ps.AppendLine("Add-Type -AssemblyName System.Windows.Forms");
                ps.AppendLine("$r = [System.Windows.Forms.MessageBox]::Show(" + PsQuote(L.S("unConfirm")) + ", 'Second Life', 'YesNo', 'Question')");
                ps.AppendLine("if ($r -ne 'Yes') { exit 0 }");
                ps.AppendLine("Get-Process -Name 'SecondLife' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue");
                ps.AppendLine("Remove-Item -LiteralPath " + PsQuote(desktopLnk) + " -Force -ErrorAction SilentlyContinue");
                ps.AppendLine("Remove-Item -LiteralPath " + PsQuote(startLnk) + " -Force -ErrorAction SilentlyContinue");
                ps.AppendLine("Remove-Item -Path " + PsQuote("HKCU:\\" + UninstKey) + " -Recurse -Force -ErrorAction SilentlyContinue");
                ps.AppendLine("Start-Process -FilePath cmd.exe -ArgumentList ('/c timeout /t 2 >nul & rd /s /q \"' + " + PsQuote(dest) + " + '\"') -WindowStyle Hidden");
                ps.AppendLine("[void][System.Windows.Forms.MessageBox]::Show(" + PsQuote(L.S("unDone")) + ", 'Second Life', 'OK', 'Information')");
                File.WriteAllText(Path.Combine(dest, "Deinstallieren.ps1"), ps.ToString(), new UTF8Encoding(true));
                string bat = "@echo off\r\ncopy /y \"%~dp0Deinstallieren.ps1\" \"%TEMP%\\secondlife-uninstall.ps1\" >nul\r\nstart \"\" powershell -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"%TEMP%\\secondlife-uninstall.ps1\"\r\n";
                File.WriteAllText(Path.Combine(dest, "Deinstallieren.bat"), bat, Encoding.ASCII);

                long size = 0;
                foreach (string f in Directory.GetFiles(dest, "*", SearchOption.AllDirectories)) { try { size += new FileInfo(f).Length; } catch { } }
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstKey))
                {
                    k.SetValue("DisplayName", AppName);
                    k.SetValue("DisplayVersion", AppVersion);
                    k.SetValue("Publisher", Publisher);
                    k.SetValue("DisplayIcon", exePath);
                    k.SetValue("InstallLocation", dest);
                    k.SetValue("UninstallString", "cmd.exe /c \"" + Path.Combine(dest, "Deinstallieren.bat") + "\"");
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    k.SetValue("EstimatedSize", (int)(size / 1024), RegistryValueKind.DWord);
                }
                if (!File.Exists(Path.Combine(dest, "secondlap.settings.json")))
                    File.WriteAllText(Path.Combine(dest, "secondlap.settings.json"),
                        "{\"Theme\":" + (darkNow ? 2 : 1) + ",\"UiLanguage\":" + (lang + 1) + ",\"KeepMedalTimes\":true,\"NoLightmaps\":true}", new UTF8Encoding(false));
                // Startmenue von Second Life (Sprache/Design wie im Setup gewaehlt; Franzoesisch -> Englisch, das Menue kennt nur DE/EN)
                try
                {
                    string lifeCfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SecondLife\\settings.txt");
                    if (!File.Exists(lifeCfg))
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(lifeCfg));
                        File.WriteAllText(lifeCfg, "lang=" + (lang == 0 ? "de" : "en") + "\r\ntheme=" + (darkNow ? "dark" : "light") + "\r\n", new UTF8Encoding(false));
                    }
                }
                catch { }

                // 4) NC2-Items
                if (items)
                {
                    Progress(L.S("stItems"), 88);
                    string tm = GetTmUserDir();
                    string src = Path.Combine(dest, "UserData");
                    if (tm != null && Directory.Exists(src)) await Task.Run(delegate() { CopyDir(src, tm); });
                    else notes.Add(L.S("noTm"));
                }

                // 5) Plugin
                if (plugin)
                {
                    Progress(L.S("stPlugin"), 95);
                    string op = Path.Combine(dest, "Openplanet-Plugin\\BatchMapUpload.op");
                    if (File.Exists(op))
                    {
                        string plugins = Path.Combine(opDir, "Plugins");
                        Directory.CreateDirectory(plugins);
                        File.Copy(op, Path.Combine(plugins, "BatchMapUpload.op"), true);
                        notes.Add(L.S("plDone"));
                        string old = OldPluginNote();
                        if (old.Length > 0) notes.Add(old);
                    }
                }

                installedDir = dest;
                finished = true;
                Progress("", 100);
                rot.BeginAnimation(RotateTransform.AngleProperty, null);
                El("spinner").Visibility = Visibility.Collapsed;
                ((ProgressBar)root.FindName("bar")).Visibility = Visibility.Collapsed;
                Pop();
                Tb("lblDoneTitle").Text = L.S("doneTitle");
                string text = string.Format(L.S("doneText"), dest);
                foreach (string n in notes) text += "\n\n" + n;
                Tb("lblDoneText").Text = text;
                if (launch && File.Exists(exePath))
                {
                    ProcessStartInfo psi = new ProcessStartInfo(exePath);
                    psi.WorkingDirectory = dest;
                    Process.Start(psi);
                }
            }
            catch (Exception ex)
            {
                failed = true;
                finished = true;
                rot.BeginAnimation(RotateTransform.AngleProperty, null);
                El("spinner").Visibility = Visibility.Collapsed;
                Tb("lblDoneTitle").Text = L.S("failedTitle");
                Tb("lblDoneText").Text = ex.Message;
            }
            finally
            {
                busy = false;
                UpdateTexts();
            }
        }

        // Bisherige Second-Lap-Installation abloesen: Einstellungen + Namens-Cache mitnehmen, Verknuepfungen/Eintrag/Ordner entfernen
        bool MigrateSecondLap(string dest)
        {
            try
            {
                string oldDir = null;
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(LapKey))
                {
                    if (k != null) oldDir = k.GetValue("InstallLocation") as string;
                }
                if (oldDir == null)
                {
                    string def = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs\\Second Lap");
                    if (File.Exists(Path.Combine(def, "SecondLap.exe"))) oldDir = def;
                }
                if (oldDir == null || !Directory.Exists(oldDir)) return false;
                bool same = string.Equals(Path.GetFullPath(oldDir).TrimEnd('\\'), Path.GetFullPath(dest).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
                foreach (string f in new string[] { "secondlap.settings.json", "secondlap.names.json" })
                {
                    string src = Path.Combine(oldDir, f), dst = Path.Combine(dest, f);
                    try { if (!same && File.Exists(src)) File.Copy(src, dst, true); } catch { }
                }
                foreach (string lnk in new string[] {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Second Lap.lnk"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Second Lap.lnk") })
                {
                    try { if (File.Exists(lnk)) File.Delete(lnk); } catch { }
                }
                try { Registry.CurrentUser.DeleteSubKeyTree(LapKey, false); } catch { }
                if (same)
                {
                    try { string pth = Path.Combine(dest, "SecondLap.exe"); if (File.Exists(pth)) File.Delete(pth); } catch { }
                }
                else if (File.Exists(Path.Combine(oldDir, "SecondLap.exe")))
                {
                    // konvertierte Maps liegen im Trackmania-Ordner, nicht hier; der eigene Output-Ordner wird mitgenommen
                    string outOld = Path.Combine(oldDir, "Output");
                    try { if (Directory.Exists(outOld)) CopyDir(outOld, Path.Combine(dest, "Output")); } catch { }
                    try { Directory.Delete(oldDir, true); } catch { }
                }
                return true;
            }
            catch { return false; }
        }

        const string OldKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\NC-TMX";

        void MigrateOld(string dest)
        {
            try
            {
                string oldDir = null;
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(OldKey))
                {
                    if (k != null) oldDir = k.GetValue("InstallLocation") as string;
                }
                if (oldDir == null && !File.Exists(Path.Combine(dest, "NC-TMX.exe"))) return;
                if (oldDir == null) oldDir = dest;

                string newSettings = Path.Combine(dest, "secondlap.settings.json");
                string oldSettings = Path.Combine(oldDir, "nc-tmx.settings.json");
                if (!File.Exists(newSettings) && File.Exists(oldSettings)) File.Copy(oldSettings, newSettings);

                foreach (string lnk in new string[] {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "NC-TMX.lnk"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "NC-TMX.lnk") })
                {
                    try { if (File.Exists(lnk)) File.Delete(lnk); } catch { }
                }
                try { Registry.CurrentUser.DeleteSubKeyTree(OldKey, false); } catch { }

                if (string.Equals(Path.GetFullPath(oldDir).TrimEnd('\\'), Path.GetFullPath(dest).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                {
                    // gleicher Ordner: nur die alten Programmdateien entfernen
                    foreach (string f in new string[] { "NC-TMX.exe", "NC-TMX.ps1", "NC-TMX starten.bat", "nc-tmx.settings.json" })
                        try { string pth = Path.Combine(dest, f); if (File.Exists(pth) && f != "nc-tmx.settings.json") File.Delete(pth); } catch { }
                }
                else if (Directory.Exists(oldDir) && File.Exists(Path.Combine(oldDir, "NC-TMX.exe")))
                {
                    try { Directory.Delete(oldDir, true); } catch { }
                }
            }
            catch { }
        }

        void Pop()
        {
            ScaleTransform sc = (ScaleTransform)root.FindName("doneScale");
            DoubleAnimationUsingKeyFrames k = new DoubleAnimationUsingKeyFrames();
            k.KeyFrames.Add(new LinearDoubleKeyFrame(0.3, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            k.KeyFrames.Add(new EasingDoubleKeyFrame(1.15, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(300))));
            k.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(450))));
            sc.BeginAnimation(ScaleTransform.ScaleXProperty, k);
            sc.BeginAnimation(ScaleTransform.ScaleYProperty, k);
            El("doneTick").BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(400))));
        }
    }
}
