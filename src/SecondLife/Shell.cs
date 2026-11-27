// Second Life – Startmenue fuer Second Lap und Second Skin in einem Programm.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using SkinTheme = SecondSkin.Theme;

namespace SecondLife
{
    public static class Shell
    {
        public const string Version = "1.0.1";
        static Window win;
        static Grid launcher;
        static ContentControl host;
        static string[] startArgs;
        static readonly Dictionary<string, FrameworkElement> views = new Dictionary<string, FrameworkElement>();
        static string lang = "de";
        static bool dark = true;

        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            { "tagline", new[] { "Alte Trackmania-Schätze, neues Leben.", "Old Trackmania treasures, new life." } },
            { "choose", new[] { "Was möchtest du machen?", "What would you like to do?" } },
            { "lapTag", new[] { "Alte Strecken, zweite Runde.", "Old tracks, second lap." } },
            { "lapDesc", new[] { "TMNF-Strecken auf TMX suchen und mit einem Klick nach TM2020 umwandeln.", "Search TMNF tracks on TMX and convert them to TM2020 in one click." } },
            { "skinTag", new[] { "Skins, zweites Leben.", "Skins, second life." } },
            { "skinDesc", new[] { "Skins zwischen TMNF, TM2 und TM2020 umrechnen – mit ManiaPark und eigenen 3D-Modellen.", "Convert skins between TMNF, TM2 and TM2020 – with ManiaPark and custom 3D models." } },
            { "open", new[] { "Öffnen  →", "Open  →" } },
            { "skinBusy", new[] { "Second Skin konvertiert gerade noch. Trotzdem beenden?", "Second Skin is still converting. Quit anyway?" } },
            { "lapBusy", new[] { "Second Lap konvertiert gerade noch. Bitte warten oder dort abbrechen, dann schließen.", "Second Lap is still converting. Please wait or cancel it there, then close." } },
            { "soon", new[] { "Wird gerade eingebaut …", "Being integrated …" } },
            { "theme", new[] { "Hell / Dunkel", "Light / dark" } },
            { "version", new[] { "Second Life {0} · von FinoE5 · enthält Second Lap und Second Skin {1}", "Second Life {0} · by FinoE5 · contains Second Lap and Second Skin {1}" } },
        };

        static string S(string k) { string[] v; return T.TryGetValue(k, out v) ? v[lang == "en" ? 1 : 0] : k; }
        static T F<T>(string n) where T : class { return win.FindName(n) as T; }
        static Stream Res(string n) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(n); }

        static string SettingsPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SecondLife", "settings.txt"); } }

        static void LoadSettings()
        {
            lang = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de" ? "de" : "en";
            dark = SkinTheme.SystemPrefersDark();
            try
            {
                if (!File.Exists(SettingsPath)) return;
                foreach (var line in File.ReadAllLines(SettingsPath, Encoding.UTF8))
                {
                    int i = line.IndexOf('='); if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    if (k == "lang") lang = v == "en" ? "en" : "de";
                    else if (k == "theme") dark = v != "light";
                    else if (k == "splash") splashOn = v != "off";
                }
            }
            catch { }
        }

        static void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                File.WriteAllLines(SettingsPath, new[] { "lang=" + lang, "theme=" + (dark ? "dark" : "light"), "splash=" + (splashOn ? "on" : "off") }, Encoding.UTF8);
            }
            catch { }
        }

        [STAThread]
        public static int Main(string[] args)
        {
            startArgs = args;
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += (s, e) => { Fatal(e.Exception); e.Handled = true; };
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Fatal(e.ExceptionObject as Exception);
            try
            {
                LoadSettings();
                string xaml;
                using (var r = new StreamReader(Res("shell.xaml"), Encoding.UTF8)) xaml = r.ReadToEnd();
                win = (Window)XamlReader.Parse(xaml);
                launcher = F<Grid>("launcher");
                host = F<ContentControl>("host");
                SkinTheme.Dark = dark;
                SkinTheme.Apply(win.Resources, null);
                MenuBrushes();
                win.SourceInitialized += (s, e) => SkinTheme.DarkTitleBar(win, dark);

                var logo = Img("life.logo.png");
                win.Icon = logo;
                F<Image>("imgLogo").Source = logo;
                F<Image>("imgSkin").Source = SecondSkin.App.Logo();
                var lapLogo = Img("lap.logo.png");
                F<Image>("imgLap").Source = lapLogo ?? logo;

                F<RadioButton>(lang == "en" ? "rbEn" : "rbDe").IsChecked = true;
                F<RadioButton>("rbDe").Checked += (s, e) => { if (!syncing) SetLang("de", "shell"); };
                F<RadioButton>("rbEn").Checked += (s, e) => { if (!syncing) SetLang("en", "shell"); };
                F<Button>("btnTheme").Click += (s, e) => SetTheme(!dark, "shell");
                F<Button>("cardSkin").Click += (s, e) => Open("skin");
                F<Button>("cardLap").Click += (s, e) => Open("lap");
                F<Button>("cardLap").IsEnabled = LapAvailable;
                ApplyTexts();

                win.Closing += (s, e) =>
                {
                    if (lap != null && lap.IsBusy)
                    {
                        MessageBox.Show(win, S("lapBusy"), "Second Life", MessageBoxButton.OK, MessageBoxImage.Information);
                        e.Cancel = true; return;
                    }
                    if (views.ContainsKey("skin") && SecondSkin.App.Busy &&
                        MessageBox.Show(win, S("skinBusy"), "Second Life", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    { e.Cancel = true; return; }
                    SaveSettings(); SecondSkin.App.SaveSettings();
                };
                bool openZip = false;
                if (args != null) foreach (var a in args) if (a.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && File.Exists(a)) openZip = true;
                if (splashOn && !openZip)
                {
                    launcher.Opacity = 0;
                    win.ContentRendered += (s, e) => Splash.Play((Grid)win.Content, () => FadeIn(launcher, 0, 16, 420));
                }
                else win.Loaded += (s, e) => FadeIn(launcher, 0, 16, 420);

                // Zip-Dateien per "Oeffnen mit" -> direkt in Second Skin
                if (args != null) foreach (var a in args) if (a.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && File.Exists(a)) { win.Loaded += (s, e) => Open("skin"); break; }
                return app.Run(win);
            }
            catch (Exception ex) { Fatal(ex); return 1; }
        }

        static bool LapAvailable { get { return true; } }
        static NcTmx.MainWindow lap;

        static BitmapImage Img(string res)
        {
            using (var s = Res(res))
            {
                if (s == null) return null;
                var ms = new MemoryStream(); s.CopyTo(ms); ms.Position = 0;
                var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = ms; b.EndInit(); b.Freeze();
                return b;
            }
        }

        static void ApplyTexts()
        {
            F<TextBlock>("txtTagline").Text = S("tagline");
            F<TextBlock>("txtChoose").Text = S("choose");
            F<TextBlock>("txtLapTag").Text = S("lapTag");
            F<TextBlock>("txtLapDesc").Text = S("lapDesc");
            F<TextBlock>("txtLapOpen").Text = LapAvailable ? S("open") : S("soon");
            F<TextBlock>("txtSkinTag").Text = S("skinTag");
            F<TextBlock>("txtSkinDesc").Text = S("skinDesc");
            F<TextBlock>("txtSkinOpen").Text = S("open");
            F<Button>("btnTheme").ToolTip = S("theme");
            F<TextBlock>("txtVersion").Text = string.Format(S("version"), Version, SecondSkin.App.Version);
        }

        // ---------------------------------------------------------- gemeinsam: Sprache und Hell/Dunkel
        // source: "shell", "skin" oder "lap" – die Quelle hat sich schon umgestellt
        static void SetLang(string l, string source)
        {
            string two = l == "de" ? "de" : "en";   // Startmenue und Second Skin: de/en (Second Lap kann auch fr)
            lang = two; SaveSettings();
            var rb = F<RadioButton>(two == "en" ? "rbEn" : "rbDe");
            if (rb.IsChecked != true) { syncing = true; rb.IsChecked = true; syncing = false; }
            ApplyTexts();
            if (source != "skin" && views.ContainsKey("skin")) SecondSkin.App.SetLanguage(two);
            if (source != "lap" && lap != null) lap.SetLangFromShell(l);
        }

        static void SetTheme(bool d, string source)
        {
            dark = d; SaveSettings();
            SkinTheme.Dark = d;
            SkinTheme.Apply(win.Resources, win);
            MenuBrushes();
            SkinTheme.DarkTitleBar(win, d);
            if (source != "skin" && views.ContainsKey("skin")) SecondSkin.App.SetTheme(d);
            if (source != "lap" && lap != null) lap.SetDarkFromShell(d);
        }

        // Licht hinter dem Logo und Schimmer in den Karten (je nach Hell/Dunkel)
        static void MenuBrushes()
        {
            Color acc = dark ? Color.FromRgb(0x2B, 0xD6, 0x7B) : Color.FromRgb(0x17, 0xA8, 0x5C);
            Color teal = dark ? Color.FromRgb(0x0E, 0x7A, 0x66) : Color.FromRgb(0x2B, 0xB8, 0x95);
            var glow = new RadialGradientBrush { Center = new Point(0.5, 0.24), GradientOrigin = new Point(0.5, 0.24), RadiusX = 0.62, RadiusY = 0.78 };
            glow.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(dark ? 0x30 : 0x26), acc.R, acc.G, acc.B), 0));
            glow.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(dark ? 0x16 : 0x10), teal.R, teal.G, teal.B), 0.45));
            glow.GradientStops.Add(new GradientStop(Color.FromArgb(0, teal.R, teal.G, teal.B), 1));
            glow.Freeze();
            var card = new RadialGradientBrush { Center = new Point(0, 0), GradientOrigin = new Point(0, 0), RadiusX = 0.95, RadiusY = 1.25 };
            card.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(dark ? 0x24 : 0x18), acc.R, acc.G, acc.B), 0));
            card.GradientStops.Add(new GradientStop(Color.FromArgb(0, acc.R, acc.G, acc.B), 1));
            card.Freeze();
            win.Resources["MenuGlow"] = glow;
            win.Resources["CardGlow"] = card;
        }

        static bool syncing;
        static bool splashOn = true;   // Startanimation; in settings.txt mit splash=off abschaltbar
        static int gen;   // zaehlt Menue-Wechsel, damit ein spaetes Animationsende nichts mehr ausblendet

        // ---------------------------------------------------------- Werkzeug oeffnen / zurueck
        static void Open(string id)
        {
            FrameworkElement v;
            if (!views.TryGetValue(id, out v))
            {
                if (id == "skin")
                {
                    v = SecondSkin.App.Create(win, startArgs, Back);
                    SecondSkin.App.ThemeToggled = d => SetTheme(d, "skin");
                    SecondSkin.App.LangToggled = l => SetLang(l, "skin");
                    SecondSkin.App.SetTheme(dark);
                    SecondSkin.App.SetLanguage(lang);
                }
                else if (id == "lap")
                {
                    lap = new NcTmx.MainWindow(win, Back);
                    v = lap.Root;
                    NcTmx.MainWindow.ThemeToggled = d => SetTheme(d, "lap");
                    NcTmx.MainWindow.LangToggled = l => SetLang(l, "lap");
                    lap.SetDarkFromShell(dark);
                    if (!lap.UsesFrench) lap.SetLangFromShell(lang);
                }
                else return;
                views[id] = v;
            }
            int g = ++gen;
            host.Content = v;
            host.Visibility = Visibility.Visible;
            host.IsHitTestVisible = true;
            win.Title = "Second Life – " + (id == "skin" ? "Second Skin" : "Second Lap");
            launcher.IsHitTestVisible = false;
            FadeOut(launcher, -30, () => { if (g == gen) launcher.Visibility = Visibility.Collapsed; });
            FadeIn(host, 30, 0, 300);
        }

        static void Back()
        {
            int g = ++gen;
            launcher.Visibility = Visibility.Visible;
            launcher.IsHitTestVisible = true;
            win.Title = "Second Life";
            host.IsHitTestVisible = false;
            FadeOut(host, 30, () => { if (g == gen) { host.Visibility = Visibility.Collapsed; host.Content = null; } });
            FadeIn(launcher, -30, 0, 300);
        }

        static Duration Ms(double ms) { return new Duration(TimeSpan.FromMilliseconds(ms)); }

        static void FadeIn(UIElement el, double dx, double dy, double ms)
        {
            var tt = el.RenderTransform as TranslateTransform;
            if (tt == null || tt.IsFrozen) { tt = new TranslateTransform(); el.RenderTransform = tt; }
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            el.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, Ms(ms)));
            tt.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(dx, 0, Ms(ms + 80)) { EasingFunction = ease });
            tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(dy, 0, Ms(ms + 80)) { EasingFunction = ease });
        }

        static void FadeOut(UIElement el, double dx, Action done)
        {
            var tt = el.RenderTransform as TranslateTransform;
            if (tt == null || tt.IsFrozen) { tt = new TranslateTransform(); el.RenderTransform = tt; }
            var a = new DoubleAnimation(0, Ms(200));
            a.Completed += (s, e) => done();
            el.BeginAnimation(UIElement.OpacityProperty, a);
            tt.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(dx, Ms(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } });
        }

        static void Fatal(Exception ex)
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SecondLife");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "secondlife.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  FEHLER: " + ex + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
            MessageBox.Show((lang == "en" ? "Something went wrong:\n\n" : "Da ist etwas schiefgelaufen:\n\n") + (ex == null ? "?" : ex.Message), "Second Life", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

namespace SecondLife
{
    // Startanimation: Second Skin faehrt auf Second Lap und beide verschmelzen zu Second Life.
    // Die Bilder sind vorgerendert (splash.bin: JPEG-Folge), ein Hintergrund-Thread dekodiert voraus,
    // abgespielt wird im Bildschirmtakt. Schriftzug kommt live aus WPF. Klick oder Taste ueberspringt.
    static class Splash
    {
        static readonly Color Edge = Color.FromRgb(0x0A, 0x16, 0x20);   // Randfarbe der Bilder

        public static void Play(Grid root, Action done)
        {
            byte[][] blobs; int fps;
            try
            {
                using (var st = Assembly.GetExecutingAssembly().GetManifestResourceStream("splash.bin"))
                using (var br = new BinaryReader(st))
                {
                    if (new string(br.ReadChars(4)) != "SLSP") throw new InvalidDataException();
                    int count = br.ReadInt32(); fps = br.ReadInt32(); br.ReadInt32();
                    var len = new int[count];
                    for (int i = 0; i < count; i++) len[i] = br.ReadInt32();
                    blobs = new byte[count][];
                    for (int i = 0; i < count; i++) blobs[i] = br.ReadBytes(len[i]);
                }
            }
            catch { done(); return; }

            bool finished = false, titleOn = false;
            var ov = new Grid { Background = new SolidColorBrush(Edge), Cursor = System.Windows.Input.Cursors.Arrow };
            Panel.SetZIndex(ov, 100);
            var box = new Grid { Width = 600, Height = 600, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var img = new Image { Width = 600, Height = 600, Stretch = Stretch.Fill };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            box.Children.Add(img);
            var title = new TextBlock { Text = "Second Life", FontSize = 38, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 418, 0, 0), Opacity = 0 };
            var titleMove = new TranslateTransform(0, 16); title.RenderTransform = titleMove;
            var tag = new TextBlock { Text = "Second Lap   ·   Second Skin", FontSize = 15, Foreground = new SolidColorBrush(Color.FromRgb(0x8F, 0xE8, 0xBD)),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 474, 0, 0), Opacity = 0 };
            box.Children.Add(title); box.Children.Add(tag);
            ov.Children.Add(box);
            root.Children.Add(ov);

            // Dekodieren im Hintergrund (hoechstens 12 Bilder voraus)
            var queue = new System.Collections.Concurrent.BlockingCollection<BitmapSource>(12);
            var cts = new System.Threading.CancellationTokenSource();
            var th = new System.Threading.Thread(() =>
            {
                try
                {
                    foreach (var b in blobs)
                    {
                        if (cts.IsCancellationRequested) break;
                        var dec = new JpegBitmapDecoder(new MemoryStream(b), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                        BitmapSource f = dec.Frames[0]; f.Freeze();
                        queue.Add(f, cts.Token);
                    }
                }
                catch { }
                finally { try { queue.CompleteAdding(); } catch { } }
            }) { IsBackground = true, Name = "Splash" };
            th.SetApartmentState(System.Threading.ApartmentState.STA);
            th.Start();

            var outE = new CubicEase { EasingMode = EasingMode.EaseOut };
            System.Diagnostics.Stopwatch sw = null;
            int shown = -1;
            EventHandler tick = null;

            Action finish = null;
            finish = () =>
            {
                if (finished) return; finished = true;
                CompositionTarget.Rendering -= tick;
                cts.Cancel();
                ov.IsHitTestVisible = false;
                var fade = new DoubleAnimation(ov.Opacity, 0, new Duration(TimeSpan.FromMilliseconds(380))) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } };
                fade.Completed += (s, e) => root.Children.Remove(ov);
                ov.RenderTransformOrigin = new Point(0.5, 0.5);
                var grow = new ScaleTransform(1, 1); ov.RenderTransform = grow;
                var g = new DoubleAnimation(1, 1.05, new Duration(TimeSpan.FromMilliseconds(380))) { EasingFunction = outE };
                grow.BeginAnimation(ScaleTransform.ScaleXProperty, g);
                grow.BeginAnimation(ScaleTransform.ScaleYProperty, g);
                ov.BeginAnimation(UIElement.OpacityProperty, fade);
                try { done(); } catch { }
            };

            tick = (s, e) =>
            {
                if (sw == null)
                {
                    if (queue.Count < 8 && !queue.IsAddingCompleted) return;   // kurz vorpuffern, dann laeuft es fluessig
                    sw = System.Diagnostics.Stopwatch.StartNew();
                }
                double sec = sw.Elapsed.TotalSeconds;
                int target = (int)(sec * fps);
                BitmapSource bmp = null, f;
                while (shown < target && queue.TryTake(out f)) { bmp = f; shown++; }
                if (bmp != null) img.Source = bmp;
                if (!titleOn && sec >= 3.35)
                {
                    titleOn = true;
                    title.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(450))) { EasingFunction = outE });
                    titleMove.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(16, 0, new Duration(TimeSpan.FromMilliseconds(500))) { EasingFunction = outE });
                    tag.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, new Duration(TimeSpan.FromMilliseconds(450))) { BeginTime = TimeSpan.FromMilliseconds(220), EasingFunction = outE });
                }
                if (sec >= 4.35) finish();
            };
            CompositionTarget.Rendering += tick;

            ov.MouseLeftButtonDown += (s, e) => { e.Handled = true; finish(); };
            var win = Window.GetWindow(root);
            if (win != null) win.PreviewKeyDown += (s, e) => { if (!finished) { e.Handled = true; finish(); } };
            // Sicherheitsnetz: falls nichts dekodiert werden kann, nicht ewig haengen bleiben
            var guard = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
            guard.Tick += (s, e) => { guard.Stop(); finish(); };
            guard.Start();
        }
    }
}
