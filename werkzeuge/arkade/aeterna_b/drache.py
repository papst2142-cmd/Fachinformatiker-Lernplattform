"""Baut die Drachen von "Die Drachen" in Blender: Netz, Skelett und Bewegungen, je Drache eine .glb-Datei fuer Godot.

Aufruf: blender -b --factory-startup --python-exit-code 1 -P drache.py -- <zielordner>

Alle Angaben in Godot-Achsen (y oben, Blick nach -z) und Metern. Das Netz steht in der sitzenden Haltung, die Fluegel sind im
Netz ausgebreitet (Knochen behalten so in jeder Bewegung ihre Laenge). UV = (Leuchten, Glanz) fuer shader/drache.gdshader.
Jede Bewegung nennt nur Punkte (Hals, Schwanz, Beine, Fluegel); daraus werden die Drehungen der Knochen.
"""
import math
import sys

import bmesh
import bpy
from mathutils import Matrix, Quaternion, Vector

DRACHEN = {"aris": ((0.6, 0.45, 0.95), (0.92, 0.85, 1.0)), "veyra": ((0.28, 0.62, 0.22), (0.7, 1.0, 0.35))}
BILDER = 30
SCHWANZ = [(0.0, 1.15), (0.0, 1.7), (0.12, 2.25), (0.45, 2.72), (0.92, 2.95), (1.38, 2.8), (1.66, 2.38), (1.76, 1.86), (1.7, 1.34), (1.55, 0.86), (1.45, 0.6)]
TAU = math.tau
V = Vector


def nach_blender(p):
    return V((p[0], -p[2], p[1]))


# ---------------- Punkte der Haltungen ----------------
def schwanz_sitzend():
    """Bogen seitlich um den Koerper (Catmull-Rom), Spitze aussen neben dem rechten Hinterbein."""
    aus, r, n = [V((0, 0.95, 1.15))], 0.45, len(SCHWANZ)
    glieder = 2 * (n - 2)
    for k in range(1, n - 1):
        for u in (0.5, 1.0):
            p0, p1, p2, p3 = (V(SCHWANZ[min(max(k + d, 0), n - 1)]) for d in (-1, 0, 1, 2))
            xz = 0.5 * (2 * p1 + (p2 - p0) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (3 * p1 - p0 - 3 * p2 + p3) * u ** 3)
            i = len(aus) - 1
            aus.append(V((xz[0], max(0.85 - 0.35 * (i + 1) * 9 / glieder, 0.12 + r * 0.5), xz[1])))
            r *= 0.83 ** (9 / glieder)
    return aus


SITZT_HALS = [V((0, 1.45, -1.15)), V((0, 2.05, -1.45)), V((0, 2.55, -1.5)), V((0, 2.85, -1.75))]
SITZT_SCHWANZ = schwanz_sitzend()
GLIEDER = len(SITZT_SCHWANZ) - 1


def bein(s, vorn):
    z = -0.8 if vorn else 0.55
    return [V((0.55 * s, 0.8, z)), V((0.75 * s, 0.32, z + (-0.25 if vorn else 0.3))), V((0.72 * s, 0.07, z - (0.3 if vorn else 0.0)))]


def fluegel_offen(s):
    """Schulter, Ellenbogen, Hand, vier Fingerspitzen"""
    return [V((x * s, y + 0.3, z)) for x, y, z in ((0.45, 1.25, -0.7), (1.6, 1.8, -0.6), (2.9, 2.0, -0.4), (4.4, 1.5, -0.1), (4.2, 1.0, 0.9), (3.3, 0.75, 1.6), (2.1, 0.7, 1.9))]


# ---------------- Netz ----------------
class Netz:
    """Sammelt Dreiecke; jede Ecke haengt an genau einem Knochen."""

    def __init__(self):
        self.ecken, self.flaechen, self.werte, self.knochen = [], [], [], []

    def dreieck(self, punkte, farbe, knochen, leucht=0.0, glanz=0.0, mitte=None):
        a, b, c = punkte
        nn = (b - a).cross(c - a)
        if nn.length < 1e-7:
            return
        namen = [knochen] * 3 if isinstance(knochen, str) else list(knochen)
        if mitte is not None and nn.dot((a + b + c) / 3 - mitte) < 0:
            b, c = c, b
            namen[1], namen[2] = namen[2], namen[1]
        i = len(self.ecken)
        self.ecken += [a, b, c]
        self.knochen += namen
        self.flaechen.append((i, i + 1, i + 2))
        self.werte.append((farbe, leucht, glanz))

    def viereck(self, a, b, c, d, *rest, **mehr):
        self.dreieck((a, b, c), *rest, **mehr)
        self.dreieck((a, c, d), *rest, **mehr)

    def kugel(self, ort, achsen, farbe, knochen, ringe=4, teile=7, leucht=0.0):
        def punkt(r, s):
            th, ph = math.pi * r / ringe, TAU * (s + (0.5 if r % 2 else 0)) / teile
            return ort + achsen @ V((math.sin(th) * math.cos(ph), math.cos(th), math.sin(th) * math.sin(ph)))
        for r in range(ringe):
            for s in range(teile):
                ecken = [punkt(r, s), punkt(r, s + 1), punkt(r + 1, s + 1), punkt(r + 1, s)]
                if r == 0:
                    ecken = [ecken[0], ecken[3], ecken[2]]
                elif r == ringe - 1:
                    ecken = ecken[:3]
                (self.dreieck(ecken, farbe, knochen, leucht, mitte=ort) if len(ecken) == 3 else self.viereck(*ecken, farbe, knochen, leucht, mitte=ort))

    def glied(self, a, b, r_a, r_b, farbe, knochen, seg=5):
        y = (b - a).normalized()
        x = y.cross(V((0, 1, 0)) if abs(y.y) < 0.95 else V((1, 0, 0))).normalized()
        z = x.cross(y)
        m = (a + b) / 2
        for i in range(seg):
            d0, d1 = (x * math.cos(TAU * k / seg) + z * math.sin(TAU * k / seg) for k in (i, i + 1))
            if r_b > 0:
                self.viereck(a + d0 * r_a, a + d1 * r_a, b + d1 * r_b, b + d0 * r_b, farbe, knochen, mitte=m)
                self.dreieck((b, b + d0 * r_b, b + d1 * r_b), farbe, knochen, mitte=m)
            else:
                self.dreieck((a + d0 * r_a, a + d1 * r_a, b), farbe, knochen, mitte=m)
            self.dreieck((a, a + d0 * r_a, a + d1 * r_a), farbe, knochen, mitte=m)

    def kristall(self, ort, achsen, r, schaft, spitze, farbe, knochen, leucht, seg=4):
        def p(w, h, rad):
            return ort + achsen @ V((math.cos(w) * rad, h, math.sin(w) * rad))
        m = p(0, schaft / 2, 0)
        for i in range(seg):
            w0, w1 = TAU * i / seg, TAU * (i + 1) / seg
            hell = heller(farbe, 0.18 * (i % 2))
            a, b, c, d = p(w0, 0, r), p(w1, 0, r), p(w1, schaft, r), p(w0, schaft, r)
            self.viereck(a, b, c, d, hell, knochen, leucht, 1.0, mitte=m)
            self.dreieck((d, c, p(0, schaft + spitze, 0)), heller(hell, 0.1), knochen, leucht, 1.0, mitte=m)
            self.dreieck((a, b, p(0, -r * 0.8, 0)), dunkler(hell, 0.15), knochen, leucht, 1.0, mitte=m)


def heller(f, u):
    return tuple(k + (1 - k) * u for k in f)


def dunkler(f, u):
    return tuple(k * (1 - u) for k in f)


def misch(a, b, u):
    return tuple(x + (y - x) * u for x, y in zip(a, b))


def linear(k):
    return k / 12.92 if k <= 0.04045 else ((k + 0.055) / 1.055) ** 2.4


def dreh_x(w):
    return Matrix.Rotation(w, 3, "X")


def mass(x, y, z):
    return Matrix.Diagonal((x, y, z))


def netz(haupt, akzent):
    n = Netz()
    bauch, dunkel = heller(haupt, 0.3), dunkler(haupt, 0.3)
    n.kugel(V((0, 1.05, 0.1)), mass(0.72, 0.62, 1.2), haupt, "rumpf", 4, 8)
    n.kugel(V((0, 0.9, 0)), mass(0.55, 0.45, 1.0), bauch, "rumpf", 3, 7)
    n.kugel(V((0, 1.25, -0.85)), mass(0.6, 0.6, 0.65), haupt, "rumpf", 4, 8)
    for i in range(7):
        z = -1.2 + i * 0.42
        n.kristall(V((0, 1.62 - abs(z + 0.2) * 0.22, z)), dreh_x(0.45), 0.1, 0.18, 0.3 - i * 0.025, akzent, "rumpf", 2.2)
    r = 0.42
    for i in range(3):
        a, b = SITZT_HALS[i:i + 2]
        n.glied(a, b, r, r * 0.82, haupt, f"hals_{i}", 6)
        n.kugel(b, mass(*[r * 0.95] * 3), haupt, f"hals_{i}", 3, 6)
        r *= 0.82
    # Kopf: Schaedel, lange Schnauze, Unterkiefer, Zaehne, Maulglut, Augen, Hoerner
    kp, kb = SITZT_HALS[3], dreh_x(0.25)

    def am(x, y, z):
        return kp + kb @ V((x, y, z))
    n.kugel(am(0, 0.05, -0.15), kb @ mass(0.34, 0.28, 0.4), haupt, "kopf", 4, 8)
    n.glied(am(0, 0.05, -0.35), am(0, -0.02, -1.05), 0.24, 0.13, haupt, "kopf", 6)
    n.kugel(am(0, -0.02, -1.05), kb @ mass(0.14, 0.1, 0.14), haupt, "kopf", 3, 6)
    for i in range(4):
        z = am(0.1 * (1 if i % 2 else -1), -0.08, -0.55 - 0.12 * (i // 2))
        n.glied(z, z - kb @ V((0, 0.1, 0)), 0.03, 0, (0.95, 0.93, 0.85), "kopf", 3)
    n.glied(*KIEFER, 0.17, 0.09, dunkler(bauch, 0.1), "kiefer", 6)
    n.kugel(am(0, -0.07, -0.6), kb @ mass(0.1, 0.06, 0.2), akzent, "kopf", 2, 5, 3.0)
    for s in (-1, 1):
        n.kugel(am(0.22 * s, 0.17, -0.38), kb @ mass(0.07, 0.05, 0.08), akzent, "kopf", 2, 5, 6.0)
        horn = misch(dunkel, akzent, 0.2)
        n.glied(am(0.18 * s, 0.25, -0.05), am(0.28 * s, 0.5, 0.35), 0.08, 0.05, horn, "kopf")
        n.glied(am(0.28 * s, 0.5, 0.35), am(0.32 * s, 0.55, 0.8), 0.05, 0, horn, "kopf")
        n.glied(am(0.25 * s, 0, 0.1), am(0.45 * s, 0.05, 0.4), 0.05, 0, dunkel, "kopf", 4)
    r, ab = 0.45, 0.83 ** (9 / GLIEDER)
    for i in range(GLIEDER):
        a, b = SITZT_SCHWANZ[i:i + 2]
        n.glied(a, b, r, r * ab, haupt, f"schwanz_{i}", 6)
        n.kugel(b, mass(*[r * ab] * 3), haupt, f"schwanz_{i}", 3, 6)
        r *= ab
    ende = (SITZT_SCHWANZ[-1] - SITZT_SCHWANZ[-2]).normalized()
    n.kristall(SITZT_SCHWANZ[-1], V((0, 1, 0)).rotation_difference(ende).to_matrix() @ mass(1.6, 1, 0.4), 0.12, 0.05, 0.35, akzent, f"schwanz_{GLIEDER - 1}", 2.0)
    for s, seite in SEITEN:
        for vorn in (True, False):
            hueft, knie, fuss = bein(s, vorn)
            name = f"{'vorder' if vorn else 'hinter'}bein_{seite}"
            n.kugel(hueft + V((0, -0.05, 0 if vorn else 0.05)), mass(0.32, 0.45, 0.5) * (0.8 if vorn else 1), haupt, name, 3, 6)
            n.glied(hueft, knie, 0.24, 0.17, haupt, name, 6)
            n.kugel(knie, mass(0.17, 0.17, 0.17), haupt, name, 3, 6)
            n.glied(knie, fuss, 0.17, 0.13, haupt, name + "_unten", 6)
            for k in (-0.35, 0, 0.35):
                n.glied(fuss, fuss + V((math.sin(k) * 0.28, -0.05, -math.cos(k) * 0.3)), 0.06, 0, dunkel, name + "_fuss", 4)
        # Fluegel: Oberarm, Unterarm, vier Finger, Haut dazwischen (jede Ecke der Haut sitzt an dem Knochen, an dessen Gelenk sie liegt)
        sch, ell, hand, *finger = fluegel_offen(s)
        ober, unter = f"oberarm_{seite}", f"unterarm_{seite}"
        n.glied(sch, ell, 0.13, 0.1, dunkel, ober, 6)
        n.glied(ell, hand, 0.1, 0.07, dunkel, unter, 6)
        n.kugel(hand, mass(0.1, 0.1, 0.1), dunkel, unter, 2, 5)
        n.glied(hand, hand + V((0.05 * s, 0.25, -0.15)), 0.06, 0, dunkler(akzent, 0.2), unter, 4)
        for i, f in enumerate(finger):
            n.glied(hand, f, 0.05, 0.02, dunkel, f"finger_{i}_{seite}", 4)
        haut = misch(dunkler(haupt, 0.5), dunkler(akzent, 0.3), 0.25)
        rand = V((0.4 * s, 1.3, 0.7))
        kette = [(ell, ober)] + [(f, f"finger_{i}_{seite}") for i, f in enumerate(finger)] + [(rand, "rumpf")]
        for (a, ka), (b, kb2) in list(zip(kette, kette[1:]))[1:]:
            n.dreieck((hand, a, b), haut, (unter, ka, kb2), 0.3)
        n.dreieck((sch, ell, hand), haut, ("rumpf", ober, unter), 0.3)
        n.dreieck((sch, hand, rand), dunkler(haut, 0.1), ("rumpf", unter, "rumpf"), 0.3)
    return n


SEITEN = ((-1, "links"), (1, "rechts"))
_KIEFER_AB = SITZT_HALS[3] + dreh_x(0.25) @ V((0, -0.12, -0.3))
KIEFER = (_KIEFER_AB, _KIEFER_AB + dreh_x(0.25) @ dreh_x(-0.35) @ V((0, 0, -0.65)))


# ---------------- Skelett ----------------
def knochen():
    """Name -> (Anfang, Ende, Elternteil) in der Haltung des Netzes, Eltern zuerst"""
    k = {"rumpf": (V((0, 1.05, 0.9)), V((0, 1.05, -0.9)), None)}
    for i in range(3):
        k[f"hals_{i}"] = (*SITZT_HALS[i:i + 2], f"hals_{i - 1}" if i else "rumpf")
    k["kopf"] = (SITZT_HALS[3], SITZT_HALS[3] + dreh_x(0.25) @ V((0, 0, -1.05)), "hals_2")
    k["kiefer"] = (*KIEFER, "kopf")
    for i in range(GLIEDER):
        k[f"schwanz_{i}"] = (*SITZT_SCHWANZ[i:i + 2], f"schwanz_{i - 1}" if i else "rumpf")
    for s, seite in SEITEN:
        for vorn in (True, False):
            h, kn, f = bein(s, vorn)
            name = f"{'vorder' if vorn else 'hinter'}bein_{seite}"
            k[name] = (h, kn, "rumpf")
            k[name + "_unten"] = (kn, f, name)
            k[name + "_fuss"] = (f, f + V((0, -0.05, -0.3)), name + "_unten")
        sch, ell, hand, *finger = fluegel_offen(s)
        k[f"oberarm_{seite}"] = (sch, ell, "rumpf")
        k[f"unterarm_{seite}"] = (ell, hand, f"oberarm_{seite}")
        for i, f in enumerate(finger):
            k[f"finger_{i}_{seite}"] = (hand, f, f"unterarm_{seite}")
    return k


# ---------------- Bewegungen: Richtung jedes Knochens ----------------
def grund():
    return {n: (e - a).normalized() for n, (a, e, _) in KNOCHEN.items()}


def sitzen(ph):
    """Ruhig atmen: Hals und Fluegel heben sich ein wenig, die Schwanzspitze pendelt."""
    r = grund()
    atem = math.sin(ph)
    for i in range(3):
        r[f"hals_{i}"] = Matrix.Rotation(0.035 * math.sin(ph - 0.4 * i), 3, "X") @ r[f"hals_{i}"]
    for i in range(9, GLIEDER):
        r[f"schwanz_{i}"] = Matrix.Rotation(0.02 * (i - 8) * math.sin(ph - 0.25 * i), 3, "Y") @ r[f"schwanz_{i}"]
    for s, seite in SEITEN:
        auf = 0.03 * atem
        r[f"oberarm_{seite}"] = V(((0.42 + auf) * s, 0.95, 0.42)).normalized()
        r[f"unterarm_{seite}"] = V(((0.12 + auf) * s, 0.62, 0.78)).normalized()
        for i, (x, y, z) in enumerate(((0.16, -0.25, 1), (0.08, -0.62, 0.78), (0.0, -0.88, 0.48), (-0.08, -1, 0.14))):
            r[f"finger_{i}_{seite}"] = V(((x + auf) * s, y, z)).normalized()
    return r, V((0, 0, 0)), 0.02 * atem


def fliegen(ph, neigung, hub):
    """Fluegelschlag: der Oberarm fuehrt, Unterarm und Finger kommen spaeter nach; beim Heben zieht der Drache die Fluegel an."""
    r = grund()
    for s, seite in SEITEN:
        offen = fluegel_offen(s)
        ohne = [(offen[1] - offen[0], f"oberarm_{seite}", 1.0, 0.0), (offen[2] - offen[1], f"unterarm_{seite}", 1.2, 0.45)]
        ohne += [(offen[3 + i] - offen[2], f"finger_{i}_{seite}", 1.35 - 0.08 * i, 0.8 + 0.12 * i) for i in range(4)]
        for d, name, weit, spaet in ohne:
            p = ph - spaet
            heben = max(0.0, math.cos(p))
            nach_hinten = heben * (0.16 if name.startswith("oberarm") else 0.38)
            d = Matrix.Rotation(-nach_hinten * s, 3, "Y") @ d
            r[name] = (Matrix.Rotation((hub * weit * math.sin(p) - 0.05) * s, 3, "Z") @ d).normalized()
    ruhe = 0.05 * math.sin(ph + 0.6)
    for i, d in enumerate(((0, 0.42, -0.6), (0, 0.16, -0.62), (0, -0.06, -0.6))):
        r[f"hals_{i}"] = (dreh_x(ruhe * (1 - i * 0.7) - neigung * 0.4) @ V(d)).normalized()
    r["kopf"] = V((0, -0.1, -1)).normalized()
    r["kiefer"] = dreh_x(-0.32) @ r["kopf"]
    for i in range(GLIEDER):
        u = i / GLIEDER
        r[f"schwanz_{i}"] = V((0.3 * u * math.sin(ph * 0 + i * 0.42), -0.16 + 0.3 * u * math.sin(ph - 0.8 - i * 0.3), 1)).normalized()
    for s, seite in SEITEN:
        baumeln = 0.12 * math.sin(ph + 1.2)
        for name, richtungen in ((f"hinterbein_{seite}", ((0.12, -0.62, 0.55), (0.0, -0.35, 0.9), (0, -0.85, 0.35))),
                                 (f"vorderbein_{seite}", ((0.18, -0.75, 0.35), (-0.05, -0.35, -0.8), (0, -0.85, -0.3)))):
            for teil, d in zip(("", "_unten", "_fuss"), richtungen):
                r[name + teil] = (dreh_x(baumeln) @ V((d[0] * s, d[1], d[2]))).normalized()
    return r, V((0, -0.3 - 0.16 * math.sin(ph - 0.5), 0)), neigung


def fauchen(ph):
    """Angriff: der Kopf stoesst vor, das Maul geht weit auf. Gilt nur fuer Hals, Kopf und Kiefer."""
    r = grund()
    for i, d in enumerate(((0, 0.5, -0.6), (0, 0.18, -0.8), (0, -0.2, -0.8))):
        r[f"hals_{i}"] = V(d).normalized()
    r["kopf"] = V((0, -0.34, -1)).normalized()
    r["kiefer"] = dreh_x(-0.75 - 0.05 * math.sin(ph)) @ r["kopf"]
    return r, V((0, 0, 0)), 0.0


BEWEGUNGEN = {"sitzen": (4.0, sitzen), "schweben": (0.8, lambda p: fliegen(p, 0.12, 0.5)), "fliegen": (0.8, lambda p: fliegen(p, -0.1, 0.36)), "fauchen": (0.4, fauchen)}
KNOCHEN = knochen()


def lagen(haltung):
    """Lage jedes Knochens (Drehung und Ort in Godot-Achsen) aus den Richtungen"""
    richtung, weg, neigung = haltung
    aus = {}
    for name, (a, e, eltern) in KNOCHEN.items():
        if eltern is None:
            dreh = Quaternion((1, 0, 0), neigung)
            aus[name] = (dreh, a + weg)
            continue
        ed, eo = aus[eltern]
        ort = eo + ed @ (a - KNOCHEN[eltern][0])
        grad = (e - a).normalized()
        # Fluegel und Beine folgen dem Rumpf, ihre Richtung gilt im Rumpf
        soll = aus["rumpf"][0] @ richtung[name]
        kommt = ed @ grad
        aus[name] = (kommt.rotation_difference(soll) @ ed, ort)
    return aus


def bauen(name, haupt, akzent, ziel):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = BILDER
    n = netz(haupt, akzent)
    m = bpy.data.meshes.new("drache")
    m.from_pydata([nach_blender(p) for p in n.ecken], [], n.flaechen)
    farbe = m.color_attributes.new("Farbe", "FLOAT_COLOR", "CORNER")
    uv = m.uv_layers.new(name="LeuchtenGlanz")
    for i, (f, leucht, glanz) in enumerate(n.werte):
        for k in range(3):
            farbe.data[i * 3 + k].color = (*map(linear, f), 1)
            uv.data[i * 3 + k].uv = (leucht, 1 - glanz)
    m.color_attributes.active_color = farbe
    m.materials.append(bpy.data.materials.new("drache"))
    o = bpy.data.objects.new("drache", m)
    bpy.context.collection.objects.link(o)
    arm = bpy.data.armatures.new("skelett")
    skelett = bpy.data.objects.new("skelett", arm)
    bpy.context.collection.objects.link(skelett)
    bpy.context.view_layer.objects.active = skelett
    bpy.ops.object.mode_set(mode="EDIT")
    for k, (a, e, eltern) in KNOCHEN.items():
        b = arm.edit_bones.new(k)
        b.head, b.tail = nach_blender(a), nach_blender(e)
        if eltern:
            b.parent = arm.edit_bones[eltern]
    bpy.ops.object.mode_set(mode="POSE")
    o.parent = skelett
    o.modifiers.new("skelett", "ARMATURE").object = skelett
    for k in KNOCHEN:
        o.vertex_groups.new(name=k).add([i for i, w in enumerate(n.knochen) if w == k], 1.0, "REPLACE")
    # gleiche Ecken am gleichen Knochen zusammenfassen
    bm = bmesh.new()
    bm.from_mesh(m)
    lage = bm.verts.layers.deform.active
    gruppen = {}
    for v in bm.verts:
        gruppen.setdefault((tuple(v[lage].keys()), *(round(x, 4) for x in v.co)), []).append(v)
    bmesh.ops.weld_verts(bm, targetmap={w: g[0] for g in gruppen.values() for w in g[1:]})
    bm.to_mesh(m)
    bm.free()

    skelett.animation_data_create()
    nach = Matrix(((1, 0, 0), (0, 0, -1), (0, 1, 0)))   # Godot-Achsen -> Blender-Achsen
    for bewegung, (dauer, f) in BEWEGUNGEN.items():
        akt = bpy.data.actions.new(bewegung + "-loop")
        skelett.animation_data.action = akt
        bilder = round(dauer * BILDER)
        for bild in range(bilder + 1):
            welt = {}
            for k, (dreh, ort) in lagen(f(TAU * bild / bilder)).items():
                b = arm.bones[k]
                m3 = nach @ dreh.to_matrix() @ nach.transposed() @ b.matrix_local.to_3x3()
                welt[k] = Matrix.Translation(nach_blender(ort)) @ m3.to_4x4()
                if b.parent:
                    basis = (b.parent.matrix_local.inverted() @ b.matrix_local).inverted() @ (welt[b.parent.name].inverted() @ welt[k])
                else:
                    basis = b.matrix_local.inverted() @ welt[k]
                p = skelett.pose.bones[k]
                p.location, p.rotation_quaternion = basis.to_translation(), basis.to_quaternion()
                p.keyframe_insert("rotation_quaternion", frame=bild)
                if b.parent is None:
                    p.keyframe_insert("location", frame=bild)
        spur = skelett.animation_data.nla_tracks.new()
        spur.name = akt.name
        spur.strips.new(akt.name, 0, akt)
        skelett.animation_data.action = None
    bpy.ops.object.mode_set(mode="OBJECT")
    m.update()
    print(f"DRACHE {name} {len(m.polygons)} Dreiecke, {len(m.vertices)} Ecken, {len(KNOCHEN)} Knochen")
    bpy.ops.export_scene.gltf(filepath=f"{ziel}/drache_{name}.glb", export_format="GLB", export_animation_mode="NLA_TRACKS", export_force_sampling=True, export_materials="PLACEHOLDER",
                              export_vertex_color="ACTIVE", export_all_vertex_colors=False, export_optimize_animation_size=True, export_def_bones=False)


for drache, farben in DRACHEN.items():
    bauen(drache, *farben, sys.argv[sys.argv.index("--") + 1])
