# Second Life selbst bauen

## Programm

Voraussetzung: [.NET SDK](https://dotnet.microsoft.com/download) 8 oder neuer. Gebaut wird für .NET Framework 4.8; das SDK lädt die nötigen Referenzen selbst über NuGet. Es geht unter Windows, aber auch unter Linux/macOS (`EnableWindowsTargeting`).

```
dotnet build src/SecondLife/SecondLife.csproj -c Release
```

Ergebnis: `src/SecondLife/bin/Release/net48/SecondLife.exe` – eine einzelne Datei.

Second Skin lässt sich auch für sich allein bauen:

```
dotnet build src/SecondSkin/SecondSkin.csproj -c Release
```

Beim Bauen packt `src/EmbedLibs.targets` alle NuGet-Bibliotheken (GBX.NET und seine Abhängigkeiten) komprimiert in die Exe. Zur Laufzeit lädt ein `AssemblyResolve`-Handler sie wieder aus der Exe.

## Setup

Unter Windows im Ordner `installer` die Datei **`Installer bauen.bat`** starten. Das Skript

1. baut `SecondLife.exe` aus `src` (wenn das .NET SDK installiert ist) oder nimmt die fertige aus `installer\Programm`,
2. sucht den Nations Converter 2 mit NC2-Items (Ordner `installer\Dateien`, ein installiertes Second Life/Second Lap) – und lädt den Converter sonst von GitHub,
3. packt das Openplanet-Plugin aus `plugin/BatchMapUpload`,
4. packt alles in eine Zip und baut daraus mit dem C#-Compiler von Windows die **`SecondLife-Setup.exe`**.

Persönliche Dateien (Einstellungen, Protokolle) werden dabei nicht eingepackt.

## Mitgelieferte Daten neu erzeugen

Diese Dateien liegen fertig im Repository, lassen sich aber mit den Skripten in `tools` nachvollziehen:

| Datei | erzeugt mit | Anleitung |
|---|---|---|
| `src/SecondSkin/upscale_v3.bin` | `tools/upscaler/make_upscale_bin.py` | [tools/upscaler](../tools/upscaler) – ergibt byte-genau dieselbe Datei |
| `src/SecondSkin/lut_st2cs.bin`, `lut_cs2st.bin` | `tools/skin-maps/build.py`, `build_rev.py` (Blender) | [tools/skin-maps](../tools/skin-maps) |
| `src/SecondSkin/icon_cs.bin`, `icon_st.bin` | `tools/skin-maps/icon_template.py`, `icon_template_st.py` (Blender) | [tools/skin-maps](../tools/skin-maps) |
| `src/SecondLife/splash.bin` | `tools/splash/render.py` + `pack_splash.py` | [tools/splash](../tools/splash) |
