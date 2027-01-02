#!/bin/bash
# A 1.69.1 (Weisung EE-W62i Auflage 1, EE-W62f "jede Funktion"): Funktionsprobe der Lernplattform am PC in 1280x720 (100 %): auf jeder
# Lernseite jeden sichtbaren Knopf des Inhalts einmal echt klicken (Lernen/FunktionsProbe.cs, --funktionsprobe; vor jedem Knopf die
# Seite frisch), Wirkung = Text, Einstellung, Fenster, Dateiwahl oder Schalter geaendert. settings zuerst aufgeklappt (:alle).
# Zwei Durchgaenge: ohne und mit FISI-Paket. Je Knopf die Zeile FUNKTION ... als GESAMT_ZEILE, am Ende je Seite FUNKTION ENDE. Nur Befund (Matrix der Meldung), kein Tor.
#   gesamtpruefung_funktion.sh <godot> <projekt> <aus>     (unter xvfb-run -s "-screen 0 1280x720x24")
set -uo pipefail
GODOT=$1; PROJ=$2; AUS=$(realpath -m "$3"); mkdir -p "$AUS"
SEITEN="dashboard pruefung learn mehr teil1 b1 b2 wiso teil2 cards quiz notebook calc progress ap1scenarios scenarios testproject abschluss help search settings:alle"
# lokal 02.01. (Lauf 53222447574: ap1scenarios/scenarios/testproject/search 0 Knoepfe, abschluss "Uebernehmen" ohne Vorlage): ohne
# Fachrichtungs-Paket zeigt FISI nur die Platzhalter. Zweiter Durchgang darum mit dem FISI-Paket im Datenordner (wie bei jedem
# FISI-Nutzer: <daten>/pakete/lernen_si/<stand>/), gebaut aus dem Repo mit demselben Werkzeug wie das Paket-Release.
HIER=$(cd "$(dirname "$0")" && pwd); REPO=$(cd "$HIER/../.." && pwd)
PAKET=$(mktemp -d)
( cd "$REPO" && python3 -I werkzeuge/pakete/paket_release.py lernen-bauen lernen_si "$PAKET" ) > "$AUS/paket_bauen.log" 2>&1
DATEI=$(ls "$PAKET"/lernen_si_*.fipaket 2>/dev/null | head -1)
if [ -z "$DATEI" ]; then
  echo "GESAMT_ZEILE funktion: FEHLER FISI-Paket nicht gebaut"; sed "s/^/GESAMT_ZEILE funktion: /" "$AUS/paket_bauen.log"; exit 1
fi
STAND=$(basename "$DATEI" .fipaket); STAND=${STAND##*_}
echo "GESAMT_ZEILE funktion: FISI-Paket $(basename "$DATEI") Stand $STAND"
for art in ohne_paket mit_paket; do
for s in $SEITEN; do
  n="funktion_${art}_${s/:/_}"
  d=$(mktemp -d)
  if [ "$art" = mit_paket ]; then
    mkdir -p "$d/pakete/lernen_si/$STAND" && unzip -q "$DATEI" -d "$d/pakete/lernen_si/$STAND"
  fi
  LERNPLATTFORM_DATEN="$d" LERNPLATTFORM_TON=aus timeout 1500 "$GODOT" --path "$PROJ" --resolution 1280x720 --rendering-driver opengl3 \
    res://Lernen/LernStart.tscn -- --lernstart --skala 1.0 --seite "$s" --ueberspringen --funktionsprobe > "$AUS/$n.log" 2>&1
  echo "GESAMT_ZEILE $n: Ende $?"
  grep -E "^FUNKTION|Exception" "$AUS/$n.log" | cut -c1-300 | sed "s/^/GESAMT_ZEILE $n: /"
  rm -rf "$d"
done
done
rm -rf "$PAKET"
echo "GESAMT_ENDE funktion"
