#!/bin/bash
# Vorher bei neuen Formen: blender --background --factory-startup --python kulisse_blender.py -- kulisse.glb
# backen.sh: baut arkade/arkade_aeterna_a/modelle.res aus den GDScript-Modellen (Teil A + gemeinsame Wesen-Datei von Teil B)
set -euo pipefail
HIER=$(cd "$(dirname "$0")" && pwd); WURZEL=$(cd "$HIER/../../.." && pwd)
GODOT=${GODOT:-$HOME/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64}
P=/tmp/aeterna_backen; rm -rf "$P"; mkdir -p "$P"
cp "$HIER"/{bau.gd,figuren.gd,modelle_a.gd,backen.gd,kulisse.glb} "$P/"
printf 'config_version=5\n[application]\nconfig/name="backen"\n' > "$P/project.godot"
"$GODOT" --headless --path "$P" --import > "$P/import.log" 2>&1 || true
"$GODOT" --headless --path "$P" -s backen.gd -- "$P/modelle.res" 2>&1 | tee "$P/backen.log" | grep -E "GEBACKEN|ERROR|Error" || true
grep -q "Fehler 0" "$P/backen.log"
# Skriptfehler und leere Modelle sind rot: GDScript bricht nur die eine Funktion ab, das Backen selbst liefe sonst gruen durch
if grep -qE "SCRIPT ERROR|dreiecke=0$" "$P/backen.log"; then echo "ROT: Skriptfehler oder leeres Modell, siehe $P/backen.log"; exit 1; fi
cp "$P/modelle.res" "$WURZEL/arkade/arkade_aeterna_a/modelle.res"
grep MODELL "$P/backen.log" > "$WURZEL/arkade/arkade_aeterna_a/modelle.txt"
echo "modelle.res geschrieben"
