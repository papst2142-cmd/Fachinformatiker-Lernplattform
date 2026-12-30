"""Legt die vier Graubilder aus ferne.py in ein RGBA-Bild (Weisung ARK-104).

  packen.py <ordner mit den Graubildern> <ziel, z. B. arkade/arkade_lichtleiter/bilder> [motiv ...]

R/G = Licht und Deckung der nahen Ebene, B/A = Licht und Deckung der weiten. In der Deckung steckt schon der Dunst: weiter hinten duenner,
am Meeresgrund ganz weg (dort geht das Bild nahtlos in den Boden des Spiels ueber, der bei 72 m in der Wasserfarbe verschwindet).
"""
import pathlib
import sys

import numpy as np
from PIL import Image, ImageFilter

quelle, ziel = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2])
motive = sys.argv[3:] or sorted({p.name.split("_")[0] for p in quelle.glob("*_nah_licht.png")})
# so dicht steht die Ebene vorn und hinten im Wasser
DICHT = {"nah": (0.80, 0.34), "weit": (0.42, 0.14)}
UNTEN, HOEHE = 4.0, 40.0


def ebene(motiv, name):
    licht = Image.open(quelle / f"{motiv}_{name}_licht.png")
    a = np.asarray(licht, dtype=np.float32) / 255
    t = np.asarray(Image.open(quelle / f"{motiv}_{name}_tiefe.png"), dtype=np.float32) / 255
    deck = a[..., 3]
    # Blender schreibt die Farbe schon ohne die Deckung (straight alpha)
    hell, tief = a[..., 0], t[..., 0]
    # Rand auffuellen: wo nichts ist, steht die Farbe des Nachbarn, sonst gaebe es dunkle Saeume beim Verkleinern
    fuell, gew = hell * (deck > 0.5), (deck > 0.5).astype(np.float32)
    for r in (2, 8, 32):
        bf, bg = (np.asarray(Image.fromarray((x * 255).astype(np.uint8)).filter(ImageFilter.BoxBlur(r)), dtype=np.float32) / 255 for x in (fuell, gew))
        fuell, gew = np.where(gew > 0.01, fuell, bf), np.where(gew > 0.01, gew, bg)
    hell = np.where(deck > 0.5, hell, np.where(gew > 0.01, fuell / np.maximum(gew, 0.01), 0.4))
    vorn, hinten = DICHT[name]
    meter = HOEHE - UNTEN - (np.arange(a.shape[0]) + 0.5) / a.shape[0] * HOEHE
    grund = np.clip((meter + 1.5) / 7, 0, 1)[:, None]
    grund = grund * grund * (3 - 2 * grund)
    return hell, deck * (vorn + (hinten - vorn) * tief) * grund


ziel.mkdir(parents=True, exist_ok=True)
for m in motive:
    b = np.stack([*ebene(m, "nah"), *ebene(m, "weit")], 2)
    Image.fromarray((np.clip(b, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(ziel / f"ferne_{m}.png")
    print(m, b.shape)
