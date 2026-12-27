#!/bin/bash
# export.sh <nummer>: Windows-Testprogramm auf der Arkade-Grundlage (Wirt-exe + data_ArkadeWirt + paket/ + LIESMICH), wie die anderen Spiele.
# Ergebnis /tmp/aus/Mechs_TP<nummer>.zip mit SHA-256. Vorhandene Nummern werden nie ueberschrieben.
source "$(dirname "$0")/umgebung.sh"; N=${1:?Nummer fehlt}; Z=/tmp/aus/Mechs_TP$N; [ -e $Z.zip ] && { echo "TP$N gibt es schon"; exit 1; }
bash "$W/werkzeuge/arkade/arkade.sh" windows arkade_mechs /tmp/arkade/mechs_windows | tail -3 || exit 1
rm -rf $Z; mkdir -p /tmp/aus; cp -r /tmp/arkade/mechs_windows/windows/arkade_mechs $Z
cp "$Q/LIZENZEN.txt" $Z/; cp "$Q/schrift/OFL.txt" $Z/Schrift_OFL.txt
cd /tmp/aus; python3 -I -m zipfile -c Mechs_TP$N.zip Mechs_TP$N; ls -l Mechs_TP$N Mechs_TP$N.zip; sha256sum Mechs_TP$N.zip
