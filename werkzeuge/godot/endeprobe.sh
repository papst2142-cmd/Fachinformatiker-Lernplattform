#!/bin/bash
# A 1.67.7 (Weisung GU-45bh, Meldung GU-90): Ende-Probe. Godot 4.8 blieb unter Vulkan beim Beenden haengen, wenn die Grafik noch
# Auftraege in der Schlange der Hilfsarbeiter hatte (Fenster-X 10 s nach dem Start: 12 von 12). GodotEnde leert die Schlange vorher.
#   endeprobe.sh <exportiertes Spiel> <ausgabe> [laeufe=12] [sekunden=10] [gegenproben=3] [blockerproben=3] [lastproben=0]
#                [ladeproben=3] [fruehe Sekunden="1 2 3 5 8"] [zeichenproben=3]
# Je Lauf: Spiel wie aus der App (--austausch, Grafikweg fest Vulkan), nach <sekunden> das X des Fensters; "endet" = Prozess ist
# hoechstens 20 s danach weg. Gruen nur, wenn alle Laeufe enden UND alle Gegenproben (Schalter --ende-ohne-leeren, Godot wie vor
# A 1.67.7) haengen: endet eine Gegenprobe, trifft die Probe den Fall nicht mehr (falsches Gruen) und ist rot.
# Braucht Xvfb mit -noreset (xvfb-run -a -s "-screen 0 1280x800x24 -noreset"), mesa-vulkan-drivers, python-xlib.
# GU-45bk 1a (Meldung GU-92): Godot haengt nur, wenn beim Abbau (exit_languages_threads, erst nach dem Szenen-Abbau) noch ein Auftrag
# niedrigen Vorrangs wartet; auf schnellen Rechnern ist die Schlange bis dahin leer. Darum laufen Gegenproben mit --ende-blocker (ein 3-s-
# Auftrag und einer dahinter, Godots Haenger-Bedingung fest) und muessen haengen; <blockerproben> Laeufe mit GodotEnde + Blocker muessen
# enden. Die <laeufe> echten Laeufe bleiben ohne Blocker.
# GU-45bk 2a Last-Probe (nur mit <lastproben> > 0, lokal): je Lauf 3000 Mausbewegungen vor dem X, mit GodotEnde ("last") und mit
# --ende-ohne-aufraeumen ("last_ohne"); gezaehlt werden Abstuerze rc 139 je Fassung und "resources still in use"; rot nur, wenn "last" endet
# nicht oder abstuerzt (die Gegenprobe zaehlt ehrlich, auch 0).
# Zeilen: ENDEPROBE <art> <nr>: endet|HAENGT nach <ms> | rc | Zustand beim X; zum Schluss Spannweite und Zahl der Abstuerze (SL 641).
# GU-45bj 2a: das Spiel laeuft mit --schlange-messen (meldet SCHLANGE voll|leer); das X kommt erst bei voller Schlange, und jeder Lauf
# (Probe und Gegenprobe) zaehlt nur mit "GODOTENDE schlange=voll", sonst rot "Fall nicht getroffen" (vorher hing das vom Rechnertempo ab).
# GU-45cj (SL 647, Lauf 51977498957 Probe 2 schlange=leer wartet_ms=49): "voll" war nur ein Augenblick, bis zum X war die Schlange
# wieder leer. Das Spiel haelt sie jetzt mit --schlange-messen ab dem ersten "voll" bis zum X belegt (SchlangeHalten.cs, Zeile
# "SCHLANGE halten"). Beleg je Lauf: "haltprobe" sendet das X absichtlich erst 1,5 s nach "voll" und muss trotzdem voll treffen;
# "haltgegenprobe" (--schlange-ohne-halten, Stand vorher) wartet nach "voll" bis "SCHLANGE leer" und muss leer melden, sonst ist
# der Beleg blind. Die Last-Probe laeuft ohne Halten (sie zaehlt Abstuerze, nicht die Schlange).
# GU-45cp (AR-24) "Schliessen waehrend des Ladens": Godot haengt auch, wenn ein beim X noch LAUFENDER Auftrag nach dem Leeren neue
# Auftraege niedrigen Vorrangs anstellt (Arkade-Wirt, drei gleichzeitig, X nach 1-8 s). GodotEnde wartet darum nach dem Leeren mit einer
# Schranke, bis jeder Hilfsarbeiter frei ist, und leert noch einmal. Beleg fest: <ladeproben> Laeufe mit --ende-lade-blocker (ein Auftrag
# hohen Vorrangs stellt nach dem ersten Leeren den Blocker an) muessen enden, ebenso viele "ladegegenprobe" mit --ende-ohne-ruhe (Stand
# vorher) muessen haengen. Dazu "frueh": je Sekunde der Liste ein Lauf mit X genau dann, ohne auf die volle Schlange zu warten (mitten
# im Laden), muss enden.
# GU-45cq (AR-24 Ursache 2) "Bild nach dem Ende": Godot zeichnet trotz abgeschalteter Zeichenschleife noch Bilder, solange die Grafik
# frei gewordenen Speicher abraeumen muss; ein solches Bild nach dem Leeren stellt Pipeline-Auftraege an, und Godot haengt (Arkade
# neustart kurz nach dem Start). GodotEnde baut darum die Szene selbst ab und beendet erst nach einem Bild ohne Zeichnen. Beleg fest:
# <zeichenproben> Laeufe mit --ende-zeichen-blocker (gibt beim X Grafikspeicher frei, jedes gezeichnete Bild stellt den Blocker an)
# muessen enden und "GODOTENDE still" zeigen; ebenso viele "zeichengegenprobe" mit --ende-ohne-abbau (Stand vorher) muessen haengen
# und "GODOTENDE bild_nach_quit" zeigen. Kein Lauf ausser den Gegenproben darf "bild_nach_quit" zeigen.
set -uo pipefail
G=$(realpath "$1"); aus=$(realpath -m "$2"); N=${3:-12}; S=${4:-10}; M=${5:-3}; B=${6:-3}; L=${7:-0}; LP=${8:-3}; FRUEHE=${9:-1 2 3 5 8}; ZP=${10:-3}
HIER=$(cd "$(dirname "$0")" && pwd)
rm -rf "$aus"; mkdir -p "$aus"
python3 -I "$HIER/fenster_x.py" atome > /dev/null || { echo "FEHLER: Atome nicht angelegt (python-xlib? Xvfb?)"; exit 1; }
rot=0; zeiten=(); absturz=0; EINGABEN=0; SPAET=0; WARTE_LEER=0; FRUEH=0; declare -A rc139 resinuse
VORRAT="${XDG_DATA_HOME:-$HOME/.local/share}/godot/app_userdata/Fachinformatiker Lernplattform Spiel"
# Renderer wie der Grafikweg ihn fuer Vulkan schreibt (Haupt.Austausch WegFuerNaechstenStart): sonst bleibt ein frueherer Stand
# (gl_compatibility) liegen. Wie die App ohne --rendering-driver starten: mit --rendering-driver vulkan nimmt Godot Forward+ statt Mobile
renderer() {
  mkdir -p "$VORRAT"
  printf '[rendering]\n\nrenderer/rendering_method="mobile"\nrenderer/rendering_method.mobile="mobile"\n' > "$VORRAT/renderer.cfg"
}
# Vorlauf: Treiberstand von Vulkan auf diesem Rechner lesen (Zeile GRAFIKWEG plan=... treiber=...), damit der Grafikweg-Stand
# passt und Godot ohne Neustart und ohne Messung gleich mit Vulkan spielt (sonst endet der gemessene Prozess selbst: falsches Gruen)
v="$aus/vorlauf"; mkdir -p "$v"; renderer
printf '{"format":1,"stufe":"niedrig","datum":"2026-12-08","geraet":"PC","app_version":"endeprobe"}' > "$v/uebergabe.json"
stdbuf -oL -eL "$G" --resolution 1280x720 -- --austausch "$v" > "$v/godot.log" 2>&1 &
vp=$!
for _ in $(seq 1 600); do grep -aq "^GRAFIKWEG plan=" "$v/godot.log" && break; sleep 0.1; done
kill -9 $vp 2>/dev/null; wait $vp 2>/dev/null; pkill -9 -f -- "--austausch $v" 2>/dev/null
TREIBER=$(grep -a "^GRAFIKWEG plan=" "$v/godot.log" | head -n 1 | sed -n 's/.* aktuell=vulkan .* treiber=//p')
[ -n "$TREIBER" ] || { echo "FEHLER: Vulkan-Treiberstand im Vorlauf nicht gefunden"; exit 1; }
echo "ENDEPROBE Vulkan-Treiber: $TREIBER"
sleep 1
lauf() { # art nr schalter...
  local art=$1 nr=$2 d="$aus/$1_$2" pid x t1 rc ms zust; shift 2
  mkdir -p "$d"
  printf '{"format":1,"stufe":"niedrig","datum":"2026-12-08","geraet":"PC","app_version":"endeprobe"}' > "$d/uebergabe.json"
  python3 -I -c 'import json,sys; json.dump({"format":1,"weg":"vulkan","laeuft":"","mess_beginn":False,"neustarts":0,"opengl":{"mitte_ms":0,"p95_ms":0,"bilder_je_s":0,"treiber":"","nicht_verfuegbar":True,"dreiecke":0,"aufrufe":0,"gpu_mitte_ms":0},"vulkan":{"mitte_ms":50,"p95_ms":60,"bilder_je_s":20,"treiber":sys.argv[1],"nicht_verfuegbar":False,"dreiecke":0,"aufrufe":0,"gpu_mitte_ms":0},"datum":"25.12.2026","app_version":"endeprobe","system":""},open(sys.argv[2],"w"))' "$TREIBER" "$d/grafikweg.json"
  # jeder Lauf wie der erste Start nach einem Update: Shader- und Pipeline-Vorrat leer (mit vollem Vorrat ist die Schlange nach 10 s
  # schon leer und auch Godot ohne Leeren endet, die Probe traefe den Fall dann nicht)
  rm -rf "$VORRAT/shader_cache" "$VORRAT/vulkan" "$HOME/.cache/mesa_shader_cache" "$HOME/.cache/mesa_shader_cache_db"
  renderer
  stdbuf -oL -eL "$G" --resolution 1280x720 -- --austausch "$d" --schlange-messen "$@" > "$d/godot.log" 2>&1 &
  pid=$!
  sleep "$S"
  # GU-45bj 2a: das X erst, wenn das Spiel meldet, dass die Schlange voll ist (letzte Zeile SCHLANGE = voll), hoechstens 30 s warten;
  # sonst trotzdem schliessen, der Lauf ist dann rot "Fall nicht getroffen" (Pruefung unten an der Zeile GODOTENDE schlange=...)
  for _ in $(seq 1 600); do
    [ "$FRUEH" = 1 ] && break
    [ "$(grep -aoE '^SCHLANGE (voll|leer)' "$d/godot.log" | tail -n 1)" = "SCHLANGE voll" ] && break
    kill -0 $pid 2>/dev/null || break
    sleep 0.05
  done
  [ "$SPAET" -gt 0 ] && sleep "$(awk "BEGIN{print $SPAET/1000}")"
  if [ "$WARTE_LEER" = 1 ]; then
    for _ in $(seq 1 600); do
      [ "$(grep -aoE '^SCHLANGE (voll|leer)' "$d/godot.log" | tail -n 1)" = "SCHLANGE leer" ] && break
      kill -0 $pid 2>/dev/null || break
      sleep 0.05
    done
  fi
  if [ "$EINGABEN" -gt 0 ]; then echo "ENDEPROBE $art $nr: $(python3 -I "$HIER/fenster_x.py" eingaben $pid "$EINGABEN" 2>&1 | tail -n 1)"; sleep 0.5; fi
  x=$(python3 -I "$HIER/fenster_x.py" schliessen $pid 2>&1 | tail -n 1)
  zust=$(grep -a LADEBILD "$d/godot.log" | tail -n 1 | grep -oE 'zustand=[a-z]+')
  t1=$(date +%s%N); rc=HAENGT
  for _ in $(seq 1 200); do kill -0 $pid 2>/dev/null || { wait $pid; rc=$?; break; }; sleep 0.1; done
  ms=$(( ($(date +%s%N) - t1) / 1000000 ))
  if [ "$rc" = HAENGT ]; then
    timeout 60 gdb -p $pid -batch -ex "thread apply all bt 8" > "$d/stapel.txt" 2>&1 || true
    kill -9 $pid 2>/dev/null; wait $pid 2>/dev/null
    echo "ENDEPROBE $art $nr: HAENGT (Prozess 20 s nach dem X noch da) | X $x | ${zust:-zustand=?}"
  else
    [ "$rc" = 139 ] && { absturz=$((absturz + 1)); rc139[$art]=$(( ${rc139[$art]:-0} + 1 )); }
    # SL 641 (Weisung GU-45bz Punkt 5): bei einem Absturz die letzten Zeilen des Godot-Protokolls (Godots Absturz-Meldung mit
    # Stapel, falls Godot sie noch schreiben konnte) ins Job-Protokoll, denn die Artefakte sind nicht ueberall lesbar
    if [ "$rc" = 139 ]; then
      echo "ENDEPROBE $art $nr ABSTURZ: letzte 40 Zeilen godot.log:"
      tail -n 40 "$d/godot.log" | cut -c1-300 | sed "s/^/ENDEPROBE $art $nr ABSTURZ | /"
    fi
    grep -aq "resources still in use at exit" "$d/godot.log" && resinuse[$art]=$(( ${resinuse[$art]:-0} + 1 ))
    echo "ENDEPROBE $art $nr: endet nach $ms ms | rc $rc | X $x | ${zust:-zustand=?} | $(grep -aoE 'GODOTENDE [a-z_]+( ms=[0-9]+)?' "$d/godot.log" | tail -n 1) | $(grep -aoE 'GODOTENDE schlange=[a-z]+ wartet_ms=[0-9]+' "$d/godot.log" | tail -n 1)"
  fi
  # GU-45bj 2a: Probe und Gegenprobe zaehlen nur, wenn die Schlange beim X nachweislich voll war (sonst trifft der Lauf den Fall nicht)
  # (Last-Probe ausgenommen: dort zaehlt der Absturz nach vielen Eingaben, nicht die Schlange)
  if [ "${art#last}" = "$art" ] && [ "$art" != haltgegenprobe ] && [ "$FRUEH" = 0 ] && ! grep -aq "^GODOTENDE schlange=voll" "$d/godot.log"; then
    echo "FEHLER: $art $nr: Fall nicht getroffen, Schlange beim X nicht voll ($(grep -aoE 'GODOTENDE schlange=[a-z]+ wartet_ms=[0-9]+' "$d/godot.log" | tail -n 1))"; rot=1
  fi
  pkill -9 -f -- "--austausch $d" 2>/dev/null
  # falsches Gruen verhindern: der gemessene Prozess muss selbst mit Vulkan spielen (kein Neustart in einen anderen Grafikweg,
  # keine Grafikweg-Messung) und beim X noch sein Fenster haben
  if ! grep -aq "^GRAFIKWEG plan=Spielen weg=vulkan" "$d/godot.log" || ! grep -aq "^Vulkan .* - Forward Mobile - " "$d/godot.log" || grep -aq "^UEBERNAHME" "$d/godot.log"; then
    echo "FEHLER: $art $nr spielte nicht selbst mit Vulkan ($(grep -a '^GRAFIKWEG plan=' "$d/godot.log" | head -n 1 | cut -c1-120))"; rot=1
  fi
  case "$x" in *gesendet*) ;; *) echo "FEHLER: $art $nr: X nicht gesendet ($x)"; rot=1;; esac
  # GU-45cq: nach Quit darf Godot kein Bild mehr zeichnen (nur die Gegenproben ohne Abbau bzw. ohne Leeren duerfen es)
  if [ "$art" != gegenprobe ] && [ "$art" != zeichengegenprobe ] && grep -aq "^GODOTENDE bild_nach_quit" "$d/godot.log"; then
    echo "FEHLER: $art $nr: Godot zeichnete nach Quit noch ein Bild (GODOTENDE bild_nach_quit)"; rot=1
  fi
  LETZT=$rc; LETZT_MS=$ms
  sleep 1
}
for i in $(seq 1 "$N"); do
  lauf probe "$i"
  if [ "$LETZT" = HAENGT ]; then rot=1; else zeiten+=("$LETZT_MS"); fi
done
for i in $(seq 1 "$B"); do
  lauf blockerprobe "$i" --ende-blocker
  [ "$LETZT" = HAENGT ] && { echo "FEHLER: Blockerprobe $i haengt (GodotEnde muss auch die volle Schlange abwarten)"; rot=1; }
  [ "$LETZT" = 139 ] && { echo "FEHLER: Blockerprobe $i stuerzte ab (rc 139)"; rot=1; }
done
for i in $(seq 1 "$M"); do
  lauf gegenprobe "$i" --ende-ohne-leeren --ende-blocker
  [ "$LETZT" = HAENGT ] || { echo "FEHLER: Gegenprobe $i endete (ohne Leeren muss Godot haengen, sonst trifft die Probe den Fall nicht)"; rot=1; }
done
# GU-45cp: Schliessen waehrend des Ladens
for i in $(seq 1 "$LP"); do
  lauf ladeprobe "$i" --ende-lade-blocker
  [ "$LETZT" = HAENGT ] && { echo "FEHLER: Ladeprobe $i haengt (GodotEnde muss auch Auftraege abwarten, die nach dem Leeren kommen)"; rot=1; }
  [ "$LETZT" = 139 ] && { echo "FEHLER: Ladeprobe $i stuerzte ab (rc 139)"; rot=1; }
  grep -aq "^GODOTENDE ruhe arbeiter=[1-9]" "$aus/ladeprobe_$i/godot.log" || { echo "FEHLER: Ladeprobe $i ohne Zeile GODOTENDE ruhe"; rot=1; }
  lauf ladegegenprobe "$i" --ende-lade-blocker --ende-ohne-ruhe
  [ "$LETZT" = HAENGT ] || { echo "FEHLER: Lade-Gegenprobe $i endete (ohne Ruhe muss Godot haengen, sonst trifft die Probe den Fall nicht)"; rot=1; }
done
# GU-45cq: Bild nach dem Ende
for i in $(seq 1 "$ZP"); do
  lauf zeichenprobe "$i" --ende-zeichen-blocker
  [ "$LETZT" = HAENGT ] && { echo "FEHLER: Zeichenprobe $i haengt (GodotEnde muss nach einem Bild ohne Zeichnen beenden)"; rot=1; }
  [ "$LETZT" = 139 ] && { echo "FEHLER: Zeichenprobe $i stuerzte ab (rc 139)"; rot=1; }
  grep -aq "^GODOTENDE still bilder=[1-9]" "$aus/zeichenprobe_$i/godot.log" || { echo "FEHLER: Zeichenprobe $i ohne Zeile GODOTENDE still bilder>0 (Fall nicht getroffen)"; rot=1; }
  lauf zeichengegenprobe "$i" --ende-zeichen-blocker --ende-ohne-abbau
  [ "$LETZT" = HAENGT ] || { echo "FEHLER: Zeichen-Gegenprobe $i endete (ohne Abbau muss Godot haengen, sonst trifft die Probe den Fall nicht)"; rot=1; }
  grep -aq "^GODOTENDE bild_nach_quit" "$aus/zeichengegenprobe_$i/godot.log" || { echo "FEHLER: Zeichen-Gegenprobe $i ohne GODOTENDE bild_nach_quit (Fall nicht getroffen)"; rot=1; }
done
S_ALT=$S; FRUEH=1
for f in $FRUEHE; do
  S=$f
  lauf frueh "${f}s" --schlange-ohne-halten
  case "$LETZT" in HAENGT|139) echo "FEHLER: Schliessen nach $f s: $LETZT"; rot=1;; *) zeiten+=("$LETZT_MS");; esac
done
S=$S_ALT; FRUEH=0
# GU-45cj: spaetes X mit Halten muss voll treffen; ohne Halten muss die Schlange vor dem X leer werden (Beleg nicht blind)
SPAET=1500
lauf haltprobe 1
[ "$LETZT" = HAENGT ] && { echo "FEHLER: Haltprobe haengt"; rot=1; }
grep -aq "^SCHLANGE halten" "$aus/haltprobe_1/godot.log" || { echo "FEHLER: Haltprobe ohne Zeile SCHLANGE halten"; rot=1; }
SPAET=0; WARTE_LEER=1
lauf haltgegenprobe 1 --schlange-ohne-halten
WARTE_LEER=0
if grep -aq "^GODOTENDE schlange=leer" "$aus/haltgegenprobe_1/godot.log"; then
  echo "ENDEPROBE Halten-Gegenprobe OK: ohne Halten war die Schlange beim X leer ($(grep -aoE 'GODOTENDE schlange=[a-z]+ wartet_ms=[0-9]+' "$aus/haltgegenprobe_1/godot.log" | tail -n 1))"
else
  echo "FEHLER: Halten-Gegenprobe: ohne Halten blieb die Schlange voll, der Beleg ist blind"; rot=1
fi
EINGABEN=3000
for i in $(seq 1 "$L"); do
  lauf last "$i" --schlange-ohne-halten
  case "$LETZT" in HAENGT|139) echo "FEHLER: Last-Probe $i: $LETZT"; rot=1;; esac
  lauf last_ohne "$i" --ende-ohne-aufraeumen --schlange-ohne-halten
done
EINGABEN=0
if [ "$L" -gt 0 ]; then
  echo "ENDEPROBE Last-Probe ($L je Fassung): rc 139 mit Aufraeumen ${rc139[last]:-0}, ohne ${rc139[last_ohne]:-0}; resources still in use mit ${resinuse[last]:-0}, ohne ${resinuse[last_ohne]:-0}"
fi
echo "ENDEPROBE resources still in use (Laeufe): probe ${resinuse[probe]:-0}, blockerprobe ${resinuse[blockerprobe]:-0}"
if [ ${#zeiten[@]} -gt 0 ]; then
  sortiert=$(printf '%s\n' "${zeiten[@]}" | sort -n | tr '\n' ' ')
  echo "ENDEPROBE Ende-Zeit nach dem X (ms, alle Laeufe sortiert): $sortiert"
fi
echo "ENDEPROBE Abstuerze rc 139 (SL 641): $absturz"
[ "$rot" -eq 0 ] && echo "ENDEPROBE OK: $N von $N enden, $B von $B Blockerproben enden, $M von $M Gegenproben (mit Blocker) haengen, $LP von $LP Ladeproben enden, $LP von $LP Lade-Gegenproben haengen, $ZP von $ZP Zeichenproben enden, $ZP von $ZP Zeichen-Gegenproben haengen, frueh ($FRUEHE s) enden" || echo "FEHLER: Ende-Probe rot"
exit $rot
