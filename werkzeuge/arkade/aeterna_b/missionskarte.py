#!/usr/bin/env python3
"""Missionskarte aus Nicos Originalkarte (AE-67): python3 -I missionskarte.py <Originalkarte.png> <realesrgan-Ordner> <Zielordner>

Quelle: eigenes Bild Nico H, mit Gemini erstellt (1408 x 768). Braucht numpy, pillow und opencv.
Heraus kommen das Feld "Current Objective", das Band "EXPLORE THE UNKNOWN" und das Funkelzeichen: dort wird das Meer der Karte
fortgesetzt (gleiche Farbe, gleiches Korn, gleiches Gitternetz, gleicher heller Saum an der Kueste). Danach verdoppelt Real-ESRGAN
(BSD-3, github.com/xinntao/Real-ESRGAN, v0.2.5.0) die Aufloesung. Nichts wird verschoben oder verzerrt.
  karte.webp  die Insel samt Titel, ringsum Rand aus reinem Meer (Ausschnitt FENSTER des Originals)
  meer.png    kachelndes Meer mit Gitternetz, passend zum Rand von karte.webp
  rahmen.png  der Rahmen des Originals als Neunteiler
"""
import subprocess, sys, tempfile
import cv2
import numpy as np

FENSTER = (-50, -50, 1500, 820)          # Ausschnitt in Bildpunkten des Originals: x, y, breit, hoch
NETZ = (91.3, 14.3, 76.54, 73.86)        # Gitternetz des Originals: erste Linie x und y, Abstand x und y
MASCHEN = 4                              # die Meereskachel ist so viele Maschen gross
KACHEL = 512                             # Bildpunkte der Kachel
FERN = np.array([25, 54, 71], np.float32)
BILD = (18, 15, 1389, 706)               # so weit gilt das Original (innerhalb des Rahmens, ueber dem Band): x0, y0, x1, y1
# Unter dem Feld: Meer bis an die Kueste. Die Kueste tritt links bei (1168, 93) ein und unten bei (1175, 106) wieder aus.
FELD = [(1150, 8), (1400, 8), (1400, 113), (1243, 113), (1236, 114), (1229, 114), (1222, 117), (1212, 116), (1205, 115), (1199, 117), (1189, 117),
        (1183, 116), (1177, 113), (1175, 109), (1176, 105), (1173, 100), (1169, 95), (1168, 88), (1167, 81), (1162, 75), (1156, 71), (1153, 64), (1152, 50)]
KUESTE = [(1168, 90), (1169, 95), (1173, 100), (1176, 105), (1175, 110)]
SCHNEE = [(1167, 92), (1169, 95), (1173, 100), (1176, 105), (1174, 108), (1167, 107)]   # Rest des Felds auf dem Land
FUNKELN = (1322, 682, 1384, 720)


def netz(x, y):
    """Dunkelheit der Gitterlinien (0 bis 1) an Orten des Originals."""
    a = np.abs((x - NETZ[0] + NETZ[2] / 2) % NETZ[2] - NETZ[2] / 2)
    b = np.abs((y - NETZ[1] + NETZ[3] / 2) % NETZ[3] - NETZ[3] / 2)
    return np.clip(np.maximum(np.exp(-(a / 0.9) ** 2), np.exp(-(b / 0.9) ** 2)), 0, 1)


def korn(bild):
    """Kachelndes Korn aus einer freien Stelle des Meers, ohne Verlauf und ohne Linien."""
    s = bild[607:676, 20:88].astype(np.float32)
    s = s - cv2.GaussianBlur(s, (0, 0), 9)
    b, h = round(NETZ[2] * MASCHEN), round(NETZ[3] * MASCHEN)
    z = np.random.default_rng(67)
    k, g = np.zeros((h, b, 3), np.float32), np.zeros((h, b, 1), np.float32)
    n = min(s.shape[:2])
    fenster = np.outer(np.hanning(n), np.hanning(n)).astype(np.float32)[..., None]
    for _ in range(260):   # viele weich berandete Stuecke uebereinander: kein sichtbares Muster, Raender laufen um
        t = np.rot90(s[:n, :n], z.integers(4))
        yy, xx = (np.arange(n) + z.integers(h)) % h, (np.arange(n) + z.integers(b)) % b
        k[np.ix_(yy, xx)] += t * fenster
        g[np.ix_(yy, xx)] += fenster ** 2
    return k / np.sqrt(np.maximum(g, 0.05))


def meer(x, y, k):
    """Offenes Meer an Orten des Originals."""
    h, b = k.shape[:2]
    kx, ky = ((x - NETZ[0]) / (NETZ[2] * MASCHEN)) % 1 * b, ((y - NETZ[1]) / (NETZ[3] * MASCHEN)) % 1 * h
    r = np.pad(k, ((2, 2), (2, 2), (0, 0)), mode="wrap")
    return FERN * (1 - 0.3 * netz(x, y)[..., None]) + cv2.remap(r, (kx + 2).astype(np.float32), (ky + 2).astype(np.float32), cv2.INTER_LINEAR)


def saum(bild, land):
    """Farbe des hellen Saums je Abstand zur Kueste, gemessen am freien Meer rechts und unten."""
    weit = cv2.distanceTransform((~land).astype(np.uint8), cv2.DIST_L2, 5)
    frei = np.zeros_like(land)
    frei[118:180, 1256:1385] = frei[560:700, 1040:1300] = True
    x, y = np.meshgrid(np.arange(land.shape[1]), np.arange(land.shape[0]))
    frei &= ~land & (netz(x, y) < 0.1)
    stufen = np.arange(0, 60, 2)
    f = np.array([np.median(bild[frei & (weit >= s) & (weit < s + 2)], axis=0) for s in stufen], np.float32)
    f = cv2.GaussianBlur(f, (1, 5), 0) - FERN
    f *= np.clip((58 - stufen) / 25, 0, 1)[:, None]   # laeuft im offenen Meer aus
    return lambda w: np.stack([np.interp(w, stufen + 1, f[:, i], right=0) for i in range(3)], -1).astype(np.float32)


def gross(bild, werkzeug):
    """Doppelte Aufloesung; ein Viertel weich vergroessertes Original dazu, damit der gemalte Charakter bleibt."""
    with tempfile.TemporaryDirectory() as t:
        cv2.imwrite(f"{t}/a.png", bild[..., ::-1])
        subprocess.run([f"{werkzeug}/realesrgan-ncnn-vulkan", "-i", f"{t}/a.png", "-o", f"{t}/b.png", "-n", "realesr-animevideov3", "-s", "2", "-m", f"{werkzeug}/models"],
                       check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        b = cv2.imread(f"{t}/b.png")[..., ::-1]
    weich = cv2.resize(bild, (b.shape[1], b.shape[0]), interpolation=cv2.INTER_LANCZOS4)
    return cv2.addWeighted(b, 0.75, weich, 0.25, 0)


def saubere_karte(quelle):
    bild = cv2.imread(quelle)[..., ::-1].copy()
    hoch, breit = bild.shape[:2]
    k = korn(bild)
    weiss = cv2.GaussianBlur(cv2.fillPoly(np.zeros((hoch, breit), np.float32), [np.array(SCHNEE)], 1), (0, 0), 0.7)[..., None]
    bild = (bild * (1 - weiss) + np.array([206, 209, 221]) * weiss).astype(np.uint8)
    # Schreibfehler des Bildgenerators: aus "AZUTLE PEAKS" wird "AZURE PEAKS", mit dem RE aus "FOREST" derselben Karte
    re = bild[342:360, 1008:1035].astype(np.float32)
    re[(re[..., 1] > re[..., 0] + 4) | (re.sum(-1) < 150)] = (12, 8, 8)
    bild[169:187, 376:403] = np.clip(re * (1.0, 0.94, 0.98), 0, 255).astype(np.uint8)
    x0, y0, fb, fh = FENSTER
    px, py = -x0, -y0
    gx, gy = np.meshgrid(np.arange(x0, x0 + fb), np.arange(y0, y0 + fh))
    gilt = np.zeros((hoch, breit), np.uint8)
    gilt[BILD[1]:BILD[3], BILD[0]:BILD[2]] = 1
    feld = cv2.fillPoly(np.zeros_like(gilt), [np.array(FELD)], 1)
    # Land = alles, was vom offenen Meer aus nicht ueber Blau zu erreichen ist
    b = bild.astype(int)
    blau = ((b[..., 2] - b[..., 0] > 22) & (b[..., 1] - b[..., 0] > 8) & (gilt == 1) | (feld == 1)).astype(np.uint8)
    _, teile = cv2.connectedComponents(blau, connectivity=4)
    offen = teile == teile[650, 60]
    land = cv2.morphologyEx((~offen & (gilt == 1)).astype(np.uint8), cv2.MORPH_OPEN, np.ones((4, 4), np.uint8)) == 1
    anzahl, teile, daten, _ = cv2.connectedComponentsWithStats(land.astype(np.uint8))
    land = np.isin(teile, [i for i in range(1, anzahl) if daten[i, cv2.CC_STAT_AREA] > 900 and daten[i, cv2.CC_STAT_TOP] + 0 < 700])
    for r in [(585, 15, 830, 78), (1190, 450, 1380, 480), (1290, 190, 1336, 236), (110, 484, 160, 528)]:   # Titel, Ironcoast und Schiffe sind kein Land
        land[r[1]:r[3], r[0]:r[2]] = False
    ganz = np.zeros((fh, fb), bool)
    ganz[py:py + hoch, px:px + breit] = land
    weit = cv2.distanceTransform((~ganz).astype(np.uint8), cv2.DIST_L2, 5)
    neu = meer(gx, gy, k) + saum(bild, land)(weit)
    # wie viel vom Original bleibt: weich an den Raendern des Bilds, scharf an der Kueste unter dem Feld
    rest = gilt.copy()
    innen = cv2.distanceTransform(cv2.copyMakeBorder(rest, 1, 1, 1, 1, cv2.BORDER_CONSTANT, value=0), cv2.DIST_L2, 5)[1:-1, 1:-1]
    alt = np.clip(innen / 14, 0, 1)
    feld_weich = cv2.GaussianBlur(feld.astype(np.float32), (0, 0), 0.8)
    rechts = np.zeros_like(feld_weich)
    rechts[104:134, 1256:1400] = np.clip((134 - np.arange(104, 134)) / 20, 0, 1)[:, None]   # nach unten ins Meer weich
    links = np.zeros_like(feld_weich)
    links[8:66, 1132:1152] = np.clip((np.arange(1132, 1152) - 1132) / 18, 0, 1)[None, :]
    links[land] = 0
    alt = np.minimum(alt, 1 - np.maximum.reduce([feld_weich, rechts, links]))
    f = FUNKELN
    funkeln = np.zeros_like(feld_weich)
    funkeln[f[1]:f[3], f[0]:f[2]] = 1
    alt = np.minimum(alt, 1 - cv2.GaussianBlur(funkeln, (0, 0), 2))
    voll = np.zeros((fh, fb, 1), np.float32)
    voll[py:py + hoch, px:px + breit, 0] = alt
    original = np.zeros((fh, fb, 3), np.float32)
    original[py:py + hoch, px:px + breit] = bild
    aus = np.clip(original * voll + neu * (1 - voll), 0, 255).astype(np.uint8)
    strich = np.zeros(aus.shape[:2], np.uint8)
    cv2.polylines(strich, [(np.array(KUESTE) + (px, py)) * 16], False, 255, 1, cv2.LINE_AA, 4)
    s = strich[..., None] / 255 * 0.92
    return (aus * (1 - s) + np.array([8, 20, 28]) * s).astype(np.uint8), k, bild


def main():
    quelle, werkzeug, ziel = sys.argv[1:4]
    karte, k, bild = saubere_karte(quelle)
    nur = len(sys.argv) > 4
    cv2.imwrite(f"{ziel}/karte.webp", (karte if nur else gross(karte, werkzeug))[..., ::-1], [cv2.IMWRITE_WEBP_QUALITY, 95])
    # Kachel: mit umlaufendem Rand vergroessern, damit sie nahtlos bleibt
    b, h = NETZ[2] * MASCHEN, NETZ[3] * MASCHEN
    n, r = KACHEL, 32
    i = (np.arange(-r, n + r) + 0.5) / n
    x, y = np.meshgrid(NETZ[0] + i * b, NETZ[1] + i * h)
    kachel = np.clip(meer(x, y, k), 0, 255).astype(np.uint8)   # schon in der doppelten Aufloesung gerechnet
    cv2.imwrite(f"{ziel}/meer.png", kachel[r:-r, r:-r, ::-1])
    # Rahmen: Ecken des Originals, dazwischen je 64 Bildpunkte Leiste; gleich hell, damit man die Wiederholung nicht sieht
    e, m = 24, 64

    def eben(s):   # Streifen liegt laengs in x
        hell = cv2.GaussianBlur(s.astype(np.float32).mean((0, 2))[None], (0, 0), 6)[0]
        return np.clip(s * (hell.mean() / hell)[None, :, None], 0, 255).astype(np.uint8)
    oben, unten = eben(bild[:11]), eben(bild[-12:])
    links, rechts = (eben(s.transpose(1, 0, 2)).transpose(1, 0, 2) for s in (bild[:, :15], bild[:, -15:]))
    b, n = bild.shape[1], 2 * e + m
    spalten = np.r_[:e, 200:200 + m, b - e:b]
    zeilen = np.r_[:e, 560:560 + m, bild.shape[0] - e:bild.shape[0]]
    rahmen = np.zeros((n, n, 3), np.uint8) + bild[13:14, 100:101]
    rahmen[:, :15], rahmen[:, -15:] = links[zeilen], rechts[zeilen]
    schraeg = np.arange(b)[spalten]
    for i in range(11):   # auf Gehrung
        t = (schraeg >= i * 15 // 11) & (schraeg < b - i * 15 // 11)
        rahmen[i, t] = oben[i, spalten[t]]
    for i in range(12):
        t = (schraeg >= i * 15 // 12) & (schraeg < b - i * 15 // 12)
        rahmen[-1 - i, t] = unten[-1 - i, spalten[t]]
    rahmen = rahmen if nur else gross(rahmen, werkzeug)
    d = rahmen.shape[0] // n
    deckung = np.full((n * d, n * d, 1), 255, np.uint8)
    deckung[11 * d:-12 * d, 15 * d:-15 * d] = 0
    cv2.imwrite(f"{ziel}/rahmen.png", np.concatenate([rahmen[..., ::-1], deckung], 2))


main()
