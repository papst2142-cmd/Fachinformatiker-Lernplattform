#!/usr/bin/env bash
# Phase 0, Spike D: baut die Pakete fuer ein System und prueft das Update.
#   A 1.68.1 (Paketversion 1.0.0-a.1.68.1) -> A 1.68.2 -> B 0.1.0, danach muss
#   ein Rueckschritt auf A 1.68.2 abgelehnt werden. Die Datenordner-Probe aus
#   der ersten Version muss nach jedem Update unveraendert da sein.
#   Phase 5 W3 (Weisung P5-8): jedes Update laeuft wie der Knopf "Jetzt aktualisieren"
#   (Laden mit Pruefsumme, Kopie sicherungen/vor_update_*.db, Merker); nach jedem
#   Update muss die Pruefung beim Start "ok" mit der neuen Version melden (genau
#   einmal) und die Zahl der Kopien um eins steigen. Sammelliste 46 (Velopack-Sperre
#   unter Windows) wird nur beobachtet und am Ende gezaehlt (Phase 6 T5).
#   Phase 6 T4: unter Windows zum Schluss deinstallieren; beide Datenordner bleiben gleich.
# Aufruf: werkzeuge/pakete/pakete_und_update.sh <rid> <ausgabeordner>
#   rid: win-x64 | linux-x64 | osx-arm64 | osx-x64 (osx-x64 = Intel-Mac mit eigenem Velopack-Kanal
#   osx-x64, Phase 11 FW10). Phase 11 Mac-Welle (Weisungen P11-28, P11-27): auch macOS mit Update-Probe;
#   vorher Startprobe der fertigen .pkg (Installation nach ~/Applications wie bei Nico, Start der installierten
#   App ohne Oberflaeche, codesign -dv und spctl -a -vv ins Log).
# Braucht: dotnet, vpk (dotnet tool), unter Linux mksquashfs.
set -euo pipefail
RID="$1"
AUS="$(mkdir -p "$2" && cd "$2" && pwd)"
WURZEL="$(cd "$(dirname "$0")/../.." && pwd)"
ID="Fachinformatiker-Lernplattform"
ASSETS="$WURZEL/src/Lernplattform.App/Assets"
case "$RID" in
  win-*) EXE="Lernplattform.exe"; ICON="$ASSETS/icon.ico" ;;
  linux-*) EXE="Lernplattform"; ICON="$ASSETS/icon.png" ;;
  osx-*)
    EXE="Lernplattform"
    # vpk braucht unter macOS ein .icns; aus icon.png mit Bordmitteln erzeugen
    SET="$AUS/icon.iconset"
    mkdir -p "$SET"
    for g in 16 32 128 256 512; do
      sips -z $g $g "$ASSETS/icon.png" --out "$SET/icon_${g}x${g}.png" >/dev/null
      sips -z $((g*2)) $((g*2)) "$ASSETS/icon.png" --out "$SET/icon_${g}x${g}@2x.png" >/dev/null
    done
    iconutil -c icns "$SET" -o "$AUS/icon.icns"
    ICON="$AUS/icon.icns"
    ;;
esac

# Weisung P8-53: alle Probe-Pakete tragen die Notizen der Version im Repo (Abschnitt aus AENDERUNGEN.md,
# Schnitt in release.py wie beim Release); die Update-Probe prueft sie im angebotenen Paket.
PY="${PYTHON:-python3}"
NOTIZEN="$AUS/notizen.md"
NOTIZEN_SHA256="$("$PY" -I "$WURZEL/werkzeuge/release/release.py" notizen "$NOTIZEN" | tr -d '\r' | grep '^NOTIZEN_SHA256=' | cut -d= -f2)"
test -n "$NOTIZEN_SHA256"
# Phase 11 FW10 (Weisung P11-18): Intel-Mac eigener Kanal, die anderen behalten die Vorgabe von vpk
KANAL_ARG=()
case "$RID" in win-*) KANAL=win ;; linux-*) KANAL=linux ;; osx-x64) KANAL=osx-x64; KANAL_ARG=(-c osx-x64) ;; osx-*) KANAL=osx ;; esac

# Eine Engine, ein Schritt (Meldung EE-31 Frage 2 a): mit LERNPLATTFORM_EIN_PROGRAMM=1 (ci.yml, Job pakete) unter Windows und
# Linux Nicos echter Weg: die erste Version ist die alte App, die zwei Updates sind das EINE Programm wie im Release (Starter ohne
# Fenster + Godot-Export, baue_release.sh). Der Godot-Teil liest Version und Stufe aus Directory.Build.props: das Skript setzt sie
# fuer den Export und stellt die Datei danach wieder her (geprueft). Ohne Schalter: alle drei die alte App wie bisher.
# Mac-Fix A 1.68.1 (EE-W41/EE-W44): auch osx-arm64 und osx-x64, dort ohne Starter (GU-121) das fertige Buendel
# Lernplattform.app aus werkzeuge/godot/mac_programm.sh.
EIN_PROGRAMM=0
if [ "${LERNPLATTFORM_EIN_PROGRAMM:-0}" = 1 ]; then case "$RID" in win-x64|linux-x64|osx-arm64|osx-x64) EIN_PROGRAMM=1 ;; esac; fi
PROPS="$WURZEL/Directory.Build.props"
PROPS_SICHER="$AUS/Directory.Build.props.sicher"
props_zurueck() { if [ -f "$PROPS_SICHER" ]; then cp "$PROPS_SICHER" "$PROPS"; rm -f "$PROPS_SICHER"; fi; }
trap props_zurueck EXIT

baue() { # Stufe Version [programm]
  local stufe="$1" version="$2" art="${3:-app}"
  local paket="1.0.0-$(echo "$stufe" | tr 'A-Z' 'a-z').$version"
  local pub="$AUS/pub-$stufe-$version" feed="$AUS/feed-$stufe-$version"
  local packdir="$pub"
  if [ "$art" = programm ]; then
    rm -rf "$pub"
    case "$RID" in
      osx-*) mkdir -p "$pub" ;;
      *) dotnet publish "$WURZEL/src/Lernplattform.Starter" -c Release -r "$RID" -p:Version="$version" -p:Stufe="$stufe" \
           -p:DebugType=none -p:StripSymbols=true -o "$pub" ;;
    esac
    cp "$PROPS" "$PROPS_SICHER"
    # nur der erste Eintrag (Lernplattform); der zweite (Stufe S, Version des Werkzeugs) bleibt. perl statt sed -i: das sed
    # des Mac (BSD) kennt weder "-i" ohne Endung noch "0,/muster/"
    V="$version" S="$stufe" perl -0pi -e 's/<Version>[^<]*<\/Version>/<Version>$ENV{V}<\/Version>/; s/<Stufe>[^<]*<\/Stufe>/<Stufe>$ENV{S}<\/Stufe>/' "$PROPS"
    grep -m2 -E "<(Version|Stufe)>" "$PROPS"
    case "$RID" in
      win-x64) bash "$WURZEL/werkzeuge/godot/export.sh" windows "$pub" ;;
      linux-x64) bash "$WURZEL/werkzeuge/godot/export.sh" linux "$pub" ;;
      osx-*) bash "$WURZEL/werkzeuge/godot/mac_programm.sh" "$RID" "$pub" "$paket" "$ICON"; packdir="$pub/$EXE.app" ;;
    esac
    props_zurueck
    case "$RID" in
      osx-*) test -x "$packdir/Contents/MacOS/$EXE" || { echo "FEHLER: Programm $EXE fehlt in $packdir"; exit 1; }
             test ! -e "$packdir/Contents/MacOS/Avalonia.Base.dll" || { echo "FEHLER: Avalonia im Programm $stufe $version"; exit 1; }
             echo "gebaut als ein Programm (Godot-Buendel ohne Starter): $stufe $version" ;;
      *) test -f "$pub/$EXE" || { echo "FEHLER: Starter $EXE fehlt in $pub"; exit 1; }
         test ! -e "$pub/Avalonia.Base.dll" || { echo "FEHLER: Avalonia im Programm $stufe $version"; exit 1; }
         echo "gebaut als ein Programm (Starter + Godot): $stufe $version" ;;
    esac
  else
  dotnet publish "$WURZEL/src/Lernplattform.Desktop" -c Release -r "$RID" --self-contained \
    -p:Version="$version" -p:Stufe="$stufe" -p:DebugType=none -o "$pub"
  fi
  vpk pack -u "$ID" -v "$paket" -p "$packdir" -e "$EXE" \
    -i "$ICON" --packTitle "Fachinformatiker Lernplattform" \
    --releaseNotes "$NOTIZEN" ${KANAL_ARG[@]+"${KANAL_ARG[@]}"} -o "$feed"
  # Weisung L-67 M2: Messung Pakete-Bau gegen Release-Bau (nur mit PRUEFSUMMEN_ORDNER, Liste je Stufe und Version)
  if [ -n "${PRUEFSUMMEN_ORDNER:-}" ]; then
    mkdir -p "$PRUEFSUMMEN_ORDNER"
    "$PY" -I "$WURZEL/werkzeuge/ci/pruefsummen.py" liste "$pub" "$PRUEFSUMMEN_ORDNER/pakete-$stufe-$version.txt"
  fi
  # Weisung L-67 M2 (gemessen bytegleich auf allen vier Systemen, Lauf 1620): der erste Bau (die Version im Repo) bleibt fuer
  # den Release-Bau liegen (PUB_BEHALTEN, nur ci.yml); baue_release.sh nimmt ihn nur, wenn Stufe und Version passen
  if [ -n "${PUB_BEHALTEN:-}" ] && [ ! -e "$PUB_BEHALTEN" ]; then
    mv "$pub" "$PUB_BEHALTEN"
    echo "$stufe $version" > "$PUB_BEHALTEN.version"
  fi
  rm -rf "$pub"
  case "$RID" in
    osx-*)
      # Patch A 0.38.0 (Sammelliste 203): .pkg nur "Nur fuer mich"; das unbearbeitete Paket der ersten Version
      # bleibt fuer die Gegenprobe (a) liegen
      local pkgs=("$feed"/*.pkg)
      if [ "${#pkgs[@]}" -ne 1 ] || [ ! -f "${pkgs[0]}" ]; then echo "FEHLER: nicht genau ein .pkg in $feed"; exit 1; fi
      cp "${pkgs[0]}" "$AUS/pkg-original-$stufe-$version.pkg"
      bash "$WURZEL/werkzeuge/pakete/pkg_nur_benutzer.sh" "${pkgs[0]}"
      ;;
  esac
  "$PY" -I "$WURZEL/werkzeuge/release/release.py" pruefe-feed "$feed/releases.$KANAL.json" "$paket"
  echo "gebaut: $stufe $version = $paket"
}

baue A 1.68.1
if [ "$EIN_PROGRAMM" = 1 ]; then
  baue A 1.68.2 programm
  baue B 0.1.0 programm
  git -C "$WURZEL" diff --quiet -- Directory.Build.props || { echo "FEHLER: Directory.Build.props nach den Exporten veraendert"; exit 1; }
  echo "Update-Probe $RID: alte App A 1.68.1 -> ein Programm A 1.68.2 -> ein Programm B 0.1.0"
else
  baue A 1.68.2
  baue B 0.1.0
fi
ls -la "$AUS"/feed-*

# Linux: Ein ZIP (GitHub-Artefakt, Browser-Download) verliert das Ausfuehrungsrecht.
# tar behaelt es; beim Entpacken mit der Dateiverwaltung startet das AppImage per Doppelklick.
case "$RID" in
  linux-*)
    mkdir -p "$AUS/appimage"
    tar -C "$AUS/feed-A-1.68.1" -czf "$AUS/appimage/Fachinformatiker-Lernplattform-A-1.68.1-AppImage.tar.gz" "$ID.AppImage"
    tar -tvzf "$AUS/appimage/Fachinformatiker-Lernplattform-A-1.68.1-AppImage.tar.gz"
    ;;
esac


# --- Update-Probe ---
export LERNPLATTFORM_DATEN="$AUS/daten"
export LERNPLATTFORM_UPDATE_BERICHT="$AUS/update_bericht.txt"
rm -rf "$LERNPLATTFORM_DATEN" "$LERNPLATTFORM_UPDATE_BERICHT"
case "$RID" in
  win-*)
    "$AUS/feed-A-1.68.1/$ID-win-Setup.exe" --silent
    APP="$(cygpath -u "$LOCALAPPDATA")/$ID/current/$EXE"
    ;;
  linux-*)
    # Velopack legt geladene Pakete hier ab und spielt ein liegengebliebenes
    # neueres Paket beim naechsten Start selbst ein; fuer eine saubere Probe leeren.
    rm -rf /var/tmp/velopack/Fachinformatiker-Lernplattform
    mkdir -p "$AUS/installiert"
    cp "$AUS/feed-A-1.68.1/$ID.AppImage" "$AUS/installiert/"
    APP="$AUS/installiert/$ID.AppImage"
    ;;
  osx-*)
    # Startprobe (Weisung P11-27): die fertige .pkg ohne Administrator in den Benutzerordner installieren,
    # wie es das Paket erlaubt (enable_currentUserHome) und wie es bei Nico landet (Sammelliste 201)
    if [ "${CI:-}" != "true" ]; then echo "FEHLER: die Mac-Probe installiert nach ~/Applications und laeuft nur in der CI (CI=true)"; exit 1; fi
    PKGS=("$AUS/feed-A-1.68.1"/*.pkg)
    if [ "${#PKGS[@]}" -ne 1 ] || [ ! -f "${PKGS[0]}" ]; then echo "FEHLER: nicht genau ein .pkg in feed-A-1.68.1"; exit 1; fi
    BUNDLE="$HOME/Applications/Fachinformatiker Lernplattform.app"
    if [ -e "$BUNDLE" ]; then echo "FEHLER: $BUNDLE besteht schon (keine frische Probe)"; exit 1; fi
    if ! installer -pkg "${PKGS[0]}" -target CurrentUserHomeDirectory; then
      # Ersatzweg nur fuer die CI (kein Administrator-Dialog moeglich): Paket entpacken und die App an dieselbe
      # Stelle legen; das Update danach laeuft genauso ueber Velopack. Steht als INFO im Log.
      echo "INFO Mac-Probe: installer ohne Administrator abgelehnt, Ersatzweg pkgutil --expand-full nach ~/Applications"
      pkgutil --expand-full "${PKGS[0]}" "$AUS/pkg-entpackt"
      mkdir -p "$HOME/Applications"
      cp -R "$(find "$AUS/pkg-entpackt" -maxdepth 3 -name "Fachinformatiker Lernplattform.app" -type d | head -n 1)" "$BUNDLE"
    fi
    # das Paket startet die App nach der Installation selbst (postinstall von Velopack, mit Oberflaeche);
    # fuer die Probe ohne Oberflaeche wieder beenden
    sleep 10
    pkill -f "$BUNDLE/Contents/MacOS/" || true
    sleep 3
    test -d "$BUNDLE" || { echo "FEHLER: .pkg hat nicht nach $BUNDLE installiert"; ls -la "$HOME/Applications" /Applications || true; exit 1; }
    APP="$BUNDLE/Contents/MacOS/$EXE"
    ALT_KENNUNG="$(/usr/libexec/PlistBuddy -c "Print :CFBundleIdentifier" "$BUNDLE/Contents/Info.plist")"
    echo "Mac-Startprobe $RID: Kennung der alten App $ALT_KENNUNG"
    echo "Mac-Startprobe $RID ($(uname -m)): installiert nach $BUNDLE"
    echo "--- codesign -dv (Bundle) ---"; codesign -dv "$BUNDLE" 2>&1 || true
    echo "--- codesign -dv (Programmdatei) ---"; codesign -dv "$APP" 2>&1 || true
    echo "--- spctl -a -vv ---"; spctl -a -vv "$BUNDLE" 2>&1 || true
    # Welle Fehlerpruefung Teil 2 (Weisung P12-346, Sammelliste 425): der Befehl der Haenger-Hilfe am Mac
    # (kill -INFO $(pgrep -i -x -o lernplattform)) trifft das installierte Programm und schreibt den Abruf in haenger.log
    INFO_DATEN="$AUS/info_probe"; rm -rf "$INFO_DATEN"; mkdir -p "$INFO_DATEN"
    LERNPLATTFORM_DATEN="$INFO_DATEN" "$APP" > "$AUS/info_probe.log" 2>&1 &
    INFO_PID=$!
    for _ in $(seq 1 60); do grep -q "| Start | Version" "$INFO_DATEN/haenger.log" 2>/dev/null && break; sleep 1; done
    GEFUNDEN=$(pgrep -i -x -o lernplattform || true)
    echo "Mac-Probe Haenger-Befehl: gestartet pid $INFO_PID, pgrep -i -x -o lernplattform = ${GEFUNDEN:-nichts}, Prozessname $(ps -o comm= -p "$INFO_PID" 2>/dev/null || echo ?)"
    if [ "$GEFUNDEN" != "$INFO_PID" ]; then
      echo "FEHLER: pgrep -i -x -o lernplattform trifft das installierte Programm nicht"; ps -axo pid=,comm= | grep -i lernplatt || true
      kill "$INFO_PID" 2>/dev/null || true; exit 1
    fi
    kill -INFO "$(pgrep -i -x -o lernplattform)"
    for _ in $(seq 1 20); do grep -q "| Abruf (Signal INFO): " "$INFO_DATEN/haenger.log" 2>/dev/null && break; sleep 1; done
    if ! grep -q "| Abruf (Signal INFO): " "$INFO_DATEN/haenger.log" 2>/dev/null; then
      echo "FEHLER: kill -INFO schrieb keinen Abruf in haenger.log"; cat "$INFO_DATEN/haenger.log" 2>/dev/null || true
      kill "$INFO_PID" 2>/dev/null || true; exit 1
    fi
    if ! kill -0 "$INFO_PID" 2>/dev/null; then echo "FEHLER: das Programm wurde durch kill -INFO beendet"; exit 1; fi
    echo "Mac-Probe Haenger-Befehl: Abruf (Signal INFO) in haenger.log, Programm laeuft weiter"
    kill "$INFO_PID" 2>/dev/null || true
    sleep 3
    ;;
esac

starte() { # Modus Ordner
  # Linux: AppImage ohne FUSE entpackt sich nach $TMPDIR und nimmt einen schon
  # entpackten Stand wieder; darum je Start ein eigener, frischer TMPDIR.
  local tmp="$AUS/tmp/$(date +%s%N)"
  mkdir -p "$tmp"
  TMPDIR="$tmp" LERNPLATTFORM_UPDATE_AUTO="$1" LERNPLATTFORM_UPDATE_ORDNER="$2" "$APP" || echo "Rueckgabe $?"
}

warte_auf() { # Version, die erreicht sein muss (Update laeuft nach dem Beenden weiter)
  # Modus "version" laesst den Merker stehen; erst "bericht" prueft wie der Programmstart
  for _ in $(seq 1 30); do
    # Mac-Fix A 1.68.1 (Vorproben 52430409642 und 52441430316, osx-arm64): am Mac ersetzt der Updater (UpdateMac) das ganze
    # Buendel. Startete die Probe das Programm, waehrend er das tat, fehlten ihm danach Ordner und Paket (getcwd null, Godot-
    # Fehlerfenster bzw. "Could not determine process path"), das Fenster wartete auf einen Klick. Wie Nico erst starten, wenn
    # der Updater fertig ist (hoechstens 120 s, sonst rot).
    case "$RID" in
      osx-*)
        local w=0
        while pgrep -f "$BUNDLE/Contents/MacOS/UpdateMac" > /dev/null && [ "$w" -lt 120 ]; do sleep 1; w=$((w + 1)); done
        if pgrep -f "$BUNDLE/Contents/MacOS/UpdateMac" > /dev/null; then
          echo "FEHLER: Updater (UpdateMac) nach 120 s nicht fertig"; pgrep -fl UpdateMac; diagnose; return 1
        fi
        [ "$w" = 0 ] || echo "warte_auf $1: Updater nach $w s fertig, erst dann Start"
        ;;
    esac
    starte version "$AUS"
    if tail -n 1 "$LERNPLATTFORM_UPDATE_BERICHT" | grep -q "Version $1;"; then return 0; fi
    sleep 4
  done
  echo "FEHLER: Version $1 nicht erreicht"; cat "$LERNPLATTFORM_UPDATE_BERICHT"; diagnose; return 1
}

diagnose() { # Sammelliste 520 (Lauf 1460 V1): wie endete der Lauf? update.log (Zeilen "Auto ...") und Velopack-Protokoll
  echo "----- update.log (letzte 40 Zeilen) -----"
  tail -n 40 "$LERNPLATTFORM_DATEN/update.log" 2>/dev/null || echo "(kein update.log)"
  local vlog="${LOCALAPPDATA:-}/velopack/velopack.log"
  if [ -n "${LOCALAPPDATA:-}" ] && [ -f "$vlog" ]; then
    echo "----- velopack.log (letzte 60 Zeilen) -----"
    tail -n 60 "$vlog"
  fi
}

letzte() { # letzte Zeile des Berichts ohne \r (Windows schreibt CRLF; grep -x vergleicht die ganze Zeile)
  tail -n 1 "$LERNPLATTFORM_UPDATE_BERICHT" | tr -d '\r'
}

pruefe_abschluss() { # Anzeige, Zahl der Kopien
  starte bericht "$AUS"
  if ! letzte | grep -qx "bericht: Abschluss ok $1; Kopien vor dem Update: $2"; then
    echo "FEHLER: erwartet Abschluss ok $1 mit $2 Kopien"; cat "$LERNPLATTFORM_UPDATE_BERICHT"; return 1
  fi
  # zweiter Start: keine zweite Meldung
  starte bericht "$AUS"
  if ! letzte | grep -qx "bericht: Abschluss keiner; Kopien vor dem Update: $2"; then
    echo "FEHLER: zweite Meldung nach dem Neustart"; cat "$LERNPLATTFORM_UPDATE_BERICHT"; return 1
  fi
}

pruefe_notizen() { # Weisung P8-53: das angebotene Paket hat Notizen, das Update-Fenster zeigte genau den Abschnitt
  if ! tr -d '\r' < "$LERNPLATTFORM_UPDATE_BERICHT" | grep "^suchen: Notizen " | tail -n 1 | grep -q "; sha256 $NOTIZEN_SHA256\$"; then
    echo "FEHLER: angebotenes Paket ohne die erwarteten Notizen (sha256 $NOTIZEN_SHA256)"; cat "$LERNPLATTFORM_UPDATE_BERICHT"; return 1
  fi
}

starte bericht "$AUS"
grep -q "bericht: Version 1.0.0-a.1.68.1;" "$LERNPLATTFORM_UPDATE_BERICHT"
case "$RID" in osx-*) echo "Mac-Startprobe $RID: installierte App gestartet, Version 1.0.0-a.1.68.1, Datenordner-Probe angelegt" ;; esac
letzte | grep -qx "bericht: Abschluss keiner; Kopien vor dem Update: 0"
# Patch A 0.39.0 (Sammelliste 203, Probe (b)): Bundle, das der Benutzer nicht aendern darf (wie eine Installation
# "fuer alle Benutzer" in /Applications, Dateien gehoeren root). Gegenprobe: der alte stille Weg muss scheitern
# ("Not allowed to ask for elevated permissions"); mit dem Fix startet der Updater ohne --silent und will nach dem
# Passwort fragen ("will attempt to elevate"). Die Passwort-Eingabe kann die CI nicht vornehmen: Dialog beenden,
# Besitz zurueck, dann die normale Update-Kette. Jeder Versuch legt eine Kopie vor_update_* an (ZUSATZ).
ZUSATZ=0
case "$RID" in
  osx-*)
    VLOG="$HOME/Library/Logs/velopack_$ID.log"
    zeilen() { if [ -f "$VLOG" ]; then wc -l < "$VLOG" | tr -d ' '; else echo 0; fi; }
    warte_log() { # Text, ab Zeile
      for _ in $(seq 1 45); do
        if [ -f "$VLOG" ] && tail -n +"$(($2 + 1))" "$VLOG" | grep -q "$1"; then return 0; fi
        sleep 2
      done
      echo "FEHLER: im Velopack-Log fehlt nach Zeile $2: $1"; tail -n +"$(($2 + 1))" "$VLOG" 2>/dev/null | tail -n 40 || true; return 1
    }
    aufraeumen() { # Updater, Passwort-Dialog und eine vom Updater neu geoeffnete alte App beenden
      sleep 5
      pkill -f "$BUNDLE/Contents/MacOS/UpdateMac" || true
      pkill -x osascript || true
      pkill -f "$BUNDLE/Contents/MacOS/$EXE" || true
      sleep 3
    }
    sudo chown -R root:wheel "$BUNDLE"
    sudo chmod -R go-w "$BUNDLE"
    if touch "$BUNDLE/Contents/MacOS/.schreibtest" 2>/dev/null; then echo "FEHLER: Probe (b) Bundle ist noch beschreibbar"; exit 1; fi
    echo "--- Probe (b) Gegenprobe: alter stiller Weg bei nicht beschreibbarem Bundle ---"
    ab="$(zeilen)"
    export LERNPLATTFORM_UPDATE_GEGENPROBE_STILL=1
    starte suchen "$AUS/feed-A-1.68.2"
    unset LERNPLATTFORM_UPDATE_GEGENPROBE_STILL
    warte_log "Not allowed to ask for elevated permissions" "$ab"
    aufraeumen
    starte version "$AUS"
    tail -n 1 "$LERNPLATTFORM_UPDATE_BERICHT" | grep -q "Version 1.0.0-a.1.68.1;" || { echo "FEHLER: Gegenprobe (b) hat doch aktualisiert"; exit 1; }
    echo "Gegenprobe (b): still gescheitert wie bei Nico (Version bleibt 1.0.0-a.1.68.1)"
    echo "--- Probe (b): mit Fix fragt der Updater nach dem Passwort ---"
    ab="$(zeilen)"
    starte suchen "$AUS/feed-A-1.68.2"
    warte_log "will attempt to elevate permissions" "$ab"
    # diese Zeile schreibt der Updater auch auf dem stillen Weg; entscheidend ist, dass danach kein "Not allowed" folgt
    sleep 8
    echo "Probe (b): laeuft der Updater noch (wartet auf das Passwort)? $(pgrep -f "$BUNDLE/Contents/MacOS/UpdateMac" >/dev/null && echo ja || echo nein)"
    echo "--- Velopack-Log ab Probe (b) ---"; tail -n +"$((ab + 1))" "$VLOG" | grep -E "\[update:" | tail -n 15 || true
    if tail -n +"$((ab + 1))" "$VLOG" | grep -q "Not allowed to ask for elevated permissions"; then
      echo "FEHLER: Probe (b) Updater lief trotz nicht beschreibbarem Bundle still"; tail -n +"$((ab + 1))" "$VLOG" | tail -n 40; exit 1
    fi
    grep -q "Mac: Programmordner nicht beschreibbar, Update mit Passwortabfrage." "$LERNPLATTFORM_DATEN/update.log" \
      || { echo "FEHLER: Probe (b) Zeile in update.log fehlt"; cat "$LERNPLATTFORM_DATEN/update.log"; exit 1; }
    aufraeumen
    sudo chown -R "$(id -un)":staff "$BUNDLE"
    chmod -R u+w "$BUNDLE"
    echo "Probe (b): Updater ohne --silent gestartet (Passwortabfrage), Zeile in update.log"
    # Merker der beiden abgebrochenen Versuche wie beim naechsten Programmstart abschliessen (Meldung "nicht abgeschlossen")
    starte bericht "$AUS"
    letzte | grep -q "Abschluss FEHLER" || { echo "FEHLER: Probe (b) Merker nicht als gescheitert gemeldet"; cat "$LERNPLATTFORM_UPDATE_BERICHT"; exit 1; }
    ZUSATZ=2
    ;;
esac
starte suchen "$AUS/feed-A-1.68.2"
pruefe_notizen
warte_auf 1.0.0-a.1.68.2
pruefe_abschluss "A 1.68.2" $((1 + ZUSATZ))
if [ "$EIN_PROGRAMM" = 1 ]; then
  case "$RID" in
    osx-*)
      # Mac-Fix A 1.68.1: nach dem Update liegt im selben Buendel das eine Programm (Godot-Paket neben dem Programm, keine
      # Avalonia), Kennung unveraendert (sonst saehe macOS ein anderes Programm: Rechte, Dock, Spotlight)
      test -f "$BUNDLE/Contents/Resources/$EXE.pck" || { echo "FEHLER: nach dem Update kein Godot-Paket $EXE.pck im Buendel"; ls "$BUNDLE/Contents/Resources"; exit 1; }
      test ! -e "$BUNDLE/Contents/MacOS/Avalonia.Base.dll" || { echo "FEHLER: nach dem Update noch Avalonia im Buendel"; exit 1; }
      NEU_KENNUNG="$(/usr/libexec/PlistBuddy -c "Print :CFBundleIdentifier" "$BUNDLE/Contents/Info.plist")"
      [ "$NEU_KENNUNG" = "$ALT_KENNUNG" ] || { echo "FEHLER: Kennung nach dem Update $NEU_KENNUNG statt $ALT_KENNUNG"; exit 1; }
      # nur Angabe (vpk legt UpdateMac und sq.version ohne eigene Signatur dazu, wie bei der alten App); das Programm selbst lief
      echo "Mac: Signatur des Buendels nach dem Update: $(codesign --verify --deep --strict "$BUNDLE" 2>&1 | tr '\n' ' ' | cut -c1-200 || true)"
      echo "Mac: Update alte App A 1.68.1 -> ein Programm A 1.68.2 im selben Buendel, Kennung $NEU_KENNUNG"
      ;;
  esac
  # Gegenprobe (c) (Weisung EE-W37 Punkt 2): ein kaputter Weg muss rot sein. Das eine Programm ohne VelopackApp.Run (der Fund
  # dieser Probe, Meldung EE-32) kennt seinen Ort nicht: die Suche muss mit FEHLER enden, die Version bleiben, keine Kopie und
  # kein Installer dazukommen. Erst danach der echte Weg auf B 0.1.0.
  LERNPLATTFORM_UPDATE_GEGENPROBE_OHNE_ORT=1 starte suchen "$AUS/feed-B-0.1.0"
  rot_c="$(letzte)"
  echo "$rot_c" | grep -q "^suchen: FEHLER .*VelopackLocator" || { echo "FEHLER: Gegenprobe (c) ohne Velopack-Ort nicht rot"; cat "$LERNPLATTFORM_UPDATE_BERICHT"; exit 1; }
  starte version "$AUS"
  letzte | grep -q "Version 1.0.0-a.1.68.2;" || { echo "FEHLER: Gegenprobe (c) hat doch aktualisiert"; cat "$LERNPLATTFORM_UPDATE_BERICHT"; exit 1; }
  echo "Gegenprobe (c): ohne Velopack-Ort rot erkannt ($(echo "$rot_c" | cut -c1-90)), Version bleibt 1.0.0-a.1.68.2"
  # Gegenprobe (d) (Mac-Fix A 1.68.1, Vorprobe 52430409642 osx-arm64): ein Fehler beim Start an der Stelle von VelopackApp.Run
  # (dort: "Could not determine process path", als das Programm startete, waehrend Velopack das Buendel ersetzte) liess das
  # Programm 30 Minuten ohne Inhalt weiterlaufen. Es muss enden (hoechstens 120 s), mit Eintrag in fehler.log.
  tmp_d="$AUS/tmp/d$(date +%s)"; mkdir -p "$tmp_d"
  TMPDIR="$tmp_d" LERNPLATTFORM_UPDATE_AUTO=version LERNPLATTFORM_UPDATE_ORDNER="$AUS" LERNPLATTFORM_UPDATE_GEGENPROBE_STARTFEHLER=1 \
    "$APP" > "$AUS/gegenprobe_d.log" 2>&1 &
  pid_d=$!; s_d=$SECONDS
  while kill -0 "$pid_d" 2>/dev/null && [ $((SECONDS - s_d)) -lt 120 ]; do sleep 1; done
  if kill -0 "$pid_d" 2>/dev/null; then
    kill -9 "$pid_d" 2>/dev/null || true
    echo "FEHLER: Gegenprobe (d): Programm nach Startfehler nach 120 s nicht beendet (haengt)"; tail -n 30 "$AUS/gegenprobe_d.log"; exit 1
  fi
  rc_d=0; wait "$pid_d" || rc_d=$?
  grep -q "Gegenprobe (d)" "$LERNPLATTFORM_DATEN/fehler.log" 2>/dev/null || { echo "FEHLER: Gegenprobe (d): kein Eintrag in fehler.log"; tail -n 30 "$AUS/gegenprobe_d.log"; exit 1; }
  starte version "$AUS"
  letzte | grep -q "Version 1.0.0-a.1.68.2;" || { echo "FEHLER: Gegenprobe (d) hat die Version veraendert"; cat "$LERNPLATTFORM_UPDATE_BERICHT"; exit 1; }
  echo "Gegenprobe (d): Startfehler beendet das Programm nach $((SECONDS - s_d)) s (Rueckgabe $rc_d), Eintrag in fehler.log, Version bleibt"
fi
starte suchen "$AUS/feed-B-0.1.0"
pruefe_notizen
warte_auf 1.0.0-b.0.1.0
pruefe_abschluss "B 0.1.0" $((2 + ZUSATZ))
starte suchen "$AUS/feed-A-1.68.2"
grep -q "suchen: kein neueres Paket" "$LERNPLATTFORM_UPDATE_BERICHT"
# Probe stammt immer noch aus der ersten Version
test "$(grep -c "Probe: angelegt von 1.0.0-a.1.68.1" "$LERNPLATTFORM_UPDATE_BERICHT")" -eq "$(grep -c "Probe:" "$LERNPLATTFORM_UPDATE_BERICHT")"
# update.log im Datenordner: beide Kopien und beide Starts des Updaters stehen drin
test "$(grep -c "| Programm | Installer wird gestartet: Velopack" "$LERNPLATTFORM_DATEN/update.log")" -eq $((2 + ZUSATZ))
# T5 (Phase 6, Sammelliste 46): nur zaehlen, keine Wiederholung (sie wuerde eine Sperre verdecken,
# die auch Nutzer traefe); "Version nicht erreicht" bleibt oben rot
echo "T5 Velopack-Sperre (Sammelliste 46): $(grep -c "AcquireLockFailed" "$LERNPLATTFORM_UPDATE_BERICHT" || true) mal im Bericht"

# A 0.53.3 (Sammelliste 256, Weisung P12-113): Feed des eigenen Kanals beim ECHTEN GitHub ueber dieselbe Quelle wie
# die Suche im Programm (nur der Feed des neuesten Releases der Linie, Wiederholung bei Stoerung), nur lesend, nur in
# der CI. Er muss die hoechste veroeffentlichte vA laut GitHub-API nennen (Paketversion 1.0.0-a.<vA>).
if [ "${CI:-}" = "true" ]; then
  SOLL_A="$("$PY" -I "$WURZEL/werkzeuge/pakete/github_neueste.py" vA)" || { echo "FEHLER: GitHub-API nennt keine vA"; exit 1; }
  export LERNPLATTFORM_UPDATE_KANAL="$KANAL"
  starte feed "$AUS"
  unset LERNPLATTFORM_UPDATE_KANAL
  tr -d '\r' < "$LERNPLATTFORM_UPDATE_BERICHT" | grep "^feed: WIEDERHOLUNG" || true
  # Sammelliste 269 (Weisung P12-132, Lauf 751: 403 rate limit am Mac): mit GITHUB_TOKEN (setzt die CI) muss die
  # Feed-Probe angemeldet fragen
  if [ -n "${GITHUB_TOKEN:-}" ] && ! tr -d '\r' < "$LERNPLATTFORM_UPDATE_BERICHT" | grep -qx "feed: ANGEMELDET ja"; then
    echo "FEHLER: Feed-Probe fragt GitHub nicht angemeldet (Sammelliste 269)"; tail -n 5 "$LERNPLATTFORM_UPDATE_BERICHT"; exit 1
  fi
  if ! tr -d '\r' < "$LERNPLATTFORM_UPDATE_BERICHT" | grep -qx "feed: neueste 1.0.0-a.$SOLL_A (Kanal $KANAL)"; then
    echo "FEHLER: Feed (Kanal $KANAL) nennt nicht 1.0.0-a.$SOLL_A (vA$SOLL_A laut GitHub-API)"; tail -n 5 "$LERNPLATTFORM_UPDATE_BERICHT"; exit 1
  fi
  echo "Feed-Probe GitHub: Kanal $KANAL nennt 1.0.0-a.$SOLL_A (neueste vA laut API)"
fi

# T4 (Phase 6, Sammelliste 11): Deinstallation unter Windows laesst Datenordner und Lernstand stehen,
# auch den echten Datenordner %APPDATA%\Fachinformatiker-Lernplattform (ohne LERNPLATTFORM_DATEN)
case "$RID" in
  win-*)
    ECHT="$(cygpath -u "$APPDATA")/$ID"
    # nie auf einem echten PC: die Probe deinstalliert und darf einen echten Lernstand nie beruehren
    if [ "${CI:-}" != "true" ]; then echo "FEHLER: T4 laeuft nur in der CI (CI=true)"; exit 1; fi
    if [ -e "$ECHT" ]; then echo "FEHLER: T4 echter Datenordner besteht schon, wird nicht angefasst: $ECHT"; exit 1; fi
    tmp="$AUS/tmp/echt"
    mkdir -p "$tmp"
    TMPDIR="$tmp" LERNPLATTFORM_UPDATE_AUTO=bericht LERNPLATTFORM_UPDATE_ORDNER="$AUS" env -u LERNPLATTFORM_DATEN "$APP" || echo "Rueckgabe $?"
    test -f "$ECHT/lernplattform.db" && test -f "$ECHT/update_probe.txt" || { echo "FEHLER: T4 echter Datenordner nicht angelegt: $ECHT"; exit 1; }
    vorher="$( (cd "$ECHT" && find . -type f | sort | xargs sha256sum); (cd "$LERNPLATTFORM_DATEN" && find . -type f | sort | xargs sha256sum) )"
    WURZEL_APP="$(cygpath -u "$LOCALAPPDATA")/$ID"
    env -u LERNPLATTFORM_DATEN "$WURZEL_APP/Update.exe" --silent uninstall || echo "Update.exe Rueckgabe $?"
    for _ in $(seq 1 30); do [ -e "$APP" ] || break; sleep 2; done
    if [ -e "$APP" ]; then echo "FEHLER: T4 Programm nach der Deinstallation noch da: $APP"; exit 1; fi
    nachher="$( (cd "$ECHT" && find . -type f | sort | xargs sha256sum); (cd "$LERNPLATTFORM_DATEN" && find . -type f | sort | xargs sha256sum) )"
    if [ "$vorher" != "$nachher" ]; then
      echo "FEHLER: T4 Datenordner nach der Deinstallation veraendert"; diff <(echo "$vorher") <(echo "$nachher") || true; exit 1
    fi
    echo "T4 Deinstallation: Programm entfernt, $(echo "$nachher" | wc -l) Dateien in beiden Datenordnern unveraendert"
    ;;
  osx-*)
    # Patch A 0.37.0 (Sammelliste 203, Probe (a)): das Paket darf "fuer alle Benutzer" (/Applications, dorthin legte
    # der grafische Installer A 0.35.0 bei Nico) nicht mehr anbieten. Geprueft wird, welche Orte der Installer selbst
    # fuer das Paket erlaubt (installer -dominfo). Ein Einbau mit "sudo installer -target /" taugt nicht als Probe:
    # als root uebergeht der Befehl die Auswahl der Distribution (voller Lauf 479: auch das bearbeitete Paket landete
    # in /Applications); der grafische Installer zeigt nur die erlaubten Orte. Gegenprobe: unbearbeitetes Paket.
    echo "--- Probe (a): erlaubte Installationsorte (installer -dominfo) ---"
    orig="$(installer -dominfo -pkg "$AUS/pkg-original-A-1.68.1.pkg" 2>&1 || true)"
    bearb="$(installer -dominfo -pkg "${PKGS[0]}" 2>&1 || true)"
    echo "unbearbeitetes Paket: $(echo $orig)"
    echo "bearbeitetes Paket:   $(echo $bearb)"
    if ! grep -q "LocalSystem" <<<"$orig"; then
      echo "FEHLER: Gegenprobe (a) unbearbeitetes Paket bietet LocalSystem nicht an, die Probe waere nicht empfindlich"; exit 1
    fi
    echo "Gegenprobe (a): unbearbeitetes Paket bietet \"fuer alle Benutzer\" (LocalSystem) an, wie bei Nico"
    if ! grep -q "CurrentUserHomeDirectory" <<<"$bearb"; then
      echo "FEHLER: Probe (a) bearbeitetes Paket bietet \"Nur fuer mich\" (CurrentUserHomeDirectory) nicht an"; exit 1
    fi
    if grep -q "LocalSystem" <<<"$bearb"; then
      echo "FEHLER: Probe (a) bearbeitetes Paket bietet weiter \"fuer alle Benutzer\" (LocalSystem) an"; exit 1
    fi
    echo "Probe (a): bearbeitetes Paket bietet nur noch \"Nur fuer mich\" (~/Applications) an"
    ;;
esac
echo "UPDATE-PROBE GRUEN"
cat "$LERNPLATTFORM_UPDATE_BERICHT"
echo "--- update.log ---"
cat "$LERNPLATTFORM_DATEN/update.log"
