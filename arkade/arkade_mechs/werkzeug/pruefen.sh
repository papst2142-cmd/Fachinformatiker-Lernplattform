#!/bin/bash
# Alle Pruefungen nebeneinander, ohne Bild. Aufruf: pruefen.sh [name ...]   Endet mit Fehler, wenn eine Pruefung rot ist, fehlt oder ein Skriptfehler auftritt.
cd "$(dirname "$0")/.."; G=${GODOT:-/tmp/gd/Godot_v4.8-stable_linux.x86_64}; A=(${@:-schuss fuss formen,bahn,energie,schaden,text,treffer,rahmen emp,schwert,griff,fenster koerper leiter leiter2 eingabe sicht sicht2 sichtalt,kamweich}); L=$(mktemp)
for n in "${A[@]}"; do timeout ${TO:-170} $G --headless --fixed-fps 60 --path . -- pruefen $n 2>&1 | grep -E "^GUT|^FEHLER|^PRUEF|SCRIPT ERROR|res://" | tee -a $L & done; wait
f=$(grep -cE "^FEHLER|SCRIPT ERROR" $L); p=$(grep -c "^PRUEFUNG" $L); rm -f $L; echo "GESAMT: $p von ${#A[@]} Pruefungen gelaufen, $f Fehler oder Skriptfehler"; [ $f = 0 ] && [ $p = ${#A[@]} ]
