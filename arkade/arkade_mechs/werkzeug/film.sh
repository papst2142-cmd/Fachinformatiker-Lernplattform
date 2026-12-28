#!/bin/bash
# film.sh <zielordner> [gegner]: Videos nach ARK-97 aus film.gd: ganzer Durchgang (normal) und Zeitlupe (ein Drittel) aus dem Kampf. LUPE="ab bis" in Sekunden nach dem Gong (Fenster LUPE in film.gd).
source "$(dirname "$0")/umgebung.sh"; Z=${1:?Zielordner fehlt}; mkdir -p "$Z"; R=${ROH:-/tmp/film_roh}
if [ -z "$NURSCHNITT" ]; then rm -rf "$R"; mkdir -p "$R"; arbeit || exit 1
GALLIVM_PERF=nopt xvfb-run -a -s "-screen 0 1280x720x24" "$G" --audio-driver Dummy --fixed-fps 60 --path "$P" --windowed --resolution 1280x720 -- --kennung arkade_mechs --grafik hoch --mx film "$R" ${2:-1} 2>&1 | grep --line-buffered -E "SCRIPT|FEHLER|KAUF|KAMPF|FILM|at:.*gd" | tee "$R.txt"; fi
A=$(grep -oP "KAMPF ab Bild \K\d+" "$R.txt"); set -- ${LUPE:-2 11}
liste() { python3 -I - "$R" "$@"; }
liste normal <<'E2' > "$R.normal"
import os, sys
for f in sorted(os.listdir(sys.argv[1])):
    if int(f[1:7]) % 2 == 0: print(f"file '{sys.argv[1]}/{f}'\nduration {1/30:.6f}")
E2
liste "$((A + 144 + $1 * 60))" "$((A + 144 + $2 * 60))" <<'E2' > "$R.lupe"
import os, sys
for f in sorted(os.listdir(sys.argv[1])):
    if int(sys.argv[2]) <= int(f[1:7]) < int(sys.argv[3]): print(f"file '{sys.argv[1]}/{f}'\nduration 0.05")
E2
for q in "normal 30 1_Durchgang_normal" "lupe 20 2_Kampf_Zeitlupe"; do set -- $q; ffmpeg -y -loglevel error -f concat -safe 0 -i "$R.$1" -r $2 -c:v libx264 -crf 24 -preset veryfast -pix_fmt yuv420p -movflags +faststart "$Z/$3.mp4"; done; ls -l "$Z"
