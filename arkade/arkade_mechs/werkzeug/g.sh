#!/bin/bash
# g.sh Probe...  mit Bild
cd /home/user/fachinformatiker-lernplattform/arkade/arkade_mechs
E=$(werkzeug/chk.sh); [ -n "$E" ] && { echo "$E"; exit 1; }
VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json GALLIVM_PERF=no_lod_ellipse timeout ${TO:-110} xvfb-run -a -s "-screen 0 1920x1080x24" /tmp/gd/Godot_v4.8-stable_linux.x86_64 --audio-driver Dummy --path . --windowed --resolution ${RES:-1280x720} -- "$@" 2>&1 | grep -vE "^Godot|^Vulkan|^$|GAMMA|PRIMARIES" | head -${Z:-30}
