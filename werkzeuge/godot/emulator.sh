#!/bin/bash
# Phase 1 (GP-31 B): Emulator-Probe der Lernplattform-APK mit Godot-Teil. Startet die App mit "--ei godot_runden n"
# (GodotSpielStart.Probe): n Runden App -> Godot (Prozess ":spiel", Grafikweg-Messung in der ersten Runde) -> App.
# Gruen, wenn alle n Runden mit Rueckgabe zurueckkommen, der App-Prozess derselbe bleibt und der Grafikweg gemessen ist.
# GP-56 Fund 1: dazu in jedem Spielprozess die Systemleisten aus (Zeilen "LEISTEN nach=... sichtbar=nein": Startbild, Stadt,
# nach dem Neustart der Messung, nach Benachrichtigungen = Rueckkehr in den Vordergrund); die letzte Runde ist die Gegenprobe
# (Leisten an) und muss "sichtbar=ja" melden. Bilder je Zustand: leisten_<zustand>.png.
#   emulator.sh <apk> <paketname> <ausgabeordner> <runden>
set -uo pipefail
apk=$1; pkg=$2; aus=$3; n=$4
mkdir -p "$aus"
# A 1.66.3 (GU-41): root vor dem Einrichten (adbd startet dabei neu), fuer den Speicherverlauf unten
wurzel=nein; adb root > /dev/null 2>&1 && sleep 3 && adb wait-for-device && [ "$(adb shell id -u | tr -d '\r')" = 0 ] && wurzel=ja
echo "== adb root: $wurzel"
adb install -r "$apk" > "$aus/install.txt" 2>&1; cat "$aus/install.txt"
# GP-56 Fund 1: der Emulator braucht eine Navigationsleiste (drei Knoepfe wie Nicos S24), sonst kann die Gegenprobe keine
# sichtbare Leiste zeigen (godot_spiel Lauf 48304574023: Gegenprobe "nein"). Emulator mit -prop qemu.hw.mainkeys=0 (godot_spiel.yml)
adb shell cmd overlay enable com.android.internal.systemui.navbar.threebutton > /dev/null 2>&1 || true
sleep 3
echo "== Navigationsleiste des Emulators: mainkeys=$(adb shell getprop qemu.hw.mainkeys | tr -d '\r') navigation_mode=$(adb shell settings get secure navigation_mode | tr -d '\r') Fenster=$(adb shell dumpsys window windows | grep -c 'NavigationBar' | tr -d '\r')"
# A 1.59.1 (P12-875): Android zeigt beim ersten Vollbild einer App den Hinweis "Viewing full screen" und dunkelt den Schirm
# dabei zur Haelfte ab (godot_spiel 53: Rand 9,4,18 = Startbild 18,9,36 halb, Hinweis oben im Bild). Am Geraet tippt man ihn
# einmal weg; der frisch eingerichtete Emulator zeigt ihn in jeder Runde. Er ist ein Fenster von Android, kein Bild des Spiels.
adb shell settings put secure immersive_mode_confirmations confirmed > /dev/null 2>&1 || true
echo "== Vollbild-Hinweis von Android: immersive_mode_confirmations=$(adb shell settings get secure immersive_mode_confirmations | tr -d '\r')"
adb logcat -c
akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER $pkg | tail -n 1 | tr -d '\r')
echo "Start-Activity: $akt"
adb shell am start -n "$akt" --ei godot_runden "$n"
# A 1.66.3 (Weisung GU-41/GU-41b, nur Messung): Speicherverlauf aller Prozesse der App alle 2 s (PSS/RSS aus smaps_rollup,
# dazu MemAvailable des Geraets), damit ein Abbruch beim ersten Start (Lenovo 21.12.) als Speichernot oder Absturz belegt
# werden kann. Lesen fremder /proc-Eintraege braucht root (adb root, Emulator-Abbild google_apis). Zeilen
# "t=<s> frei=<KB> <prozess> pid=<p> rss=<KB> pss=<KB>" in speicherverlauf.txt, Auswertung am Ende (SPEICHERSPITZE).
echo "== Geraet: $(adb shell grep MemTotal /proc/meminfo | tr -s ' ' | tr -d '\r')"
cat > "$aus/sv.sh" <<'SV'
f=$(grep MemAvailable /proc/meminfo | tr -s ' ' | cut -d ' ' -f2)
for d in /proc/[0-9]*; do
  c=$(tr '\000' ' ' < $d/cmdline 2>/dev/null); c=${c%% *}
  case "$c" in "$1"|"$1":*) echo "frei=$f $c pid=${d#/proc/} $(grep -E '^(Rss|Pss):' $d/smaps_rollup 2>/dev/null | tr -s ' ' | cut -d ' ' -f2 | tr '\n' ' ')";; esac
done
SV
verlauf_pid=""
if [ "$wurzel" = ja ] && adb push "$aus/sv.sh" /data/local/tmp/sv.sh > /dev/null 2>&1; then
  (
    : > "$aus/speicherverlauf.txt"; s0=$SECONDS
    while [ $((SECONDS - s0)) -lt 1000 ]; do
      adb shell sh /data/local/tmp/sv.sh "$pkg" 2>/dev/null | tr -d '\r' \
        | awk -v t=$((SECONDS - s0)) 'NF>=5 {print "t=" t " " $1 " " $2 " " $3 " rss=" $4 " pss=" $5}' >> "$aus/speicherverlauf.txt"
      sleep 2
    done
  ) &
  verlauf_pid=$!
else
  echo "SPEICHERVERLAUF: kein adb root, keine Messung"
fi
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
# A 1.58.4 (P12-863 Punkt 2): Bildfolge des Ladens in Runde 2 (ohne Grafikweg-Messung). Sobald Runde 1 zurueck ist, jede
# Sekunde ein Bild mit der Uhr des Geraets (UTC, wie die Zeilen "LADEFOLGE ... uhr=" des Godot-Teils), bis 4 Bilder nach dem
# Menue; werkzeuge/godot/ladefolge.py prueft danach: vor dem Menue nur das Startbild, keine Eingabe frei.
geraeteuhr() { local t; t=$(adb shell 'echo $EPOCHREALTIME' 2>/dev/null | tr -d '\r'); [ -n "$t" ] && date -u -d "@$t" +%H:%M:%S.%3N || date -u +%H:%M:%S.%3N; }
(
  f="$aus/ladefolge"; mkdir -p "$f"; : > "$f/zeiten.txt"; s=$SECONDS
  # A 1.59.1: Ende der Runde 1 ist die Zeile "runde=1 ms=..." ("speicher_frei runde=1" steht schon an ihrem Anfang)
  until adb logcat -d -s LPSPIEL:I 2>/dev/null | grep -q " runde=1 ms="; do sleep 0.5; [ $((SECONDS - s)) -gt 900 ] && exit 0; done
  vorher=$(adb logcat -d -s godot:I 2>/dev/null | grep -c "LADEFOLGE menue_gezeichnet" || true); nach=0
  # A 1.59.1 (P12-875): dichter (Rohbild ohne PNG-Umwandlung am Geraet, Protokoll nur jedes 4. Bild abfragen, keine Pause),
  # bis 8 Bilder nach dem Menue; die Rohbilder werden danach zu PNG
  for i in $(seq -w 1 200); do
    a=$(geraeteuhr); adb exec-out screencap > "$f/ladefolge_$i.roh" 2>/dev/null || break; e=$(geraeteuhr)
    echo "ladefolge_$i.png $a $e" >> "$f/zeiten.txt"
    if [ $((10#$i % 4)) = 0 ] || [ $nach -gt 0 ]; then
      jetzt=$(adb logcat -d -s godot:I 2>/dev/null | grep -c "LADEFOLGE menue_gezeichnet" || true)
      [ "${jetzt:-0}" -gt "${vorher:-0}" ] && nach=$((nach + 1)); [ $nach -ge 8 ] && break
    fi
  done
  python3 -I werkzeuge/godot/ladefolge.py --roh "$f" || true
) &
folge_pid=$!
sleep 10; speicher vorher
ende=$((SECONDS + 900)); bild=0; starts=0; schatten=0
while [ $SECONDS -lt $ende ]; do
  sleep 5
  adb logcat -d -s LPSPIEL:I godot:I > "$aus/lpspiel.txt" 2>/dev/null
  if [ $bild = 0 ] && grep -q "GRAFIKWEG" "$aus/lpspiel.txt"; then
    sleep 20; adb exec-out screencap -p > "$aus/spiel.png" || true
    echo "== ps waehrend Spiel"; adb shell ps -A -o PID,NAME | grep $pkg | tee "$aus/ps.txt"; bild=1
    speicher waehrend_godot
  fi
  # GP-56: Bild je Spielprozess kurz nach dem Start (Startbild) und, in Runde 2, Benachrichtigungen auf und zu (Fokus weg und
  # zurueck wie nach dem Hintergrund), dann Bild
  neu=$(grep -c "spiel_start pid=" "$aus/lpspiel.txt" || true)
  if [ "${neu:-0}" -gt "$starts" ]; then
    starts=$neu; adb exec-out screencap -p > "$aus/leisten_start_$starts.png" || true
  fi
  if [ $schatten = 0 ] && grep -q "runde=1 " "$aus/lpspiel.txt" && [ "$(sed -n '/runde=1 /,$p' "$aus/lpspiel.txt" | grep -c "spiel_start pid=")" -gt 0 ]; then
    sleep 3; adb shell cmd statusbar expand-notifications; sleep 2; adb shell cmd statusbar collapse; sleep 1
    adb exec-out screencap -p > "$aus/leisten_nach_benachrichtigung.png" || true; schatten=1
  fi
  grep -q "probe_fertig" "$aus/lpspiel.txt" && break
  adb shell pidof $pkg > /dev/null || { echo "App-Prozess beendet"; break; }
done
sleep 2
wait $folge_pid 2>/dev/null || true
speicher danach
adb exec-out screencap -p > "$aus/ende.png" || true
adb logcat -d > "$aus/logcat.txt" 2>/dev/null
adb shell run-as $pkg sh -c 'cat files/.local/share/Fachinformatiker-Lernplattform/godot/grafikweg.json' > "$aus/grafikweg.json" 2>/dev/null || true
echo "== ps danach"; adb shell ps -A -o PID,NAME | grep $pkg
echo "== Speicher der Haupt-App (GP-50 Fund 5)"; cat "$aus/speicher.txt" 2>/dev/null
echo "== LPSPIEL/GRAFIKWEG"; grep -E "LPSPIEL|GRAFIKWEG|AUSTAUSCH|Stadt gerechnet|STADT_FEHLER" "$aus/logcat.txt" | cut -c1-500
echo "== Systemleisten (GP-56 Fund 1)"; grep -E "LEISTEN nach=" "$aus/logcat.txt" | cut -c1-300
[ -n "$verlauf_pid" ] && kill $verlauf_pid 2>/dev/null
# A 1.66.3 (GU-41): Gruende der Prozess-Enden von Android (ApplicationExitInfo) und Spitzen des Speicherverlaufs
echo "== Prozess-Enden der App (dumpsys activity exit-info, Auszug)"; timeout 60 adb shell dumpsys activity exit-info $pkg 2>/dev/null | tr -d '\r' | grep -E "process=|reason=|timestamp=|pss=|description=" | head -60
echo "== Speicherverlauf (alle 2 s): $(wc -l < "$aus/speicherverlauf.txt" 2>/dev/null || echo 0) Zeilen"
awk '{split($3,n,"="); split($5,r,"="); split($6,p,"="); split($2,f,"="); k=$3; if(p[2]+0>m[k]){m[k]=p[2]+0; t[k]=$1; fr[k]=f[2]; rs[k]=r[2]} if(min==""||f[2]+0<min){min=f[2]+0; tm=$1}}
  END{for(k in m) printf "SPEICHERSPITZE %s pss=%d MB rss=%d MB bei %s (frei %d MB)\n", k, m[k]/1024, rs[k]/1024, t[k], fr[k]/1024; if(min!="") printf "SPEICHER_FREI_MIN %d MB bei %s\n", min/1024, tm}' "$aus/speicherverlauf.txt" 2>/dev/null
echo "== Android zu den Prozessen der App (Auszug)"; grep -E "(ActivityManager|ActivityTaskManager|Freezer|CachedAppOptimizer|lowmemorykiller).*($pkg|Spiel)" "$aus/logcat.txt" | cut -c1-300 | tail -40
# Lauf 48163463339: erster Start endete mit "!_start_success" ohne weitere Zeilen; darum alle Zeilen des ersten Spielprozesses
erst=$(grep -m1 -oE "spiel_start pid=[0-9]+" "$aus/logcat.txt" | grep -oE "[0-9]+$" || true)
if [ -n "$erst" ]; then echo "== erster Spielprozess $erst (alle Zeilen, hoechstens 150)"; grep -E "^[0-9-]+ [0-9:.]+ +$erst " "$aus/logcat.txt" | cut -c1-300 | head -150; fi
echo "== Fehler (Auszug)"; grep -E " (E|F) (AndroidRuntime|DEBUG|libc|mono|monodroid|godot|GODOT)|FATAL|UnsatisfiedLink|Assertion" "$aus/logcat.txt" | head -40
echo "== Ladefolge (A 1.58.4, P12-863 Punkt 2): Runde 2, Bilder ladefolge/ladefolge_*.png"
# nur die Zeilen der Runde 2: ab dem Ende der Runde 1 (" runde=1 ms=") bis zum Ende der Runde 2 (" runde=2 ms=")
sed -n '/ runde=1 ms=/,/ runde=2 ms=/p' "$aus/logcat.txt" > "$aus/ladefolge/protokoll.txt"
python3 -I werkzeuge/godot/ladefolge.py "$aus/ladefolge" "$aus/ladefolge/protokoll.txt" | tee "$aus/ladefolge/urteil.txt"
ladefolge_ok=$(grep -c "^ERGEBNIS: gruen" "$aus/ladefolge/urteil.txt" || true)
# A 1.59.1 (P12-874): verkleinerte Bilder der Ladefolge ins Protokoll (Beleg ohne Artefakt)
python3 -I werkzeuge/godot/ladefolge.py --vorschau "$aus/ladefolge" || true
echo "== Ladefolge: Zeilen LADEBILD/LADEFOLGE der Runde 2 (P12-875)"; grep -E "LADEBILD|LADEFOLGE" "$aus/ladefolge/protokoll.txt" | head -400 || true
python3 -I - "$aus/logcat.txt" "$n" "${ladefolge_ok:-0}" <<'PY'
import re, sys
t = open(sys.argv[1], encoding="utf-8", errors="replace").read(); n = int(sys.argv[2])
ladefolge_ok = sys.argv[3] == "1"
runden = re.findall(r"runde=(\d+) ms=(\d+) pid=(\d+) rueckgabe=(\S)", t)
mit = [r for r in runden if r[3] != "-"]
pids = {r[2] for r in runden}
weg = re.findall(r"grafikweg Godot-Teil: Grafikweg (.*)", t)
print(f"Runden: {len(runden)} von {n}, mit Rueckgabe: {len(mit)}, App-Prozess: {sorted(pids)}, Grafikweg: {weg[-1] if weg else '-'}")
# GP-51 Punkt 4: der eingebaute Godot-Teil ist der Release-Export
bau = re.findall(r"BAU (release|debug) ", t)
print(f"Bau des Godot-Teils: {sorted(set(bau)) or '-'}")
# GP-56 Fund 1: je Spielprozess Zeilen "LEISTEN nach=<anlass> sichtbar=ja|nein [gegenprobe=ja] pid=<p>"
leisten = re.findall(r"LEISTEN nach=(\S+) sichtbar=(ja|nein)( gegenprobe=ja)? pid=(\d+)", t)
spiel = [z for z in leisten if not z[2]]
gegen = [z for z in leisten if z[2]]
falsch = [z for z in spiel if z[1] == "ja"]
anlaesse = {z[0] for z in spiel}
leisten_ok = (bool(spiel) and not falsch and {"start", "fokus"} <= anlaesse and len({z[3] for z in spiel}) >= 2
              and (n < 2 or (bool(gegen) and all(z[1] == "ja" for z in gegen))))
print(f"Systemleisten: {len(spiel)} Pruefungen in {len({z[3] for z in spiel})} Spielprozessen, sichtbar {len(falsch)} "
      f"({', '.join(sorted({z[0] for z in falsch})) or '-'}), Anlaesse {sorted(anlaesse)}; Gegenprobe: {len(gegen)} Zeilen, "
      f"sichtbar {sum(z[1] == 'ja' for z in gegen)} -> {'ok' if leisten_ok else 'ROT'}")
ok = (len(mit) == n and len(pids) == 1 and bool(weg) and "gemessen am" in weg[-1] and bool(bau) and set(bau) == {"release"}
      and leisten_ok and ladefolge_ok)
print(f"Ladefolge (vor dem Menue nur Startbild, keine Eingabe): {'ok' if ladefolge_ok else 'ROT'}")
print("ERGEBNIS: " + ("gruen" if ok else "rot"))
sys.exit(0 if ok else 1)
PY
