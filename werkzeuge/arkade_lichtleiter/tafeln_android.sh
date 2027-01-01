#!/bin/bash
# Weisung ARK-156: Lichtleiter-Schilder in der INSTALLIERTEN App im Android-Emulator fotografieren (nur Beleg, kein Tor).
# tafeln_android.sh <name> <breite> <hoehe> <dichte> <ausgabe>: App mit --arkade-start arkade_lichtleiter starten, "Riff" per Finger,
# falls der Finger nicht ankommt (EE-W62c) per Enter; je Schritt ein Bildschirmfoto; die Bilder kommen zusaetzlich als base64 ins Job-Protokoll
# (Zeilen BILD64 <datei> <teil>), damit sie ohne Artefakt lesbar sind.
# Sechste Angabe "finger" (ARK-157): ohne jede Taste und ohne Tippen direkt in Abschnitt 1 (leere Wiedergabe wie im Testwirt), so zeigen die Schilder,
# welches Geraet das Spiel am Tablet von selbst annimmt; dazu die Zeilen der Selbstpruefung (SCHILDPRUEFUNG) aus logcat.
set -u
N=$1 W=$2 H=$3 D=$4 AUS=$5 ART=${6:-enter}
PKG=io.github.papst2142cmd.lernplattform
mkdir -p "$AUS"
adb shell am force-stop $PKG; sleep 1
adb shell wm size ${H}x${W}; adb shell wm density $D; adb shell wm user-rotation lock 1; sleep 4
adb logcat -c
akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER $PKG | tail -n 1 | tr -d '\r')
foto() { adb exec-out screencap -p > "$AUS/${N}_$1.png"; echo "FOTO $N $1 $(stat -c %s "$AUS/${N}_$1.png")"; }
if [ "$ART" = finger ]; then
  { echo normal; for i in $(seq 7200); do echo "0 0 0 0"; done; } > "$AUS/still.txt"
  adb push "$AUS/still.txt" /data/local/tmp/still.txt > /dev/null; adb shell chmod 644 /data/local/tmp/still.txt
  adb shell am start -n "$akt" --es ee_args "--lernstart,--arkade,--arkade-start,arkade_lichtleiter,--arkade-sekunden,600,--wiedergabe,/data/local/tmp/still.txt,--mission,01_riff,--ab,2"
  for i in $(seq 90); do adb logcat -d | grep -q "ARKADE arkade_lichtleiter\|LERNPROBE arkade paket=Bereit" && break; sleep 2; done
  sleep 45; foto 1_finger; sleep 10; foto 2_finger_spaeter
  # Bildschirmfoto am Geraet = Ein/Aus + Leiser: nur die Leiser-Taste schicken (EE-W62h 10, Verdacht: sie schaltet die Schilder auf Tastatur)
  adb shell input keyevent 25; sleep 8; foto 3_nach_leiser_taste
  adb logcat -d > "$AUS/${N}_logcat.txt"
  grep -a "SCHILDPRUEFUNG\|LERNPROBE\|RGBAFloat\|Exception" "$AUS/${N}_logcat.txt" | cut -c1-400 | head -40
else
adb shell am start -n "$akt" --es ee_args "--lernstart,--arkade,--arkade-start,arkade_lichtleiter,--arkade-sekunden,600"
for i in $(seq 90); do adb logcat -d | grep -q "ARKADE arkade_lichtleiter\|LERNPROBE arkade paket=Bereit" && break; sleep 2; done
sleep 60; foto 1_titel
# "Riff" liegt links unter der Seekarte (Anteil der Bildflaeche wie am PC: 507/1280, 440/720)
adb shell input tap $((W*507/1280)) $((H*440/720)); sleep 15; foto 2_nach_finger
# ohne Fokus wirkt das erste Enter nicht: Pfeil runter und hoch setzt den Fokus auf "Riff", dann Enter
adb shell input keyevent 66; sleep 4; adb shell input keyevent 20; sleep 1; adb shell input keyevent 19; sleep 1; adb shell input keyevent 66; sleep 15; foto 3_nach_enter
sleep 6; foto 4_spaeter
adb logcat -d > "$AUS/${N}_logcat.txt"
grep -a -i "godot" "$AUS/${N}_logcat.txt" | grep -a -i "vulkan\|opengl\|error\|schild\|ARKADE\|LERNPROBE\|shader\|blit\|drawable" | head -80
fi
python3 - "$AUS" "$N" <<'P'
import sys, base64, glob, os
from PIL import Image
aus, n = sys.argv[1], sys.argv[2]
for f in sorted(glob.glob(os.path.join(aus, n + "_*.png"))):
    try:
        im = Image.open(f).convert("RGB")
    except Exception as e:
        print("BILDFEHLER", f, e); continue
    w, h = im.size
    # obere Haelfte voll (dort haengen die Schilder), als JPEG hoher Guete
    teil = im.crop((0, 0, w, h // 2))
    p = f[:-4] + "_oben.jpg"; teil.save(p, quality=92)
    b = base64.b64encode(open(p, "rb").read()).decode()
    for i in range(0, len(b), 4000):
        print("BILD64", os.path.basename(p), b[i:i + 4000])
P
