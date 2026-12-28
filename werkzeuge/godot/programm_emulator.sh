#!/bin/bash
# Weisung EE-W35 Punkt 2 ("ein Programm": die CI baut nur noch, was ausgeliefert wird): Emulator-Probe der einen Godot-APK
# (Probe-Kennung, Probe-Schluessel). Ersetzt fuer godot_spiel.yml die Probe App -> Godot -> App (emulator.sh): es gibt keine
# .NET-Android-App und keinen Prozess ":spiel" mehr, die Stadt laeuft im selben Prozess wie der Lern-Start (U5 A1, StadtImProzess).
# Ablauf: APK installieren, starten mit dem Zusatz ee_args "--lernstart,--stadt-runden,<n>" (ProbeArgumente: Godot 4.8 entfernt
# command_line_params aus dem Start-Intent). Der Lern-Start tippt selbst n Mal "Spielen"; je Runde wartet dieses Skript, bis die
# Stadt geladen ist (Zeile "LADEFOLGE menue_gezeichnet" bzw. "LADEFOLGE fertig" dieser Runde), macht ein Bild und drueckt die
# Zurueck-Taste (am Handy der Weg aus der Stadt, Haupt._Notification -> RundeEnde "zurueck"). Nach der letzten Runde beendet sich
# das Programm selbst (StadtProbeEnde, GodotEnde.Beenden).
# Gruen, wenn
#   - alle n Runden offen und wieder zurueck sind (Zeilen "LERNPROBE stadt offen/zurueck runde=<r>"), alle in EINEM Prozess
#     (Zeilen "STADT im_prozess runde=<r> pid=<p>" mit genau einer pid),
#   - die Probe mit "LERNPROBE stadt_probe fertig runden=<n> ... staedte_offen=0 start_sichtbar=True" endet und der Prozess danach weg ist,
#   - der Godot-Teil der Release-Export ist (nur Zeilen "BAU release", GP-51 Punkt 4),
#   - das Update-Plugin LernUpdate geladen ist und Paket und Versionscode der installierten APK meldet (wie u1_android_probe.sh).
# Speicher je Runde (dumpsys meminfo) und Bilder (start.png, stadt_<r>.png, ende.png) nur als Beleg.
#   programm_emulator.sh <apk> <paketname> <ausgabeordner> <runden>
set -uo pipefail
apk=$1; pkg=$2; aus=$3; n=$4
mkdir -p "$aus"
fehler() {
  echo "FEHLER: $1"
  adb logcat -d > "$aus/logcat.txt" 2>/dev/null
  echo "== Godot-Zeilen (letzte 120)"; tail -n 120 "$aus/godot_strom.txt" 2>/dev/null | cut -c1-300
  echo "== Fehler (Auszug)"; grep -aE " (E|F) (AndroidRuntime|DEBUG|libc|mono|monodroid|godot|GODOT)|FATAL|Fatal signal|UnsatisfiedLink|Assertion" "$aus/logcat.txt" | head -40 | cut -c1-300
  adb exec-out screencap -p > "$aus/fehler.png" 2>/dev/null || true
  exit 1
}
# Zeilen des Godot-Teils laufend in eine Datei (der Ringpuffer von logcat verliert sonst ueber drei Runden die ersten Zeilen)
log() { tr -d '\r' < "$aus/godot_strom.txt" 2>/dev/null; }
zahl() { log | grep -c "$1" || true; }
speicher() {
  local p; p=$(adb shell pidof "$pkg" | tr -d '\r' | awk '{print $1}')
  [ -n "$p" ] || { echo "SPEICHER $1: kein Prozess"; return; }
  timeout 60 adb shell dumpsys meminfo "$p" > "$aus/meminfo_$1.txt" 2>&1
  local pss rss
  pss=$(grep -m1 -E "^ +TOTAL PSS:" "$aus/meminfo_$1.txt" | awk '{print $3}')
  rss=$(grep -m1 -E "TOTAL RSS:" "$aus/meminfo_$1.txt" | sed -E 's/.*TOTAL RSS: *([0-9]+).*/\1/')
  [ -n "$pss" ] || pss=$(grep -m1 -E "^ +TOTAL " "$aus/meminfo_$1.txt" | awk '{print $2}')
  echo "SPEICHER $1: pid=$p pss=${pss:-?} KB rss=${rss:-?} KB" | tee -a "$aus/speicher.txt"
}
# wartet hoechstens $2 s, bis die Zeile $1 mindestens $3 Mal im Protokoll steht; Rueckgabe 1 bei Zeitablauf oder Prozessende
warten() {
  local muster=$1 grenze=$2 soll=$3 s=$SECONDS
  while [ $((SECONDS - s)) -lt "$grenze" ]; do
    [ "$(zahl "$muster")" -ge "$soll" ] && return 0
    adb shell pidof "$pkg" > /dev/null || { echo "Prozess $pkg beendet (warten auf \"$muster\" Nr. $soll)"; return 1; }
    sleep 2
  done
  echo "nach $grenze s keine Zeile \"$muster\" Nr. $soll"
  return 1
}

adb install -r "$apk" > "$aus/install.txt" 2>&1; cat "$aus/install.txt"
grep -q "^Success" "$aus/install.txt" || fehler "APK nicht installiert"
code=$(adb shell dumpsys package "$pkg" | tr -d '\r' | grep -m1 -oE "versionCode=[0-9]+" | cut -d= -f2)
echo "== installiert: $pkg versionCode=${code:-?}"
# wie emulator.sh: Navigationsleiste mit drei Knoepfen (wie Nicos S24) und kein Vollbild-Hinweis von Android ueber dem Bild
adb shell cmd overlay enable com.android.internal.systemui.navbar.threebutton > /dev/null 2>&1 || true
adb shell settings put secure immersive_mode_confirmations confirmed > /dev/null 2>&1 || true
sleep 3
adb logcat -G 16M > /dev/null 2>&1 || true
adb logcat -c
adb logcat -s godot:I > "$aus/godot_strom.txt" 2>/dev/null &
strom_pid=$!
trap 'kill $strom_pid 2>/dev/null' EXIT
akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$pkg" | tail -n 1 | tr -d '\r')
echo "Start-Activity: $akt"
case "$akt" in "$pkg"/*) ;; *) fehler "keine Start-Activity fuer $pkg (Symbol in der App-Liste fehlt?)" ;; esac
adb shell am start -n "$akt" --es ee_args "--lernstart,--stadt-runden,$n" > "$aus/start.txt" 2>&1; cat "$aus/start.txt"
warten "STARTSZENE startbildschirm" 300 1 || fehler "Lern-Start nicht erreicht"
sleep 5; adb exec-out screencap -p > "$aus/start.png" || true
speicher start
for r in $(seq 1 "$n"); do
  s=$SECONDS
  warten "LERNPROBE stadt offen runde=$r " 300 1 || fehler "Runde $r: Stadt nicht geoeffnet"
  # die Stadt ist geladen, wenn ihre Runde das Menue der Spielstand-Wahl gezeichnet hat (ohne Spielstand: "LADEFOLGE fertig")
  geladen=0
  while [ $((SECONDS - s)) -lt 900 ]; do
    m=$(zahl "LADEFOLGE menue_gezeichnet"); f=$(zahl "LADEFOLGE fertig")
    { [ "$m" -ge "$r" ] || [ "$f" -ge "$r" ]; } && { geladen=1; break; }
    adb shell pidof "$pkg" > /dev/null || fehler "Runde $r: Prozess beendet, bevor die Stadt geladen war"
    sleep 2
  done
  [ "$geladen" = 1 ] || fehler "Runde $r: Stadt nach 900 s nicht geladen (keine Zeile LADEFOLGE menue_gezeichnet/fertig)"
  echo "RUNDE $r geladen nach $((SECONDS - s)) s"
  sleep 5; adb exec-out screencap -p > "$aus/stadt_$r.png" || true
  speicher "stadt_$r"
  adb shell input keyevent 4
  warten "LERNPROBE stadt zurueck runde=$r " 120 1 || fehler "Runde $r: nach der Zurueck-Taste nicht in den Lern-Start zurueck"
  echo "RUNDE $r zurueck nach $((SECONDS - s)) s"
done
warten "LERNPROBE stadt_probe fertig" 120 1 || fehler "Probe nicht fertig"
# nach "fertig" beendet sich das Programm selbst (GodotEnde.Beenden)
weg=nein
for _ in $(seq 1 30); do adb shell pidof "$pkg" > /dev/null || { weg=ja; break; }; sleep 1; done
echo "== Prozess nach dem Ende weg: $weg"
adb exec-out screencap -p > "$aus/ende.png" || true
adb logcat -d > "$aus/logcat.txt" 2>/dev/null
sleep 2; kill $strom_pid 2>/dev/null; trap - EXIT
echo "== Zeilen der Probe"
grep -aE "STARTSZENE|LERNPROBE stadt|STADT im_prozess|GRAFIKWEG|BAU |LERNPROGRAMM|LADEFOLGE (menue_gezeichnet|fertig)|STADT_FEHLER" "$aus/godot_strom.txt" | cut -c1-400
echo "== Speicher"; cat "$aus/speicher.txt" 2>/dev/null
echo "== Fehler (Auszug)"; grep -aE " (E|F) (AndroidRuntime|DEBUG|libc|mono|monodroid|godot|GODOT)|FATAL|Fatal signal|UnsatisfiedLink|Assertion" "$aus/logcat.txt" | head -40 | cut -c1-300
python3 -I - "$aus/godot_strom.txt" "$n" "$pkg" "${code:-}" "$weg" <<'PY'
import re, sys
t = open(sys.argv[1], encoding="utf-8", errors="replace").read()
n, pkg, code, weg = int(sys.argv[2]), sys.argv[3], sys.argv[4], sys.argv[5]
offen = sorted({int(r) for r in re.findall(r"LERNPROBE stadt offen runde=(\d+) ", t)})
zurueck = sorted({int(r) for r in re.findall(r"LERNPROBE stadt zurueck runde=(\d+) ", t)})
im_prozess = re.findall(r"STADT im_prozess runde=(\d+) pid=(\d+)", t)
pids = {p for _, p in im_prozess}
fertig = re.findall(r"LERNPROBE stadt_probe fertig runden=(\d+) pid=(\d+) staedte_offen=(\d+) start_sichtbar=(\w+)", t)
runden_ok = offen == list(range(1, n + 1)) and zurueck == list(range(1, n + 1)) and len(im_prozess) == n and len(pids) == 1
print(f"Runden: offen {offen}, zurueck {zurueck}, Stadt im Prozess {len(im_prozess)} von {n}, Prozesse {sorted(pids)} -> {'ok' if runden_ok else 'ROT'}")
fertig_ok = bool(fertig) and fertig[-1][0] == str(n) and fertig[-1][2] == "0" and fertig[-1][3] == "True" and fertig[-1][1] in pids and weg == "ja"
print(f"Ende der Probe: {fertig[-1] if fertig else '-'}, Prozess danach weg: {weg} -> {'ok' if fertig_ok else 'ROT'}")
# GP-51 Punkt 4: der Godot-Teil ist der Release-Export
bau = re.findall(r"BAU (release|debug) ", t)
print(f"Bau des Godot-Teils: {sorted(set(bau)) or '-'}")
# U6 (EE-W33 Frage 1 = a): Update-Plugin LernUpdate geladen, Paket und Versionscode von Android gelesen (wie u1_android_probe.sh)
hz = re.findall(r"LERNPROGRAMM handy-update=(\S+)(?: paket=(\S+) code=(\S+))?", t)
update_ok = bool(hz) and hz[-1] == ("an", pkg, code)
print(f"Update-Plugin: {hz[-1] if hz else '-'} (soll an {pkg} {code}) -> {'ok' if update_ok else 'ROT'}")
weg_zeilen = re.findall(r"GRAFIKWEG ([^\r\n]*)", t)
print(f"Grafikweg (nur Beleg, die Stadt im Prozess misst nicht): {weg_zeilen[-1] if weg_zeilen else '-'}")
ok = runden_ok and fertig_ok and bool(bau) and set(bau) == {"release"} and update_ok
print("ERGEBNIS: " + ("gruen" if ok else "rot"))
sys.exit(0 if ok else 1)
PY
