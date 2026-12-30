#!/bin/bash
# g.sh Probe...  mit Bild (lavapipe, Fenster)
source "$(dirname "$0")/umgebung.sh"; E=$(bash "$(dirname "$0")/chk.sh"); [ -n "$E" ] && { echo "$E"; exit 1; }
GALLIVM_PERF=no_lod_ellipse timeout ${TO:-110} xvfb-run -a -s "-screen 0 1920x1080x24" "$G" --audio-driver Dummy --path "$P" --windowed --resolution ${RES:-1280x720} -- --kennung arkade_mechs --grafik ${STUFE:-hoch} --mx "$@" 2>&1 | grep -vE "^Godot|^Vulkan|^$|GAMMA|PRIMARIES|^\s+\[[0-9]+\]|C# backtrace" | head -${Z:-30}
