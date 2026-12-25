#!/bin/bash
# export.sh <nummer>: Windows-Testprogramm nach /tmp/aus/Mechs_TP<nummer>/, dazu ZIP und SHA-256. Vorhandene Nummern werden nie ueberschrieben.
set -e; cd "$(dirname "$0")/.."; N=${1:?Nummer fehlt}; Z=/tmp/aus/Mechs_TP$N; [ -e $Z.zip ] && { echo "TP$N gibt es schon"; exit 1; }
rm -rf $Z; mkdir -p $Z; timeout 280 ${GODOT:-/tmp/gd/Godot_v4.8-stable_linux.x86_64} --headless --path . --export-release Windows $Z/Mechs_TP$N.exe 2>&1 | grep -iE "error|warn" || true
[ -s $Z/Mechs_TP$N.exe ]; cp LIZENZEN.txt $Z/; cp schrift/OFL.txt $Z/Schrift_OFL.txt; sed "s/TP1/TP$N/; s/Testprogramm 1/Testprogramm $N/" werkzeug/LIESMICH_Testprogramm.txt > $Z/LIESMICH.txt
cd /tmp/aus; zip -qr Mechs_TP$N.zip Mechs_TP$N; ls -l Mechs_TP$N Mechs_TP$N.zip; sha256sum Mechs_TP$N.zip Mechs_TP$N/*.exe
