#!/bin/bash
# Huellen-Beweis (GP-04) im Emulator: echte Lernplattform-App starten, der Knopf startet Godot im Prozess ":spiel"
# (n Runden von selbst), danach zurueck in die Lernplattform. Gruen, wenn alle Runden zurueckkommen, der Lernplattform-
# Prozess dabei derselbe bleibt und jede Runde ein Stadtbild in Godot zeigt.
#   emulator.sh <apk> <ausgabeordner> <runden> <name>
set -uo pipefail
apk=$1; aus=$2; n=$3; name=$4
pkg=io.github.papst2142cmd.godothuelle
mkdir -p "$aus"
adb install -r "$apk" > "$aus/${name}_install.txt" 2>&1; cat "$aus/${name}_install.txt"
adb logcat -c
akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER $pkg | tail -n 1 | tr -d '\r')
echo "Start-Activity: $akt"
adb shell am start -n "$akt" --ei godotprobe_auto "$n"
ende=$((SECONDS + 600)); ps_gesehen=0
while [ $SECONDS -lt $ende ]; do
  sleep 5
  adb logcat -d -s GPWECHSEL:I godot:I > "$aus/${name}_wechsel.txt" 2>/dev/null
  if [ $ps_gesehen = 0 ] && grep -q "spiel_erstes_bild" "$aus/${name}_wechsel.txt"; then
    echo "== ps waehrend Spiel"; adb shell ps -A -o PID,NAME | grep $pkg | tee "$aus/${name}_ps.txt"; ps_gesehen=1
    adb exec-out screencap -p > "$aus/${name}_spiel.png" || true
  fi
  grep -q "menue_fertig" "$aus/${name}_wechsel.txt" && break
  # Absturz der App ohne Rueckkehr: frueh aufhoeren
  adb shell pidof $pkg > /dev/null || { echo "Lernplattform-Prozess beendet"; break; }
done
sleep 2
adb exec-out screencap -p > "$aus/${name}_ende.png" || true
adb logcat -d > "$aus/${name}_logcat.txt" 2>/dev/null
echo "== ps danach"; adb shell ps -A -o PID,NAME | grep $pkg
echo "== Wechsel"; grep -E "GPWECHSEL" "$aus/${name}_logcat.txt" | cut -c1-400
echo "== Fehler (Auszug)"; grep -E " (E|F) (AndroidRuntime|DEBUG|libc|mono|monodroid|godot|GODOT)|FATAL|UnsatisfiedLink|Assertion" "$aus/${name}_logcat.txt" | head -40
python3 -I - "$aus/${name}_logcat.txt" "$n" <<'PY'
import re, sys
t = open(sys.argv[1], encoding="utf-8", errors="replace").read(); n = int(sys.argv[2])
zurueck = re.findall(r"menue_zurueck runde=(\d+).*?lernplattform_pid=(\d+)", t)
bilder = t.count("spiel_erstes_bild")
pids = {p for _, p in zurueck}
klick = set(re.findall(r"menue_klick ms=\d+ lernplattform_pid=(\d+)", t))
spiel = set(re.findall(r"spiel_bereit pid=(\d+) prozess=\S+:spiel", t))
print(f"Runden zurueck: {len(zurueck)} von {n}, Stadtbilder in Godot: {bilder}, Lernplattform-Prozess: {sorted(pids | klick)}, Spiel-Prozesse: {sorted(spiel)}")
ok = len(zurueck) == n and bilder >= n and len(pids | klick) == 1 and len(spiel) >= 1
print("ERGEBNIS: " + ("gruen" if ok else "rot"))
sys.exit(0 if ok else 1)
PY
