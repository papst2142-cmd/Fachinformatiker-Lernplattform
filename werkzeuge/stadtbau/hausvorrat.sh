#!/usr/bin/env bash
# A 1.54.0 (Weisung H-01 Punkt 1a): schreibt den Hausnetz-Vorrat der aktiven Fassung von Stadt 1 neu
# (inhalte_csharp/spiel/hausvorrat/hausnetze.fihv, gilt fuer die Fassung in aktiv.json). Nie von Hand aendern: die Datei entsteht nur hier,
# aus dem frischen Bau aller Haeuser in allen Stufen, Jahreszeiten und Festen (HausVorratDateiTests.AlleFrisch).
# Nach jeder Aenderung an Hausbau, Texturen, Tueren oder Stadt 1 laufen lassen; der Test
# HausVorratDateiTests.Datei_GenauDieNetzeDesFrischenBaus_Bytegleich wird sonst rot.
# Aufruf aus der Wurzel des Repos: bash werkzeuge/stadtbau/hausvorrat.sh
set -euo pipefail
cd "$(dirname "$0")/../.."
LERNPLATTFORM_HAUSVORRAT_SCHREIBEN=1 dotnet test --project tests/Lernplattform.Tests -c Release -- \
  --filter-method "*HausVorratDateiTests.Schreiben_NurMitSchalter"
ls -l inhalte_csharp/spiel/hausvorrat/hausnetze.fihv
