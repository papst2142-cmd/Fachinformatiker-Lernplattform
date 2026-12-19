#!/bin/bash
# Phase 1 (Plan GP-14 Schritte 6-8, Weisung GP-47): Godot-Teil fuer die echten Pakete exportieren; derselbe Weg wie im Lauf
# godot_spiel (Job "godot"), aber als ein Werkzeug fuer baue_release.sh (ci.yml und release.yml rufen es ueber
# baue_release.sh, dadurch bleiben beide Ablaeufe fast unveraendert).
#   export.sh windows <zielordner>   -> <zielordner>/Spiel.exe und data_Lernplattform.Godot_windows_x86_64/ (Windows-Runner)
#   export.sh android <zielordner>   -> <zielordner>/Spiel.apk (Spender fuer einbauen.sh) und godot-lib.template_release.aar
#   export.sh linux <zielordner>     -> <zielordner>/Spiel und data_Lernplattform.Godot_linuxbsd_x86_64/ (Welle 2, GP-58)
#   export.sh osx-arm64|osx-x64 <zielordner> -> <zielordner>/Spiel.app (Welle 2, GP-58): Godot liefert fuer macOS nur eine
#     Vorlage fuer beide Prozessoren (universal); auf einem Mac wird das Programm danach auf den Prozessor des Pakets
#     verkleinert (lipo -thin), der .NET-Teil des anderen Prozessors entfernt und das Buendel neu (ad hoc) signiert.
#   S 0.82.0 (Weisung P12-959): dritter Wert "werkzeug" exportiert statt des Spiels die 3D-Ansicht des Stadtbau-Werkzeugs
#     (src/Stadtbau.Godot): <zielordner>/Ansicht.exe bzw. Ansicht und data_Stadtbau.Godot_<system>_x86_64/ (nur windows, linux).
# Holt Godot 4.6.3 (.NET) und die Vorlagen selbst (Pruefsummen fest in holen.sh bzw. hier), wenn GODOT nicht gesetzt ist.
# Die Android-Spender-APK wird mit einem Wegwerf-Schluessel signiert: einbauen.sh nimmt nur assets/ und lib/ heraus und
# signiert die fertige Lernplattform-APK mit dem Schluessel der Lernplattform (Release-Schluessel oder Testschluessel).
set -euo pipefail
WAS=$1; mkdir -p "$2"; ZIEL=$(cd "$2" && pwd)   # macOS kennt realpath -m nicht
WURZEL=$(cd "$(dirname "$0")/../.." && pwd)
PROJEKT=Lernplattform.Godot; NAME=Spiel
if [ "${3:-}" = "werkzeug" ]; then
  PROJEKT=Stadtbau.Godot; NAME=Ansicht
  case "$1" in windows|linux) ;; *) echo "FEHLER: die Ansicht des Werkzeugs gibt es nur fuer windows und linux"; exit 1 ;; esac
elif [ -n "${3:-}" ]; then echo "FEHLER: unbekannt ${3} (nur werkzeug)"; exit 1; fi
V=4.6.3
U="https://github.com/godotengine/godot/releases/download/${V}-stable"
VORLAGEN="Godot_v${V}-stable_mono_export_templates.tpz"
SHA_VORLAGEN=6756c4c45cc711652fab0f5fbb75459f372f1f4b6cca6bb48e8953c25369418845c8cc39fcda0756effd69d0ecaf50e5653ebb9233b8e33f3bde5d8a81635168
SHA_WIN=87e265d354f3f71971a90eab70bcb18bcaf1698686c403051c57e30d6a8478cb670e25341867e7d9b66fa1f0761c9cc38d0ae7253154a4b2b21a84b09896625f
SHA_MAC=8c4c1c83a7a3e1cfc845e0fd4b4cdefd6f1cc662f63378c22a551b50f31965f2a633b7bf7c84ab530847e0fddb5dadc1128e04e87918618dd76c75d66eb67bb9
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
    z="Godot_v${V}-stable_mono_macos.universal.zip"
    if [ ! -d "$LAGER/mac" ]; then
      bash "$WURZEL/werkzeuge/godot/laden.sh" "$LAGER/$z" "$U/$z"
      echo "$SHA_MAC  $LAGER/$z" | sha512
      auspacken "$LAGER/$z" "$LAGER/mac"; rm "$LAGER/$z"
    fi
    GODOT=$(find "$LAGER/mac" -path "*.app/Contents/MacOS/Godot" -type f | head -n 1)
  else
    [ -d "$HOME/godot/Godot_v${V}-stable_mono_linux_x86_64" ] || bash "$WURZEL/werkzeuge/godot/holen.sh"
    GODOT="$HOME/godot/Godot_v${V}-stable_mono_linux_x86_64/Godot_v${V}-stable_mono_linux.x86_64"
  fi
fi
test -x "$GODOT" || { echo "FEHLER: Godot fehlt: $GODOT"; exit 1; }
# nur die noetigen Vorlagen (die ganze Datei hat 1,9 GB ausgepackt)
case "$WAS" in
  windows) noetig=(templates/version.txt templates/icudt_godot.dat templates/windows_release_x86_64.exe templates/windows_release_x86_64_console.exe) ;;
  android) noetig=(templates/version.txt templates/android_source.zip templates/android_release.apk) ;;
  linux) noetig=(templates/version.txt templates/linux_release.x86_64) ;;
  osx-arm64|osx-x64) noetig=(templates/version.txt templates/macos.zip) ;;
  *) echo "FEHLER: unbekannt $WAS (windows|android|linux|osx-arm64|osx-x64)"; exit 1 ;;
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
    # GU-11 Punkt 2: eigene Lieder MP3/FLAC brauchen miniaudio (SoundFlow) im .NET-Teil des Spiels
    if [ "$PROJEKT" = Lernplattform.Godot ]; then test -f "$ZIEL/data_${PROJEKT}_windows_x86_64/miniaudio.dll" || { echo "FEHLER: miniaudio.dll (SoundFlow) fehlt im Spiel"; exit 1; }; fi
    ;;
  android)
    schl=$(mktemp -d)
    keytool -genkeypair -keystore "$schl/spender.keystore" -alias spender -keyalg RSA -keysize 2048 -validity 1000 \
      -storepass spender -keypass spender -dname "CN=Godot-Spender nur Bau" > /dev/null
    export GODOT_ANDROID_KEYSTORE_RELEASE_PATH="$schl/spender.keystore" GODOT_ANDROID_KEYSTORE_RELEASE_USER=spender GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD=spender
    mkdir -p "$HOME/.config/godot"
    printf '[gd_resource type="EditorSettings" format=3]\n\n[resource]\nexport/android/android_sdk_path = "%s"\nexport/android/java_sdk_path = "%s"\n' \
      "$ANDROID_HOME" "${JAVA_HOME_17_X64:-$JAVA_HOME}" > "$HOME/.config/godot/editor_settings-4.6.tres"
    rm -rf android
    timeout 2400 "$GODOT" --headless --install-android-build-template --export-release "Android" "$ZIEL/Spiel.apk" > "$LAGER/export_android.log" 2>&1 || true
    # Weisung L-77: Fehlerzeilen samt den Zeilen nach "What went wrong" (Gradle) direkt ins Protokoll
    bash "$WURZEL/werkzeuge/godot/fehlerzeilen.sh" "$LAGER/export_android.log"
    test -f "$ZIEL/Spiel.apk" || { echo "FEHLER: Spiel.apk fehlt"; tail -40 "$LAGER/export_android.log"; exit 1; }
    cp android/build/libs/release/godot-lib.template_release.aar "$ZIEL/"
    rm -rf "$schl"
    ;;
  linux)
    grenze 1800 "$GODOT" --headless --export-release "Linux" "$ZIEL/$NAME" > "$LAGER/export_linux_$NAME.log" 2>&1 || true
    grep -aE "ERROR|WARNING" "$LAGER/export_linux_$NAME.log" | grep -av "include_filter\|exclude_filter\|EditorSettings not" || true
    test -x "$ZIEL/$NAME" || { echo "FEHLER: $NAME fehlt oder ist nicht ausfuehrbar"; bash "$WURZEL/werkzeuge/godot/fehlerzeilen.sh" "$LAGER/export_linux_$NAME.log"; tail -40 "$LAGER/export_linux_$NAME.log"; exit 1; }
    test -f "$ZIEL/data_${PROJEKT}_linuxbsd_x86_64/$PROJEKT.dll" || { echo "FEHLER: .NET-Teil von $NAME fehlt"; exit 1; }
    if [ "$PROJEKT" = Lernplattform.Godot ]; then test -f "$ZIEL/data_${PROJEKT}_linuxbsd_x86_64/libminiaudio.so" || { echo "FEHLER: libminiaudio.so (SoundFlow) fehlt im Spiel"; exit 1; }; fi
    ;;
  osx-arm64|osx-x64)
    rm -rf "$ZIEL/Spiel.app"
    grenze 1800 "$GODOT" --headless --export-release "macOS" "$ZIEL/Spiel.app" > "$LAGER/export_macos.log" 2>&1 || true
    grep -aE "ERROR|WARNING" "$LAGER/export_macos.log" | grep -av "include_filter\|exclude_filter\|EditorSettings not" || true
    inhalt="$ZIEL/Spiel.app/Contents"
    prog=$(find "$inhalt/MacOS" -maxdepth 1 -type f | head -n 1)
    test -n "$prog" && test -x "$prog" || { echo "FEHLER: Programm im Spiel.app fehlt"; bash "$WURZEL/werkzeuge/godot/fehlerzeilen.sh" "$LAGER/export_macos.log"; tail -40 "$LAGER/export_macos.log"; exit 1; }
    case "$WAS" in osx-arm64) arch=arm64; anders=x86_64 ;; *) arch=x86_64; anders=arm64 ;; esac
    test -f "$inhalt/Resources/data_Lernplattform.Godot_macos_${arch}/Lernplattform.Godot.dll" || { echo "FEHLER: .NET-Teil ($arch) fehlt"; exit 1; }
    # GU-11 Punkt 2: miniaudio (SoundFlow) fuer eigene Lieder MP3/FLAC; Ort im Spiel.app wird ausgegeben
    mini=$(find "$inhalt" -name libminiaudio.dylib | grep -v "_macos_${anders}/" | head -n 1)
    test -n "$mini" || { echo "FEHLER: libminiaudio.dylib (SoundFlow, $arch) fehlt im Spiel"; exit 1; }
    echo "miniaudio im Spiel: ${mini#$ZIEL/}"
    # nur der .NET-Teil des eigenen Prozessors ins Paket (der andere waere rund 110 MB Ballast)
    rm -rf "$inhalt/Resources/data_Lernplattform.Godot_macos_${anders}"
    if [ "$MAC" = 1 ]; then
      lipo "$prog" -thin "$arch" -output "$prog.duenn" && mv "$prog.duenn" "$prog" && chmod +x "$prog"
      codesign --force --deep --sign - "$ZIEL/Spiel.app"
      codesign --verify --deep --strict "$ZIEL/Spiel.app" && echo "Spiel.app: Signatur (ad hoc) gueltig"
      lipo -info "$prog"
    else
      echo "Hinweis: kein Mac, Programm bleibt universal (nur zum Ansehen, nicht fuer ein Paket)"
    fi
    ;;
esac
echo "Export $WAS: $((SECONDS - s)) s"; du -sh "$ZIEL"/* | head -5
