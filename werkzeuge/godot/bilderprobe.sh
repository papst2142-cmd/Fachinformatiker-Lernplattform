#!/bin/bash
# A 1.58.3 Rueckschritt-Bilderprobe (Kurzplan Meldung P3-15, Chat P12-842 Frage 4 = a): Bilder des Godot-Teils nach der festen
# Liste werkzeuge/godot/bilderprobe.txt (Linux, Xvfb, llvmpipe, fester Takt; zwei Laeufe desselben Stands sind bildgleich).
#   bilderprobe.sh <godot> <projektordner> <ausgabeordner> voll        8 Laeufe: {kein Fest/Sommer, Ostern/Fruehling,
#                                                                       Halloween/Herbst, Weihnachten/Winter} x {niedrig, mittel}
#   bilderprobe.sh <godot> <projektordner> <ausgabeordner> gegenprobe  Weihnachten/Winter/mittel zweimal (muss gleich sein) und
#                                                                       einmal ohne Autos und Festgestalten (muss abweichen);
#                                                                       Sommer mit und ohne das Einfaerben gewaehlter Fassaden
#                                                                       (GU-45v: kein Haus ist gefaerbt, Baeume und alles andere
#                                                                       muessen bildgleich sein)
#   bilderprobe.sh <godot> <projektordner> <ausgabeordner> durchsicht  A 1.67.9 (GU-45br): wie am Lenovo (Godot ohne Tiefen-Vorpass,
#                                                                       override.cfg), das naechste Haus durchsichtig, je zwei Feste und
#                                                                       Stufen: ohne discard (neu), mit discard (--durch-discard, Weg bis
#                                                                       A 1.67.8) und ohne Durchsicht; Tor bilderprobe.py durchsicht
#                                                                       (bis A 1.67.8 Satz "durchwege" je Weg der Mess-Fassung)
# Je Lauf ein Unterordner <fest>_<jahreszeit>_<stufe> mit den Bildern und bilder.txt; Vergleich: bilderprobe.py.
# A 1.67.1 (Sammelliste 616): steht im Protokoll eines Laufs eine Fehlerzeile, ist die Probe rot (Rueckgabe 1), auch wenn
# alle Bilder da sind (vorher blieben 417 Ausnahmen an Ostern unbemerkt). Die Vorversion laeuft mit ihrem eigenen Skript.
set -uo pipefail
G=$1; p=$(realpath "$2"); aus=$(realpath -m "$3"); satz=${4:-voll}
liste=$(realpath "$(dirname "$0")/bilderprobe.txt")
mkdir -p "$aus"
fehler=0
lauf() { # $1 Ordnername, dann Schalter
  local name=$1; shift
  local ziel="$aus/$name"; rm -rf "$ziel"; mkdir -p "$ziel"
  rm -f "$HOME/.local/share/godot/app_userdata/Fachinformatiker Lernplattform Spiel/grafik.cfg"
  local s=$SECONDS
  (cd "$p" && timeout 1200 "$G" --path . --rendering-driver opengl3 --resolution 1280x720 -- --bilderprobe "$liste" "$ziel" "$@" > "$ziel/godot.log" 2>&1)
  local rc=$?
  echo "$name: rc $rc, $((SECONDS - s)) s, $(ls "$ziel"/*.png 2>/dev/null | wc -l) Bilder, $(grep -h "BILDERPROBE \(OK\|FEHLER\)" "$ziel/godot.log" | head -1)"
  # erlaubt ist nur die eine Zeile des Rechners ohne Tonkarte (ALSA); alles andere (ERROR, SCRIPT ERROR, Ausnahmen) macht rot
  local funde; funde=$(tr -d '\0' < "$ziel/godot.log" | awk '
    offen != "" { if (!(offen ~ /status < 0/ && $0 ~ /alsa/)) print offen; offen = "" }
    /ERROR: |Exception( |:)/ { offen = $0 }
    END { if (offen != "") print offen }')
  if [ -n "$funde" ]; then
    echo "FEHLER: $name: $(echo "$funde" | wc -l) Fehlerzeilen im Protokoll:"
    echo "$funde" | cut -c1-300 | sort | uniq -c | sort -rn | head -5
    fehler=1
  fi
  # A 1.67.1 (Sammelliste 617): kein Gehweg in einer Farbe der Fest-Deko (Ostereier auf Gehweghoehe)
  if grep -aqE "Gehwegfarben: [0-9]+, davon Fest-Deko [1-9]" "$ziel/godot.log"; then
    echo "FEHLER: $name: $(grep -am1 "Gehwegfarben:" "$ziel/godot.log" | cut -c1-200)"
    fehler=1
  fi
  rm -rf "$ziel/spiel"
}
case "$satz" in
  voll)
    for st in niedrig mittel; do
      lauf kein_sommer_$st --fest kein --jahreszeit sommer --stufe $st
      lauf ostern_fruehling_$st --fest ostern --jahreszeit fruehling --stufe $st
      lauf halloween_herbst_$st --fest halloween --jahreszeit herbst --stufe $st
      lauf weihnachten_winter_$st --fest weihnachten --jahreszeit winter --stufe $st
    done ;;
  gegenprobe)
    lauf weihnachten_winter_mittel --fest weihnachten --jahreszeit winter --stufe mittel
    lauf weihnachten_winter_mittel_nochmal --fest weihnachten --jahreszeit winter --stufe mittel
    lauf weihnachten_winter_mittel_gegenprobe --fest weihnachten --jahreszeit winter --stufe mittel --bilderprobe-gegenprobe
    lauf kein_sommer_mittel --fest kein --jahreszeit sommer --stufe mittel
    lauf kein_sommer_mittel_ohne_fassade --fest kein --jahreszeit sommer --stufe mittel --ohne-fassadenfarbe ;;
  durchsicht)
    printf '[rendering]\n\ndriver/depth_prepass/enable=false\n' > "$p/override.cfg"
    for f in "weihnachten winter niedrig" "kein sommer mittel"; do
      set -- $f
      lauf "neu/$1_$2_$3" --fest "$1" --jahreszeit "$2" --stufe "$3" --bilderprobe-durchsicht
      lauf "discard/$1_$2_$3" --fest "$1" --jahreszeit "$2" --stufe "$3" --bilderprobe-durchsicht --durch-discard
      lauf "ohne/$1_$2_$3" --fest "$1" --jahreszeit "$2" --stufe "$3" --bilderprobe-durchsicht --ohne-durchsicht
    done
    rm -f "$p/override.cfg"
    python3 -I "$(dirname "$0")/bilderprobe.py" durchsicht "$aus/neu" "$aus/discard" "$aus/ohne" "$aus/vergleich" || fehler=1 ;;
  *) echo "Satz unbekannt: $satz"; exit 2 ;;
esac
exit $fehler
