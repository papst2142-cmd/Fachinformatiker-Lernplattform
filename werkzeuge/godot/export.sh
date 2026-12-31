#!/bin/bash
# Phase 1 (Plan GP-14 Schritte 6-8, Weisung GP-47): Godot-Teil fuer die echten Pakete exportieren; derselbe Weg wie im Lauf
# godot_spiel (Job "godot"), aber als ein Werkzeug fuer baue_release.sh (ci.yml und release.yml rufen es ueber
# baue_release.sh, dadurch bleiben beide Ablaeufe fast unveraendert).
#   export.sh windows <zielordner>   -> <zielordner>/Spiel.exe und data_Lernplattform.Godot_windows_x86_64/ (Windows-Runner)
#   export.sh android <zielordner>   -> <zielordner>/Spiel.apk (Spender fuer einbauen.sh) und godot-lib.template_release.aar
#     mit EXPORT_PROGRAMM=1 (Plan EE-28 Punkt 2) ist Spiel.apk das eine Programm (preset_programm.py: echte Kennung, Version aus
#     Directory.Build.props, Symbol in der App-Liste); baue_release.sh signiert es danach mit dem Schluessel der Lernplattform neu
#   export.sh linux <zielordner>     -> <zielordner>/Spiel und data_Lernplattform.Godot_linuxbsd_x86_64/ (Welle 2, GP-58)
#   export.sh osx-arm64|osx-x64 <zielordner> -> <zielordner>/Spiel.app (Welle 2, GP-58): seit Godot 4.8 (A 1.66.2, Weisung
#     GU-37 Frage 1a) exportiert Godot je Prozessor selbst (Vorlage "macOS arm64" bzw. "macOS x86_64",
#     binary_format/architecture); lipo -thin faellt weg, auf einem Mac wird das Buendel danach neu (ad hoc) signiert.
#   S 0.82.0 (Weisung P12-959): dritter Wert "werkzeug" exportiert statt des Spiels die 3D-Ansicht des Stadtbau-Werkzeugs
#     (src/Stadtbau.Godot): <zielordner>/Ansicht.exe bzw. Ansicht und data_Stadtbau.Godot_<system>_x86_64/ (windows, linux);
#     S 0.84.0 (Weisung GU-45j): auch android (<zielordner>/Ansicht.apk als Spender fuer einbauen.sh und die Godot-Bibliothek).
#   export.sh android-x64 <zielordner> [werkzeug] -> <zielordner>/<Spiel|Ansicht>_x86_64.apk (Preset "Android Emulator", nur fuer
#     die Emulator-Probe, nie ausgeliefert) und die Godot-Bibliothek.
# Holt Godot 4.8 (.NET) und die Vorlagen selbst (Pruefsummen fest in holen.sh bzw. hier), wenn GODOT nicht gesetzt ist.
# Die Android-Spender-APK wird mit einem Wegwerf-Schluessel signiert: einbauen.sh nimmt nur assets/ und lib/ heraus und
# signiert die fertige Lernplattform-APK mit dem Schluessel der Lernplattform (Release-Schluessel oder Testschluessel).
set -euo pipefail
WAS=$1; mkdir -p "$2"; ZIEL=$(cd "$2" && pwd)   # macOS kennt realpath -m nicht
WURZEL=$(cd "$(dirname "$0")/../.." && pwd)
PROJEKT=Lernplattform.Godot; NAME=Spiel
if [ "${3:-}" = "werkzeug" ]; then
  PROJEKT=Stadtbau.Godot; NAME=Ansicht
  case "$1" in windows|linux|android|android-x64) ;; *) echo "FEHLER: die Ansicht des Werkzeugs gibt es nur fuer windows, linux und android"; exit 1 ;; esac
elif [ -n "${3:-}" ]; then echo "FEHLER: unbekannt ${3} (nur werkzeug)"; exit 1; fi
V=4.8
U="https://github.com/godotengine/godot/releases/download/${V}-stable"
VORLAGEN="Godot_v${V}-stable_mono_export_templates.tpz"
SHA_VORLAGEN=50110c0834c8a5bd183aba85842d6836798084f22f25874d8289f2a4605e2192b732aba35d9298deb46314765f36f8461526fa655f0660fc58495535b130992c
SHA_WIN=949d5e8cb5c6e59d6c62ba925e41eb944500a11f5bf3f1959bfc6adf7b416b61229814de9a9ab6f834f40db6324c7a7dd76c16bdd631a7829d1e128c234fca79
# Godot 4.8 hat keinen universal-Editor fuer macOS mehr: Editor je Prozessor des Runners (macos-15 arm64, macos-15-intel x86_64)
SHA_MAC_ARM64=bc0f45b37ae5ba971d2d679f6094801ed7dce044e8fe83d09079fc2d4ab5b0263a22b642e5a55c57ba5922b18028d0e52f60c13b9355bbcd8de11cf65961ef11
SHA_MAC_X86_64=8ccd66d914261b497b1c8d763cac8e622ff9acf8731c470d6160e2c56c8b960449df8b710374200084f2cfd4424c1f63d87183e7919709c2a4df825a7e48c496
MAC=0
case "$(uname -s)" in MINGW*|MSYS*|CYGWIN*) WIN=1 ;; Darwin) WIN=0; MAC=1 ;; *) WIN=0 ;; esac
# macOS hat kein sha512sum und kein timeout (Bordmittel: shasum). Weisung L-80 (G1, SL 592/597): bis A 1.66.0 lief der Befehl
# am Mac darum ohne Grenze (Godot-Import hing in godot_spiel 56/60/70/71/72 bis zur Jobgrenze); jetzt ueberall der Wachhund
# (Rueckgabe 124, Prozessbaum und Faden-Stapel ins Protokoll, ganzer Prozessbaum beendet)
sha512() { if command -v sha512sum >/dev/null; then sha512sum -c -; else shasum -a 512 -c -; fi; }
grenze() { bash "$WURZEL/werkzeuge/ci/wachhund.sh" grenze "$@"; }
LAGER=${GODOT_LAGER:-$HOME/godot_lager}
mkdir -p "$LAGER" "$ZIEL"
# Godot ist auf Windows ein natives Programm: Pfade als Windows-Pfade uebergeben
nativ() { if [ "$WIN" = 1 ]; then cygpath -w "$1"; else printf '%s' "$1"; fi; }

auspacken() { # $1 zip, $2 Ziel, Rest: Eintraege (leer = alles)
  local zip=$1 ziel=$2; shift 2
  if command -v unzip >/dev/null; then unzip -q -o "$zip" "$@" -d "$ziel"
  else 7z x -y -bd -o"$ziel" "$zip" "$@" > /dev/null; fi
}

if [ "$WIN" = 1 ]; then
  VORLAGEN_ORT="$APPDATA/Godot/export_templates/${V}.stable.mono"
elif [ "$MAC" = 1 ]; then
  VORLAGEN_ORT="$HOME/Library/Application Support/Godot/export_templates/${V}.stable.mono"
else
  VORLAGEN_ORT="$HOME/.local/share/godot/export_templates/${V}.stable.mono"
fi
if [ -z "${GODOT:-}" ]; then
  if [ "$WIN" = 1 ]; then
    z="Godot_v${V}-stable_mono_win64.zip"
    if [ ! -d "$LAGER/win" ]; then
      bash "$WURZEL/werkzeuge/godot/laden.sh" "$LAGER/$z" "$U/$z"
      echo "$SHA_WIN  $LAGER/$z" | sha512
      auspacken "$LAGER/$z" "$LAGER/win"; rm "$LAGER/$z"
    fi
    GODOT=$(find "$LAGER/win" -name "Godot_v${V}-stable_mono_win64_console.exe" | head -n 1)
  elif [ "$MAC" = 1 ]; then
    case "$(uname -m)" in arm64) marc=arm64; msha=$SHA_MAC_ARM64 ;; *) marc=x86_64; msha=$SHA_MAC_X86_64 ;; esac
    z="Godot_v${V}-stable_mono_macos.${marc}.zip"
    if [ ! -d "$LAGER/mac_$marc" ]; then
      bash "$WURZEL/werkzeuge/godot/laden.sh" "$LAGER/$z" "$U/$z"
      echo "$msha  $LAGER/$z" | sha512
      auspacken "$LAGER/$z" "$LAGER/mac_$marc"; rm "$LAGER/$z"
    fi
    GODOT=$(find "$LAGER/mac_$marc" -path "*.app/Contents/MacOS/Godot" -type f | head -n 1)
  else
    [ -d "$HOME/godot/Godot_v${V}-stable_mono_linux_x86_64" ] || bash "$WURZEL/werkzeuge/godot/holen.sh"
    GODOT="$HOME/godot/Godot_v${V}-stable_mono_linux_x86_64/Godot_v${V}-stable_mono_linux.x86_64"
  fi
fi
test -x "$GODOT" || { echo "FEHLER: Godot fehlt: $GODOT"; exit 1; }
# nur die noetigen Vorlagen (die ganze Datei hat 1,9 GB ausgepackt)
case "$WAS" in
  windows) noetig=(templates/version.txt templates/icudt_godot.dat templates/windows_release_x86_64.exe templates/windows_release_x86_64_console.exe) ;;
  android|android-x64) noetig=(templates/version.txt templates/android_source.zip templates/android_release.apk) ;;
  linux) noetig=(templates/version.txt templates/linux_release.x86_64) ;;
  osx-arm64|osx-x64) noetig=(templates/version.txt templates/macos.zip) ;;
  *) echo "FEHLER: unbekannt $WAS (windows|android|android-x64|linux|osx-arm64|osx-x64)"; exit 1 ;;
esac
fehlt=0
for n in "${noetig[@]}"; do [ -f "$VORLAGEN_ORT/${n#templates/}" ] || fehlt=1; done
if [ "$fehlt" = 1 ]; then
  bash "$WURZEL/werkzeuge/godot/laden.sh" "$LAGER/$VORLAGEN" "$U/$VORLAGEN"
  echo "$SHA_VORLAGEN  $LAGER/$VORLAGEN" | sha512
  rm -rf "$LAGER/vorlagen"; auspacken "$LAGER/$VORLAGEN" "$LAGER/vorlagen" "${noetig[@]}"; rm "$LAGER/$VORLAGEN"
  mkdir -p "$VORLAGEN_ORT"; cp "$LAGER"/vorlagen/templates/* "$VORLAGEN_ORT/"
fi
echo "Godot: $GODOT; Vorlagen: $(ls "$VORLAGEN_ORT" | tr '\n' ' ')"

s=$SECONDS
dotnet run --project "$WURZEL/werkzeuge/godot/erzeuger" -c Release -- "$WURZEL" "$WURZEL/src/$PROJEKT/daten"
cd "$WURZEL/src/$PROJEKT"
# Weisung L-80: Import-Grenze 600 s (vorher 1800, am Mac ohne Wirkung; normal 1-4 Minuten); ein Haenger ist rot mit Stapeln
{ grenze 600 "$GODOT" --headless --import 2>&1; echo "$?" > "$LAGER/import_rc"; } | grep -aE "ERROR|SHADER|^FEHLER|^Wachhund" | grep -av "EditorSettings not" || true
if [ "$(cat "$LAGER/import_rc")" = 124 ]; then echo "FEHLER: Godot-Import nach 600 s nicht fertig (Haenger, SL 592)"; exit 1; fi
dotnet build -c Debug 2>&1 | grep -E " error |Build succeeded" | sort -u
echo "Erzeuger und Import: $((SECONDS - s)) s"

s=$SECONDS
# Weisung EE-W14 (Plan EE-7 Abschnitt 2 Punkt 3): Arkade-Pakete der Arkade-Liste. PC und Mac: Ordner arkade/ neben dem Programm
# (Mac: Spiel.app/Contents/Resources/arkade); Android: vor dem Export nach arkade_apk/ im Projekt (Preset nimmt arkade_apk/* mit),
# das Spiel kopiert sie beim ersten Start in den Datenordner (die Paket-Pruefung der Grundlage liest echte Dateien)
if [ "$PROJEKT" = Lernplattform.Godot ]; then
  case "$WAS" in
    android|android-x64) ARKADE=$WURZEL/src/$PROJEKT/arkade_apk ;;
    *) ARKADE=$LAGER/arkade_pakete ;;
  esac
  rm -rf "$ARKADE"
  if [ -n "${ARKADE_FERTIG:-}" ]; then
    # Weisung EE-W57 F1 a: im CI-Lauf einmal gebaut (Job "arkade (Pakete einmal bauen)"), hier nur nach Pruefung uebernommen:
    # gleicher Kopf, jede Datei mit gleicher SHA-256, keine fehlt oder ist zu viel, jedes Spiel der Arkade-Liste da
    case "$ARKADE_FERTIG" in /*|[A-Za-z]:*) fertig=$ARKADE_FERTIG ;; *) fertig=$WURZEL/$ARKADE_FERTIG ;; esac
    python3 -I "$WURZEL/werkzeuge/godot/arkade_fertig.py" pruefen "$fertig" "$(git -C "$WURZEL" rev-parse HEAD)" \
      "$WURZEL/src/Lernplattform.Godot/src/Logik/ArkadeListe.cs" || { echo "FEHLER: Arkade-Pakete aus $fertig nicht geprueft fertig"; exit 1; }
    mkdir -p "$ARKADE"
    cp -r "$fertig/pakete/." "$ARKADE/"
  else
    GODOT=$GODOT bash "$WURZEL/werkzeuge/godot/arkade_pakete.sh" "$ARKADE"
  fi
  cd "$WURZEL/src/$PROJEKT"
fi
case "$WAS" in
  windows)
    # Lauf 48172415648: der Export war fertig (Dateien vollstaendig), aber Godot beendete sich unter Windows nicht und lief
    # bis zur Zeitgrenze (1800 s; erster Lauf 17 s). Darum: im Hintergrund starten, auf "[ DONE ] savepack" und eine
    # 10 s lang unveraenderte Spiel.exe warten, dann Godot beenden; hoechstens 900 s.
    log="$LAGER/export_windows_$NAME.log"; rm -f "$log"
    "$GODOT" --headless --export-release "Windows" "$(nativ "$ZIEL/$NAME.exe")" > "$log" 2>&1 &
    pid=$!; groesse=-1; still=0
    for ((t = 0; t < 900; t += 5)); do
      kill -0 "$pid" 2>/dev/null || break
      if grep -a "DONE" "$log" | grep -aq "savepack" && [ -f "$ZIEL/$NAME.exe" ]; then
        g=$(stat -c %s "$ZIEL/$NAME.exe")
        if [ "$g" = "$groesse" ]; then still=$((still + 5)); else still=0; groesse=$g; fi
        if [ "$still" -ge 10 ]; then
          echo "Godot-Export fertig nach $t s, Godot endet nicht von selbst: beenden"
          kill -9 "$pid" 2>/dev/null || true
          taskkill //F //T //IM "$(basename "$GODOT")" > /dev/null 2>&1 || true
          taskkill //F //T //IM "$(basename "$GODOT" | sed 's/_console//')" > /dev/null 2>&1 || true
          break
        fi
      fi
      sleep 5
    done
    if kill -0 "$pid" 2>/dev/null; then echo "FEHLER: Godot-Export nach 900 s nicht fertig"; kill -9 "$pid" || true; bash "$WURZEL/werkzeuge/godot/fehlerzeilen.sh" "$log"; tail -40 "$log"; exit 1; fi
    wait "$pid" 2>/dev/null || true
    grep -a "DONE" "$log" | grep -aq "savepack" || { echo "FEHLER: Godot-Export ohne savepack DONE"; bash "$WURZEL/werkzeuge/godot/fehlerzeilen.sh" "$log"; tail -40 "$log"; exit 1; }
    grep -aE "ERROR|WARNING" "$log" | grep -av "include_filter\|exclude_filter\|EditorSettings not" || true
    test -f "$ZIEL/$NAME.exe" || { echo "FEHLER: $NAME.exe fehlt"; bash "$WURZEL/werkzeuge/godot/fehlerzeilen.sh" "$log"; tail -40 "$log"; exit 1; }
    test -f "$ZIEL/data_${PROJEKT}_windows_x86_64/$PROJEKT.dll" || { echo "FEHLER: .NET-Teil von $NAME fehlt"; exit 1; }
    # EE-W29 Punkt 1 (Nico 26.12.: "zwei Dateien"): das Spiel liefert unter Windows Spiel.exe und Spiel.pck getrennt aus
    # (embed_pck=false; erster Start schneller). Der Export muss dann Spiel.pck neben Spiel.exe legen; die Erststart-Probe
    # baut als Gegenprobe denselben Export eingebettet (dann darf keine Spiel.pck dort liegen).
    if [ "$PROJEKT" = Lernplattform.Godot ]; then
      if awk '/^\[preset\.0\.options\]$/{p=1;next} /^\[/{p=0} p' export_presets.cfg | grep -qx "binary_format/embed_pck=false"; then
        test -s "$ZIEL/$NAME.pck" || { echo "FEHLER: $NAME.pck fehlt (embed_pck=false)"; exit 1; }
      else
        test ! -e "$ZIEL/$NAME.pck" || { echo "FEHLER: $NAME.pck liegt da, obwohl das Paket eingebettet ist"; exit 1; }
      fi
    fi
    # GU-11 Punkt 2: eigene Lieder MP3/FLAC brauchen miniaudio (SoundFlow) im .NET-Teil des Spiels
    if [ "$PROJEKT" = Lernplattform.Godot ]; then test -f "$ZIEL/data_${PROJEKT}_windows_x86_64/miniaudio.dll" || { echo "FEHLER: miniaudio.dll (SoundFlow) fehlt im Spiel"; exit 1; }; fi
    if [ "$PROJEKT" = Lernplattform.Godot ]; then rm -rf "$ZIEL/arkade"; cp -r "$ARKADE" "$ZIEL/arkade"; fi
    ;;
  android|android-x64)
    # S 0.83.1: Spender-APK heisst wie das Programm (Spiel.apk, Ansicht.apk); android-x64 nur fuer den Emulator
    if [ "$WAS" = android ]; then preset=Android; apkname="$NAME.apk"; else preset="Android Emulator"; apkname="${NAME}_x86_64.apk"; fi
    schl=$(mktemp -d)
    keytool -genkeypair -keystore "$schl/spender.keystore" -alias spender -keyalg RSA -keysize 2048 -validity 1000 \
      -storepass spender -keypass spender -dname "CN=Godot-Spender nur Bau" > /dev/null
    export GODOT_ANDROID_KEYSTORE_RELEASE_PATH="$schl/spender.keystore" GODOT_ANDROID_KEYSTORE_RELEASE_USER=spender GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD=spender
    mkdir -p "$HOME/.config/godot"
    printf '[gd_resource type="EditorSettings" format=3]\n\n[resource]\nexport/android/android_sdk_path = "%s"\nexport/android/java_sdk_path = "%s"\n' \
      "$ANDROID_HOME" "${JAVA_HOME_17_X64:-$JAVA_HOME}" > "$HOME/.config/godot/editor_settings-4.8.tres"
    rm -rf android
    if [ "$PROJEKT" = Lernplattform.Godot ]; then
      # U6 (EE-W33 Frage 1 = a): Update der einen APK ueber das Plugin LernUpdate (android_plugin/, Godot-Android-Plugin v2).
      # Zwei Schritte: 1. Bau-Vorlage einrichten wie --install-android-build-template (ExportTemplateManager::
      # install_android_template_from_file: android/.build_version = templates/version.txt, android/build/.gdignore,
      # android_source.zip nach android/build), 2. plugin_einbauen.sh, dann Export ohne Neueinrichtung (use_gradle_build=true).
      mkdir -p android/build
      cp "$VORLAGEN_ORT/version.txt" android/.build_version
      : > android/build/.gdignore
      unzip -q -o "$VORLAGEN_ORT/android_source.zip" -d android/build
      bash "$WURZEL/werkzeuge/godot/plugin_einbauen.sh" .
      # Plan EE-28 Punkt 2: EXPORT_PROGRAMM=1 (baue_release.sh android) exportiert das eine Programm: Kennung, Versionscode/-name
      # und Symbol aus preset_programm.py, nur fuer diesen Export (export_presets.cfg danach wieder wie eingecheckt)
      if [ "${EXPORT_PROGRAMM:-0}" = 1 ]; then
        cp export_presets.cfg "$LAGER/export_presets.cfg.eingecheckt"
        trap 'cp "$LAGER/export_presets.cfg.eingecheckt" "$WURZEL/src/$PROJEKT/export_presets.cfg"' EXIT
        python3 -I "$WURZEL/werkzeuge/godot/preset_programm.py" export_presets.cfg "$WURZEL/Directory.Build.props" "$preset"
      fi
      timeout 2400 "$GODOT" --headless --export-release "$preset" "$ZIEL/$apkname" > "$LAGER/export_android.log" 2>&1 || true
      if [ "${EXPORT_PROGRAMM:-0}" = 1 ]; then cp "$LAGER/export_presets.cfg.eingecheckt" export_presets.cfg; trap - EXIT; fi
    else
      timeout 2400 "$GODOT" --headless --install-android-build-template --export-release "$preset" "$ZIEL/$apkname" > "$LAGER/export_android.log" 2>&1 || true
    fi
    # Weisung L-77: Fehlerzeilen samt den Zeilen nach "What went wrong" (Gradle) direkt ins Protokoll
    bash "$WURZEL/werkzeuge/godot/fehlerzeilen.sh" "$LAGER/export_android.log"
    test -f "$ZIEL/$apkname" || { echo "FEHLER: $apkname fehlt"; tail -40 "$LAGER/export_android.log"; exit 1; }
    if [ "$PROJEKT" = Lernplattform.Godot ]; then
      for k in "$ARKADE"/*/; do k=$(basename "$k"); unzip -l "$ZIEL/$apkname" | grep -q "arkade_apk/$k/spiel.pck" || { echo "FEHLER: Arkade-Paket $k fehlt in $apkname"; exit 1; }; done
      bash "$WURZEL/werkzeuge/godot/plugin_pruefen.sh" "$ZIEL/$apkname"
    fi
    cp android/build/libs/release/godot-lib.template_release.aar "$ZIEL/"
    rm -rf "$schl"
    ;;
  linux)
    grenze 1800 "$GODOT" --headless --export-release "Linux" "$ZIEL/$NAME" > "$LAGER/export_linux_$NAME.log" 2>&1 || true
    grep -aE "ERROR|WARNING" "$LAGER/export_linux_$NAME.log" | grep -av "include_filter\|exclude_filter\|EditorSettings not" || true
    test -x "$ZIEL/$NAME" || { echo "FEHLER: $NAME fehlt oder ist nicht ausfuehrbar"; bash "$WURZEL/werkzeuge/godot/fehlerzeilen.sh" "$LAGER/export_linux_$NAME.log"; tail -40 "$LAGER/export_linux_$NAME.log"; exit 1; }
    test -f "$ZIEL/data_${PROJEKT}_linuxbsd_x86_64/$PROJEKT.dll" || { echo "FEHLER: .NET-Teil von $NAME fehlt"; exit 1; }
    if [ "$PROJEKT" = Lernplattform.Godot ]; then test -f "$ZIEL/data_${PROJEKT}_linuxbsd_x86_64/libminiaudio.so" || { echo "FEHLER: libminiaudio.so (SoundFlow) fehlt im Spiel"; exit 1; }; fi
    if [ "$PROJEKT" = Lernplattform.Godot ]; then rm -rf "$ZIEL/arkade"; cp -r "$ARKADE" "$ZIEL/arkade"; fi
    ;;
  osx-arm64|osx-x64)
    rm -rf "$ZIEL/Spiel.app"
    case "$WAS" in osx-arm64) arch=arm64; anders=x86_64 ;; *) arch=x86_64; anders=arm64 ;; esac
    grenze 1800 "$GODOT" --headless --export-release "macOS $arch" "$ZIEL/Spiel.app" > "$LAGER/export_macos.log" 2>&1 || true
    grep -aE "ERROR|WARNING" "$LAGER/export_macos.log" | grep -av "include_filter\|exclude_filter\|EditorSettings not" || true
    inhalt="$ZIEL/Spiel.app/Contents"
    prog=$(find "$inhalt/MacOS" -maxdepth 1 -type f | head -n 1)
    test -n "$prog" && test -x "$prog" || { echo "FEHLER: Programm im Spiel.app fehlt"; bash "$WURZEL/werkzeuge/godot/fehlerzeilen.sh" "$LAGER/export_macos.log"; tail -40 "$LAGER/export_macos.log"; exit 1; }
    test -f "$inhalt/Resources/data_Lernplattform.Godot_macos_${arch}/Lernplattform.Godot.dll" || { echo "FEHLER: .NET-Teil ($arch) fehlt"; exit 1; }
    # GU-11 Punkt 2: miniaudio (SoundFlow) fuer eigene Lieder MP3/FLAC; Ort im Spiel.app wird ausgegeben
    mini=$(find "$inhalt" -name libminiaudio.dylib | grep -v "_macos_${anders}/" | head -n 1)
    test -n "$mini" || { echo "FEHLER: libminiaudio.dylib (SoundFlow, $arch) fehlt im Spiel"; exit 1; }
    echo "miniaudio im Spiel: ${mini#$ZIEL/}"
    # nur der .NET-Teil des eigenen Prozessors ins Paket (Godot 4.8 legt mit einer Architektur keinen zweiten an; bleibt als Schutz)
    rm -rf "$inhalt/Resources/data_Lernplattform.Godot_macos_${anders}"
    # GU-37 Frage 1a: das Programm muss genau den eigenen Prozessor enthalten (frueher lipo -thin, jetzt Godot selbst)
    if command -v lipo >/dev/null; then archs=$(lipo -archs "$prog"); nur=$([ "$archs" = "$arch" ] && echo ja || echo nein)
    else archs=$(file -b "$prog"); nur=$(echo "$archs" | grep -qi universal || ! echo "$archs" | grep -q "$arch" && echo nein || echo ja); fi
    echo "Programm im Spiel.app: $archs"
    [ "$nur" = ja ] || { echo "FEHLER: Programm im Spiel.app nicht nur $arch: $archs"; exit 1; }
    # EE-W14: Arkade-Pakete in Resources (vor der Signatur; im Ordner MacOS duerfen nur Programme liegen)
    cp -r "$ARKADE" "$inhalt/Resources/arkade"
    if [ "$MAC" = 1 ]; then
      codesign --force --deep --sign - "$ZIEL/Spiel.app"
      codesign --verify --deep --strict "$ZIEL/Spiel.app" && echo "Spiel.app: Signatur (ad hoc) gueltig"
      lipo -info "$prog"
    fi
    ;;
esac
echo "Export $WAS: $((SECONDS - s)) s"; du -sh "$ZIEL"/* | sed -n 1,5p   # sed liest alles: head braeche du mit SIGPIPE ab (pipefail, Rueckgabe 141), sobald ZIEL mehr als 5 Eintraege hat
