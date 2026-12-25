#!/bin/bash
# Weisung EE-W14 (Plan EE-7 Abschnitt 2 Punkt 3): baut die Arkade-Pakete aller Spiele der Arkade-Liste fuer die Auslieferung.
#   arkade_pakete.sh <zielordner>   -> <zielordner>/<kennung>/arkade.json und spiel.pck je Spiel aus ArkadeListe.Spiele
# Der Bau je Spiel ist der der Arkade-Grundlage (werkzeuge/arkade/arkade.sh vorbereiten, Godots --export-pack, paket.py); hier nur die
# Schleife ueber die Liste. Ein Paket enthaelt Texturen fuer PC und Handy (s3tc_bptc und etc2_astc), darum eins fuer alle Geraete.
# GODOT = Editor Godot 4.8 .NET (wie arkade.sh). Fehlt ein Spiel-Ordner oder schlaegt ein Bau fehl: Abbruch mit FEHLER.
set -euo pipefail
ZIEL=$(mkdir -p "${1:?Zielordner fehlt}" && cd "$1" && pwd)
WURZEL=$(cd "$(dirname "$0")/../.." && pwd)
GODOT=${GODOT:-$HOME/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64}
LISTE=$WURZEL/src/Lernplattform.Godot/src/Logik/ArkadeListe.cs
# macOS hat bash 3.2 (ohne mapfile, Lauf 1779 Mac rc 127): Kennungen als Wortliste; sie bestehen nur aus a-z, 0-9 und _
KENNUNGEN=$(grep -oE 'new\("arkade_[a-z0-9_]+"' "$LISTE" | cut -d'"' -f2 || true)
[ -n "$KENNUNGEN" ] || { echo "FEHLER: keine Spiele in $LISTE"; exit 1; }
for k in $KENNUNGEN; do
  s=$SECONDS
  A=$(mktemp -d)
  GODOT=$GODOT bash "$WURZEL/werkzeuge/arkade/arkade.sh" vorbereiten "$k" "$A"
  (cd "$A/projekt" && "$GODOT" --headless --path . --export-pack Linux "$A/roh.pck" > "$A/paket.log" 2>&1) || { tail -30 "$A/paket.log"; exit 1; }
  [ -s "$A/roh.pck" ] || { echo "FEHLER: Export des Pakets $k fehlt"; tail -30 "$A/paket.log"; exit 1; }
  rm -rf "${ZIEL:?}/$k"
  python3 -I "$WURZEL/werkzeuge/arkade/paket.py" "$A/roh.pck" "$WURZEL/arkade/$k/arkade.json" "$ZIEL/$k"
  [ -s "$ZIEL/$k/spiel.pck" ] && [ -s "$ZIEL/$k/arkade.json" ] || { echo "FEHLER: Paket $k unvollstaendig"; exit 1; }
  rm -rf "$A"
  echo "Arkade-Paket $k: $(du -k "$ZIEL/$k/spiel.pck" | cut -f1) KB in $((SECONDS - s)) s"
done
