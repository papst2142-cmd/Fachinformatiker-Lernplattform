#!/bin/bash
# Vor dem Start des Emulators (pre-emulator-launch-script): das Geraeteprofil pixel_c bringt eine Hardware-Tastatur mit; dann
# zeigt Godot nie die Bildschirmtastatur (GodotEditText.showKeyboard kehrt bei hasHardwareKeyboard sofort zurueck, Lauf
# 51485008769). Das echte Tablet hat keine: hw.keyboard=no. Eigene Datei, weil der Runner jede Zeile des Skripts einzeln startet.
set -euo pipefail
n=0
for c in $(ls "${ANDROID_AVD_HOME:-$HOME/.android/avd}"/*.avd/config.ini "$HOME"/.android/avd/*.avd/config.ini 2>/dev/null | sort -u); do
  [ -f "$c" ] || continue
  # Lauf 51494307134: hw.keyboard=no allein reichte nicht (Android meldete weiter keysexposed-qwerty); pixel_c hat dazu einen
  # Tastatur-Deckel (hw.keyboard.lid=yes), auch der kommt weg
  sed -i '/^hw\.keyboard[ =]/d; /^hw\.keyboard\.lid[ =]/d' "$c"
  printf 'hw.keyboard=no\nhw.keyboard.lid=no\n' >> "$c"
  echo "$c: $(grep -E '^hw\.(keyboard|device\.name)' "$c" | tr '\n' ' ')"
  n=$((n + 1))
done
[ $n -gt 0 ] || { echo "FEHLER: keine config.ini eines AVD gefunden"; exit 1; }
