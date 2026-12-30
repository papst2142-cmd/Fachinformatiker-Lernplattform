#!/bin/bash
# A 1.68.4 (Weisung EE-W56a, Nico 30.12.2026 21:20: Arkade-Spiele nur AM HANDY gestartet, S24 Ultra): Ursache "Symbol flackert kurz,
# zurueck zur Liste" auf Android belegen, nur Diagnose (kein Tor). Gegen eine INSTALLIERTE APK im Emulator, je Geraet
#   s24    (1080 x 2340, 450 dpi, Handy hoch)   lenovo (800 x 1280, 213 dpi, Tablet quer)
# A) wie ein Mensch: App ueber das Startsymbol starten, "Arkade" antippen, "Spielen" (Neustart) antippen, 10 s warten, Bilder;
# B) dasselbe ueber den Proben-Schalter --arkade-start (gleicher Weg wie der Knopf, SpielStarten_) fuer jedes Spiel der Liste;
# je Schritt die Godot-Zeilen (LERNPROBE arkade ..., ARKADE ...), Fehlerzeilen des Prozesses, Absturzpuffer, Dateien unter
# files/arkade_pakete (Groesse, SHA-256 gegen arkade.json) und das Ende von godot.log (adb root, Emulator-Abbild google_apis).
# Bilder verkleinert als "BILD <name> <base64>" ins Protokoll (Artefakte sind im Container nicht ladbar); Video als Datei in <aus>.
# Mit <behalten> = "update" wird die App nicht vorher entfernt (Update-Weg wie bei Nico: vA1.68.2 -> vA1.68.3).
#   arkade_android_ursache.sh <apk> <paket> <aus> <name> [update]
set -uo pipefail
apk=$1; pkg=$2; aus=$3; name=$4; behalten=${5:-}
mkdir -p "$aus"
echo "===== $name: $apk ($(stat -c %s "$apk") Byte)"
echo "ABI des Emulators: $(adb shell getprop ro.product.cpu.abilist | tr -d '\r')"
[ "$behalten" = update ] || adb uninstall "$pkg" > /dev/null 2>&1 || true
adb install -r "$apk" > "$aus/install_$name.txt" 2>&1; cat "$aus/install_$name.txt"
grep -q "^Success" "$aus/install_$name.txt" || { echo "ERGEBNIS $name: APK nicht installierbar"; exit 0; }
akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$pkg" | tail -n 1 | tr -d '\r')
echo "Start-Activity: $akt"
adb root > /dev/null 2>&1; sleep 3; adb wait-for-device
adb shell settings put secure immersive_mode_confirmations confirmed > /dev/null 2>&1 || true
adb shell settings put system accelerometer_rotation 0 > /dev/null 2>&1 || true
adb logcat -G 16M > /dev/null 2>&1 || true

bild() {   # bild <datei>: Bildschirmfoto und verkleinert ins Protokoll
  adb exec-out screencap -p > "$1" 2>/dev/null
  python3 -I - "$1" <<'PY'
import base64, io, sys
from PIL import Image
b = Image.open(sys.argv[1]).convert("RGB"); w, h = b.size
k = b.resize((max(1, w // 4), max(1, h // 4))); f = io.BytesIO(); k.save(f, "PNG", optimize=True)
print("BILD", sys.argv[1].rsplit("/", 1)[-1], f"{w}x{h}", base64.b64encode(f.getvalue()).decode())
PY
}
# knoepfe <datei>: Mitten der Knoepfe in Akzentfarbe (wie die Windows-Probe: R>120, G<90, B>150), Zeilen "x y breite hoehe"
knoepfe() {
  python3 -I - "$1" <<'PY'
import sys
from PIL import Image
b = Image.open(sys.argv[1]).convert("RGB"); w, h = b.size; p = b.load()
treffer = set((x, y) for y in range(0, h, 3) for x in range(0, w, 3) if p[x, y][0] > 120 and p[x, y][1] < 90 and p[x, y][2] > 150)
gesehen = set(); teile = []
for s in sorted(treffer, key=lambda t: (t[1], t[0])):
    if s in gesehen: continue
    stapel = [s]; gesehen.add(s); pkt = []
    while stapel:
        x, y = stapel.pop(); pkt.append((x, y))
        for n in ((x + 3, y), (x - 3, y), (x, y + 3), (x, y - 3)):
            if n in treffer and n not in gesehen: gesehen.add(n); stapel.append(n)
    if len(pkt) >= 40:
        xs = [q[0] for q in pkt]; ys = [q[1] for q in pkt]
        teile.append(((min(xs) + max(xs)) // 2, (min(ys) + max(ys)) // 2, max(xs) - min(xs), max(ys) - min(ys)))
for t in sorted(teile, key=lambda t: (t[1] // 40, t[0])): print(*t)
PY
}
strom_start() { adb logcat -c; adb logcat -b all -c > /dev/null 2>&1; adb logcat -v time > "$aus/logcat_$1.txt" 2>/dev/null & strom_pid=$!; }
strom_ende() {   # strom_ende <schritt>: Zeilen ins Protokoll
  kill "$strom_pid" 2>/dev/null; wait "$strom_pid" 2>/dev/null
  local f="$aus/logcat_$1.txt" pid
  pid=$(adb shell pidof "$pkg" 2>/dev/null | tr -d '\r')
  echo "--- $1: Prozess jetzt: ${pid:-keiner}"
  tr -d '\r' < "$f" | grep -E "LERNPROBE (arkade|seite|bereit|FEHLER)|ARKADE |Arkade " | sed "s/^/$1 godot: /" | head -n 80
  tr -d '\r' < "$f" | grep -E " [EF]/(godot|Godot|DOTNET|mono|monodroid|AndroidRuntime|libc|DEBUG)|FATAL|SIGSEGV|SIGABRT|Exception|ERROR:|USER ERROR|SCRIPT ERROR" \
    | grep -v "LERNPROBE" | sed "s/^/$1 fehler: /" | head -n 60
  tr -d '\r' < "$f" | grep -E "ActivityManager.*($pkg|Process .* died|has died)|ActivityTaskManager.*($pkg)" | sed "s/^/$1 system: /" | head -n 20
  adb logcat -b crash -d 2>/dev/null | tr -d '\r' | sed "s/^/$1 absturz: /" | head -n 40
}
dateien() {   # dateien <schritt>: Paket-Kopien im Datenordner und Ende von godot.log
  local d="/data/data/$pkg/files"
  adb shell "ls -la $d $d/arkade_pakete $d/arkade_pakete/* 2>&1; for f in $d/arkade_pakete/*/spiel.pck; do sha256sum \$f; done; grep -h sha256 $d/arkade_pakete/*/arkade.json" 2>/dev/null \
    | tr -d '\r' | sed "s/^/$1 datei: /" | head -n 60
  adb shell "tail -n 60 $d/logs/godot.log; ls -la $d/logs" 2>/dev/null | tr -d '\r' | grep -E "LERNPROBE arkade|ARKADE|ERROR|Exception|rw-" | sed "s/^/$1 godotlog: /" | head -n 50
}

for g in s24 lenovo; do
  case $g in s24) groesse=1080x2340; dichte=450; dreh=0 ;; lenovo) groesse=800x1280; dichte=213; dreh=1 ;; esac
  adb shell wm size "$groesse"; adb shell wm density "$dichte"
  adb shell wm user-rotation lock "$dreh" > /dev/null 2>&1 || adb shell settings put system user_rotation "$dreh"
  sleep 4
  echo "===== $name $g: $(adb shell wm size | tr -d '\r' | tail -n 1), $(adb shell wm density | tr -d '\r' | tail -n 1)"
  # A) wie ein Mensch
  adb shell am force-stop "$pkg"; sleep 2
  strom_start "${name}_${g}_A"
  adb shell screenrecord --time-limit 60 --bit-rate 2000000 "/sdcard/arkade_${g}.mp4" > /dev/null 2>&1 & rec_pid=$!
  adb shell monkey -p "$pkg" -c android.intent.category.LAUNCHER 1 > /dev/null 2>&1
  for _ in $(seq 1 60); do grep -q "LERNPROBE bereit" "$aus/logcat_${name}_${g}_A.txt" 2>/dev/null && break; sleep 1; done
  sleep 4
  bild "$aus/${name}_${g}_1_start.png"
  echo "$g Knoepfe Start:"; knoepfe "$aus/${name}_${g}_1_start.png" | tee "$aus/k1.txt"
  # Arkade = letzter Akzent-Knopf des Startbildschirms (Reihenfolge Lernen, Spielen, Arkade)
  read -r ax ay _ _ < <(tail -n 1 "$aus/k1.txt")
  if [ -n "${ax:-}" ]; then adb shell input tap "$ax" "$ay"; echo "$g Tipp Arkade $ax $ay"; else echo "$g: Knopf Arkade nicht gefunden"; fi
  sleep 6
  bild "$aus/${name}_${g}_2_arkade.png"
  echo "$g Knoepfe Arkade:"; knoepfe "$aus/${name}_${g}_2_arkade.png" | tee "$aus/k2.txt"
  read -r sx sy _ _ < <(head -n 1 "$aus/k2.txt")
  if [ -n "${sx:-}" ]; then adb shell input tap "$sx" "$sy"; echo "$g Tipp Spielen $sx $sy"; else echo "$g: Knopf Spielen nicht gefunden"; fi
  sleep 1; bild "$aus/${name}_${g}_3_nach_1s.png"
  sleep 9; bild "$aus/${name}_${g}_4_nach_10s.png"
  kill "$rec_pid" 2>/dev/null; wait "$rec_pid" 2>/dev/null; sleep 2
  adb pull "/sdcard/arkade_${g}.mp4" "$aus/${name}_${g}_A.mp4" > /dev/null 2>&1 || true
  strom_ende "${name}_${g}_A"; dateien "${name}_${g}_A"
  # B) Proben-Schalter je Spiel
  for k in $(adb shell "ls /data/data/$pkg/files/arkade_pakete" 2>/dev/null | tr -d '\r'); do
    adb shell am force-stop "$pkg"; sleep 2
    strom_start "${name}_${g}_B_$k"
    adb shell am start -n "$akt" --es ee_args "--lernstart,--arkade-start,$k,--arkade-sekunden,8" > /dev/null 2>&1
    sleep 40
    bild "$aus/${name}_${g}_B_$k.png"
    strom_ende "${name}_${g}_B_$k"
  done
done
adb shell wm size reset; adb shell wm density reset
echo "===== $name fertig"
