#!/usr/bin/env bash
# Phase 6 W1 (Weisung P6-2, VE1/VE3/VE4): baut die Release-Dateien eines Bauteils aus dem Stand im Repo
# (Version und Stufe nur aus Directory.Build.props, nichts wird ueberschrieben).
# Aufruf: werkzeuge/release/baue_release.sh <win-x64|linux-x64|osx-arm64|osx-x64|android> <ausgabeordner>
# Ergebnis: <aus>/release-<teil>/ mit den Release-Dateien dieses Bauteils und lizenzen-<teil>.json
#   (jede ausgelieferte Datei einem Bestandteil zugeordnet, sonst Abbruch). release.py zusammen fuegt
#   die fuenf Bauteile zu einem Release zusammen. Dieses Skript laedt nichts hoch und legt keinen Tag an.
# Android (VE3): Signieren mit dem Release-Schluessel nur ueber Umgebungsvariablen aus Geheimnissen:
#   LERNPLATTFORM_SCHLUESSEL_DATEI (Pfad zur .keystore-Datei), LERNPLATTFORM_SCHLUESSEL_ALIAS,
#   LERNPLATTFORM_SCHLUESSEL_PASSWORT, LERNPLATTFORM_SCHLUESSEL_KEY_PASSWORT (Passwoerter nur als env:,
#   nie auf der Befehlszeile). Ohne sie signiert .NET mit einem Testschluessel (jeder Lauf ein anderer).
#   LERNPLATTFORM_RELEASE_STRENG=1 (release.yml): ohne Release-Schluessel oder mit anderem Fingerabdruck
#   als werkzeuge/release/android_fingerabdruck.txt ist das ein FEHLER.
# Braucht: dotnet, vpk 1.2.161 (Desktop), unter Linux squashfs-tools, fuer Android den Workload.
set -Eeuo pipefail
# kein stummer Abbruch: Zeile und Befehl nennen (Befehle enthalten nie ein Passwort, nur env:-Verweise)
trap 'echo "FEHLER: Abbruch in Zeile $LINENO (Rueckgabe $?): $BASH_COMMAND"' ERR
TEIL="$1"
mkdir -p "$2"
AUS="$(cd "$2" && pwd)"
WURZEL="$(cd "$(dirname "$0")/../.." && pwd)"
PY="${PYTHON:-python3}"
ID="Fachinformatiker-Lernplattform"
ZIEL="$AUS/release-$TEIL"
ARBEIT="$AUS/arbeit-$TEIL"
if [ -e "$ZIEL" ] || [ -e "$ARBEIT" ]; then echo "FEHLER: $ZIEL oder $ARBEIT gibt es schon"; exit 1; fi
mkdir -p "$ZIEL" "$ARBEIT"
LIZENZEN=("$PY" -I "$WURZEL/werkzeuge/lizenzen/erzeuge_lizenzen.py")

# Kennzahlen (T1): ohne gueltigen Tag kein Release-Bau
"$PY" -I "$WURZEL/werkzeuge/release/release.py" version | tr -d '\r' > "$ARBEIT/kennzahlen.txt"
wert() { grep -m1 "^$1=" "$ARBEIT/kennzahlen.txt" | cut -d= -f2-; }
PAKET="$(wert PAKET)"; NAME="$(wert NAME)"; TAG="$(wert TAG)"
echo "Release-Bau $TEIL: $(wert ANZEIGE), Tag $TAG, Paket $PAKET"

desktop() {
  local rid="$1" exe icon assets="$WURZEL/src/Lernplattform.App/Assets" pub="$ARBEIT/pub" feed="$ARBEIT/feed"
  case "$rid" in
    win-*) exe="Lernplattform.exe"; icon="$assets/icon.ico" ;;
    linux-*) exe="Lernplattform"; icon="$assets/icon.png" ;;
    osx-*)
      exe="Lernplattform"
      local set="$ARBEIT/icon.iconset" g
      mkdir -p "$set"
      for g in 16 32 128 256 512; do
        sips -z $g $g "$assets/icon.png" --out "$set/icon_${g}x${g}.png" >/dev/null
        sips -z $((g*2)) $((g*2)) "$assets/icon.png" --out "$set/icon_${g}x${g}@2x.png" >/dev/null
      done
      iconutil -c icns "$set" -o "$ARBEIT/icon.icns"
      icon="$ARBEIT/icon.icns"
      ;;
  esac
  # Weisung L-67 M2: in ci.yml liegt der Bau des Jobs pakete schon da (RELEASE_PUB_VON, gleiche Befehlszeile bis auf Version und
  # Stufe als Eigenschaft, bytegleich gemessen); nur bei gleicher Stufe und Version, sonst wie bisher neu bauen
  local ein_programm=0
  if [ "${LERNPLATTFORM_EIN_PROGRAMM:-0}" = 1 ]; then
    case "$rid" in
      win-x64|linux-x64|osx-arm64|osx-x64) ein_programm=1 ;;
    esac
  fi
  if [ "$ein_programm" = 1 ]; then
    # Plan EE-28 Punkt 2 (Eine Engine, U6): das Programm ist der Starter ohne Fenster (Lernplattform.exe bzw. Lernplattform,
    # NativeAOT, src/Lernplattform.Starter) mit dem Godot-Export daneben (Spiel.exe/Spiel + data_Lernplattform.Godot_*), genau
    # der Aufbau der Velopack-Probe C (werkzeuge/godot/velopack_probe.sh). Keine Avalonia-App mehr im Paket.
    # Mac-Fix A 1.68.1 (EE-W41/EE-W44): am Mac ohne Starter (GU-121), das Programm ist das Godot-Buendel Lernplattform.app
    # (werkzeuge/godot/mac_programm.sh); vpk nimmt das fertige Buendel, Lizenzen liegen in dessen Resources.
    rm -rf "$pub"
    case "$rid" in
      osx-*)
        mkdir -p "$pub"
        bash "$WURZEL/werkzeuge/godot/mac_programm.sh" "$rid" "$pub" "$PAKET" "$icon"
        test -x "$pub/$exe.app/Contents/MacOS/$exe" || { echo "FEHLER: Programm $exe fehlt im Buendel"; exit 1; }
        ;;
      *)
        dotnet publish "$WURZEL/src/Lernplattform.Starter" -c Release -r "$rid" -p:DebugType=none -p:StripSymbols=true -o "$pub"
        case "$rid" in win-x64) bash "$WURZEL/werkzeuge/godot/export.sh" windows "$pub" ;; linux-x64) bash "$WURZEL/werkzeuge/godot/export.sh" linux "$pub" ;; esac
        test -f "$pub/$exe" || { echo "FEHLER: Starter $exe fehlt"; exit 1; }
        ;;
    esac
  elif [ -n "${RELEASE_PUB_VON:-}" ] && [ -d "$RELEASE_PUB_VON" ] && [ "$(cat "$RELEASE_PUB_VON.version" 2>/dev/null)" = "$(wert ANZEIGE)" ]; then
    echo "Release-Bau $rid: Programm aus dem Pakete-Bau $(wert ANZEIGE) (L-67 M2, kein zweites dotnet publish)"
    rm -rf "$pub"; cp -a "$RELEASE_PUB_VON" "$pub"
  else
    if [ -n "${RELEASE_PUB_VON:-}" ]; then echo "Release-Bau $rid: Pakete-Bau passt nicht ($(cat "$RELEASE_PUB_VON.version" 2>/dev/null || echo fehlt) statt $(wert ANZEIGE)), baue neu"; fi
    dotnet publish "$WURZEL/src/Lernplattform.Desktop" -c Release -r "$rid" --self-contained -p:DebugType=none -o "$pub"
  fi
  # Weisung L-67 M2: Messung Release-Bau gegen Pakete-Bau (nur mit PRUEFSUMMEN_ORDNER, vor dem Godot-Teil unter spiel/)
  if [ -n "${PRUEFSUMMEN_ORDNER:-}" ]; then
    mkdir -p "$PRUEFSUMMEN_ORDNER"
    "$PY" -I "$WURZEL/werkzeuge/ci/pruefsummen.py" liste "$pub" "$PRUEFSUMMEN_ORDNER/release.txt"
  fi
  # Phase 1 Godot (Plan GP-14 Schritt 6, Weisung GP-47): der Godot-Teil liegt im selben Paket unter spiel/ (ein Symbol, ein
  # Update); Welle 2 (Weisung GP-58): auch Linux (spiel/Spiel im AppImage) und Mac (spiel/Spiel.app je Prozessor)
  [ "$ein_programm" = 1 ] || case "$rid" in
    win-x64) bash "$WURZEL/werkzeuge/godot/export.sh" windows "$pub/spiel" ;;
    linux-x64) bash "$WURZEL/werkzeuge/godot/export.sh" linux "$pub/spiel" ;;
    osx-arm64|osx-x64) bash "$WURZEL/werkzeuge/godot/export.sh" "$rid" "$pub/spiel" ;;
  esac
  # VE4: Lizenz und volle Lizenztexte liegen neben dem Programm (die Uebersicht ist im Programm eingebettet)
  # Mac-Fix A 1.68.1: im einen Programm am Mac liegen sie im Buendel (Contents/Resources), vpk packt nur das Buendel
  local packdir="$pub" lizenzort="$pub"
  case "$rid" in osx-*) [ "$ein_programm" = 0 ] || { packdir="$pub/$exe.app"; lizenzort="$packdir/Contents/Resources"; } ;; esac
  cp "$WURZEL/LICENSE.txt" "$lizenzort/LICENSE.txt"
  local sammeln=desktop
  [ "$ein_programm" = 0 ] || sammeln=desktop-programm
  "${LIZENZEN[@]}" sammeln "$sammeln" "$rid" "$pub" "$ARBEIT/vorab.json"
  "${LIZENZEN[@]}" schreiben "$ARBEIT/uebersicht.txt" "$lizenzort/THIRD_PARTY_LICENSES.txt" "$ARBEIT/vorab.json"
  if [ "$packdir" != "$pub" ]; then
    # zwei Dateien dazu: Ad-hoc-Signatur des Buendels erneuern (sonst ist das Siegel gebrochen)
    codesign --force --deep --sign - "$packdir" > /dev/null 2>&1
    codesign --verify --deep --strict "$packdir" || { echo "FEHLER: Ad-hoc-Signatur von $packdir ungueltig"; exit 1; }
  fi
  # Weisung P8-53: Notizen fuer das Update-Fenster (derselbe Abschnitt wie der Release-Text, Schnitt in release.py)
  "$PY" -I "$WURZEL/werkzeuge/release/release.py" notizen "$ARBEIT/notizen.md"
  # Phase 11 FW10 (Weisung P11-18): Kanal je Bauteil; Intel-Mac eigener Kanal osx-x64, sonst die
  # Vorgabe von vpk (win, linux, osx), damit die Namen der bisherigen Pakete gleich bleiben
  local kanal kanal_arg=()
  case "$rid" in win-*) kanal=win ;; linux-*) kanal=linux ;; osx-x64) kanal=osx-x64; kanal_arg=(-c osx-x64) ;; osx-*) kanal=osx ;; esac
  vpk pack -u "$ID" -v "$PAKET" -p "$packdir" -e "$exe" -i "$icon" --packTitle "Fachinformatiker Lernplattform" \
    --releaseNotes "$ARBEIT/notizen.md" ${kanal_arg[@]+"${kanal_arg[@]}"} -o "$feed"
  ls -la "$feed"
  # ohne Notizen im Feed kein Release (das Update-Fenster zeigte sonst "Keine Beschreibung vorhanden.")
  "$PY" -I "$WURZEL/werkzeuge/release/release.py" pruefe-feed "$feed/releases.$kanal.json"
  local inhalt=()
  case "$rid" in
    win-*)
      cp "$feed/$ID-win-Setup.exe" "$feed/$ID-$PAKET-full.nupkg" "$feed/RELEASES" "$feed/releases.win.json" "$ZIEL/"
      inhalt=("$ZIEL/$ID-win-Setup.exe" "$ZIEL/$ID-$PAKET-full.nupkg")
      ;;
    linux-*)
      cp "$feed/$ID.AppImage" "$feed/$ID-$PAKET-linux-full.nupkg" "$feed/RELEASES-linux" "$feed/releases.linux.json" "$ZIEL/"
      # VE5/Sammelliste 9: tar behaelt das Ausfuehrungsrecht (ein Browser-Download des AppImage nicht)
      tar -C "$feed" -czf "$ZIEL/$ID-$NAME-AppImage.tar.gz" "$ID.AppImage"
      tar -tvzf "$ZIEL/$ID-$NAME-AppImage.tar.gz"
      inhalt=("$ZIEL/$ID.AppImage" "$ZIEL/$ID-$PAKET-linux-full.nupkg" "$ZIEL/$ID-$NAME-AppImage.tar.gz")
      ;;
    osx-*)
      # Mac-Welle (Weisung P11-28, D7 aufgehoben): das .pkg zum Installieren und der Update-Feed des eigenen
      # Kanals (osx = Apple-Chip, osx-x64 = Intel), damit das Update im Programm die neue Version findet
      local pkgs=("$feed"/*.pkg)
      if [ "${#pkgs[@]}" -ne 1 ] || [ ! -f "${pkgs[0]}" ]; then echo "FEHLER: nicht genau ein .pkg in $feed"; exit 1; fi
      # Patch A 0.37.0 (Sammelliste 203): nur "Nur fuer mich" (~/Applications), nie mehr fuer alle Benutzer nach /Applications
      bash "$WURZEL/werkzeuge/pakete/pkg_nur_benutzer.sh" "${pkgs[0]}"
      cp "${pkgs[0]}" "$ZIEL/$ID-$NAME-$rid.pkg"
      local nupkg="$feed/$ID-$PAKET-$kanal-full.nupkg"
      if [ ! -f "$nupkg" ]; then echo "FEHLER: $nupkg fehlt (Kanal $kanal)"; ls -la "$feed"; exit 1; fi
      cp "$nupkg" "$feed/releases.$kanal.json" "$ZIEL/"
      inhalt=("$ZIEL/$ID-$NAME-$rid.pkg" "$ZIEL/$ID-$PAKET-$kanal-full.nupkg")
      ;;
  esac
  "${LIZENZEN[@]}" sammeln "$sammeln" "$rid" "$pub" "$ZIEL/lizenzen-$rid.json" "${inhalt[@]}"
}

# Zertifikat und Fingerabdruck pruefen, APK ins Release legen (beide Android-Wege)
android_pruefen() {
  local apk=("$1") bt
  bt="$(ls -d "$ANDROID_HOME"/build-tools/* | sort -V | tail -n 1)"
  "$bt/apksigner" verify --print-certs "${apk[0]}" | tr -d '\r' > "$ARBEIT/zertifikat.txt"
  cat "$ARBEIT/zertifikat.txt"
  local fp soll
  # apksigner schreibt je Signaturschema eine Zeile ("Signer #1 certificate ..." oder "V3.0 Signer: certificate ...");
  # alle muessen denselben Fingerabdruck nennen
  fp="$(sed -n 's/.*certificate SHA-256 digest: *//p' "$ARBEIT/zertifikat.txt" | tr 'A-F' 'a-f' | sort -u)"
  if [ -z "$fp" ] || [ "$(printf '%s\n' "$fp" | wc -l)" -ne 1 ]; then
    echo "FEHLER: nicht genau ein Zertifikat-Fingerabdruck in der APK: $fp"; exit 1
  fi
  # sed statt grep: eine Datei nur aus Kommentaren ist kein Fehler (grep gaebe 1, set -e braeche stumm ab)
  soll="$(sed -e '/^#/d' "$WURZEL/werkzeuge/release/android_fingerabdruck.txt" | tr -d ' \r\n:' | tr 'A-F' 'a-f')"
  echo "Android: Fingerabdruck des Zertifikats $fp"
  # T3: im Release nur der bekannte Schluessel
  if [ "${LERNPLATTFORM_RELEASE_STRENG:-0}" = "1" ]; then
    if [ -z "${LERNPLATTFORM_SCHLUESSEL_DATEI:-}" ]; then echo "FEHLER: Release ohne Release-Schluessel"; exit 1; fi
    if [ -z "$soll" ]; then echo "FEHLER: android_fingerabdruck.txt nennt noch keinen Fingerabdruck"; exit 1; fi
    if [ "$fp" != "$soll" ]; then echo "FEHLER: Fingerabdruck $fp ungleich android_fingerabdruck.txt"; exit 1; fi
  elif [ -n "$soll" ] && [ "$fp" = "$soll" ] && [ -z "${LERNPLATTFORM_SCHLUESSEL_DATEI:-}" ]; then
    echo "FEHLER: Testbau mit dem Release-Fingerabdruck"; exit 1
  fi
  "$bt/aapt2" dump badging "${apk[0]}" | head -n 1
  cp "${apk[0]}" "$ZIEL/$ID-$NAME-android-arm64.apk"
}

# Plan EE-28 Punkt 2 (Eine Engine, U6): LERNPLATTFORM_EIN_PROGRAMM=1 baut statt der Avalonia-App mit eingebautem Spiel die eine
# Godot-APK (Preset "Android" als Programm, export.sh mit EXPORT_PROGRAMM=1) und signiert sie mit dem Schluessel der Lernplattform
# neu (zipalign + apksigner wie einbauen.sh; eigenes Passwort fuer den Schluessel bleibt moeglich). Vorgabe bleibt der alte Weg,
# bis die Antworten zu EE-28 (Pruefung libminiaudio in ci.yml/release.yml) den Wechsel freigeben.
android_programm() {
  local bt ks arb="$ARBEIT/programm" schluessel_pw=()
  mkdir -p "$arb"
  EXPORT_PROGRAMM=1 bash "$WURZEL/werkzeuge/godot/export.sh" android "$ARBEIT/godot"
  bt="$(ls -d "$ANDROID_HOME"/build-tools/* | sort -V | tail -n 1)"
  if [ -n "${LERNPLATTFORM_SCHLUESSEL_DATEI:-}" ]; then
    for v in LERNPLATTFORM_SCHLUESSEL_ALIAS LERNPLATTFORM_SCHLUESSEL_PASSWORT LERNPLATTFORM_SCHLUESSEL_KEY_PASSWORT; do
      if [ -z "${!v:-}" ]; then echo "FEHLER: $v fehlt (Geheimnis)"; exit 1; fi
    done
    ks="$LERNPLATTFORM_SCHLUESSEL_DATEI"
    export EINBAU_ALIAS="$LERNPLATTFORM_SCHLUESSEL_ALIAS" EINBAU_PASSWORT="$LERNPLATTFORM_SCHLUESSEL_PASSWORT" \
      EINBAU_KEY_PASSWORT="$LERNPLATTFORM_SCHLUESSEL_KEY_PASSWORT"
    schluessel_pw=(--key-pass env:EINBAU_KEY_PASSWORT)
    echo "Android (ein Programm): Release-Schluessel aus Geheimnissen"
  else
    # Testschluessel nur fuer diesen Bau (jeder Lauf ein anderer, nie Release)
    ks="$arb/test.keystore"
    keytool -genkeypair -keystore "$ks" -alias androiddebugkey -keyalg RSA -keysize 2048 -validity 1000 \
      -storepass android -keypass android -dname "CN=Android Debug,O=Android,C=US" > /dev/null
    export EINBAU_ALIAS=androiddebugkey EINBAU_PASSWORT=android
    echo "Android (ein Programm): kein Release-Schluessel, Testschluessel (nur Pruefung, nie Release)"
  fi
  "$bt/zipalign" -p -f 4 "$ARBEIT/godot/Spiel.apk" "$arb/ausgerichtet.apk"
  "$bt/apksigner" sign --ks "$ks" --ks-pass env:EINBAU_PASSWORT --ks-key-alias "$EINBAU_ALIAS" \
    ${schluessel_pw[@]+"${schluessel_pw[@]}"} --out "$arb/programm.apk" "$arb/ausgerichtet.apk"
  unset EINBAU_PASSWORT EINBAU_KEY_PASSWORT
  APK_FERTIG="$arb/programm.apk"
}

android() {
  local projekt="$WURZEL/src/Lernplattform.Android" signatur=() bt apk
  if [ "${LERNPLATTFORM_EIN_PROGRAMM:-0}" = 1 ]; then
    android_programm; android_pruefen "$APK_FERTIG"
    # Plan EE-28 Punkt 3: Lizenzliste aus den .NET-Paketen des Godot-Teils (project.assets.json seines Android-Baus) und der
    # Zuordnung des Godot-Teils in der APK (deps.json unter assets/.godot/mono/publish/arm64/)
    local assets="" kandidat
    # Godot.NET.Sdk legt die Zwischenstaende unter .godot/mono/temp/obj ab (sonst obj/); der erste vorhandene gilt
    for kandidat in "$WURZEL/src/Lernplattform.Godot/.godot/mono/temp/obj/project.assets.json" \
      "$WURZEL/src/Lernplattform.Godot/obj/project.assets.json"; do
      if [ -z "$assets" ] && [ -f "$kandidat" ]; then assets="$kandidat"; fi
    done
    if [ -z "$assets" ]; then echo "FEHLER: project.assets.json des Godot-Teils fehlt"; exit 1; fi
    echo "Lizenzen Android (ein Programm): $assets"
    "${LIZENZEN[@]}" sammeln android-programm "$assets" "$ZIEL/$ID-$NAME-android-arm64.apk" "$ZIEL/lizenzen-android.json"
    return
  fi
  if [ -n "${LERNPLATTFORM_SCHLUESSEL_DATEI:-}" ]; then
    for v in LERNPLATTFORM_SCHLUESSEL_ALIAS LERNPLATTFORM_SCHLUESSEL_PASSWORT LERNPLATTFORM_SCHLUESSEL_KEY_PASSWORT; do
      if [ -z "${!v:-}" ]; then echo "FEHLER: $v fehlt (Geheimnis)"; exit 1; fi
    done
    signatur=(-p:AndroidKeyStore=true "-p:AndroidSigningKeyStore=$LERNPLATTFORM_SCHLUESSEL_DATEI"
              "-p:AndroidSigningKeyAlias=$LERNPLATTFORM_SCHLUESSEL_ALIAS"
              -p:AndroidSigningStorePass=env:LERNPLATTFORM_SCHLUESSEL_PASSWORT
              -p:AndroidSigningKeyPass=env:LERNPLATTFORM_SCHLUESSEL_KEY_PASSWORT)
    echo "Android: Release-Schluessel aus Geheimnissen"
  else
    echo "Android: kein Release-Schluessel, Testschluessel (nur Pruefung, nie Release)"
  fi
  # Phase 1 Godot (Plan GP-14 Schritt 6, Weisung GP-47): Godot-Teil exportieren, App mit Activity "Spiel" bauen
  # (-p:GodotAar), dann Projekt und Bibliotheken des Spiels einbauen und mit demselben Schluessel neu signieren
  bash "$WURZEL/werkzeuge/godot/export.sh" android "$ARBEIT/godot"
  # frischer Bau: der Bau mit Godot-Bibliothek darf keine Zwischenstaende des Baus ohne sie (Probe-APK im selben Job) nehmen
  rm -rf "$projekt/obj" "$projekt/bin"
  dotnet publish "$projekt" -c Release -o "$ARBEIT/apk" "-p:GodotAar=$ARBEIT/godot/godot-lib.template_release.aar" "${signatur[@]}"
  apk=("$ARBEIT"/apk/*-Signed.apk)
  if [ "${#apk[@]}" -ne 1 ] || [ ! -f "${apk[0]}" ]; then echo "FEHLER: nicht genau eine signierte APK"; exit 1; fi
  local ks
  if [ -n "${LERNPLATTFORM_SCHLUESSEL_DATEI:-}" ]; then
    ks="$LERNPLATTFORM_SCHLUESSEL_DATEI"
    export EINBAU_ALIAS="$LERNPLATTFORM_SCHLUESSEL_ALIAS" EINBAU_PASSWORT="$LERNPLATTFORM_SCHLUESSEL_PASSWORT" \
      EINBAU_KEY_PASSWORT="$LERNPLATTFORM_SCHLUESSEL_KEY_PASSWORT"
  else
    # Testschluessel, den .NET beim Bau angelegt hat (Vorgaben von .NET fuer Android)
    ks="$(find "$HOME/.local/share" "$HOME/.android" -name debug.keystore 2>/dev/null | head -n 1)"
    if [ -z "$ks" ]; then echo "FEHLER: Testschluessel von .NET nicht gefunden"; exit 1; fi
    export EINBAU_ALIAS=androiddebugkey EINBAU_PASSWORT=android
  fi
  bash "$WURZEL/werkzeuge/godot/einbauen.sh" "${apk[0]}" "$ARBEIT/godot/Spiel.apk" arm64-v8a "$ks" "$ARBEIT/mit_godot.apk"
  unset EINBAU_PASSWORT EINBAU_KEY_PASSWORT
  android_pruefen "$ARBEIT/mit_godot.apk"
  "${LIZENZEN[@]}" sammeln android "$projekt/obj/project.assets.json" "$ZIEL/$ID-$NAME-android-arm64.apk" "$ZIEL/lizenzen-android.json"
  # spaetere Baue im selben Job (ci.yml: Emulator-Probe Update) ohne Zwischenstaende des Baus mit Godot-Bibliothek
  rm -rf "$projekt/obj" "$projekt/bin"
}

case "$TEIL" in
  win-x64|linux-x64|osx-arm64|osx-x64) desktop "$TEIL" ;;
  android) android ;;
  *) echo "FEHLER: unbekanntes Bauteil $TEIL"; exit 1 ;;
esac
ls -la "$ZIEL"
echo "RELEASE-BAU $TEIL GRUEN"
