# Openplanet-Plugin „Batch Map Upload“

Lädt alle Maps aus einem Ordner unter `Dokumente\Trackmania\Maps` zu den Nadeo Services hoch – praktisch nach dem Konvertieren mit Second Lap. Das Setup von Second Life bietet an, es mit zu installieren.

| Datei | Inhalt |
|---|---|
| `BatchMapUpload/info.toml` | Name, Autor, Version |
| `BatchMapUpload/Main.as` | der komplette Plugin-Code (AngelScript) |

**Was es tut**

- Es erkennt den Ordner der Map, die gerade im Editor offen ist, und listet alle Maps darin (auf Wunsch mit Unterordnern).
- Für jede Map prüft es, ob sie schon bei Nadeo liegt (`Map_NadeoServices_GetFromUid`) und ob sie noch validiert (einmal gefahren) oder gespeichert werden muss.
- Fertige Maps meldet es nacheinander an (`Map_NadeoServices_Register` über den `DataFileMgr` des Menüs), mit einstellbarer Pause dazwischen. Der Upload-Weg folgt XertroVs Plugin „Upload Map to Nadeo“.
- Die Oberfläche richtet sich nach der Spielsprache (Deutsch, Englisch, Französisch).

**Installieren ohne Setup**

Die beiden Dateien in eine Zip packen, in `BatchMapUpload.op` umbenennen und nach `C:\Users\<Name>\OpenplanetNext\Plugins` legen. Im Spiel unter F3 › Developer den Signature Mode „Developer“ wählen und das Spiel neu starten.
