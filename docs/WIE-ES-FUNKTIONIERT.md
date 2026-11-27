# Wie Second Life funktioniert

Diese Seite erklärt, was im Programm passiert – vom Start über Second Lap und Second Skin bis zum Setup. Zu jedem Abschnitt steht die Datei dabei, in der der Code liegt.

- [Aufbau](#aufbau)
- [Startmenü](#startmenü)
- [Startanimation](#startanimation)
- [Second Lap](#second-lap)
- [Second Skin](#second-skin)
- [Eigene 3D-Modelle TMNF → TM2020](#eigene-3d-modelle-tmnf--tm2020)
- [KI-Hochrechner](#ki-hochrechner)
- [Openplanet-Plugin](#openplanet-plugin)
- [Setup](#setup)
- [Wo Second Life Dateien ablegt](#wo-second-life-dateien-ablegt)

---

## Aufbau

Second Life ist eine einzelne Windows-Exe (.NET Framework 4.8, WPF).

```
SecondLife.exe
├── Shell                Startmenü, Startanimation, Sprache/Design        src/SecondLife/Shell.cs, shell.xaml
├── Second Lap           TMX-Suche + Nations Converter 2                  src/SecondLife/SecondLap.cs, lap.ui.xaml
└── Second Skin          Skins umrechnen, ManiaPark, 3D-Modelle, KI        src/SecondSkin/*.cs, ui.xaml
```

Ein paar Grundsätze, die überall gelten:

- **Oberflächen als XAML-Ressource.** Die Fenster (`*.xaml`) werden nicht kompiliert, sondern zur Laufzeit mit `XamlReader` aus der Exe geladen. Dadurch lässt sich alles mit dem normalen C#-Compiler bauen, ohne WPF-Build-Werkzeuge.
- **Eine Datei.** Bilder, Oberflächen, KI-Gewichte und die Bibliotheken (GBX.NET und Abhängigkeiten) stecken als Ressourcen in der Exe. Die Bibliotheken werden beim Bauen komprimiert eingebettet (`src/EmbedLibs.targets`) und beim Start über einen `AssemblyResolve`-Handler wieder ausgepackt.
- **Keine Admin-Rechte, keine Registry-Tricks.** Einstellungen liegen in Textdateien im Benutzerprofil (siehe [unten](#wo-second-life-dateien-ablegt)).

## Startmenü

`src/SecondLife/Shell.cs`, `shell.xaml`

- Das Startmenü zeigt zwei Karten. Ein Klick erzeugt das jeweilige Werkzeug **erst beim ersten Öffnen** und hängt seine Oberfläche in das Hauptfenster.
- Beide Werkzeuge bleiben danach im Speicher. Wer mit dem Pfeil oben links zurück ins Menü geht und später wieder hineinwechselt, findet Suchergebnisse, Auswahl und laufende Konvertierungen unverändert vor.
- Sprache (DE/EN) und Hell/Dunkel werden zwischen Menü, Second Lap und Second Skin abgeglichen: Wer sie an einer Stelle umstellt, ändert sie überall. Second Lap kann zusätzlich Französisch; das bleibt in Second Lap.
- Beim Schließen fragt das Menü nach, wenn Second Skin noch arbeitet. Läuft in Second Lap eine Konvertierung, muss man erst warten oder dort abbrechen.

Second Lap war ursprünglich ein eigenes Fenster. Damit es im Menü laufen kann, nimmt sein Hauptfenster (`NcTmx.MainWindow`) jetzt optional ein fremdes Fenster als Gastgeber an und liefert nur seinen Inhalt (`Root`). Für sich allein läuft es weiterhin wie früher.

## Startanimation

Code: `src/SecondLife/Shell.cs` (Klasse `Splash`) · Bilder: `src/SecondLife/splash.bin` · erzeugt mit `tools/splash`

Die Animation erzählt in gut vier Sekunden, woraus Second Life besteht: Die Kacheln von Second Lap und Second Skin erscheinen, das Second-Skin-Auto setzt auf die Second-Lap-Strecke, fährt sie bis in die Pfeilspitze, eine Lichtwelle verwandelt die Kachel in die Second-Life-Kachel, und das Auto fährt die Acht ab und legt dabei das neue Logo frei. An der Kreuzung fährt es unter der Brücke durch.

**Erzeugt** wird sie mit einem Python-Skript (`tools/splash/render.py`, mit cairo, NumPy und OpenCV):

- Ausgangsmaterial sind nur die drei Logos (`tools/splash/input`). Das Auto wird aus dem Second-Skin-Logo ausgeschnitten, die leeren Kachelhintergründe werden als Farbverlauf aus den Logos geschätzt.
- Die Fahrstrecke ist eine Kurve durch die grünen Mittelstreifen des Second-Lap-Logos, die nahtlos in die Acht des Second-Life-Logos übergeht (`paths.py`).
- 145 Bilder mit 40 Bildern pro Sekunde, 900 × 900 Pixel. Bewegungsunschärfe entsteht durch mehrere Zwischenbilder pro Bild; wie viele, hängt davon ab, wie schnell sich gerade etwas bewegt (1 bis 40).
- Die Bilder werden als JPEG in `splash.bin` gepackt: `"SLSP"`, Anzahl, Bilder/s, Breite, die Längen, dann die JPEG-Daten.

**Abgespielt** wird sie so:

- Ein Hintergrund-Thread dekodiert die JPEGs vor (höchstens 12 Bilder im Voraus), damit der Arbeitsspeicher klein bleibt.
- Im Bildschirmtakt (`CompositionTarget.Rendering`) wird das Bild angezeigt, das laut Stoppuhr gerade dran ist. Hinkt die Dekodierung hinterher, werden Bilder übersprungen statt die Animation zu verlangsamen.
- Der Schriftzug „Second Life“ kommt live aus WPF und bleibt dadurch in jeder Größe scharf.
- Ein Klick oder eine Taste überspringt sie. `splash=off` in `%APPDATA%\SecondLife\settings.txt` schaltet sie ganz ab. Wird Second Life mit einer Skin-Zip gestartet („Öffnen mit“), läuft sie nicht.

## Second Lap

`src/SecondLife/SecondLap.cs`, `lap.ui.xaml`

Second Lap sucht Strecken auf TrackmaniaExchange und wandelt sie mit dem [Nations Converter 2](https://github.com/bigbang1112/nations-converter) (NC2) für Trackmania (2020) um.

**Suchen**

- Abgefragt wird die TMX-Schnittstelle der gewählten Seite (`tmuf.exchange`, `tmnf.exchange`, `nations.tm-exchange.com`, `sunrise.tm-exchange.com`, `original.tm-exchange.com`): `/api/tracks?count=100&fields=…`, seitenweise über `after=` (bis zu 30 Seiten à 100 Strecken).
- Eingefügte Links oder IDs (`trackshow/123`, `trackgbx/123`, `tracks/123`) werden erkannt und direkt übernommen.

**Konvertieren**

1. Die gewählten Strecken werden über `https://<seite>/trackgbx/<id>` geladen, mit einer einstellbaren Pause zwischen den Downloads, um TMX zu schonen.
2. `NationsConverterCLI.exe` wird mit den Map-Dateien aufgerufen (`--no-pause --skip-intro --disable-update-check`), in Durchgängen mit einstellbar vielen Maps.
3. „Medaillenzeiten behalten“ setzt `KeepMedalTimes` in der Konfiguration des Converters.
4. „Direkt spielbar“ (`GbxPatch.MakePlayable`) bearbeitet die fertige Map: Der Map-Inhalt wird mit `liblzo2.dll` (liegt beim Converter) entpackt, der Map-Typ von 6 auf 8 gesetzt, im Kopf Lightmap-Kennung und Version 8 eingetragen und ein leerer Lightmap-Block (Chunk `0x0304305B`) geschrieben. So muss das Spiel nicht erst Lightmaps berechnen.

**Weiteres**

- *Nach Updates suchen* fragt die GitHub-Releases des Nations Converters ab, lädt das Paket `NationsConverterCLI-win-x64*.zip` und ersetzt die Dateien im Programmordner.
- *NC2-Items kopieren* kopiert die Blöcke/Items, die konvertierte Maps brauchen, aus `UserData` in den Trackmania-Benutzerordner.

## Second Skin

`src/SecondSkin/Core.cs` (Umrechnung), `SecondSkin.cs` (Oberfläche, ManiaPark), `ui.xaml`

### Was für ein Skin ist das?

`Converter.Inspect` schaut in die Zip:

| gefunden | Ergebnis |
|---|---|
| `Skin_B.dds` | CarSport-Skin (TM2020) |
| `Diffuse.dds` / `Diffuse.tga` | Skin für das alte Stadium-Auto (TMNF/TM2) |
| `*.gbx` | eigenes Modell; `MainBodyHigh.Solid.Gbx` (TMNF) lässt sich für TM2020 umbauen |

Bekannte Modell-Pakete erkennt Second Skin an Größe und SHA-1 der Modelldatei – zum Beispiel das CarSport-Paket für TMNF, das Stadium-Auto-Paket für TM2020 oder den StadiumCar Mk II. Deren Lackierung wird dann 1:1 übernommen.

### Gleiches Auto oder anderes Auto

- **Gleiches Auto** (z. B. TMNF-Skin → TM2020 mit dem alten Auto): Die Lackierung wird unverändert übernommen und nur ins Format des Zielspiels gebracht.
- **Anderes Auto** (z. B. TMNF-Skin → CarSport): Die beiden Autos haben verschiedene 3D-Modelle und völlig verschiedene Textur-Layouts. Die Lackierung wird deshalb über eine **Zuordnungstabelle** umgerechnet (`lut_st2cs.bin`, `lut_cs2st.bin`, Klasse `Lut`): Für jeden Bildpunkt der Zieltextur stehen darin zwei Stellen der Quelltextur und ein Mischgewicht.

Die Tabellen wurden einmalig mit Blender erzeugt (`tools/skin-maps`): Das alte Auto wird von sechs Seiten „fotografiert“, aber statt Farben werden seine Texturkoordinaten gerendert. Jeder Bildpunkt des neuen Autos nimmt je nach Richtung seiner Oberfläche die zwei passendsten Ansichten und mischt sie. Kotflügel und Radkappen bekommen eine eigene Seitenansicht.

### Das „andere“ Auto im Spiel

Um zum Beispiel in TM2020 mit dem alten Stadium-Auto zu fahren, braucht es ein Modell-Paket. Second Skin lädt es beim ersten Gebrauch von ManiaPark und tauscht darin nur die Lackierung und das Icon aus:

- altes Auto in TM2020: „TMNF USA Skin (for TM2020)“ von bmx22c & DRUNUB
- CarSport in TMNF/TM2: „CarSport“ von JustSpeeding

### Formate

- DDS lesen und schreiben (DXT1, DXT5, ATI1/BC4, ATI2/BC5) mit eigenen Encodern (`Dds`, `DdsWriter`, `Bc1`, `Bc4`), dazu TGA.
- TM2020-Skins bekommen `Skin_B` (Farbe), `Skin_R` (ATI2: Rot = Rauheit, Grün = Metall) und ein Garagen-Icon.
- **Icons:** `icon_cs.bin` und `icon_st.bin` sind vorgerenderte Ebenen des jeweiligen Autos (alles außer Lack, Lack-Schattierung und die Texturkoordinate jedes Icon-Pixels). Das Icon eines Skins entsteht daraus ohne 3D-Rechnung: Ebene + Schattierung × Lackfarbe an der Texturkoordinate.

### ManiaPark

Suche über `https://maniapark.com/api/search?asset=2&…`, Vorschaubilder über `/image/<id>`, Download über `/skin/<id>/download`. Geladene Pakete werden in `%LOCALAPPDATA%\SecondSkin` zwischengespeichert.

## Eigene 3D-Modelle TMNF → TM2020

`src/SecondSkin/ModelPort.cs`, `IconRender.cs`, `Lzo.cs`

Skins mit eigenem TMNF-Modell (`MainBodyHigh.Solid.Gbx`) werden für TM2020 umgebaut. Als Vorlage dient das TM2020-Modell aus „TMNF USA Skin (for TM2020)“ von bmx22c & DRUNUB: Es liefert Skelett, Materialien und die drei Detailstufen (je Karosserie, Details und Räder).

1. **Lesen:** Die TMNF-Datei wird mit GBX.NET gelesen. Ältere TMNF-Dateien sind LZO-gepackt; dafür hat Second Skin einen eigenen LZO1X-Entpacker in C# (`Lzo.cs`), damit keine native DLL nötig ist. Doppelte Punkte werden zusammengefasst, weil manche Modelle reine Dreieckssuppe sind.
2. **Einordnen:** Die Teile werden über ihre Namen zugeordnet (`sBody`, `dFLWheel`, `WheelFLs`, `Skin`, `Details` …). Glas, Lichter, Schatten und der alte Fahrerkopf werden ausgelassen – TM2020 hat einen eigenen Fahrer.
3. **Ausrichten:** Das ganze Modell wird so verschoben, dass seine Radmitten auf den TM2020-Achsen liegen (vorn z = 1,783 m, hinten z = −1,202 m, Höhe 0,3525 m) – die Fahrphysik richtet sich nach diesen Achsen. Kleine Reste je Rad gleicht Second Skin aus, indem es das jeweilige Radgelenk im Skelett verschiebt, damit sich jedes Rad um seine eigene Mitte dreht.
4. **Schreiben:** Die Punkte kommen in die Puffer der Vorlage. Jeder Punkt hängt an einem Gelenk (Karosserie, Rad, Aufhängung), sodass Räder drehen und lenken. Tangenten werden neu berechnet. Hat ein Modell mehr als 65 535 Punkte, wird die niedrigere Detailstufe genommen.
5. **Speichern:** GBX.NET hängt beim Speichern einen eigenen Signatur-Block an; den entfernt Second Skin, und die Knotenzahl im Kopf wird auf den Wert der Vorlage gesetzt.
6. **Texturen und Material:** Die Texturen werden auf Wunsch per KI von 1024 auf 2048 hochgerechnet (siehe nächster Abschnitt), Sättigung +18 % und Kontrast +6 %. Rauheit/Metall sind auf Glanzlack ohne Metall gestellt (Karosserie 0,30, Details 0,40/0,15, Räder 0,60), Schmutzmasken schwarz – sonst wirkt alles „milchig“.
7. **Icon:** Ein kleiner Software-Rasterizer (`IconRender.cs`) zeichnet das Modell in 3/4-Ansicht als Garagen-Icon.

## KI-Hochrechner

`src/SecondSkin/Upscale.cs` · Gewichte: `src/SecondSkin/upscale_v3.bin` · erzeugt mit `tools/upscaler`

- Das Netz ist **realesr-general-x4v3** aus [Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN) (SRVGGNetCompact, BSD-3-Clause): eine 3×3-Faltung von 3 auf 64 Kanäle, 32 weitere 3×3-Faltungen mit 64 Kanälen (je mit PReLU), eine letzte Faltung auf 48 Kanäle, dann PixelShuffle ×4 plus das Eingangsbild (nächster Nachbar).
- Die Gewichte sind wie bei Real-ESRGAN mit `--denoise_strength 0.2` gemischt: 20 % „general“ und 80 % „wdn“ (milde Entrauschung), als float16 gespeichert. `tools/upscaler/make_upscale_bin.py` erzeugt aus den beiden offiziellen Dateien byte-genau dieselbe `upscale_v3.bin`.
- Gerechnet wird komplett in C# (mit `System.Numerics.Vector<float>`), ohne GPU und ohne zusätzliche Programme: in Kacheln von 160 Pixeln mit 12 Pixeln Überlappung, auf allen Prozessorkernen. Das Ergebnis ×4 wird per 2×2-Mittelung auf ×2 verkleinert – das sieht ruhiger aus als direkt ×2.
- Ein Skin braucht damit je nach Prozessor etwa 1 bis 3 Minuten; in den Einstellungen lässt es sich abschalten.

## Openplanet-Plugin

`plugin/BatchMapUpload/Main.as`

„Batch Map Upload“ lädt nach dem Konvertieren alle Maps eines Ordners auf einmal zu Nadeo hoch. Es läuft im Spiel über [Openplanet](https://openplanet.dev):

- Es erkennt den Ordner der Map, die gerade im Editor offen ist, und listet die Maps darin.
- Je Map prüft es, ob sie schon bei Nadeo liegt (`Map_NadeoServices_GetFromUid`) und ob sie noch validiert oder gespeichert werden muss.
- Fertige Maps meldet es nacheinander über den `DataFileMgr` des Menüs an (`Map_NadeoServices_Register`), mit Pause dazwischen. Der Upload-Weg folgt XertroVs Plugin „Upload Map to Nadeo“.

## Setup

`installer/Setup.cs`, `setup.xaml`, `Installer bauen.ps1`

- `Installer bauen.ps1` packt SecondLife.exe, den Nations Converter 2, die NC2-Items und das Openplanet-Plugin in eine Zip und baut daraus mit dem C#-Compiler von Windows (`csc`, C# 5) die `SecondLife-Setup.exe`. Fehlen die Converter-Dateien, lädt das Skript den Nations Converter 2 von GitHub.
- Das Setup installiert ohne Admin-Rechte nach `%LOCALAPPDATA%\Programs\Second Life`, legt Verknüpfungen an und trägt sich unter „Apps“ mit einem Deinstallations-Skript ein.
- Optional kopiert es die NC2-Items in den Trackmania-Ordner und installiert das Openplanet-Plugin „Batch Map Upload“.
- Eine vorhandene Second-Lap-Installation wird abgelöst: Einstellungen und Namens-Cache werden übernommen, alte Verknüpfungen, Eintrag und Programmordner entfernt.

## Wo Second Life Dateien ablegt

| Pfad | Inhalt |
|---|---|
| `%LOCALAPPDATA%\Programs\Second Life\` | Programm, Nations Converter, `secondlap.settings.json`, `secondlap.log` |
| `%APPDATA%\SecondLife\settings.txt` | Sprache, Hell/Dunkel, Startanimation an/aus |
| `%LOCALAPPDATA%\SecondLife\secondlife.log` | Fehlerprotokoll des Menüs |
| `%APPDATA%\SecondSkin\settings.txt` | Einstellungen von Second Skin |
| `%LOCALAPPDATA%\SecondSkin\` | Zwischenspeicher (ManiaPark, Modell-Pakete), Protokoll |
| `Dokumente\Trackmania\Skins\Models\CarSport` | umgerechnete TM2020-Skins |
| `Dokumente\Trackmania\Skins\Vehicles\StadiumCar` | umgerechnete TMNF-Skins |
| `Dokumente\ManiaPlanet\Skins\Vehicles\StadiumCar` | umgerechnete TM2-Skins |
