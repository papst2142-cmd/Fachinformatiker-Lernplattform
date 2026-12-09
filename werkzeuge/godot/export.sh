#!/bin/bash
# Phase 1 (Plan GP-14 Schritte 6-8, Weisung GP-47): Godot-Teil fuer die echten Pakete exportieren; derselbe Weg wie im Lauf
# godot_spiel (Job "godot"), aber als ein Werkzeug fuer baue_release.sh (ci.yml und release.yml rufen es ueber
# baue_release.sh, dadurch bleiben beide Ablaeufe fast unveraendert).
#   export.sh windows <zielordner>   -> <zielordner>/Spiel.exe und data_Lernplattform.Godot_windows_x86_64/ (Windows-Runner)
#   export.sh android <zielordner>   -> <zielordner>/Spiel.apk (Spender fuer einbauen.sh) und godot-lib.template_release.aar
# Holt Godot 4.6.3 (.NET) und die Vorlagen selbst (Pruefsummen fest in holen.sh bzw. hier), wenn GODOT nicht gesetzt ist.
# Die Android-Spender-APK wird mit einem Wegwerf-Schluessel signiert: einbauen.sh nimmt nur assets/ und lib/ heraus und
# signiert die fertige Lernplattform-APK mit dem Schluessel der Lernplattform (Release-Schluessel oder Testschluessel).
set -euo pipefail
WAS=$1; ZIEL=$(realpath -m "$2")
WURZEL=$(cd "$(dirname "$0")/../.." && pwd)
V=4.6.3
U="https://github.com/godotengine/godot/releases/download/${V}-stable"
VORLAGEN="Godot_v${V}-stable_mono_export_templates.tpz"
SHA_VORLAGEN=6756c4c45cc711652fab0f5fbb75459f372f1f4b6cca6bb48e8953c25369418845c8cc39fcda0756effd69d0ecaf50e5653ebb9233b8e33f3bde5d8a81635168
SHA_WIN=87e265d354f3f71971a90eab70bcb18bcaf1698686c403051c57e30d6a8478cb670e25341867e7d9b66fa1f0761c9cc38d0ae7253154a4b2b21a84b09896625f
case "$(uname -s)" in MINGW*|MSYS*|CYGWIN*) WIN=1 ;; *) WIN=0 ;; esac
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
else
  VORLAGEN_ORT="$HOME/.local/share/godot/export_templates/${V}.stable.mono"
fi
if [ -z "${GODOT:-}" ]; then
  if [ "$WIN" = 1 ]; then
    z="Godot_v${V}-stable_mono_win64.zip"
    if [ ! -d "$LAGER/win" ]; then
      curl -sSfL -o "$LAGER/$z" "$U/$z"
      echo "$SHA_WIN  $LAGER/$z" | sha512sum -c -
      auspacken "$LAGER/$z" "$LAGER/win"; rm "$LAGER/$z"
    fi
    GODOT=$(find "$LAGER/win" -name "Godot_v${V}-stable_mono_win64_console.exe" | head -n 1)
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
  *) echo "FEHLER: unbekannt $WAS (windows|android)"; exit 1 ;;
esac
fehlt=0
for n in "${noetig[@]}"; do [ -f "$VORLAGEN_ORT/${n#templates/}" ] || fehlt=1; done
if [ "$fehlt" = 1 ]; then
  curl -sSfL -o "$LAGER/$VORLAGEN" "$U/$VORLAGEN"
  echo "$SHA_VORLAGEN  $LAGER/$VORLAGEN" | sha512sum -c -
  rm -rf "$LAGER/vorlagen"; auspacken "$LAGER/$VORLAGEN" "$LAGER/vorlagen" "${noetig[@]}"; rm "$LAGER/$VORLAGEN"
  mkdir -p "$VORLAGEN_ORT"; cp "$LAGER"/vorlagen/templates/* "$VORLAGEN_ORT/"
fi
echo "Godot: $GODOT; Vorlagen: $(ls "$VORLAGEN_ORT" | tr '\n' ' ')"

s=$SECONDS
dotnet run --project "$WURZEL/werkzeuge/godot/erzeuger" -c Release -- "$WURZEL" "$WURZEL/src/Lernplattform.Godot/daten"
cd "$WURZEL/src/Lernplattform.Godot"
timeout 1800 "$GODOT" --headless --import 2>&1 | grep -E "ERROR|SHADER" | grep -v "EditorSettings not" || true
dotnet build -c Debug 2>&1 | grep -E " error |Build succeeded" | sort -u
echo "Erzeuger und Import: $((SECONDS - s)) s"

s=$SECONDS
case "$WAS" in
  windows)
    # Lauf 48172415648: der Export war fertig (Dateien vollstaendig), aber Godot beendete sich unter Windows nicht und lief
    # bis zur Zeitgrenze (1800 s; erster Lauf 17 s). Darum: im Hintergrund starten, auf "[ DONE ] savepack" und eine
    # 10 s lang unveraenderte Spiel.exe warten, dann Godot beenden; hoechstens 900 s.
    log="$LAGER/export_windows.log"; rm -f "$log"
    "$GODOT" --headless --export-release "Windows" "$(nativ "$ZIEL/Spiel.exe")" > "$log" 2>&1 &
    pid=$!; groesse=-1; still=0
    for ((t = 0; t < 900; t += 5)); do
      kill -0 "$pid" 2>/dev/null || break
      if grep -a "DONE" "$log" | grep -aq "savepack" && [ -f "$ZIEL/Spiel.exe" ]; then
        g=$(stat -c %s "$ZIEL/Spiel.exe")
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
    if kill -0 "$pid" 2>/dev/null; then echo "FEHLER: Godot-Export nach 900 s nicht fertig"; kill -9 "$pid" || true; tail -40 "$log"; exit 1; fi
    wait "$pid" 2>/dev/null || true
    grep -a "DONE" "$log" | grep -aq "savepack" || { echo "FEHLER: Godot-Export ohne savepack DONE"; tail -40 "$log"; exit 1; }
    grep -aE "ERROR|WARNING" "$log" | grep -av "include_filter\|exclude_filter\|EditorSettings not" || true
    test -f "$ZIEL/Spiel.exe" || { echo "FEHLER: Spiel.exe fehlt"; tail -40 "$log"; exit 1; }
    test -f "$ZIEL/data_Lernplattform.Godot_windows_x86_64/Lernplattform.Godot.dll" || { echo "FEHLER: .NET-Teil des Spiels fehlt"; exit 1; }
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
    grep -nE "ERROR|error:|What went wrong|Exception" "$LAGER/export_android.log" | grep -v "project icon\|EditorSettings not" | head -30 || true
    test -f "$ZIEL/Spiel.apk" || { echo "FEHLER: Spiel.apk fehlt"; tail -40 "$LAGER/export_android.log"; exit 1; }
    cp android/build/libs/release/godot-lib.template_release.aar "$ZIEL/"
    rm -rf "$schl"
    ;;
esac
echo "Export $WAS: $((SECONDS - s)) s"; du -sh "$ZIEL"/* | head -5
