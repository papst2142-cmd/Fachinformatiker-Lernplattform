#!/usr/bin/env bash
# S 0.6.0: beide Emulator-Proben im selben Emulator nacheinander (Job android): zuerst das Update der Lernplattform
# (werkzeuge/android/update_probe.sh, n -> n+1 -> n+2, nur wenn ihre Probe-APKs gebaut wurden, also nicht in der Stufe
# werkzeug), dann das Update des Stadtbau-Werkzeugs (werkzeuge/stadtbau/update_probe.sh, n -> n+1) und seit S 0.84.0
# das Update S 0.83.0 -> dieser Bau mit Daten Datei fuer Datei (werkzeuge/stadtbau/update_probe_alt_neu_android.sh). Rot, wenn eine rot ist.
# Die Touch-Probe der Sticks (A 0.98.0 bis A 1.66.3) galt dem alten Spiel und faellt mit ihm weg (A 1.67.0, Liste GU-46 A6);
# das Godot-Spiel hat seine Handy-Probe mit Finger-Ereignissen in godot_spiel.yml. Seit A 1.3.1 nach der Update-Probe die Konfig-Probe (werkzeuge/android/konfig_probe.sh, Sammelliste 426),
# seit A 1.3.2 / S 0.61.1 mit Skalierung je Schritt und auch fuer das Werkzeug (Sammelliste 434/435; die des Werkzeugs seit S 0.84.0
# in werkzeuge/stadtbau/ansicht_emulator.sh, weil nur dessen APK das Godot-Fenster hat).
# Aufruf: emulator_proben.sh <ergebnis lernplattform-bau> <ergebnis werkzeug-bau> (je "success" oder anderes)
set -u
rc=0
if [ "${1:-}" = success ]; then
  bash werkzeuge/android/update_probe.sh updateprobe-0/*-Signed.apk updateprobe-1/*-Signed.apk updateprobe-2/*-Signed.apk emulator_probe_update.txt || rc=1
  # Welle Fehlerpruefung Teil 2 (Weisung P12-345, Sammelliste 426): Konfig-Probe (Dichte und Groesse aendern, keine neue Activity)
  bash werkzeuge/android/konfig_probe.sh emulator_probe_update.txt \
    || { echo "FEHLER: Konfig-Probe rot, Einzelheiten in emulator_probe_update.txt" | tee -a emulator_probe_update.txt; rc=1; }
fi
if [ "${2:-}" = success ]; then
  adb uninstall io.github.papst2142cmd.lernplattform > /dev/null 2>&1 || true
  bash werkzeuge/stadtbau/update_probe.sh stadtbau-probe-0/*-Signed.apk stadtbau-probe-1/*-Signed.apk emulator_probe_stadtbau.txt || rc=1
  # Die Konfig-Probe des Werkzeugs (S 0.61.1, Sammelliste 435) laeuft seit S 0.84.0 in werkzeuge/stadtbau/ansicht_emulator.sh mit der
  # Emulator-APK mit Godot: die Probe-APKs hier haben kein Godot-Fenster mehr, und das Fenster ist das ganze Werkzeug
  # S 0.84.0 (Plan GU-55 T6): Update vom Stand S 0.83.0 (Tag vS0.83.0, Testschluessel dieses Laufs) auf diesen Bau, Datei fuer Datei;
  # fehlt die alte APK, ist das rot (kein stilles Weglassen)
  if ls stadtbau-alt/*-Signed.apk > /dev/null 2>&1; then
    bash werkzeuge/stadtbau/update_probe_alt_neu_android.sh stadtbau-alt/*-Signed.apk stadtbau-probe-0/*-Signed.apk emulator_probe_stadtbau_alt_neu.txt || rc=1
  else
    echo "FEHLER: APK S 0.83.0 (stadtbau-alt) fehlt, Update-Probe alt -> neu nicht gelaufen" | tee emulator_probe_stadtbau_alt_neu.txt; rc=1
  fi
fi
exit $rc
