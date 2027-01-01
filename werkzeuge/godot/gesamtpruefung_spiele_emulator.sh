#!/bin/bash
# Weisung EE-W62b/c/e/f (Gesamtpruefung, Matrix, nur Befund): jedes Arkade-Spiel in der ECHTEN App (eine Godot-APK) im Emulator am S24
# (quer, Loch links; hoch) und am Lenovo in echter Groesse (1920x1200, quer): Bild nach dem Start (ganz sichtbar?), Zeilen
# "LERNPROBE skala_fenster" und die Tafel-Zeile des Spiels, dann ein Finger-Tipp (adb input tap) auf den ersten Knopf der Starttafel
# (Ort relativ wie am PC 1280x720) und ein zweites Bild; Anteil geaenderter Bildpunkte als GESAMT_EINGABE. Dazu die Stadt nach dem vollen
# Laden (30 s) quer mit der Kamera-Aussparung der gleichen Drehung (Bedienelemente unter dem Loch?).
#   gesamtpruefung_spiele_emulator.sh <apk> <paket> <aus>
set -uo pipefail
apk=$1; pkg=$2; aus=$3; mkdir -p "$aus"
declare -A KNOPF=([arkade_neustart]="640 332" [arkade_lichtleiter]="772 436" [arkade_laternenwacht]="540 536" [arkade_mechs]="640 584" [arkade_aeterna_a]="1224 688" [arkade_aeterna_b]="640 524")
adb install -r "$apk" > "$aus/install.txt" 2>&1; grep -q "^Success" "$aus/install.txt" || { cat "$aus/install.txt"; exit 1; }
akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$pkg" | tail -n 1 | tr -d '\r')
adb shell cmd overlay enable com.android.internal.systemui.navbar.threebutton > /dev/null 2>&1 || true
for o in com.android.internal.display.cutout.emulation.hole com.android.internal.display.cutout.emulation.emu01; do
  adb shell cmd overlay list | tr -d '\r' | grep -q "$o" && { adb shell cmd overlay enable-exclusive --category "$o" > /dev/null 2>&1; break; }
done
adb shell settings put system accelerometer_rotation 0 > /dev/null 2>&1 || true
# Runde 2 zeigte ueber jedem Spiel den System-Hinweis "Viewing full screen" (einmalig je Geraet, am echten Geraet nach dem ersten Mal weg):
# als bestaetigt setzen, sonst faengt er den Finger-Tipp ab
adb shell settings put secure immersive_mode_confirmations confirmed > /dev/null 2>&1 || true
drehen() { adb shell wm user-rotation lock "$1" > /dev/null 2>&1 || adb shell settings put system user_rotation "$1" > /dev/null 2>&1; }
strom="$aus/strom.txt"
starte_strom() { adb logcat -c; adb logcat -v brief godot:I '*:S' > "$strom" 2>/dev/null & strom_pid=$!; }
stoppe_strom() { kill "$strom_pid" 2>/dev/null; wait "$strom_pid" 2>/dev/null; }
log() { tr -d '\r' < "$strom" 2>/dev/null; }
warten() { local s=$SECONDS; until log | grep -q -- "$1"; do [ $((SECONDS - s)) -ge "$2" ] && return 1; sleep 1; done; }
neu_start() { adb shell am force-stop "$pkg" > /dev/null 2>&1; sleep 2; starte_strom; adb shell am start -n "$akt" --es ee_args "$1" > /dev/null 2>&1; }
bild() { adb exec-out screencap -p > "$aus/$1.png" 2>/dev/null; python3 -I - "$aus/$1.png" "$1" "${2:-}" <<'PY'
import sys, base64, io
from PIL import Image, ImageDraw
p, name, z = sys.argv[1:4]
w = dict(t.split("=", 1) for t in z.split() if "=" in t)
im = Image.open(p).convert("RGB"); d = ImageDraw.Draw(im)
for r in (w.get("aussparung") or "").split(";"):
    q = r.split(",")
    if len(q) == 4:
        x, y, b, h = map(float, q); d.rectangle([x, y, x + b - 1, y + h - 1], outline=(255, 0, 0), width=5)
k = im.copy(); k.thumbnail((640, 640)); b = io.BytesIO(); k.save(b, "JPEG", quality=70)
print("GESAMT_BILD %s %dx%d %s" % (name, im.width, im.height, base64.b64encode(b.getvalue()).decode("ascii")))
PY
}
anders() { python3 -I - "$aus/$1.png" "$aus/$2.png" <<'PY'
import sys
from PIL import Image, ImageChops
a, b = (Image.open(p).convert("L").resize((320, 180)) for p in sys.argv[1:3])
print("%.1f" % (100.0 * sum(1 for v in ImageChops.difference(a, b).getdata() if v > 24) / (320 * 180)))
PY
}
# Runde 4: Nicos Geraet ist ein S24 Ultra (Bericht: S928B, Lern-Skala 2,62 statt 1,89 im Emulator mit 450): Dichte 624 nachstellen
# Runde 5 (Fehler 9): Dichte 624 aenderte nichts (Runde 4). Neuer Verdacht: Nico startet aus der Lernplattform HOCH, das Spiel baut seine
# Tafel, bevor Android das Fenster quer gedreht hat (Lichtleiter Anzeige.cs:84 Mass = sichtbare Hoehe/720: hoch 2340/720 = 3,25 statt quer 1,5,
# also 2,2-mal zu gross). Die Runden 2-4 drehten VOR dem Start quer und konnten das nicht zeigen. Lage "s24h": KEIN Drehen vor dem Spiel.
for lage in "s24h 1080x2340 450 0" "s24 1080x2340 450 1"; do
  set -- $lage; g=$1; groesse=$2; dichte=$3; r=$4
  adb shell wm size "$groesse"; adb shell wm density "$dichte"; drehen "$r"; sleep 5
  neu_start "--lernstart"; warten "STARTSEITE bereit" 180; sleep 2; loch=$(log | grep 'AUSSPARUNG anlass=start ' | tail -n 1); stoppe_strom
  echo "GESAMT_ZEILE ${g}_start: $(log | grep -E 'LERNPROBE skala ' | tail -n 1 | cut -c1-160)"
  if [ "$g" != s24h ]; then drehen 1; sleep 3; fi   # Spiele und Stadt laufen quer; s24h: die App dreht selbst (wie bei Nico)
  # weisser Rand neben dem Loch (Runde 1): wie legt Android das Fenster um die Aussparung? (layoutInDisplayCutoutMode, Fensterhintergrund)
  adb shell dumpsys window windows | tr -d '\r' | grep -iE "mCurrentFocus|cutout|LayoutInDisplayCutoutMode|mFrame=|fl=|ty=BASE" | head -n 12 | sed "s/^/GESAMT_ZEILE ${g}_fenster: /"
  for k in "${!KNOPF[@]}"; do
    neu_start "--lernstart,--arkade,--arkade-start,$k,--arkade-sekunden,70"
    if warten "LERNPROBE arkade start=$k" 90; then
      # erst wenn das Spiel geladen ist (Ladehinweis weg), nicht nach fester Zeit (EE-W62d F3 a)
      warten "lade_hinweis=weg kennung=$k" 120 || echo "GESAMT_FUND $g $r $k: Ladehinweis nach 120 s noch da"
      # Runde 4: System-Dialog "... isn't responding" (Launcher des Emulators, wie Belege 19) lag ueber den Bildern: schliessen und zaehlen
      adb shell dumpsys window | tr -d '\r' | grep -q "Application Not Responding\|isn't responding" && echo "GESAMT_ZEILE ${g} ${k}: System-Dialog ANR offen (Emulator), geschlossen"
      adb shell am broadcast -a android.intent.action.CLOSE_SYSTEM_DIALOGS > /dev/null 2>&1
      sleep 6; n="${g}_${r}_$k"; bild "${n}_a" "$loch"
      log | grep -E "LERNPROBE (skala|arkade)|TAFEL|GERAET|AUSSPARUNG anlass=arkade_spiel" | cut -c1-300 | tail -n 10 | sed "s/^/GESAMT_ZEILE $n: /"
      set -- $(adb exec-out screencap -p | python3 -I -c "import sys,struct; d=sys.stdin.buffer.read(24); print(*struct.unpack('>II', d[16:24]))")
      bw=$1; bh=$2; set -- ${KNOPF[$k]}
      x=$(( $1 * bw / 1280 )); y=$(( $2 * bh / 720 ))
      # ARK-158 (Laeufe 53181547457/53192957445: aus der PC-Lage umgerechnet traf der Tipp beim Lichtleiter neben den Knopf, anders=0.0):
      # nennt die App die Mitte des ersten Knopfs des Spiels (LERNPROBE arkade knopf), tippt der Finger genau dort; sonst die Tabelle
      quelle=tabelle
      if warten "LERNPROBE arkade knopf kennung=$k" 15; then
        km=$(log | grep "LERNPROBE arkade knopf kennung=$k" | tail -n 1 | sed -nE 's/.* mitte=([0-9]+),([0-9]+) .*/\1 \2/p')
        if [ -n "$km" ]; then set -- $km; x=$1; y=$2; quelle=app; fi
        echo "GESAMT_ZEILE $n: $(log | grep "LERNPROBE arkade knopf kennung=$k" | tail -n 1 | cut -c1-200)"
      fi
      adb shell input tap "$x" "$y"; sleep 3; bild "${n}_b" "$loch"
      echo "GESAMT_EINGABE $n finger_tipp $x,$y stelle=$quelle anders=$(anders "${n}_a" "${n}_b")"
      # EE-W62i Auflage 3 (F9): Drehen MITTEN im Spiel (quer 90 -> quer 270 und zurueck): das Spiel laeuft weiter, jede neu gebaute
      # Tafel liegt ganz im Bild (TAFELNEU ... ergebnis=im_bild, Lichtleiter ARK-159), Bild danach
      if [ "$k" = arkade_lichtleiter ]; then
        drehen 3; sleep 5; bild "${n}_gedreht" "$loch"; drehen 1; sleep 5
        lebt=$(adb shell pidof "$pkg" | tr -d '\r')
        echo "GESAMT_ZEILE $n: drehen_im_spiel laeuft=$([ -n "$lebt" ] && echo ja || echo nein) $(log | grep -c 'TAFELNEU.*ergebnis=im_bild') im_bild $(log | grep -c 'TAFELNEU.*RAGT_HINAUS') ragt_hinaus"
        log | grep -E "TAFELNEU|AUSSPARUNG anlass=arkade_spiel" | tail -n 4 | cut -c1-300 | sed "s/^/GESAMT_ZEILE $n: /"
      fi
      # A 1.69.1 F10 (wie gesamtpruefung_spiele_pc.sh): Zeile startaufrufe nach 240 Bildern und Aussparung im Spiel eigens lesen
      warten "LERNPROBE arkade startaufrufe kennung=$k" 60 || echo "GESAMT_FUND $g $r $k: keine Zeile startaufrufe nach 60 s"
      log | grep -E "LERNPROBE arkade startaufrufe|AUSSPARUNG anlass=arkade_spiel" | cut -c1-300 | tail -n 3 | sed "s/^/GESAMT_ZEILE $n: /"
    else
      echo "GESAMT_FUND $g $r $k: Spiel nicht gestartet"
    fi
    stoppe_strom
  done
  neu_start "--lernstart,--stadt-runden,1,--rueckweg-warten,60"
  # Runde 2: "menue_gezeichnet" ist die Seite Spielstaende, nicht die Stadt. Jetzt wie ein Mensch "Starten" (Platz 1) antippen,
  # Ort aus den Bildern von Runde 2 (S24 quer / Lenovo quer), dann auf die fertige Stadt warten
  if warten "LADEFOLGE menue_gezeichnet" 600; then
    sleep 5; bild "${g}_${r}_spielstaende" "$loch"
    set -- $(adb exec-out screencap -p | python3 -I -c "import sys,struct; d=sys.stdin.buffer.read(24); print(*struct.unpack('>II', d[16:24]))"); bw=$1; bh=$2
    if [ "${g#s24}" != "$g" ]; then x=$(( bw * 133 / 1000 )); y=$(( bh * 841 / 1000 )); else x=$(( bw * 261 / 1000 )); y=$(( bh * 430 / 1000 )); fi
    adb shell input tap "$x" "$y"
    # die Stadt ist vor dem Menue schon geladen (Haupt.LadeFolge.cs); nach "Starten" folgt die Figur-Anlage bzw. die Stadt
    sleep 20; bild "${g}_${r}_nach_starten" "$loch"; echo "GESAMT_EINGABE ${g}_${r}_spielstaende finger_tipp $x,$y anders=$(anders "${g}_${r}_spielstaende" "${g}_${r}_nach_starten")"
    log | grep -E "GERAET bereich=spiel|LADEFOLGE zustand|AUSSPARUNG anlass=stadt" | tail -n 5 | cut -c1-300 | sed "s/^/GESAMT_ZEILE ${g}_${r}_stadt: /"
  fi
  stoppe_strom
  drehen 0
done
adb shell wm size reset; adb shell wm density reset
echo "GESAMT_ENDE spiele_emulator"
