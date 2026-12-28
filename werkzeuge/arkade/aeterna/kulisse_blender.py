"""Weisung ARK-97/107: Baeume, Buesche, Felsen und Graeser der Kulisse, gebaut in Blender 5.2, ausgegeben als glTF.

  blender --background --factory-startup --python kulisse_blender.py -- <kulisse.glb>

Die Form traegt nur das Grobe, Blaetter und Stein kommen aus dem gemeinsamen Bild (bilder/kulisse.py). Materialname "schicht_<n>" = Nummer
des Stoffs dort; Farbe je Ecke = Modellfarbe (linear) mit eingerechnetem Schatten nach innen. backen.gd legt alles in modelle.res.
Achsen hier wie im Spiel gedacht (x, y hoch, z), umgerechnet wird beim Anlegen (Blender hat z oben).
"""
import math
import random
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector, noise

RINDE, FELS, HIRN, LAUB, NADEL, GRAS, BLUMEN, HOLZ, OHNE = 1, 8, 10, 11, 12, 13, 14, 2, 0
bpy.ops.wm.read_factory_settings(use_empty=True)


def linear(c):
    return tuple(v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c)


def material(n):
    return bpy.data.materials.get(f"schicht_{n}") or bpy.data.materials.new(f"schicht_{n}")


class Netz:
    def __init__(self):
        self.p, self.f, self.uv, self.c, self.n, self.m = [], [], [], [], [], []

    def flaeche(self, ecken, uv, farben, normalen, schicht):
        """Vieleck; Farben (sRGB) und Normalen je Ecke oder einmal fuer alle."""
        k = len(self.p)
        self.p += [tuple(e) for e in ecken]
        self.f.append(tuple(range(k, k + len(ecken))))
        self.uv += uv
        self.c += [linear(c) for c in (farben if isinstance(farben, list) else [farben] * len(ecken))]
        self.n += [tuple(Vector(n).normalized()) for n in (normalen if isinstance(normalen, list) else [normalen] * len(ecken))]
        self.m.append(schicht)

    def anlegen(self, name):
        um = lambda v: (v[0], -v[2], v[1])
        me = bpy.data.meshes.new(name)
        me.from_pydata([um(p) for p in self.p], [], self.f)
        arten = sorted(set(self.m))
        for a in arten:
            me.materials.append(material(a))
        for f, a in zip(me.polygons, self.m):
            f.material_index = arten.index(a)
        lage = me.uv_layers.new(name="UVMap")
        farbe = me.color_attributes.new("Farbe", "FLOAT_COLOR", "CORNER")
        for l in me.loops:
            lage.data[l.index].uv = self.uv[l.vertex_index]
            farbe.data[l.index].color = (*self.c[l.vertex_index], 1)
        me.color_attributes.active_color = farbe
        me.normals_split_custom_set_from_vertices([um(n) for n in self.n])
        o = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(o)
        print("BLENDER", name, "dreiecke", sum(len(f) - 2 for f in self.f))


def ast(b, von, nach, r0, r1, seg, farbe, schicht=RINDE, breit=1.0):
    """Runder Ast; die Rinde laeuft laengs."""
    von, nach = Vector(von), Vector(nach)
    y = (nach - von).normalized()
    x = y.cross(Vector((0, 0, 1)) if abs(y.z) < 0.9 else Vector((1, 0, 0))).normalized()
    z = x.cross(y)
    lang = (nach - von).length
    for i in range(seg):
        w = [2 * math.pi * k / seg for k in (i, i + 1)]
        r = [x * math.cos(k) + z * math.sin(k) for k in w]
        u = [breit * k / seg for k in (i, i + 1)]
        b.flaeche([von + r[0] * r0, von + r[1] * r0, nach + r[1] * r1, nach + r[0] * r1],
                  [(u[0], 0), (u[1], 0), (u[1], lang * 0.7), (u[0], lang * 0.7)], farbe, [r[0], r[1], r[1], r[0]], schicht)


def ton(c, f):
    return tuple(max(0.0, min(1.0, v * f)) for v in c)


def bueschel(b, mitte, richtung, breite, rng, farbe, krone, hell, schicht=LAUB):
    """Eine Bildtafel mit Laub. Im Modell fast ein Punkt; das Spiel spannt sie zur Kamera hin auf (AeKulisse.StoffVertex).
    Breite und Drehung stehen als ganze Zahlen in der Bildlage. Die Normalen zeigen von der Kronenmitte weg, so wirkt die Krone rund."""
    d = Vector(richtung).normalized()
    q = d.cross(Vector((0, 1, 0)) if abs(d.y) < 0.95 else Vector((1, 0, 0))).normalized()
    h = q.cross(d)
    q, h = (Matrix.Rotation(rng.uniform(0, 2 * math.pi), 3, d) @ v for v in (q, h))
    g = breite / 2
    e = [mitte + q * (sx * g) + h * (sy * g) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    n = [(p - krone) + Vector((0, 0.35, 0)) for p in e]
    f = [ton(farbe, hell * (0.8 + 0.2 * max(-1, min(1, (p - krone).y)))) for p in e]
    k, w = round(breite / 0.02), rng.randrange(9)
    e = [mitte + (p - mitte) * 0.02 for p in e]
    b.flaeche(e, [(k + u, w + v) for u, v in ((0.004, 0.004), (0.996, 0.004), (0.996, 0.996), (0.004, 0.996))], f, n, schicht)


def kern(b, m, r, farbe, krone, schicht=LAUB):
    """Dunkler, dichter Kern hinter den Blattafeln (20 Dreiecke), damit man nicht durch die Krone sieht."""
    t = (1 + math.sqrt(5)) / 2
    p = [Vector(v).normalized() for v in ((-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t), (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1))]
    for f in ((0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8),
              (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)):
        e = [m + Vector((p[i].x * r[0], p[i].y * r[1], p[i].z * r[2])) for i in f]
        b.flaeche(e, [(0.36, 0.36), (0.64, 0.36), (0.5, 0.62)], [ton(farbe, 0.62 + 0.2 * p[i].y) for i in f], [v - krone for v in e], schicht)


def kippen(d, rng):
    """Tafeln liegen nicht glatt auf der Krone, sonst sieht man Schalen statt Laub."""
    return (d + Vector((rng.uniform(-0.6, 0.6), rng.uniform(-0.1, 0.6), rng.uniform(-0.6, 0.6)))).normalized()


def laubbaum(fern=False):
    """fern: weit herausgezoomt stehen alle Baeume zugleich im Bild; gleicher Umriss aus weniger, dafuer groesseren Tafeln (AeBild.FernAb)."""
    b, rng = Netz(), random.Random(5)
    rinde, blatt = (0.40, 0.30, 0.21), (0.20, 0.36, 0.12)
    ast(b, (0, -0.15, 0), (0.05, 1.5, 0), 0.23, 0.14, 4 if fern else 7, rinde)
    if not fern:
        ast(b, (0.03, 1.0, 0), (0.65, 1.95, 0.2), 0.09, 0.05, 4, rinde, breit=0.5)
        ast(b, (0.03, 1.15, 0), (-0.5, 2.0, -0.3), 0.08, 0.05, 4, rinde, breit=0.5)
    krone = Vector((0.03, 2.2, 0))
    if fern:
        kern(b, krone + Vector((0, 0.15, 0)), (1.0, 0.85, 0.95), blatt, krone)
    # gleiche fuenf Ballen wie das alte Modell (Umriss bleibt), jetzt aus Laub
    for x, y, z, r, h in ((0.05, 2.75, 0.0, 0.95, 1.12), (0.7, 2.3, 0.25, 0.72, 0.96), (-0.6, 2.35, -0.35, 0.75, 1.0), (-0.15, 2.2, 0.65, 0.68, 0.92), (0.3, 2.35, -0.65, 0.66, 1.03)):
        m = Vector((x, y, z))
        if not fern:
            kern(b, m, (r * 0.74, r * 0.62, r * 0.74), blatt, krone)
        n = 8 if fern else 17
        for k in range(n):
            # gleichmaessig verteilt, nur nach oben und zur Seite; nach unten sieht die Kamera nie
            hy = 1 - (k + 0.5) / n * 1.35
            w = k * 2.39996 + x * 5
            d = Vector((math.cos(w) * math.sqrt(max(0, 1 - hy * hy)), hy, math.sin(w) * math.sqrt(max(0, 1 - hy * hy))))
            innen = (d.dot((m - krone).normalized()) if (m - krone).length > 0.1 else d.y) < -0.35
            if innen:
                continue
            bueschel(b, m + Vector((d.x * r * 0.8, d.y * r * 0.68, d.z * r * 0.8)), kippen(d, rng), r * rng.uniform(0.95, 1.25) * (1.3 if fern else 1), rng, blatt, krone, h * rng.uniform(0.82, 1.16))
    b.anlegen("baum0_fern" if fern else "baum0")


def nadelbaum(fern=False):
    b, rng = Netz(), random.Random(9)
    rinde, nadel = (0.34, 0.25, 0.19), (0.15, 0.31, 0.15)
    ast(b, (0, -0.15, 0), (0, 3.9, 0), 0.2, 0.03, 4 if fern else 6, rinde)
    stufen = 5 if fern else 6
    for l in range(stufen):
        t = l / (stufen - 1)
        y, r = 0.95 + 2.75 * t, 1.42 * (1 - t) ** 0.8 + 0.3
        n = (7 if l < 2 else 6 if l < 4 else 4) if fern else 8 if l < 3 else 6 if l < 5 else 5
        for k in range(n):
            w = 2 * math.pi * (k + 0.5 * (l % 2)) / n + rng.uniform(-0.12, 0.12)
            d, q = Vector((math.cos(w), 0, math.sin(w))), Vector((-math.sin(w), 0, math.cos(w)))
            rr = r * rng.uniform(0.9, 1.05)
            br = rr * (0.56 if fern else 0.48) + 0.1
            hang = 0.22 + 0.25 * (1 - t)
            p = [Vector((0, y + 0.3, 0)), d * (rr * 0.55) + Vector((0, y + 0.18, 0)), d * rr + Vector((0, y - hang, 0))]
            hell = rng.uniform(0.9, 1.1) * (0.85 + 0.35 * t)
            if fern:  # ein Stueck je Zweig statt zwei
                del p[1]
            for i in range(len(p) - 1):
                e = [p[i] - q * br, p[i] + q * br, p[i + 1] + q * br, p[i + 1] - q * br]
                # Seiten haengen etwas, dadurch ein Dach statt eines Bretts
                e = [v - Vector((0, 0.1, 0)) for v in e]
                m0, m1 = p[i] + Vector((0, 0.05, 0)), p[i + 1] + Vector((0, 0.05, 0))
                u0, u1 = i / (len(p) - 1), (i + 1) / (len(p) - 1)
                f0, f1 = ton(nadel, hell * (0.45 + 0.7 * u0)), ton(nadel, hell * (0.45 + 0.7 * u1))
                na, nb = d * 0.7 + Vector((0, 0.8, 0)) - q * 0.4, d * 0.7 + Vector((0, 0.8, 0)) + q * 0.4
                nm = d * 0.7 + Vector((0, 0.9, 0))
                b.flaeche([e[0], m0, m1, e[3]], [(u0, 0), (u0, 0.5), (u1, 0.5), (u1, 0)], [f0, f0, f1, f1], [na, nm, nm, na], NADEL)
                b.flaeche([m0, e[1], e[2], m1], [(u0, 0.5), (u0, 1), (u1, 1), (u1, 0.5)], [f0, f0, f1, f1], [nm, nb, nb, nm], NADEL)
    # dunkler Kegel innen
    ecken = 5 if fern else 7
    for i in range(ecken):
        w = [2 * math.pi * k / ecken for k in (i, i + 1)]
        r = [Vector((math.cos(k), 0.4, math.sin(k))) for k in w]
        b.flaeche([Vector((r[0].x * 0.72, 0.95, r[0].z * 0.72)), Vector((r[1].x * 0.72, 0.95, r[1].z * 0.72)), (0, 3.7, 0)], [(0, 0), (1, 0), (0.5, 3)], ton(nadel, 0.4), [r[0], r[1], (0, 1, 0)], OHNE)
    b.anlegen("baum1_fern" if fern else "baum1")


def stumpf():
    b = Netz()
    rinde = (0.40, 0.30, 0.21)
    ast(b, (0, -0.1, 0), (0, 0.42, 0), 0.27, 0.2, 9, rinde)
    p = [Vector((math.cos(2 * math.pi * k / 9) * 0.2, 0.42, math.sin(2 * math.pi * k / 9) * 0.2)) for k in range(9)]
    b.flaeche(p[::-1], [(0.5 + v.x * 2.3, 0.5 + v.z * 2.3) for v in p[::-1]], (0.76, 0.6, 0.41), (0, 1, 0), HIRN)
    b.anlegen("stumpf")


def busch(beeren):
    b, rng = Netz(), random.Random(3)
    blatt, krone = (0.25, 0.40, 0.14), Vector((0.1, 0.1, 0.05))
    for m, r in ((Vector((0, 0.42, 0)), Vector((0.72, 0.5, 0.68))), (Vector((0.45, 0.33, 0.2)), Vector((0.46, 0.36, 0.46)))):
        kern(b, m, r * 0.72, blatt, krone)
        n = 16 if r.x > 0.6 else 8
        for k in range(n):
            hy = 1 - (k + 0.5) / n * 1.05
            w = k * 2.39996
            d = Vector((math.cos(w) * math.sqrt(1 - hy * hy), hy, math.sin(w) * math.sqrt(1 - hy * hy)))
            bueschel(b, m + Vector((d.x * r.x, d.y * r.y, d.z * r.z)) * 0.8, kippen(d, rng), r.x * rng.uniform(0.85, 1.1), rng, blatt, krone, rng.uniform(0.9, 1.15))
    if beeren:
        for k in range(9):
            w = 2 * math.pi * k / 9
            m = Vector((math.cos(w) * 0.6, 0.55 + 0.17 * math.sin(k * 2.0), math.sin(w) * 0.55))
            r = 0.075
            s = [m + Vector(v) * r for v in ((1, 0, 0), (0, 0, 1), (-1, 0, 0), (0, 0, -1))]
            for i in range(4):
                for sp in (1, -1):
                    e = [s[i], s[(i + 1) % 4], m + Vector((0, r * sp, 0))]
                    b.flaeche(e, [(0, 0)] * 3, (0.78, 0.09, 0.2), [v - m for v in e], OHNE)
    b.anlegen("busch_beeren" if beeren else "busch")


def fels(name, saat, groesse, farbe, ziel):
    """Kugel mit Rauschen verformt, Kanten abgeflacht, dann auf wenige Dreiecke vereinfacht; Mass wie das alte Modell."""
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, radius=1)
    o = bpy.context.object
    me = o.data
    rng = random.Random(saat)
    schnitte = [(Vector((rng.gauss(0, 1), rng.gauss(0.15, 0.8), rng.gauss(0, 1))).normalized(), rng.uniform(0.62, 0.85)) for _ in range(11)]
    for v in me.vertices:
        p = v.co.copy()
        p *= 1 + 0.22 * noise.noise(p * 1.3 + Vector((saat, 0, 0)))
        for n, d in schnitte:  # Bruchflaechen
            ueber = p.dot(n) - d
            if ueber > 0:
                p -= n * ueber * 0.93
        v.co = p * (1 + 0.05 * noise.noise(p * 5))
    d = o.modifiers.new("weniger", "DECIMATE")
    d.ratio = ziel / len(me.polygons)
    me = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    me.calc_loop_triangles()
    # hier ist y schon als "hoch" gelesen
    alle = np.array([v.co[:] for v in me.vertices])
    lo, hi = alle.min(0), alle.max(0)
    um = lambda v: Vector([groesse[0][i] + (v[i] - lo[i]) / (hi[i] - lo[i]) * groesse[1][i] for i in range(3)])
    b = Netz()
    for t in me.loop_triangles:
        e = [um(me.vertices[i].co) for i in t.vertices]
        n = (e[1] - e[0]).cross(e[2] - e[0]).normalized()
        a = max(range(3), key=lambda i: abs(n[i]))
        uv = [tuple(p[i] / 1.9 for i in range(3) if i != a) for p in e]
        weich = [(me.vertices[i].normal * 0.45 + n).normalized() for i in t.vertices]
        b.flaeche(e, uv, [ton(farbe, 0.62 + 0.46 * min(1, max(0, (p.y - groesse[0][1]) / groesse[1][1]))) for p in e], weich, FELS)
    bpy.data.objects.remove(o)
    b.anlegen(name)


def halme(name, schicht, breite, hoehe, farbe, tafeln, neigung):
    b = Netz()
    for k in range(tafeln):
        w = math.pi * k / tafeln + 0.3
        q, d = Vector((math.cos(w), 0, math.sin(w))) * breite / 2, Vector((-math.sin(w), 0, math.cos(w))) * neigung
        o = Vector((0, hoehe, 0)) + d
        b.flaeche([-q, q, q + o, -q + o], [(0, 0.01), (1, 0.01), (1, 1), (0, 1)], [ton(farbe, 0.75)] * 2 + [ton(farbe, 1.12)] * 2, (0, 1, 0), schicht)
    b.anlegen(name)


for weit in (False, True):
    laubbaum(weit)
    nadelbaum(weit)
stumpf()
busch(False)
busch(True)
grau = (0.52, 0.52, 0.48)
fels("fels", 3, ((-0.917, -0.574, -0.840), (1.833, 1.647, 1.680)), grau, 70)
fels("fels_ufer", 11, ((-1.206, -0.612, -0.993), (2.412, 1.874, 1.986)), (0.47, 0.48, 0.44), 64)
halme("gras", GRAS, 0.85, 0.5, (0.235, 0.33, 0.115), 3, 0.08)
halme("blumen", BLUMEN, 0.7, 0.5, (0.36, 0.38, 0.30), 2, 0.75)
bpy.ops.export_scene.gltf(filepath=sys.argv[sys.argv.index("--") + 1], export_format="GLB", export_yup=True, export_vertex_color="ACTIVE",
                          export_all_vertex_colors=False, export_materials="EXPORT", export_animations=False)
