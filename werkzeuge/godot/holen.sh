#!/bin/bash
# Phase 1 (GP-31 B, Plan GP-14 Schritt 2): Godot 4.6.3 (.NET) und die Export-Vorlagen von den offiziellen Godot-Releases
# holen und gegen fest eingetragene Pruefsummen pruefen (SHA-512 aus SHA512-SUMS.txt des Releases 4.6.3-stable; Godot
# veroeffentlicht SHA-512, das ist strenger als SHA-256). Weicht eine Datei ab: Abbruch, nichts wird ausgepackt.
#   holen.sh   (legt ~/godot und ~/.local/share/godot/export_templates/4.6.3.stable.mono an)
set -euo pipefail
V=4.6.3
U="https://github.com/godotengine/godot/releases/download/${V}-stable"
EDITOR="Godot_v${V}-stable_mono_linux_x86_64.zip"
VORLAGEN="Godot_v${V}-stable_mono_export_templates.tpz"
SHA_EDITOR=962c4f5fd3a704de36c9dedcb2f5f6c973065ac8ed8fd6e12c7ebf7e48c3852d774bcef2ccf76b50b206c0c564ceea54315e2943e76e397529923e7de680508e
SHA_VORLAGEN=6756c4c45cc711652fab0f5fbb75459f372f1f4b6cca6bb48e8953c25369418845c8cc39fcda0756effd69d0ecaf50e5653ebb9233b8e33f3bde5d8a81635168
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
