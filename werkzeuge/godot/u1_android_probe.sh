#!/usr/bin/env bash
# Eine Engine U1, Messung M2 (Plan EE-13, Weisung EE-W24): kann das Godot-Programm als eigene APK (Start-Activity, ohne die
# .NET-Android-App und ohne zweite .NET-Laufzeit) die heutige App ersetzen? Im Emulator der CI, nur Probe-Kennung und
# Probe-Schluessel.
# Aufruf: u1_android_probe.sh <heutige Probe-APK (App + Godot im Prozess :spiel)> <Godot-APK (gleiche Kennung, hoeherer Code)> <Kennung> <Ausgabe>
#   1 heutige App installieren und starten: sie legt update_probe.txt im Datenordner an ("angelegt von <Version>")
#   2 Godot-APK darueber installieren (adb install -r): klappt nur bei gleicher Kennung und gleichem Schluessel (Update-Weg)
#   3 starten in den kuenftigen Start-Bildschirm (LernStart, Zusatz ee_args=--lernstart; er braucht den Datenordner sofort);
#     die Probe (src/Start/AndroidProbe.cs) schreibt U1DATEN ins Systemprotokoll, sobald der Datenordner zum ersten Mal gefragt
#     wurde (nie aus dem Modul-Start: dort beendet jeder Godot-Aufruf unter Android den Prozess)
#   4 Befund: Start-Activity, Prozess, Datenordner, ob die Datenordner-Probe der App zu sehen ist
set -uo pipefail
ALT=$1; NEU=$2; PKG=$3; AUS=$4
mkdir -p "$AUS"
fehler() { echo "FEHLER: $1"; adb logcat -d -t 300 > "$AUS/logcat_fehler.txt" 2>&1; grep -aE "LPU1|godot|AndroidRuntime|FATAL" "$AUS/logcat_fehler.txt" | tail -n 80 | cut -c1-300; exit 1; }
starten() { adb shell monkey -p "$PKG" -c android.intent.category.LAUNCHER 1 > /dev/null 2>&1; }
code() { adb shell dumpsys package "$PKG" | tr -d '\r' | grep -m1 -oE "versionCode=[0-9]+"; }

adb install "$ALT" > "$AUS/install_alt.txt" 2>&1 || { cat "$AUS/install_alt.txt"; fehler "heutige APK nicht installiert"; }
echo "ALT $(code)"
adb logcat -c
starten
sleep 40
adb shell dumpsys activity activities | tr -d '\r' | grep -m1 -E "mResumedActivity|topResumedActivity" | sed 's/^ */ALT oben: /'
adb shell am force-stop "$PKG"
sleep 2

s=$(date +%s%3N)
adb install -r "$NEU" > "$AUS/install_neu.txt" 2>&1; rc=$?
echo "INSTALL Godot-APK ueber die App: rc=$rc ms=$(( $(date +%s%3N) - s )) $(tr -d '\r' < "$AUS/install_neu.txt" | tail -n 1)"
[ $rc = 0 ] || fehler "Godot-APK nicht als Update installierbar"
echo "NEU $(code)"

adb shell setprop debug.lernplattform.u1 1
adb logcat -c
s=$(date +%s%3N)
adb shell am start -n "$PKG/com.godot.game.GodotAppLauncher" --es ee_args --lernstart > "$AUS/start_neu.txt" 2>&1
zeile=""
for _ in $(seq 1 60); do
  zeile=$(adb logcat -d -s LPU1:I | tr -d '\r' | grep -m1 "U1DATEN" || true)
  [ -n "$zeile" ] && break
  sleep 1
done
echo "START bis U1DATEN ms=$(( $(date +%s%3N) - s ))"
sleep 20
adb shell dumpsys activity activities | tr -d '\r' | grep -m1 -E "mResumedActivity|topResumedActivity" | sed 's/^ */NEU oben: /'
echo "PROZESSE $(adb shell ps -A -o NAME | tr -d '\r' | grep "^$PKG" | tr '\n' ' ')"
adb shell setprop debug.lernplattform.u1 0
adb logcat -d > "$AUS/logcat_neu.txt" 2>&1
grep -aE "AndroidRuntime|FATAL|Unhandled" "$AUS/logcat_neu.txt" | head -n 20 | cut -c1-300
# ohne U1DATEN: ganze Spur des Starts (Godot, .NET, nativer Absturz), nicht nur die letzten Zeilen
[ -n "$zeile" ] || grep -aE "LPU1|godot|Godot|Fatal signal|DEBUG +:|libc +:|mono|dotnet|DOTNET|crash" "$AUS/logcat_neu.txt" | grep -v "GodotPluginRegistry" | head -n 120 | cut -c1-300
[ -n "$zeile" ] || fehler "keine Zeile U1DATEN (Modul-Start nicht erreicht oder Absturz)"
echo "$zeile" | sed 's/.*U1DATEN/U1DATEN/'
adb logcat -d -s LPU1:I | tr -d '\r' | grep -E "U1FUND|U1ENDE" | sed 's/.*\(U1FUND\|U1ENDE\)/\1/'
if echo "$zeile" | grep -q "probe=angelegt von"; then
  echo "BEFUND: das Godot-Programm sieht den Datenordner der heutigen App (Datenordner-Probe gefunden)"
else
  echo "BEFUND: das Godot-Programm sieht die Datenordner-Probe der heutigen App NICHT"
  # seit dem Fund M2 (Ablage.AppOrdnerQuelle) muss es ihn sehen: sonst rot
  fehler "Datenordner der App nicht gefunden"
fi
# U6 (EE-W33 Frage 1 = a): Update der einen APK ueber das Plugin LernUpdate; LernProgramm meldet Paket und Versionscode,
# die es ueber das Plugin von Android gelesen hat (gleich der installierten Godot-APK)
hz=$(grep -a "LERNPROGRAMM handy-update=" "$AUS/logcat_neu.txt" | tail -n 1 | sed 's/.*LERNPROGRAMM/LERNPROGRAMM/')
echo "${hz:-LERNPROGRAMM handy-update fehlt}"
soll="paket=$PKG $(code | sed 's/versionCode=/code=/')"
if echo "$hz" | grep -q "handy-update=an $soll"; then
  echo "BEFUND: Update-Plugin LernUpdate geladen, Paket und Versionscode ueber Android gelesen ($soll)"
else
  fehler "Update-Plugin LernUpdate nicht geladen oder falsche Angaben (soll: handy-update=an $soll)"
fi
echo "M2-Probe: fertig"
