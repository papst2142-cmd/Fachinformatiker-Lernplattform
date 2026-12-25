#!/bin/bash
# Alle Pruefungen nebeneinander, ohne Bild. Aufruf: pruefen.sh [name ...]
cd "$(dirname "$0")/.."; G=${GODOT:-/tmp/gd/Godot_v4.8-stable_linux.x86_64}
for n in ${@:-schuss fuss bahn,energie,schaden,text,treffer,rahmen leiter leiter2 eingabe}; do timeout ${TO:-170} $G --headless --fixed-fps 60 --path . -- pruefen $n 2>&1 | grep -E "^GUT|^FEHLER|^PRUEF|SCRIPT ERROR|res://" & done; wait
