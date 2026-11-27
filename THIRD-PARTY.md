# Quellen, Bibliotheken und Lizenzen

Alles, was Second Life von anderen verwendet, mit Herkunft und Lizenz. Second Life selbst steht unter der [GPL-3.0](LICENSE).

## Bibliotheken (in der Exe)

| Komponente | Wofür | Lizenz | Quelle |
|---|---|---|---|
| **GBX.NET** 2.5.2 (BigBang1112) | Gbx-Dateien lesen/schreiben (Skin-Modelle) | MIT | [github.com/BigBang1112/gbx-net](https://github.com/BigBang1112/gbx-net) |
| TmEssentials (BigBang1112) | Abhängigkeit von GBX.NET | MIT | [github.com/BigBang1112/tm-essentials](https://github.com/BigBang1112/tm-essentials) |
| System.Memory, System.Buffers, System.Numerics.Vectors, System.Collections.Immutable, System.IO.Hashing, System.Diagnostics.DiagnosticSource, System.Runtime.CompilerServices.Unsafe, System.Threading.Tasks.Extensions, Microsoft.Bcl.AsyncInterfaces, Microsoft.Extensions.Logging.Abstractions, Microsoft.Extensions.DependencyInjection.Abstractions | Abhängigkeiten von GBX.NET | MIT | [github.com/dotnet/runtime](https://github.com/dotnet/runtime) |
| LZO1X-Entpacker (`src/SecondSkin/Lzo.cs`) | alte TMNF-Dateien entpacken | GPL (nach dem Ablauf von `lzo1x_decompress_safe` aus miniLZO von Markus F.X.J. Oberhumer) | [oberhumer.com/opensource/lzo](https://www.oberhumer.com/opensource/lzo/) |

## Im Setup enthalten

| Komponente | Wofür | Lizenz | Quelle |
|---|---|---|---|
| **Nations Converter 2** (BigBang1112) inkl. NC2-Items und `liblzo2.dll` | TMNF-Maps für Trackmania (2020) umwandeln | GPL-3.0 | [github.com/bigbang1112/nations-converter](https://github.com/bigbang1112/nations-converter) |
| Openplanet-Plugin „Batch Map Upload“ (eigener Code, [`plugin/`](plugin)) | mehrere Maps auf einmal hochladen; Upload-Weg nach XertroVs Plugin „Upload Map to Nadeo“ | GPL-3.0 (wie dieses Projekt) | [openplanet.dev](https://openplanet.dev) |

## Daten und Vorlagen

| Was | Verwendet für | Lizenz | Quelle |
|---|---|---|---|
| **Real-ESRGAN** `realesr-general-x4v3` + `realesr-general-wdn-x4v3` (Xintao Wang u. a.) | KI-Hochrechner, `upscale_v3.bin` | BSD-3-Clause | [github.com/xinntao/Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN) |
| „trackmania stadium car“ von amogusstrikesback2 | Zuordnungstabellen und Icon-Vorlage (nur zum Erzeugen, nicht im Programm) | CC BY 4.0 | [Sketchfab](https://sketchfab.com/3d-models/trackmania-stadium-car-7fcbb6fc2262453c9a3796ea1576665c) |
| „trackmania 2020 carsport“ von amogusstrikesback2 | Zuordnungstabellen und Icon-Vorlage (nur zum Erzeugen, nicht im Programm) | CC BY 4.0 | [Sketchfab](https://sketchfab.com/3d-models/trackmania-2020-carsport-c8b80bfc1ed1427eb37f3eba8d1ecfbf) |
| „TMNF USA Skin (for TM2020)“ von bmx22c & DRUNUB | Modell-Paket für das alte Auto in TM2020 und Vorlage für umgebaute 3D-Modelle – wird beim ersten Gebrauch von ManiaPark geladen, nicht mitgeliefert | Rechte bei den Autoren | [ManiaPark](https://maniapark.com) |
| „CarSport“ von JustSpeeding (TMUF und TM2) | Modell-Paket für den CarSport in TMNF/TM2 – wird von ManiaPark geladen, nicht mitgeliefert | Rechte beim Autor | [ManiaPark](https://maniapark.com) |
| StadiumCar Mk II von \|\|SQ | wird als bekanntes Modell erkannt | Rechte beim Autor | – |

*This work is based on "trackmania stadium car" (https://sketchfab.com/3d-models/trackmania-stadium-car-7fcbb6fc2262453c9a3796ea1576665c) and "trackmania 2020 carsport" (https://sketchfab.com/3d-models/trackmania-2020-carsport-c8b80bfc1ed1427eb37f3eba8d1ecfbf) by amogusstrikesback2 (https://sketchfab.com/amogusstrikesback2), licensed under CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/).*

## Dienste

| Dienst | Wofür |
|---|---|
| [TrackmaniaExchange](https://tmnf.exchange) (TMX) | Suche und Download von Strecken (Second Lap) |
| [ManiaPark](https://maniapark.com) | Suche und Download von Skins und Modell-Paketen (Second Skin) |
| [GitHub](https://github.com) | Updates des Nations Converters |

## Logos

Die Logos von Second Lap, Second Skin und Second Life sind Teil dieses Projekts. Das Second-Life-Logo wurde mit einem KI-Bildgenerator (ChatGPT) entworfen.

## Hinweise

- Second Life ist ein Fan-Projekt und steht in keiner Verbindung zu Ubisoft oder Nadeo. Trackmania und ManiaPlanet sind Marken von Ubisoft Entertainment.
- Skins, Strecken und Modelle, die du mit Second Life lädst oder umwandelst, gehören ihren jeweiligen Autoren.
- Second Life, Second Lap, Second Skin und das Plugin wurden mit Hilfe von KI (Claude, Anthropic) entwickelt.
