#!/bin/bash
# Rechnet Modelle und Toene von "Lichtleiter" neu (bau/) und legt sie in arkade/arkade_lichtleiter/. GODOT wie bei werkzeuge/arkade/arkade.sh.
set -euo pipefail
# Mit einem Ordner (Animated Fish Pack von Quaternius, darin Fish1.fbx bis Fish3.fbx) rechnet es nur die Fische um; das Originalpaket liegt nicht im Repo.
WURZEL=$(cd "$(dirname "$0")/../.." && pwd)
GODOT=${GODOT:-$HOME/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64}
A=/tmp/arkade/lichtleiter_bau; mkdir -p "$A"
cp "$WURZEL/werkzeuge/arkade_lichtleiter/bau/"* "$A/"
echo '{"sdk":{"version":"10.0.100","rollForward":"latestFeature"}}' > "$A/global.json"
cd "$A"
[ -f Lichtleiter.Bau.sln ] || { dotnet new sln -n Lichtleiter.Bau --format sln && dotnet sln Lichtleiter.Bau.sln add Lichtleiter.Bau.csproj; } > /dev/null
dotnet build Lichtleiter.Bau.sln -c Debug -v q -nologo -clp:NoSummary
"$GODOT" --headless --path . --import > import.log 2>&1 || { tail -20 import.log; exit 1; }
"$GODOT" --headless --path . -- "$WURZEL/arkade/arkade_lichtleiter" "$@"
