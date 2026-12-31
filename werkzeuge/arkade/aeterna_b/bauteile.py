"""Bausteine der in Blender gebauten Figuren von "Die Drachen": Netz aus Dreiecken, Farben, Skelett und Ablage als .glb.

Alle Angaben in Godot-Achsen (y oben, Blick nach -z) und Metern. UV = (Leuchten, Glanz) fuer die Shader des Spiels.
"""
import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector

BILDER = 30
TAU = math.tau
V = Vector


def nach_blender(p):
    return V((p[0], -p[2], p[1]))


class Netz:
    """Sammelt Dreiecke; jede Ecke haengt an genau einem Knochen."""

    def __init__(self, deckung=1.0, verlauf=0.0):
        self.deckung, self.verlauf = deckung, verlauf   # verlauf: Flaechen nach oben heller, nach unten dunkler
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
            nn = -nn
        if leucht <= 0:
            farbe = tuple(min(k * (1 + self.verlauf * nn.normalized().y), 1) for k in farbe)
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

    # ---- wie form.gd: t = Lage (Matrix 4x4) des Teils
    def keil(self, t, p, unten, oben, h, farbe, knochen, dreh=None, leucht=0.0):
        """Koerper aus zwei verschieden grossen Vierecken, dazwischen Hoehe h"""
        k = lage(t, p, dreh)
        m = k @ V((0, h / 2, 0))
        quadrat = ((-0.5, -0.5), (0.5, -0.5), (0.5, 0.5), (-0.5, 0.5))
        u = [k @ V((x * unten[0], 0, z * unten[1])) for x, z in quadrat]
        o = [k @ V((x * oben[0], h, z * oben[1])) for x, z in quadrat]
        for i in range(4):
            j = (i + 1) % 4
            self.viereck(u[i], u[j], o[j], o[i], farbe, knochen, leucht, mitte=m)
        self.viereck(*o, farbe, knochen, leucht, mitte=m)
        self.viereck(*u, farbe, knochen, leucht, mitte=m)

    def kasten(self, t, p, gr, farbe, knochen, dreh=None, leucht=0.0):
        k = lage(t, p, dreh)
        self.keil(k, V((0, -gr[1] / 2, 0)), (gr[0], gr[2]), (gr[0], gr[2]), gr[1], farbe, knochen, None, leucht)

    def rohr(self, t, punkte, radien, farbe, knochen, seg=5, leucht=0.0, ende=None):
        """Rohr durch Punkte; knochen = einer fuer alle oder je Punkt einer (dann biegt es sich dazwischen). Radius 0 = Spitze."""
        punkte = [V(p) for p in punkte]
        n = len(punkte)
        je = [knochen] * n if isinstance(knochen, str) else knochen
        ringe, x = [], None
        for i in range(n):
            d = (punkte[min(i + 1, n - 1)] - punkte[max(i - 1, 0)]).normalized()
            x = d.cross(V((0, 1, 0)) if abs(d.y) < 0.9 else V((1, 0, 0))).normalized() if x is None else (x - d * x.dot(d)).normalized()
            z = x.cross(d)
            ringe.append([t @ (punkte[i] + (x * math.cos(TAU * k / seg) + z * math.sin(TAU * k / seg)) * radien[i]) for k in range(seg)])
        for i in range(n - 1):
            f = farbe if ende is None else misch(farbe, ende, i / max(n - 2, 1))
            m = t @ ((punkte[i] + punkte[i + 1]) / 2)
            a, b = ringe[i], ringe[i + 1]
            for k in range(seg):
                q = (k + 1) % seg
                if radien[i + 1] > 0:
                    self.dreieck((a[k], a[q], b[q]), f, (je[i], je[i], je[i + 1]), leucht, mitte=m)
                    self.dreieck((a[k], b[q], b[k]), f, (je[i], je[i + 1], je[i + 1]), leucht, mitte=m)
                else:
                    self.dreieck((a[k], a[q], t @ punkte[i + 1]), f, (je[i], je[i], je[i + 1]), leucht, mitte=m)

    def dorn(self, t, p, richtung, r, farbe, knochen, seg=4, leucht=0.0):
        self.rohr(t, [V(p), V(p) + V(richtung)], [r, 0.0], farbe, knochen, seg, leucht)

    def krallen(self, t, p, richtung, seite, r, farbe, knochen):
        for u in (-1, 0, 1):
            self.dorn(t, V(p) + V(seite) * u, V(richtung) + V(seite) * u * 0.5, r, farbe, knochen, 3)

    def zaehne(self, t, a, e, d, r, anzahl, farbe, knochen):
        for k in range(anzahl):
            self.dorn(t, V(a).lerp(V(e), (k + 0.5) / anzahl), V(d) * (1.0 if k % 2 == 0 else 0.7), r, farbe, knochen, 3)


def lage(t, p, dreh=None):
    return t @ Matrix.Translation(p) @ (dreh.to_4x4() if dreh else Matrix.Identity(4))


def dreh(achse, w):
    return Matrix.Rotation(w, 3, achse)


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


def ablegen(datei, n, knochen, bewegungen):
    """Netz, Skelett und Bewegungen als .glb. bewegungen: Name -> (Dauer in Sekunden, Funktion Phase -> Knochen -> (Drehung, Ort))"""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = BILDER
    m = bpy.data.meshes.new("figur")
    m.from_pydata([nach_blender(p) for p in n.ecken], [], n.flaechen)
    farbe = m.color_attributes.new("Farbe", "FLOAT_COLOR", "CORNER")
    uv = m.uv_layers.new(name="LeuchtenGlanz")
    for i, (f, leucht, glanz) in enumerate(n.werte):
        for k in range(3):
            farbe.data[i * 3 + k].color = (*map(linear, f), n.deckung)
            uv.data[i * 3 + k].uv = (leucht, 1 - glanz)
    m.color_attributes.active_color = farbe
    m.materials.append(bpy.data.materials.new("figur"))
    o = bpy.data.objects.new("figur", m)
    bpy.context.collection.objects.link(o)
    arm = bpy.data.armatures.new("skelett")
    skelett = bpy.data.objects.new("skelett", arm)
    bpy.context.collection.objects.link(skelett)
    bpy.context.view_layer.objects.active = skelett
    bpy.ops.object.mode_set(mode="EDIT")
    for k, (a, e, eltern) in knochen.items():
        b = arm.edit_bones.new(k)
        b.head, b.tail = nach_blender(a), nach_blender(e)
        if eltern:
            b.parent = arm.edit_bones[eltern]
    bpy.ops.object.mode_set(mode="POSE")
    o.parent = skelett
    o.modifiers.new("skelett", "ARMATURE").object = skelett
    for k in knochen:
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
    for bewegung, (dauer, f) in bewegungen.items():
        akt = bpy.data.actions.new(bewegung + "-loop")
        skelett.animation_data.action = akt
        bilder = round(dauer * BILDER)
        for bild in range(bilder + 1):
            welt = {}
            for k, (dreh, ort) in f(TAU * bild / bilder).items():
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
    print(f"FIGUR {os.path.basename(datei)} {len(m.polygons)} Dreiecke, {len(m.vertices)} Ecken, {len(knochen)} Knochen")
    bpy.ops.export_scene.gltf(filepath=datei, export_format="GLB", export_animation_mode="NLA_TRACKS", export_force_sampling=True, export_materials="PLACEHOLDER",
                              export_vertex_color="ACTIVE", export_all_vertex_colors=False, export_optimize_animation_size=True, export_def_bones=False)
