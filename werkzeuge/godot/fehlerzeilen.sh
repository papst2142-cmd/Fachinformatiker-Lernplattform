#!/usr/bin/env bash
# Weisung L-77 (SL 597): bei einem roten Godot-Export (Android/Gradle, Mac, Windows, Linux) standen die Gruende ("What went
# wrong" von Gradle und die Zeilen danach) nur im Artefakt; Chat kann Artefakte nicht laden. Dieses Werkzeug schreibt die
# Fehlerzeilen eines Export-Protokolls direkt ins Job-Protokoll: alle Treffer der Fehlermuster (hoechstens 40) und zu jedem
# "What went wrong" die folgenden <n> Zeilen (Vorgabe 15, hoechstens 6 Bloecke). Nur Ausgabe, Rueckgabe immer 0.
#   fehlerzeilen.sh <protokoll> [n]      fehlerzeilen.sh selbsttest
set -u

zeigen() {
  local log=$1 n=${2:-15}
  if [ ! -f "$log" ]; then echo "Fehlerzeilen: $log fehlt"; return 0; fi
  echo "Fehlerzeilen aus $log ($(wc -l < "$log" | tr -d ' ') Zeilen):"
  grep -anE "What went wrong|FEHLER: ZEITGRENZE|^Wachhund\\| Wachhund:|FAILURE:|BUILD FAILED|error:|ERROR|Exception|Caused by|Execution failed" "$log" \
    | grep -av "project icon\|EditorSettings not\|include_filter\|exclude_filter" | head -n 40 | cut -c1-400 || true
  if grep -aq "What went wrong" "$log"; then
    echo "Fehlerzeilen: je \"What went wrong\" die folgenden $n Zeilen:"
    awk -v n="$n" '/What went wrong/ { if (++b > 6) exit; r = n + 1; print "  ---" } r > 0 { print "  | " substr($0, 1, 400); r-- }' "$log"
  fi
  return 0
}

if [ "${1:-}" = "selbsttest" ]; then
  d=$(mktemp -d)
  printf 'Zeile 1\nFAILURE: Build failed with an exception.\n\n* What went wrong:\nExecution failed for task :app:mergeDexRelease.\n> Grund in Zeile 6\n> Grund in Zeile 7\n\n* Try:\n' > "$d/rot.log"
  a=$(zeigen "$d/rot.log" 3)
  echo "$a" | grep -q "^  | Execution failed for task :app:mergeDexRelease.$" || { echo "Selbsttest rot: Zeile nach What went wrong fehlt"; echo "$a"; exit 1; }
  echo "$a" | grep -q "^  | > Grund in Zeile 6$" || { echo "Selbsttest rot: Folgezeile fehlt"; echo "$a"; exit 1; }
  if echo "$a" | grep -q "Try:"; then echo "Selbsttest rot: mehr als n Zeilen"; echo "$a"; exit 1; fi
  # Gegenprobe: Protokoll ohne Fehler hat keinen Block und keine Treffer
  printf 'alles gut\n[ DONE ] savepack\n' > "$d/gruen.log"
  a=$(zeigen "$d/gruen.log")
  [ "$(echo "$a" | wc -l | tr -d ' ')" = 1 ] || { echo "Selbsttest rot: Gegenprobe zeigt Zeilen"; echo "$a"; exit 1; }
  rm -rf "$d"
  echo "Selbsttest gruen: fehlerzeilen"
  exit 0
fi

zeigen "${1:?Protokoll fehlt}" "${2:-15}"
