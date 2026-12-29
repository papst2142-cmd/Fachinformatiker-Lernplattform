#!/bin/bash
# Eine Engine, Mac-Fix A 1.68.1 (Weisungen EE-W41 Punkt 1, EE-W44): das EINE Programm am Mac. Wie unter Windows und Linux ist das
# Programm der Godot-Export, aber ohne Starter (GU-121: Velopack startet das Programm am Mac bei keinem eigenen Schritt, also
# erscheint nie ein leeres Fenster). Aus dem Export Spiel.app wird ein fertiges Buendel Lernplattform.app (Weg der Mac-Probe
# velopack_probe_mac.sh, EE-W35 Punkt 3): Programm Contents/MacOS/Lernplattform (wie die alte App, vpk -e Lernplattform),
# Godot-Paket Resources/Lernplattform.pck (Godot sucht es neben dem Programmnamen), Kennung CFBundleIdentifier wie die alte App
# (vpk-Vorgabe fuer ein Buendel aus einem Ordner: com.<packId>.<packId>, Zeichen ausser Buchstabe/Ziffer/_/. als _), Name,
# Version und Symbol. Danach neue Ad-hoc-Signatur (jede Aenderung am Buendel macht die alte ungueltig).
# vpk pack -p <ziel>/Lernplattform.app nimmt das Buendel dann unveraendert (vorgefertigtes .app, kein eigener Bau durch vpk).
# Aufruf: mac_programm.sh <osx-arm64|osx-x64> <zielordner> <Anzeige-Version, z. B. 1.0.0-a.1.68.1> <icon.icns>
set -euo pipefail
RID=$1; ZIEL=$2; VERSION=$3; ICON=$4
WURZEL=$(cd "$(dirname "$0")/../.." && pwd)
EXE=Lernplattform
KENNUNG="com.Fachinformatiker_Lernplattform.Fachinformatiker_Lernplattform"
case "$RID" in osx-arm64|osx-x64) ;; *) echo "FEHLER: mac_programm.sh nur osx-arm64|osx-x64, nicht $RID"; exit 1 ;; esac
[ "$(uname -s)" = Darwin ] || { echo "FEHLER: mac_programm.sh nur unter macOS"; exit 1; }
test -f "$ICON" || { echo "FEHLER: Symbol $ICON fehlt"; exit 1; }
mkdir -p "$ZIEL"; ZIEL=$(cd "$ZIEL" && pwd)
EXPORT="$ZIEL/export"
rm -rf "$EXPORT" "$ZIEL/$EXE.app"
bash "$WURZEL/werkzeuge/godot/export.sh" "$RID" "$EXPORT"
mv "$EXPORT/Spiel.app" "$ZIEL/$EXE.app"
rm -rf "$EXPORT"
APP="$ZIEL/$EXE.app"
alt=$(find "$APP/Contents/MacOS" -maxdepth 1 -type f | head -n 1); altname=$(basename "$alt")
test -n "$altname" || { echo "FEHLER: kein Programm in $APP/Contents/MacOS"; exit 1; }
[ "$altname" = "$EXE" ] || mv "$alt" "$APP/Contents/MacOS/$EXE"
if [ -f "$APP/Contents/Resources/$altname.pck" ] && [ "$altname" != "$EXE" ]; then
  mv "$APP/Contents/Resources/$altname.pck" "$APP/Contents/Resources/$EXE.pck"
fi
PL="$APP/Contents/Info.plist"
pb() { /usr/libexec/PlistBuddy -c "$1" "$PL"; }
setze() { pb "Set :$1 $2" 2>/dev/null || pb "Add :$1 string $2"; }
setze CFBundleExecutable "$EXE"
setze CFBundleIdentifier "$KENNUNG"
setze CFBundleName "Fachinformatiker Lernplattform"
setze CFBundleDisplayName "Fachinformatiker Lernplattform"
kurz=$(echo "$VERSION" | sed -E 's/^([0-9]+\.[0-9]+\.[0-9]+).*/\1/')
setze CFBundleShortVersionString "$kurz"
setze CFBundleVersion "$VERSION"
cp "$ICON" "$APP/Contents/Resources/Lernplattform.icns"
setze CFBundleIconFile Lernplattform.icns
codesign --force --deep --sign - "$APP" > /dev/null 2>&1
codesign --verify --deep --strict "$APP" || { echo "FEHLER: Ad-hoc-Signatur von $APP ungueltig"; exit 1; }
test -x "$APP/Contents/MacOS/$EXE" || { echo "FEHLER: $APP/Contents/MacOS/$EXE fehlt"; exit 1; }
test ! -e "$APP/Contents/MacOS/Avalonia.Base.dll" || { echo "FEHLER: Avalonia im einen Programm"; exit 1; }
echo "Mac-Programm $RID: $APP (Programm vorher '$altname', Kennung $(pb 'Print :CFBundleIdentifier'), Version $(pb 'Print :CFBundleVersion'))"
