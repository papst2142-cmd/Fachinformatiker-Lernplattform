#!/usr/bin/env bash
# Rechnet alle Bildtafeln der Kulisse von "Neustart" (ARK-104) und legt sie in den Spielordner.
#   BLENDER=/pfad/zu/blender kulisse.sh ARBEITSORDNER      (Blender 4.5, etwa 10 Minuten auf vier Kernen)
set -euo pipefail
H=$(cd "$(dirname "$0")" && pwd); A=$(realpath -m "$1"); export MODELLE=$A/modelle; mkdir -p "$A/zellen" "$A/tafeln"
Z=$H/../../../arkade/arkade_neustart/grafik/kulisse; mkdir -p "$Z"
python3 -I "$H/modelle.py" "$MODELLE"
ZIEL=$A/zellen "$BLENDER" -b -t 4 --python-exit-code 1 --python "$H/pflanzen.py"
for i in 0 1 2 3; do NUR=schnitt_$i,wand_$i ZIEL=$A/tafeln "$BLENDER" -b -t 1 --python-exit-code 1 --python "$H/tafeln.py" & P[i]=$!; done
for p in "${P[@]}"; do wait "$p"; done
python3 -I "$H/atlas.py" "$A/zellen" "$Z"
python3 -I "$H/platten.py" "$Z"
python3 -I - "$A/tafeln" "$Z" <<'P'
import sys
from PIL import Image
for a in ("schnitt", "wand"):
    for i in range(4):
        for t, s in (("farbe", 1024), ("normale", 512), ("orm", 512)):
            Image.open(f"{sys.argv[1]}/{a}_{i}_{t}.png").convert("RGB").resize((s, s), Image.BOX).save(f"{sys.argv[2]}/{a}_{i}_{t}.png")
P
