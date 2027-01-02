#!/bin/bash
# Eine Engine U6 (Teil GU, Plan EE-12): Layoutpruefung (Regeln 1-14) und Messpunkte (400 ms) auf dem Godot-Baum, gleich streng wie der
# Start-Test der App. Je Schriftstufe (normal, gross, sehr_gross, extra_gross, riesig) zwei Laeufe: Weg Fragen-Lernen und Weg AP1
# (--ap1, wie am Tablet), beide mit Arkade-Karte. Jeder Lauf prueft Start, Frage, Antwort, Arkade-Liste in schmal 384x832,
# grenze ceil(720 x Faktor)x880 und pc 1360x880 (LernStart.Layout.cs). Dazu je Stufe Lauf "seiten" (--seiten): jede Seite der Seitenwahl
# (Lernteil der einen App) mit Messpunkt seite_<id>; noch fehlende Seiten nennt die Zeile "seiten ... offen=" (U2).
# Seit A 1.69.1 (EE-W62n) misst seite_dashboard nach dem Startbildschirm wie die echte App; Lauf normal-kaltstart zeigt den alten
# Kaltstart-Wert (ohne Startbildschirm) nur an. Gruen nur, wenn jeder Lauf "LERNPROBE layout fertig funde=0"
# schreibt und keine Zeile "LERNPROBE FEHLER" hat. Danach immer die Gegenprobe (--layout-gegenprobe, Stufe normal): sie MUSS die
# Funde (1) Wort getrennt, (2) Knopf ragt aus der Karte, (11) ohne Namen und (12) Nur-Lese-Feld zeigen, sonst ist die Pruefung blind.
#   layoutprobe.sh <godot> <projekt|export> <ausgabeordner> [stufe ...]
# Xvfb braucht einen Bildschirm ab 1360x880 (sonst Fund "Groesse nicht erreicht"): xvfb-run -s "-screen 0 1920x1080x24".
set -uo pipefail
GODOT=$1; ZIEL=$2; AUS=$(realpath -m "$3"); shift 3
STUFEN=("$@"); [ ${#STUFEN[@]} -eq 0 ] && STUFEN=(normal gross sehr_gross extra_gross riesig)
mkdir -p "$AUS"
if [ -f "$ZIEL/project.godot" ]; then AUFRUF=("$GODOT" --path "$ZIEL" res://Lernen/LernStart.tscn); else AUFRUF=("$ZIEL" res://Lernen/LernStart.tscn); fi
lauf() { # $1 Name, Rest Schalter
  local name=$1; shift
  local d; d=$(mktemp -d)
  LERNPLATTFORM_DATEN="$d" LERNPLATTFORM_TON=aus timeout 300 "${AUFRUF[@]}" --rendering-driver opengl3 -- --layoutprobe --arkade-in-mess-probe "$@" \
    > "$AUS/$name.log" 2>&1
  rm -rf "$d"
}
FEHLER=0
for s in "${STUFEN[@]}"; do
  for weg in lernen ap1; do
    n="$s-$weg"; zusatz=(--schrift "$s"); [ "$weg" = ap1 ] && zusatz+=(--ap1)
    lauf "$n" "${zusatz[@]}"
    grep -E "LERNPROBE (messpunkt|FEHLER)" "$AUS/$n.log" | cut -c1-220 > "$AUS/$n.funde.txt"
    if ! grep -q "LERNPROBE layout fertig funde=0" "$AUS/$n.log" || grep -q "LERNPROBE FEHLER" "$AUS/$n.log"; then
      echo "FEHLER: $n: $(grep -c 'LERNPROBE FEHLER' "$AUS/$n.log") Funde, $(grep -o 'layout fertig funde=[0-9]*' "$AUS/$n.log" || echo 'kein Ende')"
      grep "LERNPROBE FEHLER" "$AUS/$n.log" | cut -c1-220 | head -5
      FEHLER=1
    else
      echo "$n: frei, $(grep -c 'LERNPROBE layout .* frei' "$AUS/$n.log") Ansichten, Messpunkte: $(grep -o 'messpunkt [a-z_]* [0-9.]* ms' "$AUS/$n.log" | sed 's/messpunkt //' | tr '\n' ' ')"
    fi
  done
  # U6 (GU 69): alle Seiten der Seitenwahl (Lernteil der einen App), je Stufe ein Lauf
  n="$s-seiten"
  lauf "$n" --seiten --schrift "$s"
  grep -E "LERNPROBE (messpunkt|FEHLER|seiten)" "$AUS/$n.log" | cut -c1-220 > "$AUS/$n.funde.txt"
  # A 1.69.1 (Weisung EE-W62n, Nico Karte A): seite_dashboard misst wie die echte App nach dem Startbildschirm; fehlt die Zeile,
  # hat der Lauf den alten Messweg genommen (rot, nie still)
  if ! grep -q "LERNPROBE seiten nach startbildschirm" "$AUS/$n.log"; then
    echo "FEHLER: $n: Zeile 'seiten nach startbildschirm' fehlt (Messpunkt seite_dashboard nicht wie die echte App)"
    FEHLER=1
  fi
  if ! grep -q "LERNPROBE layout fertig funde=0" "$AUS/$n.log" || grep -q "LERNPROBE FEHLER" "$AUS/$n.log"; then
    echo "FEHLER: $n: $(grep -c 'LERNPROBE FEHLER' "$AUS/$n.log") Funde, $(grep -o 'layout fertig funde=[0-9]*' "$AUS/$n.log" || echo 'kein Ende')"
    grep "LERNPROBE FEHLER" "$AUS/$n.log" | cut -c1-220 | head -5
    FEHLER=1
  else
    echo "$n: frei, $(grep -c 'LERNPROBE layout .* frei' "$AUS/$n.log") Ansichten, $(grep -o 'seiten geprueft=.*' "$AUS/$n.log"), Messpunkte: $(grep -o 'messpunkt [a-z_]* [0-9.]* ms' "$AUS/$n.log" | sed 's/messpunkt //' | tr '\n' ' ')"
  fi
done
# Mac-Fix A 1.68.1 (Lauf 52463138201): die Frage der Laeufe oben ist zufaellig; eine Antwort mit einem Wort, das in schmal 384 bei Stufe
# riesig nicht ganz passt ("Unterauftragsverarbeiter"), traf die Probe nur selten. Dieser Lauf zeigt sie immer (feste Frage, --fragen):
# die Antwort muss ganz bleiben wie in der App (LernText), sonst Fund (1) Wort getrennt.
n="riesig-langwort"
lauf "$n" --schrift riesig --fragen "$(cd "$(dirname "$0")" && pwd)/layoutprobe_langwort.txt"
grep -E "LERNPROBE (messpunkt|FEHLER)" "$AUS/$n.log" | cut -c1-220 > "$AUS/$n.funde.txt"
if ! grep -q "LERNPROBE layout fertig funde=0" "$AUS/$n.log" || grep -q "LERNPROBE FEHLER" "$AUS/$n.log"; then
  echo "FEHLER: $n: $(grep -c 'LERNPROBE FEHLER' "$AUS/$n.log") Funde, $(grep -o 'layout fertig funde=[0-9]*' "$AUS/$n.log" || echo 'kein Ende')"
  grep "LERNPROBE FEHLER" "$AUS/$n.log" | cut -c1-220 | head -5
  FEHLER=1
else
  echo "$n: frei, $(grep -c 'LERNPROBE layout .* frei' "$AUS/$n.log") Ansichten, Messpunkte: $(grep -o 'messpunkt [a-z_]* [0-9.]* ms' "$AUS/$n.log" | sed 's/messpunkt //' | tr '\n' ' ')"
fi
# A 1.69.1 (Weisung EE-W62n, Nico 02.01.2027 Karte A): der alte Messweg (Dashboard im ersten Augenblick nach dem Programmstart, ohne
# Startbildschirm) als eigener Lauf; sein Wert wird nur angezeigt, ohne Urteil (Sammelliste 656: Kaltstart beschleunigen). Fehlt die
# Zeile, ist das rot (die Anzeige darf nie still verschwinden).
lauf normal-kaltstart --seiten --kaltstart --schrift normal
if grep -q "LERNPROBE kaltstart seite_dashboard" "$AUS/normal-kaltstart.log"; then
  echo "KALTSTART (nur Anzeige, ohne Urteil, Sammelliste 656): $(grep -o 'kaltstart seite_dashboard [0-9.]* ms' "$AUS/normal-kaltstart.log")"
else
  echo "FEHLER: normal-kaltstart: Zeile 'kaltstart seite_dashboard' fehlt"
  FEHLER=1
fi
lauf gegenprobe --layout-gegenprobe
BLIND=0
for muster in "(1) Wort getrennt" "(2) Knopf ragt aus der Karte" "(11) ohne Namen" "(12) Nur-Lese-Feld"; do
  grep -qF "$muster" "$AUS/gegenprobe.log" || { echo "FEHLER: Gegenprobe findet nicht: $muster (Pruefung blind)"; BLIND=1; }
done
[ "$BLIND" = 0 ] && echo "GEGENPROBE OK: absichtliche Fehler gefunden"
[ "$FEHLER" = 0 ] && [ "$BLIND" = 0 ] && echo "LAYOUTPROBE OK"
exit $(( FEHLER | BLIND ))
