#!/bin/bash
# Alle Pruefungen nebeneinander, ohne Bild, im Wirt der Arkade-Grundlage. Aufruf: pruefen.sh [name ...]
# Endet mit Fehler, wenn eine Pruefung rot ist, fehlt oder ein Skriptfehler auftritt.
source "$(dirname "$0")/umgebung.sh"; E=$(bash "$(dirname "$0")/chk.sh"); [ -n "$E" ] && { echo "$E"; exit 1; }
A=(${@:-schuss fuss,shader,abbruch formen,bahn,energie,schaden,text,treffer,rahmen emp,schwert,griff,fenster koerper leiter leiter2 eingabe sicht sicht2 sichtalt,kamweich geister klang schwebt0 schwebt1 schwebt2 schwebt3 schwebt4}); L=$(mktemp)
# Hoechstens so viele Gruppen gleichzeitig wie Rechenkerne (MX-W17)
export G P L TO; printf "%s\n" "${A[@]}" | xargs -P ${PG:-$(nproc)} -I{} bash -c 'timeout ${TO:-170} $G --headless --fixed-fps 60 --path $P -- --kennung arkade_mechs --mx pruefen {} 2>&1 | grep -E "^GUT|^FEHLER|^PRUEF|SCRIPT ERROR|res://arkade/arkade_mechs/" | tee -a $L'
f=$(grep -cE "^FEHLER|SCRIPT ERROR" $L); p=$(grep -c "^PRUEFUNG" $L); rm -f $L; echo "GESAMT: $p von ${#A[@]} Pruefungen gelaufen, $f Fehler oder Skriptfehler"; [ $f = 0 ] && [ $p = ${#A[@]} ]
