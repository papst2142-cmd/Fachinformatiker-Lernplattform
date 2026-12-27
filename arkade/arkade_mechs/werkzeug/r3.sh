#!/bin/bash
# r3.sh szene datei [angaben]   Bildszenen aus bilder3.gd
source "$(dirname "$0")/umgebung.sh"; arbeit || exit 1
GALLIVM_PERF=${GP-nopt} timeout ${TO:-110} xvfb-run -a -s "-screen 0 1920x1080x24" "$G" --audio-driver Dummy --path "$P" --windowed --resolution ${RES:-1920x1080} -- --kennung arkade_mechs --grafik ${STUFE:-hoch} --mx mx3 "$@" > $2.log 2>&1
grep -vE "ton\/|get_files_at|backtrace|_ready|^Godot|^Vulkan|^$|GAMMA|PRIMARIES|^\s+\[[0-9]+\]" $2.log | head -${Z:-30}
