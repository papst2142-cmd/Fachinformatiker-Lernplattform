#!/usr/bin/env bash
# U525 Einmischen in einem Befehl (Weisung P12-819 Punkt 3, Plan U525-11 Schritte 3, 4 und 7), wiederholbar:
#
#   bash werkzeuge/u525/einmischen.sh <repo> <ordner mit den neun Teil-Dateien> [--basis <rev>]
#
# (Teil-Dateien holen: python3 -I werkzeuge/u525/einmischen.py holen <repo> <ordner>, vorher git fetch der Teil-Zweige)
#   1. Teil-Dateien, Platzhalter "entfernt" in szenarien_ap2.json, geloescht.json, entfernt_bisher.json (einmischen.py mischen)
#   2. G52 neu: tests/Vergleich/lerninhalte_pruefung.json (pruefe_lerninhalte.py) - das ist eine Sollwert-Aenderung: erst nach
#      der Annahme aller Teile und mit Freigabe festschreiben (Abschnitt in AENDERUNGEN_SOLLWERTE.md, sollwerte.py schreiben <n>);
#      davor nur in einer Kopie als Probe
#   3. Fachrichtungs-Pakete lernen_<fr>_<Stand> in tests/Lernplattform.Tests/Testdaten/pakete_echt neu bauen (Stand und braucht_app
#      aus paket_bauen.LERNEN_TESTDATEIEN; den neuen Stand je Fachrichtung und alle Stellen, die ihn nennen, setzt man einmal von
#      Hand: REGELN "Lerninhalte der Fachrichtungen")
#   4. rahmenplan_vorab.json neu (Test RahmenplanVorabTests.Tabelle_GleichDerRechnung mit LERNPLATTFORM_VORAB_SCHREIBEN=1; als root
#      laeuft dotnet als Benutzer claude, die Kopie muss ihm gehoeren)
# Danach die Zaehltests nach REGELN nachziehen und alle Tests laufen lassen.
set -euo pipefail
repo=$(cd "$1" && pwd)
ordner=$(cd "$2" && pwd)
shift 2
basis=(--basis HEAD)
if [[ ${1:-} == --basis ]]; then
    basis=(--basis "${2:-}")
fi
cd "$repo"
echo "== 1 Mischen"
python3 -I werkzeuge/u525/einmischen.py mischen "$repo" "$ordner" "${basis[@]}"
echo "== 2 G52"
python3 -I werkzeuge/vergleich/pruefe_lerninhalte.py "$repo" tests/Vergleich/lerninhalte_pruefung.json > /dev/null
echo "== 3 Pakete"
for fr in si ae dpa dv; do
    read -r stand braucht < <(python3 -I -c "
import sys; sys.path.insert(0, 'werkzeuge/pakete'); import paket_bauen as p
s, b = p.lernen_testdatei('$fr'); print(s, b)")
    python3 -I werkzeuge/pakete/paket_bauen.py lernen "$fr" tests/Lernplattform.Tests/Testdaten/pakete_echt --stand "$stand" \
        --braucht-app "$braucht"
done
echo "== 4 rahmenplan_vorab.json"
ausfuehren=()
if [[ $(id -u) == 0 ]]; then
    ausfuehren=(runuser -u claude -- env HOME="${HOME_CLAUDE:-/tmp/kopie_claude}" DOTNET_CLI_HOME="${HOME_CLAUDE:-/tmp/kopie_claude}")
fi
"${ausfuehren[@]}" env LERNPLATTFORM_VORAB_SCHREIBEN=1 dotnet test --project tests/Lernplattform.Tests -c Release -- \
    --filter-method "*Tabelle_GleichDerRechnung" | tail -3
echo "fertig: jetzt Zaehltests nachziehen und alle Tests laufen lassen"
