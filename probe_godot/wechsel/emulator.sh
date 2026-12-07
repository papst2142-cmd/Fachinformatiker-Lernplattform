#!/usr/bin/env bash
# Wechselprobe Android (Weisung GP-03) im CI-Emulator: Menue (Hauptprozess) -> Spiel (Prozess ":spiel") -> Menue,
# n Runden automatisch. Belege: Log-Zeilen GPWECHSEL (Zeiten, pid, Prozessname, Uebergabe/Rueckgabe), ps-Auszug
# waehrend das Spiel laeuft, Bildschirmfotos von Menue und Spiel. Aufruf: emulator.sh <apk> <ausgabeordner> [runden]
set -uo pipefail
apk=$1; aus=$2; runden=${3:-3}
paket=io.github.papst2142cmd.godotprobe
mkdir -p "$aus"
adb wait-for-device
adb shell getprop ro.build.version.release > "$aus/android_version.txt"
adb install -r -g "$apk" > "$aus/install.txt" 2>&1 || { cat "$aus/install.txt"; exit 1; }
cat "$aus/install.txt"
adb logcat -c
adb shell am start -n "$paket/com.godot.game.Menue" --ei auto "$runden"
sleep 2
adb exec-out screencap -p > "$aus/1_menue.png" || true
ende=$(( $(date +%s) + 600 ))
foto=0
while [ "$(date +%s)" -lt "$ende" ]; do
  if [ "$foto" = 0 ] && adb shell ps -A | grep -q "$paket:spiel"; then
    adb shell ps -A -o PID,NAME | grep "$paket" > "$aus/ps_waehrend_spiel.txt" || true
    sleep 4
    adb exec-out screencap -p > "$aus/2_spiel.png" || true
    adb shell ps -A -o PID,NAME | grep "$paket" >> "$aus/ps_waehrend_spiel.txt" || true
    foto=1
  fi
  if adb logcat -d -s GPWECHSEL:I | grep -q "menue_fertig"; then
    break
  fi
  sleep 1
done
sleep 1
adb exec-out screencap -p > "$aus/3_menue_zurueck.png" || true
adb shell ps -A -o PID,NAME | grep "$paket" > "$aus/ps_danach.txt" || true
adb logcat -d -v epoch > "$aus/logcat_voll.txt"
grep -E "GPWECHSEL" "$aus/logcat_voll.txt" > "$aus/wechsel.txt" || true
grep -iE "godot|mono|dotnet|FATAL|AndroidRuntime" "$aus/logcat_voll.txt" | grep -viE "GPWECHSEL" | tail -150 > "$aus/godot_auszug.txt" || true
echo "== ps waehrend Spiel"; cat "$aus/ps_waehrend_spiel.txt" 2>/dev/null
echo "== ps danach"; cat "$aus/ps_danach.txt"
echo "== Wechsel"; cat "$aus/wechsel.txt"
python3 - "$aus/wechsel.txt" <<'P' | tee "$aus/auswertung.txt"
import json, re, sys
zeilen = open(sys.argv[1], encoding="utf-8", errors="replace").read().splitlines()
runden = [l for l in zeilen if "menue_zurueck" in l]
print(f"Runden zurueck im Menue: {len(runden)}")
for l in runden:
    m = re.search(r"klick_ms=(\d+) zurueck_ms=(\d+) ende_ms=(\S+) rueckgabe=(\{.*\})", l)
    if not m:
        print("ohne Rueckgabe:", l[-200:]); continue
    k, z, e = int(m[1]), int(m[2]), m[3]
    r = json.loads(m[4])
    hin_start = r["start_ms"] - k
    hin_bild = r["erstes_bild_ms"] - k
    zurueck = z - int(e) if e.isdigit() else None
    print(f"Spiel-pid {r['pid']} Prozess {r['prozess']} Renderer {r['renderer']}: Klick->Prozess {hin_start} ms, "
          f"Klick->erstes Stadtbild {hin_bild} ms, Spielende->Menue {zurueck} ms, Uebergabe gelesen {json.dumps(r['uebergabe_gelesen'])}")
fertig = any("menue_fertig" in l for l in zeilen)
print("ERGEBNIS:", "gruen" if fertig and runden and all("rueckgabe={" in l for l in runden) else "rot")
P
grep -q "ERGEBNIS: gruen" "$aus/auswertung.txt"
