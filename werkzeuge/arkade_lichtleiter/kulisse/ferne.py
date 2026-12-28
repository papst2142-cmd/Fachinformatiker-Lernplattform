"""Fernsicht von „Lichtleiter“ (Weisung ARK-104): baut je Landschaft eine Unterwasser-Kulisse in Blender und rechnet daraus zwei Bildebenen.

  blender -b -P ferne.py -- <motiv> <zielordner> [breite in Punkten]

Je Motiv entstehen vier Graubilder: <motiv>_{nah,weit}_{licht,tiefe}.png. packen.py legt sie in ein einziges RGBA-Bild (nah: Licht R, Deckung G;
weit: Licht B, Deckung A). Farbe gibt erst das Spiel dazu (Wasserfarbe des Abschnitts), darum passt ein Bild zu mehreren Abschnitten.
Das Bild wiederholt sich nach BREITE Metern ohne Naht: alles, was ueber den Rand ragt, steht noch einmal auf der anderen Seite.
"""
import math
import os
import sys

import bpy
import numpy as np

BREITE, HOEHE, UNTEN = 160.0, 40.0, -4.0
args = sys.argv[sys.argv.index("--") + 1:]
MOTIV, ZIEL = args[0], args[1]
PUNKTE = int(args[2]) if len(args) > 2 else 4096
rnd = np.random.default_rng(sum(map(ord, MOTIV)) * 7)


# ---------- Rauschen ----------

def _wuerfel(i, j, k, saat):
    h = (i * 374761393 + j * 668265263 + k * 2147483647 + saat * 1274126177) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((h ^ (h >> 16)) & 0xFFFF) / 32767.5 - 1.0


def rauschen(p, saat=0):
    g = np.floor(p).astype(np.int64)
    f = p - g
    f = f * f * f * (f * (f * 6 - 15) + 10)
    e = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                w = (f[:, 0] if a else 1 - f[:, 0]) * (f[:, 1] if b else 1 - f[:, 1]) * (f[:, 2] if c else 1 - f[:, 2])
                e = e + w * _wuerfel(g[:, 0] + a, g[:, 1] + b, g[:, 2] + c, saat)
    return e


def wolke(p, stufen=5, saat=0, grat=False):
    s, a, n = 0, 1.0, 0
    for i in range(stufen):
        r = rauschen(p * 2.03 ** i + i * 17.3, saat + i)
        s = s + a * ((1 - 2 * np.abs(r)) if grat else r)
        n += a
        a *= 0.5
    return s / n


# ---------- Netze ----------

def netz(name, ecken, flaechen, glatt=True):
    """Legt das Netz an; ragt es ueber den Rand, kommt es auf der anderen Seite noch einmal."""
    ecken = np.asarray(ecken, dtype=np.float32)
    m = bpy.data.meshes.new(name)
    m.from_pydata(ecken.tolist(), [], [tuple(f) for f in flaechen])
    if glatt:
        m.polygons.foreach_set("use_smooth", np.ones(len(m.polygons), dtype=bool))
    m.materials.append(STOFF)
    orte = [0.0]
    if ecken[:, 0].min() < 0:
        orte.append(BREITE)
    if ecken[:, 0].max() > BREITE:
        orte.append(-BREITE)
    for x in orte:
        o = bpy.data.objects.new(name, m)
        o.location.x = x
        bpy.context.scene.collection.objects.link(o)


_kugeln = {}


def kugel(fein):
    if fein not in _kugeln:
        import bmesh
        b = bmesh.new()
        bmesh.ops.create_icosphere(b, subdivisions=fein, radius=1)
        b.verts.ensure_lookup_table()
        _kugeln[fein] = (np.array([v.co[:] for v in b.verts]), [[v.index for v in f.verts] for f in b.faces])
        b.free()
    return _kugeln[fein]


def fels(x, y, z, sx, sy, sz, rau=0.45, fein=6, dichte=1.1, schicht=0.0):
    """Zerkluefteter Fels; schicht > 0 = waagerechte Gesteinsbaenke."""
    v, f = kugel(fein)
    saat = int(rnd.integers(1 << 20))
    n = wolke(v * dichte + saat % 97, 6, saat, True) * rau + wolke(v * dichte * 0.7, 3, saat + 9) * rau
    p = v * (1 + n[:, None]) * [sx, sy, sz]
    if schicht:
        h = p[:, 2] / schicht + wolke(p * 0.15, 3, saat + 5) * 1.5
        p[:, :2] *= (1 + 0.10 * np.sign(np.sin(h * 2 * math.pi)) * np.abs(np.sin(h * 2 * math.pi)) ** 0.3)[:, None]
    netz("fels", p + [x, y, z], f)


def huegel(y0, y1, hoch, saat, stufen=6, grat=False, laengs=10.0, sockel=0.0):
    """Gelaende ueber die ganze Breite; am linken und rechten Rand gleich hoch (nahtlos)."""
    nx, ny = 640, max(24, int((y1 - y0) * 2.5))
    x, y = np.meshgrid(np.linspace(0, BREITE, nx + 1), np.linspace(y0, y1, ny + 1))
    x, y = x.ravel(), y.ravel()
    w = x / BREITE * 2 * math.pi
    r = BREITE / (2 * math.pi) / laengs
    p = np.stack([np.cos(w) * r, np.sin(w) * r, y / laengs], 1) + saat * 3.1
    h = sockel + hoch * (0.5 + 0.7 * wolke(p, stufen, saat, grat)) * np.clip((y - y0) / max(1e-3, (y1 - y0) * 0.6), 0, 1)
    v = np.stack([x, y, h], 1)
    f = [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(ny) for i in range(nx)]
    netz("huegel", v, f)
    return lambda px: float(np.interp(px % BREITE, np.linspace(0, BREITE, nx + 1), h.reshape(ny + 1, nx + 1).max(0)))


def dreh(profil, x, y, z, seiten=24, neig=(0, 0), rau=0.0, rippen=0):
    """Drehkoerper aus (Hoehe, Halbmesser)."""
    v = []
    saat = int(rnd.integers(1 << 20))
    for h, r in profil:
        for s in range(seiten):
            w = 2 * math.pi * s / seiten
            q = r * (1 - (0.07 * (s % 2) if rippen else 0))
            v.append((math.cos(w) * q + neig[0] * h, math.sin(w) * q + neig[1] * h, h))
    v = np.array(v)
    if rau:
        v[:, :2] *= (1 + rau * wolke(v * 0.8 + saat % 91, 4, saat))[:, None]
    f = [(i * seiten + s, i * seiten + (s + 1) % seiten, (i + 1) * seiten + (s + 1) % seiten, (i + 1) * seiten + s) for i in range(len(profil) - 1) for s in range(seiten)]
    f.append(tuple((len(profil) - 1) * seiten + s for s in range(seiten)))
    netz("dreh", v + [x, y, z], f, not rippen)


def quader(x, y, z, sx, sy, sz, rz=0.0, rx=0.0, ry=0.0):
    """Mitte unten bei (x, y, z)."""
    v = np.array([(a * sx / 2, b * sy / 2, c * sz) for c in (0, 1) for b in (-1, 1) for a in (-1, 1)], dtype=float)
    for w, (i, j) in ((rx, (1, 2)), (ry, (0, 2)), (rz, (0, 1))):
        c, s = math.cos(w), math.sin(w)
        v[:, i], v[:, j] = v[:, i] * c - v[:, j] * s, v[:, i] * s + v[:, j] * c
    netz("quader", v + [x, y, z], [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)], False)


def rohr(punkte, dick, seiten=8, spitz=False):
    p = np.asarray(punkte, dtype=float)
    v, f = [], []
    for i, q in enumerate(p):
        t = p[min(i + 1, len(p) - 1)] - p[max(i - 1, 0)]
        t /= np.linalg.norm(t) + 1e-9
        a = np.cross(t, [0, 1, 0] if abs(t[1]) < 0.9 else [1, 0, 0])
        a /= np.linalg.norm(a)
        b = np.cross(t, a)
        r = dick * (1 - 0.85 * i / (len(p) - 1)) if spitz else dick
        v += [q + (a * math.cos(2 * math.pi * s / seiten) + b * math.sin(2 * math.pi * s / seiten)) * r for s in range(seiten)]
    for i in range(len(p) - 1):
        f += [(i * seiten + s, i * seiten + (s + 1) % seiten, (i + 1) * seiten + (s + 1) % seiten, (i + 1) * seiten + s) for s in range(seiten)]
    netz("rohr", v, f)


def tang(x, y, z, hoch, breit=0.55):
    """Riesentang: Stiel mit langen Blaettern."""
    ph, k = rnd.random() * 6, int(hoch / 0.55)
    mitte = lambda t: np.array([x + math.sin(t * 2.4 + ph) * 0.9 * t + t * t * 1.2, y, z + t * hoch])
    rohr([mitte(i / 14) for i in range(15)], 0.07, 5)
    v, f = [], []
    for i in range(k):
        t = 0.06 + 0.94 * i / k
        m, seite = mitte(t), 1 if i % 2 else -1
        lang, w = (1.0 + rnd.random() * 0.9) * (1.15 - 0.6 * t), rnd.random() * 0.5 - 0.1
        r = np.array([seite * math.cos(w), (rnd.random() - 0.5) * 0.9, math.sin(w) + 0.35])
        n = len(v)
        for s in range(6):
            u = s / 5
            b = math.sin(math.pi * min(1, u * 1.08 + 0.06)) * breit * 0.32
            q = m + r * lang * u + np.array([0, 0, -0.5 * u * u * lang + 0.06 * math.sin(u * 9 + i)])
            v += [q + [0, 0, b], q - [0, 0, b]]
        f += [(n + 2 * s, n + 2 * s + 1, n + 2 * s + 3, n + 2 * s + 2) for s in range(5)]
    netz("tang", v, f)


def koralle(x, y, z, gross):
    """Verzweigte Hirschgeweih- oder Tischkoralle."""
    if rnd.random() < 0.3:
        for i in range(3):
            g = gross * (0.75 - 0.17 * i)
            dreh([(0, 0.25 * g), (0.5 * g, 0.16 * g), (0.8 * g, 0.45 * g), (1.02 * g, 1.1 * g), (1.1 * g, 1.05 * g), (1.0 * g, 0.4 * g)], x + i * 0.5 * gross, y - i * 0.4, z + i * 0.35 * gross, 28, (rnd.normal(0, 0.12), 0), 0.3)
        return

    def ast(p, r, l, d, tiefe):
        q = p + r * l
        rohr([p, (p + q) / 2 + rnd.normal(0, 0.05 * l, 3), q], d, 6)
        if tiefe:
            for _ in range(int(rnd.integers(2, 4))):
                n = r + rnd.normal(0, 0.5, 3) + [0, 0, 0.25]
                ast(q, n / np.linalg.norm(n), l * 0.72, d * 0.68, tiefe - 1)
    for _ in range(3):
        r = np.array([rnd.normal(0, 0.45), rnd.normal(0, 0.3), 1.0])
        ast(np.array([x, y, z], dtype=float), r / np.linalg.norm(r), 0.55 * gross, 0.09 * gross, 3)


def bogen(x, y, z, weit, hoch, dick):
    """Felsbogen."""
    n, s = 48, 20
    v = []
    saat = int(rnd.integers(1 << 20))
    for i in range(n + 1):
        w = math.pi * i / n
        m = np.array([-math.cos(w) * weit, 0, math.sin(w) ** 0.8 * hoch])
        r = dick * (1.5 - 0.7 * math.sin(w))
        for k in range(s):
            a = 2 * math.pi * k / s
            v.append(m + np.array([-math.cos(w) * math.cos(a), math.sin(a) * 1.3, math.sin(w) * math.cos(a)]) * r)
    v = np.array(v)
    v += (wolke(v * 0.35 + saat % 89, 6, saat, True) * dick * 0.7)[:, None] * np.sign(v - [0, 0, hoch / 2]) * [0.7, 1, 0.7]
    netz("bogen", v + [x, y, z], [(i * s + k, i * s + (k + 1) % s, (i + 1) * s + (k + 1) % s, (i + 1) * s + k) for i in range(n) for k in range(s)])


# ---------- Bauwerke ----------

def saeule(x, y, z, hoch, dick, ganz=True):
    quader(x, y, z, dick * 2.9, dick * 2.9, dick * 0.6)
    dreh([(0, dick * 1.25), (dick * 0.5, dick * 1.25), (dick * 0.6, dick), (hoch * 0.4, dick * 0.98), (hoch, dick * 0.84)], x, y, z + dick * 0.6, 32, rippen=1)
    if ganz:
        dreh([(0, dick * 0.9), (dick * 0.7, dick * 1.5)], x, y, z + hoch + dick * 0.6, 24)
        quader(x, y, z + hoch + dick * 1.3, dick * 3.2, dick * 3.2, dick * 0.5)


def tempel(x, y, z, n, hoch, dick, kaputt=0.25):
    ab, tief = dick * 4.6, dick * 14
    b = ab * (n - 1)
    for i in range(3):
        quader(x, y, z + i * dick * 0.7, b + dick * (10 - 2.4 * i), tief + dick * (8 - 2.4 * i), dick * 0.7)
    oben = z + 3 * 0.7 * dick
    fehlt = set(int(i) for i in np.nonzero(rnd.random(n) < kaputt)[0] if 0 < i < n - 1)
    for r in (-tief / 2, tief / 2):
        for i in range(n):
            weg = i in fehlt and r < 0
            saeule(x - b / 2 + i * ab, y + r, oben, hoch * (0.3 + 0.4 * rnd.random()) if weg else hoch, dick, not weg)
        balken = oben + hoch + dick * 1.8
        halb = b / 2 if r < 0 and fehlt else 0
        quader(x - halb / 2, y + r, balken, b - halb + dick * 3.4, dick * 2.6, dick * 1.3)
        quader(x - halb / 2, y + r, balken + dick * 1.3, b - halb + dick * 4.2, dick * 3.2, dick * 0.5)
    g = oben + hoch + dick * 3.6
    if not fehlt:
        l, h, t = b / 2 + dick * 2.4, b * 0.16 + dick, tief / 2 + dick
        v = [(x - l, y - t, g), (x + l, y - t, g), (x, y - t, g + h), (x - l, y + t, g), (x + l, y + t, g), (x, y + t, g + h)]
        netz("giebel", v, [(0, 1, 2), (3, 5, 4), (0, 2, 5, 3), (1, 4, 5, 2), (0, 3, 4, 1)], False)


def aquaedukt(x, y, z, n, weit, hoch):
    for i in range(n + 1):
        quader(x + i * weit, y, z - 2, weit * 0.22, weit * 0.3, hoch + 2)
    for reihe, (h0, r, st) in enumerate(((hoch, weit * 0.39, 1), (hoch * 1.0 + weit * 0.62, weit * 0.165, 2))):
        for i in range(n * st):
            w = weit / st
            m = x + (i + 0.5) * w
            pr = [(math.cos(math.pi * k / 16) * r, math.sin(math.pi * k / 16) * r) for k in range(17)]
            v, f = [], []
            for t in (-weit * 0.15, weit * 0.15):
                for a, h in pr:
                    v += [(m + a, y + t, h0 + z + h), (m + (w / 2) * np.clip(a / r * 1.3, -1, 1), y + t, h0 + z + r + weit * 0.10)]
            for k in range(16):
                a = 2 * k
                f += [(a, a + 1, a + 3, a + 2), (34 + a, 34 + a + 2, 34 + a + 3, 34 + a + 1), (a, a + 2, 34 + a + 2, 34 + a)]
            f += [(0, 34, 35, 1), (32, 33, 67, 66)]
            netz("aq", v, f, False)
            if reihe:
                quader(m - w / 2, y, h0 + z - 0.02 * weit, w * 0.3, weit * 0.28, r + weit * 0.12)
        quader(x + n * weit / 2, y, h0 + z + r + weit * 0.09, n * weit + weit * 0.2, weit * 0.36, weit * 0.06)


def haus(x, y, z, b, h, stock=1):
    for i in range(stock):
        quader(x, y, z, b * (1 - 0.18 * i), b * 0.9, h, rnd.normal(0, 0.05))
        for k in range(3):
            quader(x - b * 0.3 + k * b * 0.3, y - b * 0.46, z + h * 0.35, b * 0.13, 0.3, h * 0.36)
        quader(x, y, z + h, b * (1.06 - 0.18 * i), b * 0.98, 0.18)
        z += h + 0.18


def kuppel(x, y, z, r):
    dreh([(0, r * 1.1), (r * 0.9, r * 1.1), (r * 0.92, r * 1.2), (r * 1.02, r * 1.2), (r * 1.04, r)] + [(r * 1.04 + math.sin(a) * r * 0.85, max(0.05, math.cos(a)) * r) for a in np.linspace(0.05, 1.45, 12)], x, y, z, 40)
    for i in range(12):
        w = 2 * math.pi * i / 12
        dreh([(0, r * 0.07), (r * 0.9, r * 0.06)], x + math.cos(w) * r * 1.3, y + math.sin(w) * r * 1.3, z, 10)


def schiff(x, y, z, lang, neig=0.0, kipp=0.0, spiegel=1, schwimmt=False):
    """Gesunkener Frachter: Rumpf aus Spanten, Aufbau, Masten. schwimmt = nur der Rumpf von unten, oben aus dem Bild hinaus."""
    n, m = 40, 9
    v = []
    for i in range(n + 1):
        t = i / n
        breit = lang * 0.075 * (1 - max(0, (t - 0.72) / 0.28) ** 2.2) * (1 - 0.35 * max(0, (0.14 - t) / 0.14) ** 2)
        deck = lang * (0.11 + 0.05 * max(0, (t - 0.75) / 0.25) ** 2 + 0.015 * max(0, (0.15 - t) / 0.15))
        for k in range(m):
            u = k / (m - 1)
            w = math.sin(min(1, u * 1.9) * math.pi / 2)
            v.append((lang * (t - 0.5) + (0.05 * lang * u * max(0, (t - 0.8) / 0.2)), max(0.02, breit * w), deck * u))
    a = np.array(v)
    alle = np.concatenate([a, a * [1, -1, 1]])
    q = len(a)
    f = [(i * m + k, (i + 1) * m + k, (i + 1) * m + k + 1, i * m + k + 1) for i in range(n) for k in range(m - 1)]
    f += [tuple(q + c for c in reversed(g)) for g in f]
    f += [(i * m + m - 1, (i + 1) * m + m - 1, q + (i + 1) * m + m - 1, q + i * m + m - 1) for i in range(n)]
    f += [(k, k + 1, q + k + 1, q + k) for k in range(m - 1)]
    teile = [(alle, f)]

    def kasten(cx, cz, sx, sy, sz):
        w = np.array([(cx + i * sx / 2, j * sy / 2, cz + k * sz) for k in (0, 1) for j in (-1, 1) for i in (-1, 1)])
        teile.append((w, [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)]))
    d = lang * 0.11
    for i, (b, h) in enumerate(((0.17, 0.05), (0.13, 0.045), (0.09, 0.04))):
        kasten(-0.33 * lang, d + sum((0.05, 0.045, 0.04)[:i]) * lang, b * lang, 0.12 * lang, h * lang)
    kasten(-0.37 * lang, d + 0.13 * lang, 0.035 * lang, 0.035 * lang, 0.07 * lang)
    for mx in (-0.12, 0.12, 0.3):
        kasten(mx * lang, d, 0.012 * lang, 0.012 * lang, 0.2 * lang)
        # Ladebaeume schraeg am Mast, dazu die Saling oben: ein Frachter, kein Kreuz
        for seite in (-1, 1):
            u, o = np.array([mx * lang + seite * 0.008 * lang, d + 0.02 * lang]), np.array([mx * lang + seite * 0.075 * lang, d + 0.115 * lang])
            dick = np.array([-(o - u)[1], (o - u)[0]]) / np.linalg.norm(o - u) * 0.0035 * lang
            for p0, p1, br in ((u, o, dick), (o, np.array([mx * lang, d + 0.185 * lang]), dick * 0.3)):
                w = np.array([(q[0] + t * br[0], j * 0.003 * lang, q[1] + t * br[1]) for q in (p0, p1) for t in (-1, 1) for j in (-1, 1)])
                teile.append((w, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]))
        kasten(mx * lang, d + 0.198 * lang, 0.022 * lang, 0.02 * lang, 0.005 * lang)
    for lx in (-0.03, 0.2):
        kasten(lx * lang, d, 0.12 * lang, 0.09 * lang, 0.015 * lang)
    if schwimmt:
        teile = [(alle * [1, 1, 3], f)]
    for w, g in teile:
        w = w * [spiegel, 1, 1]
        for wi, (i, j) in ((kipp, (1, 2)), (neig, (0, 2))):
            c, s = math.cos(wi), math.sin(wi)
            w[:, i], w[:, j] = w[:, i] * c - w[:, j] * s, w[:, i] * s + w[:, j] * c
        netz("schiff", w + [x, y, z], g, False)


def gitterbein(x, y, z, hoch, breit):
    """Stahlgeruest einer Plattform: vier Beine mit Streben."""
    for a in (-1, 1):
        for b in (-1, 1):
            rohr([(x + a * breit * 0.62, y + b * breit * 0.6, z), (x + a * breit * 0.5, y + b * breit * 0.5, z + hoch)], breit * 0.05, 10)
    st = max(2, int(hoch / breit))
    for i in range(st):
        h0, h1 = z + hoch * i / st, z + hoch * (i + 1) / st
        for b in (-0.55, 0.55):
            rohr([(x - breit * 0.57, y + b * breit, h0), (x + breit * 0.55, y + b * breit, h1)], breit * 0.022, 6)
            rohr([(x + breit * 0.57, y + b * breit, h0), (x - breit * 0.55, y + b * breit, h1)], breit * 0.022, 6)
            rohr([(x - breit * 0.56, y + b * breit, h1), (x + breit * 0.56, y + b * breit, h1)], breit * 0.03, 6)


def streuen(zahl, abstand=0.0):
    """Orte ueber die Breite, ungleichmaessig, aber nie gehaeuft."""
    return [(i + 0.15 + rnd.random() * 0.7) * BREITE / zahl for i in range(zahl)]


# ---------- Motive: je Ebene („nah“, „weit“) ----------

def m_riff(nah):
    if nah:
        h = huegel(0, 16, 5.5, 3, laengs=9)
        for x in streuen(9):
            g = 2 + rnd.random() * 3
            fels(x, 6 + rnd.random() * 8, h(x) - 1, g * 1.5, g, g * 1.2)
        bogen(38, 9, 2, 7, 9, 2.0)
        bogen(121, 12, 1, 9, 12, 2.4)
        for x in streuen(46):
            koralle(x, 4 + rnd.random() * 5, h(x) - 0.9, 1.2 + rnd.random() * 1.6)
    else:
        huegel(0, 20, 9, 5, laengs=14)
        for x in streuen(7):
            g = 4 + rnd.random() * 4
            fels(x, 10 + rnd.random() * 10, 3, g * 1.4, g, g * (1.1 + rnd.random()), 0.5)
        bogen(84, 14, 3, 12, 15, 3.4)


def m_tang(nah):
    h = huegel(0, 16, 4 if nah else 6, 7 if nah else 8, laengs=10)
    for x in streuen(7):
        g = 1.6 + rnd.random() * 2.4
        fels(x, 6 + rnd.random() * 8, h(x) - 1, g * 1.5, g, g)
    for x in streuen(58 if nah else 80):
        x += rnd.normal(0, 1.4)
        tang(x, 2 + rnd.random() * 12, h(x) - 1.5, (13 if nah else 18) + rnd.random() * 15, 1.0 if nah else 0.9)


def m_wrack(nah):
    h = huegel(0, 16, 4.5 if nah else 7, 11 if nah else 12, laengs=11)
    if nah:
        schiff(44, 9, 1.4, 46, 0.07, 0.22)
        schiff(118, 12, 2.5, 30, -0.28, -0.12, -1)
        for x in (8, 78, 92, 146):
            g = 2 + rnd.random() * 2
            fels(x, 8, h(x) - 1, g * 1.6, g, g)
        for x in streuen(26):
            tang(x, 3 + rnd.random() * 5, h(x) - 1.2, 3 + rnd.random() * 5, 0.8)
    else:
        schiff(20, 12, 5, 42, -0.1, 0.1, -1)
        schiff(94, 14, 4, 60, 0.42, 0.1)
        for x in streuen(6):
            g = 3 + rnd.random() * 4
            fels(x, 14, 3, g * 1.6, g, g)


def m_graben(nah):
    huegel(0, 18, 6 if nah else 10, 13 if nah else 14, laengs=8, grat=True)
    for x in (streuen(9) if nah else streuen(11)):
        g = 3.5 + rnd.random() * 4
        fels(x, 8 + rnd.random() * 9, 2, g, g, (9 if nah else 14) + rnd.random() * (12 if nah else 18), 0.42, 6, 1.5, 3.2)
    if nah:
        for x in streuen(14):
            g = 1.2 + rnd.random() * 2
            fels(x, 4 + rnd.random() * 4, 1.5, g * 1.4, g, g)


def m_eis(nah):
    h = huegel(0, 16, 5 if nah else 8, 17 if nah else 18, laengs=10, grat=True)
    for x in streuen(8 if nah else 6):
        g = 1.8 + rnd.random() * 2.6
        fels(x, 6 + rnd.random() * 8, h(x) - 1, g * 1.3, g, g * 1.3, 0.35, 4, 0.8)
    for x in streuen(5 if nah else 8):
        b, t = (6 + rnd.random() * 6), (16 + rnd.random() * 13)
        # Eisberge haengen von oben herein: oben breit, unten zerkluftete Spitze
        v, f = kugel(5)
        saat = int(rnd.integers(1 << 20))
        p = v * (1 + 0.35 * wolke(v * 1.1 + saat % 71, 5, saat, True))[:, None]
        p[:, :2] *= (0.55 + 0.45 * np.clip(p[:, 2] + 1, 0, 1))[:, None]
        netz("eisberg", np.round(p * [b, b * 0.8, t] / 0.9) * 0.9 * 0.25 + p * [b, b * 0.8, t] * 0.75 + [x, 8 + rnd.random() * 8, 37], f, False)


def m_feuer(nah):
    h = huegel(0, 16, 5 if nah else 8, 19 if nah else 21, laengs=7, grat=True)
    for x in (streuen(8) if nah else streuen(3)):
        if nah:
            hoch = 6 + rnd.random() * 9
            pr = [(hoch * t, (1.6 - 1.15 * t ** 0.6) * hoch * 0.16 * (1 + 0.16 * math.sin(t * 23))) for t in np.linspace(0, 1, 26)]
            pr.insert(0, (-6, pr[0][1]))  # der Fuss steckt im Hang, auch wo er abfaellt
            dreh(pr, x, 6 + rnd.random() * 6, h(x) - 2, 30, (rnd.normal(0, 0.08), 0), 0.55)
            dreh([(a * 0.7, b * 0.7) for a, b in pr], x + hoch * 0.24, 7 + rnd.random() * 4, h(x) - 2, 30, (0.1, 0), 0.55)
        else:
            b, hoch = 17 + rnd.random() * 10, 15 + rnd.random() * 9
            pr = [(hoch * t, b * (1 - t) ** 1.5 + b * 0.13) for t in np.linspace(0, 1, 30)] + [(hoch * 0.93, b * 0.09)]
            dreh(pr, x, 14, 0, 96, (0, 0), 0.5)
    for x in streuen(12 if nah else 6):
        # Basaltsaeulen
        g = 0.5 + rnd.random() * 0.3
        for i in range(9):
            dreh([(-7, g), (0, g), (3 + rnd.random() * (5 if nah else 9), g)], x + (i % 5) * g * 1.75, 5 + (i // 5) * g * 1.6, h(x) - 2, 6)


def m_tiefe(nah):
    h = huegel(0, 18, 7 if nah else 12, 23 if nah else 24, laengs=9)
    for x in streuen(6 if nah else 8):
        g = 3 + rnd.random() * 3
        fels(x, 9 + rnd.random() * 8, h(x) - 2, g * 1.3, g, g * (1.6 + rnd.random() * (1.6 if nah else 3)), 0.55, 6, 1.0)
    if nah:
        for x in streuen(20):
            # Glasschwaemme: schlanke Kelche in Gruppen
            for i in range(3):
                g = 0.5 + rnd.random() * 0.5
                hoch = 2 + rnd.random() * 4
                dreh([(-5, g * 0.3), (0, g * 0.3), (hoch * 0.5, g * 0.55), (hoch, g), (hoch * 0.97, g * 0.8)], x + i * 1.3, 4 + rnd.random() * 4, h(x) - 1.5, 18, (rnd.normal(0, 0.12), 0), 0.2)
        bogen(66, 10, 1, 8, 11, 2.2)


def m_hafen(nah):
    huegel(0, 16, 2.6 if nah else 4, 27 if nah else 28, laengs=14)
    if nah:
        for x0, n in ((6, 7), (92, 8)):
            # Anleger: Pfahlreihen bis zur Oberflaeche mit Querholz
            for i in range(n):
                for y in (6, 11):
                    rohr([(x0 + i * 5.2 + rnd.normal(0, 0.15), y, -1), (x0 + i * 5.2, y, 38)], 0.48, 12)
                if i:
                    rohr([(x0 + (i - 1) * 5.2, 5.6, 9 + 8 * (i % 2)), (x0 + i * 5.2, 5.6, 17 - 8 * (i % 2))], 0.2, 8)
                    rohr([(x0 + (i - 1) * 5.2, 5.6, 19), (x0 + i * 5.2, 5.6, 19)], 0.24, 8)
        for x, k in ((56, 5), (74, 3), (142, 4)):
            for i in range(k):
                quader(x + (i % 3) * 6.6 - (3.3 if i > 2 else 0), 9 + rnd.random() * 3, 1.0 + (2.7 if i > 2 else 0), 6.2, 2.5, 2.6, rnd.normal(0, 0.12), 0, rnd.normal(0, 0.05))
    else:
        # Spundwand und Schiffsruempfe von unten
        n = 220
        for i in range(n):
            quader(i * BREITE / n, 17 + 0.5 * (i % 2), -1, BREITE / n * 0.98, 0.5, 21)
        quader(BREITE / 2, 16.9, 20, BREITE + 1, 1.6, 1.4)
        for x, l, s in ((42, 52, 1), (118, 40, -1)):
            schiff(x, 9, 25, l, 0, 0, s, True)
        for x in (14, 74, 90, 150):
            rohr([(x, 7, 0), (x + 1.5, 7, 12), (x + 4.5, 7, 38)], 0.22, 8)


def m_technik(nah):
    h = huegel(0, 16, 3.5 if nah else 6, 31 if nah else 32, laengs=11)
    if nah:
        gitterbein(34, 9, 0, 40, 12)
        gitterbein(114, 11, 0, 40, 9)
        rohr([(x, 6, h(0) * 0 + 2.6 + 0.4 * math.sin(x / BREITE * 4 * math.pi)) for x in np.linspace(0, BREITE, 60)], 0.8, 16)
        for x in np.arange(5, BREITE, 10):
            quader(x, 6, 0, 0.6, 2.6, 2.6)
        for x in (66, 82, 146):
            quader(x, 9, 1.5, 6, 4, 4)
            dreh([(0, 1.4), (3, 1.4), (3.6, 0.9), (4.4, 0.9)], x - 1, 8.6, 5.4, 24)
            rohr([(x + 2, 8.6, 5), (x + 2, 8.6, 7.4), (x + 6, 8.6, 7.4), (x + 6, 8.6, 1)], 0.35, 10)
    else:
        for x, b in ((12, 10), (72, 14), (134, 11)):
            gitterbein(x, 12, 0, 42, b)
    for x in streuen(8):
        g = 1.6 + rnd.random() * 2
        fels(x, 11, h(x) - 1.4, g * 1.5, g, g)


def m_stadt(nah):
    if nah:
        h = huegel(0, 16, 3, 35, laengs=14)
        tempel(30, 11, 1.4, 7, 8.5, 0.62)
        tempel(128, 12, 2, 6, 7.5, 0.55, 0.0)
        kuppel(84, 12, 1.6, 5)
        for x in (58, 64, 70, 100, 106, 152):
            saeule(x, 8, 0.8, 5 + rnd.random() * 4, 0.55, rnd.random() < 0.5)
        for x in (52, 74, 97, 112, 146, 7):
            haus(x, 10 + rnd.random() * 3, 1, 5 + rnd.random() * 2, 3 + rnd.random(), int(rnd.integers(1, 3)))
        for x in streuen(16):
            quader(x, 5, h(x) - 0.8, 1 + rnd.random() * 2, 1.2, 0.8 + rnd.random() * 0.6, rnd.random() * 3, 0.2, rnd.normal(0, 0.2))
    else:
        h = huegel(0, 22, 13, 37, laengs=20)
        aquaedukt(0, 7, 2, 16, 10, 7)
        for x in streuen(30):
            y = 12 + rnd.random() * 9
            haus(x, y, h(x) * (y / 22) - 0.5, 4 + rnd.random() * 3, 2.6 + rnd.random() * 1.6, int(rnd.integers(1, 4)))
        tempel(62, 20, 12, 8, 7, 0.55, 0)
        kuppel(120, 20, 11, 6)


# ---------- Rechnen ----------

def stoff():
    m = bpy.data.materials.new("licht")
    n, l = m.node_tree.nodes, m.node_tree.links
    b = n["Principled BSDF"]
    b.inputs["Roughness"].default_value = 1
    b.inputs["Specular IOR Level"].default_value = 0
    ort = n.new("ShaderNodeNewGeometry")
    grob, fein, ramp, bump = n.new("ShaderNodeTexNoise"), n.new("ShaderNodeTexNoise"), n.new("ShaderNodeMapRange"), n.new("ShaderNodeBump")
    grob.inputs["Scale"].default_value, grob.inputs["Detail"].default_value = 0.45, 6
    fein.inputs["Scale"].default_value, fein.inputs["Detail"].default_value = 1.6, 8
    ramp.inputs["From Min"].default_value, ramp.inputs["From Max"].default_value = 0.35, 0.65
    ramp.inputs["To Min"].default_value, ramp.inputs["To Max"].default_value = 0.48, 0.80
    bump.inputs["Strength"].default_value, bump.inputs["Distance"].default_value = 0.6, 0.35
    for t in (grob, fein):
        l.new(ort.outputs["Position"], t.inputs["Vector"])
    l.new(grob.outputs[0], ramp.inputs["Value"])
    l.new(ramp.outputs[0], b.inputs["Base Color"])
    l.new(fein.outputs[0], bump.inputs["Height"])
    l.new(bump.outputs[0], b.inputs["Normal"])
    return m


def tiefe():
    """Entfernung (y 0 bis 24 m) als Helligkeit."""
    m = bpy.data.materials.new("tiefe")
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    ort, tr, ramp, em, aus = (n.new("ShaderNode" + a) for a in ("NewGeometry", "SeparateXYZ", "MapRange", "Emission", "OutputMaterial"))
    ramp.inputs["From Max"].default_value = 24
    l.new(ort.outputs["Position"], tr.inputs[0])
    l.new(tr.outputs[1], ramp.inputs["Value"])
    l.new(ramp.outputs[0], em.inputs[0])
    l.new(em.outputs[0], aus.inputs[0])
    return m


for ebene in ("nah", "weit"):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    STOFF, TIEFE = stoff(), tiefe()
    globals()["m_" + MOTIV](ebene == "nah")
    kam = bpy.data.cameras.new("k")
    kam.type, kam.ortho_scale, kam.clip_end = "ORTHO", BREITE, 200
    k = bpy.data.objects.new("k", kam)
    k.location, k.rotation_euler = (BREITE / 2, -60, UNTEN + HOEHE / 2), (math.pi / 2, 0, 0)
    s.collection.objects.link(k)
    s.camera = k
    sonne = bpy.data.lights.new("s", "SUN")
    sonne.energy, sonne.angle = 2.6, 0.15
    so = bpy.data.objects.new("s", sonne)
    so.rotation_euler = (math.radians(38), 0, math.radians(-28))
    s.collection.objects.link(so)
    s.world = bpy.data.worlds.new("w")
    s.world.color = (0.32, 0.32, 0.32)
    s.render.engine = "CYCLES"
    s.cycles.samples, s.cycles.use_denoising, s.cycles.max_bounces = 24, True, 2
    s.render.film_transparent = True
    s.render.resolution_x, s.render.resolution_y = PUNKTE, int(PUNKTE * HOEHE / BREITE)
    s.view_settings.view_transform = "Raw"
    s.render.image_settings.file_format, s.render.image_settings.color_mode, s.render.image_settings.color_depth = "PNG", "RGBA", "8"
    for art, st in (("licht", None), ("tiefe", TIEFE)):
        if st:
            s.view_layers[0].material_override, s.cycles.samples, s.cycles.use_denoising = st, 4, False
        s.render.filepath = os.path.join(ZIEL, f"{MOTIV}_{ebene}_{art}.png")
        bpy.ops.render.render(write_still=True)
