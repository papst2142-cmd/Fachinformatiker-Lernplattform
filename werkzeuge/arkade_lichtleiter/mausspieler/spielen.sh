#!/usr/bin/env bash
# Spielt „Lichtleiter“ mit echter Maus und echten Tasten ganz durch. Aufruf: spielen.sh <Ordner mit programm/ und paket/> <Ergebnisordner> [Ruhig|Normal] [endlos]
# [weitere Angaben an das Spiel]. Braucht xvfb-run und xdotool; laeuft in echter Zeit. Der Speicherordner ist leer, wie beim ersten Start.
set -euo pipefail
hier=$(cd "$(dirname "$0")" && pwd)
bau=$(realpath "$1"); mkdir -p "$2"; aus=$(realpath "$2"); stufe=${3:-Normal}; endlos=${4:-}; shift $(($# < 4 ? $# : 4))
dotnet build -c Release -v q -nologo "$hier/Lichtleiter.Mausspieler.csproj"
export aus bau stufe endlos hier XDG_DATA_HOME="$aus/daten"
rm -f "$aus/mitschrift.txt"
xvfb-run -a -s "-screen 0 ${GROESSE:-960x600}x24" bash -c '
  LIBGL_ALWAYS_SOFTWARE=1 "$bau/programm/ArkadeWirt" --rendering-method gl_compatibility --resolution '"${GROESSE:-960x600}"' --position 0,0 -- --kennung arkade_lichtleiter --paket "$bau/paket" --mitschrift "$aus/mitschrift.txt" "$@" > "$aus/spiel.log" 2>&1 &
  spiel=$!
  for i in $(seq 200); do [ -s "$aus/mitschrift.txt" ] && break; sleep 0.2; done
  # ohne Fensterverwaltung hat das Fenster sonst erst nach dem ersten Klick den Fokus
  xdotool search --name . windowfocus %@ || true
  dotnet "$hier"/bin/Release/*/Lichtleiter.Mausspieler.dll "$hier/../../../arkade/arkade_lichtleiter" "$aus/mitschrift.txt" "$stufe" $endlos; r=$?
  kill $spiel 2>/dev/null || true; exit $r' _ "$@" | tee "$aus/ergebnis.txt"
