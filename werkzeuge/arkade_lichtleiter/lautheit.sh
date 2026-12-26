#!/bin/bash
# Misst die Lautheit (EBU R 128) der Starttafel und eines Durchgangs. Rot, wenn der Start nicht deutlich leiser ist als das Spiel (Nico 24.12.2026).
# Aufruf: lautheit.sh <Ordner mit programm/ und paket/> <Aufzeichnung> [<Mission>]. Braucht ffmpeg und xvfb-run.
set -euo pipefail
BAU=$1; AUFNAHME=$2; MISSION=${3:-04_wrackfeld}; A=$(mktemp -d); trap 'rm -rf "$A"' EXIT
aufnehmen() { # <Name> <Sekunden> [Angaben an das Spiel]
  LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 700x500x24" "$BAU/programm/ArkadeWirt" --rendering-method gl_compatibility --resolution 640x400 --write-movie "$A/$1.avi" --fixed-fps 10 \
    --quit-after $(($2 * 10)) -- --kennung arkade_lichtleiter --paket "$BAU/paket" "${@:3}" > "$A/$1.log" 2>&1
  ffmpeg -nostdin -nostats -i "$A/$1.avi" -vn -af ebur128=peak=sample:framelog=info -f null - > "$A/$1.txt" 2>&1
}
aufnehmen start 12 & aufnehmen spiel 100 --mission "$MISSION" --wiedergabe "$AUFNAHME" --ab 0 & wait
python3 -I - "$A" <<'P2'
import re, sys
werte = {}
for name in ("start", "spiel"):
    text = open(f"{sys.argv[1]}/{name}.txt", encoding="utf-8").read()
    momente = sorted(float(m) for m in re.findall(r"\sM:\s*(-?[\d.]+)", text))
    werte[name] = (momente[len(momente) // 2], momente[-1])
    spitze = re.findall(r"Peak:\s*(\S+)", text)[-1]
    print(f"{name}: Mitte {werte[name][0]} LUFS, lautester Moment {werte[name][1]} LUFS, Spitze {spitze} dBFS")
gut = werte["start"][1] <= werte["spiel"][0] - 3
print("gruen: der lauteste Moment beim Start liegt mindestens 3 LU unter dem mittleren Spiel" if gut else "FEHLER: der Start ist nicht leiser als das Spiel")
sys.exit(0 if gut else 1)
P2
