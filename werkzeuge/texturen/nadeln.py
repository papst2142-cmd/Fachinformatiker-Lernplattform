# A 1.51.0 Tannen (Weisungen P12-626 bis P12-644): Nadel-Textur als eigenes Werk, nur mit festem Samen gezeichnet (keine fremden Bilder).
# Aufruf: python3 -I werkzeuge/texturen/nadeln.py <ausgabeordner>
# Ausgabe:
#   eigen_Nadeln_farbe.jpg / _normal.jpg   dichtes Nadelkleid, nahtlos kachelbar (Flaechen der Tanne)
import math, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

AUS = sys.argv[1]
N = 1024
S = 2  # ueberabtasten, danach verkleinern (glatte Kanten)


def mischen(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def zweiglein(zeichnen, x, y, winkel, laenge, rnd, hell, wrap=None, nadel=14.0, dichte=3.2, staerke=2):
    """Ein Zweiglein: Achse mit Nadeln zu beiden Seiten, nach vorn geneigt. hell 0..1 = Lage im Nadelkleid (tief = dunkel)."""
    dx, dy = math.cos(winkel), math.sin(winkel)
    basis = mischen((18, 44, 24), (52, 98, 46), hell)
    spitze = mischen((34, 70, 34), (104, 150, 70), hell)
    achse = mischen((40, 34, 22), (88, 76, 46), hell)
    linien = []
    schritte = max(2, int(laenge / dichte))
    for i in range(schritte):
        t = i / schritte
        px, py = x + dx * laenge * t, y + dy * laenge * t
        nl = nadel * (1.0 - 0.45 * t) * rnd.uniform(0.75, 1.15)
        for seite in (-1, 1):
            w = winkel + seite * rnd.uniform(0.75, 1.05)
            ex, ey = px + math.cos(w) * nl, py + math.sin(w) * nl
            farbe = mischen(basis, spitze, rnd.uniform(0.2, 1.0))
            linien.append(((px, py, ex, ey), farbe, staerke))
    linien.insert(0, ((x, y, x + dx * laenge, y + dy * laenge), achse, staerke + 1))
    for (a, b, c, d), farbe, st in linien:
        for ox, oy in (wrap or [(0, 0)]):
            zeichnen.line((a + ox, b + oy, c + ox, d + oy), fill=farbe, width=st)


def normalen(farbe, staerke):
    h = np.asarray(Image.fromarray(farbe).convert('L').filter(ImageFilter.GaussianBlur(1.2))).astype(np.float32) / 255.0
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * staerke
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * staerke
    n = np.dstack([-gx, -gy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(((n * 0.5 + 0.5) * 255).clip(0, 255).astype(np.uint8))


def nadelkleid():
    rnd = random.Random(626)
    m = N * S
    bild = Image.new('RGB', (m, m), (14, 34, 20))
    z = ImageDraw.Draw(bild)
    # drei Lagen: tief (dunkel), mitte, oben (hell); jede Lage deckt die darunter teilweise
    for lage, (anzahl, hell) in enumerate([(900, 0.05), (700, 0.45), (520, 0.9)]):
        for _ in range(anzahl):
            x, y = rnd.uniform(0, m), rnd.uniform(0, m)
            # Zweige zeigen ueberwiegend nach unten-aussen (v waechst nach unten), etwas Streuung
            w = math.pi / 2 + rnd.uniform(-0.9, 0.9)
            laenge = rnd.uniform(60, 150) * S
            r = 200 * S
            wrap = [(ox, oy) for ox in (-m, 0, m) for oy in (-m, 0, m)
                    if (x + ox > -r and x + ox < m + r and y + oy > -r and y + oy < m + r)]
            zweiglein(z, x, y, w, laenge, rnd, hell + rnd.uniform(-0.05, 0.1), wrap, nadel=13 * S, dichte=3.0 * S, staerke=2 * S)
    bild = bild.resize((N, N), Image.LANCZOS)
    a = np.asarray(bild)
    bild.save(f'{AUS}/eigen_Nadeln_farbe.jpg', quality=95)
    normalen(a, 3.0).save(f'{AUS}/eigen_Nadeln_normal.jpg', quality=95)
    print('Nadeln Mittel', a.reshape(-1, 3).mean(0))


nadelkleid()
