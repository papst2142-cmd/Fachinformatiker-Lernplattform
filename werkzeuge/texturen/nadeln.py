# Entwurf Tannen mit Textur (Weisung P12-626): Nadel-Texturen als eigenes Werk, nur mit festem Samen gezeichnet (keine fremden Bilder).
# Aufruf: python3 -I werkzeuge/texturen/nadeln.py <ausgabeordner>
# Ausgabe:
#   eigen_Nadeln_farbe.jpg / _normal.jpg   dichtes Nadelkleid, nahtlos kachelbar (Flaechen der Tanne, V1 und V3)
#   eigen_Zweig_farbe.jpg / _normal.jpg    ein Tannenzweig von oben (u = 0 am Stamm, u = 1 Spitze, v quer), fuer Zweig-Karten (V2, V3)
#   eigen_Zweigm_farbe.jpg / _normal.jpg   Maske des Zweigs: R Deckung (Alpha), G Schnee-Flecken, B 0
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


def zweig():
    rnd = random.Random(6261)
    m = N * S
    bild = Image.new('RGB', (m, m), (0, 0, 0))
    deck = Image.new('L', (m, m), 0)
    zb, zd = ImageDraw.Draw(bild), ImageDraw.Draw(deck)

    class Beide:
        def line(self, xy, fill, width):
            zb.line(xy, fill=fill, width=width)
            zd.line(xy, fill=255, width=width)

    beide = Beide()
    mitte = m / 2
    x0, x1 = 0.02 * m, 0.9 * m

    def breite(t):
        # halbe Breite des Zweigs bei t (0 Stamm .. 1 Spitze): schmal am Stamm, breit bei 0,35, spitz am Ende
        return m * 0.46 * (t ** 0.5) * ((1 - t) ** 0.8) / 0.42

    # Seitenzweige erst (unten), dann die Hauptachse mit eigenen Nadeln (oben)
    t = 0.04
    seite = 1
    while t < 0.95:
        px = x0 + (x1 - x0) * t
        b = breite(t)
        for s in (-1, 1):
            if b < 20:
                continue
            w = s * rnd.uniform(0.6, 0.9)
            laenge = b * rnd.uniform(1.15, 1.35)
            # Ende des Zweigleins im Umriss halten (Spitze des Zweigs spitz, nicht abgeschnitten)
            while laenge > 10:
                ex = px + math.cos(w) * laenge
                te = (ex - x0) / (x1 - x0)
                if te < 1.0 and abs(math.sin(w) * laenge) <= breite(te) * 1.08:
                    break
                laenge *= 0.95
            # zweite Ordnung zuerst (liegt unten): kurze Seitentriebe am Zweiglein, nach vorn
            for k in (0.25, 0.45, 0.65):
                qx = px + math.cos(w) * laenge * k
                qy = mitte + math.sin(w) * laenge * k
                for s2 in (-1, 1):
                    zweiglein(beide, qx, qy, w + s2 * 0.55, laenge * 0.32 * (1.1 - k), rnd, rnd.uniform(0.25, 0.7), nadel=17 * S, dichte=2.4 * S, staerke=3 * S)
            # das Zweiglein selbst mit hellen Spitzen oben drauf
            zweiglein(beide, px, mitte, w, laenge, rnd, rnd.uniform(0.5, 0.95), nadel=20 * S, dichte=2.4 * S, staerke=3 * S)
        t += rnd.uniform(0.028, 0.045)
        seite = -seite
    zweiglein(beide, x0, mitte, 0.0, x1 - x0, rnd, 0.6, nadel=22 * S, dichte=2.4 * S, staerke=4 * S)
    bild = bild.resize((N, N), Image.LANCZOS)
    deck = deck.filter(ImageFilter.MaxFilter(3)).resize((N, N), Image.LANCZOS)
    a = np.asarray(bild).astype(np.float32)
    d = np.asarray(deck).astype(np.float32) / 255
    # Farbe ausserhalb des Zweigs = mittlere Nadelfarbe (verkleinerte Stufen werden sonst schwarz umrandet)
    mittel = (a * d[..., None]).sum((0, 1)) / max(1.0, d.sum())
    a = a / np.maximum(d[..., None], 1e-3)
    a = np.where(d[..., None] > 0.05, a, mittel).clip(0, 255)
    Image.fromarray(a.astype(np.uint8)).save(f'{AUS}/eigen_Zweig_farbe.jpg', quality=95)
    normalen(a.astype(np.uint8), 3.0).save(f'{AUS}/eigen_Zweig_normal.jpg', quality=95)
    # Schnee-Flecken: weiche Haufen auf den Zweigen (rund 45 % der Flaeche)
    rr = np.random.default_rng(626)
    fl = Image.fromarray((rr.random((64, 64)) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC).filter(ImageFilter.GaussianBlur(6))
    schnee = np.asarray(fl).astype(np.float32)
    maske = np.dstack([d * 255, schnee, np.zeros_like(d)])
    Image.fromarray(maske.clip(0, 255).astype(np.uint8)).save(f'{AUS}/eigen_Zweigm_farbe.jpg', quality=97)
    Image.new('RGB', (64, 64), (128, 128, 255)).save(f'{AUS}/eigen_Zweigm_normal.jpg', quality=95)
    print('Zweig Deckung', d.mean(), 'Mittel', mittel)


nadelkleid()
zweig()
