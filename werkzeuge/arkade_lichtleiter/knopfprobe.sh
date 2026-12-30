#!/usr/bin/env bash
# Knopfprobe von „Lichtleiter“ (ARK-95): jeder Knopf jeder Tafel in jedem Auswahlzustand, mit Maus, Tasten und Controller am PC und mit Finger und
# Controller am Tablet; am Ende geht es mit jedem Geraet wirklich zurueck zur Halle, und das Programm muss davon von selbst mit 0 enden. Danach die Gegenprobe: ein Knopf, der nur in einem Zustand tot ist,
# muss mit jedem Geraet genau einen Fehler geben. Aufruf: knopfprobe.sh <Ordner mit programm/ und paket/> [Ordner fuer die Protokolle].
# Braucht xvfb-run. Rueckgabe 0 = alles gruen.
set -euo pipefail
bau=$(realpath "$1"); aus=${2:-$(mktemp -d)}; mkdir -p "$aus"; aus=$(realpath "$aus")
export bau aus
lauf() { # Name, Groesse, Geraet, weitere Angaben
  local name=$1 groesse=$2 geraet=$3; shift 3
  rm -rf "$aus/heim_$name"
  XDG_DATA_HOME="$aus/heim_$name" LIBGL_ALWAYS_SOFTWARE=1 LP_NUM_THREADS=1 timeout 1500 xvfb-run -a -s "-screen 0 1300x820x24" "$bau/programm/ArkadeWirt" \
    --rendering-method gl_compatibility --resolution "$groesse" --fixed-fps 60 -- --kennung arkade_lichtleiter --paket "$bau/paket" --stumm --knopfprobe "$geraet" "$@" > "$aus/$name.log" 2>&1
  local ende=$?
  local zeile; zeile=$(grep -E "^KNOPFPROBE (gruen|ROT)" "$aus/$name.log" || echo "KNOPFPROBE ROT ohne Ende")
  if grep -qE "Unhandled|Exception|SCRIPT ERROR" "$aus/$name.log"; then ende=9; zeile="$zeile, AUSNAHME im Protokoll"; fi
  grep -q "^WIRT Beendet" "$aus/$name.log" || { ende=8; zeile="$zeile, NICHT zurueck in der Halle"; }
  if [[ $name == gegenprobe* ]]; then
    if [ $ende = 0 ] && grep -q "^KNOPFPROBE ROT .*, 1 Fehler," <<< "$zeile"; then echo "gruen $name: der tote Knopf faellt auf"; else echo "ROT $name (Ende $ende): $zeile"; fi
  else
    if [ $ende = 0 ] && [[ $zeile == "KNOPFPROBE gruen "* ]]; then echo "gruen $name: ${zeile#KNOPFPROBE gruen }"; else echo "ROT $name (Ende $ende): $zeile"; grep "^KNOPFPROBE FEHLER" "$aus/$name.log" | head -40 || true; fi
  fi
}
export -f lauf
tot="Bestenliste ab 1: Liste 1, ruhig, Zeit|1 bis 30"
printf '%s\0' "lauf pc_maus 768x432 Maus" "lauf pc_tasten 768x432 Tasten" "lauf pc_controller 768x432 Controller" "lauf tablet_finger 691x432 Finger --touch" "lauf tablet_controller 691x432 Controller --touch" \
  "lauf gegenprobe_maus 768x432 Maus --knopfprobe-kaputt '$tot'" "lauf gegenprobe_tasten 768x432 Tasten --knopfprobe-kaputt '$tot'" \
  "lauf gegenprobe_controller 768x432 Controller --knopfprobe-kaputt '$tot'" "lauf gegenprobe_finger 691x432 Finger --touch --knopfprobe-kaputt '$tot'" |
  xargs -0 -P "${GLEICHZEITIG:-4}" -I{} bash -c '{}' | tee "$aus/ergebnis.txt"
if grep -q '^ROT' "$aus/ergebnis.txt" || [ "$(grep -c '^gruen' "$aus/ergebnis.txt")" != 9 ]; then echo "KNOPFPROBE ROT"; exit 1; fi
echo "KNOPFPROBE GRUEN"
