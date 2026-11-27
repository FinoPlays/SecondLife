# Setup

`Installer bauen.bat` baut **`SecondLife-Setup.exe`** (Windows). Ablauf und Voraussetzungen stehen in [docs/BAUEN.md](../docs/BAUEN.md), die Anleitung zum Bausatz in [LIESMICH.txt](LIESMICH.txt).

| Datei | Inhalt |
|---|---|
| `Setup.cs`, `setup.xaml` | das Setup-Programm (C# 5, wird mit dem `csc` von Windows gebaut) |
| `Installer bauen.ps1` / `.bat` | baut SecondLife.exe (falls das .NET SDK da ist), sammelt Converter/Items/Plugin, packt alles und baut das Setup |
| `Programm/` | Anleitungen (`LIESMICH.txt`, `README.txt`) und `SecondLife.exe.config`, die mit installiert werden |
| `logo.png`, `SecondLife.ico` | Logo und Icon des Setups |
