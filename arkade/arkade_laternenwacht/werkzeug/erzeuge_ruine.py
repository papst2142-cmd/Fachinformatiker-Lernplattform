# Arkade-Prototyp Laternenwacht: eigene Bauteile der Klosterruine (keine fremde Grafik), Farben je Ecke, eine Datei ruine.glb.
#   python3 -I erzeuge_ruine.py <ziel.glb>       Einheit Meter, y nach oben, Feld = 1 m x 1 m um den Nullpunkt
import json, math, struct, sys
import numpy as np

R = np.random.default_rng(20261224)
STEIN = np.array([0.43, 0.44, 0.56]); DUNKEL = np.array([0.30, 0.30, 0.42]); WARM = np.array([0.52, 0.46, 0.50])
EISEN = np.array([0.16, 0.15, 0.18]); MOOS = np.array([0.30, 0.40, 0.30]); KNOCHEN = np.array([0.72, 0.66, 0.56])


class Netz:
    def __init__(self):
        self.p, self.f = [], []           # Dreiecke (3x3) und Farbe je Ecke (3x3)

    def dreieck(self, a, b, c, fa, fb=None, fc=None):
        self.p.append([a, b, c]); self.f.append([fa, fa if fb is None else fb, fa if fc is None else fc])

    def vier(self, a, b, c, d, fa, fo=None):
        """a b unten, c d oben (gegen den Uhrzeiger von aussen); fo = Farbe der oberen Ecken"""
        fo = fa if fo is None else fo
        self.dreieck(a, b, c, fa, fa, fo); self.dreieck(a, c, d, fa, fo, fo)

    def dazu(self, n, m=np.eye(3), v=(0, 0, 0)):
        for t, f in zip(n.p, n.f):
            self.p.append([np.asarray(m) @ np.asarray(x) + np.asarray(v) for x in t]); self.f.append(f)
        return self


def dreh_y(w):
    c, s = math.cos(w), math.sin(w)
    return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])


def dreh_x(w):
    c, s = math.cos(w), math.sin(w)
    return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])


def dreh_z(w):
    c, s = math.cos(w), math.sin(w)
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


def ton(f, spanne=0.10):
    return np.clip(f * (1 + R.uniform(-spanne, spanne)), 0, 1)


def block(n, mitte, mass, farbe, fase=0.03, wackel=0.012, unten=False):
    """Behauener Stein: Quader mit gebrochener Oberkante und leicht verschobenen Ecken"""
    x, y, z = mitte; bx, by, bz = np.array(mass) / 2; f = min(fase, bx * 0.6, by * 0.9, bz * 0.6)
    ecken = [(-1, 1), (1, 1), (1, -1), (-1, -1)]
    w = lambda: R.uniform(-wackel, wackel, 3)
    u = [np.array([x + sx * bx, y - by, z + sz * bz]) + w() * [1, 0, 1] for sx, sz in ecken]
    m = [np.array([x + sx * bx, y + by - f, z + sz * bz]) + w() for sx, sz in ecken]
    o = [np.array([x + sx * (bx - f), y + by, z + sz * (bz - f)]) + w() * [1, 0.5, 1] for sx, sz in ecken]
    farbe = ton(farbe); dunkel = farbe * 0.72; hell = np.clip(farbe * 1.22, 0, 1)
    for i in range(4):
        k = (i + 1) % 4
        n.vier(u[i], u[k], m[k], m[i], dunkel, farbe); n.vier(m[i], m[k], o[k], o[i], hell)
    n.vier(o[0], o[1], o[2], o[3], np.clip(farbe * 1.08, 0, 1))
    if unten: n.vier(u[3], u[2], u[1], u[0], dunkel)


def ring(n, y0, y1, r0, r1, farbe, seiten=8, dreh=math.pi / 8, deckel=False, boden=False, m=(0, 0)):
    p = lambda i, r, y: np.array([m[0] + r * math.cos(dreh + i * 2 * math.pi / seiten), y, m[1] - r * math.sin(dreh + i * 2 * math.pi / seiten)])
    for i in range(seiten):
        f = ton(farbe, 0.05)
        n.vier(p(i, r0, y0), p(i + 1, r0, y0), p(i + 1, r1, y1), p(i, r1, y1), f * 0.85, f)
        if deckel: n.dreieck(p(i, r1, y1), p(i + 1, r1, y1), np.array([m[0], y1, m[1]]), np.clip(f * 1.15, 0, 1))
        if boden: n.dreieck(p(i + 1, r0, y0), p(i, r0, y0), np.array([m[0], y0, m[1]]), f * 0.6)


def horn(n, bahn, dicke, farbe, spitze):
    """Gebogenes Horn: Sechseck-Ringe entlang der Bahn, laeuft spitz zu"""
    bahn = [np.array(b, float) for b in bahn]; ringe = []
    for i, b in enumerate(bahn[:-1]):
        t = bahn[min(i + 1, len(bahn) - 1)] - bahn[max(i - 1, 0)]; t /= np.linalg.norm(t)
        a = np.cross(t, [0, 0, 1.0]); a /= np.linalg.norm(a); c = np.cross(t, a); r = dicke * (1 - i / (len(bahn) - 1)) ** 0.8
        ringe.append([b + r * (math.cos(k * math.pi / 3) * a + math.sin(k * math.pi / 3) * c) for k in range(6)])
    for i in range(len(ringe) - 1):
        f0 = farbe + (spitze - farbe) * (i / (len(ringe))); f1 = farbe + (spitze - farbe) * ((i + 1) / len(ringe))
        for k in range(6): n.vier(ringe[i][k], ringe[i][(k + 1) % 6], ringe[i + 1][(k + 1) % 6], ringe[i + 1][k], f0, f1)
    for k in range(6): n.dreieck(ringe[-1][k], ringe[-1][(k + 1) % 6], bahn[-1], f1, f1, spitze)


def mauer(hoehe, zacken=0.0, farbe=STEIN, fenster=False, tiefe=1.0):
    """Mauerstueck 1 m breit aus versetzten Steinlagen; zacken = Ausbruch oben"""
    n = Netz(); y = 0; lage = 0; h = 0.36
    while y < hoehe - 0.05:
        teile = [(-0.5, 0.0), (0.0, 0.5)] if lage % 2 == 0 else [(-0.5, -0.25), (-0.25, 0.25), (0.25, 0.5)]
        for a, b in teile:
            mitte = (a + b) / 2
            if y > hoehe - zacken and R.random() < (y - hoehe + zacken) / max(zacken, 0.01) * 1.1: continue
            if fenster and 0.9 < y + h / 2 < 2.6 and abs(mitte) < 0.2: continue
            if fenster and 0.9 < y + h / 2 < 2.6 and len(teile) == 2:
                a, b = (a, -0.2) if mitte < 0 else (0.2, b); mitte = (a + b) / 2
            f = farbe if R.random() < 0.75 else (WARM if R.random() < 0.6 else (MOOS + STEIN) / 2)
            block(n, (mitte, y + h / 2, 0), (b - a - 0.015, h - 0.012, tiefe - R.uniform(0, 0.06)), f * (0.86 + 0.14 * min(y, 1.5) / 1.5))
        y += h; lage += 1
    return n


def saeule(hoehe, kaputt):
    n = Netz()
    block(n, (0, 0.13, 0), (0.92, 0.26, 0.92), STEIN, 0.05)
    ring(n, 0.26, 0.40, 0.42, 0.33, STEIN, deckel=True)
    y = 0.40
    while y < hoehe - 0.3:
        ring(n, y, y + 0.58, 0.30, 0.295, STEIN, deckel=True); ring(n, y + 0.56, y + 0.62, 0.315, 0.315, DUNKEL, deckel=True); y += 0.6
    if kaputt:
        for i in range(5):
            w = i * 1.25; block(n, (0.13 * math.cos(w), y + 0.05 + 0.06 * (i % 3), 0.13 * math.sin(w)), (0.2, 0.2 + 0.08 * (i % 2), 0.2), WARM, 0.05, 0.03)
    else:
        ring(n, y, y + 0.22, 0.31, 0.46, STEIN); block(n, (0, y + 0.32, 0), (0.96, 0.2, 0.96), STEIN, 0.04)
    return n


def grab(art):
    n = Netz()
    block(n, (0, 0.05, 0.1), (0.62, 0.12, 0.74), DUNKEL, 0.05, 0.03)
    if art == 0:   # Stein mit rundem Kopf
        t = 0.09; r = 0.24; f = ton(STEIN); pts = [(-r, 0.05), (r, 0.05)] + [(r * math.cos(w), 0.62 + r * math.sin(w)) for w in np.linspace(0, math.pi, 8)]
        vorn = [np.array([a, b, t - 0.24]) for a, b in pts]; hinten = [np.array([a, b, -t - 0.24]) for a, b in pts]; k = len(pts)
        for i in range(1, k - 1): n.dreieck(vorn[0], vorn[i], vorn[i + 1], f * 0.95); n.dreieck(hinten[0], hinten[i + 1], hinten[i], f * 0.7)
        for i in range(k): n.vier(vorn[i], hinten[i], hinten[(i + 1) % k], vorn[(i + 1) % k], np.clip(f * 1.2, 0, 1))
        for y, b in ((0.68, 0.24), (0.56, 0.30), (0.46, 0.22)): block(n, (0, y, t - 0.245), (b, 0.028, 0.02), DUNKEL * 0.6, 0.002, 0)
    else:          # Steinkreuz
        block(n, (0, 0.5, -0.24), (0.16, 0.95, 0.14), STEIN); block(n, (0, 0.68, -0.24), (0.5, 0.16, 0.14), STEIN, unten=True)
    m = Netz(); m.dazu(n, dreh_z(R.uniform(-0.07, 0.07)) @ dreh_x(R.uniform(-0.08, 0.03)))
    return m


def schutt():
    n = Netz()
    for i in range(11):
        w = R.uniform(0, 6.28); r = R.uniform(0, 0.36); s = R.uniform(0.14, 0.36) * (1.2 - r)
        q = Netz(); block(q, (0, 0, 0), (s * 1.3, s * 0.8, s), WARM if i % 3 == 0 else STEIN, 0.05, 0.03, True)
        n.dazu(q, dreh_y(R.uniform(0, 3)) @ dreh_x(R.uniform(-0.5, 0.5)), (r * math.cos(w), s * 0.35 + 0.22 * max(0, 0.5 - r * 2), r * math.sin(w)))
    return n


def feuerschale():
    n = Netz()
    ring(n, 0, 0.07, 0.24, 0.20, EISEN, 8, deckel=True); ring(n, 0.07, 0.95, 0.045, 0.045, EISEN, 6)
    ring(n, 0.95, 1.16, 0.12, 0.30, EISEN, 8, boden=True); ring(n, 1.16, 1.20, 0.32, 0.32, EISEN * 1.4, 8); ring(n, 1.20, 1.10, 0.29, 0.24, EISEN, 8)
    return n


def glut():
    n = Netz()
    for i in range(9):
        w = i * 0.7; r = 0.15 if i else 0
        q = Netz(); block(q, (0, 0, 0), (0.13, 0.10, 0.12), np.array([1.0, 0.42, 0.12]) if i % 2 else np.array([1.0, 0.70, 0.25]), 0.03, 0.02)
        n.dazu(q, dreh_y(w), (r * math.cos(w), 1.15, r * math.sin(w)))
    return n


def flamme():
    n = Netz(); f = [np.array([1.0, 0.36, 0.08]), np.array([1.0, 0.62, 0.18]), np.array([1.0, 0.86, 0.45])]
    for k, (r, h) in enumerate([(0.20, 0.62), (0.13, 0.42), (0.07, 0.26)]):
        ys = [0, 0.18 * h, 0.5 * h]; rs = [r * 0.6, r, r * 0.55]
        for i in range(2): ring(n, ys[i], ys[i + 1], rs[i], rs[i + 1], f[k], 6, dreh=k * 0.5)
        ring(n, ys[2], h, rs[2], 0.005, f[k], 6, dreh=k * 0.5)
    return n


def platte(i):
    n = Netz(); f = STEIN * [0.62, 0.64, 0.74]
    if i == 0: block(n, (0, -0.06, 0), (0.985, 0.12, 0.985), f, 0.025, 0.004)
    elif i == 1:
        block(n, (-0.25, -0.06, 0), (0.485, 0.12, 0.985), f, 0.025, 0.004); block(n, (0.25, -0.065, 0), (0.485, 0.12, 0.985), f, 0.025, 0.004)
    elif i == 2:
        block(n, (0, -0.06, 0.25), (0.985, 0.12, 0.485), f, 0.025, 0.004); block(n, (0.25, -0.065, -0.25), (0.485, 0.12, 0.485), f, 0.025, 0.004); block(n, (-0.25, -0.06, -0.25), (0.485, 0.12, 0.485), f * 0.9, 0.025, 0.004)
    else:          # gesprungen, mit Erde
        block(n, (0, -0.09, 0), (0.99, 0.12, 0.99), np.array([0.20, 0.20, 0.22]), 0.01, 0)
        for x, z, a, b in [(-0.27, -0.2, 0.42, 0.55), (0.24, -0.28, 0.46, 0.4), (0.2, 0.23, 0.52, 0.46), (-0.28, 0.32, 0.38, 0.3)]:
            q = Netz(); block(q, (0, -0.06, 0), (a, 0.12, b), f, 0.03, 0.02); n.dazu(q, dreh_y(R.uniform(-0.09, 0.09)), (x, 0, z))
    return n


def gras():
    n = Netz()
    for i in range(9):
        w = R.uniform(0, 6.28); r = R.uniform(0, 0.16); h = R.uniform(0.10, 0.26); b = 0.022; q = R.uniform(0, 3.14)
        o = np.array([r * math.cos(w), 0, r * math.sin(w)]); s = np.array([math.cos(q), 0, math.sin(q)]) * b; k = np.array([R.uniform(-0.08, 0.08), h, R.uniform(-0.08, 0.08)])
        f = ton(np.array([0.24, 0.42, 0.30]), 0.2); n.dreieck(o - s, o + s, o + k, f * 0.6, f * 0.6, f * 1.2); n.dreieck(o + s, o - s, o + k, f * 0.6, f * 0.6, f * 1.2)
    return n


def kerzen(nur_flamme):
    n = Netz()
    for x, z, h, r in [(-0.09, 0.02, 0.20, 0.045), (0.06, 0.08, 0.13, 0.05), (0.07, -0.07, 0.27, 0.04)]:
        if nur_flamme: ring(n, h + 0.02, h + 0.05, 0.004, 0.018, np.array([1, 0.7, 0.3]), 5, m=(x, z)); ring(n, h + 0.05, h + 0.12, 0.018, 0.001, np.array([1, 0.9, 0.55]), 5, m=(x, z))
        else: ring(n, 0, h, r, r * 0.92, KNOCHEN, 6, deckel=True, m=(x, z)); ring(n, 0, 0.02, r * 1.6, r * 1.5, KNOCHEN, 6, deckel=True, m=(x, z))
    return n


def laterne(glas):
    """Handlaterne, haengt am Nullpunkt (Griff oben)"""
    n = Netz(); gold = np.array([0.55, 0.38, 0.16])
    if glas: ring(n, -0.34, -0.17, 0.052, 0.052, np.array([1.0, 0.80, 0.42]), 6); return n
    ring(n, -0.39, -0.34, 0.075, 0.075, gold, 6, deckel=True, boden=True); ring(n, -0.17, -0.145, 0.08, 0.08, gold, 6, boden=True); ring(n, -0.145, -0.08, 0.08, 0.015, gold, 6)
    for i in range(6):
        w = math.pi / 8 + i * math.pi / 3; block(n, (0.064 * math.cos(w), -0.255, -0.064 * math.sin(w)), (0.012, 0.18, 0.012), gold, 0.001, 0)
    # Buegel: zwei Draehte aus dem Dach, oben eine gerade Holzstange (Nullpunkt = Mitte der Stange, sie liegt in der Faust)
    holz = np.array([0.40, 0.24, 0.12])
    def stab(a, b, r, farbe, ecken):
        a, b = np.array(a, float), np.array(b, float); t = (b - a) / np.linalg.norm(b - a); q = np.cross(t, [0, 0, 1.0]); z = np.array([0, 0, 1.0])
        p = [r * (math.cos(2 * math.pi * k / ecken) * q + math.sin(2 * math.pi * k / ecken) * z) for k in range(ecken)]
        for k in range(ecken):
            u, v = p[k], p[(k + 1) % ecken]; n.vier(a + u, a + v, b + v, b + u, farbe * (1.1 - 0.3 * (k % 2)))
            n.dreieck(b, b + u, b + v, farbe); n.dreieck(a, a + v, a + u, farbe)
    for s in (-1, 1): stab((s * 0.054, -0.125, 0), (s * 0.054, 0.004, 0), 0.0045, gold, 4)
    stab((-0.060, 0, 0), (0.060, 0, 0), 0.008, holz, 6)
    return n


def hoerner(gross):
    """Am Kopfknochen: Nullpunkt zwischen den Hoernern, +z = Gesicht"""
    n = Netz(); a, b = (np.array([0.16, 0.10, 0.12]), np.array([0.85, 0.72, 0.62])) if gross else (np.array([0.14, 0.09, 0.09]), np.array([0.55, 0.42, 0.36]))
    for s in (-1, 1):
        if gross: horn(n, [(s * 0.07, 0, 0), (s * 0.17, 0.05, 0.0), (s * 0.25, 0.14, 0.02), (s * 0.26, 0.26, 0.07), (s * 0.20, 0.36, 0.14)], 0.05, a, b)
        else: horn(n, [(s * 0.055, 0, 0.02), (s * 0.085, 0.07, 0.03), (s * 0.095, 0.15, 0.0), (s * 0.08, 0.23, -0.05)], 0.03, a, b)
    return n


def stacheln():
    """Rueckenstacheln des Seelenfressers, Nullpunkt an der Wirbelsaeule, -z = Ruecken"""
    n = Netz()
    for y, l in [(0.16, 0.20), (0.04, 0.27), (-0.09, 0.22), (-0.20, 0.15)]:
        horn(n, [(0, y, -0.02), (0, y + 0.03, -0.02 - l * 0.4), (0, y + 0.10, -0.02 - l * 0.75), (0, y + 0.19, -0.02 - l)], 0.045, np.array([0.16, 0.10, 0.12]), np.array([0.85, 0.72, 0.62]))
    return n


def riss():
    """Gezackter Spalt im Boden mit zwei Nebenspalten: verbrannter Rand, darin ein schmaler gluehender Kern"""
    n = Netz(); heiss, matt, rand = np.array([1.0, 0.42, 0.10]), np.array([0.62, 0.07, 0.03]), np.array([0.055, 0.02, 0.035])
    def spalt(punkte, dicke, tief):
        p = [np.array(q, float) for q in punkte]; k = len(p) - 1
        for breit, y, f in ((dicke + 0.075, 0.010, (rand, rand)), (dicke, 0.016, (matt, matt)), (dicke * 0.42, 0.022, (heiss, heiss))):
            seiten = []
            for i, q in enumerate(p):
                t = p[min(i + 1, k)] - p[max(i - 1, 0)]; t /= np.linalg.norm(t); w = breit * (1 if tief and i < k else math.sin(math.pi * (i + 0.12) / (k + 0.24)))
                seiten.append((q + np.array([-t[1], t[0]]) * w, q - np.array([-t[1], t[0]]) * w))
            P = lambda v: np.array([v[0], y, -v[1]])
            for i in range(k): n.vier(P(seiten[i][1]), P(seiten[i + 1][1]), P(seiten[i + 1][0]), P(seiten[i][0]), *f)
    spalt([(-0.72, -0.10), (-0.46, 0.07), (-0.24, -0.09), (0.0, 0.08), (0.22, -0.06), (0.44, 0.10), (0.70, 0.0)], 0.085, False)
    spalt([(-0.24, -0.09), (-0.32, -0.26), (-0.22, -0.40)], 0.045, False)
    spalt([(0.22, -0.02), (0.20, 0.20), (0.32, 0.38)], 0.045, False)
    return n


def seele():
    n = Netz(); hell, tuerkis = np.array([0.85, 1.0, 0.95]), np.array([0.25, 0.85, 0.78])
    ys = [-0.13, -0.08, 0.02, 0.13]; rs = [0.0, 0.085, 0.105, 0.05]
    for i in range(3): ring(n, ys[i], ys[i + 1], max(rs[i], 0.001), rs[i + 1], hell if i < 2 else tuerkis, 7)
    ring(n, 0.13, 0.30, 0.05, 0.001, tuerkis, 7)
    return n


def funke():
    n = Netz(); ring(n, -0.09, 0, 0.001, 0.085, np.array([1.0, 0.93, 0.7]), 6); ring(n, 0, 0.09, 0.085, 0.001, np.array([1.0, 0.8, 0.4]), 6); return n


def fensterglas():
    n = Netz(); b = 0.19; f0, f1 = np.array([0.25, 0.38, 0.85]), np.array([0.55, 0.75, 1.0]); o = [(-b, 0.95), (b, 0.95), (b, 2.2), (0, 2.55), (-b, 2.2)]
    for z, s in ((0.32, 1), ):
        v = [np.array([a, y, z]) for a, y in o]; n.dreieck(v[0], v[1], v[2], f0, f0, f1); n.dreieck(v[0], v[2], v[4], f0, f1, f1); n.dreieck(v[4], v[2], v[3], f1)
        for y in (1.35, 1.75, 2.15): block(n, (0, y, z + 0.01), (0.38, 0.03, 0.03), EISEN * 0.4, 0.002, 0)
        block(n, (0, 1.7, z + 0.01), (0.03, 1.5, 0.03), EISEN * 0.4, 0.002, 0)
    return n


TEILE = {
    "platte_a": platte(0), "platte_b": platte(1), "platte_c": platte(2), "platte_d": platte(3),
    "mauer_hoch_a": mauer(3.2, 0.5), "mauer_hoch_b": mauer(3.0, 1.0), "mauer_hoch_c": mauer(2.6, 1.3), "mauer_fenster": mauer(3.2, 0.4, fenster=True),
    "mauer_tief_a": mauer(0.75, 0.3), "mauer_tief_b": mauer(1.1, 0.7), "mauer_innen": mauer(1.8, 1.0),
    "saeule": saeule(3.2, False), "saeule_kaputt": saeule(1.5, True), "grab_a": grab(0), "grab_b": grab(1), "schutt": schutt(),
    "feuerschale": feuerschale(), "glut": glut(), "flamme": flamme(), "gras": gras(), "kerzen": kerzen(False), "kerzen_licht": kerzen(True),
    "fensterglas": fensterglas(), "laterne": laterne(False), "laterne_licht": laterne(True), "hoerner_klein": hoerner(False), "hoerner_gross": hoerner(True),
    "stacheln": stacheln(), "riss": riss(), "seele": seele(), "funke": funke(),
    "saeule_stumpf": saeule(0.95, True),
}

buf = bytearray(); views, acc, netze, knoten = [], [], [], []


def ablegen(a, typ, komp, ziel, grenzen=False):
    while len(buf) % 4: buf.append(0)
    views.append({"buffer": 0, "byteOffset": len(buf), "byteLength": a.nbytes, "target": ziel}); buf.extend(a.tobytes())
    e = {"bufferView": len(views) - 1, "componentType": komp, "count": len(a), "type": typ}
    if grenzen: e |= {"min": a.min(0).tolist(), "max": a.max(0).tolist()}
    if komp == 5121: e["normalized"] = True
    acc.append(e); return len(acc) - 1


summe = 0
for name, n in TEILE.items():
    p = np.array(n.p, np.float32).reshape(-1, 3); f = np.array(n.f, np.float64).reshape(-1, 3)
    t = p.reshape(-1, 3, 3); nor = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]); lg = np.linalg.norm(nor, axis=1); gut = lg > 1e-9
    nor = np.repeat(nor[gut] / lg[gut, None], 3, 0).astype(np.float32); p = t[gut].reshape(-1, 3); f = f.reshape(-1, 3, 3)[gut].reshape(-1, 3)
    farbe = np.concatenate([np.clip(f, 0, 1) * 255, np.full((len(f), 1), 255)], 1).round().astype(np.uint8)
    summe += len(p) // 3
    netze.append({"name": name, "primitives": [{"attributes": {"POSITION": ablegen(p, "VEC3", 5126, 34962, True), "NORMAL": ablegen(nor, "VEC3", 5126, 34962), "COLOR_0": ablegen(farbe, "VEC4", 5121, 34962)}, "material": 0}]})
    knoten.append({"name": name, "mesh": len(netze) - 1}); print(f"{name:16s} {len(p) // 3:5d} Dreiecke")
while len(buf) % 4: buf.append(0)
j = {"asset": {"version": "2.0", "generator": "erzeuge_ruine.py", "copyright": "Nico H"}, "scene": 0, "scenes": [{"nodes": list(range(len(knoten)))}], "nodes": knoten, "meshes": netze,
     "materials": [{"name": "farbe", "pbrMetallicRoughness": {"metallicFactor": 0, "roughnessFactor": 0.9}}], "accessors": acc, "bufferViews": views, "buffers": [{"byteLength": len(buf)}]}
t = json.dumps(j, separators=(",", ":")).encode(); t += b" " * (-len(t) % 4)
with open(sys.argv[1], "wb") as d:
    d.write(struct.pack("<4sII", b"glTF", 2, 28 + len(t) + len(buf)) + struct.pack("<I4s", len(t), b"JSON") + t + struct.pack("<I4s", len(buf), b"BIN\0") + bytes(buf))
print("Summe", summe, "Dreiecke,", 28 + len(t) + len(buf), "Byte")
