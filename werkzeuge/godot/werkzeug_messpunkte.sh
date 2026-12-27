#!/bin/bash
# S 0.84.0 (Weisung GU-45l/45n, Gegenliste der alten 3D-Ansicht): was der Start-Test des Werkzeugs bisher an seiner alten 3D-Ansicht
# gemessen hat, misst jetzt das 3D-Fenster selbst, mit denselben Grenzen (400 ms bis zum neuen Bild, Zaehlung der Grenzen gegen das Bild):
#   teilbau   Aenderungen in Stadt 1 (setzen, drehen, verschieben, loeschen), dazu Bytes gegen eine frische Rechnung
#   leer      Aenderungen auf leerer Karte (Strasse, Zebrastreifen, Haltestelle, Ampel, Kurve, Kreisverkehr, Wasser, Huegel, Bahn, Reihe, Pinsel)
#   innen     Raum noch einmal oeffnen, Moebel setzen, verschieben, drehen, loeschen
#   entwurf   Teil im Gebaeude-Editor setzen
#   grenzen   gezeichnete Dreiecke/Aufrufe der Gesamtansicht nie mehr als gezaehlt
#   wechsel   Jahreszeit, Fest und Stadt im selben Fenster (Bild gleich einem frischen Start)
#   werkzeug_messpunkte.sh <Ansicht> <ausgabeordner> [teile...]     (Linux, unter Xvfb)
set -uo pipefail
A=$(realpath "$1"); aus=$(realpath -m "$2"); shift 2
[ $# -gt 0 ] || set -- teilbau leer innen entwurf grenzen wechsel
export XDG_DATA_HOME="$aus/daten_godot"
rot=0
lauf() { # name argumente...
  local n=$1 s=$SECONDS rc; shift
  rm -rf "${aus:?}/$n"; mkdir -p "$aus/$n/daten" "$aus/$n/bilder"
  timeout 900 "$A" --rendering-driver opengl3 --resolution 1280x720 -- --daten "$aus/$n/daten" "$@" > "$aus/$n/godot.log" 2>&1; rc=$?
  echo "== $n: rc $rc, $((SECONDS - s)) s"
  [ $rc -eq 0 ] || rot=1
  grep -aE "FEHLER|SCRIPT ERROR|^WECHSELPROBE|^BAUPROBE Zaehlung|^TEILBAU [A-Z][a-z]+ [a-z]+ [0-9]|^TEILBAU ERGEBNIS|^NEUBAU " "$aus/$n/godot.log" | cut -c1-300
  # Patch 2 Teil 1 (Weisung GU-45av): Godot-Monitore der 3D-Ansicht (nur Angabe, keine Grenze, gelesen hoechstens alle 10 s)
  grep -aE "^MONITORE|^Godot-Monitore je 10 s|^  [0-9][0-9]:[0-9][0-9]:[0-9][0-9] .*neu uebersetzt" "$aus/$n/godot.log" | head -n 8 | cut -c1-400 || true
}
messpunkt() { # name lauf muster
  local ms; ms=$(grep -aoE "$3 [0-9]+ ms" "$aus/$2/godot.log" | grep -oE "[0-9]+ ms$" | grep -oE "[0-9]+" | tail -n 1)
  if [ -z "$ms" ]; then echo "MESSPUNKT $1: FEHLT"; rot=1
  elif [ "$ms" -gt 400 ]; then echo "MESSPUNKT $1: $ms ms UEBER DER GRENZE 400 ms"; rot=1
  else echo "MESSPUNKT $1: $ms ms (Grenze 400 ms)"; fi
}
for teil in "$@"; do
  case $teil in
    teilbau) lauf teilbau --bauprobe "$aus/teilbau/bilder" --teilbau-folge
      grep -aq "ueber der Grenze: keine, Bytes ungleich: keine" "$aus/teilbau/godot.log" || rot=1;;
    leer) lauf leer --bauprobe "$aus/leer/bilder" --teilbau-folge --teilbau-leer
      grep -aq "ueber der Grenze: keine, Bytes ungleich: keine" "$aus/leer/godot.log" || rot=1;;
    innen) lauf innen --innenprobe "$aus/innen/bilder" --innenprobe-zweimal
      messpunkt "Innenraum 3D oeffnen" innen "erstes Oeffnen"; messpunkt "Innenraum 3D nach Aenderung" innen "Raum nach Aenderung"; messpunkt "Innenraum 3D wieder oeffnen" innen "zweites Oeffnen"
      for m in verschieben drehen loeschen; do messpunkt "Innenraum 3D Moebel $m" innen "Moebel $m"; done;;
    entwurf) lauf entwurf --entwurfprobe "$aus/entwurf/bilder"
      messpunkt "Gebaeude entwerfen, Teil setzen" entwurf "Vorschau";;
    grenzen) lauf grenzen --bauprobe "$aus/grenzen/bilder" --bauprobe-leisten --jahreszeit winter --fest weihnachten
      grep -aq "BAUPROBE Zaehlung: .* passt" "$aus/grenzen/godot.log" || rot=1;;
    wechsel) lauf wechsel --fassung 1 --wechselprobe "$aus/wechsel/bilder" --wechselfolge winter/weihnachten,fassung:0
      lauf frisch1 --fassung 1 --wechselprobe "$aus/frisch1/bilder" --jahreszeit winter --fest weihnachten
      lauf frisch2 --fassung 0 --wechselprobe "$aus/frisch2/bilder" --jahreszeit winter --fest weihnachten
      for i in 1 2; do
        if cmp -s "$aus/wechsel/bilder/w$i.png" "$aus/frisch$i/bilder/w0.png"; then echo "Wechsel $i: Bild gleich einem frischen Start"
        else echo "Wechsel $i: Bild ANDERS als ein frischer Start"; rot=1; fi
      done
      cmp -s "$aus/wechsel/bilder/w0.png" "$aus/wechsel/bilder/w1.png" && { echo "Wechsel 1: Bild gleich dem alten (Wahl ohne Wirkung)"; rot=1; };;
  esac
done
echo "Werkzeug-Messpunkte: $([ $rot = 0 ] && echo gruen || echo rot)"
exit $rot
