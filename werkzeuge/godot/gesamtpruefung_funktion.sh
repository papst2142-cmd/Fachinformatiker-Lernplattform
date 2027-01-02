#!/bin/bash
# A 1.69.1 (Weisung EE-W62i Auflage 1, EE-W62f "jede Funktion"): Funktionsprobe der Lernplattform am PC in 1280x720 (100 %): auf jeder
# Lernseite jeden sichtbaren Knopf des Inhalts einmal echt klicken (Lernen/FunktionsProbe.cs, --funktionsprobe; vor jedem Knopf die
# Seite frisch), Wirkung = Text, Einstellung, Fenster, Dateiwahl oder Schalter geaendert. settings zuerst aufgeklappt (:alle).
# Drei Durchgaenge: ohne und mit FISI-Paket, dann mit Paket nur per Controller, dazu die Gegenprobe des Controllers. Je Knopf die Zeile FUNKTION ... als GESAMT_ZEILE, am Ende je Seite FUNKTION ENDE. Nur Befund (Matrix der Meldung), kein Tor.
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
# EE-W62k Punkt 4: dritter Durchgang mit FISI-Paket nur mit Controller (Steuerkreuz ueber die Fokus-Fuehrung, dann A; FunktionsProbe
# --funktionsprobe-controller), Zeile FUNKTION ... NICHT_ERREICHT = Knopf mit dem Controller nicht erreichbar
for art in ohne_paket mit_paket controller; do
for s in $SEITEN; do
  n="funktion_${art}_${s/:/_}"
  d=$(mktemp -d)
  ZUSATZ=""; [ "$art" = controller ] && ZUSATZ="--funktionsprobe-controller"
  if [ "$art" != ohne_paket ]; then
    mkdir -p "$d/pakete/lernen_si/$STAND" && unzip -q "$DATEI" -d "$d/pakete/lernen_si/$STAND"
  fi
  LERNPLATTFORM_DATEN="$d" LERNPLATTFORM_TON=aus timeout 1500 "$GODOT" --path "$PROJ" --resolution 1280x720 --rendering-driver opengl3 \
    res://Lernen/LernStart.tscn -- --lernstart --skala 1.0 --seite "$s" --ueberspringen --funktionsprobe $ZUSATZ > "$AUS/$n.log" 2>&1
  echo "GESAMT_ZEILE $n: Ende $?"
  grep -E "^FUNKTION|Exception" "$AUS/$n.log" | cut -c1-300 | sed "s/^/GESAMT_ZEILE $n: /"
  if [ "$art" = controller ] && grep -qE "^FUNKTION ENDE .* nicht_erreicht=[1-9]" "$AUS/$n.log"; then
    echo "GESAMT_ZEILE $n: FEHLER Knopf mit Controller nicht erreichbar"
  fi
  rm -rf "$d"
done
done
# EE-W62k Punkt 1: Controller im echten Programm (Hauptweg wie ein Nutzer, ohne Schalter): Startbildschirm (jeder Knopf erreichbar),
# Arkade-Liste (auf, B zurueck), Lernbereich mit den Fenstern des ersten Starts (Fachrichtung, Paket-Hinweis, Rundgang), ganze
# Seitenleiste erreichbar, Optionen per A, B bis zum Startbildschirm (LernStart.ControllerProbe.cs). Leere Update-Quelle: kein
# Update-Fenster aus dem Netz. Gegenprobe ohne Fokus-Fuehrung muss rot sein.
for art in echt gegenprobe; do
  n="controller_hauptweg_$art"
  d=$(mktemp -d); mkdir -p "$d/quelle"
  ZUSATZ=""; [ "$art" = gegenprobe ] && ZUSATZ="-- --eingabeprobe-ohne-loesung"
  LERNPLATTFORM_UPDATE_QUELLE="$d/quelle" LERNPLATTFORM_DATEN="$d" LERNPLATTFORM_TON=aus LERNPLATTFORM_CONTROLLER_PROBE=1 timeout 900 \
    "$GODOT" --path "$PROJ" --resolution 1280x720 --rendering-driver opengl3 --audio-driver Dummy res://Lernen/LernStart.tscn $ZUSATZ > "$AUS/$n.log" 2>&1
  rc=$?
  grep -E "^CONTROLLERPROBE" "$AUS/$n.log" | cut -c1-300 | sed "s/^/GESAMT_ZEILE $n: /"
  ende=$(grep -E "^CONTROLLERPROBE fertig" "$AUS/$n.log" | head -1)
  if [ "$art" = echt ]; then
    [ "$rc" = 0 ] && [ "$ende" = "CONTROLLERPROBE fertig fehler=0" ] || echo "GESAMT_ZEILE $n: FEHLER Controller im echten Programm (Ende $rc)"
  else
    case "$ende" in
      "CONTROLLERPROBE fertig fehler=0"|"") echo "GESAMT_ZEILE $n: FEHLER Gegenprobe ohne Fokus-Fuehrung nicht rot" ;;
      *) echo "GESAMT_ZEILE $n: Gegenprobe rot wie erwartet" ;;
    esac
  fi
  rm -rf "$d"
done
# Gegenprobe EE-W62k: ohne die Fokus-Fuehrung der App (--eingabeprobe-ohne-loesung) muss der Controller auf "learn" (Kacheln: A wirkt
# nicht) und "dashboard" (Monatsknoepfe unter dem Rand: nicht erreichbar) scheitern; bleibt sie gruen, misst die Probe nichts
for s in learn dashboard; do
  n="funktion_gegenprobe_$s"
  d=$(mktemp -d); mkdir -p "$d/pakete/lernen_si/$STAND" && unzip -q "$DATEI" -d "$d/pakete/lernen_si/$STAND"
  LERNPLATTFORM_DATEN="$d" LERNPLATTFORM_TON=aus timeout 1500 "$GODOT" --path "$PROJ" --resolution 1280x720 --rendering-driver opengl3 \
    res://Lernen/LernStart.tscn -- --lernstart --skala 1.0 --seite "$s" --ueberspringen --funktionsprobe --funktionsprobe-controller \
    --eingabeprobe-ohne-loesung > "$AUS/$n.log" 2>&1
  ende=$(grep -E "^FUNKTION ENDE" "$AUS/$n.log" | head -1)
  echo "GESAMT_ZEILE $n: $ende"
  case "$ende" in
    *" ohne=0 "*|"") echo "GESAMT_ZEILE $n: FEHLER Gegenprobe ohne Fokus-Fuehrung nicht rot" ;;
    *) echo "GESAMT_ZEILE $n: Gegenprobe rot wie erwartet" ;;
  esac
  rm -rf "$d"
done
rm -rf "$PAKET"
echo "GESAMT_ENDE funktion"
