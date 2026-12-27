#!/bin/bash
# Alle Pruefungen nebeneinander, ohne Bild, im Wirt der Arkade-Grundlage. Aufruf: pruefen.sh [name ...]
# gruppe@NAME=wert setzt dazu eine Umgebungsangabe (koerper nach Waffen geteilt, damit keine Gruppe an die Zeitgrenze kommt)
# Endet mit Fehler, wenn eine Pruefung rot ist, fehlt oder ein Skriptfehler auftritt.
source "$(dirname "$0")/umgebung.sh"; E=$(bash "$(dirname "$0")/chk.sh"); [ -n "$E" ] && { echo "$E"; exit 1; }
A=(${@:-schuss fuss,shader,abbruch formen,bahn,energie,schaden,text,treffer,rahmen emp,schwert griff,fenster arten,waffen kamwand koerper@WAFFE=schwer,klinge koerper@WAFFE=emp,praezision koerper@WAFFE=sturm liste liste2 leiter leiter2 leiter3 leiter4 eingabe,zielstick eingabe@TOUCH=1 tablet@TOUCH=1 weg weg@TOUCH=1 sicht@GEGNER=0,1,2 sicht@GEGNER=3,4,5 sicht@GEGNER=6,7 sicht@GEGNER=8,9 sicht2@GEGNER=0,1,2 sicht2@GEGNER=3,4,5 sicht2@GEGNER=6,7 sicht2@GEGNER=8,9 sicht3@GEGNER=0,1,2 sicht3@GEGNER=3,4,5 sicht3@GEGNER=6,7 sicht3@GEGNER=8,9 sicht4@GEGNER=0,1,2 sicht4@GEGNER=3,4,5 sicht4@GEGNER=6,7 sicht4@GEGNER=8,9 sichtalt,kamweich geister klang schwebt0 schwebt1 schwebt2 schwebt3 schwebt4}); L=$(mktemp)
# Hoechstens so viele Gruppen gleichzeitig wie Rechenkerne (MX-W17)
export G P L TO; printf "%s\n" "${A[@]}" | xargs -P ${PG:-$(nproc)} -I{} bash -c 'q={}; [[ $q == *@* ]] && export "${q#*@}"; timeout ${TO:-170} $G --headless --fixed-fps 60 --path $P -- --kennung arkade_mechs ${TOUCH:+--touch} --mx pruefen ${q%%@*} 2>&1 | grep -E "^GUT|^FEHLER|^PRUEF|SCRIPT ERROR|res://arkade/arkade_mechs/" | tee -a $L'
f=$(grep -cE "^FEHLER|SCRIPT ERROR" $L); p=$(grep -c "^PRUEFUNG" $L); rm -f $L; echo "GESAMT: $p von ${#A[@]} Pruefungen gelaufen, $f Fehler oder Skriptfehler"; [ $f = 0 ] && [ $p = ${#A[@]} ]
