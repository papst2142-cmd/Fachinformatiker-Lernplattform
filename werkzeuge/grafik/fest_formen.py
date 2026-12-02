"""Welle A 1.38.0 (Weisungen P12-528, P12-530, P12-531): eigene Formen der Fest-Deko (Nico: eigene Entwuerfe statt
"stinknormal aus dem Pack"), abgenommen als Entwurf 2 in Meldung P12-333 (Bilder bilder/P12-333_Entwurf2_Festdeko).

Kein Modell aus einem Paket: jede Form ist hier aus einfachen Koerpern gebaut (Quader, Drehkoerper), im Stil der
Raketen und Ostereier der Fest-Deko. wandle_modelle.py ruft form(name) fuer jeden Eintrag mit "erzeugt": "fest" in
auswahl.json und haengt das Modell hinten an modelle.bin an (nur angehaengt, die anderen Modelle bleiben bytegleich).

Koordinaten wie die Paket-Modelle: Y nach oben, Vorderseite +Z, Boden y = 0; das Spiel skaliert auf "hoehe" aus
festzeiten.json. Was nachts leuchten soll, hat eine Lichtfarbe (FestVerkehr.IstLichtFarbe: Rot ab 240, Gruen ab 120,
Blau unter 120), alles andere bewusst nicht. Das Spiel zeichnet beide Seiten (keine Rueckseiten-Auslese), die
Reihenfolge der Ecken ist darum frei.

Nur Python-Standardbibliothek.
"""

import math

GOLD, ROT, GELB, BLAU, GRUEN, LILA, ROSA, WEISS = (234, 179, 8), (220, 38, 38), (250, 204, 21), (59, 130, 246), (34, 197, 94), (168, 85, 247), (244, 114, 182), (245, 245, 245)
HOLZ, DUNKEL, GRAU = (120, 80, 40), (31, 41, 55), (150, 150, 155)
ORANGE, SCHWARZ, GIFT, STROH = (234, 88, 12), (24, 24, 27), (132, 204, 22), (214, 180, 90)
# Lichtfarben (leuchten nachts)
LICHT, GLUT = (252, 211, 77), (250, 140, 22)
KETTE = [(255, 214, 90), (250, 150, 40), (255, 236, 150), (255, 140, 100), (252, 190, 60)]


def _d(a, b, c, f):
    return ((tuple(a), tuple(b), tuple(c)), f, (f, f, f))


def quader(x1, y1, z1, x2, y2, z2, f):
    v = [(x1, y1, z1), (x2, y1, z1), (x2, y2, z1), (x1, y2, z1), (x1, y1, z2), (x2, y1, z2), (x2, y2, z2), (x1, y2, z2)]
    q = [(0, 1, 2, 3), (5, 4, 7, 6), (4, 0, 3, 7), (1, 5, 6, 2), (3, 2, 6, 7), (4, 5, 1, 0)]
    return [_d(v[a], v[b], v[c], f) for a, b, c, d in q for (a, b, c) in ((a, b, c), (a, c, d))]


def dreh(profil, f, n=12, x=0.0, z=0.0, y0=0.0, farben=None):
    """Drehkoerper um die Hochachse: profil = [(y, r)] von unten nach oben; farben je Abschnitt (sonst f)."""
    out = []
    for k in range(len(profil) - 1):
        (ya, ra), (yb, rb) = profil[k], profil[k + 1]
        ff = farben[k] if farben else f
        for i in range(n):
            a, b = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
            p1 = (x + ra * math.cos(a), y0 + ya, z + ra * math.sin(a))
            p2 = (x + ra * math.cos(b), y0 + ya, z + ra * math.sin(b))
            p3 = (x + rb * math.cos(b), y0 + yb, z + rb * math.sin(b))
            p4 = (x + rb * math.cos(a), y0 + yb, z + rb * math.sin(a))
            if ra > 1e-6:
                out.append(_d(p1, p2, p3, ff))
            if rb > 1e-6 or ra <= 1e-6:
                out.append(_d(p1, p3, p4, ff))
    return out


def zylinder(x, z, r, y1, y2, f, n=8):
    return dreh([(0, 0.0), (0, r), (y2 - y1, r), (y2 - y1, 0.0)], f, n=n, x=x, z=z, y0=y1)


def kegel(x, z, r, y1, y2, f, n=8):
    return dreh([(0, 0.0), (0, r), (y2 - y1, 0.0)], f, n=n, x=x, z=z, y0=y1)


def linie(a, b, d, f, n):
    out = []
    for k in range(n + 1):
        t = k / n
        x, y, z = (a[i] + (b[i] - a[i]) * t for i in range(3))
        out += quader(x - d, y - d, z - d, x + d, y + d, z + d, f)
    return out


def funke(x, y, z, rr, f, n=8):
    out = []
    for i in range(n):
        a = i * 2.39996
        e = math.acos(1 - 2 * (i + 0.5) / n)
        dx, dy, dz = math.sin(e) * math.cos(a), math.cos(e), math.sin(e) * math.sin(a)
        s = rr * 0.18
        out += quader(x + dx * rr - s, y + dy * rr - s, z + dz * rr - s, x + dx * rr + s, y + dy * rr + s, z + dz * rr + s, f)
    return out + quader(x - rr * 0.25, y - rr * 0.25, z - rr * 0.25, x + rr * 0.25, y + rr * 0.25, z + rr * 0.25, (255, 250, 200))


def flach(punkte, f):
    """Flaeche aus einem Faecher von Dreiecken (z. B. Fluegel)."""
    return [_d(punkte[0], punkte[i], punkte[i + 1], f) for i in range(1, len(punkte) - 1)]


# ---- Silvester ---------------------------------------------------------------------------------------------------

def wunderkerzen():
    """S4: drei Wunderkerzen im Sandeimer, die Funken leuchten nachts."""
    out = dreh([(0, 0.07), (0.08, 0.075), (0.08, 0.0)], (90, 90, 100), n=10)
    out += quader(-0.065, 0.075, -0.065, 0.065, 0.08, 0.065, STROH)
    for i, (dx, dz, neig) in enumerate([(-0.03, 0, -0.08), (0.02, 0.02, 0.06), (0.01, -0.03, 0.0)]):
        tx, ty, tz = dx + neig, 0.42 + 0.03 * i, dz
        out += linie((dx, 0.08, dz), (tx, ty, tz), 0.005, GRAU, 40)
        out += funke(tx, ty, tz, 0.05, LICHT)
    return out


def raketen_batterie():
    """S5: Feuerwerks-Batterie, roter Kasten mit gelbem Rand und 12 Abschussrohren."""
    out = quader(-0.12, 0, -0.08, 0.12, 0.1, 0.08, (185, 28, 28)) + quader(-0.125, 0.1, -0.085, 0.125, 0.11, 0.085, (250, 204, 21))
    for i in range(4):
        for j in range(3):
            out += zylinder(-0.09 + i * 0.06, -0.05 + j * 0.05, 0.018, 0.11, 0.14, (30, 30, 30), n=6)
    return out


def raketenreihe():
    """S1: sechs Raketen in Flaschen in einer Reihe, gleiche Form und Farben wie die Raketen der Stadt (FestDeko.Rakete)."""
    bunt = [(239, 68, 68), (245, 158, 11), (34, 197, 94), (59, 130, 246), (168, 85, 247), (236, 72, 153)]
    out, h = [], 0.26
    r = h * 0.07
    for i, f in enumerate(bunt):
        x = -0.425 + 0.17 * i
        out += quader(x - h * 0.12, 0, -h * 0.12, x + h * 0.12, h * 0.3, h * 0.12, (22, 101, 52))
        out += quader(x - h * 0.05, h * 0.3, -h * 0.05, x + h * 0.05, h * 0.4, h * 0.05, (22, 101, 52))
        out += quader(x - r * 0.25, h * 0.3, -r * 0.25, x + r * 0.25, h * 0.62, r * 0.25, (161, 98, 7))
        out += quader(x - r, h * 0.6, -r, x + r, h * 0.9, r, f)
        out += quader(x - r * 0.6, h * 0.9, -r * 0.6, x + r * 0.6, h * 0.96, r * 0.6, (248, 250, 252))
        out += quader(x - r * 0.25, h * 0.96, -r * 0.25, x + r * 0.25, h, r * 0.25, (248, 250, 252))
    return out


def neujahrsglocke():
    """S6: goldene Glocke im Glockenstuhl aus Holz, rotes Band mit Schleife, drei Sterne am Balken."""
    out = quader(-0.2, 0, -0.04, -0.17, 0.62, 0.04, HOLZ) + quader(0.17, 0, -0.04, 0.2, 0.62, 0.04, HOLZ) + quader(-0.22, 0.6, -0.05, 0.22, 0.66, 0.05, HOLZ)
    out += quader(-0.24, 0, -0.1, -0.13, 0.03, 0.1, HOLZ) + quader(0.13, 0, -0.1, 0.24, 0.03, 0.1, HOLZ)
    prof = [(0.0, 0.13), (0.03, 0.125), (0.12, 0.09), (0.22, 0.075), (0.28, 0.06), (0.30, 0.03), (0.31, 0.0)]
    out += dreh(prof, GOLD, n=14, y0=0.26)
    out += quader(-0.012, 0.57, -0.012, 0.012, 0.6, 0.012, DUNKEL)
    out += dreh([(0, 0.025), (0.03, 0.03), (0.05, 0.0)], DUNKEL, n=8, y0=0.22)
    out += quader(-0.006, 0.25, -0.006, 0.006, 0.3, 0.006, DUNKEL)
    out += dreh([(0, 0.131), (0.025, 0.131)], ROT, n=14, y0=0.275)
    out += quader(-0.07, 0.27, 0.13, -0.01, 0.31, 0.145, ROT) + quader(0.01, 0.27, 0.13, 0.07, 0.31, 0.145, ROT) + quader(-0.015, 0.275, 0.13, 0.015, 0.305, 0.15, ROT)
    for i, f in enumerate([GELB, BLAU, ROSA]):
        out += quader(-0.15 + 0.15 * i - 0.012, 0.63, 0.05, -0.15 + 0.15 * i + 0.012, 0.67, 0.07, f)
    return out


def lichterkette():
    """S7: Lichterkette zwischen zwei Holzpfosten, 11 Birnen in warmen Farben leuchten nachts."""
    out = []
    for x in (-0.45, 0.45):
        out += quader(x - 0.015, 0, -0.015, x + 0.015, 0.5, 0.015, HOLZ) + quader(x - 0.04, 0, -0.04, x + 0.04, 0.02, 0.04, HOLZ)

    def p(t):
        return (-0.45 + 0.9 * t, 0.48 - 0.12 * math.sin(math.pi * t))
    n = 16
    for k in range(n):
        (x0, y0), (x1, y1) = p(k / n), p((k + 1) / n)
        out += linie((x0, y0, 0), (x1, y1, 0), 0.003, DUNKEL, 8)
    for k in range(1, 12):
        x, y = p(k / 12)
        out += dreh([(0, 0.0), (0.012, 0.025), (0.04, 0.024), (0.055, 0.0)], KETTE[k % len(KETTE)], n=6, x=x, y0=y - 0.06)
        out += quader(x - 0.006, y - 0.012, -0.006, x + 0.006, y, 0.006, DUNKEL)
    return out


# ---- Ostern ------------------------------------------------------------------------------------------------------

def osterei_riesig():
    """O6: grosses Osterei (lila mit gelbem Band und Punkten), wie die kleinen Eier der Fest-Deko."""
    ringe = [(0, 0.0), (0.06, 0.22), (0.22, 0.36), (0.45, 0.4), (0.68, 0.34), (0.88, 0.2), (1.0, 0.0)]
    out = dreh(ringe, LILA, n=12, farben=[LILA, LILA, GELB, GELB, LILA, LILA])
    for i in range(6):
        a = 2 * math.pi * (i + 0.5) / 6
        x, z = 0.355 * math.cos(a), 0.355 * math.sin(a)
        out += quader(x - 0.03, 0.7 - 0.03, z - 0.03, x + 0.03, 0.7 + 0.03, z + 0.03, WEISS)
    return out


# ---- Halloween ---------------------------------------------------------------------------------------------------

def geist():
    """H9: Geist mit gewelltem Saum, Augen, Mund und Armen."""
    prof = [(0.0, 0.16), (0.02, 0.17), (0.25, 0.14), (0.45, 0.13), (0.58, 0.11), (0.66, 0.06), (0.69, 0.0)]
    out = dreh(prof, WEISS, n=16)
    for i in range(8):
        a = 2 * math.pi * (i + 0.5) / 8
        x, z = 0.17 * math.cos(a), 0.17 * math.sin(a)
        out += quader(x - 0.03, 0, z - 0.03, x + 0.03, 0.04, z + 0.03, WEISS)
    out += quader(-0.06, 0.5, 0.115, -0.02, 0.56, 0.125, SCHWARZ) + quader(0.02, 0.5, 0.115, 0.06, 0.56, 0.125, SCHWARZ) + quader(-0.03, 0.4, 0.13, 0.03, 0.45, 0.14, SCHWARZ)
    out += quader(-0.24, 0.3, -0.03, -0.12, 0.36, 0.03, WEISS) + quader(0.12, 0.3, -0.03, 0.24, 0.36, 0.03, WEISS)
    return out


def hexenkessel():
    """H10: schwarzer Kessel auf drei Fuessen mit gruenem Trank und Blasen, darunter Holz mit Glut (leuchtet nachts)."""
    out = dreh([(0.06, 0.0), (0.06, 0.12), (0.12, 0.19), (0.24, 0.2), (0.32, 0.17), (0.34, 0.175), (0.35, 0.0)], SCHWARZ, n=14)
    out += dreh([(0.0, 0.0), (0.001, 0.16)], GIFT, n=14, y0=0.33)
    for x, z in [(0.13, 0), (-0.07, 0.11), (-0.07, -0.11)]:
        out += quader(x - 0.02, 0, z - 0.02, x + 0.02, 0.08, z + 0.02, SCHWARZ)
    for x, z, rr in [(0.05, 0.02, 0.03), (-0.04, -0.05, 0.025), (0.0, 0.07, 0.02)]:
        out += dreh([(0, 0.0), (rr, rr), (2 * rr, 0.0)], (190, 242, 100), n=6, x=x, z=z, y0=0.33)
    out += quader(-0.12, 0.0, -0.12, 0.12, 0.02, 0.12, (60, 40, 30))
    out += quader(-0.08, 0.02, -0.08, 0.08, 0.05, 0.08, GLUT)
    return out


def vogelscheuche():
    """H11: Vogelscheuche mit Kuerbiskopf, kariertem Hemd, Strohhaenden und Hut."""
    out = quader(-0.015, 0, -0.015, 0.015, 0.7, 0.015, HOLZ) + quader(-0.25, 0.45, -0.012, 0.25, 0.48, 0.012, HOLZ)
    out += quader(-0.1, 0.28, -0.06, 0.1, 0.5, 0.06, (185, 28, 28)) + quader(-0.1, 0.36, -0.065, 0.1, 0.38, 0.065, (120, 20, 20))
    out += quader(-0.22, 0.42, -0.04, 0.22, 0.5, 0.04, (185, 28, 28))
    out += quader(-0.28, 0.4, -0.03, -0.22, 0.47, 0.03, STROH) + quader(0.22, 0.4, -0.03, 0.28, 0.47, 0.03, STROH)
    out += dreh([(0, 0.0), (0.03, 0.08), (0.08, 0.1), (0.13, 0.08), (0.16, 0.0)], ORANGE, n=12, y0=0.5)
    out += quader(-0.05, 0.59, 0.085, -0.02, 0.62, 0.1, SCHWARZ) + quader(0.02, 0.59, 0.085, 0.05, 0.62, 0.1, SCHWARZ) + quader(-0.04, 0.54, 0.09, 0.04, 0.56, 0.1, SCHWARZ)
    out += dreh([(0, 0.15), (0.015, 0.15), (0.02, 0.06), (0.1, 0.02), (0.12, 0.0)], (60, 40, 20), n=12, y0=0.655)
    out += quader(-0.08, 0.2, -0.04, 0.08, 0.28, 0.04, (59, 72, 120))
    return out


def fledermaus_girlande():
    """H12: Girlande mit fuenf Fledermaeusen (orange Augen) zwischen zwei schwarzen Pfosten."""
    out = quader(-0.42, 0, -0.015, -0.39, 0.55, 0.015, SCHWARZ) + quader(0.39, 0, -0.015, 0.42, 0.55, 0.015, SCHWARZ)

    def p(t):
        return (-0.4 + 0.8 * t, 0.53 - 0.1 * math.sin(math.pi * t))
    n = 12
    for k in range(n):
        (x0, y0), (x1, y1) = p(k / n), p((k + 1) / n)
        out += linie((x0, y0, 0), (x1, y1, 0), 0.003, (90, 60, 40), 6)
    for k in range(1, 6):
        x, y = p(k / 6)
        y -= 0.06
        out += quader(x - 0.02, y - 0.03, -0.012, x + 0.02, y + 0.03, 0.012, SCHWARZ)
        for s in (-1, 1):
            out += flach([(x + s * 0.02, y + 0.02, 0), (x + s * 0.09, y + 0.04, 0), (x + s * 0.05, y - 0.01, 0), (x + s * 0.1, y - 0.02, 0)], SCHWARZ)
        out += quader(x - 0.012, y + 0.005, 0.012, x - 0.004, y + 0.013, 0.016, (250, 80, 30)) + quader(x + 0.004, y + 0.005, 0.012, x + 0.012, y + 0.013, 0.016, (250, 80, 30))
    return out


def spinnennetz_tor():
    """H13: Holztor mit grossem Spinnennetz und schwarzer Spinne."""
    braun = (70, 50, 35)
    out = quader(-0.32, 0, -0.015, -0.29, 0.62, 0.015, braun) + quader(0.29, 0, -0.015, 0.32, 0.62, 0.015, braun) + quader(-0.32, 0.6, -0.015, 0.32, 0.63, 0.015, braun)
    cx, cy, faden = 0.0, 0.36, (235, 235, 240)
    for i in range(8):
        a = 2 * math.pi * i / 8
        for k in range(6):
            t = (k + 0.5) / 6 * 0.26
            x, y = cx + t * math.cos(a), cy + t * math.sin(a)
            out += quader(x - 0.004, y - 0.004, -0.002, x + 0.004, y + 0.004, 0.002, faden)
    for ring in (0.08, 0.15, 0.22):
        for i in range(16):
            a = 2 * math.pi * i / 16
            x, y = cx + ring * math.cos(a), cy + ring * math.sin(a)
            out += quader(x - 0.006, y - 0.003, -0.002, x + 0.006, y + 0.003, 0.002, faden)
    out += dreh([(0, 0.0), (0.02, 0.035), (0.05, 0.03), (0.07, 0.0)], SCHWARZ, n=8, x=0.08, z=0.0, y0=0.24)
    for s in (-1, 1):
        for j in range(4):
            out += quader(min(0.08 + s * 0.02, 0.08 + s * 0.07), 0.26 + 0.01 * j, -0.003, max(0.08 + s * 0.02, 0.08 + s * 0.07), 0.265 + 0.01 * j, 0.003, SCHWARZ)
    return out


# ---- Fest-Laternen (Weisung P12-533: neue Entwuerfe L1 bis L4 statt Kasten auf Pfosten) -------------------------------

MAST, MAST_GRUEN, EISEN = (38, 38, 42), (22, 60, 44), (20, 20, 22)
GLAS = (255, 238, 110)          # Lichtfarbe, leuchtet nachts, tagsueber helles Glas
TANNE, TANNE_HELL = (22, 101, 52), (34, 128, 61)


def kugel(x, y, z, r, f, n=10):
    prof = [(r * (1 - math.cos(math.pi * k / 6)), r * math.sin(math.pi * k / 6)) for k in range(7)]
    return dreh(prof, f, n=n, x=x, z=z, y0=y - r)


def _gaskopf(y, f_rahmen, glas=GLAS, n=6):
    """Kopf einer Gaslaterne ab Hoehe y: Teller, nach oben weiteres Glas mit Eckstreben, Dach, Knauf (Gold)."""
    out = dreh([(0, 0.0), (0, 0.05), (0.02, 0.06), (0.02, 0.0)], f_rahmen, n=n, y0=y)
    out += dreh([(0, 0.0), (0, 0.048), (0.17, 0.072), (0.17, 0.0)], glas, n=n, y0=y + 0.02)
    for i in range(n):
        a = 2 * math.pi * (i + 0.5) / n
        out += linie((0.05 * math.cos(a), y + 0.02, 0.05 * math.sin(a)), (0.075 * math.cos(a), y + 0.19, 0.075 * math.sin(a)), 0.006, f_rahmen, 8)
    out += dreh([(0, 0.0), (0, 0.09), (0.015, 0.09), (0.07, 0.035), (0.1, 0.012), (0.1, 0.0)], f_rahmen, n=n, y0=y + 0.19)
    out += kugel(0, y + 0.31, 0, 0.018, GOLD, n=8)
    return out


def laterne_l1():
    """L1: nostalgische Gaslaterne, gruenschwarzer Mast mit Sockel und zwei goldenen Ringen, Glas wird nach oben weiter."""
    out = dreh([(0, 0.0), (0, 0.075), (0.05, 0.07), (0.07, 0.045), (0.12, 0.03), (0.12, 0.0)], MAST_GRUEN, n=8)
    out += zylinder(0, 0, 0.022, 0.12, 0.66, MAST_GRUEN, n=8)
    for y in (0.34, 0.6):
        out += dreh([(0, 0.0), (0, 0.032), (0.018, 0.032), (0.018, 0.0)], GOLD, n=8, y0=y)
    out += quader(-0.09, 0.62, -0.008, 0.09, 0.636, 0.008, MAST_GRUEN)
    out += dreh([(0, 0.022), (0.04, 0.05)], MAST_GRUEN, n=8, y0=0.66)
    return out + _gaskopf(0.70, MAST_GRUEN)


def laterne_l2():
    """L2: Weihnachtslaterne, Gaslaterne wie L1 mit Tannengruen um den Mast, Lichtern darin und roter Schleife unter dem Kopf."""
    out = laterne_l1()
    for k in range(64):
        a, y = k * 0.42, 0.14 + k * 0.0082
        x, z = 0.034 * math.cos(a), 0.034 * math.sin(a)
        out += quader(x - 0.016, y - 0.014, z - 0.016, x + 0.016, y + 0.014, z + 0.016, TANNE if k % 2 else TANNE_HELL)
        if k % 7 == 3:
            out += kugel(x * 1.5, y, z * 1.5, 0.009, KETTE[k % len(KETTE)], n=6)
    # Kranz unter dem Kopf und Schleife nach vorn
    for k in range(14):
        a = 2 * math.pi * k / 14
        x, z = 0.06 * math.cos(a), 0.06 * math.sin(a)
        out += quader(x - 0.02, 0.665, z - 0.02, x + 0.02, 0.7, z + 0.02, TANNE if k % 2 else TANNE_HELL)
    out += flach([(0.0, 0.68, 0.085), (-0.06, 0.71, 0.09), (-0.06, 0.65, 0.09)], ROT) + flach([(0.0, 0.68, 0.085), (0.06, 0.71, 0.09), (0.06, 0.65, 0.09)], ROT)
    out += quader(-0.012, 0.668, 0.08, 0.012, 0.692, 0.095, ROT)
    out += flach([(-0.008, 0.672, 0.09), (-0.03, 0.6, 0.092), (-0.015, 0.6, 0.092)], ROT) + flach([(0.008, 0.672, 0.09), (0.03, 0.6, 0.092), (0.015, 0.6, 0.092)], ROT)
    return out


def laterne_l3():
    """L3: schmiedeeiserne Laterne (Halloween), Vierkant-Mast mit Spitze, Bogen mit Schnoerkel, haengende Laterne mit oranger Glut."""
    out = quader(-0.07, 0, -0.07, 0.07, 0.05, 0.07, (60, 60, 64)) + quader(-0.05, 0.05, -0.05, 0.05, 0.08, 0.05, EISEN)
    out += quader(-0.016, 0.08, -0.016, 0.016, 0.9, 0.016, EISEN)
    for y in (0.3, 0.55):
        out += quader(-0.026, y, -0.026, 0.026, y + 0.02, 0.026, EISEN)
    out += kegel(0, 0, 0.025, 0.9, 0.98, EISEN, n=4)
    # Bogen nach vorn (+Z) mit Schnoerkel darunter
    bogen = [(0.0, 0.86 + 0.06 * math.sin(math.pi * k / 12), 0.26 * k / 12) for k in range(13)]
    for a, b in zip(bogen, bogen[1:]):
        out += linie(a, b, 0.01, EISEN, 3)
    for k in range(16):
        w = 2 * math.pi * k / 14
        r = 0.05 * (1 - k / 18)
        out += quader(-0.006, 0.8 + r * math.sin(w) - 0.006, 0.08 + r * math.cos(w) - 0.006, 0.006, 0.8 + r * math.sin(w) + 0.006, 0.08 + r * math.cos(w) + 0.006, EISEN)
    # haengende Laterne: Kaefig mit Glut, spitzes Dach, Ring
    zx, zz, y0 = 0.0, 0.25, 0.6
    out += linie((zx, 0.86, zz), (zx, y0 + 0.2, zz), 0.005, EISEN, 6)
    out += quader(zx - 0.05, y0 + 0.02, zz - 0.05, zx + 0.05, y0 + 0.15, zz + 0.05, GLUT)
    for sx in (-1, 1):
        for sz in (-1, 1):
            out += quader(zx + sx * 0.055 - 0.007, y0, zz + sz * 0.055 - 0.007, zx + sx * 0.055 + 0.007, y0 + 0.17, zz + sz * 0.055 + 0.007, EISEN)
    out += quader(zx - 0.062, y0, zz - 0.062, zx + 0.062, y0 + 0.02, zz + 0.062, EISEN)
    out += kegel(zx, zz, 0.085, y0 + 0.15, y0 + 0.22, EISEN, n=4)
    return out


def laterne_l4():
    """L4: Parklaterne mit zwei Kugelleuchten an geschwungenen Armen, gusseiserner Sockel, Gold-Ringe."""
    out = dreh([(0, 0.0), (0, 0.07), (0.1, 0.06), (0.12, 0.035), (0.2, 0.026), (0.2, 0.0)], MAST, n=10)
    out += zylinder(0, 0, 0.02, 0.2, 0.78, MAST, n=8)
    for y in (0.2, 0.5):
        out += dreh([(0, 0.0), (0, 0.03), (0.015, 0.03), (0.015, 0.0)], GOLD, n=8, y0=y)
    for s in (-1, 1):
        arm = [(s * 0.2 * k / 10, 0.7 + 0.12 * math.sin(math.pi * k / 14), 0.0) for k in range(11)]
        for a, b in zip(arm, arm[1:]):
            out += linie(a, b, 0.009, MAST, 3)
        out += dreh([(0, 0.0), (0, 0.03), (0.02, 0.03), (0.02, 0.0)], MAST, n=8, x=s * 0.2, y0=arm[-1][1] - 0.005)
        out += kugel(s * 0.2, arm[-1][1] + 0.075, 0, 0.06, GLAS, n=12)
        out += kugel(s * 0.2, arm[-1][1] + 0.14, 0, 0.012, GOLD, n=6)
    out += kugel(0, 0.82, 0, 0.03, GOLD, n=8)
    return out


FORMEN = {
    "fest-wunderkerzen": wunderkerzen,
    "fest-raketen_batterie": raketen_batterie,
    "fest-neujahrsglocke": neujahrsglocke,
    "fest-lichterkette": lichterkette,
    "fest-osterei_riesig": osterei_riesig,
    "fest-geist": geist,
    "fest-hexenkessel": hexenkessel,
    "fest-vogelscheuche": vogelscheuche,
    "fest-fledermaus_girlande": fledermaus_girlande,
    "fest-spinnennetz_tor": spinnennetz_tor,
    "fest-laterne_L1": laterne_l1,
    "fest-laterne_L2": laterne_l2,
    "fest-laterne_L3": laterne_l3,
    "fest-laterne_L4": laterne_l4,
    "fest-raketenreihe": raketenreihe,
}


def form(name):
    """Dreiecke ((ecke1, ecke2, ecke3), farbe, (eckfarben)) der Form mit diesem Modellnamen."""
    return FORMEN[name]()
