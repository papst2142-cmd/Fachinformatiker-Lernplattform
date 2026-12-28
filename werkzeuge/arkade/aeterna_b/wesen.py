"""Baut die Gegner von "Die Drachen" in Blender: Netz, Skelett und eine Laufbewegung je Art, als .glb fuer backen.gd.

Aufruf: blender -b --factory-startup --python-exit-code 1 -P wesen.py -- <zielordner>

Die Fuesse stehen beim Auftreten fest auf dem Boden: jede Art legt je Umlauf ihrer Bewegung genau UMLAUF Meter zurueck (in Grundgroesse).
Das Spiel laesst die Bewegung nach dem Weg ablaufen, nicht nach der Zeit; steht ein Wesen, stehen auch seine Beine.
"""
import json
import math
import os
import sys

from mathutils import Matrix, Quaternion

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bauteile import TAU, V, Netz, ablegen, dreh, dunkler, heller, lage, mass  # noqa: E402

GLUT, HORN = (0.72, 0.3, 1.0), (0.62, 0.56, 0.8)
UMLAUF = {"schatten": 0.95, "laeufer": 1.6, "schleicher": TAU / 0.66 * 0.26}
EINS = Matrix.Identity(4)
SEITEN = ((-1, "links"), (1, "rechts"))


# ---------------- gemeinsame Teile ----------------
def augen(n, t, p, abstand, r, haut, knochen):
    for s in (-1, 1):
        a = V((p[0] + abstand * s, p[1], p[2]))
        n.kugel(t @ a, t.to_3x3() @ mass(r, r * 0.8, r), GLUT, knochen, 2, 5, 6.0)
        n.keil(t, a + V((0, r * 0.6, -r * 0.3)), (r * 2.6, r * 2.4), (r * 1.6, r * 1.6), r * 0.7, heller(haut, 0.08), knochen, dreh("Z", -0.35 * s))


def echsenkopf(n, p, gr, haut, neigung, knochen="kopf"):
    """Schnauze, offener Unterkiefer und Zaehne; p = Ansatz hinten, gr = halbe Masse des Schaedels"""
    k = lage(EINS, p, dreh("X", neigung))
    x, y, z = gr
    n.kugel(k @ V((0, 0, -z * 0.5)), k.to_3x3() @ mass(x, y, z * 0.6), haut, knochen, 3, 7)
    n.keil(k, V((0, -y * 0.15, -z * 1.25)), (x * 1.15, z * 1.3), (x * 0.8, z * 1.1), y * 0.75, heller(haut, 0.05), knochen, dreh("X", 0.06))
    n.keil(k, V((0, -y * 0.72, -z * 1.12)), (x * 0.8, z * 1.1), (x, z * 1.2), y * 0.3, dunkler(haut, 0.2), knochen, dreh("X", -0.18))
    for s in (-1, 1):
        n.zaehne(k, (x * 0.52 * s, -y * 0.12, -z * 1.85), (x * 0.52 * s, -y * 0.12, -z * 0.9), (0, -y * 0.4, 0), y * 0.11, 3, HORN, knochen)
        n.dorn(k, (x * 0.5 * s, y * 0.75, -z * 0.25), (x * 0.5 * s, y * 0.75, z * 0.9), y * 0.24, HORN, knochen)
    augen(n, k, (0, y * 0.45, -z * 0.95), x * 0.66, y * 0.3, haut, knochen)


def fuss(n, f, r, haut, kralle, knochen):
    n.keil(EINS, V((f[0], 0, f[2] - r * 0.8)), (r * 3, r * 4.4), (r * 1.8, r * 2.4), r * 1.3, dunkler(haut, 0.15), knochen)
    n.krallen(EINS, (f[0], r * 0.5, f[2] - r * 2.6), (0, -r * 0.35, -kralle), (r * 1.1, 0, 0), r * 0.42, HORN, knochen)


class Haltung:
    """Lage jedes Knochens in einer Bewegung: Eltern zuerst setzen"""

    def __init__(self, knochen):
        self.knochen, self.lagen = knochen, {}

    def frei(self, name, drehung, ort=None):
        a, _, eltern = self.knochen[name]
        self.lagen[name] = (drehung, self.punkt(eltern, a) if ort is None else ort)

    def punkt(self, name, p):
        """Wo ein Punkt des Netzes (in Ruhe) mit diesem Knochen hinkommt"""
        d, o = self.lagen[name]
        return o + d @ (V(p) - self.knochen[name][0])

    def zeigen(self, name, richtung):
        a, e, eltern = self.knochen[name]
        d = self.lagen[eltern][0]
        self.frei(name, (d @ (e - a)).rotation_difference(richtung) @ d)

    def bein(self, oben, unten, ziel, knie_zu):
        """Zwei Knochen von der Huefte zum Ziel, das Knie zeigt in diese Richtung"""
        a, m, eltern = self.knochen[oben]
        start = self.punkt(eltern, a)
        knie = gelenk(start, ziel, (m - a).length, (self.knochen[unten][1] - m).length, knie_zu)
        self.zeigen(oben, knie - start)
        self.zeigen(unten, ziel - knie)


def gelenk(start, ziel, l1, l2, knie_zu):
    weg = ziel - start
    lang = min(weg.length, (l1 + l2) * 0.999)
    if weg.length > lang + 0.002:
        raise ValueError(f"Bein zu kurz: {weg.length:.3f} statt hoechstens {lang:.3f}")
    d = weg.normalized()
    entlang = (l1 * l1 - l2 * l2 + lang * lang) / (2 * lang)
    quer = (knie_zu - d * knie_zu.dot(d)).normalized()
    return start + d * entlang + quer * math.sqrt(max(l1 * l1 - entlang * entlang, 0))


def schritt(phase, umlauf, stand, hub):
    """stand = Anteil des Umlaufs am Boden, ein Vielfaches von 1/20 (so viele Phasen backt backen.gd).
    Weg eines Fusses: (nach vorn, hoch, Anteil im Schwung oder None). Im Stand geht er genau so schnell nach hinten, wie das Wesen nach vorn laeuft."""
    u = (phase / TAU) % 1
    halb = umlauf * stand / 2
    if u < stand:
        return halb - umlauf * u, 0.0, None
    v = (u - stand) / (1 - stand)
    weich = v - math.sin(TAU * v) / TAU * 0.9
    return -halb + 2 * halb * weich, hub * math.sin(math.pi * v), v


def drehung(achse, w):
    return Quaternion({"X": (1, 0, 0), "Y": (0, 1, 0), "Z": (0, 0, 1)}[achse], w)


# ---------------- Schatten-Echse ----------------
Y = 0.4
S_BEIN = 0.325


def s_huefte(s, vorn):
    return V((0.2 * s, Y + 0.04, -0.42 if vorn else 0.42))


def s_fuss(s, vorn):
    return V((0.36 * s, 0.05, -0.46 if vorn else 0.44))


def s_knie_zu(huefte, fuss, vorn):
    """Ellbogen nach hinten, Knie nach vorn, beide nur wenig nach aussen: so bleibt die Echse schmal genug, dass ein Laeufer vorbeikommt"""
    bein = fuss - huefte
    return bein.cross(V((1 if vorn else -1, 0, 0))).normalized() + V((math.copysign(0.45, fuss.x), 0, 0))


def s_schwanz(i):
    return V((0, Y - 0.075 * i, 0.72 + 0.38 * i))


def schatten_knochen():
    k = {"mitte": (V((0, Y, 0.3)), V((0, Y, -0.2)), None), "brust": (V((0, Y, -0.2)), V((0, Y + 0.1, -0.72)), "mitte"), "becken": (V((0, Y, 0.3)), V((0, Y, 0.72)), "mitte")}
    k["kopf"] = (V((0, Y + 0.15, -0.72)), V((0, Y + 0.12, -1.2)), "brust")
    for i in range(4):
        k[f"schwanz_{i}"] = (s_schwanz(i), s_schwanz(i + 1), f"schwanz_{i - 1}" if i else "becken")
    for s, seite in SEITEN:
        for vorn, wo in ((True, "vorn"), (False, "hinten")):
            h, f = s_huefte(s, vorn), s_fuss(s, vorn)
            kn = gelenk(h, f, S_BEIN, S_BEIN, s_knie_zu(h, f, vorn))
            k[f"{wo}_{seite}"] = (h, kn, "brust" if vorn else "becken")
            k[f"{wo}_{seite}_unten"] = (kn, f, f"{wo}_{seite}")
            k[f"{wo}_{seite}_fuss"] = (f, f + V((0, 0, -0.15)), f"{wo}_{seite}_unten")
    return k


def schatten_netz(knochen):
    n, haut = Netz(verlauf=0.16), (0.17, 0.12, 0.27)
    n.rohr(EINS, [(0, Y + 0.1, -0.72), (0, Y + 0.03, -0.4), (0, Y, 0.05), (0, Y + 0.02, 0.5), (0, Y, 0.78)], [0.17, 0.29, 0.33, 0.27, 0.17], haut, ["brust", "brust", "mitte", "becken", "becken"], 8)
    n.rohr(EINS, [(0, Y - 0.13, -0.6), (0, Y - 0.2, 0), (0, Y - 0.12, 0.6)], [0.12, 0.2, 0.1], heller(haut, 0.18), ["brust", "mitte", "becken"], 6)
    echsenkopf(n, V((0, Y + 0.17, -0.72)), (0.2, 0.15, 0.3), heller(haut, 0.04), 0.1)
    for s, seite in SEITEN:
        for vorn, wo in ((True, "vorn"), (False, "hinten")):
            name = f"{wo}_{seite}"
            h, kn, _ = knochen[name]
            f = s_fuss(s, vorn)
            n.rohr(EINS, [h, kn, f], [0.12, 0.075, 0.038], haut, [name, name + "_unten", name + "_unten"], 5, ende=dunkler(haut, 0.2))
            fuss(n, f, 0.05, haut, 0.09, name + "_fuss")
            n.kugel(V((0.27 * s, Y + 0.07, h.z)), mass(0.12, 0.13, 0.17), heller(haut, 0.06), name, 3, 6)
        for i in range(3):
            n.kasten(EINS, V((0.315 * s, Y + 0.06, -0.12 + i * 0.16)), (0.02, 0.16, 0.035), GLUT, "mitte", dreh("X", 0.5) @ dreh("Z", 0.25 * s), 2.0)
    n.rohr(EINS, [s_schwanz(i) for i in range(5)], [0.18, 0.14, 0.1, 0.06, 0], haut, ["becken"] + [f"schwanz_{i}" for i in range(1, 4)] + ["schwanz_3"], 6)
    for i in range(8):
        z = -0.72 + i * 0.25
        h = Y + 0.29 - abs(z + 0.05) * 0.14
        k = "brust" if z < -0.2 else "mitte" if z < 0.3 else "becken" if z < 0.8 else "schwanz_0"
        n.keil(EINS, V((0, h - 0.05, z)), (0.17, 0.2), (0.06, 0.08), 0.08, heller(haut, 0.14), k)
        n.dorn(EINS, (0, h, z), (0, 0.24 - i * 0.016, 0.14), 0.06, GLUT, k, 4, 2.2)
    return n


def schatten_lauf(ph):
    """Kreuzgang einer Echse: rechts vorn und links hinten treten zusammen auf, der Rumpf schlaengelt sich mit."""
    h = Haltung(S_KNOCHEN)
    schwung = math.sin(ph + 0.6)
    a = S_KNOCHEN["mitte"][0]
    h.frei("mitte", drehung("Z", 0.05 * schwung), a + V((0, 0.012 * math.cos(2 * ph), 0)))
    h.frei("brust", drehung("Y", -0.17 * schwung))
    h.frei("becken", drehung("Y", 0.17 * schwung))
    h.frei("kopf", drehung("Y", 0.08 * schwung) @ drehung("X", 0.04 * math.sin(2 * ph)))
    for i in range(4):
        h.frei(f"schwanz_{i}", drehung("Y", 0.15 * math.sin(ph + 0.6 - 0.75 * (i + 1))))
    for s, seite in SEITEN:
        for vorn, wo in ((True, "vorn"), (False, "hinten")):
            name = f"{wo}_{seite}"
            p = ph + (0 if vorn == (s > 0) else math.pi)
            vor, hoch, v = schritt(p, UMLAUF["schatten"], 0.6, 0.06)
            # erst haengen die Zehen, vor dem Auftreten zeigen sie nach oben; der Fuss hebt sich so weit mit, dass sie nicht in den Boden tauchen
            kippen = 0 if v is None else -0.25 * math.sin(TAU * min(v * 1.2, 1))
            ziel = s_fuss(s, vorn) + V((0, hoch + 0.22 * abs(math.sin(kippen)), -vor))
            start = h.punkt("brust" if vorn else "becken", s_huefte(s, vorn))
            h.bein(name, name + "_unten", ziel, s_knie_zu(start, ziel, vorn))
            h.frei(name + "_fuss", drehung("X", kippen))
    return h.lagen


# ---------------- Laeufer ----------------
def l_fuss(s):
    return V((0.15 * s, 0.05, 0.02))


L_FERSE = V((0, 0.22, 0.2))
L_KNIE = V((0, 0.15, -1))


def l_schwanz(i):
    return V((0, 0.99, 0.5)) if i == 0 else V((0, 0.975 + 0.045 * i, 0.5 + 0.34 * i))


def laeufer_knochen():
    k = {"rumpf": (V((0, 1.0, 0.1)), V((0, 1.1, -0.35)), None), "hals": (V((0, 1.17, -0.38)), V((0, 1.58, -0.72)), "rumpf"), "kopf": (V((0, 1.58, -0.7)), V((0, 1.6, -1.05)), "hals")}
    for i in range(5):
        k[f"schwanz_{i}"] = (l_schwanz(i), l_schwanz(i + 1), f"schwanz_{i - 1}" if i else "rumpf")
    for s, seite in SEITEN:
        huefte, zeh = V((0.18 * s, 0.98, 0.1)), l_fuss(s)
        ferse = zeh + L_FERSE
        knie = gelenk(huefte, ferse, 0.47, 0.47, L_KNIE)
        k[f"bein_{seite}"] = (huefte, knie, "rumpf")
        k[f"bein_{seite}_unten"] = (knie, ferse, f"bein_{seite}")
        k[f"bein_{seite}_lauf"] = (ferse, zeh, f"bein_{seite}_unten")
        k[f"bein_{seite}_fuss"] = (zeh, zeh + V((0, 0, -0.15)), f"bein_{seite}_lauf")
        k[f"arm_{seite}"] = (V((0.15 * s, 1.16, -0.36)), V((0.23 * s, 0.98, -0.34)), "rumpf")
    return k


def laeufer_netz(knochen):
    n, haut = Netz(verlauf=0.16), (0.21, 0.15, 0.32)
    n.rohr(EINS, [(0, 0.98, 0.55), (0, 1.0, 0.3), (0, 1.08, -0.05), (0, 1.17, -0.38), (0, 1.38, -0.6), (0, 1.58, -0.72)], [0.13, 0.23, 0.27, 0.2, 0.12, 0.1], haut, ["rumpf"] * 4 + ["hals"] * 2, 7)
    n.rohr(EINS, [(0, 0.86, 0.3), (0, 0.9, -0.1), (0, 1.05, -0.42), (0, 1.32, -0.68)], [0.1, 0.17, 0.12, 0.05], heller(haut, 0.2), ["rumpf"] * 3 + ["hals"], 5)
    echsenkopf(n, V((0, 1.62, -0.68)), (0.13, 0.12, 0.22), heller(haut, 0.04), -0.05)
    for s, seite in SEITEN:
        bein = f"bein_{seite}"
        huefte, knie, _ = knochen[bein]
        ferse, zeh, _ = knochen[bein + "_lauf"]
        n.kugel(V((0.18 * s, 0.93, 0.12)), mass(0.13, 0.22, 0.2), heller(haut, 0.05), bein, 3, 6)
        n.rohr(EINS, [huefte, knie, ferse, zeh], [0.14, 0.085, 0.05, 0.045], haut, [bein, bein + "_unten", bein + "_lauf", bein + "_lauf"], 5, ende=dunkler(haut, 0.2))
        fuss(n, zeh, 0.045, haut, 0.11, bein + "_fuss")
        arm = f"arm_{seite}"
        n.rohr(EINS, [(0.15 * s, 1.16, -0.36), (0.23 * s, 0.98, -0.34), (0.2 * s, 0.9, -0.52)], [0.055, 0.04, 0.03], haut, arm, 4)
        n.krallen(EINS, (0.2 * s, 0.9, -0.52), (0, -0.05, -0.1), (0.03, 0, 0), 0.016, HORN, arm)
        for i in range(3):
            n.kasten(EINS, V((0.245 * s, 1.09 - i * 0.012, -0.16 + i * 0.15)), (0.025, 0.17, 0.03), GLUT, "rumpf", dreh("X", 0.55) @ dreh("Z", 0.2 * s), 2.0)
    n.rohr(EINS, [l_schwanz(i) for i in range(6)], [0.14, 0.11, 0.08, 0.055, 0.03, 0], haut, ["rumpf"] + [f"schwanz_{i}" for i in range(1, 5)] + ["schwanz_4"], 5)
    # Federkamm vom Nacken bis zum Schwanz
    for i, (y, z, h) in enumerate(((1.66, -0.6, 0.24), (1.5, -0.55, 0.26), (1.36, -0.36, 0.26), (1.34, -0.1, 0.24), (1.28, 0.14, 0.2), (1.2, 0.38, 0.17), (1.12, 0.66, 0.14))):
        k = "hals" if i < 2 else "rumpf" if i < 6 else "schwanz_0"
        umriss = [V((0, y - 0.06 + b, z + a)) for a, b in ((-0.05, 0), (0.06, 0), (0.16, h), (0.02, h * 0.6))]
        mitte = (umriss[0] + umriss[1] + umriss[2] + umriss[3]) / 4
        dick = V((0.015, 0, 0))
        for w in (-1, 1):
            n.viereck(*[p + dick * w for p in umriss], GLUT, k, 1.8, mitte=mitte - dick * w)
        for a, b in zip(umriss, umriss[1:] + umriss[:1]):
            n.viereck(a - dick, b - dick, b + dick, a + dick, dunkler(GLUT, 0.15), k, 1.8, mitte=mitte)
    return n


def laeufer_lauf(ph):
    """Rennt auf zwei Beinen: der Fuss rollt ueber die Zehen ab, der Kopf bleibt ruhig, Schwanz und Arme gleichen aus."""
    h = Haltung(L_KNOCHEN)
    auf = math.cos(2 * ph + 0.5)
    seit = math.sin(ph)
    a = L_KNOCHEN["rumpf"][0]
    h.frei("rumpf", drehung("Y", 0.09 * seit) @ drehung("X", 0.035 * auf) @ drehung("Z", 0.04 * seit), a + V((0, 0.03 * auf - 0.03, 0)))
    h.frei("hals", drehung("Y", 0.03 * seit) @ drehung("X", -0.05 * math.cos(2 * ph - 0.3)))
    h.frei("kopf", drehung("X", 0.05 * math.cos(2 * ph - 0.6)))
    for i in range(5):
        h.frei(f"schwanz_{i}", drehung("Y", -0.2 * math.sin(ph - 0.55 * i)) @ drehung("X", 0.05 * math.cos(2 * ph - 0.5 * i)))
    for s, seite in SEITEN:
        p = ph + (0 if s > 0 else math.pi)
        vor, hoch, v = schritt(p, UMLAUF["laeufer"], 0.45, 0.3)
        # im Stand hebt sich erst am Ende die Ferse, im Schwung klappt der Fuss nach hinten und kommt vor dem Auftreten zurueck
        u = (p / TAU) % 1 / 0.45
        rollen = 0.75 * max(u - 0.45, 0) ** 1.5 / 0.55 ** 1.5 if v is None else 0.75 * math.cos(math.pi * v / 2) + 0.65 * math.sin(math.pi * v)
        zeh = l_fuss(s) + V((0, hoch, -vor))
        kippen = drehung("X", -rollen)
        ferse = zeh + kippen @ L_FERSE
        bein = f"bein_{seite}"
        h.bein(bein, bein + "_unten", ferse, L_KNIE)
        h.zeigen(bein + "_lauf", zeh - ferse)
        h.frei(bein + "_fuss", drehung("X", 0 if v is None else -0.7 * math.sin(math.pi * min(v * 1.15, 1))))
        h.frei(f"arm_{seite}", drehung("X", 0.25 * math.sin(p + 0.4)))
    return h.lagen


# ---------------- Schleicher ----------------
def ort_glied(j, ph):
    """Mitte des Koerpers an Stelle j (0 = Schwanzspitze, 12 = Kopf): die Welle bleibt auf dem Boden stehen, der Koerper gleitet hindurch"""
    i = j - 1
    return V((0.28 * math.sin(ph + i * 0.66), 0.1 if j == 0 else 0.18 + (0 if i < 8 else (i - 7) * 0.14), 1.95 if j == 0 else 1.7 - i * 0.26))


def schleicher_knochen():
    p = [ort_glied(j, 0) for j in range(13)]
    k = {"kopf": (p[12], p[12] + V((0, 0.05, -0.5)), None)}
    for j in range(12, 0, -1):
        k[f"glied_{j}"] = (p[j], p[j - 1], f"glied_{j + 1}" if j < 12 else "kopf")
    return k


def schleicher_netz(_):
    n, haut = Netz(deckung=0.45, verlauf=0.16), (0.36, 0.2, 0.78)
    p = [ort_glied(j, 0) for j in range(13)]
    rad = [0.0] + [0.1 + i * 0.0145 for i in range(12)]
    n.rohr(EINS, p, rad, haut, ["glied_1"] + [f"glied_{j}" for j in range(1, 13)], 6)
    for j in range(1, 11):
        d, r = (p[j + 1] - p[j - 1]).normalized(), rad[j]
        n.rohr(EINS, [p[j] - d * 0.03, p[j] + d * 0.03], [r * 1.12] * 2, heller(haut, 0.22), f"glied_{j}", 6)
        n.dorn(EINS, p[j] + V((0, r * 0.9, 0)), (0, 0.13, 0.1), 0.035, GLUT, f"glied_{j}", 3, 1.5)
    k = Matrix.Translation(p[12])
    n.kugel(k @ V((0, 0.08, -0.13)), mass(0.18, 0.11, 0.24), haut, "kopf", 4, 7)
    n.keil(k, V((0, 0.02, -0.36)), (0.2, 0.2), (0.13, 0.14), 0.1, heller(haut, 0.08), "kopf")
    for s in (-1, 1):
        a = V((0.05 * s, 0.1, 0.02))
        haube = [V((0.14 * s, 0.4, 0.08)), V((0.4 * s, 0.3, 0.12)), V((0.44 * s, 0.02, 0.18)), V((0.26 * s, -0.22, 0.2)), V((0.06 * s, -0.2, 0.1))]
        for i in range(4):
            n.dreieck((k @ a, k @ haube[i], k @ haube[i + 1]), dunkler(haut, 0.12 + 0.1 * (i % 2)), "kopf", 0.3)
        for i in range(3):
            n.rohr(k, [a, haube[i + 1] * 1.02], [0.02, 0], heller(haut, 0.25), "kopf", 3)
        n.dorn(k, (0.05 * s, 0.03, -0.42), (0, -0.13, 0.03), 0.018, (0.9, 0.86, 1.0), "kopf", 3)
        n.dorn(k, (0, 0, -0.58), (0.05 * s, -0.01, -0.08), 0.01, GLUT, "kopf", 3, 1.0)
    n.rohr(k, [(0, 0.02, -0.44), (0, 0, -0.58)], [0.012, 0.01], GLUT, "kopf", 3, 1.0)
    augen(n, k, (0, 0.15, -0.28), 0.09, 0.04, haut, "kopf")
    n.werte = [(f, leucht * 0.5 + 0.25, 1.0) for f, leucht, _ in n.werte]   # durchscheinend mit hellem Rand (shader/getarnt)
    return n


def schleicher_lauf(ph):
    h = Haltung(G_KNOCHEN)
    p = [ort_glied(j, ph) for j in range(13)]
    h.frei("kopf", drehung("Y", 0.12 * math.cos(ph + 11 * 0.66)), p[12])
    for j in range(12, 0, -1):
        h.zeigen(f"glied_{j}", p[j - 1] - p[j])
    return h.lagen


S_KNOCHEN, L_KNOCHEN, G_KNOCHEN = schatten_knochen(), laeufer_knochen(), schleicher_knochen()

if __name__ == "__main__":
    ziel = sys.argv[sys.argv.index("--") + 1]
    for art, k, netz, lauf in (("schatten", S_KNOCHEN, schatten_netz, schatten_lauf), ("laeufer", L_KNOCHEN, laeufer_netz, laeufer_lauf), ("schleicher", G_KNOCHEN, schleicher_netz, schleicher_lauf)):
        ablegen(f"{ziel}/wesen_{art}.glb", netz(k), k, {"laufen": (40 / 30, lauf)})
    with open(f"{ziel}/umlauf.json", "w", encoding="ascii") as f:
        json.dump(UMLAUF, f)
