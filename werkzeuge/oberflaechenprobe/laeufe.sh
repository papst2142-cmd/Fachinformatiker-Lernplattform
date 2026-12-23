#!/bin/bash
# Weisung EE-W1 (gemeinsame Oberflaechen-Probe): n Laeufe je Weg, alle gezaehlt (keiner wird verworfen oder wiederholt).
#   laeufe.sh werkzeug <Ansicht-Programm> <n> <aus.jsonl> [Godot-Schalter ...]  -> abwechselnd eigen/godot (gleiche Drift)
#   laeufe.sh lernen   <Spiel-Programm>   <n> <aus.jsonl> [Godot-Schalter ...]  -> Szene res://Lernen/LernStart.tscn
# Jeder Lauf haengt eine Zeile an <aus.jsonl> an (OBERFLAECHENPROBE bzw. LERNPROBE); fehlt sie, ist der Lauf rot (Rueckgabe 1,
# Protokoll des Laufs in <aus.jsonl>.lauf<i>.log). Godot-Schalter (z. B. --rendering-driver opengl3) stehen vor "--".
set -uo pipefail
art=$1; prog=$2; n=$3; aus=$4; shift 4
fehler=0
lauf() { # $1 Nummer, Rest: Argumente
  local i=$1; shift
  local vorher; vorher=$(wc -l < "$aus" 2>/dev/null || echo 0)
  timeout 300 "$prog" "$@" > "$aus.lauf$i.log" 2>&1
  local rc=$?
  local nachher; nachher=$(wc -l < "$aus" 2>/dev/null || echo 0)
  if [ "$nachher" -le "$vorher" ]; then
    echo "FEHLER: Lauf $i ohne Ergebnis (Rueckgabe $rc), Protokoll $aus.lauf$i.log"; tail -n 30 "$aus.lauf$i.log"; fehler=1
  else echo "Lauf $i: $(tail -n 1 "$aus" | cut -c1-240)"; fi
}
touch "$aus"
# ganzer Pfad: Godot unter Windows rechnet einen relativen Pfad vom Ordner des Programms aus (Lauf 1 der Probe)
aus="$(cd "$(dirname "$aus")" && pwd)/$(basename "$aus")"
# Windows (Git-Bash): Godot ist ein natives Programm und braucht den Pfad als Windows-Pfad
ausn=$aus; if command -v cygpath > /dev/null; then ausn=$(cygpath -w "$aus"); fi
for i in $(seq 1 "$n"); do
  case "$art" in
    werkzeug)
      lauf "$i-eigen" "$@" -- --oberflaechenprobe --weg eigen --aus "$ausn"
      lauf "$i-godot" "$@" -- --oberflaechenprobe --weg godot --aus "$ausn" ;;
    lernen)
      lauf "$i" res://Lernen/LernStart.tscn "$@" -- --messen --aus "$ausn" ;;
    *) echo "FEHLER: unbekannte Art $art"; exit 2 ;;
  esac
done
exit $fehler
