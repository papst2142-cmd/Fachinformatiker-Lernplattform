# Arkade: Mech-Spiel "Schweiss, Stahl und Mechs" (Reihe MX)
Reines Godot-4.8-Projekt (GDScript), Stand Testprogramm 1b (MX-5b). Einzelprojekt, nicht in die Lernplattform eingebunden.
- Inhalt: Werkstatt, Scout, Bastion, Titan, vier Unterteile, drei Kaempfe, Sicht per Taste, Bestenliste.
- Regeln und Werte: `daten.gd`; Mech: `bau.gd`, `mechbau.gd`, `chassis.gd`, `entwurf.gd`, `mech.gd`; Kampf: `kampf.gd`, `ki.gd`, `bot.gd`, `arena.gd`, `eff.gd`; Anzeige: `hud.gd`, `cockpit.gd`, `stil.gd`, `menue.gd`; Werkstatt: `hangar.gd`; Spielstand: `stand.gd`.
- Werkzeuge in `werkzeug/`: `einrichten.sh` (neuer Container), `chk.sh` (uebersetzen), `pruefen.sh` (alle Pruefungen, je mit Gegenprobe), `g.sh <probe>` und `r3.sh <szene>` (Bilder), `export.sh <nummer>` (Windows-ZIP), `wine.sh <nummer>` (Windows-Fassung starten, spielen, beenden).
- Kamera: Masse in `Kampf.KAM`, ausgemessen mit `sichttest <bauten> [wert=zahl] [irre]`, geprueft mit `pruefen.sh sicht sicht2 sichtalt`.
- Proben: Kopf von `probe.gd`; Bildszenen: `bilder3.gd` (modular: `umbau`, Griffe: `griff`).
- Lizenzen: `LIZENZEN.txt` und `schrift/OFL.txt`, liegen auch der ZIP bei. Klaenge erzeugt `werkzeug/klang.py`.
