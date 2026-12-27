#!/bin/bash
# Eine Engine U6 (EE-W33 Frage 1 = a, EE-W34): Android-Plugin LernUpdate (Update der einen Godot-APK) in die eingerichtete
# Gradle-Bau-Vorlage eines Godot-Projekts legen. Godot-Android-Plugin v2: Java-Quelle nach android/build/src/main/java und der
# Eintrag org.godotengine.plugin.v2.LernUpdate in android/build/src/main/AndroidManifest.xml (Gradle mischt ihn mit dem Manifest,
# das der Export in src/release schreibt; das Manifest in src/main laesst der Export stehen). Danach Export OHNE
# --install-android-build-template, sonst richtet Godot die Vorlage neu ein und der Eintrag ist weg.
#   plugin_einbauen.sh <projektordner>   (z. B. src/Lernplattform.Godot; android/build muss schon eingerichtet sein)
set -euo pipefail
p=$1
man="$p/android/build/src/main/AndroidManifest.xml"
test -f "$man" || { echo "FEHLER: $man fehlt (Bau-Vorlage nicht eingerichtet)"; exit 1; }
test -d "$p/android_plugin/java" || { echo "FEHLER: $p/android_plugin/java fehlt"; exit 1; }
mkdir -p "$p/android/build/src/main/java"
cp -r "$p/android_plugin/java/." "$p/android/build/src/main/java/"
if ! grep -q 'org.godotengine.plugin.v2.LernUpdate' "$man"; then
  grep -q "</application>" "$man" || { echo "FEHLER: $man ohne </application> (Bau-Vorlage geaendert?)"; exit 1; }
  sed -i 's#</application>#    <meta-data android:name="org.godotengine.plugin.v2.LernUpdate" android:value="io.github.papst2142cmd.lernplattform.LernUpdate" />\n    </application>#' "$man"
fi
test "$(grep -c 'org.godotengine.plugin.v2.LernUpdate' "$man")" = 1 || { echo "FEHLER: Plugin-Eintrag nicht genau einmal in $man"; exit 1; }
echo "Plugin LernUpdate in die Bau-Vorlage gelegt ($man)"
