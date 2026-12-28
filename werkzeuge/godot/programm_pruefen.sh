#!/bin/bash
# Weisung EE-W35 Punkt 2 ("ein Programm": die CI baut nichts anderes als das Release): Pruefung eines Release-Bauteils, das
# baue_release.sh mit LERNPLATTFORM_EIN_PROGRAMM=1 gebaut hat. Dieselben Pruefungen wie die Jobs programm_desktop und programm_apk
# in eine_engine_u1.yml (dort stehen sie im Schritt selbst), dazu strenger: keine Datei mit "avalonia" im Namen (dort nur
# Avalonia.Base.dll), Starter und Godot-Export liegen nebeneinander (kein Ordner spiel/ der alten App), Versionscode der APK.
#   programm_pruefen.sh <win-x64|linux-x64|android> <release-ordner>   (Aufruf aus der Wurzel des Repos)
set -euo pipefail
teil=$1; rel=$2
PY=${PYTHON:-python3}
case "$teil" in
  win-x64|linux-x64)
    pub="$rel/arbeit-$teil/pub"
    case "$teil" in win-x64) starter=Lernplattform.exe; spiel=Spiel.exe; daten=data_Lernplattform.Godot_windows_x86_64 ;;
      *) starter=Lernplattform; spiel=Spiel; daten=data_Lernplattform.Godot_linuxbsd_x86_64 ;; esac
    ls -la "$pub/" | sed -n 1,30p   # sed liest alles: head braeche ls mit SIGPIPE ab (pipefail)
    "$PY" -I -c "import json,collections,sys;d=json.load(open(sys.argv[1],encoding='utf-8'));print(collections.Counter(d['dateien'].values()).most_common(40));print(sorted(d['bestandteile']))" \
      "$rel/release-$teil/lizenzen-$teil.json"
    test ! -e "$pub/Avalonia.Base.dll" || { echo "FEHLER: Avalonia im Paket"; exit 1; }
    ! find "$pub" -iname "*avalonia*" | grep . || { echo "FEHLER: Avalonia-Datei im Paket"; exit 1; }
    test -f "$pub/$starter" || { echo "FEHLER: Starter $starter fehlt"; exit 1; }
    test -f "$pub/$spiel" || { echo "FEHLER: Godot-Programm $spiel fehlt neben dem Starter"; exit 1; }
    test -d "$pub/$daten" || { echo "FEHLER: $daten fehlt neben dem Starter"; exit 1; }
    # Meldung GU-122 (Lauf 52290063187): nicht "test -e": die Windows-Shell (MSYS) findet "spiel" auch, wenn nur Spiel.exe da ist
    # (sie haengt .exe an und vergleicht ohne Gross/klein); darum der genaue Name in der Liste des Ordners
    ! ls -1A "$pub" | grep -qx "spiel" || { echo "FEHLER: alter Ordner spiel/ (App mit eingebautem Spiel) im Paket"; exit 1; }
    echo "PROGRAMM-DESKTOP $teil GRUEN"
    ;;
  android)
    git status --short -- src/Lernplattform.Godot/export_presets.cfg Directory.Build.props
    test -z "$(git status --short -- src/Lernplattform.Godot/export_presets.cfg)" || { echo "FEHLER: export_presets.cfg nach dem Bau veraendert"; exit 1; }
    a=$(ls "$rel"/release-android/*-android-arm64.apk)
    echo "== $a ($(stat -c %s "$a") Byte)"
    # Liste erst in eine Datei: grep -q beendet die Leitung frueh, unzip stirbt an SIGPIPE und pipefail meldet das als Fehlen
    inhalt=$(mktemp)
    unzip -l "$a" | awk '{print $4}' > "$inhalt"
    grep -E "^lib/" "$inhalt" | sort
    sed -E 's#/[^/]+$#/#' "$inhalt" | sort | uniq -c | sort -rn | sed -n 1,40p
    ! grep -E "^lib/" "$inhalt" | grep -v "^lib/arm64-v8a/" || { echo "FEHLER: andere ABI als arm64-v8a"; exit 1; }
    for t in lib/arm64-v8a/libgodot_android.so lib/arm64-v8a/libe_sqlite3.so lib/arm64-v8a/libminiaudio.so; do
      grep -qx "$t" "$inhalt" || { echo "FEHLER: $t fehlt"; exit 1; }
    done
    ! grep -i "avalonia" "$inhalt" || { echo "FEHLER: Avalonia-Datei in der APK"; exit 1; }
    bash werkzeuge/godot/plugin_pruefen.sh "$a"
    bt="$(ls -d "$ANDROID_HOME"/build-tools/* | sort -V | tail -n 1)"
    "$bt/aapt2" dump badging "$a" | grep -E "^package:|application-label:|launchable-activity"
    "$bt/aapt2" dump badging "$a" > "$inhalt.badging"
    grep -q "name='io.github.papst2142cmd.lernplattform'" "$inhalt.badging" || { echo "FEHLER: falsche Kennung"; exit 1; }
    bash werkzeuge/godot/apk_symbol.sh "$a"
    # Versionscode wie preset_programm.py (Stufe x 1 000 000 + Haupt x 10 000 + Neben x 100 + Fix aus Directory.Build.props)
    code=$("$PY" -I -c "import sys; sys.path.insert(0, 'werkzeuge/godot'); import preset_programm as p; print(p.version('Directory.Build.props', 0)[0])")
    grep -q "versionCode='$code'" "$inhalt.badging" || { echo "FEHLER: versionCode ungleich $code"; exit 1; }
    rm -f "$inhalt" "$inhalt.badging"
    echo "PROGRAMM-APK GRUEN"
    ;;
  *) echo "FEHLER: unbekanntes Bauteil $teil (win-x64|linux-x64|android)"; exit 1 ;;
esac
