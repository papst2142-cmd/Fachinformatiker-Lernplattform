#!/bin/bash
# r3.sh szene datei [angaben]
cd /home/user/fachinformatiker-lernplattform/arkade/arkade_mechs
VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json GALLIVM_PERF=${GP-nopt} timeout ${TO:-110} xvfb-run -a -s "-screen 0 1920x1080x24" /tmp/gd/Godot_v4.8-stable_linux.x86_64 --audio-driver Dummy --path . --windowed --resolution ${RES:-1920x1080} -- mx3 "$@" > $2.log 2>&1
grep -vE "ton\/|get_files_at|backtrace|_ready|^Godot|^Vulkan|^$|GAMMA|PRIMARIES" $2.log | head -${Z:-30}
