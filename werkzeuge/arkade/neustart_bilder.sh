#!/usr/bin/env bash
# Rendert die Anfangs- und Schlussbilder von "Neustart" (neustart_bilder.gd): neustart_bilder.sh <Zielordner> [anfang1,schluss2]
# GODOT = Editor Godot 4.8 .NET (Vorgabe wie in arkade.sh). Ohne Grafikchip vorher VK_ICD_FILENAMES auf lavapipe setzen.
set -euo pipefail
HIER=$(cd "$(dirname "$0")" && pwd)
GODOT=${GODOT:-$HOME/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64}
ZIEL=$(mkdir -p "$1" && cd "$1" && pwd)
LEER=$(mktemp -d)
trap 'rm -rf "$LEER"' EXIT
printf 'config_version=5\n[application]\nconfig/name="Neustart Bilder"\n[display]\nwindow/size/viewport_width=1600\nwindow/size/viewport_height=900\n' > "$LEER/project.godot"
xvfb-run -a -s "-screen 0 1920x1080x24" "$GODOT" --path "$LEER" --audio-driver Dummy --script "$HIER/neustart_bilder.gd" -- "$ZIEL" "$HIER/../../arkade/arkade_neustart/grafik" ${2:+"$2"}
