#!/usr/bin/env bash
# S 0.84.0 (Plan GU-55 Teil T6, Android): Update am Tablet von S 0.83.0 (Stand des Tags vS0.83.0, altes Fenster mit Avalonia) auf
# diesen Bau, Datei fuer Datei. Gegenstueck zu werkzeuge/stadtbau/update_probe_alt_neu.sh (PC). Nur CI, im Emulator des Jobs
# "werkzeug (android, APK und Update-Probe)" nach update_probe.sh (Aufruf aus werkzeuge/android/emulator_proben.sh).
# Die echte S 0.83.0-APK traegt den Release-Schluessel, die APK dieses Laufs den Testschluessel; Android nimmt ein Update nur mit
# gleichem Schluessel an. Darum baut die CI den Quelltext des Tags vS0.83.0 als Probe-APK (-p:UpdateProbe=true) mit dem
# Testschluessel dieses Laufs; der Programmcode ist der von S 0.83.0, nur die Unterschrift ist eine andere.
# Aufruf: update_probe_alt_neu_android.sh <apk alt (S 0.83.0)> <apk neu (dieser Bau)> <ergebnisdatei>
# Ablauf:
#   1 alt per adb installieren, einmal starten (Liste der Releases ohne Werkzeug-Release: KEIN ANGEBOT), Datenordner finden.
#   2 Datenordner mit echten Dateien aus tests/Stadtbau.Tests/Testdaten fuellen (projekte, blueprints, strassenzuege, sicherungen,
#     exporte) plus einstellungen.json, fehler.log, update.log; Pruefsummen merken. Lesen und Schreiben ueber "adb root" (Abbild
#     google_apis), Besitzer und SELinux-Kennung wie die App.
#   3 alt starten, das Werkzeug findet das Release dieses Baus, laedt, prueft und uebergibt es an Android (echter Ablauf).
#   4 Erwartung: Versionscode von neu installiert, Unterschrift gleich, jede Datei aus 2 Byte fuer Byte gleich (update.log darf wachsen).
#   5 neu starten: meldet seine Version und KEIN ANGEBOT; danach alle Dateien ausser update.log weiter gleich (kein Startfehler
#     in fehler.log).
# Rot (Rueckgabe 1) mit Zeilen FEHLER:.
set -u
APK0=$1; APK1=$2; ERGEBNIS=$3
PORT=8766   # wie update_probe.sh: die APK dieses Baus (stadtbau-probe-0) sucht dort
PAKET=io.github.papst2142cmd.stadtbau
KENNUNG=Fachinformatiker-Stadtbau
TD="$(cd "$(dirname "$0")/../.." && pwd)/tests/Stadtbau.Tests/Testdaten"
SERVER=$(mktemp -d)
LOG=$(mktemp)
: > "$ERGEBNIS"
zeile() { echo "$*" | tee -a "$ERGEBNIS"; }
fehler() { zeile "FEHLER: $*"; rc=1; }
rc=0

BT=$(ls -d "$ANDROID_HOME"/build-tools/* | sort -V | tail -n 1)
badging() { "$BT/aapt2" dump badging "$1" | head -n 1; }
code() { badging "$1" | sed -nE "s/.* versionCode='([0-9]+)'.*/\1/p"; }
version() { badging "$1" | sed -nE "s/.* versionName='([^']+)'.*/\1/p"; }
zert() { "$BT/apksigner" verify --print-certs "$1" | grep "SHA-256" | head -n 1 | awk '{print $NF}'; }
C0=$(code "$APK0"); C1=$(code "$APK1"); V0=$(version "$APK0"); V1=$(version "$APK1")
zeile "Alt $V0 ($C0) -> neu $V1 ($C1)"
[ "$V0" = "S 0.83.0" ] || { zeile "FEHLER: alte APK ist '$V0' statt S 0.83.0"; exit 1; }
[ -n "$C1" ] && [ "$C0" -lt "$C1" ] || { zeile "FEHLER: Versionscodes nicht lesbar oder nicht steigend"; exit 1; }
[ "$(zert "$APK0")" = "$(zert "$APK1")" ] || { zeile "FEHLER: alt und neu mit verschiedenen Schluesseln (Update unmoeglich)"; exit 1; }
for d in projekt_S0.83.0_senke.fisbau blueprint_S0.83.0_textur.fisblueprint strassenzug_S0.51.0.fisstrassenzug stadt_S0.80.4_senke.fistadt; do
  [ -f "$TD/$d" ] || { zeile "FEHLER: Testdatei $TD/$d fehlt"; exit 1; }
done

python3 -I -m http.server "$PORT" --bind 0.0.0.0 --directory "$SERVER" > "$SERVER/../server_$PORT.log" 2>&1 &
SERVER_PID=$!
trap 'kill $SERVER_PID 2>/dev/null; rm -rf "$SERVER" "$LOG"' EXIT

# Liste der Releases wie bei GitHub: immer ein neueres Release der Lernplattform (Lockvogel), mit $1 auch das Werkzeug-Release
liste() {
  local apk=${1:-} ver="" name=""
  rm -f "$SERVER"/*.apk
  cp "$APK0" "$SERVER/Fachinformatiker-Lernplattform-A-9.9.9-android-arm64.apk"
  if [ -n "$apk" ]; then
    ver=$(version "$apk"); ver=${ver// /}
    name="Fachinformatiker-Stadtbau-${ver:0:1}-${ver:1}-android-arm64.apk"
    cp "$apk" "$SERVER/$name"
  fi
  python3 -I - "$SERVER" "$PORT" "$ver" "$name" <<'PY'
import hashlib, json, os, sys
ordner, port, ver, name = sys.argv[1:5]
def release(tag, datei):
    daten = open(os.path.join(ordner, datei), "rb").read()
    sha = hashlib.sha256(daten).hexdigest()
    text = ("Emulator-Probe\n\n## Prüfsummen (SHA-256)\n\n| Datei | Größe | SHA-256 |\n|---|---|---|\n"
            f"| `{datei}` | {len(daten)} | `{sha}` |\n")
    return {"tag_name": tag, "draft": False, "prerelease": False, "html_url": f"http://10.0.2.2:{port}/",
            "body": text, "assets": [{"name": datei, "size": len(daten), "digest": "sha256:" + sha,
                                      "browser_download_url": f"http://10.0.2.2:{port}/{datei}"}]}
liste = [release("vA9.9.9", "Fachinformatiker-Lernplattform-A-9.9.9-android-arm64.apk")]
if name:
    liste.append(release("v" + ver, name))
with open(os.path.join(ordner, "releases.json"), "w", encoding="utf-8") as f:
    json.dump(liste, f, ensure_ascii=False)
PY
}

installiert() { adb shell dumpsys package "$PAKET" | grep -m 1 -oE "versionCode=[0-9]+" | cut -d= -f2; }

starten() {   # wie update_probe.sh: ein Versuch gilt erst, wenn eine Activity des Pakets vorn ist
  adb logcat -c
  adb shell am force-stop "$PAKET" > /dev/null 2>&1 || true
  local v w vorn
  for v in 1 2 3 4 5 6; do
    adb shell monkey -p "$PAKET" -c android.intent.category.LAUNCHER 1 > /dev/null 2>&1
    for w in 1 2 3 4 5; do
      sleep 2
      vorn=$(adb shell dumpsys activity activities 2>/dev/null | tr -d '\r' | grep -m 1 -E "topResumedActivity=|mResumedActivity:" || true)
      case "$vorn" in *"$PAKET/"*) zeile "Start: Versuch $v, Activity vorn"; return 0 ;; esac
    done
    sleep 3
  done
  zeile "FEHLER: App startet nicht (6 Versuche)"
  return 1
}

warten() {   # $1 Sekunden, $2 Muster in UPDATEPROBE-Zeilen, das das Warten beendet
  local t=0
  while [ $t -lt "$1" ]; do
    sleep 5; t=$((t + 5))
    adb logcat -d -s UPDATEPROBE:I > "$LOG" 2>/dev/null || true
    grep -q "UPDATEPROBE: \($2\)" "$LOG" && break
  done
  sed 's/^.*UPDATEPROBE: /  /' "$LOG" | tee -a "$ERGEBNIS"
}

tippen() {   # Knopf im Fenster von Android ("Update", "Aktualisieren", "Installieren")
  adb shell uiautomator dump /sdcard/ui.xml > /dev/null 2>&1 || return 1
  adb shell cat /sdcard/ui.xml > "$SERVER/ui.xml" 2>/dev/null || return 1
  python3 -I - "$SERVER/ui.xml" <<'PY'
import re, sys
xml = open(sys.argv[1], encoding="utf-8", errors="replace").read()
for knoten in re.findall(r"<node [^>]*>", xml):
    text = re.search(r' text="([^"]*)"', knoten)
    if text and text.group(1).strip().lower() in ("update", "aktualisieren", "install", "installieren"):
        b = re.search(r'bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"', knoten)
        if b:
            x1, y1, x2, y2 = map(int, b.groups())
            print((x1 + x2) // 2, (y1 + y2) // 2)
            break
PY
}

summen() {   # $1 Ausgabedatei, Rest = Dateien relativ zum Datenordner
  local aus=$1; shift
  adb shell "cd '$W' && sha256sum $*" | tr -d '\r' > "$aus"
}

pruefen() {  # $1 Datei mit Sollsummen, $2 Text fuer den Fehler
  local ist="$SERVER/ist.txt" namen
  namen=$(awk '{print $2}' "$1" | tr '\n' ' ')
  summen "$ist" $namen
  if ! diff "$1" "$ist" > "$SERVER/diff.txt"; then
    fehler "$2"; sed 's/^/  /' "$SERVER/diff.txt" | tee -a "$ERGEBNIS"
    return 1
  fi
  return 0
}

# 1 alt installieren und einmal starten
adb root > /dev/null 2>&1; sleep 3; adb wait-for-device
[ "$(adb shell id -u | tr -d '\r')" = 0 ] || { zeile "FEHLER: adb root geht nicht (Abbild ohne root?)"; exit 1; }
adb uninstall "$PAKET" > /dev/null 2>&1 || true
adb install -r "$APK0" > /dev/null || { zeile "FEHLER: Installation von $V0 per adb"; exit 1; }
adb shell appops set "$PAKET" REQUEST_INSTALL_PACKAGES allow
liste
starten || exit 1
warten 90 "KEIN ANGEBOT\|FEHLER\|ANGEBOT"
grep -q "UPDATEPROBE: START Version $V0," "$LOG" || fehler "$V0 meldet beim ersten Start nicht seine Version"
grep -q "UPDATEPROBE: KEIN ANGEBOT" "$LOG" || fehler "$V0 ohne Werkzeug-Release: kein 'KEIN ANGEBOT'"
adb shell am force-stop "$PAKET"
W=$(adb shell "find /data/user/0/$PAKET -maxdepth 6 -type d -name $KENNUNG" | tr -d '\r' | head -n 1)
if [ -z "$W" ]; then
  # Die Probe-APK von S 0.83.0 sucht nur das Update und oeffnet kein Fenster; den Datenordner legt S 0.83.0 erst beim Oeffnen des
  # Fensters an (Werkzeugordner.Anlegen), bei Nico liegt er also immer da (Lauf 1720: nach dem ersten Start fehlte er). Darum hier
  # genau dort, wo S 0.83.0 ihn sucht: Werkzeugordner.StandardPfad fuer Android = LocalApplicationData/<Kennung>, und
  # LocalApplicationData von .NET auf Android = files/.local/share (diesen Ordner hat S 0.83.0 beim Start selbst angelegt).
  BASIS=/data/user/0/$PAKET/files/.local/share
  adb shell "[ -d '$BASIS' ]" || { zeile "FEHLER: $V0 hat $BASIS nicht angelegt (Datenordner nicht bestimmbar)"; adb shell "find /data/user/0/$PAKET -maxdepth 4" | tee -a "$ERGEBNIS"; exit 1; }
  W=$BASIS/$KENNUNG
  adb shell "mkdir -p '$W'"
  zeile "Datenordner von $V0 angelegt wie beim Oeffnen des Fensters: $W"
fi
zeile "Probe 1: $V0 installiert, Datenordner $W"

# 2 Daten wie bei Nico (echte Dateien der Testdaten)
DATEIEN=(projekte/probe.fisbau blueprints/probe.fisblueprint strassenzuege/probe.fisstrassenzug sicherungen/probe/probe.fisbau
         exporte/probe.fistadt einstellungen.json fehler.log update.log)
QUELLEN=("$TD/projekt_S0.83.0_senke.fisbau" "$TD/blueprint_S0.83.0_textur.fisblueprint" "$TD/strassenzug_S0.51.0.fisstrassenzug"
         "$TD/projekt_S0.83.0_senke.fisbau" "$TD/stadt_S0.80.4_senke.fistadt")
printf '{"dunkel": true}\n' > "$SERVER/einstellungen.json"
printf 'probe fehler.log von %s\n' "$V0" > "$SERVER/fehler.log"
adb shell "cat '$W/update.log' 2>/dev/null" > "$SERVER/update.log"
printf 'probe update.log von %s\n' "$V0" >> "$SERVER/update.log"
UID_APP=$(adb shell stat -c %u "/data/user/0/$PAKET" | tr -d "\r")   # Besitzer des App-Ordners (W kann von hier angelegt sein)
for i in "${!DATEIEN[@]}"; do
  d=${DATEIEN[$i]}
  q=${QUELLEN[$i]:-$SERVER/$d}
  adb shell mkdir -p "$W/$(dirname "$d")"
  adb push "$q" "$W/$d" > /dev/null || fehler "push $d"
done
adb shell "chown -R $UID_APP:$UID_APP '$W' && restorecon -R '$W'"
summen "$SERVER/vorher.txt" "${DATEIEN[@]}"
[ "$(wc -l < "$SERVER/vorher.txt")" -eq "${#DATEIEN[@]}" ] || fehler "nicht alle ${#DATEIEN[@]} Dateien im Datenordner"
sed 's/^/  /' "$SERVER/vorher.txt" | tee -a "$ERGEBNIS"
grep -v " update.log$" "$SERVER/vorher.txt" > "$SERVER/ohne_log.txt"
zeile "Probe 2: ${#DATEIEN[@]} Dateien im Datenordner (Besitzer $UID_APP)"

# 3 alt findet das Release dieses Baus und aktualisiert sich (echter Ablauf)
liste "$APK1"
starten || exit 1
rueckfrage=nein; getippt=nein; t=0
while [ $t -lt 300 ]; do
  sleep 5; t=$((t + 5))
  adb logcat -d -s UPDATEPROBE:I > "$LOG" 2>/dev/null || true
  if grep -q "UPDATEPROBE: STATUS -1" "$LOG"; then
    rueckfrage=ja
    if [ "$getippt" = nein ] && punkt=$(tippen) && [ -n "$punkt" ]; then adb shell input tap $punkt; getippt=ja; fi
  fi
  [ "$(installiert)" = "$C1" ] && break
  grep -q "UPDATEPROBE: \(FEHLER\|KEIN ANGEBOT\)" "$LOG" && break
done
sed 's/^.*UPDATEPROBE: /  /' "$LOG" | tee -a "$ERGEBNIS"
jetzt=$(installiert)
zeile "Probe 3: installiert $jetzt (Ziel $C1), Rueckfrage von Android: $rueckfrage, nach ${t} s"
[ "$jetzt" = "$C1" ] || fehler "Update $V0 -> $V1 nicht angekommen"

# 4 Daten nach dem Update
pruefen "$SERVER/ohne_log.txt" "Daten nach dem Update veraendert oder weg" && zeile "Probe 4: alle $(wc -l < "$SERVER/ohne_log.txt") Dateien ausser update.log Byte fuer Byte gleich"
adb shell "grep -q 'probe update.log von $V0' '$W/update.log'" || fehler "update.log nach dem Update ohne die alten Zeilen"

# 5 neu starten
liste "$APK1"
starten || rc=1
warten 120 "KEIN ANGEBOT\|FEHLER\|ANGEBOT"
grep -q "UPDATEPROBE: START Version $V1," "$LOG" || fehler "$V1 meldet nach dem Update nicht seine Version"
grep -q "UPDATEPROBE: KEIN ANGEBOT" "$LOG" || fehler "$V1 bekam ein Angebot oder einen Fehler statt keinem"
adb shell am force-stop "$PAKET"
pruefen "$SERVER/ohne_log.txt" "Daten nach dem ersten Start von $V1 veraendert (fehler.log: Startfehler?)" && zeile "Probe 5: $V1 startet, Daten weiter gleich"
if [ $rc -ne 0 ]; then
  echo "--- fehler.log"; adb shell cat "$W/fehler.log" 2>/dev/null | tee -a "$ERGEBNIS"
  echo "--- Absturz-Puffer"; adb logcat -d -b crash | tail -n 80 | tee -a "$ERGEBNIS"
fi
if [ $rc -eq 0 ]; then zeile "ERGEBNIS: gruen (Update $V0 -> $V1 am Tablet, alle Daten gleich)"; else zeile "ERGEBNIS: rot"; fi
exit $rc
