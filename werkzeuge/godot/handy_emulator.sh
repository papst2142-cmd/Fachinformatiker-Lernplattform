#!/bin/bash
# A 1.68.2 (Weisungen EE-W49/EE-W49a, Ursache Meldung EE-34a Abschnitt 4): Waechter "Handy wie die alte App" am echten Android-Bild.
# Bis A 1.68.1 lief das eine Programm am Handy fest quer und im Vollbild (project.godot orientation=4, mode.android=3); keine Probe
# pruefte das Handy im Hochformat, alle "Handy"-Bilder waren PC-Fenster. Diese Probe prueft im Emulator mit eingeschalteter
# Kamera-Aussparung (Overlay "display.cutout.emulation"), je Geraet:
#   s24    (Galaxy S24 Ultra FHD+: 1080 x 2340, 450 dpi = 384 x 832 Punkte, Handy)
#   lenovo (Lenovo TB311FU: 800 x 1280, 213 dpi, Tablet)
# Gruen, wenn
#   - Startbildschirm: Handy hochkant (Bildschirmfoto hoeher als breit), Tablet quer; Zeile "GERAET bereich=lernen tablet=nein|ja
#     leisten=an"; Waechter "AUSSPARUNG anlass=start schnitt=0" (kein Teil der Oberflaeche unter Aussparung oder sichtbarer Leiste),
#   - Handy gedreht (user_rotation 1): die Lernplattform dreht mit (Bild quer) und bleibt frei (schnitt=0); zurueck hoch,
#   - Stadt: quer (Bild breiter als hoch), Zeile "GERAET bereich=spiel ... leisten=aus"; Zurueck-Taste: wieder wie vorher
#     (Handy hoch, Tablet quer), "AUSSPARUNG anlass=rueckweg schnitt=0", derselbe Prozess (keine neue pid),
#   - jede Lernseite (--seite <id>): "AUSSPARUNG anlass=seite=<id> schnitt=0", Handy hoch; mit --ueberspringen (A 1.68.3) wie die
#     Probe der alten App nach "Ueberspringen" der Frage "Deine Ausbildung" (Startseite mit der Karte "Fachrichtung wählen"),
#   - Suche (A 1.68.3): Lupe antippen wie ein Mensch, Bildschirmtastatur offen (Godot-Zeile und Android mInputShown=true), ohne
#     Hardware-Tastatur wie am echten Geraet (Emulator-Tastatur abgenommen, Konfiguration "nokeys"; Gegenprobe mit Tastatur),
#   - Gegenproben (Handy): --ausrichtung-gegenprobe (Lernplattform fest quer wie bis A 1.68.1) muss als quer erkannt werden,
#     --aussparung-gegenprobe (Vollbild ohne sicheren Rand wie bis A 1.68.1) muss schnitt>0 melden.
# Mit <alt.apk> (alte App A 1.67.x/1.68.0, Avalonia, Probe-Build) zusaetzlich die Bilder alt je Seite (Start mit --es alt_seite <id>,
# Zeile "ALTSEITE bereit <id>") fuer die Bildpaare alt | neu; kein Tor, nur Beleg.
# Bilder: <aus>/<geraet>_<neu|alt>_<seite>.png; jede Zeile FEHLER: steht am Ende noch einmal, Rueckgabe 1 bei einem Fehler.
# Lehren Lauf 52513240831 (erster Lauf am Geraet): (1) Proben-Schalter wirken nur zusammen mit --lernstart (ohne ihn gibt
# StartSzene.LernStartBleibt bei Benutzer-Argumenten an die Stadt weiter: alle Seiten "nicht bereit", Gegenproben ohne Zeile);
# (2) wm size wird auf das Dreifache der laengsten Seite des Abbilds begrenzt (Haut 320x640 -> hoechstens 1920): der Emulator
# startet darum mit -skin 1080x2340, die Groesse wird nach dem Setzen geprueft; (3) gedreht wird ueber "wm user-rotation lock",
# die alte App wird auf dem S24 genauso gedreht (Bezug: was die alte App im selben Emulator tut).
#   handy_emulator.sh <neu.apk> <neu-paket> <aus> [<alt.apk> <alt-paket>]
set -uo pipefail
apk=$1; pkg=$2; aus=$3; alt_apk=${4:-}; alt_pkg=${5:-}
mkdir -p "$aus"
FEHLER=()
fehler() { echo "FEHLER: $1"; FEHLER+=("$1"); }
SEITEN="dashboard pruefung learn mehr teil1 b1 b2 wiso teil2 cards quiz notebook calc progress ap1scenarios scenarios testproject abschluss help search settings"

adb install -r "$apk" > "$aus/install.txt" 2>&1; cat "$aus/install.txt"
grep -q "^Success" "$aus/install.txt" || { echo "FEHLER: APK nicht installiert"; exit 1; }
akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$pkg" | tail -n 1 | tr -d '\r')
echo "Start-Activity neu: $akt"
if [ -n "$alt_apk" ]; then
  adb install -r "$alt_apk" > "$aus/install_alt.txt" 2>&1; cat "$aus/install_alt.txt"
  alt_akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$alt_pkg" | tail -n 1 | tr -d '\r')
  echo "Start-Activity alt: $alt_akt"
fi
# wie Nicos S24: Navigationsleiste mit drei Knoepfen; kein Vollbild-Hinweis; Kamera-Loch (Punch-hole) wie das S24 Ultra
adb shell cmd overlay enable com.android.internal.systemui.navbar.threebutton > /dev/null 2>&1 || true
adb shell settings put secure immersive_mode_confirmations confirmed > /dev/null 2>&1 || true
echo "== Aussparungen im Abbild:"; adb shell cmd overlay list | tr -d '\r' | grep -i cutout
loch=""
for o in com.android.internal.display.cutout.emulation.hole com.android.internal.display.cutout.emulation.emu01 com.android.internal.display.cutout.emulation.corner; do
  if adb shell cmd overlay list | tr -d '\r' | grep -q "$o"; then loch=$o; break; fi
done
[ -n "$loch" ] || fehler "keine Aussparung im Emulator-Abbild (cmd overlay list)"
adb shell cmd overlay enable-exclusive --category "$loch" > /dev/null 2>&1 || adb shell cmd overlay enable "$loch" > /dev/null 2>&1 || true
echo "== Aussparung: $loch"
adb shell settings put system accelerometer_rotation 0 > /dev/null 2>&1 || true
adb shell settings put system user_rotation 0 > /dev/null 2>&1 || true
# drehen: <0|1>; wm user-rotation lock (Android 11+) wirkt sofort auf die Anzeige, settings nur als Ersatz
drehen() { adb shell wm user-rotation lock "$1" > /dev/null 2>&1 || adb shell settings put system user_rotation "$1" > /dev/null 2>&1; }
adb logcat -G 16M > /dev/null 2>&1 || true
# EE-W50a Fund 2 (Ursache belegt in Lauf 52644829830): das Emulator-Abbild hat eine eingebaute PC-Tastatur ("AT Translated Set 2
# keyboard", Klassen KEYBOARD|ALPHAKEY). Android meldet darum eine Hardware-Tastatur (Konfiguration "qwerty" statt "nokeys"), und
# Godot 4.8 oeffnet dann keine Bildschirmtastatur (GodotEditText.showKeyboard: "if (hasHardwareKeyboard()) return"). Ein Handy
# oder Tablet ohne angesteckte Tastatur (S24, Lenovo TB311FU) meldet "nokeys". Die Probe nimmt die Emulator-Tastatur darum vom
# Treiber ab (adb root, atkbd unbind) und prueft wie am echten Geraet; die Gegenprobe in F) haengt sie wieder an (Godot: keine
# Bildschirmtastatur, wie verlangt rot).
konfig_tastatur() { adb shell am get-config 2>/dev/null | tr -d '\r' | grep -m1 -oE -- "-keys(exposed|hidden|soft)-(nokeys|qwerty|12key)" || echo "-unbekannt"; }
emu_tastatur() {   # emu_tastatur <an|aus>
  local d
  for d in $emu_serio; do
    if [ "$1" = aus ]; then adb shell "echo -n $d > /sys/bus/serio/drivers/atkbd/unbind" > /dev/null 2>&1
    else adb shell "echo -n $d > /sys/bus/serio/drivers/atkbd/bind" > /dev/null 2>&1; fi
  done
  sleep 3
  echo "TASTATUR emulator $1: geraete_alphakey=$(adb shell dumpsys input | tr -d '\r' | grep -c 'ALPHAKEY' || true) konfig$(konfig_tastatur)"
}
echo "== Tastatur vorher: konfig$(konfig_tastatur)"
adb root > /dev/null 2>&1; sleep 3; adb wait-for-device
emu_serio=$(adb shell ls /sys/bus/serio/drivers/atkbd/ 2>/dev/null | tr -d '\r' | tr ' ' '\n' | grep -E '^serio[0-9]+$' | tr '\n' ' ')
echo "== Emulator-Tastatur am Treiber atkbd: ${emu_serio:-keine}"
emu_tastatur aus
konfig_tastatur | grep -q -- "-nokeys$" || fehler "Emulator meldet nach dem Abnehmen der Tastatur weiter eine Hardware-Tastatur (konfig$(konfig_tastatur))"

strom="$aus/strom.txt"
starte_strom() { adb logcat -c; adb logcat -v brief godot:I ALTSEITE:I '*:S' > "$strom" 2>/dev/null & strom_pid=$!; }
stoppe_strom() { kill "$strom_pid" 2>/dev/null; wait "$strom_pid" 2>/dev/null; }
log() { tr -d '\r' < "$strom" 2>/dev/null; }
zahl() { log | grep -c -- "$1" || true; }
warten() { local s=$SECONDS; until [ "$(zahl "$1")" -ge "${3:-1}" ]; do [ $((SECONDS - s)) -ge "$2" ] && return 1; sleep 1; done; }
letzte() { log | grep -- "$1" | tail -n 1; }
# Bildschirmfoto; Ausgabe "hoch" oder "quer" aus der Groesse des PNG (Bytes 16-23: Breite, Hoehe)
foto() {
  adb exec-out screencap -p > "$1" 2>/dev/null
  python3 -I -c "import struct,sys; d=open(sys.argv[1],'rb').read(24); b,h=struct.unpack('>II',d[16:24]); print('hoch' if h>b else 'quer', b, h)" "$1" 2>/dev/null || echo "fehlt 0 0"
}
neu_start() {
  adb shell am force-stop "$pkg" > /dev/null 2>&1; sleep 2; starte_strom
  if [ -n "$1" ]; then adb shell am start -n "$akt" --es ee_args "$1" > /dev/null 2>&1; else adb shell am start -n "$akt" > /dev/null 2>&1; fi
}
pruef_zeile() {   # pruef_zeile <name> <zeile> <hoch soll: ja|nein>
  local z=$2
  echo "$1: ${z:0:400}"
  [ -n "$z" ] || { fehler "$1: keine Zeile AUSSPARUNG"; return; }
  echo "$z" | grep -q " schnitt=0 " || fehler "$1: Teile unter Aussparung/Leiste: $(echo "$z" | grep -oE 'schnitt=[0-9]+|fund=[^ ]+' | tr '\n' ' ')"
  echo "$z" | grep -q " hoch=$3 " || fehler "$1: hoch soll $3: $(echo "$z" | grep -oE 'hoch=[a-z]+')"
}

for g in s24 lenovo; do
  case $g in s24) groesse=1080x2340; dichte=450; soll_hoch=ja; tab=nein ;; lenovo) groesse=800x1280; dichte=213; soll_hoch=nein; tab=ja ;; esac
  adb shell wm size "$groesse"; adb shell wm density "$dichte"; sleep 4
  echo "== Geraet $g: $(adb shell wm size | tr -d '\r' | tr '\n' ' '), $(adb shell wm density | tr -d '\r' | tail -n 1)"
  adb shell wm size | tr -d '\r' | tail -n 1 | grep -q ": $groesse\$" || fehler "$g: Bildschirmgroesse nicht $groesse gesetzt (wm size begrenzt?)"
  soll_bild=$([ "$soll_hoch" = ja ] && echo hoch || echo quer)

  # A) Startbildschirm
  neu_start ""
  warten "STARTSEITE bereit" 180 || fehler "$g: Startbildschirm nicht erreicht"
  sleep 1; set -- $(foto "$aus/${g}_neu_start.png"); echo "$g start: Bild $*"
  [ "$1" = "$soll_bild" ] || fehler "$g Start: Bild $1, soll $soll_bild"
  letzte "GERAET bereich=lernen" | sed 's/^/  /'
  letzte "GERAET bereich=lernen" | grep -q "tablet=$tab .*leisten=an" || fehler "$g: GERAET-Zeile ohne tablet=$tab/leisten=an"
  pruef_zeile "$g start" "$(letzte 'AUSSPARUNG anlass=start ')" "$soll_hoch"
  if [ "$g" = s24 ]; then
    # Handy gedreht: die Lernplattform dreht mit wie die alte App (Unspecified folgt der Drehung des Geraets)
    vorher=$(zahl "AUSSPARUNG anlass=nachgefuehrt")
    drehen 1; sleep 5
    warten "AUSSPARUNG anlass=nachgefuehrt" 20 $((vorher + 1)) || true
    set -- $(foto "$aus/${g}_neu_start_quer.png"); echo "$g gedreht: Bild $*"
    [ "$1" = quer ] || fehler "$g gedreht: Lernplattform dreht nicht mit (Bild $1)"
    pruef_zeile "$g gedreht" "$(letzte 'AUSSPARUNG anlass=nachgefuehrt')" nein
    drehen 0; sleep 5
  fi
  stoppe_strom

  # B) Stadt quer, Rueckweg wie vorher, ein Prozess
  neu_start "--lernstart,--stadt-runden,1,--rueckweg-warten,6"
  if warten "LADEFOLGE fertig\|LADEFOLGE menue_gezeichnet" 600; then
    sleep 4; pid=$(adb shell pidof "$pkg" | tr -d '\r')
    set -- $(foto "$aus/${g}_neu_stadt.png"); echo "$g Stadt: Bild $*"
    [ "$1" = quer ] || fehler "$g Stadt: Bild $1, soll quer"
    letzte "GERAET bereich=spiel" | grep -q "leisten=aus" || fehler "$g Stadt: keine Zeile GERAET bereich=spiel ... leisten=aus"
    adb shell input keyevent 4
    if warten "LERNPROBE rueckweg bereit" 120; then
      set -- $(foto "$aus/${g}_neu_rueckweg.png"); echo "$g Rueckweg: Bild $*"
      [ "$1" = "$soll_bild" ] || fehler "$g Rueckweg: Bild $1, soll $soll_bild"
      pruef_zeile "$g rueckweg" "$(letzte 'AUSSPARUNG anlass=rueckweg')" "$soll_hoch"
      [ "$(adb shell pidof "$pkg" | tr -d '\r')" = "$pid" ] || fehler "$g Rueckweg: anderer Prozess (Neustart statt Wechsel)"
    else
      fehler "$g: Rueckweg aus der Stadt nicht erreicht"
    fi
  else
    fehler "$g: Stadt nicht geladen"
  fi
  stoppe_strom

  # C) jede Lernseite
  for s in $SEITEN; do
    neu_start "--lernstart,--seite,$s,--ueberspringen"
    if warten "SEITENPROBE bereit $s" 120; then
      set -- $(foto "$aus/${g}_neu_${s}.png")
      [ "$1" = "$soll_bild" ] || fehler "$g Seite $s: Bild $1, soll $soll_bild"
      pruef_zeile "$g seite $s" "$(letzte "AUSSPARUNG anlass=seite=$s ")" "$soll_hoch"
      # A 1.68.3 (EE-W50 Punkt 3): am Handy stehen die Brotkrumen in der alten App auf jeder Seite neben dem Logo (lange Teile wie
      # "ABSCHLUSSPRÜFUNG FISI" brechen dort um); bis A 1.68.2 rutschten sie bei AP1/AP2/Bereichen unter die Zeile
      if [ "$g" = s24 ]; then
        k=$(letzte "SEITENPROBE krumen $s "); echo "  $k"
        echo "$k" | grep -q "lage=neben" || fehler "$g Seite $s: Brotkrumen nicht neben dem Logo wie in der alten App (${k:-keine Zeile})"
      fi
      # EE-W50a Fund 3: Wegweiser, Lupe und X stehen wie in der alten App rechts (Abstand zum rechten Rand = fester Rand 6)
      # EE-W50a Fund 4a: die Unterschrift eines Kartenkopfs ist nie breiter als die 2/5-Spalte der alten App (sonst bricht sie anders
      # um, bis A 1.68.2 "bewertete Aufgaben, Tagesziel als | Linie"); die Waisen der Zeile nur zur Auskunft
      k=$(letzte "SEITENPROBE unter $s "); echo "  $k"
      echo "$k" | grep -q " zu_breit=0 " || fehler "$g Seite $s: Unterschrift breiter als in der alten App (${k:-keine Zeile})"
      # EE-W50a Fund 4b: Fortschritt am Tablet (quer) drei Kacheln in einer Reihe wie die alte App, am Handy untereinander
      if [ "$s" = progress ]; then
        k=$(letzte "SEITENPROBE raster progress "); echo "  $k"
        soll=$([ "$g" = lenovo ] && echo 3 || echo 1)
        echo "$k" | grep -q " spalten=$soll\b" || fehler "$g Fortschritt: Kacheln nicht $soll nebeneinander wie alt (${k:-keine Zeile})"
      fi
      # EE-W50a Fund 6: hinter der Oberflaeche die Farbe bg (bis A 1.68.2 Godots Grau: heller Strich unter der Kopfleiste am S24)
      k=$(letzte "SEITENPROBE grund $s ")
      echo "$k" | grep -q " gleich=ja" || fehler "$g Seite $s: Loeschfarbe nicht bg (${k:-keine Zeile})"
      # EE-W50a Fund 5: am Tablet zeigt die Seitenleiste den aktiven Eintrag ganz (alt: BringIntoView), und alle Eintraege des Core
      # (wie die alte App) sind da
      if [ "$g" = lenovo ]; then
        k=$(letzte "SEITENPROBE leiste $s "); echo "  $k"
        echo "$k" | grep -qE " sichtbar=(ja|fest) " && echo "$k" | grep -q " fehlt=-" \
          || fehler "$g Seite $s: Seitenleiste zeigt den aktiven Eintrag nicht oder Eintraege fehlen (${k:-keine Zeile})"
      fi
      k=$(letzte "SEITENPROBE krumen $s ")
      echo "$k" | grep -q " symbole_rechts=6\b" || fehler "$g Seite $s: Kopf-Symbole nicht rechts wie in der alten App (${k:-keine Zeile})"
    else
      fehler "$g: Seite $s nicht bereit"; log | grep -E "SEITENPROBE|FEHLER|Exception" | tail -n 5
    fi
    stoppe_strom
  done

  # F) A 1.68.3 (Weisung EE-W50 Punkt 2): Suche wie ein Mensch - Startseite, Lupe antippen (adb input tap in die Mitte der Lupe,
  # Lage aus der Zeile "LUPE knopf x y b h ... lage x y", lage = Fensterlage auf dem Bildschirm aus dem Plugin, S24 0 136 unter der
  # Statusleiste; Lauf 52633285943 tippte mit lage 0 0 in die Statusleiste, darum ging die Suche nie auf); die alte App oeffnet dabei die Bildschirmtastatur, die neue muss es auch
  # (Tor: Zeile "SUCHE nach_lupe Tastatur: Hoehe >0" UND Android meldet die Tastatur offen, dumpsys input_method mInputShown=true)
  tastatur_offen() { adb shell dumpsys input_method | tr -d '\r' | grep -oE "mInputShown=[a-z]+" | head -n 1; }
  # Gegenprobe Fund 2 (nur Handy): mit angehaengter Emulator-Tastatur meldet Godot hw_tastatur ja und zeigt keine Bildschirmtastatur
  if [ "$g" = s24 ]; then
    emu_tastatur an
    neu_start "--lernstart,--seite,dashboard,--lupe,--ueberspringen"
    if warten "LUPE knopf" 150; then
      z=$(letzte "LUPE knopf")
      set -- $(echo "$z" | sed -E 's/.*knopf ([0-9]+) ([0-9]+) ([0-9]+) ([0-9]+) fenster [0-9]+ [0-9]+ lage (-?[0-9]+) (-?[0-9]+).*/\1 \2 \3 \4 \5 \6/')
      adb shell input tap "$(( $1 + $3 / 2 + $5 ))" "$(( $2 + $4 / 2 + $6 ))"
      if warten "SUCHE nach_lupe" 120; then
        z=$(letzte "SUCHE nach_lupe"); echo "$g gegenprobe tastatur: ${z:0:300}; Android $(tastatur_offen)"
        echo "$z" | grep -q "hw_tastatur ja" && echo "$z" | grep -q "Hoehe 0 px" && echo "$g gegenprobe tastatur: rot wie verlangt" \
          || fehler "$g Gegenprobe Tastatur: mit Emulator-Tastatur nicht hw_tastatur ja / Hoehe 0 (${z:0:220})"
      else
        fehler "$g Gegenprobe Tastatur: keine Suche"
      fi
    else
      fehler "$g Gegenprobe Tastatur: Lupe nicht genannt"
    fi
    stoppe_strom; adb shell am force-stop "$pkg" > /dev/null 2>&1
    emu_tastatur aus
  fi
  neu_start "--lernstart,--seite,dashboard,--lupe,--ueberspringen"
  if warten "LUPE knopf" 150; then
    z=$(letzte "LUPE knopf"); echo "$g $z"
    set -- $(echo "$z" | sed -E 's/.*knopf ([0-9]+) ([0-9]+) ([0-9]+) ([0-9]+) fenster [0-9]+ [0-9]+ lage (-?[0-9]+) (-?[0-9]+).*/\1 \2 \3 \4 \5 \6/')
    lupe_x=$(( $1 + $3 / 2 + $5 )); lupe_y=$(( $2 + $4 / 2 + $6 ))
    echo "$g: tippe Lupe bei $lupe_x $lupe_y"
    adb shell input tap "$lupe_x" "$lupe_y"
    if warten "SUCHE nach_lupe" 120; then
      z=$(letzte "SUCHE nach_lupe"); echo "$g $z"
      ime=$(tastatur_offen); echo "$g Android: $ime"
      foto "$aus/${g}_neu_suche_lupe.png" > /dev/null
      echo "$z" | grep -qE "Hoehe [1-9]" && echo "$z" | grep -q "hw_tastatur nein" && [ "$ime" = "mInputShown=true" ] \
        || fehler "$g Suche: nach dem Antippen der Lupe keine Bildschirmtastatur (${z:0:220}; $ime)"
      echo "$z" | grep -qE "Hoehe [1-9]" || { warten "SUCHE diagnose" 20 || true; letzte "SUCHE diagnose" | sed 's/^/  /'; }
      # Ursachensuche Fund 2: welche Tastaturen meldet Android (Godot zeigt bei Hardware-Tastatur keine Bildschirmtastatur)
      echo "$z" | grep -qE "Hoehe [1-9]" || { adb shell dumpsys input | tr -d '\r' | grep -iE "^ +[0-9]+: |Keyboard|External" | head -n 40 | sed 's/^/  input: /';
        adb shell getprop | tr -d '\r' | grep -iE "keyboard|qemu.hw" | sed 's/^/  prop: /'; adb shell dumpsys input_method | tr -d '\r' | grep -iE "mShowRequested|mShowExplicit|mShowForced|HardKeyboard|mInputShown" | sed 's/^/  ime: /'; }
    else
      fehler "$g Suche: nach dem Antippen der Lupe keine Suche"; log | grep -E "LUPE|SUCHE|SEITEN|Exception" | tail -n 5
    fi
  else
    fehler "$g: Lupe nicht genannt"
  fi
  stoppe_strom
  if [ -n "$alt_apk" ]; then
    # Bezug: dieselbe Lage in der alten App antippen (gleicher Aufbau 1:1), Bild und Zustand der Tastatur
    [ "$g" = lenovo ] && { drehen 1; sleep 3; }
    adb shell am force-stop "$alt_pkg" > /dev/null 2>&1; sleep 2; starte_strom
    adb shell am start -n "$alt_akt" --es alt_seite dashboard > /dev/null 2>&1
    if warten "ALTSEITE bereit dashboard" 150; then
      sleep 2; adb shell input tap "${lupe_x:-0}" "${lupe_y:-0}"; sleep 6
      echo "$g alt Suche nach Lupe: Android $(tastatur_offen)"; foto "$aus/${g}_alt_suche_lupe.png" > /dev/null
    fi
    stoppe_strom; adb shell am force-stop "$alt_pkg" > /dev/null 2>&1
    [ "$g" = lenovo ] && { drehen 0; sleep 3; }
  fi

  # D) Gegenproben (nur Handy): der Stand bis A 1.68.1 muss rot sein
  if [ "$g" = s24 ]; then
    neu_start "--lernstart,--ausrichtung-gegenprobe"
    warten "STARTSEITE bereit" 180 || true; sleep 2
    set -- $(foto "$aus/${g}_gegenprobe_ausrichtung.png")
    z=$(letzte 'AUSSPARUNG anlass=start ')
    if [ "$1" = quer ] && echo "$z" | grep -q " hoch=nein "; then echo "GEGENPROBE ausrichtung: quer erkannt (rot wie verlangt)"; else fehler "Gegenprobe ausrichtung nicht erkannt (Bild $1, ${z:0:120})"; fi
    stoppe_strom
    neu_start "--lernstart,--aussparung-gegenprobe"
    warten "STARTSEITE bereit" 180 || true; sleep 2
    foto "$aus/${g}_gegenprobe_aussparung.png" > /dev/null
    z=$(letzte 'AUSSPARUNG anlass=start ')
    echo "Gegenprobe aussparung: ${z:0:600}"
    if echo "$z" | grep -qE " schnitt=[1-9]"; then echo "GEGENPROBE aussparung: Teile unter der Aussparung erkannt (rot wie verlangt)"; else fehler "Gegenprobe aussparung nicht erkannt"; fi
    stoppe_strom
    # EE-W50a Fund 3: Brotkrumen unter der Zeile (Schrift extra gross) - die Symbole bleiben rechts; Gegenprobe ohne Fueller (Stand
    # A 1.68.2) muss rot sein
    for gp in "" ",--kopf-fueller-aus"; do
      neu_start "--lernstart,--seite,wiso,--ueberspringen,--schrift,extra_gross$gp"
      warten "SEITENPROBE bereit wiso" 120 || true
      k=$(letzte "SEITENPROBE krumen wiso "); echo "Probe Kopf gross${gp}: $k"
      if [ -z "$gp" ]; then
        echo "$k" | grep -q "lage=unten symbole_rechts=6\b" || fehler "$g Kopf gross: Symbole nicht rechts (${k:-keine Zeile})"
      elif echo "$k" | grep -qE "symbole_rechts=([0-57-9]|[0-9]{2,})"; then echo "GEGENPROBE kopf: Symbole links erkannt (rot wie verlangt)"
      else fehler "Gegenprobe kopf nicht erkannt (${k:-keine Zeile})"; fi
      stoppe_strom
    done
    # EE-W50a Fund 4b: Gegenprobe Rand fest neben der Scrollleiste (Stand A 1.68.2) laeuft am Tablet (unten, Geraet lenovo)
    # EE-W50a Fund 4a: Gegenprobe Unterschrift mit dem ganzen Rest (Stand A 1.68.2) muss auf dem Fortschritt rot sein
    neu_start "--lernstart,--seite,progress,--ueberspringen,--unter-alt"
    warten "SEITENPROBE bereit progress" 120 || true
    k=$(letzte "SEITENPROBE unter progress "); echo "Gegenprobe unter: $k"
    if echo "$k" | grep -qE " zu_breit=[1-9]"; then echo "GEGENPROBE unter: zu breite Unterschrift erkannt (rot wie verlangt)"; else fehler "Gegenprobe unter nicht erkannt (${k:-keine Zeile})"; fi
    stoppe_strom
  fi
  if [ "$g" = lenovo ]; then
    neu_start "--lernstart,--seite,progress,--ueberspringen,--leiste-alt"
    warten "SEITENPROBE bereit progress" 120 || true
    k=$(letzte "SEITENPROBE raster progress "); echo "Gegenprobe leiste: $k"
    if echo "$k" | grep -q " spalten=2\b"; then echo "GEGENPROBE leiste: zwei Kacheln je Reihe erkannt (rot wie verlangt)"; else fehler "Gegenprobe leiste nicht erkannt (${k:-keine Zeile})"; fi
    stoppe_strom
    # EE-W50a Fund 5: Gegenprobe Seitenleiste ohne Mitrollen (Stand A 1.68.2) muss bei Mehr rot sein
    neu_start "--lernstart,--seite,mehr,--ueberspringen,--leiste-oben"
    warten "SEITENPROBE bereit mehr" 120 || true
    k=$(letzte "SEITENPROBE leiste mehr "); echo "Gegenprobe leiste oben: $k"
    if echo "$k" | grep -q " sichtbar=nein "; then echo "GEGENPROBE leiste oben: aktiver Eintrag unsichtbar erkannt (rot wie verlangt)"; else fehler "Gegenprobe leiste oben nicht erkannt (${k:-keine Zeile})"; fi
    stoppe_strom
  fi
  adb shell am force-stop "$pkg" > /dev/null 2>&1

  # E) alte App (nur Bilder fuer alt | neu); Tablet quer gehalten wie bei Nico
  if [ -n "$alt_apk" ]; then
    [ "$g" = lenovo ] && { drehen 1; sleep 3; }
    for s in start $SEITEN; do
      adb shell am force-stop "$alt_pkg" > /dev/null 2>&1; sleep 2; starte_strom
      ziel=$s; [ "$s" = start ] && ziel=dashboard
      adb shell am start -n "$alt_akt" --es alt_seite "$ziel" > /dev/null 2>&1
      if warten "ALTSEITE bereit $ziel" 150; then
        set -- $(foto "$aus/${g}_alt_${s}.png"); echo "$g alt $s: Bild $*"
      else
        echo "HINWEIS: alte App Seite $s nicht bereit"; foto "$aus/${g}_alt_${s}_nicht_bereit.png" > /dev/null
      fi
      stoppe_strom
      if [ "$g" = s24 ] && [ "$s" = start ]; then
        # Bezug zur Drehprobe der neuen App: dreht die alte App im selben Emulator mit?
        drehen 1; sleep 5; set -- $(foto "$aus/${g}_alt_start_quer.png"); echo "$g alt gedreht: Bild $*"; drehen 0; sleep 3
      fi
    done
    adb shell am force-stop "$alt_pkg" > /dev/null 2>&1
    drehen 0
  fi
done
adb shell wm size reset; adb shell wm density reset

echo "== Ergebnis Handy-Probe: ${#FEHLER[@]} Fehler"
for f in "${FEHLER[@]}"; do echo "FEHLER: $f"; done
[ "${#FEHLER[@]}" = 0 ] && echo "HANDY-PROBE GRUEN"
[ "${#FEHLER[@]}" = 0 ]
