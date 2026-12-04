# Laubbaeume A 1.51.0 (Weisungen P12-643/P12-646): Blatt-Textur fuer die Kronen als eigenes Werk, nur mit festem Samen gezeichnet
# (keine fremden Bilder, keine Fotos aus dem Netz).
# Aufruf: python3 -I werkzeuge/texturen/laubblaetter.py <ausgabeordner>
# Ausgabe (nahtlos kachelbar, 1024 x 1024):
#   eigen_Blattwerk_farbe.jpg / _normal.jpg   dichtes Blattwerk (viele kleine Blaetter in Lagen, Luecken dunkel)
#   eigen_Blattwerkm_farbe.jpg / _normal.jpg  Maske: R = feine Zweige (Winter, kahl), G = Deckung der Blaetter (Rand der
#                                            Krone), B = Wert je Blatt (Bluete im Fruehling, leichte Unterschiede je Blatt)
import math, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

AUS = sys.argv[1]
N = 1024
S = 2  # ueberabtasten, danach verkleinern (glatte Kanten)
M = N * S


def blattform(cx, cy, laenge, breite, winkel, schritte=14):
    """Umriss eines Blatts (spitzes Oval, Stiel am Anfang)."""
    dx, dy = math.cos(winkel), math.sin(winkel)
    nx, ny = -dy, dx
    links, rechts = [], []
    for i in range(schritte + 1):
        t = i / schritte
        # breiteste Stelle bei 40 %, Spitze und Stielansatz spitz
        b = breite * (math.sin(math.pi * t) ** 0.85) * (1.0 - 0.25 * t)
        px, py = cx + dx * laenge * (t - 0.5), cy + dy * laenge * (t - 0.5)
        links.append((px + nx * b, py + ny * b))
        rechts.append((px - nx * b, py - ny * b))
    return links + rechts[::-1]


def versetzt(punkte, ox, oy):
    return [(x + ox, y + oy) for x, y in punkte]


def kopien(x, y, r):
    return [(ox, oy) for ox in (-M, 0, M) for oy in (-M, 0, M)
            if (x + ox > -r and x + ox < M + r and y + oy > -r and y + oy < M + r)]


def blattwerk():
    rnd = random.Random(643)
    farbe = Image.new('RGB', (M, M), (10, 22, 8))
    hoehe = Image.new('L', (M, M), 0)
    deckung = Image.new('L', (M, M), 0)
    wert = Image.new('L', (M, M), 0)
    zf, zh, zd, zw = (ImageDraw.Draw(b) for b in (farbe, hoehe, deckung, wert))
    # drei Lagen: tief (dunkel, klein), mitte, oben (hell, gross); jede Lage deckt die darunter teilweise
    for lage, (anzahl, hell, groesse) in enumerate([(900, 0.40, 0.85), (700, 0.70, 1.0), (520, 1.0, 1.1)]):
        for _ in range(anzahl):
            x, y = rnd.uniform(0, M), rnd.uniform(0, M)
            laenge = rnd.uniform(34, 58) * S * groesse
            breite = laenge * rnd.uniform(0.22, 0.30)
            winkel = rnd.uniform(0, math.tau)
            h = max(0.15, min(1.0, hell + rnd.uniform(-0.18, 0.12)))
            # Blatt: Grundfarbe, eine hellere Haelfte (Licht von einer Seite), dunkle Mittelrippe
            g = (int(40 + 120 * h), int(85 + 140 * h), int(20 + 55 * h))
            g2 = tuple(int(c * 0.82) for c in g)
            v = rnd.randint(30, 255)
            umriss = blattform(x, y, laenge, breite, winkel)
            dx, dy = math.cos(winkel), math.sin(winkel)
            for ox, oy in kopien(x, y, laenge):
                u = versetzt(umriss, ox, oy)
                zf.polygon(u, fill=g)
                # halbe Seite dunkler
                haelfte = u[: len(u) // 2] + [(x + ox + dx * laenge * 0.5, y + oy + dy * laenge * 0.5)]
                zf.polygon(haelfte, fill=g2)
                zf.line((x + ox - dx * laenge * 0.55, y + oy - dy * laenge * 0.55, x + ox + dx * laenge * 0.45, y + oy + dy * laenge * 0.45),
                        fill=tuple(int(c * 0.6) for c in g), width=max(1, S))
                zh.polygon(u, fill=int(90 + 50 * lage + rnd.uniform(0, 25)))
                zh.line((x + ox - dx * laenge * 0.5, y + oy - dy * laenge * 0.5, x + ox + dx * laenge * 0.45, y + oy + dy * laenge * 0.45),
                        fill=int(60 + 50 * lage), width=2 * S)
                zd.polygon(u, fill=255)
                zw.polygon(u, fill=v)
    farbe = farbe.resize((N, N), Image.LANCZOS)
    a = np.asarray(farbe)
    farbe.save(f'{AUS}/eigen_Blattwerk_farbe.jpg', quality=95)
    hoehe = hoehe.resize((N, N), Image.LANCZOS).filter(ImageFilter.GaussianBlur(1.0))
    normalen(np.asarray(hoehe).astype(np.float32) / 255.0, 4.0).save(f'{AUS}/eigen_Blattwerk_normal.jpg', quality=95)
    deckung = deckung.resize((N, N), Image.LANCZOS)
    wert = wert.resize((N, N), Image.NEAREST)
    zweige = zweignetz()
    maske = Image.merge('RGB', (zweige, deckung, wert))
    maske.save(f'{AUS}/eigen_Blattwerkm_farbe.jpg', quality=97)
    Image.new('RGB', (64, 64), (128, 128, 255)).save(f'{AUS}/eigen_Blattwerkm_normal.jpg', quality=95)
    d = np.asarray(deckung).astype(np.float32) / 255.0
    lum = (a[..., 0] * 0.299 + a[..., 1] * 0.587 + a[..., 2] * 0.114) / 255.0
    print('Blattwerk Mittel', a.reshape(-1, 3).mean(0), 'Helligkeit', round(float(lum.mean()), 4), 'Deckung', round(float(d.mean()), 3))


def zweignetz():
    """Feine, verzweigte Aeste (Winter: die kahle Krone). Weiss = Zweig."""
    rnd = random.Random(6431)
    bild = Image.new('L', (M, M), 0)
    z = ImageDraw.Draw(bild)

    def ast(x, y, w, laenge, dicke, tiefe):
        if tiefe > 4 or laenge < 10 * S or dicke < 1:
            return
        teile = 5
        for i in range(teile):
            w2 = w + rnd.uniform(-0.45, 0.45)
            x2, y2 = x + math.cos(w2) * laenge / teile, y + math.sin(w2) * laenge / teile
            for ox, oy in kopien(x, y, laenge):
                z.line((x + ox, y + oy, x2 + ox, y2 + oy), fill=255, width=max(1, int(dicke)))
            if rnd.random() < 0.7:
                seite = rnd.choice((-1, 1))
                ast(x2, y2, w2 + seite * rnd.uniform(0.45, 0.9), laenge * rnd.uniform(0.45, 0.65), dicke * 0.7, tiefe + 1)
            x, y, w = x2, y2, w2

    for _ in range(70):
        ast(rnd.uniform(0, M), rnd.uniform(0, M), rnd.uniform(0, math.tau), rnd.uniform(160, 300) * S, rnd.uniform(3.0, 5.0) * S, 0)
    return bild.resize((N, N), Image.LANCZOS)


def normalen(h, staerke):
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * staerke
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * staerke
    n = np.dstack([-gx, -gy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(((n * 0.5 + 0.5) * 255).clip(0, 255).astype(np.uint8))


blattwerk()
