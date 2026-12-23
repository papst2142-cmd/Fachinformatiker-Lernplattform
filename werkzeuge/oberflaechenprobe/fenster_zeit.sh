#!/bin/bash
# Weisung EE-W1 (Lern-Start Godot gegen heutige App): misst von aussen, fuer beide Programme gleich, die Zeit vom Start bis
#   a) das erste Fenster des Prozesses sichtbar ist (xdotool) und
#   b) das Bild ruhig ist: zwei Bildschirmfotos im Abstand von 150 ms gleich und nicht einfarbig (ImageMagick import).
#   fenster_zeit.sh <name> <aus.jsonl> <befehl ...>   (braucht DISPLAY, xdotool, imagemagick)
# Haengt {"teil":"lernstart","weg":<name>,"fenster_ms":..,"ruhig_ms":..} an; ohne Fenster nach 60 s: Rueckgabe 1.
set -uo pipefail
name=$1; aus=$2; shift 2
t0=$(date +%s%N)
"$@" > "$aus.$name.$$.log" 2>&1 &
pid=$!
ms() { echo $(( ($(date +%s%N) - t0) / 1000000 )); }
fenster=""
while [ -z "$fenster" ]; do
  fenster=$(xdotool search --onlyvisible --pid "$pid" 2>/dev/null | head -n 1)
  [ "$(ms)" -gt 60000 ] && { echo "FEHLER: $name ohne Fenster nach 60 s"; kill "$pid" 2>/dev/null; exit 1; }
  [ -z "$fenster" ] && sleep 0.02
done
f_ms=$(ms)
alt=""; ruhig=""
while [ -z "$ruhig" ]; do
  h=$(import -silent -window root rgb:- 2>/dev/null | sha1sum | cut -c1-40)
  bunt=$(import -silent -window root -format "%k" info: 2>/dev/null || echo 1)
  if [ -n "$alt" ] && [ "$h" = "$alt" ] && [ "${bunt:-1}" -gt 2 ]; then ruhig=$(( $(ms) - 150 )); fi
  alt=$h
  [ "$(ms)" -gt 60000 ] && { echo "FEHLER: $name nach 60 s nicht ruhig"; break; }
  [ -z "$ruhig" ] && sleep 0.15
done
import -silent -window root "$aus.$name.png" 2>/dev/null || true
kill "$pid" 2>/dev/null; sleep 1; kill -9 "$pid" 2>/dev/null
printf '{"teil":"lernstart","weg":"%s","system":"Linux","fenster_ms":%s,"ruhig_ms":%s}\n' "$name" "$f_ms" "${ruhig:-null}" >> "$aus"
echo "$name: Fenster $f_ms ms, ruhig ${ruhig:-?} ms"
