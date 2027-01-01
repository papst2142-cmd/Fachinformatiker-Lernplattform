#!/bin/bash
# Weisung EE-W62b Teil 1 (Gesamtpruefung, nur Befund, kein Tor): jeder Bildschirm der Lernplattform im Android-Emulator in JEDER Lage,
# nicht nur in der natuerlichen (handy_emulator.sh prueft die Seiten nur hoch). Je Geraet und Drehung: Startbildschirm, jede Lernseite,
# Arkade-Liste, Stadt (quer). Je Bild die Zeile "AUSSPARUNG ..." (Waechter aus LernGeraet.Pruefen) und ein verkleinertes, markiertes
# Bild (rot = Kamera-Aussparung, gruen = Flaeche der App) als Zeile GESAMT_BILD ins Job-Log (Artefakte sind fuer CC nicht ladbar).
# Die Stadt hat keinen Waechter (LernGeraet.Pruefen nur im Bereich Lernen): dort wird die Aussparung der gleichen Drehung aus dem
# Startbildschirm ins Bild gezeichnet. Geraete:
#   s24     1080 x 2340, 450 dpi, Drehung 0 (hoch), 1 und 3 (quer, Loch links und rechts)
#   lenovo  1200 x 1920, 240 dpi (Nicos Tablet laut Bericht 2027-01-01_101913: 1920 x 1200, Skalierung 150 %), Drehung 1 und 3
#   klein   800 x 1280, 213 dpi (Lenovo-Profil der bisherigen Proben), Drehung 1
# Jede Abweichung steht als Zeile "GESAMT_FUND <geraet> <drehung> <bildschirm>: <was>"; am Ende "GESAMT_ENDE funde=<n>". Rueckgabe 0.
#   gesamtpruefung_emulator.sh <apk> <paket> <aus>
set -uo pipefail
apk=$1; pkg=$2; aus=$3
mkdir -p "$aus"
FUNDE=0
fund() { echo "GESAMT_FUND $*"; FUNDE=$((FUNDE + 1)); }
SEITEN="dashboard pruefung learn mehr teil1 b1 b2 wiso teil2 cards quiz notebook calc progress ap1scenarios scenarios testproject abschluss help search settings"

adb install -r "$apk" > "$aus/install.txt" 2>&1; cat "$aus/install.txt"
grep -q "^Success" "$aus/install.txt" || { echo "FEHLER: APK nicht installiert"; exit 1; }
akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$pkg" | tail -n 1 | tr -d '\r')
adb shell cmd overlay enable com.android.internal.systemui.navbar.threebutton > /dev/null 2>&1 || true
adb shell settings put secure immersive_mode_confirmations confirmed > /dev/null 2>&1 || true
loch=""
for o in com.android.internal.display.cutout.emulation.hole com.android.internal.display.cutout.emulation.emu01 com.android.internal.display.cutout.emulation.corner; do
  if adb shell cmd overlay list | tr -d '\r' | grep -q "$o"; then loch=$o; break; fi
done
[ -n "$loch" ] && { adb shell cmd overlay enable-exclusive --category "$loch" > /dev/null 2>&1 || adb shell cmd overlay enable "$loch" > /dev/null 2>&1; }
echo "== Aussparung: ${loch:-keine}"
adb shell settings put system accelerometer_rotation 0 > /dev/null 2>&1 || true
drehen() { adb shell wm user-rotation lock "$1" > /dev/null 2>&1 || adb shell settings put system user_rotation "$1" > /dev/null 2>&1; }
adb logcat -G 16M > /dev/null 2>&1 || true

strom="$aus/strom.txt"
starte_strom() { adb logcat -c; adb logcat -v brief godot:I '*:S' > "$strom" 2>/dev/null & strom_pid=$!; }
stoppe_strom() { kill "$strom_pid" 2>/dev/null; wait "$strom_pid" 2>/dev/null; }
log() { tr -d '\r' < "$strom" 2>/dev/null; }
zahl() { log | grep -c -- "$1" || true; }
warten() { local s=$SECONDS; until [ "$(zahl "$1")" -ge "${3:-1}" ]; do [ $((SECONDS - s)) -ge "$2" ] && return 1; sleep 1; done; }
letzte() { log | grep -- "$1" | tail -n 1; }
neu_start() {
  adb shell am force-stop "$pkg" > /dev/null 2>&1; sleep 2; starte_strom
  if [ -n "$1" ]; then adb shell am start -n "$akt" --es ee_args "$1" > /dev/null 2>&1; else adb shell am start -n "$akt" > /dev/null 2>&1; fi
}
# bild <name> <AUSSPARUNG-zeile oder leer> [<zeile fuer die Aussparung, wenn die erste keine hat>]
bild() {
  local p="$aus/$1.png"
  adb exec-out screencap -p > "$p" 2>/dev/null
  python3 -I - "$p" "$1" "${2:-}" "${3:-}" <<'PY'
import sys, base64, io
from PIL import Image, ImageDraw
p, name, zeile, ersatz = sys.argv[1:5]
def werte(z): return dict(t.split("=", 1) for t in z.split() if "=" in t)
def rechtecke(w):
    aus = []
    for r in (w or "").split(";"):
        z = r.split(",")
        if len(z) == 4:
            try: aus.append([float(x) for x in z])
            except ValueError: pass
    return aus
w, e = werte(zeile), werte(ersatz)
try:
    im = Image.open(p).convert("RGB")
except Exception:
    print("GESAMT_BILD %s fehlt" % name); sys.exit()
d = ImageDraw.Draw(im)
for x, y, b, h in rechtecke(w.get("ansicht")):
    d.rectangle([x, y, x + b - 1, y + h - 1], outline=(0, 220, 0), width=4)
for x, y, b, h in rechtecke(w.get("aussparung") or e.get("aussparung")):
    d.rectangle([x, y, x + b - 1, y + h - 1], outline=(255, 0, 0), width=5)
k = im.copy(); k.thumbnail((520, 520))
puffer = io.BytesIO(); k.save(puffer, "JPEG", quality=70)
print("GESAMT_BILD %s %dx%d %s" % (name, im.width, im.height, base64.b64encode(puffer.getvalue()).decode("ascii")))
PY
}
pruefen() {   # pruefen <geraet> <drehung> <bildschirm> <zeile>
  local z=$4
  echo "GESAMT_ZEILE $1 $2 $3: ${z:0:600}"
  if [ -z "$z" ]; then fund "$1 $2 $3: keine Zeile AUSSPARUNG (Bildschirm nicht erreicht oder ohne Waechter)"; return; fi
  echo "$z" | grep -q " schnitt=0 " || fund "$1 $2 $3: unter Aussparung/Leiste: $(echo "$z" | grep -oE 'schnitt=[0-9]+|fund=[^ ]+' | tr '\n' ' ')"
}

for g in s24 lenovo klein; do
  case $g in
    s24) groesse=1080x2340; dichte=450; drehungen="0 1 3" ;;
    lenovo) groesse=1200x1920; dichte=240; drehungen="1 3" ;;
    klein) groesse=800x1280; dichte=213; drehungen="1" ;;
  esac
  adb shell wm size "$groesse"; adb shell wm density "$dichte"; sleep 4
  echo "== Geraet $g: $(adb shell wm size | tr -d '\r' | tail -n 1), $(adb shell wm density | tr -d '\r' | tail -n 1)"
  for r in $drehungen; do
    drehen "$r"; sleep 4
    neu_start ""
    if warten "STARTSEITE bereit" 180; then
      sleep 1; start_zeile=$(letzte 'AUSSPARUNG anlass=start ')
      pruefen "$g" "$r" start "$start_zeile"; bild "${g}_${r}_start" "$start_zeile"
    else
      start_zeile=""; fund "$g $r start: Startbildschirm nicht erreicht"
    fi
    stoppe_strom
    for s in $SEITEN; do
      neu_start "--lernstart,--seite,$s,--ueberspringen"
      if warten "SEITENPROBE bereit $s" 120; then
        sleep 1; z=$(letzte "AUSSPARUNG anlass=seite=$s ")
        pruefen "$g" "$r" "$s" "$z"; bild "${g}_${r}_$s" "$z"
      else
        fund "$g $r $s: Seite nicht bereit"
      fi
      stoppe_strom
    done
    neu_start "--lernstart,--arkade"
    if warten "AUSSPARUNG anlass=arkade " 150; then
      sleep 2; z=$(letzte "AUSSPARUNG anlass=arkade ")
      pruefen "$g" "$r" arkade "$z"; bild "${g}_${r}_arkade" "$z"
    else
      fund "$g $r arkade: Arkade-Liste nicht bereit"
    fi
    stoppe_strom
    # Stadt: immer quer; Drehung 0 am Handy ergibt dieselbe Lage wie 1, darum nur 1 und 3
    if [ "$r" != 0 ]; then
      neu_start "--lernstart,--stadt-runden,1,--rueckweg-warten,20"
      if warten "LADEFOLGE fertig\|LADEFOLGE menue_gezeichnet" 600; then
        sleep 6; echo "GESAMT_ZEILE $g $r stadt: $(letzte 'GERAET bereich=spiel')"
        bild "${g}_${r}_stadt" "" "$start_zeile"
      else
        fund "$g $r stadt: Stadt nicht geladen"
      fi
      stoppe_strom
    fi
  done
  drehen 0; sleep 3
done
adb shell wm size reset; adb shell wm density reset
echo "GESAMT_ENDE funde=$FUNDE"
exit 0
