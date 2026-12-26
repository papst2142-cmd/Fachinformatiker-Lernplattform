#!/usr/bin/env bash
# U1 Schritt 3 (Weisung EE-W31, Plan EE-13): gleicher Lernstand von der heutigen App und vom Godot-Programm geoeffnet ergibt eine
# bytegleiche Sicherung ("Sicherung erstellen", feste Zeit und festes Geraet: Zustand.SicherungsProbe), und Lernstand-Datei und
# einstellungen.json sind danach bei beiden gleich. Gegenprobe: eine Antwort mehr im Lernstand des Godot-Laufs MUSS eine andere
# Sicherung ergeben (sonst prueft die Probe nichts).
#   sicherung_probe.sh <godot-programm|godot:projekt> <app-programm> <ausgabeordner>
# Beispiel: sicherung_probe.sh ausgabe/u1/linux/Spiel src/Lernplattform.Desktop/bin/Release/net10.0/Lernplattform aus
set -euo pipefail
GODOT=$1; APP=$2; AUS=$(realpath -m "$3")
WURZEL=$(cd "$(dirname "$0")/../.." && pwd)
rm -rf "$AUS"; mkdir -p "$AUS"
if [[ "$GODOT" == godot:* ]]; then AUFRUF=(godot --path "${GODOT#godot:}" --rendering-driver opengl3 --fixed-fps 60 res://Lernen/LernStart.tscn)
else AUFRUF=("$GODOT" --rendering-driver opengl3 --fixed-fps 60); fi

vorbereiten() {   # <ordner>: Testlernstand und Einstellungen mit Werten (Farbwelt, Schrift, Tagesziel)
  mkdir -p "$1"
  cp "$WURZEL/tests/Vergleich/testdaten.db" "$1/lernplattform.db"
  printf '%s' '{"darstellung": "dunkel", "schriftgroesse": "gross", "daily_goal": 25}' > "$1/einstellungen.json"
}
godot_lauf() {    # <ordner> <sicherung>
  LERNPLATTFORM_DATEN="$1" LERNPLATTFORM_TON=aus LERNPLATTFORM_SICHERUNG_PROBE="$2" timeout 300 "${AUFRUF[@]}" > "$1.log" 2>&1 || true
  grep -a "^LERNPROGRAMM" "$1.log" || true
}
app_lauf() {      # <ordner> <sicherung>
  LERNPLATTFORM_DATEN="$1" LERNPLATTFORM_TON=aus LERNPLATTFORM_MESSUNG_AUTO=1 LERNPLATTFORM_SICHERUNG_PROBE="$2" timeout 300 "$APP" > "$1.log" 2>&1 || true
}
fehler=0
vorbereiten "$AUS/app"; vorbereiten "$AUS/godot"; vorbereiten "$AUS/gegen"
python3 -I - "$AUS/gegen/lernplattform.db" <<'P'
import sqlite3, sys
c = sqlite3.connect(sys.argv[1]); c.execute("insert into quiz_answers (timestamp, utc_offset, category, question, correct) select timestamp, utc_offset, category, question || ' (Gegenprobe)', correct from quiz_answers limit 1"); c.commit(); c.close()
P
app_lauf "$AUS/app" "$AUS/app.sicherung"
godot_lauf "$AUS/godot" "$AUS/godot.sicherung"
godot_lauf "$AUS/gegen" "$AUS/gegen.sicherung"
for f in app godot gegen; do
  if [ -s "$AUS/$f.sicherung" ]; then echo "SICHERUNG $f $(wc -c < "$AUS/$f.sicherung") Bytes $(sha256sum "$AUS/$f.sicherung" | cut -c1-16)"
  else echo "FEHLER: keine Sicherung von $f (Protokoll $AUS/$f.log)"; tail -20 "$AUS/$f.log" || true; fehler=1; fi
done
if [ "$fehler" = 0 ]; then
  if cmp -s "$AUS/app.sicherung" "$AUS/godot.sicherung"; then echo "GLEICH Sicherung App = Godot"; else echo "FEHLER: Sicherung App und Godot verschieden"; fehler=1; fi
  echo "INHALTE app   $(cat "$AUS/app.sicherung.inhalte" | cut -c1-120)"
  echo "INHALTE godot $(cat "$AUS/godot.sicherung.inhalte" | cut -c1-120)"
  if cmp -s "$AUS/app.sicherung.inhalte" "$AUS/godot.sicherung.inhalte" && ! grep -q "keine Inhalte" "$AUS/app.sicherung.inhalte"; then echo "GLEICH Inhalte App = Godot"
  else echo "FEHLER: geladene Inhalte verschieden oder keine"; fehler=1; fi
  for d in lernplattform.db einstellungen.json; do
    if cmp -s "$AUS/app/$d" "$AUS/godot/$d"; then echo "GLEICH $d App = Godot"; else echo "FEHLER: $d nach dem Start verschieden"; fehler=1; fi
  done
  if cmp -s "$AUS/godot.sicherung" "$AUS/gegen.sicherung"; then echo "FEHLER: Gegenprobe gleich (eine Antwort mehr muss eine andere Sicherung ergeben)"; fehler=1
  else echo "GEGENPROBE verschieden (gut)"; fi
fi
[ "$fehler" = 0 ] && echo "SICHERUNGSPROBE gruen" || echo "SICHERUNGSPROBE rot"
exit "$fehler"
