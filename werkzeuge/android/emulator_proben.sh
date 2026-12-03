#!/usr/bin/env bash
# S 0.6.0: beide Emulator-Proben im selben Emulator nacheinander (Job android): zuerst das Update der Lernplattform
# (werkzeuge/android/update_probe.sh, n -> n+1 -> n+2, nur wenn ihre Probe-APKs gebaut wurden, also nicht in der Stufe
# werkzeug), dann das Update des Stadtbau-Werkzeugs (werkzeuge/stadtbau/update_probe.sh, n -> n+1). Rot, wenn eine rot ist.
# Welle A 0.98.0 (Weisung P12-315, Sammelliste 391): nach der Update-Probe der Lernplattform die Touch-Probe der Sticks mit
# der dort installierten Probe-APK n+2 (werkzeuge/android/touch_probe.sh); ihr Ergebnis steht am Ende von emulator_probe_update.txt.
# Seit A 0.99.0 Pflicht: rot macht den Job rot. Seit A 1.3.1 danach die Konfig-Probe (werkzeuge/android/konfig_probe.sh, Sammelliste 426),
# seit A 1.3.2 / S 0.61.1 mit Skalierung je Schritt und auch fuer das Werkzeug (Sammelliste 434/435). Seit A 1.49.0 danach die
# Vulkan-Probe (werkzeuge/android/vulkan_probe.sh, nur Messung).
# Aufruf: emulator_proben.sh <ergebnis lernplattform-bau> <ergebnis werkzeug-bau> (je "success" oder anderes)
set -u
rc=0
if [ "${1:-}" = success ]; then
  bash werkzeuge/android/update_probe.sh updateprobe-0/*-Signed.apk updateprobe-1/*-Signed.apk updateprobe-2/*-Signed.apk emulator_probe_update.txt || rc=1
  # Welle A 0.99.0 (Weisung P12-317, Nico a, Sammelliste 398): Touch-Probe ist Pflicht (zwei von zwei Durchgaengen); bis A 0.98.0
  # nur ein Hinweis, weil ein Fenster ueber dem Spiel die Finger abfing (Lauf 1116: Treffer LernText/Bildlauf statt Flaeche)
  bash werkzeuge/android/touch_probe.sh emulator_probe_update.txt \
    || { echo "FEHLER: Touch-Probe rot (Pflicht seit A 0.99.0), Einzelheiten in emulator_probe_update.txt" | tee -a emulator_probe_update.txt; rc=1; }
  # Welle Fehlerpruefung Teil 2 (Weisung P12-345, Sammelliste 426): Konfig-Probe (Dichte und Groesse aendern, keine neue Activity)
  bash werkzeuge/android/konfig_probe.sh emulator_probe_update.txt \
    || { echo "FEHLER: Konfig-Probe rot, Einzelheiten in emulator_probe_update.txt" | tee -a emulator_probe_update.txt; rc=1; }
  # Welle Grafik G4a (A 1.49.0): Vulkan-Probe im Emulator, nur Messung (nie rot), Zeilen am Ende von emulator_probe_update.txt
  bash werkzeuge/android/vulkan_probe.sh emulator_probe_update.txt
fi
if [ "${2:-}" = success ]; then
  adb uninstall io.github.papst2142cmd.lernplattform > /dev/null 2>&1 || true
  bash werkzeuge/stadtbau/update_probe.sh stadtbau-probe-0/*-Signed.apk stadtbau-probe-1/*-Signed.apk emulator_probe_stadtbau.txt || rc=1
  # S 0.61.1 (Weisung P12-350, Sammelliste 435): Konfig-Probe auch fuer das Werkzeug (gleiche Probe, eigenes Paket), mit der
  # nach der Update-Probe installierten Probe-APK (beide Stufen sind Probe-APKs; fehlt das Paket, wird n+1 installiert)
  if ! adb shell pm path io.github.papst2142cmd.stadtbau 2>/dev/null | grep -q package:; then
    adb install -r stadtbau-probe-1/*-Signed.apk > /dev/null 2>&1 || true
  fi
  bash werkzeuge/android/konfig_probe.sh emulator_probe_stadtbau.txt io.github.papst2142cmd.stadtbau \
    || { echo "FEHLER: Konfig-Probe Werkzeug rot, Einzelheiten in emulator_probe_stadtbau.txt" | tee -a emulator_probe_stadtbau.txt; rc=1; }
fi
exit $rc
