#!/bin/bash
# A 1.69.1 (Weisung EE-W62i Auflage 1, EE-W62f "jede Funktion"): Funktionsprobe der Lernplattform am PC in 1280x720 (100 %): auf jeder
# Lernseite jeden sichtbaren Knopf des Inhalts einmal echt klicken (Lernen/FunktionsProbe.cs, --funktionsprobe; vor jedem Knopf die
# Seite frisch), Wirkung = Text, Einstellung, Fenster, Dateiwahl oder Schalter geaendert. settings zuerst aufgeklappt (:alle).
# Je Knopf die Zeile FUNKTION ... als GESAMT_ZEILE, am Ende je Seite FUNKTION ENDE. Nur Befund (Matrix der Meldung), kein Tor.
#   gesamtpruefung_funktion.sh <godot> <projekt> <aus>     (unter xvfb-run -s "-screen 0 1280x720x24")
set -uo pipefail
GODOT=$1; PROJ=$2; AUS=$(realpath -m "$3"); mkdir -p "$AUS"
SEITEN="dashboard pruefung learn mehr teil1 b1 b2 wiso teil2 cards quiz notebook calc progress ap1scenarios scenarios testproject abschluss help search settings:alle"
for s in $SEITEN; do
  n="funktion_${s/:/_}"
  d=$(mktemp -d)
  LERNPLATTFORM_DATEN="$d" LERNPLATTFORM_TON=aus timeout 1500 "$GODOT" --path "$PROJ" --resolution 1280x720 --rendering-driver opengl3 \
    res://Lernen/LernStart.tscn -- --lernstart --skala 1.0 --seite "$s" --ueberspringen --funktionsprobe > "$AUS/$n.log" 2>&1
  echo "GESAMT_ZEILE $n: Ende $?"
  grep -E "^FUNKTION|Exception" "$AUS/$n.log" | cut -c1-300 | sed "s/^/GESAMT_ZEILE $n: /"
  rm -rf "$d"
done
echo "GESAMT_ENDE funktion"
