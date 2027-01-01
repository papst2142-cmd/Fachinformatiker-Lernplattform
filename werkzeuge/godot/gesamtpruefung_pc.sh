#!/bin/bash
# Weisung EE-W62b Teil 1 (Gesamtpruefung, nur Befund, kein Tor): jeder Bildschirm der Lernplattform am PC in 1280x720 und 1920x1080,
# je mit Skala 1.0 und 1.5 (100 % und 150 %). Startbildschirm, jede Lernseite (--seite, auch ganz unten gerollt), Arkade-Liste und jedes
# der 6 Arkade-Spiele (--arkade-start, Bild nach 8 s im Spiel). Je Bild eine Zeile GESAMT_BILD <name> <b>x<h> <JPEG base64> (verkleinert,
# Artefakte sind fuer CC nicht ladbar), je Lauf die Probe-Zeilen (LERNPROBE FEHLER, Layout-Funde) als GESAMT_ZEILE.
#   gesamtpruefung_pc.sh <godot> <projekt> <aus>     (unter xvfb-run -s "-screen 0 1920x1080x24")
set -uo pipefail
GODOT=$1; PROJ=$2; AUS=$(realpath -m "$3"); mkdir -p "$AUS"
SEITEN="dashboard pruefung learn mehr teil1 b1 b2 wiso teil2 cards quiz notebook calc progress ap1scenarios scenarios testproject abschluss help search settings"
SPIELE=$(grep -oE 'new\("arkade_[a-z0-9_]+"' src/Lernplattform.Godot/src/Logik/ArkadeListe.cs | cut -d'"' -f2)
klein() {   # klein <png> <name>
  python3 -I - "$1" "$2" <<'PY'
import sys, base64, io
from PIL import Image
p, name = sys.argv[1:3]
try:
    im = Image.open(p).convert("RGB")
except Exception:
    print("GESAMT_BILD %s fehlt" % name); sys.exit()
k = im.copy(); k.thumbnail((720, 720))
b = io.BytesIO(); k.save(b, "JPEG", quality=70)
print("GESAMT_BILD %s %dx%d %s" % (name, im.width, im.height, base64.b64encode(b.getvalue()).decode("ascii")))
PY
}
lauf() {   # lauf <name> <aufloesung> <zeit> <args...>
  local name=$1 res=$2 zeit=$3; shift 3
  local d; d=$(mktemp -d)
  LERNPLATTFORM_DATEN="$d" LERNPLATTFORM_TON=aus timeout "$zeit" "$GODOT" --path "$PROJ" --resolution "$res" --rendering-driver opengl3 \
    res://Lernen/LernStart.tscn -- "$@" > "$AUS/$name.log" 2>&1
  grep -E "LERNPROBE (FEHLER|layout)|SEITENPROBE|ERROR|Exception" "$AUS/$name.log" | cut -c1-300 | head -n 20 | sed "s/^/GESAMT_ZEILE $name: /"
  rm -rf "$d"
}
for res in 1280x720 1920x1080; do
  for skala in 1.0 1.5; do
    c="pc_${res}_${skala}"
    lauf "${c}_start" "$res" 90 --lernstart --skala "$skala" --bild "$AUS/${c}" --arkade --arkade-in-mess-probe
    klein "$AUS/${c}_1_start.png" "${c}_start"; klein "$AUS/${c}_1b_arkade.png" "${c}_arkade"
    for s in $SEITEN; do
      for z in "" ":unten"; do
        n="${c}_${s}${z/:/_}"
        lauf "$n" "$res" 90 --lernstart --skala "$skala" --seite "$s$z" --ueberspringen --bild "$AUS/$n.png"
        klein "$AUS/$n.png" "$n"
      done
    done
  done
done
# jedes Arkade-Spiel einmal in 1280x720 (100 %) und 1920x1080 (150 %): Bild im Spiel nach 8 s, dann Rueckweg und Bild der Liste
for k in $SPIELE; do
  for paar in "1280x720 1.0" "1920x1080 1.5"; do
    set -- $paar; n="spiel_${k}_$1_$2"
    lauf "$n" "$1" 150 --lernstart --skala "$2" --arkade --arkade-pakete "${ARKADE_PAKETE:?}" --arkade-start "$k" --arkade-in-mess-probe --bild "$AUS/$n"
    grep -E "LERNPROBE arkade" "$AUS/$n.log" | cut -c1-300 | head -n 8 | sed "s/^/GESAMT_ZEILE $n: /"
    for f in "$AUS/$n"*.png; do [ -f "$f" ] && klein "$f" "$(basename "$f" .png)"; done
  done
done
echo "GESAMT_ENDE pc"
