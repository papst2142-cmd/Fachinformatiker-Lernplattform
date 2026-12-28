#!/bin/bash
# backen.sh: baut die Modelle und Karten von arkade/arkade_aeterna_b aus den GDScript-Quellen in diesem Ordner, Drachen und Wesen in Blender 5.2 (drache.py, wesen.py)
set -euo pipefail
HIER=$(cd "$(dirname "$0")" && pwd); ZIEL=$(cd "$HIER/../../.." && pwd)/arkade/arkade_aeterna_b
BLENDER=${BLENDER:-$HOME/blender/b/blender}
GODOT=${GODOT:-$HOME/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64}
P=$(mktemp -d /tmp/aeterna_b_backen.XXXX); mkdir "$P/aus"
cp "$HIER"/*.gd "$P/"
printf 'config_version=5\n[application]\nconfig/name="backen"\n' > "$P/project.godot"
"$GODOT" --headless --path "$P" --import > "$P/import.log" 2>&1 || true
# Der .NET-Editor bricht in einem Projekt ohne Szene erst beim Schliessen ab; gebraucht wird nur die Liste der Klassen
[ -s "$P/.godot/global_script_class_cache.cfg" ] || { echo "ROT: Klassen nicht eingelesen, siehe $P/import.log"; exit 1; }
for figur in drache wesen; do
  "$BLENDER" -b --factory-startup --python-exit-code 1 -P "$HIER/$figur.py" -- "$P/aus" >> "$P/blender.log" 2>&1 || { tail -30 "$P/blender.log"; exit 1; }
done
"$GODOT" --headless --path "$P" -s backen.gd -- "$P/aus" > "$P/backen.log" 2>&1 || { tail -30 "$P/backen.log"; exit 1; }
# Skriptfehler sind rot: GDScript bricht nur die eine Funktion ab, das Backen liefe sonst gruen durch
if grep -E "SCRIPT ERROR|Parse Error|dreiecke=0$" "$P/backen.log" || ! grep -q "Fehler 0" "$P/backen.log"; then echo "ROT: siehe $P/backen.log"; exit 1; fi
rm "$P"/aus/wesen_*.glb "$P/aus/umlauf.json"   # nur Zwischenstand, das Spiel braucht die gebackene Fassung
mv "$P"/aus/{insel,kueste}.png "$ZIEL/grafik/"
cp "$P/aus/"* "$ZIEL/"
python3 -I "$HIER/symbole.py" "$ZIEL"
grep -E "MODELL|SOCKEL|GEBACKEN" "$P/backen.log"
grep FIGUR "$P/blender.log"
