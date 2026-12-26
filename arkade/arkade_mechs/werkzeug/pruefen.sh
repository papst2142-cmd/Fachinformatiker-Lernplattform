#!/bin/bash
# Alle Pruefungen nebeneinander, ohne Bild. Aufruf: pruefen.sh [name ...]   Endet mit Fehler, wenn eine Pruefung rot ist, fehlt oder ein Skriptfehler auftritt.
cd "$(dirname "$0")/.."; G=${GODOT:-/tmp/gd/Godot_v4.8-stable_linux.x86_64}; A=(${@:-schuss fuss formen,bahn,energie,schaden,text,treffer,rahmen emp,schwert,griff,fenster koerper leiter leiter2 eingabe sicht sicht2 sichtalt,kamweich}); L=$(mktemp)
# Hoechstens so viele Gruppen gleichzeitig wie Rechenkerne: elf auf einmal brauchten auf 4 Kernen bis 152 s je Gruppe, knapp an der Haengergrenze von 170 s (MX-W17)
export G L TO; printf "%s\n" "${A[@]}" | xargs -P ${P:-$(nproc)} -I{} bash -c 'timeout ${TO:-170} $G --headless --fixed-fps 60 --path . -- pruefen {} 2>&1 | grep -E "^GUT|^FEHLER|^PRUEF|SCRIPT ERROR|res://" | tee -a $L'

f=$(grep -cE "^FEHLER|SCRIPT ERROR" $L); p=$(grep -c "^PRUEFUNG" $L); rm -f $L; echo "GESAMT: $p von ${#A[@]} Pruefungen gelaufen, $f Fehler oder Skriptfehler"; [ $f = 0 ] && [ $p = ${#A[@]} ]
