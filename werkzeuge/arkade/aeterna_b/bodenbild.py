#!/usr/bin/env python3
"""bodenbild.py <zielordner>: malt je Karte den fertig gemischten Boden in ein Bild (grafik/boden_<karte>.webp).

Aus der Uebersicht liest boden.gdshader nur noch dieses eine Bild statt vier bis fuenf (Maske, Flecken, Gras, Wiese, Weg) und rechnet kein Relief:
das Licht der Sonne auf Halmen und Steinen ist schon gemalt. Dieselbe Mischung wie dort; wer etwas daran aendert, aendert beide.
RGB = Gras, Blumen und Weg mit Kontaktschatten, A = Anteil Fels (den legt der Shader an Steilwaenden von der Seite auf). Laeuft nach backen.gd."""
import json
import sys
from pathlib import Path

import cv2
import numpy as np

ZIEL = Path(sys.argv[1])
JE_METER = 48          # wie JE_METER in boden.gdshader
KACHEL = 0.2           # wie kachel in DrBild.Boden
UMGEBUNG = 0.35        # Licht von ueberall im Verhaeltnis zur Kraft der Sonne
RELIEF = 0.6           # aus der Entfernung schwaecher als aus der Naehe


def linear(f):
    f = np.asarray(f, np.float32)
    return np.where(f <= 0.04045, f / 12.92, ((f + 0.055) / 1.055) ** 2.4).astype(np.float32)


def srgb(f):
    return np.where(f <= 0.0031308, f * 12.92, 1.055 * np.maximum(f, 1e-9) ** (1 / 2.4) - 0.055)


def lesen(name):
    b = cv2.imread(str(ZIEL / name), cv2.IMREAD_UNCHANGED).astype(np.float32) / 255
    return b if b.ndim == 2 else np.dstack([linear(b[..., 2::-1]), b[..., 3:]])


def ton(hex):
    return linear([int(hex[i:i + 2], 16) / 255 for i in (1, 3, 5)])


def stufe(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def kacheln(bild, je_meter, x, z):
    """Kachelndes Bild an den Orten x, z; vorher auf die Feinheit des Ziels verkleinert, damit nichts flimmert."""
    n = max(1, round(JE_METER / je_meter))
    klein = cv2.resize(bild, (n, n), interpolation=cv2.INTER_AREA) if n < bild.shape[0] else bild
    n = klein.shape[0]
    rand = np.pad(klein, ((1, 2), (1, 2)) + ((0, 0),) * (klein.ndim - 2), mode="wrap")
    u, v = (np.broadcast_to((a * je_meter % 1 * n + 0.5) % n, (z.size, x.size)).astype(np.float32) for a in (x[None], z[:, None]))
    return cv2.remap(rand, u, v, cv2.INTER_LINEAR)


def malen(karte):
    k = json.loads((ZIEL / f"karte_{karte}.json").read_text())
    x0, z0, breit, tief = k["bereich"]
    b, h = round(breit * JE_METER), round(tief * JE_METER)
    x, z = x0 + (np.arange(b) + 0.5) / JE_METER, z0 + (np.arange(h) + 0.5) / JE_METER
    m = cv2.imread(str(ZIEL / f"maske_{karte}.png"), cv2.IMREAD_UNCHANGED).astype(np.float32)[..., [2, 1, 0, 3]] / 255
    m = cv2.resize(m, (b, h), interpolation=cv2.INTER_LINEAR)
    flecken = kacheln(lesen("grafik/flecken.png"), 0.009375, x, z)
    gras, weg, wiese = kacheln(lesen("grafik/gras.webp"), KACHEL, x, z), kacheln(lesen("grafik/weg.webp"), KACHEL * 0.8, x, z), kacheln(lesen("grafik/wiese.png"), KACHEL * 0.62, x, z)
    wegk = m[..., 0] + (flecken - 0.5) * 0.25
    hg, hw = gras[..., 3], weg[..., 3]
    c = gras[..., :3] * ton(k["gras_ton"]) * ((0.8 + 0.4 * flecken) * (0.65 + 0.7 * hg))[..., None]
    bunt = (stufe(0.48, 0.6, flecken) * (1 - stufe(0.02, 0.2, m[..., 0])) * wiese[..., 3])[..., None]
    c = c * (1 - bunt) + wiese[..., :3] * (0.75 + 0.5 * hg)[..., None] * bunt
    nah = wegk < 0.7
    saum = np.where(nah, 1 - 0.4 * stufe(0.1, 0.4, wegk + (0.5 - hg) * 0.35), 1)
    wegk = stufe(0.4, 0.56, np.where(nah, wegk + (0.5 - hg) * 0.35, wegk))
    c *= (saum + (1 - saum) * wegk)[..., None]
    w = weg[..., :3] * ton(k["weg_ton"]) * ((0.9 + 0.2 * flecken) * (0.6 + 0.8 * hw))[..., None]
    c = c * (1 - wegk[..., None]) + w * wegk[..., None]
    hoehe = hg * 0.05 * (1 - wegk) + (hw * 0.05 - 0.04) * wegk
    # Sonne auf dem Relief, im Verhaeltnis zur ebenen Flaeche
    nick, dreh = np.radians(k["licht"]["dreh"][:2])
    sonne = np.array([np.sin(dreh) * np.cos(nick), -np.sin(nick), np.cos(dreh) * np.cos(nick)])
    dz, dx = np.gradient(hoehe * RELIEF * JE_METER)
    hell = np.maximum((sonne[1] - dx * sonne[0] - dz * sonne[2]) / np.sqrt(1 + dx * dx + dz * dz), 0)
    c *= ((UMGEBUNG + hell) / (UMGEBUNG + sonne[1]) * m[..., 3])[..., None]
    aus = np.dstack([srgb(np.clip(c, 0, 1)), m[..., 1]])
    bild = (np.clip(aus, 0, 1) * 255 + 0.5).astype(np.uint8)
    name = f"grafik/boden_{karte}.webp"
    from PIL import Image
    Image.fromarray(bild).save(ZIEL / name, quality=90, alpha_quality=90, method=4, exact=True)
    print("BILD", name, bild.shape)


for datei in sorted(ZIEL.glob("karte_*.json")):
    malen(datei.stem.removeprefix("karte_"))
