# Messprobe Arkade-Pakete (Weisung GU-45bb/45bc, Meldung GU-87)

Nur Probe, kein Teil der App, kein Bau im Spiel. Zweig `claude/arkade-pakete-probe`, kein PR, keine CI.

- `wirt/` = die App-Seite (Godot 4.8 .NET, C#): laedt ein Paket (`.pck`) zur Laufzeit mit
  `ProjectSettings.LoadResourcePack(pfad, replaceFiles: false)`, prueft vorher SHA-256, startet die Szene und ruft `Spielen(600)`.
  `wirt/app/ArkadeLevel.cs` = Spiel-Code der App (Weg c).
- `paket_daten/` = Weg (c): Paket nur mit Daten (Szene, Level-JSON, Grafik, Ton); die Szene haengt das App-Skript
  `res://app/ArkadeLevel.cs` an (Kopie nur, damit Godot die Szene speichern/exportieren kann; im Paket landet kein Code).
- `paket_gd/` = Weg (b): Spielregeln als GDScript im Paket.
- `paket_cs/` = Weg (a) als Szene: C#-Skript, das die App nicht kennt.
- `regeln_rein/`, `regeln_dll/` = Weg (a) als DLL: reine C#-Regeln bzw. DLL mit Godot-Knoten.
- `marker.txt` liegt in App und Paketen mit verschiedenem Inhalt: zeigt, ob ein Paket Dateien der App ueberschreibt.

Ausfuehren: `bash bau.sh <Godot-mono-Editor> [arbeitsordner]` (baut alles in eine Arbeitskopie, Ergebnis je Fall als Zeile `ERGEBNIS: {...}`).
Ergebnis vom 24.12.2026 (Container, Linux-Export, ohne Grafikchip): `ergebnis_linux.txt`, je 5 Laeufe: `messung_linux.txt`.
Android: im Container nicht messbar (kein KVM fuer den Emulator); siehe Meldung GU-87.
