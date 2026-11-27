# Startanimation

Diese Skripte rendern die Startanimation von Second Life (`src/SecondLife/splash.bin`): Second Skin fährt auf Second Lap, beide verschmelzen zu Second Life.

| Datei | Aufgabe |
|---|---|
| `input/` | die drei Logos, aus denen alles entsteht |
| `assets.py` | lädt die Logos, schneidet das Auto aus dem Second-Skin-Logo aus, schätzt leere Kachelhintergründe |
| `paths.py` | die Fahrstrecke: Second-Lap-Kurve durch die grünen Mittelstreifen, dann die Acht des Second-Life-Logos |
| `render.py` | Zeitablauf, Ebenen, Lichtwelle, Spur, Brücke, Glanz; Bewegungsunschärfe mit angepasster Zahl an Zwischenbildern |
| `to_jpg.py` | Einzelbilder → JPEG |
| `pack_splash.py` | JPEGs → `splash.bin` |
| `preview.py` | Vorschauvideo mit Schriftzug wie im Programm (braucht ffmpeg und die Liberation-Schriften) |

```
pip install numpy opencv-python pillow scipy pycairo
python render.py frames
python to_jpg.py frames jpg
python pack_splash.py jpg ../../src/SecondLife/splash.bin 40
python preview.py
```

Ergebnis: 145 Bilder, 40 Bilder/s, 900 × 900 Pixel. Abgespielt wird `splash.bin` von der Klasse `Splash` in `src/SecondLife/Shell.cs`; Schriftzug und Ausblenden ins Menü macht das Programm selbst.
