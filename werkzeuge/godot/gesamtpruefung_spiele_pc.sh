#!/bin/bash
# Weisung EE-W62b/c/e/f (Gesamtpruefung, Matrix, nur Befund): jedes Arkade-Spiel in der ECHTEN App (LernStart, nicht im Test-Wirt) am PC
# 1280x720 bedienen wie ein Mensch: Bild A, Mausklick (xdotool) auf den ersten Knopf der Starttafel, Bild B, Eingabetaste, Bild C,
# Mausrad (Touchpad-Zweifinger-Rollen kommt unter X11 als Rad an), Bild D. Je Schritt der Anteil geaenderter Bildpunkte
# (GESAMT_EINGABE <spiel> <eingabe> anders=<prozent>): ~0 = die Eingabe kam im Spiel nicht an (die Szene bewegt sich selbst kaum,
# darum auch "ruhe" = zwei Bilder ohne Eingabe). Knopf-Orte aus den Bildern der Gesamtpruefung 1 (Lauf 53120648845, 1280x720).
#   gesamtpruefung_spiele_pc.sh <godot> <projekt> <pakete> <aus>    (unter xvfb-run -s "-screen 0 1280x720x24", Fenster im Vollbild)
set -uo pipefail
GODOT=$1; PROJ=$2; PAKETE=$3; AUS=$(realpath -m "$4"); mkdir -p "$AUS"
declare -A KNOPF=([arkade_neustart]="640 332" [arkade_lichtleiter]="772 436" [arkade_laternenwacht]="540 536" [arkade_mechs]="640 584" [arkade_aeterna_a]="1224 688" [arkade_aeterna_b]="640 524")
foto() { import -window root "$1" 2>/dev/null || xwd -root -silent | convert xwd:- "$1"; }
anders() { python3 -I - "$1" "$2" <<'PY'
import sys
from PIL import Image, ImageChops
a, b = (Image.open(p).convert("L").resize((320, 180)) for p in sys.argv[1:3])
d = ImageChops.difference(a, b); n = sum(1 for v in d.getdata() if v > 24)
print("%.1f" % (100.0 * n / (320 * 180)))
PY
}
klein() { python3 -I - "$1" "$2" <<'PY'
import sys, base64, io
from PIL import Image
im = Image.open(sys.argv[1]).convert("RGB"); k = im.copy(); k.thumbnail((640, 640))
b = io.BytesIO(); k.save(b, "JPEG", quality=70)
print("GESAMT_BILD %s %dx%d %s" % (sys.argv[2], im.width, im.height, base64.b64encode(b.getvalue()).decode("ascii")))
PY
}
for k in "${!KNOPF[@]}"; do
  d=$(mktemp -d); log="$AUS/$k.log"
  LERNPLATTFORM_DATEN="$d" LERNPLATTFORM_TON=aus timeout 120 "$GODOT" --path "$PROJ" --resolution 1280x720 --position 0,0 --rendering-driver opengl3 --audio-driver Dummy \
    res://Lernen/LernStart.tscn -- --lernstart --arkade --arkade-in-mess-probe --arkade-pakete "$PAKETE" --arkade-start "$k" --arkade-sekunden 60 > "$log" 2>&1 &
  pid=$!
  s=$SECONDS; until grep -q "LERNPROBE arkade start=$k" "$log" 2>/dev/null || [ $((SECONDS - s)) -ge 60 ]; do sleep 1; done
  sleep 14
  # die Zeile startaufrufe kommt nach 240 Bildern (llvmpipe: einige Bilder je Sekunde); bis 60 s darauf warten
  s=$SECONDS; until grep -q "LERNPROBE arkade startaufrufe" "$log" 2>/dev/null || [ $((SECONDS - s)) -ge 60 ]; do sleep 2; done
  foto "$AUS/${k}_0.png"; sleep 2; foto "$AUS/${k}_a.png"
  echo "GESAMT_EINGABE $k ruhe anders=$(anders "$AUS/${k}_0.png" "$AUS/${k}_a.png")"
  set -- ${KNOPF[$k]}
  xdotool mousemove "$1" "$2"; sleep 0.5; xdotool click 1; sleep 3; foto "$AUS/${k}_b.png"
  echo "GESAMT_EINGABE $k maus_klick anders=$(anders "$AUS/${k}_a.png" "$AUS/${k}_b.png")"
  xdotool key Return; sleep 3; foto "$AUS/${k}_c.png"
  echo "GESAMT_EINGABE $k taste_eingabe anders=$(anders "$AUS/${k}_b.png" "$AUS/${k}_c.png")"
  xdotool click 5 click 5 click 5; sleep 3; foto "$AUS/${k}_d.png"
  echo "GESAMT_EINGABE $k rad anders=$(anders "$AUS/${k}_c.png" "$AUS/${k}_d.png")"
  for x in a b c d; do klein "$AUS/${k}_$x.png" "eingabe_${k}_$x"; done
  grep -E "LERNPROBE (arkade|skala|ton)|TAFEL|Exception|ERROR" "$log" | grep -v "startaufrufe" | cut -c1-300 | head -n 20 | sed "s/^/GESAMT_ZEILE $k: /"
  # A 1.69.1 F10: Aufrufe beim Start in der App (Zeile nach 240 Bildern, LernStart.Arkade.cs StartaufrufeMessen)
  grep -E "LERNPROBE arkade startaufrufe|AUSSPARUNG" "$log" | cut -c1-300 | sed "s/^/GESAMT_ZEILE $k: /"
  kill "$pid" 2>/dev/null; wait "$pid" 2>/dev/null; rm -rf "$d"
done
# EE-W62h 11 (A 1.69.1): Rueckweg zum Home-Bildschirm im echten Programm (Hauptweg ohne Schalter): Lernbereich -> Knopf Spiel -> Home ->
# Spielen -> Escape in der Stadt -> Home -> Arkade -> Zurueck -> Home (LernStart.Hauptweg.cs HomeProbeAsync)
d=$(mktemp -d); log="$AUS/home_probe.log"
LERNPLATTFORM_DATEN="$d" LERNPLATTFORM_TON=aus LERNPLATTFORM_HOME_PROBE=1 LERNPLATTFORM_TESTKARTE="$(realpath tests/Lernplattform.Tests/Testdaten/testkarte_256.fistadt)" \
  timeout 300 "$GODOT" --path "$PROJ" --resolution 1280x720 --position 0,0 --rendering-driver opengl3 --audio-driver Dummy res://Lernen/LernStart.tscn > "$log" 2>&1
echo "GESAMT_HOME rc=$?"
grep -E "HOMEPROBE|HAUPTWEG|LERNPROBE (home|seite|ton)|STADT (ende|zurueck_eingabe)|ERROR|Exception" "$log" | cut -c1-300 | head -n 40 | sed "s/^/GESAMT_ZEILE home: /"
rm -rf "$d"
echo "GESAMT_ENDE spiele_pc"
