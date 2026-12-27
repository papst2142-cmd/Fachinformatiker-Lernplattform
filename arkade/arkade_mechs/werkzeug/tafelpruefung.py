#!/usr/bin/env python3
"""Waffentafeln: ist die Wand ueberall gleich hell? (MX-W10 Fund 5)
Aufruf: tafelpruefung.py <bild> ...   Rot (Ende 1), wenn sich die Wand am Rand um mehr als 6 von 255 unterscheidet. Gegenprobe: die Tafeln aus MX-4b."""
import sys
from pathlib import Path
import numpy as np
from PIL import Image

rot = 0
for datei in sys.argv[1:]:
    b = np.asarray(Image.open(datei).convert("RGB")).astype(int)[96:-6]      # ohne Kopfzeile
    # Kacheln am linken, rechten, oberen und unteren Rand; dort stehen keine Waffen und keine Namen
    rand = [b[y:y + 20, x:x + 12] for y in range(0, len(b) - 20, 40) for x in (0, b.shape[1] - 12)]
    werte = np.array([np.median(k.reshape(-1, 3), axis=0) for k in rand])
    unterschied = int((werte.max(axis=0) - werte.min(axis=0)).max())
    rot += unterschied > 6
    print(f"{'FEHLER' if unterschied > 6 else 'GUT   '} {Path(datei).stem}: Unterschied {unterschied}")
sys.exit(1 if rot else 0)
