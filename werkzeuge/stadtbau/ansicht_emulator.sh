#!/bin/bash
# S 0.84.0 (Weisung P12-1008, Werkzeug in Godot auf Android): Emulator-Probe Werkzeug -> 3D-Ansicht in Godot -> Werkzeug.
# Startet die Werkzeug-APK (x86_64, mit eingebauter Ansicht) mit "--ei ansicht_runden n" (GodotAnsichtStart.Probe): n Runden,
# je Runde oeffnet das Werkzeug die Ansicht (Activity "Ansicht" im Prozess ":ansicht", Stadt 1 Fassung 0), die Ansicht endet 8 s
# nach dem Aufbau der Stadt wie die Zurueck-Taste (ende.txt), das Werkzeug kommt zurueck.
# Gruen, wenn alle n Runden mit Rueckgabe 0 (ende.txt) zurueckkommen, der Werkzeug-Prozess derselbe bleibt, jede Runde einen
# eigenen Prozess ":ansicht" hatte, die Stadt in jeder Runde stand und kein Absturz im Protokoll steht. Bilder: ansicht_<r>.png
# (waehrend die Ansicht vorn ist), zurueck_<r>.png (nach der Rueckkehr).
#   ansicht_emulator.sh <apk> <ausgabeordner> <runden>
set -uo pipefail
apk=$1; aus=$2; n=$3
pkg=io.github.papst2142cmd.stadtbau
mkdir -p "$aus"
adb install -r "$apk" > "$aus/install.txt" 2>&1; cat "$aus/install.txt"
# wie werkzeuge/godot/emulator.sh: Vollbild-Hinweis von Android nicht in jeder Runde
adb shell settings put secure immersive_mode_confirmations confirmed > /dev/null 2>&1 || true
adb logcat -c
akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER $pkg | tail -n 1 | tr -d '\r')
echo "Start-Activity: $akt"
adb shell am start -n "$akt" --ei ansicht_runden "$n"
ende=$((SECONDS + 900)); bilder=0; zurueck=0
while [ $SECONDS -lt $ende ]; do
  sleep 3
  adb logcat -d -s STADTBAU_ANSICHT:I godot:I > "$aus/ansicht.txt" 2>/dev/null
  steht=$(grep -c "STADTBAU_GODOT stadt_steht" "$aus/ansicht.txt" || true)
  if [ "${steht:-0}" -gt "$bilder" ]; then
    bilder=$steht; sleep 3; adb exec-out screencap -p > "$aus/ansicht_$bilder.png" || true
    adb shell ps -A -o PID,NAME | grep $pkg > "$aus/ps_$bilder.txt"
  fi
  r=$(grep -c " runde=[0-9]* ms=" "$aus/ansicht.txt" || true)
  if [ "${r:-0}" -gt "$zurueck" ]; then
    zurueck=$r; sleep 1; adb exec-out screencap -p > "$aus/zurueck_$zurueck.png" || true
  fi
  grep -q "probe_fertig" "$aus/ansicht.txt" && break
  grep -q "probe_ohne_godot" "$aus/ansicht.txt" && break
  adb shell pidof $pkg > /dev/null || { echo "Werkzeug-Prozess beendet"; break; }
done
sleep 2
adb logcat -d > "$aus/logcat.txt" 2>/dev/null
echo "== ps je Runde"; cat "$aus"/ps_*.txt 2>/dev/null
echo "== STADTBAU_ANSICHT / STADTBAU_GODOT"; grep -E "STADTBAU_ANSICHT|STADTBAU_GODOT" "$aus/logcat.txt" | cut -c1-400
# Lauf 1660: Artefakte sind ausserhalb von GitHub nicht ladbar; darum die Zeilen der Ansicht-Prozesse ins Protokoll
for p in $(grep -oE "ansicht_start pid=[0-9]+" "$aus/logcat.txt" | grep -oE "[0-9]+$" | sort -u); do
  echo "== Ansicht-Prozess $p (Zeilen ohne SwiftShader, hoechstens 120)"
  grep -E "^[0-9-]+ [0-9:.]+ +$p " "$aus/logcat.txt" | grep -v "SwiftShader\|VkPhysicalDevice" | cut -c1-300 | head -120
done
echo "== Android zu Activity und Prozessen (Auszug)"; grep -E "(ActivityManager|ActivityTaskManager|WindowManager).*(stadtbau|Ansicht)" "$aus/logcat.txt" | cut -c1-300 | tail -40
echo "== Fehler (Auszug)"; grep -E " (E|F) (AndroidRuntime|DEBUG|libc|mono|monodroid|godot|GODOT)|FATAL|UnsatisfiedLink|STADTBAU_GODOT_FEHLER" "$aus/logcat.txt" | head -40
python3 -I - "$aus/logcat.txt" "$n" <<'PY'
import re, sys
t = open(sys.argv[1], encoding="utf-8", errors="replace").read(); n = int(sys.argv[2])
runden = re.findall(r"runde=(\d+) ms=(\d+) pid=(\d+) rueckgabe=(-?\d+)", t)
gut = [r for r in runden if r[3] == "0"]
pids = {r[2] for r in runden}
starts = re.findall(r"ansicht_start pid=(\d+)", t)
steht = len(re.findall(r"STADTBAU_GODOT stadt_steht", t))
enden = re.findall(r"STADTBAU_GODOT ende grund=(\S+)", t)
weg = re.findall(r"ansicht_weg ende=(ja|nein)", t)
absturz = re.findall(r"FATAL EXCEPTION|Fatal signal|STADTBAU_GODOT_FEHLER", t)
print(f"Runden: {len(runden)} von {n}, mit ende.txt: {len(gut)}, Werkzeug-Prozess: {sorted(pids)}, Ansicht-Prozesse: {starts}")
print(f"Stadt stand: {steht}x, Ende der Ansicht: {enden}, App sah ende.txt: {weg}, Abstuerze/Fehler: {len(absturz)}")
ok = (len(runden) == n and len(gut) == n and len(pids) == 1 and len(set(starts)) == n and steht >= n
      and enden.count("ende_nach") == n and weg.count("ja") == n and not absturz)
print("ERGEBNIS: " + ("gruen" if ok else "rot"))
sys.exit(0 if ok else 1)
PY
