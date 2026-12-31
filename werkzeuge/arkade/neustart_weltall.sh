#!/usr/bin/env bash
# Rechnet das Weltall hinter der Station von "Neustart" als Bild (neustart_weltall.gd): neustart_weltall.sh [Zieldatei]
# GODOT = Editor Godot 4.8 .NET (Vorgabe wie in arkade.sh). Ohne Grafikchip vorher VK_ICD_FILENAMES auf lavapipe setzen.
set -euo pipefail
HIER=$(cd "$(dirname "$0")" && pwd)
GODOT=${GODOT:-$HOME/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64}
ZIEL=$(realpath -m "${1:-$HIER/../../arkade/arkade_neustart/grafik/weltall.webp}")
LEER=$(mktemp -d)
trap 'rm -rf "$LEER"' EXIT
printf 'config_version=5\n[application]\nconfig/name="Neustart Weltall"\n' > "$LEER/project.godot"
xvfb-run -a -s "-screen 0 1280x800x24" "$GODOT" --path "$LEER" --audio-driver Dummy --script "$HIER/neustart_weltall.gd" -- "$ZIEL"
