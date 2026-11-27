// Batch Map Upload (FinoE5)
// Laedt alle Maps aus einem Ordner unter Dokumente\Trackmania\Maps zu den Nadeo Services hoch.
// - erkennt den Ordner der Map, die gerade im Editor offen ist
// - erkennt, welche Maps noch validiert (gefahren) oder gespeichert werden muessen
// - Oberflaeche in der Spielsprache (Deutsch, Englisch, Franzoesisch)

[Setting hidden]
bool S_WindowOpen = true;

[Setting hidden]
string S_Folder = "";

[Setting hidden]
bool S_Recursive = false;

[Setting hidden]
bool S_SkipExisting = true;

[Setting hidden]
bool S_OnlyReady = true;

[Setting hidden]
bool S_FollowEditor = true;

[Setting hidden]
int S_DelayMs = 1500;

// 0 = automatisch (Spielsprache), 1 = Deutsch, 2 = English, 3 = Francais
[Setting hidden]
int S_Language = 0;

// 0 = alle, 1 = bereit, 2 = brauchen Arbeit
[Setting hidden]
int S_Filter = 0;

// ------------------------------------------------------------------ Sprachen

int g_Lang = 1; // 0 = de, 1 = en, 2 = fr
string g_GameLanguage = "";

dictionary g_Texts;

void AddText(const string &in key, const string &in de, const string &in en, const string &in fr) {
    g_Texts.Set(key + "|0", de);
    g_Texts.Set(key + "|1", en);
    g_Texts.Set(key + "|2", fr);
}

string T(const string &in key) {
    string v;
    if (g_Texts.Get(key + "|" + tostring(g_Lang), v)) return v;
    return key;
}

void InitTexts() {
    AddText("title", "Batch Map Upload", "Batch Map Upload", "Batch Map Upload");
    AddText("folderLabel", "Ordner unter Dokumente\\Trackmania\\Maps:", "Folder inside Documents\\Trackmania\\Maps:", "Dossier dans Documents\\Trackmania\\Maps :");
    AddText("pickFolder", "Ordner wählen ...", "Choose a folder ...", "Choisir un dossier ...");
    AddText("rootFolder", "(Maps-Hauptordner)", "(main Maps folder)", "(dossier Maps principal)");
    AddText("refreshFolders", "Ordnerliste aktualisieren", "Refresh folder list", "Actualiser la liste");
    AddText("loadingFolders", "Suche Ordner mit Maps ...", "Looking for folders with maps ...", "Recherche des dossiers avec des maps ...");
    AddText("gameLang", "Erkannte Spielsprache: ", "Detected game language: ", "Langue du jeu détectée : ");
    AddText("subfolders", "mit Unterordnern", "include subfolders", "avec sous-dossiers");
    AddText("scan", "Ordner einlesen", "Scan folder", "Lire le dossier");
    AddText("followEditor", "Ordner der im Editor geöffneten Map übernehmen", "Use the folder of the map open in the editor", "Utiliser le dossier de la map ouverte dans l'éditeur");
    AddText("editorFolder", "Im Editor offen: ", "Open in editor: ", "Ouvert dans l'éditeur : ");
    AddText("useEditorFolder", "Diesen Ordner nehmen", "Use this folder", "Utiliser ce dossier");
    AddText("skipExisting", "Maps überspringen, die schon bei Nadeo liegen", "Skip maps that are already on Nadeo", "Ignorer les maps déjà chez Nadeo");
    AddText("onlyReady", "Nur fertige Maps hochladen (validiert und spielbar gespeichert)", "Only upload finished maps (validated and saved as playable)", "N'envoyer que les maps prêtes (validées et enregistrées jouables)");
    AddText("delay", "Pause zwischen Uploads (ms)", "Delay between uploads (ms)", "Pause entre les envois (ms)");
    AddText("language", "Sprache", "Language", "Langue");
    AddText("langAuto", "Automatisch (Spielsprache)", "Automatic (game language)", "Automatique (langue du jeu)");
    AddText("uploadAll", "Hochladen", "Upload", "Envoyer");
    AddText("stop", "Anhalten", "Stop", "Arrêter");
    AddText("stopping", "hält nach der aktuellen Map an ...", "stopping after the current map ...", "arrêt après la map en cours ...");
    AddText("filter", "Anzeigen", "Show", "Afficher");
    AddText("filterAll", "Alle Maps", "All maps", "Toutes les maps");
    AddText("filterReady", "Nur fertige", "Only finished", "Seulement prêtes");
    AddText("filterWork", "Nur die mit Arbeit", "Only those needing work", "Seulement à traiter");
    AddText("colFile", "Datei", "File", "Fichier");
    AddText("colCheck", "Prüfung", "Check", "Vérification");
    AddText("colTime", "Author-Zeit", "Author time", "Temps auteur");
    AddText("colStatus", "Upload", "Upload", "Envoi");
    AddText("colAction", "", "", "");
    AddText("openEditor", "Im Editor öffnen", "Open in editor", "Ouvrir dans l'éditeur");
    AddText("openEditorHint", "Zum Öffnen erst den Editor bzw. die Map verlassen.", "Leave the editor or map first to open another map.", "Quittez d'abord l'éditeur ou la map.");
    AddText("chkReady", "fertig", "finished", "prête");
    AddText("chkValidate", "muss validiert werden", "needs validation", "à valider");
    AddText("chkSave", "validiert, muss im Editor gespeichert werden", "validated, must be saved in the editor", "validée, à enregistrer dans l'éditeur");
    AddText("chkUnreadable", "nicht lesbar", "unreadable", "illisible");
    AddText("summary", "{0} Maps: {1} fertig, {2} müssen validiert werden, {3} müssen gespeichert werden, {4} nicht lesbar", "{0} maps: {1} finished, {2} need validation, {3} must be saved, {4} unreadable", "{0} maps : {1} prêtes, {2} à valider, {3} à enregistrer, {4} illisibles");
    AddText("help", "Validieren: Map im Editor öffnen, mit dem Auto durchfahren, speichern. Danach wird der Ordner beim Verlassen des Editors neu eingelesen.", "To validate: open the map in the editor, drive it, save it. The folder is rescanned when you leave the editor.", "Pour valider : ouvrez la map dans l'éditeur, roulez-la, enregistrez. Le dossier est relu en quittant l'éditeur.");
    AddText("stPending", "wartet", "waiting", "en attente");
    AddText("stSkipped", "übersprungen", "skipped", "ignorée");
    AddText("stChecking", "prüfe ...", "checking ...", "vérification ...");
    AddText("stUploading", "lade hoch ...", "uploading ...", "envoi ...");
    AddText("stUploaded", "hochgeladen", "uploaded", "envoyée");
    AddText("stOnline", "schon online", "already online", "déjà en ligne");
    AddText("stFailed", "Fehler: ", "Error: ", "Erreur : ");
    AddText("noFolder", "Kein Ordner gewählt.", "No folder selected.", "Aucun dossier choisi.");
    AddText("folderMissing", "Ordner nicht gefunden: ", "Folder not found: ", "Dossier introuvable : ");
    AddText("reading", "Lese ", "Reading ", "Lecture de ");
    AddText("noPermission", "Dein Account darf keine Maps hochladen (Club-Zugang nötig).", "Your account may not upload maps (Club access required).", "Votre compte ne peut pas envoyer de maps (accès Club requis).");
    AddText("needMenu", "Bitte im Hauptmenü starten, nicht im Editor oder auf einer Map.", "Please start from the main menu, not from the editor or a map.", "Veuillez lancer depuis le menu principal, pas depuis l'éditeur ou une map.");
    AddText("menuLost", "Abgebrochen: Spiel-Menü nicht mehr erreichbar.", "Aborted: game menu no longer reachable.", "Interrompu : menu du jeu inaccessible.");
    AddText("refreshing", "Spiel liest den Maps-Ordner neu ein ...", "Game is re-reading the Maps folder ...", "Le jeu relit le dossier Maps ...");
    AddText("nothingReady", "Keine fertige Map zum Hochladen.", "No finished map to upload.", "Aucune map prête à envoyer.");
    AddText("done", "Fertig: ", "Done: ", "Terminé : ");
    AddText("stopped", "Angehalten: ", "Stopped: ", "Arrêté : ");
    AddText("result", "{0} hochgeladen, {1} waren schon online, {2} übersprungen, {3} Fehler.", "{0} uploaded, {1} were already online, {2} skipped, {3} errors.", "{0} envoyées, {1} déjà en ligne, {2} ignorées, {3} erreurs.");
    AddText("start", "Ordner wählen und einlesen.", "Choose a folder and scan it.", "Choisissez un dossier et lisez-le.");
}

string F(const string &in s, const string &in a0, const string &in a1 = "", const string &in a2 = "", const string &in a3 = "", const string &in a4 = "") {
    return s.Replace("{0}", a0).Replace("{1}", a1).Replace("{2}", a2).Replace("{3}", a3).Replace("{4}", a4);
}

string ReadGameLanguage() {
    auto app = cast<CGameManiaPlanet>(GetApp());
    if (app is null || app.MenuManager is null) return "";
    auto cma = app.MenuManager.MenuCustom_CurrentManiaApp;
    if (cma is null || cma.LocalUser is null) return "";
    string lang = cma.LocalUser.Language;
    return lang;
}

void UpdateLanguage() {
    if (S_Language == 1) { g_Lang = 0; return; }
    if (S_Language == 2) { g_Lang = 1; return; }
    if (S_Language == 3) { g_Lang = 2; return; }
    string l = g_GameLanguage.ToLower();
    if (l.StartsWith("de") || l.StartsWith("ger")) g_Lang = 0;
    else if (l.StartsWith("fr")) g_Lang = 2;
    else g_Lang = 1;
}

// ------------------------------------------------------------------ Maps

enum Check {
    Ready,
    NeedsValidation,
    NeedsSave,
    Unreadable
}

enum UpState {
    Pending,
    Skipped,
    Checking,
    Uploading,
    Uploaded,
    AlreadyOnline,
    Failed
}

class MapEntry {
    string path;
    string relPath;
    string fileName;
    string uid;
    int authorTime = -1;
    Check check = Check::Unreadable;
    UpState state = UpState::Pending;
    string message;
}

array<MapEntry@> g_Maps;
bool g_Running = false;
bool g_Scanning = false;
bool g_StopRequested = false;
string g_Status = "";
string g_ScannedFolder = "";
int g_Done = 0;
int g_Total = 0;
int g_Uploaded = 0;
int g_Existing = 0;
int g_Skipped = 0;
int g_Failed = 0;
int g_CntReady = 0;
int g_CntValidate = 0;
int g_CntSave = 0;
int g_CntUnreadable = 0;

string g_EditorFolder = "";
string g_EditorRaw = "";
bool g_WasInEditor = false;

uint ReadIdSkip(MemoryBuffer@ buf) {
    uint v = buf.ReadUInt32();
    if (v != 0xFFFFFFFF && (v & 0xC0000000) != 0 && (v & 0x3FFFFFFF) == 0) {
        uint len = buf.ReadUInt32();
        if (len > 1024) throw("bad id");
        buf.Seek(buf.GetPosition() + len);
    }
    return v;
}

string XmlAttr(const string &in xml, const string &in name) {
    string key = " " + name + "=\"";
    int i = xml.IndexOf(key);
    if (i < 0) return "";
    int start = i + key.Length;
    int end = xml.SubStr(start).IndexOf("\"");
    if (end < 0) return "";
    return xml.SubStr(start, end);
}

// Liest UID, Map-Typ und Validierung aus dem Kopf einer .Map.Gbx-Datei.
void ReadMapHeader(MapEntry@ e) {
    IO::File f(e.path, IO::FileMode::Read);
    uint64 size = f.Size();
    uint64 toRead = size;
    if (toRead > 65536) toRead = 65536;
    if (toRead < 64) {
        f.Close();
        return;
    }
    MemoryBuffer@ buf = f.Read(toRead);
    f.Close();

    if (buf.ReadUInt8() != 0x47 || buf.ReadUInt8() != 0x42 || buf.ReadUInt8() != 0x58) return; // "GBX"
    buf.Seek(9);
    if (buf.ReadUInt32() != 0x03043000) return;
    buf.ReadUInt32(); // Groesse der Kopfdaten
    uint numChunks = buf.ReadUInt32();
    if (numChunks == 0 || numChunks > 64) return;

    uint offset = 21 + numChunks * 8;
    uint off3 = 0;
    uint off5 = 0;
    for (uint i = 0; i < numChunks; i++) {
        uint id = buf.ReadUInt32();
        uint sz = buf.ReadUInt32() & 0x7FFFFFFF;
        if (id == 0x03043003 && off3 == 0) off3 = offset;
        if (id == 0x03043005 && off5 == 0) off5 = offset;
        offset += sz;
    }
    if (off3 == 0 || uint64(off3) + 64 > toRead) return;

    // Kopf-Chunk 003: UID, Name, Map-Typ
    buf.Seek(off3 + 1);
    if (buf.ReadUInt32() != 3) return;
    uint flags = buf.ReadUInt32();
    if ((flags & 0xC0000000) == 0 || (flags & 0x3FFFFFFF) != 0) return;
    uint uidLen = buf.ReadUInt32();
    if (uidLen == 0 || uidLen > 64) return;
    e.uid = buf.ReadString(uidLen);
    ReadIdSkip(buf); // Collection
    ReadIdSkip(buf); // Author
    uint nameLen = buf.ReadUInt32();
    if (nameLen > 4096) return;
    buf.Seek(buf.GetPosition() + nameLen);
    uint8 kind = buf.ReadUInt8();

    // Kopf-Chunk 005: XML mit Validierung und Zeiten
    bool validated = false;
    if (off5 != 0 && uint64(off5) + 4 < toRead) {
        buf.Seek(off5);
        uint xmlLen = buf.ReadUInt32();
        if (xmlLen > 0 && uint64(off5) + 4 + xmlLen <= toRead) {
            string xml = buf.ReadString(xmlLen);
            string at = XmlAttr(xml, "authortime");
            if (at.Length > 0) e.authorTime = Text::ParseInt(at);
            validated = XmlAttr(xml, "validated") == "1" && e.authorTime > 0;
        }
    }

    if (!validated) e.check = Check::NeedsValidation;
    else if (kind != 8) e.check = Check::NeedsSave;
    else e.check = Check::Ready;
}

void Recount() {
    g_CntReady = 0;
    g_CntValidate = 0;
    g_CntSave = 0;
    g_CntUnreadable = 0;
    for (uint i = 0; i < g_Maps.Length; i++) {
        switch (g_Maps[i].check) {
            case Check::Ready: g_CntReady++; break;
            case Check::NeedsValidation: g_CntValidate++; break;
            case Check::NeedsSave: g_CntSave++; break;
            default: g_CntUnreadable++; break;
        }
    }
}

string NormFolder(const string &in s) {
    string r = s.Replace("\\", "/");
    while (r.StartsWith("/")) r = r.SubStr(1);
    while (r.EndsWith("/")) r = r.SubStr(0, r.Length - 1);
    return r;
}

void ScanFolder() {
    if (g_Running || g_Scanning) return;
    g_Scanning = true;
    g_Maps.Resize(0);
    g_Done = 0;
    g_Total = 0;
    Recount();

    string rel = NormFolder(S_Folder);
    string folder = IO::FromUserGameFolder("Maps/" + rel);
    if (rel.Length == 0) folder = IO::FromUserGameFolder("Maps");
    if (!IO::FolderExists(folder)) {
        g_Status = "\\$f66" + T("folderMissing") + folder;
        g_Scanning = false;
        return;
    }
    g_Status = T("reading") + folder + " ...";
    yield();

    string mapsRoot = IO::FromUserGameFolder("Maps/").Replace("\\", "/");
    array<string>@ files = IO::IndexFolder(folder, S_Recursive);
    for (uint i = 0; i < files.Length; i++) {
        string p = files[i];
        if (!p.ToLower().EndsWith(".map.gbx")) continue;
        MapEntry@ e = MapEntry();
        e.path = p;
        e.fileName = Path::GetFileName(p);
        string norm = p.Replace("\\", "/");
        if (norm.ToLower().StartsWith(mapsRoot.ToLower())) e.relPath = norm.SubStr(mapsRoot.Length);
        else e.relPath = (rel.Length > 0 ? rel + "/" : "") + e.fileName;
        try {
            ReadMapHeader(e);
        } catch {
            e.uid = "";
        }
        if (e.uid.Length == 0) e.check = Check::Unreadable;
        g_Maps.InsertLast(e);
        if (i % 20 == 0) yield();
    }
    g_ScannedFolder = rel;
    Recount();
    g_Status = "";
    g_Scanning = false;
}

// ------------------------------------------------------------------ Ordnerliste

array<string> g_Folders;      // relativ zu Maps, "" = Hauptordner
array<int> g_FolderCounts;
bool g_LoadingFolders = false;

void LoadFolders() {
    if (g_LoadingFolders) return;
    g_LoadingFolders = true;
    string mapsRoot = IO::FromUserGameFolder("Maps/").Replace("\\", "/");
    dictionary counts;
    array<string> names;
    array<string>@ files = IO::IndexFolder(mapsRoot, true);
    for (uint i = 0; i < files.Length; i++) {
        string norm = files[i].Replace("\\", "/");
        if (!norm.ToLower().EndsWith(".map.gbx")) continue;
        string rel = norm.ToLower().StartsWith(mapsRoot.ToLower()) ? norm.SubStr(mapsRoot.Length) : norm;
        string folder = "";
        for (int k = int(rel.Length) - 1; k >= 0; k--) {
            if (rel.SubStr(k, 1) == "/") { folder = rel.SubStr(0, k); break; }
        }
        int c = 0;
        if (!counts.Get(folder, c)) names.InsertLast(folder);
        counts.Set(folder, c + 1);
        if (i % 200 == 0) yield();
    }
    names.SortAsc();
    g_Folders.Resize(0);
    g_FolderCounts.Resize(0);
    for (uint i = 0; i < names.Length; i++) {
        int c = 0;
        counts.Get(names[i], c);
        g_Folders.InsertLast(names[i]);
        g_FolderCounts.InsertLast(c);
    }
    g_LoadingFolders = false;
}

string FolderLabel(const string &in f) {
    string name = f.Length > 0 ? f : T("rootFolder");
    for (uint i = 0; i < g_Folders.Length; i++) {
        if (g_Folders[i] == f) return name + "  (" + tostring(g_FolderCounts[i]) + ")";
    }
    return name;
}

void SelectFolder(const string &in f) {
    S_Folder = f;
    startnew(ScanFolder);
}

// ------------------------------------------------------------------ Editor erkennen

string FolderFromMapInfo(const string &in fileName, const string &in path) {
    string mapsRoot = IO::FromUserGameFolder("Maps/").Replace("\\", "/").ToLower();
    string cand = fileName.Replace("\\", "/");
    if (cand.Length == 0) cand = path.Replace("\\", "/");
    if (cand.Length == 0) return "";
    if (cand.ToLower().StartsWith(mapsRoot)) cand = cand.SubStr(mapsRoot.Length);
    else {
        int i = cand.ToLower().IndexOf("/maps/");
        if (cand.Length > 2 && cand.SubStr(1, 1) == ":" && i >= 0) cand = cand.SubStr(i + 6);
    }
    // Dateiname abschneiden
    if (cand.ToLower().EndsWith(".gbx")) {
        int slash = -1;
        for (int k = int(cand.Length) - 1; k >= 0; k--) {
            if (cand.SubStr(k, 1) == "/") { slash = k; break; }
        }
        cand = slash >= 0 ? cand.SubStr(0, slash) : "";
    }
    return NormFolder(cand);
}

void CheckEditor() {
    auto app = GetApp();
    bool inEditor = app.Editor !is null;
    if (inEditor && app.RootMap !is null) {
        string fn = app.RootMap.MapInfo.FileName;
        string pa = app.RootMap.MapInfo.Path;
        g_EditorRaw = fn.Length > 0 ? fn : pa;
        string folder = FolderFromMapInfo(fn, pa);
        if (g_EditorRaw.Length > 0) {
            g_EditorFolder = folder;
            if (S_FollowEditor && !g_Running && !g_Scanning && NormFolder(S_Folder) != folder) {
                S_Folder = folder;
                startnew(ScanFolder);
            }
        }
    }
    // Editor verlassen -> neu einlesen, damit frisch validierte Maps erkannt werden
    if (g_WasInEditor && !inEditor && !g_Running && !g_Scanning) {
        startnew(ScanFolder);
        startnew(LoadFolders);
    }
    g_WasInEditor = inEditor;
}

// ------------------------------------------------------------------ Hochladen

CGameDataFileManagerScript@ GetDfm() {
    auto app = cast<CGameManiaPlanet>(GetApp());
    if (app is null || app.MenuManager is null) return null;
    auto cma = app.MenuManager.MenuCustom_CurrentManiaApp;
    if (cma is null) return null;
    return cma.DataFileMgr;
}

bool GetUserId(MwId &out userId) {
    auto app = cast<CGameManiaPlanet>(GetApp());
    if (app is null || app.MenuManager is null) return false;
    auto cma = app.MenuManager.MenuCustom_CurrentManiaApp;
    if (cma is null || cma.UserMgr is null || cma.UserMgr.Users.Length < 1) return false;
    userId = cma.UserMgr.Users[0].Id;
    return true;
}

void Finish(const string &in prefix) {
    g_Status = prefix + F(T("result"), tostring(g_Uploaded), tostring(g_Existing), tostring(g_Skipped), tostring(g_Failed));
    g_Running = false;
    g_StopRequested = false;
}

void UploadAll() {
    if (g_Running || g_Scanning || g_Maps.Length == 0) return;
    if (!Permissions::CreateAndUploadMap()) {
        g_Status = "\\$f66" + T("noPermission");
        return;
    }
    auto app = GetApp();
    if (app.Editor !is null || app.CurrentPlayground !is null) {
        g_Status = "\\$f66" + T("needMenu");
        return;
    }
    MwId userId;
    if (GetDfm() is null || !GetUserId(userId)) {
        g_Status = "\\$f66" + T("needMenu");
        return;
    }

    g_Running = true;
    g_StopRequested = false;
    g_Done = 0;
    g_Uploaded = 0;
    g_Existing = 0;
    g_Skipped = 0;
    g_Failed = 0;

    // Was soll hochgeladen werden?
    array<MapEntry@> todo;
    for (uint i = 0; i < g_Maps.Length; i++) {
        MapEntry@ e = g_Maps[i];
        if (e.state == UpState::Uploaded || e.state == UpState::AlreadyOnline) continue;
        if (e.check == Check::Unreadable || (S_OnlyReady && e.check != Check::Ready)) {
            e.state = UpState::Skipped;
            g_Skipped++;
            continue;
        }
        e.state = UpState::Pending;
        todo.InsertLast(e);
    }
    g_Total = todo.Length;
    if (todo.Length == 0) {
        Finish(T("nothingReady") + " ");
        return;
    }

    g_Status = T("refreshing");
    GetDfm().Map_RefreshFromDisk();
    sleep(3000);

    for (uint i = 0; i < todo.Length; i++) {
        if (g_StopRequested) break;
        MapEntry@ e = todo[i];
        auto dfm = GetDfm();
        if (dfm is null || !GetUserId(userId)) {
            Finish("\\$f66" + T("menuLost") + " ");
            return;
        }
        g_Status = "(" + tostring(i + 1) + "/" + tostring(todo.Length) + ") " + e.fileName;

        if (S_SkipExisting) {
            e.state = UpState::Checking;
            auto getReq = dfm.Map_NadeoServices_GetFromUid(userId, e.uid);
            while (getReq.IsProcessing) yield();
            bool exists = getReq.HasSucceeded && getReq.Map !is null;
            dfm.TaskResult_Release(getReq.Id);
            if (exists) {
                e.state = UpState::AlreadyOnline;
                g_Existing++;
                g_Done++;
                sleep(200);
                continue;
            }
        }

        e.state = UpState::Uploading;
        auto reg = dfm.Map_NadeoServices_Register(userId, e.uid);
        while (reg.IsProcessing) yield();
        if (reg.HasSucceeded) {
            e.state = UpState::Uploaded;
            e.message = "";
            g_Uploaded++;
        } else {
            e.state = UpState::Failed;
            e.message = "" + reg.ErrorType + ", " + reg.ErrorCode + ", " + reg.ErrorDescription;
            g_Failed++;
            warn("Batch Map Upload: " + e.fileName + " (" + e.uid + "): " + e.message);
        }
        dfm.TaskResult_Release(reg.Id);
        g_Done++;
        sleep(S_DelayMs);
    }

    Finish(g_StopRequested ? T("stopped") : T("done"));
}

string g_EditPath = "";
void OpenInEditor() {
    if (!Permissions::OpenAdvancedMapEditor()) return;
    auto app = cast<CGameManiaPlanet>(GetApp());
    if (app.Editor !is null || app.CurrentPlayground !is null) return;
    string p = g_EditPath;
    app.BackToMainMenu();
    while (!app.ManiaTitleControlScriptAPI.IsReady) yield();
    yield();
    app.ManiaTitleControlScriptAPI.EditMap(p, "", "");
}

// ------------------------------------------------------------------ Oberflaeche

string FmtTime(int ms) {
    if (ms <= 0) return "";
    return Time::Format(ms);
}

string CheckText(MapEntry@ e) {
    switch (e.check) {
        case Check::Ready: return "\\$4c4" + T("chkReady");
        case Check::NeedsValidation: return "\\$fa4" + T("chkValidate");
        case Check::NeedsSave: return "\\$fd4" + T("chkSave");
    }
    return "\\$f66" + T("chkUnreadable");
}

string StateText(MapEntry@ e) {
    switch (e.state) {
        case UpState::Pending: return "";
        case UpState::Skipped: return "\\$888" + T("stSkipped");
        case UpState::Checking: return "\\$fd4" + T("stChecking");
        case UpState::Uploading: return "\\$fd4" + T("stUploading");
        case UpState::Uploaded: return "\\$4c4" + T("stUploaded");
        case UpState::AlreadyOnline: return "\\$8cf" + T("stOnline");
        case UpState::Failed: return "\\$f66" + T("stFailed") + e.message;
    }
    return "";
}

void RenderMenu() {
    if (UI::MenuItem("\\$4c4" + Icons::Upload + "\\$z " + T("title"), "", S_WindowOpen)) {
        S_WindowOpen = !S_WindowOpen;
    }
}

void RenderInterface() {
    if (!S_WindowOpen) return;
    UI::SetNextWindowSize(900, 600, UI::Cond::FirstUseEver);
    if (UI::Begin(Icons::Upload + " " + T("title") + "###BatchMapUpload", S_WindowOpen)) {
        bool idle = !g_Running && !g_Scanning;
        auto app = GetApp();
        bool inMenu = app.Editor is null && app.CurrentPlayground is null;

        // Sprache
        array<string> langNames = { T("langAuto"), "Deutsch", "English", "Français" };
        UI::SetNextItemWidth(220);
        if (UI::BeginCombo(T("language"), langNames[S_Language])) {
            for (int i = 0; i < 4; i++) {
                if (UI::Selectable(langNames[i], S_Language == i)) {
                    S_Language = i;
                    UpdateLanguage();
                }
            }
            UI::EndCombo();
        }
        UI::SameLine();
        UI::TextDisabled(T("gameLang") + (g_GameLanguage.Length > 0 ? g_GameLanguage : "-"));

        // Ordner
        UI::Text(T("folderLabel"));
        if (idle) {
            string current = NormFolder(S_Folder);
            string preview = g_LoadingFolders ? T("loadingFolders") : (current.Length == 0 && g_ScannedFolder.Length == 0 && g_Maps.Length == 0 ? T("pickFolder") : FolderLabel(current));
            UI::SetNextItemWidth(360);
            if (UI::BeginCombo("##folder", preview, UI::ComboFlags::HeightLarge)) {
                for (uint i = 0; i < g_Folders.Length; i++) {
                    string label = (g_Folders[i].Length > 0 ? g_Folders[i] : T("rootFolder")) + "  (" + tostring(g_FolderCounts[i]) + ")";
                    if (UI::Selectable(label + "##f" + tostring(i), g_Folders[i] == current)) SelectFolder(g_Folders[i]);
                }
                UI::EndCombo();
            }
            UI::SameLine();
            if (UI::Button(Icons::Refresh + "##reloadFolders")) startnew(LoadFolders);
            if (UI::IsItemHovered()) UI::SetTooltip(T("refreshFolders"));
            UI::SameLine();
            S_Recursive = UI::Checkbox(T("subfolders"), S_Recursive);
            UI::SameLine();
            if (UI::Button(Icons::Search + " " + T("scan"))) startnew(ScanFolder);
            S_FollowEditor = UI::Checkbox(T("followEditor"), S_FollowEditor);
            if (g_EditorRaw.Length > 0) {
                UI::TextDisabled(T("editorFolder") + (g_EditorFolder.Length > 0 ? g_EditorFolder : "Maps") + "   (" + g_EditorRaw + ")");
                if (!S_FollowEditor && NormFolder(S_Folder) != g_EditorFolder) {
                    UI::SameLine();
                    if (UI::Button(T("useEditorFolder"))) S_Folder = g_EditorFolder;
                }
            }
            S_SkipExisting = UI::Checkbox(T("skipExisting"), S_SkipExisting);
            S_OnlyReady = UI::Checkbox(T("onlyReady"), S_OnlyReady);
            UI::SetNextItemWidth(360);
            S_DelayMs = UI::SliderInt(T("delay"), S_DelayMs, 500, 10000);
        } else {
            UI::Text(S_Folder);
        }

        UI::Separator();

        if (g_Maps.Length > 0) {
            UI::Text(F(T("summary"), tostring(g_Maps.Length), tostring(g_CntReady), tostring(g_CntValidate), tostring(g_CntSave), tostring(g_CntUnreadable)));
            if (g_CntValidate + g_CntSave > 0) UI::TextWrapped("\\$aaa" + T("help"));
        }
        if (idle && g_Maps.Length > 0) {
            int n = S_OnlyReady ? g_CntReady : (g_CntReady + g_CntValidate + g_CntSave);
            if (UI::Button(Icons::Upload + " " + T("uploadAll") + " (" + tostring(n) + ")")) startnew(UploadAll);
            if (!inMenu) {
                UI::SameLine();
                UI::Text("\\$fa4" + T("needMenu"));
            }
        }
        if (g_Running) {
            if (UI::Button(Icons::Stop + " " + T("stop"))) g_StopRequested = true;
            if (g_StopRequested) {
                UI::SameLine();
                UI::Text(T("stopping"));
            }
        }
        string status = g_Status.Length > 0 ? g_Status : (g_Maps.Length == 0 ? T("start") : "");
        if (status.Length > 0) UI::Text(status);
        if (g_Running && g_Total > 0) {
            UI::ProgressBar(float(g_Done) / float(g_Total), vec2(-1, 0), tostring(g_Done) + " / " + tostring(g_Total));
        }

        if (g_Maps.Length > 0) {
            array<string> filterNames = { T("filterAll"), T("filterReady"), T("filterWork") };
            UI::SetNextItemWidth(220);
            if (UI::BeginCombo(T("filter"), filterNames[S_Filter])) {
                for (int i = 0; i < 3; i++) {
                    if (UI::Selectable(filterNames[i], S_Filter == i)) S_Filter = i;
                }
                UI::EndCombo();
            }
            if (!inMenu) {
                UI::SameLine();
                UI::TextDisabled(T("openEditorHint"));
            }

            if (UI::BeginTable("bulkmaps", 5, UI::TableFlags::RowBg | UI::TableFlags::ScrollY | UI::TableFlags::Resizable)) {
                UI::TableSetupScrollFreeze(0, 1);
                UI::TableSetupColumn(T("colFile"), UI::TableColumnFlags::WidthStretch, 3.0f);
                UI::TableSetupColumn(T("colTime"), UI::TableColumnFlags::WidthStretch, 1.0f);
                UI::TableSetupColumn(T("colCheck"), UI::TableColumnFlags::WidthStretch, 3.0f);
                UI::TableSetupColumn(T("colStatus"), UI::TableColumnFlags::WidthStretch, 2.5f);
                UI::TableSetupColumn("##action", UI::TableColumnFlags::WidthFixed, 130.0f);
                UI::TableHeadersRow();
                for (uint i = 0; i < g_Maps.Length; i++) {
                    MapEntry@ e = g_Maps[i];
                    if (S_Filter == 1 && e.check != Check::Ready) continue;
                    if (S_Filter == 2 && e.check == Check::Ready) continue;
                    UI::TableNextRow();
                    UI::TableNextColumn();
                    UI::Text(e.fileName);
                    UI::TableNextColumn();
                    UI::Text(FmtTime(e.authorTime));
                    UI::TableNextColumn();
                    UI::Text(CheckText(e));
                    UI::TableNextColumn();
                    UI::Text(StateText(e));
                    UI::TableNextColumn();
                    if (idle && inMenu && (e.check == Check::NeedsValidation || e.check == Check::NeedsSave)) {
                        if (UI::Button(Icons::Pencil + " " + T("openEditor") + "##ed" + tostring(i))) {
                            g_EditPath = e.relPath;
                            startnew(OpenInEditor);
                        }
                    }
                }
                UI::EndTable();
            }
        }
    }
    UI::End();
}

void Main() {
    InitTexts();
    UpdateLanguage();
    startnew(LoadFolders);
    if (S_Folder.Length > 0) startnew(ScanFolder);
    while (true) {
        if (S_Language == 0 && g_GameLanguage.Length == 0) {
            g_GameLanguage = ReadGameLanguage();
            if (g_GameLanguage.Length > 0) UpdateLanguage();
        }
        CheckEditor();
        sleep(500);
    }
}
