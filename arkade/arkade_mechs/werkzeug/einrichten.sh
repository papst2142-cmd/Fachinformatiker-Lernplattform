#!/bin/bash
# einrichten.sh: neuer Container. Godot 4.8 .NET mit Vorlagen (werkzeuge/godot/holen.sh), .NET 10, xvfb, ImageMagick, Wine.
W=$(cd "$(dirname "$0")/../../.." && pwd)
apt-get update -qq; apt-get install -y -qq dotnet-sdk-10.0 xvfb imagemagick wine64 wine xdotool >/tmp/apt.log 2>&1
[ -x ~/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64 ] || bash "$W/werkzeuge/godot/holen.sh"
which dotnet Xvfb wine convert
