#!/usr/bin/env python3
"""kulisse.py <ordner mit den ambientCG-Bildern> <zielordner>: malt die Bilder der Kulisse von "Die Drachen" (Weisung ARK-107).

stoffe.png  Hoehen vier kachelnder Stoffe: R Fels, G Rinde, B Laub, A Mauerwerk (welt.gdshader)
gras.webp, weg.webp, fels.webp  Boden: Farbe von Grass004, Ground037, Rock030, in der Deckung (A) die Hoehe dazu; so kostet das Relief keine Abfrage (boden.gdshader)
flecken.png Helle und dunkle Flecken der Wiese, 107 m breit, grob und fein halb und halb (boden.gdshader)
wiese.png   Blumen und Klee, A = Deckung (boden.gdshader)
wellen.png  RG Neigung der Wellen, B Schaum (wasser.gdshader)
ferne_*.png Berge und Wolken rund um eine Karte, A = Deckung (himmel.gdshader); 120 Grad breit, kachelt waagrecht

Die ambientCG-Bilder (CC0): je <Name>_1K-JPG.zip von https://ambientcg.com/get?file=<Name>_1K-JPG.zip, entpackt nach <ordner>/<Name>/
fuer Grass004, Ground037, Rock030, Rock035 und Bark012. Alles andere ist gerechnet, mit fester Saat."""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

QUELLE, ZIEL = Path(sys.argv[1]), Path(sys.argv[2])


def hoehen(name, art="Displacement"):
    return np.asarray(Image.open(QUELLE / name / f"{name}_1K-JPG_{art}.jpg").convert("L"), np.float32) / 255


def rausch(b, h, saat, steil, von=1.0, bis=1e9, streck=1.0):
    """Kachelndes Rauschen (Mittel 0, Streuung 1); steil = wie schnell feine Anteile schwaecher werden."""
    fx, fy = np.fft.rfftfreq(b) * b, np.fft.fftfreq(h)[:, None] * h * streck
    f = np.hypot(fx, fy)
    spektrum = np.where((f >= von) & (f <= bis), np.maximum(f, 1e-6) ** -steil, 0)
    n = np.fft.irfft2(np.fft.rfft2(np.random.default_rng(saat).standard_normal((h, b))) * spektrum, (h, b))
    return ((n - n.mean()) / n.std()).astype(np.float32)


def weich(f, r):
    """Kachelnder Weichzeichner."""
    h, b = f.shape
    g = np.exp(-2 * (np.pi * r) ** 2 * (np.fft.rfftfreq(b) ** 2 + np.fft.fftfreq(h)[:, None] ** 2))
    return np.fft.irfft2(np.fft.rfft2(f) * g, (h, b)).astype(np.float32)


def gleich(f, streuung=0.19, gross=70):
    """Mittel 0,5 und feste Streuung, ohne grosse Flecken: so bleibt die Farbe aus der Ecke erhalten und die Kachel faellt nicht auf."""
    f = f - 0.8 * weich(f, gross)
    return np.clip(0.5 + (f - f.mean()) / f.std() * streuung, 0.04, 1)


def speichern(name, *kanaele):
    bild = np.stack([np.clip(k, 0, 1) for k in kanaele], -1)
    Image.fromarray((bild * 255 + 0.5).astype(np.uint8)).save(ZIEL / name)
    print("BILD", name, bild.shape)


def boden(name, quelle):
    """Farbe und Hoehe eines Bodens in einem Bild."""
    farbe = Image.open(QUELLE / quelle / f"{quelle}_1K-JPG_Color.jpg").convert("RGB")
    farbe.putalpha(Image.fromarray((np.clip(gleich(hoehen(quelle), 0.2), 0, 1) * 255 + 0.5).astype(np.uint8)))
    farbe.save(ZIEL / name, quality=92, alpha_quality=95, method=6, exact=True)
    print("BILD", name, farbe.size)


def flecken():
    """Rauschen mit 16 und 64 Zellen je Bild, kachelnd; vorher rechnete der Boden es je Bildpunkt aus."""
    n, bild = 256, 0
    for zellen in (16, 64):
        w = np.random.default_rng(zellen).random((zellen, zellen))
        x = np.arange(n) * zellen / n
        i, f = x.astype(int), x % 1
        f, j = f * f * (3 - 2 * f), (i + 1) % zellen
        q = w[:, i] * (1 - f) + w[:, j] * f
        bild = bild + 0.5 * (q[i] * (1 - f[:, None]) + q[j] * f[:, None])
    Image.fromarray((bild * 255 + 0.5).astype(np.uint8)).save(ZIEL / "flecken.png")
    print("BILD flecken.png", bild.shape)


def kachelnd(zeichnen, x, y, rand, n):
    """Ruft zeichnen(x, y) auch fuer die Seiten auf, an denen das Stueck ueber den Rand ragt."""
    for dx in (-n, 0, n):
        for dy in (-n, 0, n):
            if -rand < x + dx < n + rand and -rand < y + dy < n + rand:
                zeichnen(x + dx, y + dy)


def blatt(z, x, y, w, l, hell, breit=0.36):
    """Ein Blatt mit heller und dunkler Haelfte."""
    r, q = np.array([np.cos(w), np.sin(w)]), np.array([-np.sin(w), np.cos(w)])
    form = [(0, 0), (0.2, 0.75), (0.45, 1), (0.75, 0.6), (1, 0)]
    for s, ton in ((1, 1.0), (-1, 0.78)):
        z.polygon([tuple(np.array([x, y]) + r * a * l + q * s * b * l * breit) for a, b in form], fill=int(255 * min(hell * ton, 1)))
    z.line([(x, y), tuple(np.array([x, y]) + r * l * 0.95)], fill=int(255 * hell * 0.6), width=3)


def laub(n=2048, zahl=1500):
    rng = np.random.default_rng(3)
    bild = Image.new("L", (n, n), 30)
    z = ImageDraw.Draw(bild)
    for i in range(zahl):
        x, y = rng.uniform(0, n, 2)
        w, l, hell = rng.uniform(0, 2 * np.pi), rng.uniform(120, 190), 0.3 + 0.55 * i / zahl + rng.uniform(-0.08, 0.12)
        kachelnd(lambda a, b: blatt(z, a, b, w, l, hell), x, y, 200, n)
    return np.asarray(bild.resize((1024, 1024), Image.LANCZOS), np.float32) / 255


def mauer(n=1024, reihen=5):
    rng = np.random.default_rng(9)
    hoch = np.zeros((n, n), np.float32)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    xx, yy = xx + 5 * rausch(n, n, 21, 1.6), yy + 5 * rausch(n, n, 22, 1.6)   # krumme Fugen
    rh = n / reihen
    for r in range(reihen):
        kanten = np.cumsum(rng.uniform(0.75, 1.3, 3))
        kanten = kanten / kanten[-1] * n + rng.uniform(0, n)
        for i in range(3):
            a, e = (kanten[i - 1] - (n if i == 0 else 0)), kanten[i]
            u = np.minimum((xx - a) % n, (e - xx) % n)
            v = np.minimum((yy - r * rh) % n, ((r + 1) * rh - yy) % n)
            rand = np.where(((xx - a) % n < e - a) & ((yy - r * rh) % n < rh), np.minimum(u, v), 0)
            hoch = np.maximum(hoch, np.clip((rand - 4) / 16, 0, 1) * rng.uniform(0.82, 1))
    risse = np.clip(1 - np.abs(rausch(n, n, 23, 1.7)) * 22, 0, 1) * (rausch(n, n, 24, 2) > 0.6)
    return hoch + 0.05 * rausch(n, n, 25, 0.9) - 0.25 * risse


def wiese(n=2048):
    rng = np.random.default_rng(12)
    bild = Image.new("RGBA", (n, n), (60, 120, 40, 0))
    z = ImageDraw.Draw(bild)
    klee = [(74, 140, 52), (58, 122, 46), (92, 156, 60)]
    for _ in range(26):   # Kleeflecken
        mx, my = rng.uniform(0, n, 2)
        for _ in range(26):
            x, y = np.array([mx, my]) + rng.normal(0, 62, 2)
            r, w, f = rng.uniform(10, 15), rng.uniform(0, 6.3), klee[rng.integers(3)]

            def dolde(a, b):
                for k in range(3):
                    p, q = a + np.cos(w + k * 2.09) * r, b + np.sin(w + k * 2.09) * r
                    z.ellipse([p - r, q - r, p + r, q + r], fill=(*f, 255))
                    z.ellipse([p - r * 0.45, q - r * 0.45, p + r * 0.45, q + r * 0.45], fill=(*[min(c + 34, 255) for c in f], 255))
            kachelnd(dolde, x, y, 60, n)
    bunt = [(250, 248, 240), (255, 214, 70), (250, 248, 240), (190, 150, 250), (255, 150, 160)]
    for _ in range(20):   # Blumengruppen
        mx, my = rng.uniform(0, n, 2)
        f = bunt[rng.integers(len(bunt))]
        for _ in range(rng.integers(4, 10)):
            x, y = np.array([mx, my]) + rng.normal(0, 80, 2)
            r, w = rng.uniform(11, 17), rng.uniform(0, 6.3)

            def blume(a, b):
                z.ellipse([a - r * 1.7, b - r * 1.4, a + r * 1.9, b + r * 2.1], fill=(40, 88, 30, 255))   # Schatten im Gras
                for k in range(5):
                    p, q = a + np.cos(w + k * 1.257) * r, b + np.sin(w + k * 1.257) * r
                    z.ellipse([p - r * 0.72, q - r * 0.72, p + r * 0.72, q + r * 0.72], fill=(*f, 255))
                g = (255, 190, 40) if f != (255, 214, 70) else (190, 110, 20)
                z.ellipse([a - r * 0.5, b - r * 0.5, a + r * 0.5, b + r * 0.5], fill=(*g, 255))
            kachelnd(blume, x, y, 60, n)
    bild.resize((1024, 1024), Image.LANCZOS).save(ZIEL / "wiese.png")
    print("BILD wiese.png")


def wellen(n=512):
    h = weich(1 - np.abs(rausch(n, n, 31, 1.2, 2, 18)), 2)   # runde Wellen mit spitzen Kaemmen
    gx, gy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)), (np.roll(h, -1, 0) - np.roll(h, 1, 0))
    m = np.abs(np.stack([gx, gy])).max() * 0.7
    # Schaum: Netz aus den Raendern zwischen zufaelligen Punkten
    rng = np.random.default_rng(33)
    p = rng.uniform(0, n, (90, 2))
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    d = np.sort(np.stack([np.hypot((xx - a + n / 2) % n - n / 2, (yy - b + n / 2) % n - n / 2) for a, b in p]), 0)
    speichern("wellen.png", 0.5 + gx / m * 0.5, 0.5 + gy / m * 0.5, np.clip(1 - (d[1] - d[0]) / 13, 0, 1))


def ferne(name, saat, berg, wald, fels, baumgrenze, schnee, dunst, hoehe, steilheit, zahl):
    """Landschaft bis zum Horizont, Schicht fuer Schicht von hinten nach vorn gezeichnet; Farben 0..1 (sRGB)."""
    b, h, tief, je_grad = 2048, 768, 700, 2048 / 120
    horizont = int(33 * je_grad)
    w = np.linspace(np.log(90), np.log(2600), tief)   # Entfernung in Metern, nah bis fern
    r = np.exp(w)[:, None]
    huegel = rausch(b, tief, saat + 1, 2.6, 2, 30, 0.7)
    fein = rausch(b, tief, saat + 2, 1.3, 8, 160)
    # Berge: Kegel mit gezackten Graten, die hoechsten hinten
    rng = np.random.default_rng(saat)
    winkel = np.arange(b)[None] / b * np.radians(120)
    krumm = 1 + 0.10 * rausch(b, tief, saat + 3, 1.6, 6, 90)
    y = np.zeros((tief, b), np.float32)
    for i in range(zahl):
        mr, mw = rng.uniform(1000, 2300), (i + rng.uniform(0.15, 0.85)) / zahl * np.radians(120)
        hm = hoehe * (0.35 + 0.65 * (mr - 1000) / 1300) * rng.uniform(0.65, 1.1)
        dx, dz = ((winkel - mw + np.radians(60)) % np.radians(120) - np.radians(60)) * r, r - mr
        d, phi = np.hypot(dx, dz), np.arctan2(dz, dx)
        zacken = 1 + 0.2 * np.abs(np.sin(2.5 * phi + rng.uniform(0, 6))) + 0.1 * np.sin(7 * phi + rng.uniform(0, 6))
        y = np.maximum(y, hm - d * zacken * krumm * steilheit)
    anstieg = np.clip(y / (0.2 * hoehe), 0, 1)
    y = y + huegel * (4 + 14 * np.clip(r / 900, 0, 1)) + fein * (0.5 + anstieg * hoehe * 0.012)
    links = (np.roll(y, -3, 1) - np.roll(y, 3, 1)) / (r * 2 * np.pi / 3 / b * 6)
    vorn = np.gradient(y, axis=0) / np.gradient(r, axis=0)
    licht = np.clip(0.62 - 0.42 * links / np.sqrt(1 + links**2) + 0.3 * vorn / np.sqrt(1 + vorn**2), 0.15, 1.1)
    wipfel = np.clip(0.5 + 0.28 * rausch(b, tief, saat + 4, 0.35, 60), 0, 1)
    f = np.array(wald)[None, None] * (0.62 + 0.7 * wipfel[..., None])
    a = np.clip((y / hoehe - baumgrenze + 0.05 * fein) * 7, 0, 1)[..., None]
    f = f * (1 - a) + np.array(fels)[None, None] * (0.85 + 0.12 * fein[..., None]) * a
    s = np.clip((y / hoehe - schnee + 0.06 * fein) * 9, 0, 1)[..., None]
    f = (f * (1 - s) + np.array((0.95, 0.97, 1.0)) * s) * licht[..., None] * np.array(berg)
    n = 1 - np.exp(-r / 1500)[..., None]
    f = f * (1 - n) + np.array(dunst) * n
    zeile = horizont - np.degrees(np.arctan((y - 26) / r)) * je_grad
    bild, deckung = np.zeros((h, b, 3), np.float32), np.zeros((h, b), np.float32)
    wolken(bild, deckung, saat, horizont, je_grad)
    yy = np.arange(h)[:, None]
    for i in range(tief - 1, -1, -1):
        d = np.clip(yy - zeile[i] + 0.5, 0, 1)   # weiche Kante, alles darunter gehoert zu dieser Schicht
        von = max(int(zeile[i].min()) - 1, 0)
        bild[von:] += (f[i] - bild[von:]) * d[von:, :, None]
        deckung[von:] = np.maximum(deckung[von:], d[von:])
    nach_unten = np.clip((h - 1 - yy) / 60, 0, 1)   # unten laeuft das Bild in die Bodenfarbe des Himmels aus
    speichern(name, *np.moveaxis(bild, -1, 0), deckung * nach_unten)


def wolken(bild, deckung, saat, horizont, je_grad):
    """Haufenwolken: viele Baelle mit gerader Unterkante, oben hell, unten blaeulich."""
    h, b = deckung.shape
    rng = np.random.default_rng(saat + 50)
    yy, xx = np.mgrid[0:h, 0:b].astype(np.float32)
    for hoch, breit, zahl in [(9, 7, 9), (15, 11, 6), (22, 13, 4)]:   # Grad ueber dem Horizont, Breite in Grad
        for k in range(zahl):
            mx, unten, br = (k + rng.uniform(0.1, 0.8)) * b / zahl, horizont - (hoch + rng.uniform(-2, 2)) * je_grad, breit * je_grad * rng.uniform(0.6, 1.1) / 2
            oben = np.zeros((h, b), np.float32)
            schein = np.zeros((h, b), np.float32)
            for _ in range(16):
                t = rng.uniform(-1, 1)
                rad = br * (0.16 + 0.24 * (1 - t * t)) * rng.uniform(0.7, 1.15)
                dx, dy = (xx - mx - t * br * 0.85 + b / 2) % b - b / 2, yy - (unten - rad * rng.uniform(0.2, 0.9))
                kugel = np.clip((rad - np.hypot(dx, dy)) / (0.16 * rad), 0, 1)
                hell = np.clip(0.62 - 0.38 * dy / rad - 0.12 * dx / rad, 0, 1)
                schein = np.where(kugel > 0, schein * (1 - kugel) + hell * kugel, schein)
                oben = np.maximum(oben, kugel)
            oben *= np.clip((unten - yy) / (0.12 * br) + 0.6, 0, 1) * 0.92
            f = np.array((0.74, 0.82, 0.93)) * (1 - schein[..., None]) + np.array((1.0, 0.995, 0.98)) * schein[..., None]
            bild += (f - bild) * np.where(deckung > 0, oben, oben > 0)[..., None]
            deckung[:] = np.maximum(deckung, oben)


if __name__ == "__main__":
    ZIEL.mkdir(exist_ok=True)
    speichern("stoffe.png", gleich(hoehen("Rock035") + 0.4 * hoehen("Rock035", "AmbientOcclusion")), gleich(hoehen("Bark012") + 0.4 * hoehen("Bark012", "AmbientOcclusion")),
              gleich(laub(), 0.2), gleich(mauer(), 0.17))
    for ziel, quelle in (("gras", "Grass004"), ("weg", "Ground037"), ("fels", "Rock030")):
        boden(ziel + ".webp", quelle)
    flecken()
    wiese()
    wellen()
    ferne("ferne_wilds.png", 40, (1.0, 1.0, 1.0), (0.2, 0.42, 0.16), (0.52, 0.5, 0.47), 0.42, 9.0, (0.68, 0.82, 0.9), 300, 0.62, 13)
    ferne("ferne_prolog.png", 60, (0.98, 1.0, 1.05), (0.22, 0.4, 0.3), (0.5, 0.56, 0.7), 0.16, 0.42, (0.74, 0.84, 0.94), 560, 1.25, 15)
