#!/bin/bash
# Eine Engine U1, Messung M1 (Plan EE-13, Weisung EE-W24): wann erreicht der Start des Godot-Programms den Velopack-Haken
# (src/Start/VelopackHaken.cs, Modul-Start des .NET-Teils), und gibt es da schon ein Fenster? Linux unter Xvfb (xdotool).
# Aufruf (in xvfb-run -s "... -noreset"): velopack_haken_linux.sh <Programm> <Ausgabeordner> <Laeufe>
# Je Lauf zwei Starts: ohne Argumente (normaler Start, nach dem Haken weiter) und mit --veloapp-install (Velopack beendet mit
# Environment.Exit). Velopack selbst ruft diese Schritte nur unter Windows auf; unter Linux zeigt der zweite Start nur, wie das
# Beenden aus dem fruehen Haken ausgeht (Variante B mit sofortigem Ende gibt es nur unter Windows, velopack_probe.sh).
# Bei Rueckgabe ausser 0 bzw. "lief" die letzten 25 Zeilen des Godot-Protokolls.
# Zeilen LAUF <art> <n> fenster_ms=<erstes Fenster> ende_ms=<Prozessende> rc=<Rueckgabe> HAKEN ms=<Haken> ...
set -uo pipefail
P=$1; A=$2; N=$3
# vollstaendiger Pfad: Godot wechselt beim Start in den Ordner des Programms (Lauf eine_engine_u1 Nr. 3)
mkdir -p "$A"; A=$(realpath "$A")
export LERNPLATTFORM_HAKEN_VELOPACK=1
lauf() { # $1 Art, $2 Nummer, Rest Argumente
  local art=$1 n=$2; shift 2
  local f="$A/haken_${art}_$n.txt"; rm -f "$f"
  local t0; t0=$(date +%s%3N)
  LERNPLATTFORM_HAKEN_PROBE=$f "$P" "$@" > "$A/godot_${art}_$n.log" 2>&1 &
  local pid=$! fenster=- ende=- rc
  for _ in $(seq 1 3000); do
    if [ "$fenster" = - ] && xdotool search --pid $pid > /dev/null 2>&1; then fenster=$(( $(date +%s%3N) - t0 )); fi
    kill -0 $pid 2>/dev/null || break
    if [ "$fenster" != - ] && [ -s "$f" ] && [ $(( $(date +%s%3N) - t0 )) -gt $(( fenster + 1500 )) ]; then break; fi
    sleep 0.01
  done
  if kill -0 $pid 2>/dev/null; then kill $pid; wait $pid 2>/dev/null; rc=lief; else wait $pid; rc=$?; ende=$(( $(date +%s%3N) - t0 )); fi
  echo "LAUF $art $n fenster_ms=$fenster ende_ms=$ende rc=$rc $(tr '\n' ' ' < "$f" 2>/dev/null)"
  case "$rc" in 0|lief) ;; *) grep -av "^ALSA" "$A/godot_${art}_$n.log" | tail -n 25 | cut -c1-250 | sed 's/^/  | /' ;; esac
}
for n in $(seq 1 "$N"); do
  lauf normal "$n"
  lauf install "$n" --veloapp-install 1.0.0
done
