#!/bin/bash
# Schnelle Pruefung: alle Skripte des Spiels laden (ohne Bild). Leer = alles gut.
source "$(dirname "$0")/umgebung.sh"; arbeit || exit 1
cat > /tmp/chk.gd <<'G'
extends SceneTree
func _init():
	for f in DirAccess.get_files_at("res://arkade/arkade_mechs/"):
		if f.ends_with(".gd"):
			var s = load("res://arkade/arkade_mechs/" + f)
			if s == null or not s.can_instantiate(): print("KAPUTT ", f)
	quit()
G
timeout 60 "$G" --headless --path "$P" -s /tmp/chk.gd 2>&1 | grep -E "Parse Error|Compile Error|KAPUTT|at: GDScript::reload" | awk '!s[$0]++' | head -30
