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
fehler() { echo "FEHLER: $1"; FEHLER+=("$1"); systemfenster; }
# A 1.69.1 (Lauf 53198656082): ein fremdes Systemfenster ("Pixel Launcher isn't responding", ANR des Launchers im Emulator) lag
# ueber der App und nahm jedes Tippen, Wischen und die Zurueck-Taste; alle Finger-Schritte wurden rot, ohne dass die Probe den Grund
# nannte (sichtbar nur im Bild s24_neu_arkade_markiert). Bei jedem Fehler einmal nachsehen: liegt ein ANR-Fenster oben, nennt die Zeile
# "URSACHE systemfenster: ..." es (Fehler bleibt rot, nichts wird geschlossen oder ausgeblendet).
systemfenster() {
  local w; w=$(adb shell dumpsys window windows 2>/dev/null | tr -d '\r' | grep -m1 -oE "Application (Not Responding|Error): [A-Za-z0-9_.]+" || true)
  [ -n "$w" ] && echo "URSACHE systemfenster: $w liegt ueber der App (Tippen/Wischen/Zurueck erreichen die App nicht)"
  return 0
}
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
# EE-W51 Fund 1 (Diagnose, nur Zeilen): wie Android das Fenster zeichnet - Fensterattribute (Flags, Aussparungs-Modus, Format) und
# die Kinder des DecorView (Status-/Navigationsfarbe als eigene Views statusBarBackground/navigationBarBackground mit Rahmen)
fenster_diag() {   # fenster_diag <name> <paket>
  adb shell dumpsys window windows 2>/dev/null | tr -d '\r' | grep -A60 "Window{[0-9a-f]* u0 $2/" | grep -E "mAttrs=|fl=|pfl=|cutout|fitTypes|mFrame=|bhv=|apr=|fmt=" \
    | head -n 12 | sed "s/^ */DIAG $1 fenster: /"
  adb shell dumpsys activity top 2>/dev/null | tr -d '\r' | grep -E "DecorView|statusBarBackground|navigationBarBackground|action_mode_bar_stub|android:id/content|GodotRenderView|GLSurfaceView|SurfaceView|AvaloniaView" \
    | head -n 12 | sed "s/^ */DIAG $1 ansicht: /"
  # Taskleiste (Tablet): sieht der Starter sich als sichtbar (dann zeichnet die Taskleiste keinen eigenen Grund)?
  adb shell dumpsys activity activities 2>/dev/null | tr -d '\r' | grep -A25 "NexusLauncherActivity" | grep -E "mVisibleRequested|visible=|nowVisible|state=" \
    | head -n 4 | sed "s/^ */DIAG $1 starter: /"
  adb shell dumpsys activity service TouchInteractionService 2>/dev/null | tr -d '\r' | grep -iE "inlauncher|bgalpha|backgroundalpha|launcherstate|isresumed|taskbarbg|mstate=" \
    | head -n 10 | sed "s/^ */DIAG $1 taskleiste: /"
  # A 1.68.3 (EE-W51 Fund 1, Lauf 52719764985: alt Alpha 0.0, neu 1.0 bei gleichem mTaskbarBackgroundAlpha 1.00): alle Faktoren des
  # Taskleisten-Grunds (Launcher3 TaskbarDragLayerController: Override, Navbar, Tastatur, Sperre, Benachrichtigung) und der Verstau-Zustand
  adb shell dumpsys activity service TouchInteractionService 2>/dev/null | tr -d '\r' | grep -iE "bg|override|stash|transient|navbar|barmode|transition|sysui" \
    | grep -viE "^ *$" | head -n 40 | sed "s/^ */DIAG $1 taskgrund: /"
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

# EE-W51 Fund 1: Farben der Systemleisten und Raender neu = alt. Je Band der Median (robust gegen Symbole und Uhr): oben (Statusleiste,
# Mitte), unten (Navigations- bzw. Taskleiste, linker Teil ohne Knoepfe), links und rechts (Mitte; quer der Streifen neben der Kamera-
# Aussparung). Gleich = jeder Farbkanal hoechstens 30 auseinander. Ausgabe "LEISTEN <name> gleich=ja|nein oben=... unten=..."
leisten_vergleich() {   # leisten_vergleich <name> <neu.png> <alt.png>
  python3 -I - "$1" "$2" "$3" <<'PY'
import sys
from PIL import Image
name, neu, alt = sys.argv[1:4]
def baender(p):
    im = Image.open(p).convert("RGB"); w, h = im.size
    boxen = {"oben": (int(w*0.3), 1, int(w*0.7), max(2, int(h*0.006))),
             "unten": (int(w*0.02), h - max(3, int(h*0.006)), int(w*0.12), h - 1),
             "links": (1, int(h*0.3), max(2, int(w*0.006)), int(h*0.7))}
    erg = {}
    for k, b in boxen.items():
        c = im.crop(b); px = [c.getpixel((x, y)) for y in range(c.height) for x in range(c.width)]
        erg[k] = tuple(sorted(c[i] for c in px)[len(px)//2] for i in range(3))
    return erg, (w, h)
a, ga = baender(neu); b, gb = baender(alt)
gleich = ga == gb and all(max(abs(x - y) for x, y in zip(a[k], b[k])) <= 30 for k in a)
print("LEISTEN %s gleich=%s groesse=%dx%d|%dx%d " % (name, "ja" if gleich else "nein", ga[0], ga[1], gb[0], gb[1])
      + " ".join("%s=%02x%02x%02x|%02x%02x%02x" % ((k,) + a[k] + b[k]) for k in a))
PY
}
# EE-W51 Fund 2: Band direkt ueber der Bildschirmtastatur neu = alt (alt: die untere Leiste liegt unter der Tastatur). Oberkante der
# Tastatur im alten Bild: erste Zeile ab 5 % der Hoehe, in der mindestens 18 von 20 Stellen (10 % bis 90 % der Breite) hell sind
# (Tastaturgrund und Tasten); Band = 6 % der Hoehe darueber.
# Anteil der Bildpunkte, die sich um mehr als 40 unterscheiden; gleich bis 2 %. Ausgabe "UEBER_TASTATUR <name> gleich=ja|nein ..."
tastatur_vergleich() {   # tastatur_vergleich <name> <neu.png> <alt.png>
  python3 -I - "$1" "$2" "$3" <<'PY'
import sys
from PIL import Image
name, neu, alt = sys.argv[1:4]
a = Image.open(neu).convert("RGB"); b = Image.open(alt).convert("RGB")
if a.size != b.size:
    print("UEBER_TASTATUR %s gleich=nein groesse_ungleich" % name); sys.exit()
w, h = b.size
oben = None
for y in range(int(h*0.05), h):
    hell = sum(1 for i in range(20) if min(b.getpixel((int(w*(0.1 + 0.8*i/19)), y))) >= 200)
    if hell >= 18:
        oben = y; break
if oben is None:
    print("UEBER_TASTATUR %s gleich=nein keine_tastatur_im_alten_bild" % name); sys.exit()
box = (int(w*0.03), max(0, oben - int(h*0.06)), int(w*0.97), oben - 4)
ca, cb = a.crop(box), b.crop(box)
pa = [ca.getpixel((x, y)) for y in range(ca.height) for x in range(ca.width)]
pb = [cb.getpixel((x, y)) for y in range(cb.height) for x in range(cb.width)]
anders = sum(1 for x, y in zip(pa, pb) if max(abs(i - j) for i, j in zip(x, y)) > 40)
anteil = 100.0 * anders / max(1, len(pa))
print("UEBER_TASTATUR %s gleich=%s tastatur_oben=%d band=%d..%d anders=%.2f%%" % (name, "ja" if anteil <= 2.0 else "nein", oben, box[1], box[3], anteil))
PY
}
# A 1.69.0 (EE-W60 H): Kamera-Aussparung (Feld aussparung= der Zeile, rot) und Bildflaeche der App (ansicht=, gruen) ins Bild zeichnen
markieren() {   # markieren <bild.png> <ziel.png> <AUSSPARUNG-zeile>
  python3 -I - "$1" "$2" "$3" <<'PY'
import sys
from PIL import Image, ImageDraw
quelle, ziel, zeile = sys.argv[1:4]
werte = dict(t.split("=", 1) for t in zeile.split() if "=" in t)
def rechtecke(w):
    aus = []
    for r in (w or "").split(";"):
        z = r.split(",")
        if len(z) == 4:
            try: aus.append([float(x) for x in z])
            except ValueError: pass
    return aus
im = Image.open(quelle).convert("RGB"); d = ImageDraw.Draw(im)
for x, y, b, h in rechtecke(werte.get("ansicht")):
    d.rectangle([x, y, x + b - 1, y + h - 1], outline=(0, 220, 0), width=4)
loecher = rechtecke(werte.get("aussparung"))
for x, y, b, h in loecher:
    d.rectangle([x, y, x + b - 1, y + h - 1], outline=(255, 0, 0), width=5)
im.save(ziel)
print("MARKIERT %s aussparung=%s ansicht=%s" % (ziel, werte.get("aussparung", "-"), werte.get("ansicht", "-")))
# Artefakte sind fuer CC nicht ladbar: verkleinert (480 breit, JPEG) als eine Zeile ins Job-Log, Beleg fuer die Meldung
import base64, io
k = im.copy(); k.thumbnail((480, 1040))
puffer = io.BytesIO(); k.save(puffer, "JPEG", quality=80)
print("MARKIERT_BILD %s %s" % (ziel.rsplit("/", 1)[-1], base64.b64encode(puffer.getvalue()).decode("ascii")))
PY
}
# Lupe wie ein Mensch antippen (Zeile "LUPE knopf ... lage x y"); setzt lupe_x, lupe_y und z (Zeile "SUCHE nach_lupe ...")
lupe_tippen() {   # lupe_tippen <zusatz-args> ; Rueckgabe 1 ohne Lupe oder ohne Suche
  z=""
  neu_start "--lernstart,--seite,dashboard,--lupe,--ueberspringen$1"
  warten "LUPE knopf" 150 || return 1
  local k; k=$(letzte "LUPE knopf"); echo "$g $k"
  set -- $(echo "$k" | sed -E 's/.*knopf ([0-9]+) ([0-9]+) ([0-9]+) ([0-9]+) fenster [0-9]+ [0-9]+ lage (-?[0-9]+) (-?[0-9]+).*/\1 \2 \3 \4 \5 \6/')
  lupe_x=$(( $1 + $3 / 2 + $5 )); lupe_y=$(( $2 + $4 / 2 + $6 ))
  echo "$g: tippe Lupe bei $lupe_x $lupe_y"
  adb shell input tap "$lupe_x" "$lupe_y"
  warten "SUCHE nach_lupe" 120 || return 1
  z=$(letzte "SUCHE nach_lupe")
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
  fenster_diag "$g-neu-start" "$pkg"
  [ "$1" = "$soll_bild" ] || fehler "$g Start: Bild $1, soll $soll_bild"
  letzte "GERAET bereich=lernen" | sed 's/^/  /'
  letzte "GERAET bereich=lernen" | grep -q "tablet=$tab .*leisten=an" || fehler "$g: GERAET-Zeile ohne tablet=$tab/leisten=an"
  pruef_zeile "$g start" "$(letzte 'AUSSPARUNG anlass=start ')" "$soll_hoch"
  # EE-W51 Fund 1: die Lernplattform ist durchscheinend wie die Activity der alten App (Android 12+)
  k=$(letzte "LEISTEN durchscheinend"); echo "  $k"
  echo "$k" | grep -q "durchscheinend=ja umgestellt=ja navigation=#FF000000 status=#FF000000 hintergrund=leisten format=-1" || fehler "$g: Fenster nicht durchscheinend wie die alte App (Grund Leisten schwarz und Rest weiss, Navigation schwarz) (${k:-keine Zeile LEISTEN})"
  if [ "$g" = s24 ]; then
    # Handy gedreht: die Lernplattform dreht mit wie die alte App (Unspecified folgt der Drehung des Geraets)
    vorher=$(zahl "AUSSPARUNG anlass=nachgefuehrt")
    drehen 1; sleep 5
    warten "AUSSPARUNG anlass=nachgefuehrt" 20 $((vorher + 1)) || true
    set -- $(foto "$aus/${g}_neu_start_quer.png"); echo "$g gedreht: Bild $*"
    fenster_diag "$g-neu-quer" "$pkg"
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

  # H) A 1.69.0 (Weisung EE-W60 H, Lehre 21 aus EE-W49): die Arkade-Liste (Startuebersicht > "Arkade") mit Kamera-Aussparung. Tor wie
  # bei den Lernseiten: "AUSSPARUNG anlass=arkade schnitt=0" (Kopfzeile "Arkade", "Zurueck" und jede Karte nie unter Aussparung oder
  # Leiste), Handy hoch. Beleg: Bild mit eingezeichneter Aussparung (rot) und Bildflaeche der App (gruen), <geraet>_neu_arkade_markiert.png,
  # verkleinert auch als Zeile MARKIERT_BILD (base64) im Job-Log.
  neu_start "--lernstart,--arkade"
  if warten "AUSSPARUNG anlass=arkade " 150; then
    set -- $(foto "$aus/${g}_neu_arkade.png")
    [ "$1" = "$soll_bild" ] || fehler "$g Arkade: Bild $1, soll $soll_bild"
    z=$(letzte "AUSSPARUNG anlass=arkade ")
    pruef_zeile "$g arkade" "$z" "$soll_hoch"
    markieren "$aus/${g}_neu_arkade.png" "$aus/${g}_neu_arkade_markiert.png" "$z" || fehler "$g: Bild der Arkade-Liste nicht markiert (Beleg fehlt)"
  else
    fehler "$g: Arkade-Liste nicht bereit (keine Zeile AUSSPARUNG anlass=arkade)"; log | grep -E "LERNPROBE arkade|FEHLER|Exception" | tail -n 5
  fi
  stoppe_strom
  # Gegenprobe (Handy): ohne sicheren Rand (--aussparung-gegenprobe, Stand bis A 1.68.1) muss der Waechter die Arkade-Liste unter der
  # Aussparung melden (schnitt>0), sonst saehe er den Fehler nicht; Bild ebenso markiert (<geraet>_gegenprobe_arkade_markiert.png)
  if [ "$g" = s24 ]; then
    neu_start "--lernstart,--arkade,--aussparung-gegenprobe"
    if warten "AUSSPARUNG anlass=arkade " 150; then
      foto "$aus/${g}_gegenprobe_arkade.png" > /dev/null
      z=$(letzte "AUSSPARUNG anlass=arkade ")
      echo "Gegenprobe arkade: ${z:0:400}"
      if echo "$z" | grep -qE " schnitt=[1-9]"; then echo "GEGENPROBE arkade: Teile unter der Aussparung erkannt (rot wie verlangt)"
      else fehler "Gegenprobe arkade nicht erkannt (schnitt=0 ohne sicheren Rand)"; fi
      markieren "$aus/${g}_gegenprobe_arkade.png" "$aus/${g}_gegenprobe_arkade_markiert.png" "$z" || fehler "$g: Bild der Arkade-Liste nicht markiert (Beleg fehlt)"
    else
      fehler "$g: Gegenprobe Arkade-Liste nicht bereit"
    fi
    stoppe_strom
  fi

  # G) A 1.68.3 (Weisung EE-W52, Nico 30.12.: "egal wo mit dem Finger hoch oder runter wischen"): Wischen wie ein Mensch. Die neue
  # App nennt einen Knopf mitten im sichtbaren Teil der Seite (Zeile "WISCH ziel <id> knopf|flaeche ... x y b h lage x y"), die Probe
  # zieht mit adb input swipe von dort ein Viertel der Bildschirmhoehe nach oben (350 ms; "richtung runter": nach unten). Tor: "WISCH ergebnis ... gerollt >0
  # ausgeloest nein seite_gleich ja"; danach den Knopf antippen: "WISCH getippt ja" (ein Tippen bleibt ein Tippen). Bis A 1.68.2
  # rollte die Seite nur ueber Text (Godot gibt den Finger an Karten und Knoepfe mit Filter Stop, nur das Fragen-Lernen liess ihn
  # durch, EE-W8). Suche-Ergebnisliste (EE-W52 Punkt 2): "search:such=Subnetz" zeigt die Suche mit Treffern in beiden Apps. Gegenprobe (Handy): --wischen-alt (Stand A 1.68.2) rollt ueber dem Knopf nicht. Videos neu (und mit der alten App
  # alt, gleicher Zug an derselben Stelle) klein fuer das Handy: <geraet>_<neu|alt>_<seite>_wischen.mp4.
  set -- $(foto "$aus/${g}_wisch_groesse.png"); schirm_h=$3; rm -f "$aus/${g}_wisch_groesse.png"
  video_groesse=$([ "$g" = s24 ] && echo 480x1040 || echo 640x400)
  wisch_video() {   # wisch_video <datei> ; im Hintergrund, 6 s
    adb shell rm -f /sdcard/wisch.mp4 > /dev/null 2>&1
    adb shell screenrecord --time-limit 6 --bit-rate 800000 --size "$video_groesse" /sdcard/wisch.mp4 > /dev/null 2>&1 &
    video_pid=$!; sleep 1
  }
  wisch_video_holen() { wait "$video_pid" 2>/dev/null; sleep 1; adb pull /sdcard/wisch.mp4 "$1" > /dev/null 2>&1 || echo "HINWEIS: Video $1 fehlt"; }
  # Suche (Lauf 52752673632: Zug und Tippen kamen in BEIDEN Apps nicht an): das Suchfeld hat den Fokus, die Bildschirmtastatur liegt
  # ueber der Ergebnisliste. Beide Apps schliessen sie vor dem Zug (wie ein Mensch); vor jedem Zug Zeile "WISCH ime <geraet> <app> <seite>
  # mInputShown=..." (Tor: false). Gegenprobe (Handy) ",--tastatur-lassen": Tastatur bleibt offen -> mInputShown=true, nichts rollt.
  ime_zustand() { adb shell dumpsys input_method | tr -d '\r' | grep -oE "mInputShown=[a-z]+" | head -n 1; }
  for gp in "" ",--wischen-alt" ",--tastatur-lassen"; do
    seiten="dashboard learn mehr quiz progress settings search:such=Subnetz"; [ "$gp" = ",--wischen-alt" ] && seiten="dashboard"
    [ "$gp" = ",--tastatur-lassen" ] && seiten="search:such=Subnetz"
    [ -n "$gp" ] && [ "$g" != s24 ] && continue
    for s in $seiten; do
      sd=${s//[:=]/_}   # Dateiname ohne : und = (Artefakte), Suche mit Treffern: search:such=Subnetz (SeitenProbe/alt_seite)
      neu_start "--lernstart,--seite,$s,--ueberspringen,--wischen$gp"
      if ! warten "WISCH ziel $s \|WISCH fehlt $s" 150; then
        fehler "$g Wischen $s$gp: keine Zeile WISCH ziel"; log | grep -E "WISCH|SEITENPROBE|Exception" | tail -n 5; stoppe_strom; continue
      fi
      k=$(letzte "WISCH ziel $s \|WISCH fehlt $s"); echo "$g wischen$gp: $k"
      if echo "$k" | grep -q "WISCH fehlt"; then echo "HINWEIS: $g $s ohne Bildlauf (Inhalt passt ganz)"; stoppe_strom; continue; fi
      set -- $(echo "$k" | sed -E 's/.* (-?[0-9]+) (-?[0-9]+) ([0-9]+) ([0-9]+) lage (-?[0-9]+) (-?[0-9]+) rollen .*/\1 \2 \3 \4 \5 \6/')
      wx=$(( $1 + $3 / 2 + $5 )); wy=$(( $2 + $4 / 2 + $6 )); bis=$(( wy - schirm_h / 4 ))
      # steht der Bildlauf schon am Ende (Zeile "richtung runter"), zieht der Finger nach unten
      echo "$k" | grep -q " richtung runter" && bis=$(( wy + schirm_h / 4 ))
      ime=$(ime_zustand); echo "WISCH ime $g neu $s$gp ${ime:-mInputShown=?}"
      if [ "$gp" = ",--tastatur-lassen" ]; then
        [ "$ime" = "mInputShown=true" ] || fehler "Gegenprobe Tastatur: Tastatur nicht offen (${ime:-keine Zeile})"
      elif [ "$ime" != "mInputShown=false" ]; then
        fehler "$g Wischen $s: Bildschirmtastatur vor dem Zug offen (${ime:-keine Zeile})"
      fi
      [ -z "$gp" ] && wisch_video
      adb shell input swipe "$wx" "$wy" "$wx" "$bis" 350
      warten "WISCH ergebnis $s " 80 || fehler "$g Wischen $s$gp: keine Zeile WISCH ergebnis"
      [ -z "$gp" ] && wisch_video_holen "$aus/${g}_neu_${sd}_wischen.mp4"
      e=$(letzte "WISCH ergebnis $s "); echo "  $e"
      if [ -n "$gp" ]; then
        if echo "$e" | grep -q " gerollt 0 "; then echo "GEGENPROBE wischen$gp: es rollt nichts (rot wie verlangt)"
        else fehler "Gegenprobe wischen$gp nicht erkannt (${e:-keine Zeile})"; fi
        stoppe_strom; continue
      fi
      echo "$e" | grep -qE " gerollt [1-9]" || fehler "$g Wischen $s: die Seite rollt beim Wischen ueber ${k#* $s } nicht (${e:-keine Zeile})"
      echo "$e" | grep -q " ausgeloest nein " || fehler "$g Wischen $s: Wischen hat den Knopf ausgeloest (${e:-keine Zeile})"
      echo "$e" | grep -q " seite_gleich ja " || fehler "$g Wischen $s: Wischen hat die Seite gewechselt (${e:-keine Zeile})"
      if echo "$k" | grep -q " knopf "; then
        if warten "WISCH tippen $s " 40; then
          t=$(letzte "WISCH tippen $s ")
          set -- $(echo "$t" | sed -E 's/.* (-?[0-9]+) (-?[0-9]+) ([0-9]+) ([0-9]+) lage (-?[0-9]+) (-?[0-9]+).*/\1 \2 \3 \4 \5 \6/')
          adb shell input tap $(( $1 + $3 / 2 + $5 )) $(( $2 + $4 / 2 + $6 ))
          warten "WISCH getippt $s " 40 || true
          t=$(letzte "WISCH getippt $s "); echo "  $t"
          echo "$t" | grep -q "getippt $s ja" || fehler "$g Wischen $s: Tippen auf den Knopf loest ihn nicht mehr aus (${t:-keine Zeile})"
        else
          fehler "$g Wischen $s: keine Zeile WISCH tippen"
        fi
      fi
      stoppe_strom
      if [ -n "$alt_apk" ]; then
        # Bezug: derselbe Zug an derselben Stelle in der alten App (gleicher Aufbau 1:1), Video und ob sich das Bild bewegt
        [ "$g" = lenovo ] && { drehen 1; sleep 3; }
        adb shell am force-stop "$alt_pkg" > /dev/null 2>&1; sleep 2; starte_strom
        adb shell am start -n "$alt_akt" --es alt_seite "$s" > /dev/null 2>&1
        if warten "ALTSEITE bereit $s" 150; then
          sleep 2; foto "$aus/${g}_alt_${sd}_vor_wischen.png" > /dev/null
          ime=$(ime_zustand); echo "WISCH ime $g alt $s ${ime:-mInputShown=?}"
          [ "$ime" = "mInputShown=false" ] || fehler "$g Wischen alt $s: Bildschirmtastatur vor dem Zug offen (${ime:-keine Zeile})"
          wisch_video; adb shell input swipe "$wx" "$wy" "$wx" "$bis" 350; sleep 3
          foto "$aus/${g}_alt_${sd}_nach_wischen.png" > /dev/null; wisch_video_holen "$aus/${g}_alt_${sd}_wischen.mp4"
          python3 -I - "$aus/${g}_alt_${sd}_vor_wischen.png" "$aus/${g}_alt_${sd}_nach_wischen.png" "$g alt $s" <<'PY'
import sys
from PIL import Image, ImageChops
a, b = (Image.open(p).convert("L") for p in sys.argv[1:3])
w, h = a.size
box = (0, int(h * 0.15), w, int(h * 0.85))   # ohne Leisten und Uhr
d = ImageChops.difference(a.crop(box), b.crop(box)).point(lambda v: 255 if v > 40 else 0)
anteil = sum(1 for v in d.getdata() if v) / (d.width * d.height)
print("WISCH %s bewegt=%s anteil=%.3f" % (sys.argv[3], "ja" if anteil > 0.02 else "nein", anteil))
PY
          rm -f "$aus/${g}_alt_${sd}_vor_wischen.png" "$aus/${g}_alt_${sd}_nach_wischen.png"
        else
          echo "HINWEIS: alte App Seite $s nicht bereit (Wischen)"
        fi
        stoppe_strom; adb shell am force-stop "$alt_pkg" > /dev/null 2>&1
        [ "$g" = lenovo ] && { drehen 0; sleep 3; }
      fi
    done
  done

  # F) A 1.68.3 (Weisung EE-W50 Punkt 2): Suche wie ein Mensch - Startseite, Lupe antippen (adb input tap in die Mitte der Lupe,
  # Lage aus der Zeile "LUPE knopf x y b h ... lage x y", lage = Fensterlage auf dem Bildschirm aus dem Plugin, S24 0 136 unter der
  # Statusleiste; Lauf 52633285943 tippte mit lage 0 0 in die Statusleiste, darum ging die Suche nie auf); die alte App oeffnet dabei die Bildschirmtastatur, die neue muss es auch
  # (Tor: Zeile "SUCHE nach_lupe Tastatur: Hoehe >0" UND Android meldet die Tastatur offen, dumpsys input_method mInputShown=true)
  tastatur_offen() { adb shell dumpsys input_method | tr -d '\r' | grep -oE "mInputShown=[a-z]+" | head -n 1; }
  # Gegenprobe Fund 2 (nur Handy): mit angehaengter Emulator-Tastatur meldet Godot hw_tastatur ja und zeigt keine Bildschirmtastatur
  if [ "$g" = s24 ]; then
    emu_tastatur an
    if lupe_tippen ""; then
      echo "$g gegenprobe tastatur: ${z:0:300}; Android $(tastatur_offen)"
      echo "$z" | grep -q "hw_tastatur ja" && echo "$z" | grep -q "Hoehe 0 px" && echo "$g gegenprobe tastatur: rot wie verlangt" \
        || fehler "$g Gegenprobe Tastatur: mit Emulator-Tastatur nicht hw_tastatur ja / Hoehe 0 (${z:0:220})"
    else
      fehler "$g Gegenprobe Tastatur: keine Lupe oder keine Suche"
    fi
    stoppe_strom; adb shell am force-stop "$pkg" > /dev/null 2>&1
    emu_tastatur aus
    # EE-W51 Fund 2, Gegenprobe: die untere Leiste ueber der Tastatur wie bis A 1.68.2 (Zeile leiste_unten ja; das Band ueber der
    # Tastatur muss sich unten im Vergleich mit dem alten Bild als anders zeigen)
    if lupe_tippen ",--leiste-ueber-tastatur"; then
      echo "$g gegenprobe leiste ueber tastatur: ${z:0:400}"
      foto "$aus/${g}_gegenprobe_lupe.png" > /dev/null
      echo "$z" | grep -q "leiste_unten ja" || fehler "$g Gegenprobe Leiste ueber Tastatur: Zeile ohne leiste_unten ja (${z:0:300})"
    else
      fehler "$g Gegenprobe Leiste ueber Tastatur: keine Lupe oder keine Suche"
    fi
    stoppe_strom
  fi
  # Tablet (Tor UEBER_TASTATUR lenovo 4,62 %, Lauf 52738716710): bis 35cc41c endete die Seite an der Oberkante der Tastatur, der Inhalt
  # lief ueber, Godot zeigte die Scrollleiste, die alte App nicht (ihre Seite laeuft unter der Tastatur weiter). Gegenprobe: mit
  # --leiste-ueber-tastatur schrumpft die Seite wieder (Platzhalter), das Band ueber der Tastatur muss sich als anders zeigen
  if [ "$g" = lenovo ]; then
    if lupe_tippen ",--leiste-ueber-tastatur"; then
      echo "$g gegenprobe seite ueber tastatur: ${z:0:400}"
      su=$(echo "$z" | sed -nE 's/.*seite_unten (-?[0-9]+) px, fenster ([0-9]+) px, sicher_unten ([0-9]+) px.*/\1 \3/p'); set -- $su
      if [ -n "${2:-}" ] && [ "$2" -gt 0 ] && [ "$1" -lt $(( $2 - 2 )) ]; then echo "GEGENPROBE seite ueber tastatur: Seite endet an der Tastatur (rot wie verlangt)"
      else fehler "$g Gegenprobe Seite ueber Tastatur nicht erkannt (${su:-keine Zeile})"; fi
      foto "$aus/${g}_gegenprobe_lupe.png" > /dev/null
    else
      fehler "$g Gegenprobe Seite ueber Tastatur: keine Lupe oder keine Suche"
    fi
    stoppe_strom; adb shell am force-stop "$pkg" > /dev/null 2>&1
  fi
  if lupe_tippen ""; then
    echo "$g $z"
    ime=$(tastatur_offen); echo "$g Android: $ime"
    foto "$aus/${g}_neu_suche_lupe.png" > /dev/null
    echo "$z" | grep -qE "Hoehe [1-9]" && echo "$z" | grep -q "hw_tastatur nein" && [ "$ime" = "mInputShown=true" ] \
      || fehler "$g Suche: nach dem Antippen der Lupe keine Bildschirmtastatur (${z:0:220}; $ime)"
    # EE-W51 Fund 2: die untere Leiste liegt unter der Tastatur wie alt (am Tablet gibt es keine untere Leiste)
    echo "$z" | grep -q "leiste_unten nein" || fehler "$g Suche: untere Leiste ueber der Tastatur sichtbar (alt liegt sie darunter) (${z:0:300})"
    # Tablet (Lauf 52761461413): das Band-Bild unterscheidet Gegenprobe und echten Stand nicht (beide 4,62 %, Ursache Lage der Schrift,
    # nicht die Seite). Tor daher auch ueber die Zeile: die Seite reicht wie alt bis zum Fensterende (seite_unten >= fenster - 2), die
    # Gegenprobe --leiste-ueber-tastatur endet an der Tastatur (nur Tablet: am Handy endet die Seite ueber der unteren Leiste)
    # A 1.69.1 (F1 edge_to_edge, Lauf 53192966531): das Fenster reicht bis unter die Taskleiste (Lenovo fenster 800, Taskleiste 80);
    # das Fensterende wie alt ist jetzt das Ende der sicheren Flaeche (sicher_unten, bis A 1.69.0 polsterte Godot genau darum), gleich streng
    su=$(echo "$z" | sed -nE 's/.*seite_unten (-?[0-9]+) px, fenster ([0-9]+) px, sicher_unten ([0-9]+) px.*/\1 \3/p')
    set -- $su; [ "$g" != lenovo ] || { [ -n "${2:-}" ] && [ "$2" -gt 0 ] && [ "$1" -ge $(( $2 - 2 )) ]; } || fehler "$g Suche: Seite endet nicht am Ende der sicheren Flaeche wie alt am Fensterende (${su:-keine Zeile})"
    echo "$z" | grep -qE "Hoehe [1-9]" || { warten "SUCHE diagnose" 20 || true; letzte "SUCHE diagnose" | sed 's/^/  /'; }
  else
    fehler "$g Suche: Lupe nicht genannt oder nach dem Antippen keine Suche"; log | grep -E "LUPE|SUCHE|SEITEN|Exception" | tail -n 5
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
    # EE-W51 Fund 1, Gegenprobe: deckendes Fenster wie bis A 1.68.2 (Taskleiste hell); der Vergleich mit dem alten Bild unten muss
    # "gleich=nein" ergeben
    neu_start "--lernstart,--seite,dashboard,--ueberspringen,--leisten-alt"
    warten "SEITENPROBE bereit dashboard" 120 || true; sleep 2
    foto "$aus/${g}_gegenprobe_leisten.png" > /dev/null
    k=$(letzte "LEISTEN durchscheinend"); echo "Gegenprobe leisten: $k"
    echo "$k" | grep -q "durchscheinend=nein" || fehler "Gegenprobe leisten: Fenster nicht deckend (${k:-keine Zeile})"
    stoppe_strom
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
        [ "$s" = start ] && fenster_diag "$g-alt-start" "$alt_pkg"
      else
        echo "HINWEIS: alte App Seite $s nicht bereit"; foto "$aus/${g}_alt_${s}_nicht_bereit.png" > /dev/null
      fi
      stoppe_strom
      if [ "$g" = s24 ] && [ "$s" = start ]; then
        # Bezug zur Drehprobe der neuen App: dreht die alte App im selben Emulator mit?
        drehen 1; sleep 5; set -- $(foto "$aus/${g}_alt_start_quer.png"); echo "$g alt gedreht: Bild $*"; fenster_diag "$g-alt-quer" "$alt_pkg"; drehen 0; sleep 3
      fi
    done
    adb shell am force-stop "$alt_pkg" > /dev/null 2>&1
    drehen 0
    # EE-W51 Fund 1: Leistenfarben und Raender neu = alt je Geraet und Lage (Handy hoch: Startseite; Handy quer: gedrehter Start;
    # Tablet quer: Startseite), Gegenprobe Tablet deckend muss abweichen
    # Tablet: Taskleiste des Emulators (Launcher3) haengt von der Vorgeschichte ab, nicht von der App (Lauf 52738716710: neu beim
    # ersten Start mImeBgTaskbar=1.0 und unten f9f9ff, alt 0.0/000000; alt wird erst NACH der Tastatur-Probe der neuen App aufgenommen;
    # die neue App mit derselben Vorgeschichte (Zeile LEISTEN lenovo-dashboard-nach): mImeBgTaskbar=0.0 und 000000 wie alt). Darum
    # vergleicht das Tor am Tablet die neue App mit derselben Vorgeschichte wie die alte; der erste Start bleibt als Auskunft
    if [ "$g" = lenovo ]; then
      drehen 1; sleep 3; neu_start ""
      if warten "STARTSEITE bereit" 180; then
        sleep 2; foto "$aus/${g}_neu_dashboard_nach.png" > /dev/null; fenster_diag "$g-neu-nach" "$pkg"
        leisten_vergleich "$g-dashboard-nach" "$aus/${g}_neu_dashboard_nach.png" "$aus/${g}_alt_dashboard.png" 2>&1
      fi
      stoppe_strom; adb shell am force-stop "$pkg" > /dev/null 2>&1; drehen 0
    fi
    paare="dashboard:dashboard"; [ "$g" = s24 ] && paare="$paare start_quer:start_quer"
    for pr in $paare; do
      neu_bild="$aus/${g}_neu_${pr%%:*}.png"
      if [ "$g" = lenovo ] && [ "$pr" = dashboard:dashboard ]; then
        leisten_vergleich "$g-dashboard-erster-start" "$neu_bild" "$aus/${g}_alt_dashboard.png" 2>&1 | sed 's/^/AUSKUNFT /'
        neu_bild="$aus/${g}_neu_dashboard_nach.png"
        [ -f "$neu_bild" ] || fehler "$g dashboard: Bild der neuen App mit gleicher Vorgeschichte fehlt"
      fi
      k=$(leisten_vergleich "$g-${pr%%:*}" "$neu_bild" "$aus/${g}_alt_${pr##*:}.png" 2>&1); echo "$k"
      echo "$k" | grep -q "gleich=ja" || fehler "$g ${pr%%:*}: Systemleisten oder Raender anders als in der alten App ($k)"
    done
    if [ "$g" = lenovo ]; then
      k=$(leisten_vergleich "$g-gegenprobe" "$aus/${g}_gegenprobe_leisten.png" "$aus/${g}_alt_dashboard.png" 2>&1); echo "$k"
      echo "$k" | grep -q "gleich=nein" && echo "GEGENPROBE leisten: deckendes Fenster erkannt (rot wie verlangt)" || fehler "Gegenprobe leisten nicht erkannt ($k)"
    fi
    # EE-W51 Fund 2: ueber der Tastatur wie alt (Handy: keine untere Leiste dort), Gegenprobe Leiste ueber der Tastatur muss abweichen
    k=$(tastatur_vergleich "$g" "$aus/${g}_neu_suche_lupe.png" "$aus/${g}_alt_suche_lupe.png" 2>&1); echo "$k"
    # Diagnose (Lauf 52719764985 Lenovo 4.62 %): Lage der Tastatur laut Android und Farben je Streifen im Band, alt | neu
    adb shell dumpsys window InputMethod 2>/dev/null | tr -d '\r' | grep -E "mFrame=|mGivenContentInsets|mTouchableInsets" | head -n 3 | sed "s/^ */DIAG $g tastatur: /"
    python3 -I - "$aus/${g}_neu_suche_lupe.png" "$aus/${g}_alt_suche_lupe.png" "$g" <<'PY' || true
import sys
from PIL import Image
a = Image.open(sys.argv[1]).convert("RGB"); b = Image.open(sys.argv[2]).convert("RGB")
w, h = b.size
for y in range(0, h, max(1, h // 40)):
    za = [a.getpixel((int(w * (0.03 + 0.94 * i / 31)), y)) for i in range(32)]
    zb = [b.getpixel((int(w * (0.03 + 0.94 * i / 31)), y)) for i in range(32)]
    anders = sum(1 for x, z in zip(za, zb) if max(abs(i - j) for i, j in zip(x, z)) > 40)
    m = lambda z: "%02x%02x%02x" % tuple(sum(p[k] for p in z) // len(z) for k in range(3))
    print("DIAG %s tastatur zeile %d neu=%s alt=%s anders=%d/32" % (sys.argv[3], y, m(za), m(zb), anders))
PY
    echo "$k" | grep -q "gleich=ja" || fehler "$g Suche: ueber der Tastatur anders als in der alten App ($k)"
    if [ -f "$aus/${g}_gegenprobe_lupe.png" ]; then
      k=$(tastatur_vergleich "$g-gegenprobe" "$aus/${g}_gegenprobe_lupe.png" "$aus/${g}_alt_suche_lupe.png" 2>&1); echo "$k"
      echo "$k" | grep -q "gleich=nein" && echo "GEGENPROBE ueber tastatur: Leiste erkannt (rot wie verlangt)" || fehler "$g Gegenprobe ueber Tastatur nicht erkannt ($k)"
    else
      fehler "$g Gegenprobe ueber Tastatur: Bild fehlt"
    fi
  fi
done
adb shell wm size reset; adb shell wm density reset

echo "== Ergebnis Handy-Probe: ${#FEHLER[@]} Fehler"
for f in "${FEHLER[@]}"; do echo "FEHLER: $f"; done
[ "${#FEHLER[@]}" = 0 ] && echo "HANDY-PROBE GRUEN"
[ "${#FEHLER[@]}" = 0 ]
