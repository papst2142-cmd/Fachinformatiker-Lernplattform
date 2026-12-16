#!/bin/bash
# A 1.65.0 Pruefszene der Figur im echten Godot-Spiel (P12-931 Bausteine 4, 5, 6).
#   figurprobe.sh <godot> <projektordner> <ausgabeordner> [voll|stellen|alles]
# voll    : fester Plan (FigurprobePlan.Voll) plus Referenz-Aufnahmen (figurprobe_daten/referenz), dann Messung
#           (figurprobe.py messen) mit Referenzvergleich und Gegenproben (figurprobe_daten/gegenproben); Bericht
#           <ausgabe>/voll/bericht.json, Pruefbilder <ausgabe>/voll/pruefbilder/, kurzer Bericht nach figuren/figurprobe.json
# stellen : Baustein 4, je rote Zeile von figuren/pruefung.json ein Pruefbild (Foto im Spiel + Teil markiert)
# alles   : voll, stellen, rock und schritt (Vorgabe)
# rock    : Rock-Probe (FigurprobePlan.Rock: Frau bluse_rock und kleid, jede Bewegung Anfang/Mitte/Ende, 6 Blicke 15 Grad von oben),
#           Schnittkante der Bein-Haut ab 2 Bildpunkten rot; Gegenprobe derselbe Plan ohne Rock (muss rot sein). Bericht <ausgabe>/rock/,
#           kurz nach figuren/figurprobe_rock.json (Weisung P12-951: ersetzt Teil (b) der geometrischen Rock-Pruefung)
# schritt : Schritt-Probe (FigurprobePlan.Schritt, Weisung P12-956: jedes Outfit mit Hose, jede Bewegung zu 4 Zeiten, Becken nah, vorn
#           und beide Seiten), Fehlerart Schritt-Lappen (Stoff im Schritt > 3,5-fach gedehnt, ab 1 000 Bildpunkten am Stueck); Gegenprobe
#           figurprobe_daten/gegenproben/schritt_ze (Chats Funde T1-T4, jedes Bild muss rot sein). Kurz nach figuren/figurprobe_schritt.json
# Laeuft wie das Spiel auf Geraeten: Renderer "mobile" (Vulkan; im Container lavapipe), Stufe mittel, Tag, 640x720.
# Braucht ein Display (Xvfb) und python3 mit numpy und Pillow. Dauer voll etwa 90 min im Container (llvmpipe).
set -uo pipefail
G=$1; p=$(realpath "$2"); aus=$(realpath -m "$3"); satz=${4:-alles}
hier=$(realpath "$(dirname "$0")")
daten="$hier/figurprobe_daten"
fig="$p/figuren"
mkdir -p "$aus"
lauf() { # $1 Plan, $2 Ordner, dann Schalter
  local plan=$1 ziel=$2; shift 2
  rm -rf "$ziel"; mkdir -p "$ziel"
  rm -f "$HOME/.local/share/godot/app_userdata/Fachinformatiker Lernplattform Spiel/grafik.cfg"
  local s=$SECONDS
  (cd "$p" && timeout "${FIGURPROBE_ZEIT:-7200}" "$G" --path . --rendering-driver vulkan --rendering-method mobile --resolution 640x720 \
     -- --figurprobe "$plan" "$ziel" --fest kein --jahreszeit sommer --stufe mittel "$@" > "$ziel/godot.log" 2>&1)
  local rc=$?
  echo "$(basename "$ziel"): rc $rc, $((SECONDS - s)) s, $(grep -h "BILDERPROBE \(OK\|FEHLER\)" "$ziel/godot.log" | head -1)"
  [ $rc -eq 0 ] && grep -q "BILDERPROBE OK" "$ziel/godot.log"
}
python3 -I "$hier/figurprobe.py" selbsttest > "$aus/selbsttest.txt" || { cat "$aus/selbsttest.txt"; echo "FIGURPROBE Selbsttest rot"; exit 1; }
rc=0
if [ "$satz" = voll ] || [ "$satz" = alles ]; then
  lauf voll "$aus/voll" --figurprobe-referenz "$daten/referenz/referenz.json" || rc=1
  gp=()
  for d in "$daten"/gegenproben/*/; do [ -f "$d/aufnahmen.json" ] && gp+=(--gegenprobe "$(basename "$d")=$d"); done
  python3 -I "$hier/figurprobe.py" messen "$aus/voll" "$aus/voll/bericht.json" --referenz "$daten/referenz" --figuren "$fig" "${gp[@]}" || rc=1
  # P12-954 Punkt 1: Gegenprobe Innenseite (vorn in jedem Kleidungsnetz Dreiecke umgedreht) muss je Outfit mehr rot zeigen
  lauf umgedreht "$aus/umgedreht" --figurprobe-gegenprobe umgedreht || rc=1
  python3 -I "$hier/figurprobe.py" messen "$aus/umgedreht" "$aus/umgedreht/bericht.json" > /dev/null || true
  python3 -I "$hier/figurprobe.py" kurz "$aus/voll/bericht.json" "$fig/figurprobe.json" --umgedreht "$aus/umgedreht/bericht.json" || rc=1
fi
if [ "$satz" = stellen ] || [ "$satz" = alles ]; then
  if python3 -I "$hier/figurprobe.py" stellen "$fig/pruefung.json" "$aus/stellen.json"; then
    lauf "$aus/stellen.json" "$aus/stellen" || rc=1
    python3 -I "$hier/figurprobe.py" messen "$aus/stellen" "$aus/stellen/bericht.json" || rc=1
  fi
fi
if [ "$satz" = rock ] || [ "$satz" = alles ]; then
  lauf rock "$aus/rock" || rc=1
  python3 -I "$hier/figurprobe.py" messen "$aus/rock" "$aus/rock/bericht.json" || rc=1
  lauf rock "$aus/rock_gegenprobe" --figurprobe-gegenprobe rock || rc=1
  python3 -I "$hier/figurprobe.py" messen "$aus/rock_gegenprobe" "$aus/rock_gegenprobe/bericht.json" > /dev/null || true
  python3 -I "$hier/figurprobe.py" rock "$aus/rock/bericht.json" "$aus/rock_gegenprobe/bericht.json" "$fig/figurprobe_rock.json" --figuren "$fig" || rc=1
fi
if [ "$satz" = schritt ] || [ "$satz" = alles ]; then
  lauf schritt "$aus/schritt" || rc=1
  python3 -I "$hier/figurprobe.py" messen "$aus/schritt" "$aus/schritt/bericht.json" || rc=1
  rm -rf "$aus/schritt_gegenprobe"; cp -r "$daten/gegenproben/schritt_ze" "$aus/schritt_gegenprobe"
  python3 -I "$hier/figurprobe.py" messen "$aus/schritt_gegenprobe" "$aus/schritt_gegenprobe/bericht.json" > /dev/null || true
  python3 -I "$hier/figurprobe.py" schritt "$aus/schritt/bericht.json" "$aus/schritt_gegenprobe/bericht.json" "$fig/figurprobe_schritt.json" --figuren "$fig" || rc=1
fi
exit $rc
