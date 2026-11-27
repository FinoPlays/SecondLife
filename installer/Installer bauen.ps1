# Baut SecondLife-Setup.exe: eine einzelne Datei, die alles enthaelt.
# SecondLife.exe liegt fertig gebaut im Ordner "Programm". Hier wird nur das Setup gebaut,
# mit dem C#-Compiler, der bei Windows dabei ist (.NET Framework 4.x mit WPF).
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'
$wpf = Join-Path $fw 'WPF'
$log = Join-Path $here 'build.log'
if (Test-Path $log) { Remove-Item $log -Force }
$progDir = Join-Path $here 'Programm'

function Fail([string]$msg) { Write-Host ''; Write-Host $msg -ForegroundColor Red; exit 1 }
function Compile([string[]]$cscArgs, [string]$what) {
    Write-Host "Baue $what ..."
    $out = & $csc $cscArgs 2>&1
    $out | Out-File -FilePath $log -Append -Encoding UTF8
    if ($LASTEXITCODE -ne 0) { $out | ForEach-Object { Write-Host $_ }; Fail "$what konnte nicht gebaut werden. Die Meldungen stehen in build.log." }
}

if (-not (Test-Path $csc)) { Fail "Der C#-Compiler von Windows wurde nicht gefunden: $csc" }
if (-not (Test-Path (Join-Path $wpf 'PresentationFramework.dll'))) { Fail "WPF wurde nicht gefunden: $wpf" }
# SecondLife.exe: liegt fertig in "Programm" - oder wird im GitHub-Repo aus ..\src gebaut (braucht das .NET SDK)
$exeDst = Join-Path $progDir 'SecondLife.exe'
$proj = Join-Path (Split-Path -Parent $here) 'src\SecondLife\SecondLife.csproj'
if ((Test-Path $proj) -and (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host 'Baue SecondLife.exe aus dem Quellcode ...'
    & dotnet build $proj -c Release --nologo -v q | Out-File -FilePath $log -Append -Encoding UTF8
    if ($LASTEXITCODE -ne 0) { Fail 'SecondLife.exe konnte nicht gebaut werden. Die Meldungen stehen in build.log.' }
    Copy-Item (Join-Path (Split-Path -Parent $proj) 'bin\Release\net48\SecondLife.exe') $exeDst -Force
}
foreach ($f in @('Setup.cs', 'setup.xaml', 'logo.png', 'Programm\SecondLife.exe')) {
    if (-not (Test-Path (Join-Path $here $f))) { Fail "Datei fehlt: $f" }
}

# Den Ordner "Dateien" von Second Lap suchen (Nations Converter, NC2-Items, Plugin ...)
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$ProgressPreference = 'SilentlyContinue'
$candidates = @(
    (Join-Path $here 'Dateien'),
    (Join-Path (Split-Path -Parent $here) 'Second Lap Installer bauen\Dateien'),
    (Join-Path $env:USERPROFILE 'Desktop\SecondLap-1.2-Installer-bauen\Second Lap Installer bauen\Dateien'),
    (Join-Path $env:LOCALAPPDATA 'Programs\Second Life'),
    (Join-Path $env:LOCALAPPDATA 'Programs\Second Lap')
)
foreach ($k in @('SecondLife', 'SecondLap', 'NC-TMX')) {
    try {
        $loc = (Get-ItemProperty -Path ('HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\' + $k) -ErrorAction Stop).InstallLocation
        if ($loc) { $candidates += $loc }
    } catch { }
}
$payloadDir = $null
foreach ($c in $candidates) { if ($c -and (Test-Path (Join-Path $c 'NationsConverterCLI.exe'))) { $payloadDir = (Resolve-Path -LiteralPath $c).ProviderPath; break } }

# Nicht da? Dann den Nations Converter 2 direkt von GitHub holen (wie "Nach Updates suchen" in Second Lap)
$tmpNc = $null
if (-not $payloadDir) {
    Write-Host 'Kein Ordner "Dateien" gefunden - lade den Nations Converter 2 von GitHub ...'
    try {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        $hdr = @{ 'User-Agent' = 'SecondLife-Installer' }
        foreach ($repo in @('bigbang1112/nations-converter', 'bigbang1112-cz/nations-converter')) {
            if ($payloadDir) { break }
            try { $rels = Invoke-RestMethod -Uri ('https://api.github.com/repos/' + $repo + '/releases?per_page=10') -Headers $hdr -UseBasicParsing } catch { continue }
            foreach ($r in $rels) {
                if ($payloadDir) { break }
                foreach ($a in $r.assets) {
                    if ($a.name -like 'NationsConverterCLI-win-x64*.zip') {
                        Write-Host ('  ' + $r.tag_name + ': ' + $a.name + ' (' + [Math]::Round($a.size / 1MB, 1) + ' MB)')
                        $tmpNc = Join-Path $env:TEMP ('secondlife-nc2-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
                        New-Item -ItemType Directory -Path $tmpNc | Out-Null
                        $ncZip = Join-Path $tmpNc $a.name
                        Invoke-WebRequest -Uri $a.browser_download_url -OutFile $ncZip -Headers $hdr -UseBasicParsing
                        $x = Join-Path $tmpNc 'x'
                        [System.IO.Compression.ZipFile]::ExtractToDirectory($ncZip, $x)
                        $exe = Get-ChildItem -LiteralPath $x -Recurse -Filter 'NationsConverterCLI.exe' | Select-Object -First 1
                        if ($exe) { $payloadDir = $exe.DirectoryName }
                        break
                    }
                }
            }
        }
    } catch { Write-Host ('  Download fehlgeschlagen: ' + $_.Exception.Message) -ForegroundColor Yellow }
}

# Immer noch nichts? Dann selbst auswaehlen lassen
if (-not $payloadDir) {
    Add-Type -AssemblyName System.Windows.Forms
    $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
    $dlg.Description = 'Ordner mit NationsConverterCLI.exe waehlen (z. B. "Dateien" aus dem Second-Lap-Bausatz)'
    if ($dlg.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK -and (Test-Path (Join-Path $dlg.SelectedPath 'NationsConverterCLI.exe'))) { $payloadDir = $dlg.SelectedPath }
}
if (-not $payloadDir) {
    Fail ('Der Nations Converter (NationsConverterCLI.exe) wurde nicht gefunden. Gesucht in:' + [Environment]::NewLine + '  ' + (($candidates | Where-Object { $_ }) -join ([Environment]::NewLine + '  ')) + [Environment]::NewLine + 'und auf GitHub. Lege den Ordner "Dateien" von Second Lap neben dieses Skript und starte noch einmal.')
}

# Openplanet-Plugin: aus dem Quellordner oder aus deinem OpenplanetNext\Plugins
$pluginExtra = $null
if (-not (Test-Path (Join-Path $payloadDir 'Openplanet-Plugin\BatchMapUpload.op'))) {
    $op = Join-Path $env:USERPROFILE 'OpenplanetNext\Plugins\BatchMapUpload.op'
    $plugSrc = Join-Path (Split-Path -Parent $here) 'plugin\BatchMapUpload'
    if (Test-Path (Join-Path $plugSrc 'Main.as')) {
        # im GitHub-Repo: Plugin aus dem Quellcode packen (.op = Zip mit info.toml und Main.as)
        $op = Join-Path $env:TEMP 'secondlife-BatchMapUpload.op'
        if (Test-Path $op) { Remove-Item $op -Force }
        $oz = [System.IO.Compression.ZipFile]::Open($op, [System.IO.Compression.ZipArchiveMode]::Create)
        try { foreach ($f in @('info.toml', 'Main.as')) { [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($oz, (Join-Path $plugSrc $f), $f, [System.IO.Compression.CompressionLevel]::Optimal) } } finally { $oz.Dispose() }
        $pluginExtra = $op; Write-Host 'Openplanet-Plugin aus dem Quellcode gepackt.'
    }
    elseif (Test-Path $op) { $pluginExtra = $op; Write-Host 'Openplanet-Plugin aus OpenplanetNext\Plugins uebernommen.' }
    else { Write-Host 'Hinweis: Das Openplanet-Plugin "Batch Map Upload" wurde nicht gefunden und ist nicht im Setup.' -ForegroundColor Yellow }
}
Write-Host "Dateien: $payloadDir"

$refs = @(
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Xml.dll', '/r:System.Xaml.dll',
    '/r:System.Windows.Forms.dll', '/r:System.Web.Extensions.dll',
    '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll',
    ('/r:' + (Join-Path $wpf 'PresentationFramework.dll')),
    ('/r:' + (Join-Path $wpf 'PresentationCore.dll')),
    ('/r:' + (Join-Path $wpf 'WindowsBase.dll'))
)
$icon = @()
if (Test-Path (Join-Path $here 'SecondLife.ico')) { $icon = @('/win32icon:' + (Join-Path $here 'SecondLife.ico')) }

# 1) Programmdateien packen: alles aus "Dateien" ausser dem alten SecondLap.exe und persoenlichen Dateien,
#    dazu alles aus "Programm" (SecondLife.exe, Anleitungen; ersetzt gleichnamige Dateien aus "Dateien")
Write-Host 'Packe Programmdateien ...'
$zip = Join-Path $here 'payload.zip'
if (Test-Path $zip) { Remove-Item $zip -Force }
$own = @(Get-ChildItem -LiteralPath $progDir -File | ForEach-Object { $_.Name })
$skip = $own + @('SecondLap.exe', 'SecondLap.exe.config', 'NC-TMX.exe', 'NC-TMX.ps1', 'NC-TMX starten.bat', 'secondlap.settings.json', 'secondlap.names.json', 'secondlap.log', 'nc-tmx.settings.json', 'SecondLife.exe', 'SecondLife.exe.config', 'Deinstallieren.ps1', 'Deinstallieren.bat', 'build.log')
$fs = [System.IO.File]::Open($zip, [System.IO.FileMode]::Create)
$archive = New-Object System.IO.Compression.ZipArchive($fs, [System.IO.Compression.ZipArchiveMode]::Create)
$count = 0
try {
    $base = $payloadDir.TrimEnd('\') + '\'
    foreach ($item in (Get-ChildItem -LiteralPath $payloadDir -Recurse -Force)) {
        $rel = $item.FullName.Substring($base.Length)
        if ($item.PSIsContainer) {
            if (@(Get-ChildItem -LiteralPath $item.FullName -Force).Count -eq 0) { [void]$archive.CreateEntry($rel.Replace('\', '/') + '/') }
            continue
        }
        if ($rel -notmatch '\\' -and $skip -contains $item.Name) { continue }
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $item.FullName, $rel.Replace('\', '/'), [System.IO.Compression.CompressionLevel]::Optimal)
        $count++
    }
    if ($pluginExtra) { [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $pluginExtra, 'Openplanet-Plugin/BatchMapUpload.op', [System.IO.Compression.CompressionLevel]::Optimal); $count++ }
    foreach ($f in $own) {
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, (Join-Path $progDir $f), $f, [System.IO.Compression.CompressionLevel]::Optimal)
        $count++
    }
} finally { $archive.Dispose(); $fs.Dispose() }
Write-Host "  $count Dateien gepackt."

# 2) Setup.exe mit eingebetteter Zip
$setupExe = Join-Path $here 'SecondLife-Setup.exe'
if (Test-Path $setupExe) { Remove-Item $setupExe -Force }
$logoRes = '/resource:' + (Join-Path $here 'logo.png') + ',logo.png'
Compile (@('/nologo', '/codepage:65001', '/target:winexe', '/platform:anycpu', '/optimize+', ('/out:' + $setupExe), $logoRes, ('/resource:' + (Join-Path $here 'setup.xaml') + ',setup.xaml'), ('/resource:' + $zip + ',payload.zip')) + $icon + $refs + @((Join-Path $here 'Setup.cs'))) 'SecondLife-Setup.exe'
Remove-Item $zip -Force
if ($tmpNc) { Remove-Item -LiteralPath $tmpNc -Recurse -Force -ErrorAction SilentlyContinue }

$mb = [Math]::Round((Get-Item $setupExe).Length / 1MB, 1)
Write-Host ''
Write-Host "Fertig: SecondLife-Setup.exe ($mb MB)" -ForegroundColor Green
Write-Host 'Diese eine Datei reicht zum Installieren. Den Rest dieses Ordners brauchst du nur, um das Setup neu zu bauen.'
Start-Process explorer.exe -ArgumentList ('/select,"' + $setupExe + '"')
exit 0
