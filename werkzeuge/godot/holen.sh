#!/bin/bash
# Phase 1 (GP-31 B, Plan GP-14 Schritt 2): Godot 4.8 (.NET, seit A 1.66.2) und die Export-Vorlagen von den offiziellen Godot-Releases
# holen und gegen fest eingetragene Pruefsummen pruefen (SHA-512 aus SHA512-SUMS.txt des Releases 4.8-stable; Godot
# veroeffentlicht SHA-512, das ist strenger als SHA-256). Weicht eine Datei ab: Abbruch, nichts wird ausgepackt.
#   holen.sh   (legt ~/godot und ~/.local/share/godot/export_templates/4.8.stable.mono an)
set -euo pipefail
V=4.8
U="https://github.com/godotengine/godot/releases/download/${V}-stable"
EDITOR="Godot_v${V}-stable_mono_linux_x86_64.zip"
VORLAGEN="Godot_v${V}-stable_mono_export_templates.tpz"
SHA_EDITOR=1f1c74707951bb597000bdeaabf5b2ce3df30db558abb5c6a8acd626893bd2cce17b53bca544e1f5ef7431e24670195220e77c236cf4c6eb84e07b0dd337ca6c
SHA_VORLAGEN=50110c0834c8a5bd183aba85842d6836798084f22f25874d8289f2a4605e2192b732aba35d9298deb46314765f36f8461526fa655f0660fc58495535b130992c
HIER=$(cd "$(dirname "$0")" && pwd)
mkdir -p ~/godot ~/.local/share/godot/export_templates
cd ~/godot
bash "$HIER/laden.sh" "$PWD/$EDITOR" "$U/$EDITOR"
bash "$HIER/laden.sh" "$PWD/$VORLAGEN" "$U/$VORLAGEN"
echo "$SHA_EDITOR  $EDITOR" | sha512sum -c -
echo "$SHA_VORLAGEN  $VORLAGEN" | sha512sum -c -
unzip -q "$EDITOR" && rm "$EDITOR"
unzip -q "$VORLAGEN" && rm "$VORLAGEN"
rm -rf ~/.local/share/godot/export_templates/${V}.stable.mono
mv templates ~/.local/share/godot/export_templates/${V}.stable.mono
echo "Godot ${V} mono und Vorlagen geprueft und ausgepackt"
