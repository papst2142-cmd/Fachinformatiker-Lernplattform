#!/usr/bin/env python3
"""Malt das Symbolbild der Anzeige von "Die Drachen": symbole.py <zielordner>  ->  symbole.png und symbole.json (Name: x, y, Breite, Hoehe).

Alle Symbole liegen in EINEM Bild, damit die ganze Anzeige mit einem Zeichenaufruf auskommt. Selbst gezeichnet, keine fremden Vorlagen.
"""
import json
import math
import sys

from PIL import Image, ImageDraw

ZELLE, FEIN, SPALTEN = 96, 4, 8
symbole = {}


def symbol(f):
    symbole[f.__name__] = f
    return f


class Stift:
    """Zeichnet in Einheiten von -1 bis 1, Mitte der Zelle = 0, 0."""

    def __init__(self):
        self.gross = ZELLE * FEIN
        self.bild = Image.new("RGBA", (self.gross, self.gross))
        self.d = ImageDraw.Draw(self.bild)

    def p(self, punkte):
        m = self.gross / 2
        return [(m + x * m * 0.92, m + y * m * 0.92) for x, y in punkte]

    def flaeche(self, punkte, farbe):
        self.d.polygon(self.p(punkte), farbe)

    def linie(self, punkte, farbe, breit):
        w = int(breit * self.gross / 2)
        self.d.line(self.p(punkte), farbe, w, joint="curve")
        for x, y in self.p(punkte):
            self.d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), farbe)

    def kreis(self, x, y, r, farbe, rand=None, breit=0.0):
        a, b = self.p([(x - r, y - r), (x + r, y + r)])
        self.d.ellipse((*a, *b), farbe, rand, int(breit * self.gross / 2))

    def fertig(self):
        # Farbe unter durchsichtigen Raendern angleichen: sonst entsteht beim Verkleinern ein dunkler Saum
        return self.bild.convert("RGBa").resize((ZELLE, ZELLE), Image.LANCZOS).convert("RGBA")


W = "#ffffff"


@symbol
def scheibe(s):
    s.kreis(0, 0, 1, W)


@symbol
def reif(s):
    s.kreis(0, 0, 1, None, W, 0.09)


@symbol
def herz(s):
    form = [(0.95 * 16 * math.sin(t) ** 3 / 17, -(13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 17) for t in [i * math.tau / 60 for i in range(60)]]
    s.flaeche(form, "#3a0a12")
    s.flaeche([(x * 0.84, y * 0.84 - 0.01) for x, y in form], "#ff4d5a")
    s.kreis(-0.38, -0.36, 0.14, "#ffb3b8")


def edelstein(s, mitte, hell, licht, dunkel):
    oben, unten = (0, -0.95), (0, 0.95)
    lo, ro, lu, ru = (-0.56, -0.32), (0.56, -0.32), (-0.48, 0.38), (0.48, 0.38)
    mo, mu = (0.1, -0.24), (0.06, 0.46)
    s.linie([oben, ro, ru, unten, lu, lo, oben], "#1e0d05", 0.16)
    s.flaeche([oben, mo, mu, unten, lu, lo], mitte)
    s.flaeche([oben, ro, ru, unten, mu, mo], hell)
    s.flaeche([oben, lo, (-0.14, -0.2), mo], licht)
    s.flaeche([mu, ru, unten], dunkel)


@symbol
def kristall(s):
    edelstein(s, "#db781a", "#ffbd47", "#ffeda8", "#b3540f")


def stern_form(r):
    return [(math.sin(i * math.pi / 5) * (r if i % 2 == 0 else r * 0.45), -math.cos(i * math.pi / 5) * (r if i % 2 == 0 else r * 0.45)) for i in range(10)]


@symbol
def stern(s):
    s.linie([*stern_form(0.86), stern_form(0.86)[0]], "#3a2504", 0.14)
    s.flaeche(stern_form(0.88), "#ffc83d")
    s.flaeche([(x - 0.03, y - 0.03) for x, y in stern_form(0.5)], "#ffe796")


@symbol
def stern_leer(s):
    s.flaeche(stern_form(0.88), "#1c1826")
    s.linie([*stern_form(0.84), stern_form(0.84)[0]], "#8d8778", 0.09)


@symbol
def pause(s):
    for x in (-0.36, 0.36):
        s.flaeche([(x - 0.19, -0.62), (x + 0.19, -0.62), (x + 0.19, 0.62), (x - 0.19, 0.62)], W)


@symbol
def weiter(s):
    s.flaeche([(-0.45, -0.7), (0.72, 0), (-0.45, 0.7)], W)


@symbol
def zahnrad(s):
    n = 8
    form = []
    for i in range(n):
        for w, r in ((-0.30, 0.62), (-0.19, 0.92), (0.19, 0.92), (0.30, 0.62)):
            a = (i + w) * math.tau / n
            form.append((math.cos(a) * r, math.sin(a) * r))
    s.flaeche(form, W)
    s.kreis(0, 0, 0.3, (0, 0, 0, 0))


@symbol
def zu(s):
    s.linie([(-0.5, -0.5), (0.5, 0.5)], W, 0.2)
    s.linie([(-0.5, 0.5), (0.5, -0.5)], W, 0.2)


@symbol
def links(s):
    s.linie([(0.3, -0.6), (-0.35, 0), (0.3, 0.6)], W, 0.2)


@symbol
def rechts(s):
    s.linie([(-0.3, -0.6), (0.35, 0), (-0.3, 0.6)], W, 0.2)


@symbol
def schloss(s):
    s.linie([(-0.36, -0.05), (-0.36, -0.4), (-0.2, -0.66), (0, -0.74), (0.2, -0.66), (0.36, -0.4), (0.36, -0.05)], W, 0.17)
    s.flaeche([(-0.6, -0.08), (0.6, -0.08), (0.6, 0.76), (-0.6, 0.76)], W)
    s.kreis(0, 0.24, 0.13, (0, 0, 0, 0))
    s.flaeche([(-0.06, 0.26), (0.06, 0.26), (0.1, 0.56), (-0.1, 0.56)], (0, 0, 0, 0))


@symbol
def buch(s):
    s.flaeche([(-0.9, -0.55), (-0.45, -0.66), (0, -0.5), (0, 0.66), (-0.45, 0.5), (-0.9, 0.6)], "#efe3c4")
    s.flaeche([(0.9, -0.55), (0.45, -0.66), (0, -0.5), (0, 0.66), (0.45, 0.5), (0.9, 0.6)], "#d9c99e")
    for y in (-0.25, 0.0, 0.25):
        s.linie([(-0.7, y - 0.05), (-0.2, y + 0.04)], "#8a7446", 0.07)
        s.linie([(0.7, y - 0.05), (0.2, y + 0.04)], "#8a7446", 0.07)


@symbol
def drache(s):
    """Fluegel und Kopf von vorn, weiss: die Farbe gibt das Element."""
    s.flaeche([(-0.98, 0.02), (-0.6, -0.55), (-0.2, -0.3), (0, 0.02), (0.2, -0.3), (0.6, -0.55), (0.98, 0.02), (0.62, -0.06), (0.4, 0.2), (0.2, 0.12), (0, 0.72), (-0.2, 0.12), (-0.4, 0.2), (-0.62, -0.06)], W)
    s.flaeche([(-0.16, -0.12), (-0.2, -0.62), (-0.07, -0.34), (0.07, -0.34), (0.2, -0.62), (0.16, -0.12), (0, 0.16)], W)


@symbol
def fliegen(s):
    """Direkte Steuerung: Drache im Fadenkreuz."""
    s.kreis(0, 0, 0.72, None, W, 0.1)
    for a in range(4):
        c, t = math.cos(a * math.pi / 2), math.sin(a * math.pi / 2)
        s.linie([(c * 0.6, t * 0.6), (c * 0.95, t * 0.95)], W, 0.13)
    s.flaeche([(-0.46, 0.05), (-0.2, -0.24), (0, 0), (0.2, -0.24), (0.46, 0.05), (0.15, 0.04), (0, 0.34), (-0.15, 0.04)], W)


@symbol
def oben(s):
    """Zurueck in die Uebersicht: Auge von oben ueber dem Feld."""
    s.flaeche([(-0.9, 0.35), (0, -0.05), (0.9, 0.35), (0, 0.78)], W)
    s.linie([(0, -0.9), (0, -0.3)], W, 0.14)
    s.flaeche([(-0.26, -0.42), (0.26, -0.42), (0, -0.1)], W)


@symbol
def angriff(s):
    """Atem des Drachen."""
    s.flaeche([(-0.9, 0.12), (-0.5, -0.2), (-0.36, 0.02), (0.05, -0.62), (0.1, -0.22), (0.62, -0.5), (0.5, -0.1), (0.95, 0.1), (0.5, 0.2), (0.6, 0.56), (0.12, 0.34), (0, 0.72), (-0.3, 0.2), (-0.52, 0.4)], W)


# ---------------- Tuerme
@symbol
def turm_kristall(s):
    edelstein(s, "#8a4fe0", "#b98aff", "#efe0ff", "#5a2ba3")


@symbol
def turm_bogen(s):
    s.linie([(-0.45, -0.85), (0.1, -0.62), (0.42, -0.2), (0.42, 0.2), (0.1, 0.62), (-0.45, 0.85)], "#c98a45", 0.17)
    s.linie([(-0.45, -0.85), (-0.45, 0.85)], "#efe6d2", 0.05)
    s.linie([(-0.75, 0), (0.7, 0)], "#efe6d2", 0.09)
    s.flaeche([(0.95, 0), (0.6, -0.2), (0.6, 0.2)], "#e4e9f0")
    s.flaeche([(-0.92, -0.2), (-0.62, 0), (-0.92, 0.2), (-0.72, 0)], "#ff7a55")


@symbol
def turm_kanone(s):
    s.flaeche([(-0.62, 0.3), (0.3, -0.62), (0.74, -0.2), (-0.2, 0.72)], "#7c8796")
    s.flaeche([(-0.62, 0.3), (0.3, -0.62), (0.44, -0.49), (-0.48, 0.43)], "#aab4c0")
    s.linie([(0.26, -0.66), (0.78, -0.16)], "#c3ccd6", 0.17)
    s.kreis(-0.32, 0.42, 0.42, "#8f5f35", "#5a3a1e", 0.08)
    s.kreis(-0.32, 0.42, 0.13, "#5a3a1e")
    s.kreis(0.72, -0.72, 0.2, "#2a2d34")


@symbol
def turm_gift(s):
    s.flaeche([(-0.72, -0.2), (0.72, -0.2), (0.42, 0.42), (0.14, 0.5), (0.14, 0.66), (0.44, 0.86), (-0.44, 0.86), (-0.14, 0.66), (-0.14, 0.5), (-0.42, 0.42)], "#8f8a80")
    s.flaeche([(-0.72, -0.2), (-0.3, -0.2), (-0.1, 0.5), (-0.42, 0.42)], "#b3ada0")
    a, b = s.p([(-0.72, -0.36), (0.72, -0.04)])
    s.d.ellipse((*a, *b), "#6cf23a")
    for x, y, r in ((-0.3, -0.5, 0.15), (0.12, -0.72, 0.19), (0.44, -0.46, 0.11)):
        s.kreis(x, y, r, "#8dff5a")


@symbol
def turm_wache(s):
    form = [(-0.95 + 1.9 * i / 20, -0.62 * math.sin(math.pi * i / 20)) for i in range(21)]
    s.flaeche([*form, *[(x, -y) for x, y in reversed(form)]], "#f3ead2")
    s.kreis(0, 0, 0.42, "#3f9ad6")
    s.kreis(0, 0, 0.2, "#10222f")
    s.kreis(-0.13, -0.15, 0.1, "#ffffff")
    s.linie(form, "#7a5a2a", 0.1)
    s.linie([(x, -y) for x, y in form], "#7a5a2a", 0.1)


def kasten(nur_rand):
    """Abgerundeter Kasten 48 x 48 fuer Neunteiler (Rand 16)."""
    g = 48 * FEIN
    b = Image.new("RGBA", (g, g))
    ImageDraw.Draw(b).rounded_rectangle((0, 0, g - 1, g - 1), 12 * FEIN, None if nur_rand else W, W if nur_rand else None, 2 * FEIN)
    return b.convert("RGBa").resize((48, 48), Image.LANCZOS).convert("RGBA")


def main():
    ziel = sys.argv[1]
    rand = 2
    schritt = ZELLE + 2 * rand
    zeilen = math.ceil((len(symbole) + 1) / SPALTEN)
    bild = Image.new("RGBA", (SPALTEN * schritt, zeilen * schritt))
    orte = {}
    for i, (name, f) in enumerate(symbole.items()):
        s = Stift()
        f(s)
        x, y = i % SPALTEN * schritt + rand, i // SPALTEN * schritt + rand
        bild.paste(s.fertig(), (x, y))
        orte[name] = [x, y, ZELLE, ZELLE]
    # letzte Zelle: die zwei Kaesten und ein weisser Fleck fuer Balken und Linien
    x, y = (SPALTEN - 1) * schritt + rand, (zeilen - 1) * schritt + rand
    for name, dx, teil in (("kasten", 0, kasten(False)), ("rahmen", 49, kasten(True))):
        bild.paste(teil, (x + dx - 1, y))
        orte[name] = [x + dx - 1, y, 48, 48]
    bild.paste(Image.new("RGBA", (16, 16), W), (x, y + 60))
    orte["weiss"] = [x + 4, y + 64, 8, 8]
    bild.save(f"{ziel}/symbole.png")
    with open(f"{ziel}/symbole.json", "w", encoding="utf-8") as f:
        json.dump(orte, f, indent=1)
        f.write("\n")
    print(f"SYMBOLE {len(symbole)} in {bild.size[0]}x{bild.size[1]}")


main()
