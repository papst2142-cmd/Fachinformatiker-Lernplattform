#!/usr/bin/env python3
"""Rueckansichten der zehn Arten vergleichen (MX-W10 Fund 1).
Aufruf: rueckvergleich.py <bild> <bild> ...   Rot (Ende 1), wenn mehr als eine Art zwei gleich grosse helle Lampen nebeneinander am Ruecken traegt.
Gesucht sind runde, fast weisse Flecken mit blauem Rand im Bereich des Rumpfs. Gegenprobe: die Bilder aus MX-4b."""
import sys
from pathlib import Path
import numpy as np
from PIL import Image

def gebiete(maske):
    """zusammenhaengende Gebiete: (Flaeche, y0, y1, x0, x1)"""
    offen = set(zip(*(k.tolist() for k in np.nonzero(maske))))
    while offen:
        start = offen.pop()
        rand, teil = [start], [start]
        while rand:
            y, x = rand.pop()
            for n in ((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)):
                if n in offen:
                    offen.remove(n)
                    rand.append(n)
                    teil.append(n)
        ys, xs = [q[0] for q in teil], [q[1] for q in teil]
        yield len(teil), min(ys), max(ys) + 1, min(xs), max(xs) + 1

def flecken(datei):
    b = np.asarray(Image.open(datei).convert("RGB"))
    h, w = b.shape[:2]
    o = []
    for a, y0, y1, x0, x1 in gebiete(b.min(axis=2) > 205):
        bh, bw = y1 - y0, x1 - x0
        mx, my = (x0 + x1) / 2 / w, (y0 + y1) / 2 / h
        if a < 0.0002 * w * h or not 0.6 < bh / bw < 1.67 or a < 0.62 * bh * bw: continue      # klein oder nicht rund
        if not (0.3 < mx < 0.7 and 0.12 < my < 0.62): continue      # nicht am Rumpf
        o.append((mx, my, (bw / w + bh / h) / 2))
    return o

def lampenpaar(datei):
    f = flecken(datei)
    for i, a in enumerate(f):
        for c in f[i + 1:]:
            if abs(a[1] - c[1]) < 0.05 and 0.6 < a[2] / c[2] < 1.67 and abs(a[0] - c[0]) < 0.25: return True
    return False

paare = [Path(d).stem for d in sys.argv[1:] if lampenpaar(d)]
print(f"RUECKEN {len(sys.argv) - 1} Bilder, Lampenpaar bei {len(paare)}: {', '.join(paare) or 'keinem'}")
sys.exit(1 if len(paare) > 1 else 0)
