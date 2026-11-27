# Farbzuordnung und Icon-Vorlagen der Autos

Diese Blender-Skripte haben die Daten erzeugt, mit denen Second Skin Lackierungen zwischen dem alten Stadium-Auto (TMNF/TM2) und dem CarSport (TM2020) umrechnet:

| Skript | erzeugt | Inhalt |
|---|---|---|
| `build.py` | `lut_st2cs.bin` | für jeden Bildpunkt der CarSport-Textur: zwei Stellen der Stadium-Textur + Mischgewicht |
| `build_rev.py` | `lut_cs2st.bin` | dasselbe in Gegenrichtung (Karosserie/Helm aus 6 Ansichten, Kotflügel aus der Seitenansicht der Radkappe) |
| `icon_template.py` | `icon_cs.bin` | vorgerenderte Ebenen für Garagen-Icons des CarSport |
| `icon_template_st.py` | `icon_st.bin` | dasselbe für das Stadium-Auto |
| `project.py` | – | die Projektion: das Quellauto wird von 6 Seiten orthografisch „fotografiert“ (Texturkoordinaten statt Farben); jeder Bildpunkt des Zielautos nimmt je nach Flächenrichtung die zwei passendsten Ansichten |
| `tmnf2tm2020.py` | – | Hilfsfunktionen (Modelle laden, Bake der 3D-Positionen je Bildpunkt); war auch die erste Kommandozeilen-Version des Konverters |
| `preview_pair.py` | – | Vorschau: beide Autos mit derselben Lackierung nebeneinander |

## Ausführen

Benötigt: Python mit Blender als Modul (`pip install bpy`, erzeugt wurde mit bpy 5.3), NumPy und Pillow. Die Skripte laufen mit normalem `python`, nicht innerhalb der Blender-Oberfläche.

Die Automodelle stammen von [amogusstrikesback2 auf Sketchfab](https://sketchfab.com/amogusstrikesback2) (CC BY 4.0) und liegen wegen ihrer Größe nicht im Repository:

- [trackmania stadium car](https://sketchfab.com/3d-models/trackmania-stadium-car-7fcbb6fc2262453c9a3796ea1576665c) → Quelldateien nach `models/st_src` (`source/Stadium.fbx`, `textures/`)
- [trackmania 2020 carsport](https://sketchfab.com/3d-models/trackmania-2020-carsport-c8b80bfc1ed1427eb37f3eba8d1ecfbf) → Quelldateien nach `models/cs_src` (darin `nadeo/StadiumCAR2020_OffsetFix.fbx` und die Texturen)

Der Ordner `models` liegt neben den Skripten oder wird über die Umgebungsvariable `SECONDSKIN_MODELS` angegeben. Beispiele:

```
python build_rev.py --lut lut_cs2st.bin
python icon_template.py icon_cs.bin
python icon_template_st.py icon_st.bin
python build.py --src-mesh models/st_src/source/Stadium.fbx --dst-mesh models/cs_src/nadeo/StadiumCAR2020_OffsetFix.fbx --lut lut_st2cs.bin
```

Die Optionen von `build.py` (Teilefilter, Kotflügel-Zuordnung `--fenders`, Ausrichtung) stehen am Anfang der Datei. Die genauen Werte des Laufs, aus dem die mitgelieferte `lut_st2cs.bin` stammt, wurden nicht mitgeschrieben – die Datei im Repository ist das Ergebnis davon.

Dateiformat der Tabellen: `"SSLT"`, Version (2), Größe, Platzhalter-Marke, danach raw-deflate: vier Ebenen u16 (U, T, U2, T2) und eine Ebene u8 (Gewicht), jeweils zeilenweise als Differenz zum Nachbarn gespeichert. Gelesen wird es von `Lut.Load` in `src/SecondSkin/Core.cs`.
