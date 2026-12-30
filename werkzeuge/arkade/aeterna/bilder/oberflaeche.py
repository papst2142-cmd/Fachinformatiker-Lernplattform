#!/usr/bin/env python3
"""Weisung ARK-104/107: malt das EINE gemeinsame Bild der Oberflaeche (Tafeln, Knoepfe, Balken, Zeiger).

  oberflaeche.py <arkade/arkade_aeterna_a/grafik/oberflaeche.png>

Alle Rahmen liegen in einem Bild: Godot zeichnet dann alle Tafeln und Knoepfe zusammen in einem Aufruf (vorher je Rahmen einer).
Dunkles Holz mit Messingrand, passend zur Expedition. Die Felder stehen genauso in AeRahmen.cs. Selbst gemalt, keine fremden Bilder.
"""
import sys

import numpy as np
from PIL import Image, ImageDraw

F = 64          # Feld in Bildpunkten
U = 4           # vierfach malen, dann verkleinern
SPALTEN, ZEILEN = 8, 2

HOLZ = (30, 25, 19)
MESSING = (176, 137, 72)
#        name        grund            rand             deckung rand  ecke innen(hell oben, dunkel unten)
FELDER = [
    ("tafel",     (27, 27, 21), (150, 118, 66), 0.84, 2.0, 7, 0.10),
    ("gross",     (29, 25, 19), (205, 162, 84), 0.97, 2.6, 8, 0.12),
    ("meldung",   (24, 24, 19), (186, 146, 76), 0.88, 2.0, 7, 0.10),
    ("wesen",     (33, 19, 48), (164, 108, 232), 0.93, 2.0, 7, 0.10),
    ("knopf",     (62, 50, 34), (118, 92, 54), 0.96, 1.3, 5, 0.30),
    ("zeigt",     (92, 72, 44), (206, 164, 90), 0.98, 1.6, 5, 0.34),
    ("gedrueckt", (44, 34, 22), (206, 164, 90), 0.98, 1.6, 5, -0.25),
    ("gesperrt",  (38, 35, 29), (66, 60, 48), 0.80, 1.2, 5, 0.06),
    ("aktiv",     (112, 82, 36), (238, 194, 104), 0.99, 1.8, 5, 0.30),
    ("balken",    (12, 11, 9), (92, 74, 46), 0.95, 1.3, 4, -0.30),
    ("fuellung",  (226, 164, 58), (250, 212, 120), 1.0, 1.0, 4, 0.38),
]


def maserung(rng, n):
    """Holzmaserung laengs (dehnt sich in breiten Tafeln unauffaellig mit)."""
    zeilen = rng.normal(0, 1, (n, 1)).repeat(n, 1)
    zeilen = (zeilen + np.roll(zeilen, 1, 0) + np.roll(zeilen, 2, 0) + np.roll(zeilen, 3, 0)) / 4
    fein = rng.normal(0, 1, (n, max(2, n // 24))).astype(np.float32)
    fein = np.asarray(Image.fromarray(fein).resize((n, n), Image.BICUBIC))
    m = zeilen / (np.abs(zeilen).max() + 1e-6) * 0.7 + fein / (np.abs(fein).max() + 1e-6) * 0.3
    return m


def rund(n, innen, radius):
    im = Image.new("L", (n, n), 0)
    ImageDraw.Draw(im).rounded_rectangle((innen, innen, n - 1 - innen, n - 1 - innen), radius, fill=255)
    return np.asarray(im, dtype=np.float32) / 255


def feld(rng, grund, rand, deckung, dick, ecke, wulst):
    n = F * U
    luft = 1 * U                                  # 1 Bildpunkt frei, damit Nachbarfelder nie durchscheinen
    aussen = rund(n, luft, ecke * U)
    kern = rund(n, luft + dick * U, max(1, ecke - dick) * U)
    hoehe = np.linspace(1, -1, n, dtype=np.float32)[:, None].repeat(n, 1)
    farbe = np.asarray(grund, np.float32)[None, None] * (1 + 0.16 * maserung(rng, n)[..., None]) * (1 + wulst * 0.55 * hoehe[..., None])
    # Lichtkante innen oben, Schatten innen unten
    k2 = rund(n, luft + (dick + 1.0) * U, max(1, ecke - dick - 1) * U)
    kante = np.clip(kern - k2, 0, 1)
    farbe *= 1 + (kante * hoehe * (0.55 if wulst > 0 else -0.35))[..., None]
    metall = np.asarray(rand, np.float32)[None, None] * (0.86 + 0.26 * hoehe[..., None])
    bild = farbe * kern[..., None] + metall * (1 - kern[..., None])
    alpha = aussen * (kern * deckung + (1 - kern))
    aus = np.dstack([np.clip(bild, 0, 255), alpha * 255]).astype(np.uint8)
    # mit Deckung gewichtet verkleinern, sonst bekommen runde Ecken dunkle Raender
    return Image.fromarray(aus, "RGBA").convert("RGBa").resize((F, F), Image.LANCZOS).convert("RGBA")


def zeiger():
    n = F * U
    im = Image.new("RGBA", (n, n), (20, 15, 8, 0))
    pfeil = [(0, 0), (0, 27), (6.5, 21), (11, 31), (16, 28.5), (11.5, 19), (20, 18.5)]
    p = [((x + 3) * U, (y + 3) * U) for x, y in pfeil]
    d = ImageDraw.Draw(im)
    d.line(p + [p[0], p[1]], fill=(20, 15, 8, 255), width=int(3.4 * U), joint="curve")
    d.polygon(p, fill=(255, 219, 115, 255))
    return im.convert("RGBa").resize((F, F), Image.LANCZOS).convert("RGBA")


def main():
    rng = np.random.default_rng(104)
    bild = Image.new("RGBA", (SPALTEN * F, ZEILEN * F), (0, 0, 0, 0))
    for i, (_, *werte) in enumerate(FELDER):
        bild.paste(feld(rng, *werte), (i % SPALTEN * F, i // SPALTEN * F))
    i = len(FELDER)
    bild.paste(zeiger(), (i % SPALTEN * F, i // SPALTEN * F))
    bild.save(sys.argv[1])


if __name__ == "__main__":
    main()
