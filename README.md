<p align="center">
  <img src="docs/images/second-life.png" width="160" alt="Second Life">
</p>

<h1 align="center">Second Life</h1>

<p align="center">
  <b>Alte Trackmania-Schätze, neues Leben.</b><br>
  Second Lap und Second Skin in einem Windows-Programm.
</p>

<p align="center">
  <img src="docs/images/splash.gif" width="480" alt="Startanimation von Second Life">
</p>

---

**Deutsch** · [English](#english)

## Was ist das?

Second Life bündelt zwei Werkzeuge für Trackmania in einem Programm. Beim Start wählst du, was du machen willst; mit dem Pfeil oben links geht es jederzeit zurück ins Menü.

| | |
|---|---|
| <img src="docs/images/second-lap.png" width="72"> | **Second Lap** – Strecken aus TMNF/TMUF auf [TrackmaniaExchange](https://tmnf.exchange) suchen und mit einem Klick über den [Nations Converter 2](https://github.com/bigbang1112/nations-converter) für Trackmania (2020) umwandeln. Auf Wunsch direkt spielbar, ohne erst Lightmaps zu berechnen. |
| <img src="docs/images/second-skin.png" width="72"> | **Second Skin** – Skins zwischen TMNF, TM2 und TM2020 umrechnen, Skins direkt von [ManiaPark](https://maniapark.com) suchen und laden, und eigene 3D-Modelle aus TMNF für TM2020 umbauen – mit KI-hochgerechneten Texturen. |

## Herunterladen und installieren

1. Unter [**Releases**](../../releases) die neueste `SecondLife-Setup.exe` laden.
2. Starten und den Schritten folgen. Admin-Rechte sind nicht nötig.
3. Windows meldet bei nicht signierten Programmen eventuell „Der Computer wurde durch Windows geschützt“ → **Weitere Informationen** → **Trotzdem ausführen**.

Voraussetzungen: Windows 10/11 mit .NET Framework 4.8 (ist bei Windows 10/11 dabei).

## Alles offen

Der komplette Quellcode liegt in diesem Repository – das Programm, das Setup, das Openplanet-Plugin, die Startanimation und auch die Skripte, mit denen die mitgelieferten Daten (Farbzuordnung der Autos, KI-Gewichte, Animationsbilder) erzeugt wurden.

| Ordner | Inhalt |
|---|---|
| [`src/SecondLife`](src/SecondLife) | Startmenü, Startanimation, Second Lap |
| [`src/SecondSkin`](src/SecondSkin) | Second Skin: Skin-Umrechnung, ManiaPark, 3D-Modelle, KI-Hochrechner (auch einzeln baubar) |
| [`installer`](installer) | Setup (`SecondLife-Setup.exe`) und Bau-Skript |
| [`plugin`](plugin) | Openplanet-Plugin „Batch Map Upload“ (viele Maps auf einmal zu Nadeo hochladen) |
| [`tools/upscaler`](tools/upscaler) | erzeugt die KI-Gewichte `upscale_v3.bin` aus den offiziellen Real-ESRGAN-Dateien |
| [`tools/skin-maps`](tools/skin-maps) | Blender-Skripte für die Farbzuordnung altes Auto ↔ CarSport und die Garagen-Icons |
| [`tools/splash`](tools/splash) | Renderer der Startanimation |
| [`docs`](docs) | [Wie es funktioniert](docs/WIE-ES-FUNKTIONIERT.md) · [Selbst bauen](docs/BAUEN.md) |

Alle verwendeten Bibliotheken, Daten und Vorlagen mit Herkunft und Lizenz stehen in [**THIRD-PARTY.md**](THIRD-PARTY.md).

## Lizenz

Second Life steht unter der **GNU General Public License v3.0** – siehe [LICENSE](LICENSE). Das Setup enthält den Nations Converter 2 (ebenfalls GPL-3.0).

Second Life ist ein Fan-Projekt und steht in keiner Verbindung zu Ubisoft oder Nadeo. Trackmania ist eine Marke von Ubisoft Entertainment. Skins von ManiaPark gehören ihren jeweiligen Autoren.

Second Life, Second Lap und Second Skin wurden mit Hilfe von KI (Claude) entwickelt.

---

## English

**Second Life** combines two Trackmania tools in one Windows program:

- **Second Lap** – search TMNF/TMUF tracks on TrackmaniaExchange and convert them for Trackmania (2020) with one click using [Nations Converter 2](https://github.com/bigbang1112/nations-converter). Optionally directly playable without computing lightmaps first.
- **Second Skin** – convert car skins between TMNF, TM2 and TM2020, search and download skins from [ManiaPark](https://maniapark.com), and rebuild custom TMNF 3D car models for TM2020 with AI-upscaled textures.

**Install:** grab `SecondLife-Setup.exe` from [Releases](../../releases). No admin rights needed. Windows 10/11 with .NET Framework 4.8.

**Everything is open:** the full source of the program, the installer and the startup animation, plus the scripts that generated the bundled data (car colour mapping, AI weights, animation frames). See [docs/WIE-ES-FUNKTIONIERT.md](docs/WIE-ES-FUNKTIONIERT.md) (German) and [THIRD-PARTY.md](THIRD-PARTY.md) for all third-party components and their licenses.

**License:** GPL-3.0. Fan project, not affiliated with Ubisoft or Nadeo. Built with the help of AI (Claude).
