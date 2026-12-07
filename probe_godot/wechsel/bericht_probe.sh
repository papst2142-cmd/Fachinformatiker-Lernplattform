#!/usr/bin/env bash
# Emulator-Probe GP-09 Punkt 3: zwei kurze Messlaeufe mit Renderer-Wechsel dazwischen (jedes Mal neuer Spiel-Prozess),
# danach muss EIN Gesamtbericht beide Laeufe enthalten (Kurztabelle). Das Menue startet das Spiel dreimal mit eigenen
# Startzeilen; das Spiel schreibt den Gesamtbericht als Datei (ohne Senden) und ins Protokoll.
# Aufruf: bericht_probe.sh <ausgabeordner>  (APK ist schon installiert, z. B. von emulator.sh)
set -uo pipefail
aus=$1
paket=io.github.papst2142cmd.godotprobe
# Lauf 18: Messlauf unter Compatibility im Emulator gruen (60 Bilder/s); unter Mobile (Vulkan in SwiftShader) bleibt er
# beim ersten Bild nach dem Einschwingen stehen (Emulator ohne Grafikkarte). Darum: Runde 1 Messlauf Compatibility,
# Runde 2 Spiel unter Mobile (Vulkan) starten und beenden (Renderer-Wechsel, neuer Prozess), Runde 3 Messlauf
# Compatibility mit Gesamtbericht. Pruefung: beide Laeufe im Bericht, dazwischen ein Start unter Vulkan.
K="--rendering-method,gl_compatibility,--rendering-driver,opengl3"
mkdir -p "$aus"
adb shell am force-stop "$paket" || true
adb logcat -c
adb shell am start -n "$paket/com.godot.game.Menue" --ei auto 3 \
  --es spiel_args "$K,--messlauf,--kurz,--ende-datei\|--wechselprobe\|$K,--messlauf,--kurz,--bericht-datei,--ende-datei"
ende=$(( $(date +%s) + 600 ))
foto=0
while [ "$(date +%s)" -lt "$ende" ]; do
  if adb logcat -d -s GPWECHSEL:I | grep -q "menue_fertig"; then
    break
  fi
  if [ "$foto" = 0 ] && adb shell ps -A | grep -q "godotprobe:spiel"; then
    sleep 20; adb exec-out screencap -p > "$aus/spiel_20s.png" || true; foto=1
  fi
  sleep 3
done
adb logcat -d -v epoch > "$aus/logcat_voll.txt"
grep -E "GPWECHSEL|GPBERICHT" "$aus/logcat_voll.txt" > "$aus/bericht_probe.txt" || true
cat "$aus/bericht_probe.txt"
echo "== Prozesse"; adb shell ps -A -o PID,NAME | grep godotprobe || true
echo "== Godot-Protokoll (Auszug)"
grep -E " godot|AndroidRuntime|FATAL|DEBUG  :" "$aus/logcat_voll.txt" | grep -vE "GPWECHSEL" | tail -60 | cut -c1-300
python3 - "$aus/bericht_probe.txt" <<'P' | tee "$aus/auswertung.txt"
import sys
z = open(sys.argv[1], encoding="utf-8", errors="replace").read().splitlines()
gespeichert = [l.split("renderer=")[-1].strip() for l in z if "GPBERICHT lauf_gespeichert" in l]
bericht = [l for l in z if "GPBERICHT bericht laeufe=" in l]
tabelle = [l for l in z if "GPBERICHT zeile" in l and " | Messlauf" in l]
print("Laeufe gespeichert (Renderer):", gespeichert)
print("Gesamtbericht:", bericht[-1].split("GPBERICHT ")[-1] if bericht else "FEHLT")
for t in tabelle:
    print("Tabellenzeile:", t.split("GPBERICHT zeile ")[-1])
renderer = {("Compatibility" if "Compatibility" in t else "Mobile" if "Mobile" in t else "?") for t in tabelle}
vulkan = [l for l in z if "spiel_erstes_bild" in l and '"renderer":"vulkan"' in l]
print("Start unter Vulkan dazwischen:", len(vulkan))
gut = len(gespeichert) == 2 and bericht and "laeufe=2" in bericht[-1] and len(tabelle) == 2 and len(vulkan) >= 1
print("ERGEBNIS:", "gruen" if gut else "rot")
P
grep -q "ERGEBNIS: gruen" "$aus/auswertung.txt"
