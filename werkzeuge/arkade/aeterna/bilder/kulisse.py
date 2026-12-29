#!/usr/bin/env python3
"""Weisung ARK-104/107: baut die gemeinsamen Bilder der Kulisse aus CC0-Bildern (Poly Haven, ambientCG).

  kulisse.py <vorrat> <arkade/arkade_aeterna_a/grafik>      vorrat = Ordner fuer die geladenen Quellen (fehlende werden geholt)

Jedes Ergebnis ist ein Stapel quadratischer Bilder untereinander; Godot liest ihn als EIN Bildfeld (Texture2DArray). So teilen sich alle
Gebaeude, Baeume, Felsen und Graeser einen Stoff und bleiben je Netz ein Aufruf.
  boden_farbe.png   5 Boeden, Alpha = Hoehe (fuer weiche, natuerliche Uebergaenge)      boden_normal.png  Neigung (R, G), Rauheit (B)
  stoff_farbe.png   15 Stoffe als Zeichnung um Mittelgrau (die Farbe kommt aus dem Modell), Alpha = Ausschnitt der Blaetter
  stoff_normal.png  Neigung (R, G), Rauheit (B)                                       wasser_normal.png  Wellen, selbst gerechnet
Die Reihenfolge der Stoffe steht genauso in backen.gd und AeKulisse.cs.
"""
import json
import os
import subprocess
import sys
import zipfile

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

G = 512
VORRAT, ZIEL = sys.argv[1:3]
#        Quelle, Ton (RGB-Faktor), Saettigung, Helligkeit im Mittel
BODEN = [
    ("a:Grass004", (0.92, 1.0, 0.72), 0.82, 0.30),          # 0 Wiese
    ("a:Ground003", (0.95, 0.96, 0.85), 0.80, 0.235),       # 1 Waldboden mit Klee
    ("p:mossy_rock", (1.0, 1.0, 0.96), 0.55, 0.37),         # 2 Fels
    ("p:brown_mud_dry", (1.0, 0.98, 0.93), 0.6, 0.315),      # 3 Weg, festgetretene Erde
    ("p:ganges_river_pebbles", (1.0, 1.0, 0.96), 0.7, 0.36),  # 4 Kies am Ufer
]
#        Quelle, Kontrast, Anteil der eigenen Farbtoene
STOFFE = [None, ("p:bark_brown_02", 1.0, 0.5), ("p:japanese_cedar_bark", 1.5, 0.3), ("p:brown_planks_03", 1.0, 0.2),
          ("p:rock_face_03", 1.2, 0.3), ("p:hessian_230", 0.55, 0.1), ("p:roof_slates_02", 1.0, 0.2), ("p:thatch_roof_angled", 0.9, 0.2),
          ("p:mossy_rock", 1.0, 0.8), ("p:brown_mud_dry", 1.1, 0.4)]


def laden(url, ziel):
    if not os.path.exists(ziel):
        subprocess.run(["curl", "-sSfL", "-o", ziel + ".teil", url], check=True)
        os.replace(ziel + ".teil", ziel)
    return ziel


def quelle(name):
    """Farbe, Neigung, Rauheit, Hoehe als Bilder (1024)."""
    art, n = name.split(":")
    if art == "p":
        d = json.load(open(laden(f"https://api.polyhaven.com/files/{n}", f"{VORRAT}/{n}.json")))
        d = {k.lower(): v for k, v in d.items()}
        def bild(k):
            f = d[k]["1k"]
            f = f.get("jpg") or f["png"]
            return Image.open(laden(f["url"], f"{VORRAT}/{n}.{k}.{f['url'].rsplit('.', 1)[1]}"))
        return bild("diffuse"), bild("nor_gl"), bild("rough"), bild("displacement")
    o = blatt_ordner(n)
    return tuple(Image.open(f"{o}/{n}_1K-JPG_{k}.jpg") for k in ("Color", "NormalGL", "Roughness", "Displacement"))


def blatt_ordner(n):
    o = f"{VORRAT}/{n}"
    if not os.path.exists(f"{o}/{n}_1K-JPG_Color.jpg"):
        os.makedirs(o, exist_ok=True)
        zipfile.ZipFile(laden(f"https://ambientcg.com/get?file={n}_1K-JPG.zip", f"{VORRAT}/{n}.zip")).extractall(o)
    return o


def feld(im, art="RGB"):
    if im.mode.startswith("I"):  # 16 Bit
        a = np.asarray(im).astype(np.float32)
        im = Image.fromarray((a / max(1.0, a.max()) * 255).astype(np.uint8))
    return np.asarray(im.convert(art).resize((G, G), Image.LANCZOS)).astype(np.float32) / 255


def stapel(l, art, name):
    Image.fromarray(np.concatenate([(np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8) for a in l]), art).save(f"{ZIEL}/{name}.png")


def grau(a):
    return a @ np.array([0.3, 0.59, 0.11], np.float32)


def normal(n, r):
    return np.dstack([n[..., 0], n[..., 1], r])


# ---------------- Boden
def boden():
    farben, neigung = [], []
    for name, ton, satt, hell in BODEN:
        c, n, r, h = quelle(name)
        c = feld(c) * np.array(ton, np.float32)
        g = grau(c)[..., None]
        c = g + (c - g) * satt
        # grosse Flecken der Vorlage herausnehmen: sonst sieht man die Wiederholung
        klein = Image.fromarray((np.clip(np.tile(c, (3, 3, 1)), 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(70))
        fleck = np.asarray(klein).astype(np.float32)[G:2 * G, G:2 * G] / 255
        c = c / np.maximum(fleck, 0.02) * (0.25 * fleck + 0.75 * c.mean((0, 1)))
        c *= hell / grau(c).mean()
        h = feld(h, "L")
        h = np.clip((h - h.mean()) / (4 * h.std() + 1e-4) + 0.5, 0, 1)
        farben.append(np.dstack([c, h]))
        neigung.append(normal(feld(n), feld(r, "L")))
    stapel(farben, "RGBA", "boden_farbe")
    stapel(neigung, "RGB", "boden_normal")


# ---------------- Stoffe
def zeichnung(c, kontrast, bunt, maske=None):
    """Bild um Mittelgrau: im Spiel mal 2 mal Modellfarbe. Farbtoene nur anteilig, damit die Farben des Spiels bleiben."""
    wahl = maske > 0.5 if maske is not None else np.ones(c.shape[:2], bool)
    c = c / np.maximum(c[wahl].mean(0), 0.02)
    g = grau(c)[..., None]
    c = g + (c - g) * bunt
    return 0.5 * np.maximum(1 + (c - 1) * kontrast, 0.0)


def hirnholz():
    y, x = np.mgrid[0:G, 0:G].astype(np.float32) / G - 0.5
    w = np.arctan2(y, x)
    d = np.hypot(x, y) * (1 + 0.05 * np.sin(3 * w + 1) + 0.03 * np.sin(5 * w))
    g = 0.5 + 0.09 * np.sin(d * 150) * np.clip(d * 6, 0.3, 1) - 0.25 * np.clip((d - 0.43) * 30, 0, 1)
    for k in (0.4, 2.1, 4.0):  # Risse
        g -= 0.16 * np.exp(-((w - k + np.pi) % (2 * np.pi) - np.pi) ** 2 * 900) * (d > 0.04)
    return np.dstack([g, g, g])


def einsetzen(ziel, nz, stueck, neig, mitte, groesse, winkel, hell):
    """Ein Blatt (RGBA) mit seiner Neigung gedreht und verkleinert auf das grosse Bild legen."""
    f = groesse / max(stueck.size)
    s = (max(1, int(stueck.width * f)), max(1, int(stueck.height * f)))
    b = stueck.resize(s, Image.LANCZOS).rotate(winkel, Image.BICUBIC, expand=True)
    n = neig.resize(s, Image.LANCZOS).rotate(winkel, Image.BICUBIC, expand=True, fillcolor=(128, 128, 255))
    a = np.asarray(n).astype(np.float32) / 127.5 - 1
    c0, s0 = np.cos(np.radians(winkel)), np.sin(np.radians(winkel))
    a = np.dstack([a[..., 0] * c0 - a[..., 1] * s0, a[..., 0] * s0 + a[..., 1] * c0, a[..., 2]])
    n = Image.fromarray(((a + 1) * 127.5).clip(0, 255).astype(np.uint8))
    e = Image.merge("RGBA", [k.point(lambda v: min(255, int(v * hell))) for k in b.split()[:3]] + [b.getchannel("A")])
    ort = (int(mitte[0] - b.width / 2), int(mitte[1] - b.height / 2))
    ziel.paste(e, ort, e.getchannel("A"))
    nz.paste(n, ort, e.getchannel("A"))


def blaetter(n, felder):
    o = blatt_ordner(n)
    c, a, nn = (Image.open(f"{o}/{n}_1K-JPG_{k}.jpg") for k in ("Color", "Opacity", "NormalGL"))
    c = c.convert("RGB")
    c.putalpha(a.convert("L"))
    l = []
    for f in felder:
        t = c.crop(f)
        k = t.getchannel("A").point(lambda v: 255 if v > 60 else 0).getbbox()
        l.append((t.crop(k), nn.convert("RGB").crop(f).crop(k)))
    return l


def ast_laub(rng):
    """Zweigbueschel aus einzelnen Buchenblaettern (LeafSet024): aussen hell, innen dunkel."""
    B = 2 * G
    bild, neig = Image.new("RGBA", (B, B), (0, 0, 0, 0)), Image.new("RGB", (B, B), (128, 128, 255))
    l = blaetter("LeafSet024", [(x * 341, y * 341, x * 341 + 341, y * 341 + 341) for y in range(3) for x in range(3)])
    n = 190
    for k in range(n):
        t = k / n
        w = k * 2.39996
        d = (1 - t) ** 0.62 * 0.4 * B * (1 + 0.13 * np.sin(w * 5 + 0.6) + rng.uniform(-0.14, 0.05))
        p = (B / 2 + np.cos(w) * d, B / 2 - np.sin(w) * d)
        # Blattspitze zeigt nach aussen
        einsetzen(bild, neig, *l[k % 9], p, B * rng.uniform(0.1, 0.145), np.degrees(w) - 90 + rng.uniform(-35, 35), 0.45 + 0.75 * t + rng.uniform(-0.14, 0.14))
    return bild, neig


def ast_nadel(rng):
    """Fichtenzweig, selbst gemalt: Stiel links in der Mitte, Spitze rechts, Seitenzweige mit einzelnen Nadeln. Innen dunkel, Triebspitzen hell."""
    B = 2 * G
    bild, neig = Image.new("RGBA", (B, B), (0, 0, 0, 0)), Image.new("RGB", (B, B), (128, 128, 255))
    z, zn = ImageDraw.Draw(bild), ImageDraw.Draw(neig)

    def zweig(x, y, w, lang, hell):
        n = int(lang / 7)
        for lage in range(2):  # erst die dunklen Nadeln unten, dann die hellen oben
            for i in range(n):
                q = i / n
                px, py = x + np.cos(w) * lang * q, y - np.sin(w) * lang * q
                for s in (-1, 1):
                    ab = w + s * np.radians(rng.uniform(30, 62) * (1 - 0.35 * q)) * (1 if lage == 0 else 0.6)
                    nl = B * rng.uniform(0.045, 0.062) * (1 - 0.45 * q)
                    ex, ey = px + np.cos(ab) * nl, py - np.sin(ab) * nl
                    f = hell * (0.55 if lage == 0 else 0.95) * (0.8 + 0.4 * q) * rng.uniform(0.85, 1.15)
                    dx, dy = np.sin(ab) * 5.5, np.cos(ab) * 5.5
                    m = ((px + ex) / 2, (py + ey) / 2)
                    r = [(px, py), (m[0] + dx, m[1] + dy), (ex, ey), (m[0] - dx, m[1] - dy)]
                    z.polygon(r, fill=tuple(int(min(255, v * f)) for v in (112, 150, 92)) + (255,))
                    zn.polygon(r, fill=(int(128 + 50 * np.cos(ab)), int(128 + 50 * np.sin(ab)), 235))
            if lage == 0:
                z.line([(x, y), (x + np.cos(w) * lang * 0.9, y - np.sin(w) * lang * 0.9)], fill=(84, 62, 44, 255), width=9)

    # ein Faecher aus drei Zweigen auf EINER Tafel: so braucht eine Lage des Baums nur fuenf bis sieben Tafeln
    for haupt, laenge, dunkel in ((0.52, 0.86, 0.86), (-0.52, 0.86, 0.86), (0.0, 0.95, 1.0)):
        x0, y0 = B * 0.02, B / 2
        for k in range(8):
            t = k / 7
            x, y = x0 + np.cos(haupt) * B * laenge * 0.78 * t, y0 - np.sin(haupt) * B * laenge * 0.78 * t
            for s in (-1, 1):
                zweig(x, y, haupt + s * np.radians(52 - 14 * t), B * (0.27 - 0.13 * t), dunkel * (0.72 + 0.4 * t) + rng.uniform(-0.06, 0.06))
        zweig(x0, y0, haupt, B * laenge, 1.05 * dunkel)
    return bild, neig


def ballen(rng):
    """Eine ganze Laubkugel auf einer Tafel: viele kleine Blattbueschel, jedes mit Schatten auf dem darunter. Die Rundung (Licht) rechnet das Spiel."""
    B = 2 * G
    bild, neig = Image.new("RGBA", (B, B), (0, 0, 0, 0)), Image.new("RGB", (B, B), (128, 128, 255))
    l = blaetter("LeafSet024", [(x * 341, y * 341, x * 341 + 341, y * 341 + 341) for y in range(3) for x in range(3)])
    mitten = []
    n = 46
    for k in range(n):  # von aussen (hinten) nach innen (vorn)
        t = k / (n - 1)
        w = k * 2.39996
        d = np.sqrt(1 - t) * 0.385 * B * (1 + rng.uniform(-0.05, 0.05))
        mitten.append((B / 2 + np.cos(w) * d, B / 2 - np.sin(w) * d, t))
    for mx, my, t in mitten:
        r = B * (0.075 + 0.03 * t) * rng.uniform(0.9, 1.15)
        dunkel = Image.new("L", (B, B), 0)
        ImageDraw.Draw(dunkel).ellipse([mx - r * 1.5, my - r * 1.5, mx + r * 1.5, my + r * 1.5], fill=120)
        dunkel = np.asarray(dunkel.filter(ImageFilter.GaussianBlur(r * 0.35))).astype(np.float32) / 255
        a = np.asarray(bild).astype(np.float32)
        a[..., :3] *= (1 - dunkel)[..., None]
        bild = Image.fromarray(a.astype(np.uint8))
        ton = rng.uniform(0.84, 1.1) * (0.92 - 0.14 * t ** 4)
        for q in range(20):
            u = q / 20
            w = q * 2.39996 + mx
            d = (1 - u) ** 0.6 * r
            einsetzen(bild, neig, *l[(q + int(mx)) % 9], (mx + np.cos(w) * d, my - np.sin(w) * d), B * rng.uniform(0.062, 0.085), np.degrees(w) - 90 + rng.uniform(-35, 35),
                      ton * (0.55 + 0.6 * u))
    return bild, neig


def beeren(rng):
    """Fuenf einzelne Beeren, verstreut; ihre Farben traegt das Bild selbst."""
    B = 2 * G
    bild, neig = Image.new("RGBA", (B, B), (120, 10, 28, 0)), Image.new("RGB", (B, B), (128, 128, 255))
    z = ImageDraw.Draw(bild)
    for k in range(5):
        w = k / 5 * 2 * np.pi + rng.uniform(-0.3, 0.3)
        d, r = B * rng.uniform(0.2, 0.33), B * rng.uniform(0.11, 0.14)
        x, y = B / 2 + np.cos(w) * d, B / 2 + np.sin(w) * d
        for f in np.linspace(1, 0, 14):  # rund: Rand dunkel, oben links hell
            mx, my = x - r * 0.25 * (1 - f), y - r * 0.25 * (1 - f)
            z.ellipse([mx - r * f, my - r * f, mx + r * f, my + r * f], fill=(int(130 + 110 * (1 - f)), int(10 + 40 * (1 - f)), int(34 + 40 * (1 - f)), 255))
        z.ellipse([x - r * 0.5, y - r * 0.55, x - r * 0.15, y - r * 0.2], fill=(255, 190, 190, 255))
    return bild, neig


def halme(rng, blumen):
    """Grasbueschel, selbst gemalt: Fuss unten in der Mitte, Halme biegen sich nach aussen."""
    B = 2 * G
    bild, neig = Image.new("RGBA", (B, B), (0, 0, 0, 0)), Image.new("RGB", (B, B), (128, 128, 255))
    z, zn = ImageDraw.Draw(bild), ImageDraw.Draw(neig)
    koepfe = []
    n = 34 if blumen else 95
    for k in range(n):
        t = k / n
        x0 = B * (0.5 + rng.normal(0, 0.1))
        bieg = rng.normal(0, 0.2) + (x0 / B - 0.5) * 1.3
        h = B * rng.uniform(0.45, 0.93) * (0.6 if blumen else 1) * (1 - 0.45 * min(1, abs(bieg)))
        br = B * rng.uniform(0.007, 0.013)
        m = [(x0 + bieg * B * 0.55 * q ** 1.8, B - h * q) for q in np.linspace(0, 1, 9)]
        ton = rng.uniform(0.75, 1.15) * (0.7 + 0.4 * t)
        for i in range(8):
            q0, q1 = i / 8, (i + 1) / 8
            f = ton * (0.45 + 0.7 * q0)
            c = tuple(int(min(255, v * f)) for v in ((70, 96, 40) if blumen else (118 + 40 * q0, 150, 62)))
            b0, b1 = br * (1 - q0 ** 2), br * (1 - q1 ** 2)
            p = [(m[i][0] - b0, m[i][1]), (m[i][0] + b0, m[i][1]), (m[i + 1][0] + b1, m[i + 1][1]), (m[i + 1][0] - b1, m[i + 1][1])]
            z.polygon(p, fill=c + (255,))
            zn.polygon(p, fill=(int(128 + 60 * np.clip(bieg * 2, -1, 1)), 140, 235))
        if blumen and k % 4 == 0:
            koepfe.append((B * (0.14 + 0.72 * ((k // 4 * 5) % 9) / 8), B * rng.uniform(0.1, 0.42), x0, k))
    for x, y, x0, k in koepfe:
        z.line([(x0, B), (x, y)], fill=(70, 96, 40, 255), width=7)
        r = B * rng.uniform(0.042, 0.056)
        blatt = ((250, 246, 238), (250, 206, 60), (176, 132, 226))[k // 4 % 3]
        for j in range(9):
            w = j / 9 * 2 * np.pi + k
            z.ellipse([x + np.cos(w) * r - r * 0.55, y + np.sin(w) * r * 0.8 - r * 0.5, x + np.cos(w) * r + r * 0.55, y + np.sin(w) * r * 0.8 + r * 0.5], fill=blatt + (255,))
        z.ellipse([x - r * 0.6, y - r * 0.5, x + r * 0.6, y + r * 0.5], fill=(196, 120, 30, 255))
    return bild, neig


def ausschnitt(paar, bunt):
    """bunt = Anteil der eigenen Farbtoene; None = Farben genau wie gemalt (Modellfarbe hellgrau)."""
    bild, neig = (b.resize((G, G), Image.LANCZOS) for b in paar)
    a = np.asarray(bild.getchannel("A")).astype(np.float32) / 255
    # Farbe unter dem Rand weiterziehen, sonst bekommen Blaetter in der Ferne dunkle Saeume
    c = np.asarray(bild.convert("RGB")).astype(np.float32)
    vor = Image.fromarray(np.dstack([c * a[..., None], a * 255]).astype(np.uint8))  # mit der Deckung malgenommen
    offen = a < 0.5
    for r in (2, 6, 18, 60):
        b = np.asarray(vor.filter(ImageFilter.GaussianBlur(r))).astype(np.float32)
        wo = offen & (b[..., 3] > 6)
        c[wo] = b[wo][:, :3] / b[wo][:, 3:] * 255
        offen &= ~wo
    c = (c / 255) ** 2.2 if bunt is None else zeichnung(c / 255, 1.0, bunt, a)
    # ganz aussen immer frei: das Bildfeld wiederholt sich, sonst zeigt sich eine Kante
    a[:, :2] = a[:, -2:] = a[:2] = 0
    return np.dstack([c, a]), normal(np.asarray(neig).astype(np.float32) / 255, np.full((G, G), 0.8, np.float32))


def stoffe():
    rng = np.random.default_rng(7)
    voll = np.ones((G, G), np.float32)
    glatt = np.dstack([voll * 0.5, voll * 0.5, voll * 0.8])
    farbe, neigung = [], []
    for s in STOFFE:
        if s is None:
            farbe.append(np.dstack([voll * 0.5] * 3 + [voll]))
            neigung.append(glatt)
            continue
        c, n, r, _ = quelle(s[0])
        farbe.append(np.dstack([zeichnung(feld(c), s[1], s[2]), voll]))
        neigung.append(normal(feld(n), feld(r, "L")))
    farbe.append(np.dstack([hirnholz(), voll]))
    neigung.append(glatt)
    # Blaetter behalten ihre Farbunterschiede zu einem Teil, Blumen ganz (weisse Bluete auf gruenem Halm)
    for paar, bunt in ((ast_laub(rng), 0.5), (ast_nadel(rng), 0.5), (halme(rng, False), 0.6), (halme(rng, True), 1.0), (ballen(rng), 0.5), (beeren(rng), None)):
        f, n = ausschnitt(paar, bunt)
        farbe.append(f)
        neigung.append(n)
    stapel(farbe, "RGBA", "stoff_farbe")
    stapel(neigung, "RGB", "stoff_normal")


def wasser():
    n = 256
    rng = np.random.default_rng(3)
    k = np.fft.fftfreq(n) * n
    kx, ky = np.meshgrid(k, k)
    d = np.hypot(kx, ky)
    s = np.fft.fft2(rng.normal(size=(n, n))) * np.where(d > 0, np.exp(-((np.log(np.maximum(d, 0.5)) - np.log(7)) ** 2) / 0.7), 0)
    gx, gy = np.fft.ifft2(s * 1j * kx).real, np.fft.ifft2(s * 1j * ky).real
    f = 0.42 / np.hypot(gx, gy).std()
    nz = 1 / np.sqrt(1 + (gx * f) ** 2 + (gy * f) ** 2)
    h = np.fft.ifft2(s).real
    a = np.dstack([-gx * f * nz * 0.5 + 0.5, gy * f * nz * 0.5 + 0.5, np.clip(h / (5 * h.std()) + 0.5, 0, 1)])
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(f"{ZIEL}/wasser_normal.png")


os.makedirs(VORRAT, exist_ok=True)
boden()
stoffe()
wasser()
print("Kulisse gemalt:", *(f"{f} {os.path.getsize(f'{ZIEL}/{f}') // 1024} KB" for f in sorted(os.listdir(ZIEL)) if f.endswith(".png")))
