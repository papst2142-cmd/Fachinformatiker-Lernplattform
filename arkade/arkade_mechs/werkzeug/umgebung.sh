# umgebung.sh (wird von den anderen Werkzeugen gelesen): Mech-Spiel auf der Arkade-Grundlage (MX-W19).
# Arbeitskopie = Wirt + Bausteine der App + arkade/arkade_mechs, angelegt von werkzeuge/arkade/arkade.sh vorbereiten.
Q=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd); W=$(cd "$Q/../.." && pwd)
P=${P_ARBEIT:-/tmp/arkade/arkade_mechs/projekt}
G=${GODOT:-$HOME/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64}
# Arbeitskopie anlegen (einmal) oder nur die Skripte und Szenen des Spiels nachziehen (schnell)
arbeit() {
  if [ ! -f "$P/ArkadeWirt.csproj" ] || [ -n "${NEU:-}" ]; then bash "$W/werkzeuge/arkade/arkade.sh" vorbereiten arkade_mechs > /tmp/mx_vorbereiten.log 2>&1 || { tail -20 /tmp/mx_vorbereiten.log; return 1; }; fi
  cp "$Q"/*.gd "$Q"/*.tscn "$Q"/arkade.json "$P/arkade/arkade_mechs/"; cp -r "$Q"/s "$P/arkade/arkade_mechs/"
  cp "$W/src/Lernplattform.Godot/src/Arkade/mechs/"*.cs "$P/src/Arkade/mechs/" 2>/dev/null
}
# Godot mit dem Spiel starten: spiel <Godot-Angaben> -- <Probe ...>
spiel() { local a=(); while [ $# -gt 0 ] && [ "$1" != "--" ]; do a+=("$1"); shift; done; shift; "$G" "${a[@]}" --path "$P" -- --kennung arkade_mechs --mx "$@"; }
export VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json
