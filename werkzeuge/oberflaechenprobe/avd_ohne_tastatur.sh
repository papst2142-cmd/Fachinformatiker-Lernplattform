#!/bin/bash
# Vor dem Start des Emulators (pre-emulator-launch-script): das Geraeteprofil pixel_c bringt eine Hardware-Tastatur mit; dann
# zeigt Godot nie die Bildschirmtastatur (GodotEditText.showKeyboard kehrt bei hasHardwareKeyboard sofort zurueck, Lauf
# 51485008769). Das echte Tablet hat keine: hw.keyboard=no. Eigene Datei, weil der Runner jede Zeile des Skripts einzeln startet.
set -euo pipefail
n=0
for c in "${ANDROID_AVD_HOME:-$HOME/.android/avd}"/*.avd/config.ini "$HOME"/.android/avd/*.avd/config.ini; do
  [ -f "$c" ] || continue
  sed -i '/^hw\.keyboard[ =]/d' "$c"
  echo "hw.keyboard=no" >> "$c"
  echo "$c: $(grep -E '^hw\.(keyboard|device\.name)' "$c" | tr '\n' ' ')"
  n=$((n + 1))
done
[ $n -gt 0 ] || { echo "FEHLER: keine config.ini eines AVD gefunden"; exit 1; }
