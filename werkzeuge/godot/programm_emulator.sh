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
#   - (GU-45cp Frage 1 a, Nico GP-56) die Systemleisten im Spiel aus sind: Zeilen "LEISTEN nach=startbild|stadt|fokus
#     sichtbar=nein" (Haupt.Leisten.cs liest WindowInsets am Geraet), "fokus" nach Benachrichtigungen und Hintergrund in Runde 1,
#   - (GU-45cp Frage 2 a, Nico P12-863) die Ladefolge stimmt: in Runde 2 jede Sekunde ein Bild, vor "LADEFOLGE menue_gezeichnet"
#     nur das Startbild und keine Eingabe frei (werkzeuge/godot/ladefolge.py, Beginn = Zeile "LADEFOLGE spiel_start").
#   - (A 1.68.0, EE-W43) schon das erste gezeichnete Bild jeder Stadt das Startbild zeigt: Zeile "LADEFOLGE erstes_bild startbild=ja"
#     je Runde (Haupt.StartbildVorab; Lauf 52392300456 Bild ladefolge_001 zeigte noch die helle Lern-Seite).
# Gegenproben (je ein eigener Start nach der Probe, gleiche Pruefung): "--leisten-gegenprobe" (1 Runde, Fenstermodus) muss
# "sichtbar=ja" melden; "--ladefolge-alt" (2 Runden, alter Weg bis A 1.58.3) muss in der Bildfolge rot sein, mit "--startbild-spaet"
# (Startbild erst im zweiten Bild) muss dieselbe Gegenprobe je Runde "erstes_bild startbild=nein" melden.
# Speicher je Runde (dumpsys meminfo) und Bilder (start.png, stadt_<r>.png, ende.png, leisten_*.png, ladefolge*/) nur als Beleg.
#   programm_emulator.sh <apk> <paketname> <ausgabeordner> <runden>
set -uo pipefail
apk=$1; pkg=$2; aus=$3; n=$4
mkdir -p "$aus"
# Datei mit den Godot-Zeilen des laufenden Starts (Probe, danach je Gegenprobe eine eigene)
strom="$aus/godot_strom.txt"
fehler() {
  echo "FEHLER: $1"
  adb logcat -d > "$aus/logcat.txt" 2>/dev/null
  echo "== Godot-Zeilen (letzte 120)"; tail -n 120 "$strom" 2>/dev/null | cut -c1-300
  echo "== Fehler (Auszug)"; grep -aE " (E|F) (AndroidRuntime|DEBUG|libc|mono|monodroid|godot|GODOT)|FATAL|Fatal signal|UnsatisfiedLink|Assertion" "$aus/logcat.txt" | head -40 | cut -c1-300
  adb exec-out screencap -p > "$aus/fehler.png" 2>/dev/null || true
  exit 1
}
# Zeilen des Godot-Teils laufend in eine Datei (der Ringpuffer von logcat verliert sonst ueber drei Runden die ersten Zeilen)
log() { tr -d '\r' < "$strom" 2>/dev/null; }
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
akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$pkg" | tail -n 1 | tr -d '\r')
echo "Start-Activity: $akt"
case "$akt" in "$pkg"/*) ;; *) fehler "keine Start-Activity fuer $pkg (Symbol in der App-Liste fehlt?)" ;; esac
# Lauf 52306839792 (falsches Rot): "am start" kehrt zurueck, bevor Android den Prozess angelegt hat; warten() las das fehlende
# pidof als "Prozess beendet". Darum erst warten, bis der Prozess da ist (hoechstens 60 s), dann erst auf Zeilen.
prozess_da() { local s=$SECONDS; until adb shell pidof "$pkg" > /dev/null; do [ $((SECONDS - s)) -ge 60 ] && return 1; sleep 1; done; }
geraeteuhr() { local t; t=$(adb shell 'echo $EPOCHREALTIME' 2>/dev/null | tr -d '\r'); [ -n "$t" ] && date -u -d "@$t" +%H:%M:%S.%3N || date -u +%H:%M:%S.%3N; }
# Bildfolge des Ladens (wie emulator.sh A 1.58.4/A 1.59.1): ab dem Ende der Runde <r - 1> Rohbilder mit der Uhr des Geraets,
# bis 8 Bilder nach dem Menue der Runde <r>; danach als PNG
folge() {
  local f=$1 r=$2 vorher nach=0 i a e jetzt s=$SECONDS
  mkdir -p "$f"; : > "$f/zeiten.txt"
  until [ "$(zahl "LERNPROBE stadt zurueck runde=$((r - 1)) ")" -ge 1 ]; do sleep 0.5; [ $((SECONDS - s)) -gt 900 ] && return 0; done
  vorher=$(zahl "LADEFOLGE menue_gezeichnet")
  for i in $(seq -w 1 200); do
    a=$(geraeteuhr); adb exec-out screencap > "$f/ladefolge_$i.roh" 2>/dev/null || break; e=$(geraeteuhr)
    echo "ladefolge_$i.png $a $e" >> "$f/zeiten.txt"
    if [ $((10#$i % 4)) = 0 ] || [ $nach -gt 0 ]; then
      jetzt=$(zahl "LADEFOLGE menue_gezeichnet")
      [ "${jetzt:-0}" -gt "${vorher:-0}" ] && nach=$((nach + 1)); [ $nach -ge 8 ] && break
    fi
  done
  python3 -I werkzeuge/godot/ladefolge.py --roh "$f" || true
}
# Protokoll einer Runde fuer ladefolge.py: von "stadt offen runde=<r>" bis "stadt zurueck runde=<r>"
runde_zeilen() { log | sed -n "/LERNPROBE stadt offen runde=$1 /,/LERNPROBE stadt zurueck runde=$1 /p"; }

# Ein Start: lauf <name> <runden> <zusatz-schalter> <ladefolge-runde|0> <benachrichtigung 0|1>; schreibt $strom, Bilder mit <name>
lauf() {
  local name=$1 runden=$2 zusatz=$3 folge_r=$4 schatten=$5 folge_pid="" r s geladen m f weg
  strom="$aus/godot_strom${name:+_$name}.txt"
  # Lauf 52309903602: der dritte Start kam sofort mit "Prozess beendet" zurueck (Android raeumte den eben beendeten Prozess noch
  # ab); darum vor jedem Start das Paket ganz anhalten und kurz warten (aendert nichts am Programm, nur am Ablauf der Probe)
  adb shell am force-stop "$pkg" > /dev/null 2>&1; sleep 3
  adb logcat -c
  adb logcat -s godot:I > "$strom" 2>/dev/null &
  strom_pid=$!
  trap 'kill $strom_pid 2>/dev/null' EXIT
  adb shell am start -n "$akt" --es ee_args "--lernstart,--stadt-runden,$runden$zusatz" > "$aus/start${name:+_$name}.txt" 2>&1
  cat "$aus/start${name:+_$name}.txt"
  prozess_da || fehler "${name:-Probe}: Prozess $pkg nach 60 s nicht gestartet"
  warten "STARTSZENE startbildschirm" 300 1 || fehler "${name:-Probe}: Lern-Start nicht erreicht"
  sleep 5; adb exec-out screencap -p > "$aus/start${name:+_$name}.png" || true
  [ -n "$name" ] || speicher start
  if [ "$folge_r" -gt 0 ]; then folge "$aus/ladefolge${name:+_$name}" "$folge_r" & folge_pid=$!; fi
  for r in $(seq 1 "$runden"); do
    s=$SECONDS
    warten "LERNPROBE stadt offen runde=$r " 300 1 || fehler "${name:-Probe} Runde $r: Stadt nicht geoeffnet"
    # die Stadt ist geladen, wenn ihre Runde das Menue der Spielstand-Wahl gezeichnet hat (ohne Spielstand: "LADEFOLGE fertig")
    geladen=0
    while [ $((SECONDS - s)) -lt 900 ]; do
      m=$(zahl "LADEFOLGE menue_gezeichnet"); f=$(zahl "LADEFOLGE fertig")
      { [ "$m" -ge "$r" ] || [ "$f" -ge "$r" ]; } && { geladen=1; break; }
      adb shell pidof "$pkg" > /dev/null || fehler "${name:-Probe} Runde $r: Prozess beendet, bevor die Stadt geladen war"
      sleep 2
    done
    [ "$geladen" = 1 ] || fehler "${name:-Probe} Runde $r: Stadt nach 900 s nicht geladen (keine Zeile LADEFOLGE menue_gezeichnet/fertig)"
    echo "${name:+$name }RUNDE $r geladen nach $((SECONDS - s)) s"
    sleep 5; adb exec-out screencap -p > "$aus/stadt${name:+_$name}_$r.png" || true
    [ -n "$name" ] || speicher "stadt_$r"
    if [ "$schatten" = 1 ] && [ "$r" = 1 ]; then
      # GP-56: Benachrichtigungen auf und zu, dann kurz in den Hintergrund (Einstellungen auf, Zurueck-Taste) und zurueck; Godot
      # meldet "Fokus" nur beim Zurueckholen (GodotGLRenderView.onActivityResumed -> focusin) und prueft dann die Leisten
      adb shell cmd statusbar expand-notifications; sleep 2; adb shell cmd statusbar collapse; sleep 1
      adb shell am start -a android.settings.SETTINGS > /dev/null 2>&1; sleep 3; adb shell input keyevent 4
      warten "LEISTEN nach=fokus " 30 1 || fehler "Runde 1: nach den Benachrichtigungen keine Zeile LEISTEN nach=fokus"
      sleep 1; adb exec-out screencap -p > "$aus/leisten_nach_benachrichtigung.png" || true
    fi
    adb shell input keyevent 4
    warten "LERNPROBE stadt zurueck runde=$r " 120 1 || fehler "${name:-Probe} Runde $r: nach der Zurueck-Taste nicht in den Lern-Start zurueck"
    echo "${name:+$name }RUNDE $r zurueck nach $((SECONDS - s)) s"
  done
  warten "LERNPROBE stadt_probe fertig" 120 1 || fehler "${name:-Probe}: nicht fertig"
  [ -z "$folge_pid" ] || wait "$folge_pid" 2>/dev/null || true
  # nach "fertig" beendet sich das Programm selbst (GodotEnde.Beenden)
  weg=nein
  for _ in $(seq 1 30); do adb shell pidof "$pkg" > /dev/null || { weg=ja; break; }; sleep 1; done
  echo "== ${name:-Probe}: Prozess nach dem Ende weg: $weg"
  [ -n "$name" ] || echo "$weg" > "$aus/weg.txt"
  [ "$weg" = ja ] || fehler "${name:-Probe}: Prozess nach dem Ende nicht weg"
  sleep 2; kill $strom_pid 2>/dev/null; trap - EXIT
  [ "$folge_r" -gt 0 ] && runde_zeilen "$folge_r" > "$aus/ladefolge${name:+_$name}/protokoll.txt"
  return 0
}

lauf "" "$n" "" 2 1
weg=$(cat "$aus/weg.txt")
adb exec-out screencap -p > "$aus/ende.png" || true
adb logcat -d > "$aus/logcat.txt" 2>/dev/null
echo "== Zeilen der Probe"
grep -aE "STARTSZENE|LERNPROBE stadt|STADT im_prozess|GRAFIKWEG|BAU |LERNPROGRAMM|LADEFOLGE (spiel_start|erstes_bild|menue_gezeichnet|zustand=fertig)|LEISTEN|STADT_FEHLER" "$aus/godot_strom.txt" | cut -c1-400
echo "== Ladefolge (P12-863 Punkt 2, GU-45cp Frage 2 a): Runde 2, Bilder ladefolge/ladefolge_*.png"
python3 -I werkzeuge/godot/ladefolge.py "$aus/ladefolge" "$aus/ladefolge/protokoll.txt" | tee "$aus/ladefolge/urteil.txt"
python3 -I werkzeuge/godot/ladefolge.py --vorschau "$aus/ladefolge" > "$aus/ladefolge/vorschau.txt" || true
echo "== Gegenprobe Systemleisten (--leisten-gegenprobe, 1 Runde)"
lauf leisten_gegenprobe 1 ",--leisten-gegenprobe" 0 0
grep -aE "LEISTEN" "$aus/godot_strom_leisten_gegenprobe.txt" | cut -c1-300
echo "== Gegenprobe Ladefolge (--ladefolge-alt und --startbild-spaet, 2 Runden, Bilder in Runde 2)"
# A 1.68.0 (EE-W43): dieselbe Gegenprobe legt das Startbild erst im zweiten Bild an (--startbild-spaet, Weg bis A 1.68.0, wenn die
# Stadt nach dem Logik-Schritt eines Bilds dazukam): die Zeile "LADEFOLGE erstes_bild" muss dort startbild=nein melden
lauf ladefolge_gegenprobe 2 ",--ladefolge-alt,--startbild-spaet" 2 0
python3 -I werkzeuge/godot/ladefolge.py "$aus/ladefolge_ladefolge_gegenprobe" "$aus/ladefolge_ladefolge_gegenprobe/protokoll.txt" --gegenprobe | tee "$aus/ladefolge_ladefolge_gegenprobe/urteil.txt"
echo "== Speicher"; cat "$aus/speicher.txt" 2>/dev/null
echo "== Fehler (Auszug)"; grep -aE " (E|F) (AndroidRuntime|DEBUG|libc|mono|monodroid|godot|GODOT)|FATAL|Fatal signal|UnsatisfiedLink|Assertion" "$aus/logcat.txt" | head -40 | cut -c1-300
python3 -I - "$aus/godot_strom.txt" "$n" "$pkg" "${code:-}" "$weg" "$aus" <<'PY'
import re, sys
from pathlib import Path
t = open(sys.argv[1], encoding="utf-8", errors="replace").read()
n, pkg, code, weg, aus = int(sys.argv[2]), sys.argv[3], sys.argv[4], sys.argv[5], Path(sys.argv[6])
def lesen(datei):
    try:
        return (aus / datei).read_text(encoding="utf-8", errors="replace")
    except OSError:
        return ""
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
# GU-45cp Frage 1 a (Nico GP-56): im Spiel Systemleisten aus; Anlaesse startbild und stadt je Runde, fokus nach den Benachrichtigungen
def leisten(text):
    return re.findall(r"LEISTEN nach=(\S+) sichtbar=(ja|nein|\?) status=(ja|nein|\?)( gegenprobe=ja)? runde=(\d+) pid=(\d+)", text)
spiel = [z for z in leisten(t) if not z[3]]
anlaesse = {z[0] for z in spiel}
je_runde = all({"startbild", "stadt"} <= {z[0] for z in spiel if z[4] == str(r)} for r in range(1, n + 1))
falsch = [z for z in spiel if z[1] != "nein"]
leisten_ok = bool(spiel) and not falsch and "fokus" in anlaesse and je_runde
print(f"Systemleisten: {len(spiel)} Pruefungen {sorted(anlaesse)}, je Runde startbild+stadt {'ja' if je_runde else 'NEIN'}, "
      f"nicht aus {len(falsch)} {falsch[:3]} -> {'ok' if leisten_ok else 'ROT'}")
gegen = [z for z in leisten(lesen("godot_strom_leisten_gegenprobe.txt")) if z[3]]
gegen_ok = {"startbild", "stadt"} <= {z[0] for z in gegen} and all(z[1] == "ja" for z in gegen)
print(f"Gegenprobe Systemleisten (Fenstermodus): {len(gegen)} Pruefungen, sichtbar {sum(z[1] == 'ja' for z in gegen)} "
      f"-> {'ok (Probe erkennt sichtbare Leisten)' if gegen_ok else 'ROT'}")
# GU-45cp Frage 2 a (Nico P12-863): erst fertig laden, dann zeigen; Gegenprobe alter Weg muss rot sein
folge_ok = "ERGEBNIS: gruen" in lesen("ladefolge/urteil.txt")
folge_gegen_ok = "GEGENPROBE: rot wie erwartet" in lesen("ladefolge_ladefolge_gegenprobe/urteil.txt")
print(f"Ladefolge (vor dem Menue nur Startbild, keine Eingabe): {'ok' if folge_ok else 'ROT'}; "
      f"Gegenprobe alter Weg: {'ok (rot wie erwartet)' if folge_gegen_ok else 'ROT'}")
# A 1.68.0 (EE-W43, Lauf 52392300456 Bild ladefolge_001): schon im ersten gezeichneten Bild jeder Stadt steht das Startbild
# (Haupt.StartbildVorab); die Bildfolge oben trifft dieses eine Bild nur zufaellig, die Zeile prueft es in jeder Runde
def erstes(text, gegen):
    zeilen = re.findall(r"LADEFOLGE erstes_bild startbild=(ja|nein) uhr=\S+ runde=(\d+)( gegenprobe=ja)?", text)
    return {int(r): b for b, r, g in zeilen if bool(g) == gegen}
eb = erstes(t, False)
erstes_ok = sorted(eb) == list(range(1, n + 1)) and all(b == "ja" for b in eb.values())
eg = erstes(lesen("godot_strom_ladefolge_gegenprobe.txt"), True)
erstes_gegen_ok = sorted(eg) == [1, 2] and all(b == "nein" for b in eg.values())
print(f"Erstes Bild je Stadt mit Startbild: {dict(sorted(eb.items())) or '-'} -> {'ok' if erstes_ok else 'ROT'}; "
      f"Gegenprobe Startbild spaet: {dict(sorted(eg.items())) or '-'} -> {'ok (nein wie erwartet)' if erstes_gegen_ok else 'ROT'}")
ok = (runden_ok and fertig_ok and bool(bau) and set(bau) == {"release"} and update_ok
      and leisten_ok and gegen_ok and folge_ok and folge_gegen_ok and erstes_ok and erstes_gegen_ok)
print("ERGEBNIS: " + ("gruen" if ok else "rot"))
sys.exit(0 if ok else 1)
PY
