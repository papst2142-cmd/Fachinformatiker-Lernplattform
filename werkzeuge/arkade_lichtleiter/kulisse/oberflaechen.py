"""Zwei gemeinsame Bilder fuer die Oberflaechen der Kulisse (Weisung ARK-104), je Farbkanal eine Oberflaeche, 0,5 = unveraendert.

  oberflaechen.py <ordner mit den Bildern von Poly Haven> <ziel>

stoffe.png: R Fels, G Haustein, B rostiges Metall, A Eis. grund.png: R Sandrippeln, G Asche und Geroell, B Lichtnetz der Wellen (Kaustik), A grobe Flecken.
Fels, Haustein und Metall stammen aus Fotos (CC0, siehe bilder/HERKUNFT.md), der Rest ist hier gerechnet. Alles wiederholt sich ohne Naht.
"""
import pathlib
import sys

import numpy as np
from PIL import Image

quelle, ziel = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2])
N = 1024
rnd = np.random.default_rng(104)
fy, fx = np.meshgrid(np.fft.fftfreq(N) * N, np.fft.fftfreq(N) * N, indexing="ij")
f = np.hypot(fx, fy)


def norm(b):
    return (b - b.mean()) / b.std()


def rausch(von, bis, neigung=1.0, streck=1.0):
    """Nahtloses Rauschen zwischen zwei Wellenzahlen."""
    k = np.hypot(fx / streck, fy)
    s = np.fft.fft2(rnd.standard_normal((N, N))) * np.where((k >= von) & (k <= bis), np.maximum(k, 1e-6) ** -neigung, 0)
    return norm(np.fft.ifft2(s).real)


def foto(name, grob=3):
    """Graubild ohne die grossen Helligkeitsflecken, die beim Wiederholen auffallen."""
    b = np.asarray(Image.open(quelle / f"{name}.jpg").convert("L").resize((N, N), Image.LANCZOS), dtype=np.float32)
    return norm(np.fft.ifft2(np.fft.fft2(b) * (1 - np.exp(-(f / grob) ** 2))).real)


def licht(h, staerke):
    """Hoehe zu Helligkeit: Licht von oben links wie im Spiel."""
    gx, gy = np.roll(h, -1, 1) - np.roll(h, 1, 1), np.roll(h, -1, 0) - np.roll(h, 1, 0)
    return norm(np.tanh((gx * 0.6 + gy) * staerke))


def kanal(b, staerke):
    return np.clip(0.5 + b * staerke, 0, 1)


y, x = np.mgrid[0:N, 0:N] / N
# Sandrippeln: Wellenkaemme, die sich verzweigen
weg = rausch(1, 5, 1.5) * 0.030 + rausch(4, 14, 1.2) * 0.007
kamm = np.sin((y + weg) * 2 * np.pi * 22)
rippel = np.abs(np.sin((y + weg) * np.pi * 22)) ** 0.7
sand = licht(rippel * (0.75 + 0.25 * np.tanh(rausch(1, 6))) * 6 + rausch(60, 400, 0.4) * 0.16, 0.9)
# Asche: Koerner und Brocken
asche = licht(np.maximum(rausch(8, 60, 0.9), 0.1) * 1.6 + rausch(40, 400, 0.6) * 0.7, 0.8)
# Kaustik: duenne helle Linien zwischen Zellen
netz = np.zeros((N, N))
# ein Punkt je Feld von 8 mal 8: nie zwei dicht beieinander, sonst gaebe es ganz weisse Zellen
p = [((i + 0.12 + rnd.random() * 0.76) / 8, (j + 0.12 + rnd.random() * 0.76) / 8) for i in range(8) for j in range(8)]
d1, d2 = np.full((N, N), 9.0), np.full((N, N), 9.0)
wx, wy = x + rausch(2, 9, 1.4) * 0.018, y + rausch(2, 9, 1.4) * 0.018
for a, b in p:
    d = np.hypot((wx - a + 0.5) % 1 - 0.5, (wy - b + 0.5) % 1 - 0.5)
    d2 = np.where(d < d1, d1, np.minimum(d2, d))
    d1 = np.minimum(d1, d)
kaustik = np.clip(np.exp(-((d2 - d1) / 0.012)) * 0.8 + np.exp(-((d2 - d1) / 0.04)) * 0.35, 0, 1)
flecken = rausch(1, 12, 1.5)
# Eis: milchige Flaechen mit hellen Rissen
rand = np.abs(rausch(2, 24, 1.6))
eis = norm(np.exp(-(rand / 0.035)) * 1.6 + rausch(2, 40, 1.4) * 0.45)
fels = norm(foto("rock_pitted_mossy") * 0.7 + foto("rock_face_03") * 0.7)
stein = norm(foto("worn_rock_natural_01") * 0.8 + rausch(2, 20, 1.3) * 0.5)
metall = norm(foto("rust_coarse_01", 2) * 0.8 + rausch(3, 60, 1.2, 0.25) * 0.5)
ziel.mkdir(parents=True, exist_ok=True)
for name, k in (("stoffe", [kanal(fels, 0.17), kanal(stein, 0.15), kanal(metall, 0.15), kanal(eis, 0.13)]), ("grund", [kanal(sand, 0.16), kanal(asche, 0.17), kaustik, kanal(flecken, 0.16)])):
    b = (np.stack(k, 2) * 255 + 0.5).astype(np.uint8)
    Image.fromarray(b, "RGBA").save(ziel / f"{name}.png")
