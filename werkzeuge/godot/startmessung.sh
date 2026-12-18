#!/bin/bash
# Umstieg Godot (GU-01 Frage 3a, GU-08 Punkt 3, Luecke L11): Start-Test des Godot-Spiels mit Messpunkten und Layoutpruefung der Tafel.
# 1) Runde wie aus der App mit Grafikweg-Messung (Godot startet sich dafuer selbst neu), Ende nach 8 s.
# 2) Messrunde (--startmessung): Platzwahl, Figur anlegen, 7 Tafelseiten mit Layoutpruefung, Tafel zu, Gehen hin und zurueck,
#    Innenraum betreten und verlassen; Bericht startmessung.txt (MESSPUNKT/BILDREIHE/FEHLER, STARTMESSUNG gruen|rot).
# 3) Gegenprobe (--startmessung-gegenprobe, Rahmen 200 Punkte schmaler): muss rot sein und "ragt ueber den Rand" finden.
# Grenzwerte gibt es noch keine (Entscheidung Nico mit den Messwerten); rot heute nur bei Haenger, fehlendem Wert oder Layout-Fund.
#   startmessung.sh <godot> <projektordner> <ausgabeordner>
set -uo pipefail
G=$1; p=$(realpath "$2"); aus=$(realpath -m "$3")
rm -rf "$aus"; mkdir -p "$aus"
runde() { # $1 Name, $2 Datenordner, weitere: Schalter
  local name=$1 d=$2; shift 2
  local a="$d/austausch/godot"; mkdir -p "$a"
  [ -f "$a/uebergabe.json" ] || printf '{"format":1,"stufe":"niedrig","datum":"2026-12-08","geraet":"PC","app_version":"starttest"}' > "$a/uebergabe.json"
  rm -f "$a/ende.txt" "$a/rueckgabe.json"
  local s=$SECONDS
  (cd "$p" && "$G" --path . --resolution 1280x720 -- --austausch "$a" "$@" >> "$aus/$name.log" 2>&1 &)
  while [ ! -f "$a/ende.txt" ] && [ $((SECONDS - s)) -lt 900 ]; do sleep 2; done
  echo "$name: $((SECONDS - s)) s, ende.txt $(test -f "$a/ende.txt" && echo da || echo FEHLT)"
  sleep 3; pkill -f "$G .*--resolution" || true   # nur das Spiel, nie dieses Skript
}
rm -f "$HOME/.local/share/godot/app_userdata/Fachinformatiker Lernplattform Spiel/renderer.cfg"
runde runde1 "$aus/daten" --ende-nach 8
runde messung "$aus/daten" --startmessung "$aus/startmessung.txt"
# Gegenprobe in eigenem Datenordner (leer, damit die Platzwahl wieder "Starten" zeigt), Grafikweg wie gemessen
mkdir -p "$aus/gegenprobe/austausch/godot"; cp "$aus/daten/austausch/godot/grafikweg.json" "$aus/daten/austausch/godot/"stadt_*.bin "$aus/gegenprobe/austausch/godot/" 2>/dev/null
runde gegenprobe "$aus/gegenprobe" --startmessung "$aus/gegenprobe.txt" --startmessung-gegenprobe
echo "== Messung"; cat "$aus/startmessung.txt" 2>/dev/null || echo "kein Bericht"
echo "== Gegenprobe (muss rot sein)"; grep -E "ragt ueber den Rand|^STARTMESSUNG" "$aus/gegenprobe.txt" 2>/dev/null | head -3
ok=1
grep -q "^STARTMESSUNG gruen" "$aus/startmessung.txt" 2>/dev/null || ok=0
grep -q "^STARTMESSUNG rot" "$aus/gegenprobe.txt" 2>/dev/null && grep -q "ragt ueber den Rand" "$aus/gegenprobe.txt" || ok=0
echo "ERGEBNIS: $([ $ok = 1 ] && echo gruen || echo rot)"
[ $ok = 1 ]
