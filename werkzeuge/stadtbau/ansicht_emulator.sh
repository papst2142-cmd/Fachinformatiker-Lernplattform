#!/bin/bash
# S 0.84.0 (Weisung P12-1008, Werkzeug in Godot auf Android): Emulator-Probe Werkzeug -> 3D-Ansicht in Godot -> Werkzeug.
# Startet die Werkzeug-APK (x86_64, mit eingebauter Ansicht) mit "--ei ansicht_runden n --ez ansicht_finger true"
# (GodotAnsichtStart.Probe, Weisung GU-45n):
# B1: n Runden mit der geltenden Fassung von Stadt 1 (aktiv.json): das Werkzeug oeffnet die Ansicht (Activity "Ansicht" im Prozess
#   ":ansicht"), sie endet 8 s nach dem Aufbau der Stadt wie die Zurueck-Taste (ende.txt), das Werkzeug kommt zurueck. In Runde 1 dazu
#   die Rechenprobe (Laufzeit, feste Rechnung, dieselbe Stadt noch zweimal gerechnet), nur Messung.
# B2: eine Runde ueber die Oberflaeche mit einer Aenderung per Finger: die Ansicht nennt, wohin getippt werden soll ("finger <n> <x> <y>"),
#   diese Datei tippt (adb shell input tap): Knopf "Baum", Boden, Knopf "Speichern", Zurueck-Taste.
# Gruen, wenn alle n Runden mit Rueckgabe 0 (ende.txt) zurueckkommen, der Werkzeug-Prozess derselbe bleibt, jede Runde einen
# eigenen Prozess ":ansicht" hatte (B2 zwei: Aenderung, dann frisches Lesen der Datei), die Stadt in jeder Runde stand, nach B2 genau
# ein Baum mehr im Werkzeug UND in der neu gelesenen Datei steht und
# weder ein Absturz noch ein Speicher-Abbruch im Protokoll steht; B1 muss die Nummer aus aktiv.json gezeigt haben. Bilder: ansicht_<r>.png, finger_<n>.png, zurueck_<r>.png.
# Danach im selben Emulator die Konfig-Probe des Werkzeugs (werkzeuge/android/konfig_probe.sh, Sammelliste 426/434/435; bis S 0.83.0
# in werkzeuge/android/emulator_proben.sh mit der Probe-APK, die seit S 0.84.0 kein Fenster mehr hat), Ergebnis konfig_probe.txt.
# Rot, wenn eine der beiden rot ist.
#   ansicht_emulator.sh <apk> <ausgabeordner> <runden>
set -uo pipefail
apk=$1; aus=$2; n=$3
pkg=io.github.papst2142cmd.stadtbau
mkdir -p "$aus"
adb install -r "$apk" > "$aus/install.txt" 2>&1; cat "$aus/install.txt"
# wie werkzeuge/godot/emulator.sh: Vollbild-Hinweis von Android nicht in jeder Runde
adb shell settings put secure immersive_mode_confirmations confirmed > /dev/null 2>&1 || true
adb logcat -G 16M > /dev/null 2>&1 || true
adb logcat -c
akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER $pkg | tail -n 1 | tr -d '\r')
echo "Start-Activity: $akt"
adb shell am start -n "$akt" --ei ansicht_runden "$n" --ez ansicht_finger true
ende=$((SECONDS + 1500)); bilder=0; zurueck=0; finger=0
while [ $SECONDS -lt $ende ]; do
  sleep 3
  adb logcat -d -s STADTBAU_ANSICHT:I godot:I > "$aus/ansicht.txt" 2>/dev/null
  steht=$(grep -c "STADTBAU_GODOT stadt_steht" "$aus/ansicht.txt" || true)
  if [ "${steht:-0}" -gt "$bilder" ]; then
    bilder=$steht; sleep 3; adb exec-out screencap -p > "$aus/ansicht_$bilder.png" || true
    adb shell ps -A -o PID,NAME | grep $pkg > "$aus/ps_$bilder.txt"
  fi
  adb shell cat /proc/meminfo 2>/dev/null | awk '/MemAvailable/ {print $2}' >> "$aus/speicher.txt"
  # B2: der naechste verlangte Tipp (nur einmal je Nummer)
  z=$(grep -oE "STADTBAU_GODOT finger [0-9]+ [0-9]+ [0-9]+ was=.*" "$aus/ansicht.txt" | tail -n 1)
  nr=$(echo "$z" | awk '{print $3}')
  if [ "${nr:-0}" -gt "$finger" ]; then
    finger=$nr
    case "$z" in
      *was=zurueck*) adb exec-out screencap -p > "$aus/finger_$nr.png" || true; adb shell input keyevent KEYCODE_BACK;;
      *) adb shell input tap $(echo "$z" | awk '{print $4, $5}'); sleep 1; adb exec-out screencap -p > "$aus/finger_$nr.png" || true;;
    esac
    echo "getippt: $z; vorn: $(adb shell dumpsys window 2>/dev/null | grep -m 1 mCurrentFocus | tr -d '\r')"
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
echo "== Prozess-Enden laut Android"; adb shell dumpsys activity exit-info $pkg 2>/dev/null | grep -E "timestamp|process=|reason=|pss=" | cut -c1-240 | head -40
echo "== freier Speicher (kB): kleinster $(sort -n "$aus/speicher.txt" | head -n 1), groesster $(sort -n "$aus/speicher.txt" | tail -n 1)"
echo "== Fenster-Wechsel ab dem ersten Tipp"; sed -n '/STADTBAU_GODOT finger 1 /,$p' "$aus/logcat.txt" | grep -E "Transition|ActivityTaskManager|InputDispatcher|Launcher|GestureStub|Recents" | cut -c1-900 | head -40
adb shell settings get secure navigation_mode | sed 's/^/Navigation (0 = drei Tasten, 2 = Gesten): /'
echo "== Android zu Activity und Prozessen (Auszug)"; grep -E "(ActivityManager|ActivityTaskManager|WindowManager).*(stadtbau|Ansicht)" "$aus/logcat.txt" | cut -c1-300 | tail -40
echo "== Fehler (Auszug)"; grep -E " (E|F) (AndroidRuntime|DEBUG|libc|mono|monodroid|godot|GODOT)|FATAL|UnsatisfiedLink|STADTBAU_GODOT_FEHLER" "$aus/logcat.txt" | head -40
python3 -I - "$aus/logcat.txt" "$n" "$(dirname "$0")/../../inhalte_csharp/spiel/stadtbau/aktiv.json" <<'PY'
import json, re, sys
t = open(sys.argv[1], encoding="utf-8", errors="replace").read(); n = int(sys.argv[2])
runden = re.findall(r"runde=(\d+) ms=(\d+) pid=(\d+) rueckgabe=(-?\d+)", t)
gut = [r for r in runden if r[3] == "0"]
pids = {r[2] for r in runden}
starts = re.findall(r"ansicht_start pid=(\d+)", t)
steht = len(re.findall(r"STADTBAU_GODOT stadt_steht", t))
enden = re.findall(r"STADTBAU_GODOT ende grund=(\S+)", t)
weg = re.findall(r"ansicht_weg ende=(ja|nein)", t)
absturz = re.findall(r"FATAL EXCEPTION|Fatal signal|STADTBAU_GODOT_FEHLER|probe_fehler", t)
speicher = re.findall(r"[^\n]*(?:lowmemorykiller|lmkd|am_kill|Killing)[^\n]*stadtbau[^\n]*", t)
speicher = [z for z in speicher if re.search(r"lowmemorykiller|lmkd|low memory|lmk", z, re.I)]
geltend = str(json.load(open(sys.argv[3], encoding="utf-8"))["stadt1"])
fassung = sorted(set(re.findall(r"runde=\d+ .*fassung=(\d+)", t)))
f = re.search(r"finger_ergebnis ms=(\d+) baeume_vorher=(\d+) baeume_werkzeug=(\d+) baeume_datei=(\d+)", t)
# B2 hat zwei Fenster: die Aenderung per Finger (endet mit "zurueck") und ein neues Fenster, das nur die gespeicherte Datei liest
# und ihre Baeume zaehlt (endet mit "zaehlen", baut keine Stadt); so belegt eine frische Lesung die Datei (seit S 0.84.0 ohne altes Fenster)
b2 = (f is not None and int(f[3]) == int(f[2]) + 1 and int(f[4]) == int(f[2]) + 1 and enden.count("zurueck") == 1
      and enden.count("zaehlen") == 1)
print(f"Runden: {len(runden)} von {n}, mit ende.txt: {len(gut)}, Werkzeug-Prozess: {sorted(pids)}, Ansicht-Prozesse: {starts}")
print(f"Stadt stand: {steht}x, Ende der Ansicht: {enden}, App sah ende.txt: {weg}, Abstuerze/Fehler: {len(absturz)}, Speicher-Abbrueche: {len(speicher)}")
for z in re.findall(r"STADTBAU_GODOT (?:stadt_\w+|bereit|rechner|feste_rechnung|finger_\w+)[^\n]*|Stadt rechnen: Inhalt[^\n]*|Stadt gerechnet:[^\n]*", t):
    print("  " + z[:260])
print(f"B1 geltende Fassung {geltend}, gezeigt {fassung}; B2 Finger: " + (f[0] if f else "kein Ergebnis"))
ok = (len(runden) == n and len(gut) == n and len(pids) == 1 and len(set(starts)) == n + 2 and steht == n + 1
      and enden.count("ende_nach") == n and len(enden) == n + 2 and weg.count("ja") == n + 2 and not absturz and not speicher and fassung == [geltend] and b2)
print("ERGEBNIS: " + ("gruen" if ok else "rot"))
sys.exit(0 if ok else 1)
PY
rc=$?
echo "== Konfig-Probe Werkzeug (Dichte und Groesse aendern, Fenster darf nicht neu entstehen, Skalierung passt sofort)"
adb logcat -c
bash "$(dirname "$0")/../android/konfig_probe.sh" "$aus/konfig_probe.txt" $pkg \
  || { echo "FEHLER: Konfig-Probe Werkzeug rot, Einzelheiten in $aus/konfig_probe.txt"; rc=1; }
adb logcat -d -s KONFIGPROBE:I godot:I STADTBAU_ANSICHT:I > "$aus/konfig_logcat.txt" 2>/dev/null || true
exit $rc
