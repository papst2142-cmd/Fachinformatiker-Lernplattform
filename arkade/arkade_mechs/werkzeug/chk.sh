#!/bin/bash
# Schnelle Pruefung: alle Skripte laden (ohne Bild)
cd /home/user/fachinformatiker-lernplattform/arkade/arkade_mechs
cat > /tmp/chk.gd <<'G'
extends SceneTree
func _init():
	for f in DirAccess.get_files_at("res://"):
		if f.ends_with(".gd"):
			var s = load("res://" + f)
			if s == null or not s.can_instantiate(): print("KAPUTT ", f)
	quit()
G
[ -n "$(find . -maxdepth 1 -name '*.gd' -newer .godot/global_script_class_cache.cfg)" ] && timeout 60 /tmp/gd/Godot_v4.8-stable_linux.x86_64 --headless --path . --import >/dev/null 2>&1; touch .godot/global_script_class_cache.cfg
timeout 30 /tmp/gd/Godot_v4.8-stable_linux.x86_64 --headless --path . -s /tmp/chk.gd 2>&1 | grep -E "Parse Error|Compile Error|KAPUTT|at: GDScript::reload" | awk '!s[$0]++' | head -30
