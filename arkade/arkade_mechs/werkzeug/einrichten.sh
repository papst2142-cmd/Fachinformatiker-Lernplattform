# einrichten.sh: Godot, Exportvorlagen, xvfb, imagemagick, wine in einem neuen Container
mkdir -p /tmp/dl /tmp/gd
cd /tmp/dl
(apt-get update -qq; apt-get install -y -qq xvfb imagemagick wine64 wine >/tmp/apt.log 2>&1) &
B=https://github.com/godotengine/godot/releases/download/4.8-stable
curl -sSLf -O $B/Godot_v4.8-stable_linux.x86_64.zip && unzip -qo Godot_v4.8-stable_linux.x86_64.zip -d /tmp/gd
curl -sSLf -O $B/Godot_v4.8-stable_export_templates.tpz; ls -la
wait; which Xvfb wine wine64 convert; ls /tmp/gd
