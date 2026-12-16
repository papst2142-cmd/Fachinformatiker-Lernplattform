#!/bin/bash
# A 1.65.0 (Weisung P12-950 Punkt 1, Nico 16.12.2026): Khronos glTF-Validator (Apache-2.0, nur Pruefwerkzeug, wird nicht
# ausgeliefert) fuer alle gebauten Figur-, Kleidungs-, Frisur- und Bewegungs-glb. Fehler = rot, Warnungen werden aufgelistet.
# Version und Pruefsumme fest; Selbsttest: eine absichtlich kaputte glb muss rot werden.
# Aufruf: bash werkzeuge/godot/gltf_pruefen.sh [ordner mit glb] (Vorgabe src/Lernplattform.Godot/figuren)
set -euo pipefail
VERSION=2.0.0-dev.3.10
SHA256=4e03dbdc3bc0d1342afd5d2d7ae341a7e3474502ccb872b02dbbaddaee0fdec6
HIER=$(cd "$(dirname "$0")" && pwd)
ORDNER=${1:-$HIER/../../src/Lernplattform.Godot/figuren}
ZIEL=${GLTF_VALIDATOR_ORDNER:-/tmp/gltf-validator-$VERSION}
if [ ! -f "$ZIEL/package/module.mjs" ]; then
  mkdir -p "$ZIEL"
  curl -fsSL --retry 4 -o "$ZIEL/paket.tgz" "https://registry.npmjs.org/gltf-validator/-/gltf-validator-$VERSION.tgz"
  echo "$SHA256  $ZIEL/paket.tgz" | sha256sum -c -
  tar -xzf "$ZIEL/paket.tgz" -C "$ZIEL"
fi
echo "glTF-Validator $VERSION (Khronos, Apache-2.0), Paket sha256 $SHA256"
node "$HIER/gltf_pruefen.mjs" "$ZIEL/package/module.mjs" "$ORDNER"
