#!/bin/bash
# Phase 1 (GP-31 B): Emulator-Probe der Lernplattform-APK mit Godot-Teil. Startet die App mit "--ei godot_runden n"
# (GodotSpielStart.Probe): n Runden App -> Godot (Prozess ":spiel", Grafikweg-Messung in der ersten Runde) -> App.
# Gruen, wenn alle n Runden mit Rueckgabe zurueckkommen, der App-Prozess derselbe bleibt und der Grafikweg gemessen ist.
#   emulator.sh <apk> <paketname> <ausgabeordner> <runden>
set -uo pipefail
apk=$1; pkg=$2; aus=$3; n=$4
mkdir -p "$aus"
adb install -r "$apk" > "$aus/install.txt" 2>&1; cat "$aus/install.txt"
adb logcat -c
akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER $pkg | tail -n 1 | tr -d '\r')
echo "Start-Activity: $akt"
adb shell am start -n "$akt" --ei godot_runden "$n"
# GP-50 Fund 5: Speicher (PSS/RSS) und CPU der Haupt-App vorher (App allein), waehrend Godot vorn ist, danach
speicher() {
  local p; p=$(adb shell pidof $pkg | tr -d '\r' | awk '{print $1}')
  [ -n "$p" ] || { echo "SPEICHER $1: kein App-Prozess"; return; }
  timeout 60 adb shell dumpsys meminfo "$p" > "$aus/meminfo_$1.txt" 2>&1
  local pss rss cpu
  pss=$(grep -m1 -E "^ +TOTAL PSS:" "$aus/meminfo_$1.txt" | awk '{print $3}')
  rss=$(grep -m1 -E "TOTAL RSS:" "$aus/meminfo_$1.txt" | sed -E 's/.*TOTAL RSS: *([0-9]+).*/\1/')
  [ -n "$pss" ] || pss=$(grep -m1 -E "^ +TOTAL " "$aus/meminfo_$1.txt" | awk '{print $2}')
  cpu=$(timeout 30 adb shell top -b -n 2 -d 5 -p "$p" | grep -E "^ *$p " | tail -n 1 | awk '{print $9}')
  echo "SPEICHER $1: pid=$p pss=${pss:-?} KB rss=${rss:-?} KB cpu=${cpu:-?} %" | tee -a "$aus/speicher.txt"
}
sleep 10; speicher vorher
ende=$((SECONDS + 900)); bild=0
while [ $SECONDS -lt $ende ]; do
  sleep 5
  adb logcat -d -s LPSPIEL:I godot:I > "$aus/lpspiel.txt" 2>/dev/null
  if [ $bild = 0 ] && grep -q "GRAFIKWEG" "$aus/lpspiel.txt"; then
    sleep 20; adb exec-out screencap -p > "$aus/spiel.png" || true
    echo "== ps waehrend Spiel"; adb shell ps -A -o PID,NAME | grep $pkg | tee "$aus/ps.txt"; bild=1
    speicher waehrend_godot
  fi
  grep -q "probe_fertig" "$aus/lpspiel.txt" && break
  adb shell pidof $pkg > /dev/null || { echo "App-Prozess beendet"; break; }
done
sleep 2
speicher danach
adb exec-out screencap -p > "$aus/ende.png" || true
adb logcat -d > "$aus/logcat.txt" 2>/dev/null
adb shell run-as $pkg sh -c 'cat files/.local/share/Fachinformatiker-Lernplattform/godot/grafikweg.json' > "$aus/grafikweg.json" 2>/dev/null || true
echo "== ps danach"; adb shell ps -A -o PID,NAME | grep $pkg
echo "== Speicher der Haupt-App (GP-50 Fund 5)"; cat "$aus/speicher.txt" 2>/dev/null
echo "== LPSPIEL/GRAFIKWEG"; grep -E "LPSPIEL|GRAFIKWEG|AUSTAUSCH|Stadt gerechnet|STADT_FEHLER" "$aus/logcat.txt" | cut -c1-500
echo "== Android zu den Prozessen der App (Auszug)"; grep -E "(ActivityManager|ActivityTaskManager|Freezer|CachedAppOptimizer|lowmemorykiller).*($pkg|Spiel)" "$aus/logcat.txt" | cut -c1-300 | tail -40
# Lauf 48163463339: erster Start endete mit "!_start_success" ohne weitere Zeilen; darum alle Zeilen des ersten Spielprozesses
erst=$(grep -m1 -oE "spiel_start pid=[0-9]+" "$aus/logcat.txt" | grep -oE "[0-9]+$" || true)
if [ -n "$erst" ]; then echo "== erster Spielprozess $erst (alle Zeilen, hoechstens 150)"; grep -E "^[0-9-]+ [0-9:.]+ +$erst " "$aus/logcat.txt" | cut -c1-300 | head -150; fi
echo "== Fehler (Auszug)"; grep -E " (E|F) (AndroidRuntime|DEBUG|libc|mono|monodroid|godot|GODOT)|FATAL|UnsatisfiedLink|Assertion" "$aus/logcat.txt" | head -40
python3 -I - "$aus/logcat.txt" "$n" <<'PY'
import re, sys
t = open(sys.argv[1], encoding="utf-8", errors="replace").read(); n = int(sys.argv[2])
runden = re.findall(r"runde=(\d+) ms=(\d+) pid=(\d+) rueckgabe=(\S)", t)
mit = [r for r in runden if r[3] != "-"]
pids = {r[2] for r in runden}
weg = re.findall(r"grafikweg Godot-Teil: Grafikweg (.*)", t)
print(f"Runden: {len(runden)} von {n}, mit Rueckgabe: {len(mit)}, App-Prozess: {sorted(pids)}, Grafikweg: {weg[-1] if weg else '-'}")
# GP-51 Punkt 4: der eingebaute Godot-Teil ist der Release-Export
bau = re.findall(r"BAU (release|debug) ", t)
print(f"Bau des Godot-Teils: {sorted(set(bau)) or '-'}")
ok = len(mit) == n and len(pids) == 1 and bool(weg) and "gemessen am" in weg[-1] and bool(bau) and set(bau) == {"release"}
print("ERGEBNIS: " + ("gruen" if ok else "rot"))
sys.exit(0 if ok else 1)
PY
