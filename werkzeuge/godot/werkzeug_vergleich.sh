#!/bin/bash
# S 0.82.0 (Weisung P12-959, Plan P456-03 Stufe W1): Bildvergleich Ansicht des Stadtbau-Werkzeugs in Godot gegen das Spiel.
# Beide zeigen nach der festen Liste werkzeuge/godot/werkzeug_vergleich.txt (die Blicke der Bilderprobe ohne Zug) dieselbe
# Stadt (aktive Fassung) mit derselben Kamera; das Spiel laeuft mit --nur-stadt (ohne Figur, Leute, Autos, Bus, Zug, Schilder
# und Bildversatz der Kopfzeile, Licht aus der Tabelle), das Werkzeug aus seinem Export (wie im Paket). Tor: jedes Bild
# 0 Bildpunkte verschieden, Gegenprobe (Werkzeug-Kamera 1 cm versetzt) weicht in jedem Bild ab (bilderprobe.py werkzeug).
#   werkzeug_vergleich.sh <godot> <ausgabeordner>     (Linux, unter Xvfb; das Spiel muss erzeugt, importiert und gebaut sein)
set -uo pipefail
G=$1; aus=$(realpath -m "$2")
WURZEL=$(cd "$(dirname "$0")/../.." && pwd)
liste="$WURZEL/werkzeuge/godot/werkzeug_vergleich.txt"
fassung=$(python3 -I -c "import json,sys; print(json.load(open(sys.argv[1]))['stadt1'])" "$WURZEL/inhalte_csharp/spiel/stadtbau/aktiv.json")
lauf="weihnachten_winter_mittel"
schalter=(--fest weihnachten --jahreszeit winter --stufe mittel)
rm -rf "$aus"; mkdir -p "$aus/spiel/$lauf" "$aus/werkzeug/$lauf" "$aus/gegen/$lauf" "$aus/leer"
GODOT="$G" bash "$WURZEL/werkzeuge/godot/export.sh" linux "$aus/ansicht" werkzeug || { echo "FEHLER: Export der Ansicht"; exit 1; }
rm -f "$HOME/.local/share/godot/app_userdata/Fachinformatiker Lernplattform Spiel/grafik.cfg" \
      "$HOME/.local/share/godot/app_userdata/Fachinformatiker Stadtbau Ansicht/grafik.cfg"
s=$SECONDS
(cd "$WURZEL/src/Lernplattform.Godot" && timeout 1500 "$G" --path . --rendering-driver opengl3 --resolution 1280x720 -- \
  --bilderprobe "$liste" "$aus/spiel/$lauf" "${schalter[@]}" --nur-stadt > "$aus/spiel/godot.log" 2>&1)
echo "Spiel (--nur-stadt): rc $?, $((SECONDS - s)) s, $(grep -h "BILDERPROBE \(OK\|FEHLER\)" "$aus/spiel/godot.log" | head -1)"
rm -rf "$aus/spiel/$lauf/spiel"
for art in werkzeug gegen; do
  extra=(); [ "$art" = gegen ] && extra=(--bilderprobe-gegenprobe)
  s=$SECONDS
  timeout 1500 "$aus/ansicht/Ansicht" --rendering-driver opengl3 --resolution 1280x720 -- --bilderprobe "$liste" "$aus/$art/$lauf" \
    "${schalter[@]}" --fassung "$fassung" --daten "$aus/leer" "${extra[@]}" > "$aus/$art/godot.log" 2>&1
  echo "Werkzeug ($art, Fassung $fassung): rc $?, $((SECONDS - s)) s, $(grep -h "BILDERPROBE \(OK\|FEHLER\)" "$aus/$art/godot.log" | head -1)"
done
python3 -I "$WURZEL/werkzeuge/godot/bilderprobe.py" werkzeug "$aus/spiel" "$aus/werkzeug" "$aus/gegen" "$aus/ergebnis"
