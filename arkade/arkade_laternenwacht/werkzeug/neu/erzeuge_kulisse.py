# Laternenwacht, Weisung ARK-104/107: Kulisse als Bilder statt Dreiecke.
#   blender -b --factory-startup -P erzeuge_kulisse.py -- <ordner mit Poly-Haven-Modellen (glTF 1k)> <ordner grafik/wacht> <zielordner> [nur diese Stuecke ...]
# Baut jedes Stueck als feines Modell (CC0-Modelle von Poly Haven, dazu gerechnete Formen mit den Steinbildern des Spiels), rechnet es mit gleichmaessigem
# Licht ab und legt Farbe, Umriss und Oberflaechenrichtung als Bild ab. Die Spielkamera sieht immer aus derselben Richtung: "schraege" Stuecke werden darum
# genau aus ihr aufgenommen und auf ihre Ebene zurueckgerechnet. So stimmen Tiefe und Verdeckung (Nische, Gang), obwohl es im Spiel nur zwei Dreiecke sind.
# Masse in Metern: u laengs der Mauer, v hoch, t aus der Mauer heraus. Blender: x = u, z = v, y = -t.
# packe_kulisse.py setzt die Stuecke danach zu den Bildstapeln des Spiels zusammen.
import bpy, bmesh, sys, os, math, random, json
import numpy as np
from mathutils import Vector, Matrix, Euler

ARG = sys.argv[sys.argv.index('--') + 1:]
MODELLE, GRAFIK, ZIEL, NUR = ARG[0], ARG[1], ARG[2], ARG[3:]
FEIN = 256                     # Bildpunkte je Meter im fertigen Stueck
NEIGUNG, DREHUNG = math.radians(46), math.radians(45)   # wie WachtBild.Neigung/Drehung
ZUR = np.array([math.sin(DREHUNG) * math.cos(NEIGUNG), math.sin(NEIGUNG), math.cos(DREHUNG) * math.cos(NEIGUNG)])
RECHTS = np.array([math.cos(DREHUNG), 0, -math.sin(DREHUNG)])
HOCH = np.cross(ZUR, RECHTS)
B = lambda u, v, t=0.0: Vector((u, -t, v))
S = None

# ---------- Szene ----------

def leer():
    global S
    bpy.ops.wm.read_factory_settings(use_empty=True)
    S = bpy.context.scene
    w = bpy.data.worlds.new('w'); S.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1)
    r = S.render; r.engine = 'CYCLES'; r.film_transparent = True; r.image_settings.file_format = 'OPEN_EXR'; r.image_settings.color_depth = '32'; r.image_settings.color_mode = 'RGBA'
    S.cycles.device = 'CPU'; S.cycles.samples = 48; S.cycles.use_denoising = True; S.cycles.max_bounces = 3; S.cycles.transparent_max_bounces = 16; S.cycles.film_transparent_glass = False
    S.view_settings.view_transform = 'Raw'

def stoff(name, bild=None, farbe=(1, 1, 1), mass=0.25, richtung=None, leuchtet=None, holdout=False, kasten=True):
    m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
    aus = n.new('ShaderNodeOutputMaterial')
    if holdout: l.new(n.new('ShaderNodeHoldout').outputs[0], aus.inputs[0]); return m
    if leuchtet:
        e = n.new('ShaderNodeEmission'); e.inputs[0].default_value = (*farbe, 1); e.inputs[1].default_value = leuchtet; l.new(e.outputs[0], aus.inputs[0]); m['glut'] = 1; return m
    d = n.new('ShaderNodeBsdfDiffuse'); d.inputs[0].default_value = (*farbe, 1); l.new(d.outputs[0], aus.inputs[0])
    if bild:
        ort = n.new('ShaderNodeTexCoord'); ab = n.new('ShaderNodeMapping'); ab.inputs['Scale'].default_value = (mass,) * 3; l.new(ort.outputs['Object'], ab.inputs[0])
        def tex(datei, roh):
            t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(datei, check_existing=True); t.projection = 'BOX'; t.projection_blend = 0.05
            if roh: t.image.colorspace_settings.name = 'Non-Color'
            l.new(ab.outputs[0], t.inputs[0]); return t
        mal = n.new('ShaderNodeMix'); mal.data_type = 'RGBA'; mal.blend_type = 'MULTIPLY'; mal.inputs[0].default_value = 1; mal.inputs[7].default_value = (*farbe, 1)
        l.new(tex(bild, False).outputs[0], mal.inputs[6]); l.new(mal.outputs[2], d.inputs[0])
        # Rillen des Steinbilds als Hoehe: seine Helligkeit
        g = n.new('ShaderNodeRGBToBW'); bu = n.new('ShaderNodeBump'); bu.inputs['Strength'].default_value = 0.5; bu.inputs['Distance'].default_value = 0.03
        l.new(tex(bild, False).outputs[0], g.inputs[0]); l.new(g.outputs[0], bu.inputs['Height']); l.new(bu.outputs[0], d.inputs['Normal'])
    return m

def mauerstoff(f=(1, 1, 1)): return stoff('mauer', GRAFIK + '/mauer.png', f, 0.25)
def rahmenstoff(f=(1, 1, 1)): return stoff('rahmen', GRAFIK + '/rahmen.png', f, 0.6)
def deckel(): return stoff('weg', holdout=True)

def netz(name, ecken, flaechen, m, glatt=False):
    d = bpy.data.meshes.new(name); d.from_pydata([tuple(e) for e in ecken], [], flaechen); d.materials.append(m)
    if glatt: d.shade_smooth()
    o = bpy.data.objects.new(name, d); S.collection.objects.link(o); return o

def kasten(von, bis, m, fase=0.012, dreh=None, schief=0, g=random):
    (a, b, c), (d, e, f) = von, bis
    mitte = B((a + d) / 2, (b + e) / 2, (c + f) / 2); h = ((d - a) / 2, (f - c) / 2, (e - b) / 2)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=2)
    for v in bm.verts:
        v.co = Vector((v.co.x * h[0], v.co.y * h[1], v.co.z * h[2])) + Vector([(g.random() - .5) * 2 * schief * k for k in h])
    if fase: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(fase, min(h) * .6), segments=2, affect='EDGES')
    d_ = bpy.data.meshes.new('kasten'); bm.to_mesh(d_); bm.free(); d_.materials.append(m)
    o = bpy.data.objects.new('kasten', d_); o.location = mitte
    if dreh: o.rotation_euler = dreh
    S.collection.objects.link(o); return o

def holen(name, hoehe=None, breite=None, dreh=(0, 0, 0), ort=(0, 0, 0), farbe=None, grau=0.0, nur=None, fuss=True, gamma=1.0, schnitte=()):
    """Poly-Haven-Modell: drehen, auf Hoehe/Breite bringen, mit der Mitte des Fusses an ort (u, v, t) stellen; alles matt (das Licht kommt im Spiel).
    schnitte: (Punkt, Richtung) in den Massen des Modells, dort faellt alles in der Richtung weg (Sockelbrett, Schleppe), bevor gedreht und gemessen wird."""
    vor = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{MODELLE}/{name}/{name}.gltf')
    neu = [o for o in bpy.data.objects if o not in vor]; bpy.context.view_layer.update()
    netze = [o for o in neu if o.type == 'MESH']
    if nur is not None: netze = [sorted(netze, key=lambda o: o.name)[i] for i in nur]
    halt = bpy.data.objects.new(name, None); S.collection.objects.link(halt)
    for o in netze:
        w = o.matrix_world.copy(); o.parent = halt; o.matrix_parent_inverse = Matrix(); o.matrix_basis = w
        for s in o.material_slots: matt(s.material, farbe, grau, gamma)
    for o in neu:
        if o not in netze: bpy.data.objects.remove(o)
    if schnitte: bpy.context.view_layer.update(); wegschneiden(halt, schnitte)
    halt.rotation_euler = Euler([math.radians(x) for x in dreh]); bpy.context.view_layer.update()
    e = np.array([tuple(o.matrix_world @ v.co) for o in netze for i in range(0, len(o.data.vertices), max(1, len(o.data.vertices) // 4000)) for v in (o.data.vertices[i],)]); lo, hi = e.min(0), e.max(0)
    k = hoehe / (hi[2] - lo[2]) if hoehe else breite / (hi[0] - lo[0]) if breite else 1
    m = np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2] if fuss else (lo[2] + hi[2]) / 2]) * k
    halt.scale = (k,) * 3; halt.location = B(*ort) - Vector(m); return halt

def wegschneiden(halt, ebenen):
    for o in [k for k in halt.children_recursive if k.type == 'MESH']:
        m = o.matrix_world; zu = m.inverted(); bm = bmesh.new(); bm.from_mesh(o.data)
        for punkt, nach in ebenen:
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=zu @ Vector(punkt), plane_no=(m.to_3x3().transposed() @ Vector(nach)).normalized(), clear_outer=True)
        bm.to_mesh(o.data); bm.free()

def beschneiden(halt, u, v, t, breit, tief, ab=-9):
    """Alles weg, was weiter als breit/2 und tief/2 von der Achse (u, t) steht oder tiefer als ab (die breite Bodenplatte einer Statue)."""
    bpy.context.view_layer.update()
    wegschneiden(halt, ((B(u - breit / 2, v, t), (-1, 0, 0)), (B(u + breit / 2, v, t), (1, 0, 0)), (B(u, v, t + tief / 2), (0, -1, 0)), (B(u, v, t - tief / 2), (0, 1, 0)), (B(u, ab, t), (0, 0, -1))))

def matt(m, farbe, grau, gamma):
    if m is None or m.get('matt'): return
    m['matt'] = 1; n, l = m.node_tree.nodes, m.node_tree.links
    p = next((x for x in n if x.type == 'BSDF_PRINCIPLED'), None)
    if p is None: return
    for feld in ('Metallic', 'Specular IOR Level'):
        for k in list(p.inputs[feld].links): l.remove(k)
        p.inputs[feld].default_value = 0
    for k in list(p.inputs['Roughness'].links): l.remove(k)
    p.inputs['Roughness'].default_value = 1
    q = p.inputs['Base Color']; von = q.links[0].from_socket if q.links else None
    if (farbe or grau or gamma != 1) and von:
        h = n.new('ShaderNodeHueSaturation'); h.inputs['Saturation'].default_value = 1 - grau; l.new(von, h.inputs['Color'])
        ga = n.new('ShaderNodeGamma'); ga.inputs[1].default_value = gamma; l.new(h.outputs[0], ga.inputs[0])
        x = n.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; x.inputs[7].default_value = (*(farbe or (1, 1, 1)), 1)
        l.new(ga.outputs[0], x.inputs[6]); l.new(x.outputs[2], q)

# ---------- Aufnahme ----------

def aufnehmen(name, breit, hoch, schraeg=True, tiefenschwarz=None, fein=FEIN, frei=False):
    """Rechteck u 0..breit, v 0..hoch in der Ebene t = 0. Schreibt <name>.npz: farbe (Lichtwerte), deckung, richtung (u, v, t), glut.
    frei: ein Stueck mitten im Raum; seine Ebene steht quer zur Kamera (u = im Bild nach rechts), sonst laegen Nord- und Westwand schraeg dazu."""
    zur, rechts, auf = (ZUR, RECHTS, HOCH) if schraeg else (np.array([0, 0, 1.]), np.array([1., 0, 0]), np.array([0, 1., 0]))
    if frei: zur, rechts, auf = np.array([0, math.sin(NEIGUNG), math.cos(NEIGUNG)]), np.array([1., 0, 0]), np.array([0, math.cos(NEIGUNG), -math.sin(NEIGUNG)])
    bw = lambda a: Vector((a[0], -a[2], a[1]))
    mitte = np.array([breit / 2, hoch / 2, 0])
    ecken = [np.array([u, v, 0.]) - mitte for u in (0, breit) for v in (0, hoch)]
    halb = max(max(abs(e @ rechts) for e in ecken), max(abs(e @ auf) for e in ecken)) * 1.02
    px = int(math.ceil(2 * halb * fein * (1.35 if schraeg else 1)))
    c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = 2 * halb; c.clip_end = 60
    k = bpy.data.objects.new('c', c); S.collection.objects.link(k); S.camera = k
    k.matrix_world = Matrix.Translation(B(*mitte) + bw(zur) * 20) @ Matrix((bw(rechts), bw(auf), bw(zur))).transposed().to_4x4()
    S.render.resolution_x = S.render.resolution_y = px
    v = S.view_layers[0]; v.use_pass_normal = True; v.use_pass_position = True; v.use_pass_emit = True
    try: S.render.image_settings.media_type = 'MULTI_LAYER_IMAGE'
    except Exception: pass
    S.render.image_settings.file_format = 'OPEN_EXR_MULTILAYER'
    datei = f'{ZIEL}/{name}.exr'; S.render.filepath = datei; bpy.ops.render.render(write_still=True)
    json.dump(dict(breit=breit, hoch=hoch, fein=fein, px=px, halb=halb, rechts=list(rechts), auf=list(auf), tief=tiefenschwarz), open(f'{ZIEL}/{name}.json', 'w'))
    print('STUECK', name, px, flush=True)

# ---------- Formen ----------

def bogen(breit, hoch, teile=14):
    """Spitzbogen wie WachtHalle.Bogenhoehe: Punkte von links unten ueber die Spitze nach rechts unten, Mitte u = 0."""
    def h(x):
        a = min(1, abs(x) / (breit / 2)); an = hoch - breit * .85
        return an + (hoch - an) * math.sqrt(max(0, 1 - ((a + .35) / 1.35) ** 2)) / math.sqrt(1 - (.35 / 1.35) ** 2)
    xs = [breit / 2 * math.sin(math.pi / 2 * (i / teile - 1)) for i in range(2 * teile + 1)]
    return [(-breit / 2, 0)] + [(x, h(x)) for x in xs] + [(breit / 2, 0)]

def rand_nach_aussen(p, d):
    aus = []
    for i, (x, y) in enumerate(p):
        a, b = p[max(0, i - 1)], p[min(len(p) - 1, i + 1)]; l = math.hypot(b[0] - a[0], b[1] - a[1]) or 1
        n = (-(b[1] - a[1]) / l, (b[0] - a[0]) / l)
        aus.append((x - d, y) if i == 0 else (x + d, y) if i == len(p) - 1 else (x + n[0] * d, y + n[1] * d))
    return aus

def leibung(p, u0, v0, t0, t1, m):
    e = [B(u0 + x, v0 + y, t) for x, y in p for t in (t0, t1)]
    return netz('leibung', e, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(len(p) - 1)], m)

def band(p, q, u0, v0, t, m):
    e = [B(u0 + x, v0 + y, t) for a, b in zip(p, q) for x, y in (a, b)]
    return netz('band', e, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(len(p) - 1)], m)

def steinbogen(p, u0, v0, dick, vor, tief, m, lang=0.30):
    """Rahmen aus einzelnen Keilsteinen laengs der Linie p."""
    s = [0]
    for a, b in zip(p, p[1:]): s.append(s[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    n = max(3, round(s[-1] / lang)); f = rand_nach_aussen(p, dick)
    def bei(l, w):
        i = min(len(p) - 2, max(0, np.searchsorted(s, w, side='right') - 1)); k = (w - s[i]) / max(1e-6, s[i + 1] - s[i]); return (l[i][0] + (l[i + 1][0] - l[i][0]) * k, l[i][1] + (l[i + 1][1] - l[i][1]) * k)
    for i in range(n):
        a, b = s[-1] * i / n + .006, s[-1] * (i + 1) / n - .006; st = [a + (b - a) * k / 3 for k in range(4)]; vo = vor + random.uniform(-.012, .012)
        rund = [bei(p, w) for w in st] + [bei(f, w) for w in reversed(st)]
        bm = bmesh.new(); vs = [bm.verts.new(B(u0 + x, v0 + y, vo)) for x, y in rund]; fl = bm.faces.new(vs)
        r = bmesh.ops.extrude_face_region(bm, geom=[fl]); bmesh.ops.translate(bm, verts=[x for x in r['geom'] if isinstance(x, bmesh.types.BMVert)], vec=(0, vo - tief, 0))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bmesh.ops.bevel(bm, geom=[k for k in bm.edges if len(k.link_faces) == 2 and k.calc_face_angle(0) > .6], offset=.014, segments=2, affect='EDGES')
        d = bpy.data.meshes.new('stein'); bm.to_mesh(d); bm.free(); d.materials.append(m); S.collection.objects.link(bpy.data.objects.new('stein', d))

def mauer_mit_loch(p, u0, v0, weit=3.0):
    """Verdeckt alles hinter der Mauer ausserhalb der Oeffnung p, ohne selbst im Bild zu sein."""
    m = deckel(); oben = [B(u0 + x, v0 + y, 0) for x, y in p]; auss = [B(u0 + x, 9, 0) for x, _ in p]; n = len(p)
    netz('loch', oben + auss, [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)], m)
    l, r = p[0][0], p[-1][0]
    for a, b in ((-weit - 3, l), (r, weit + 3)): netz('seite', [B(u0 + a, -5, 0), B(u0 + b, -5, 0), B(u0 + b, 9, 0), B(u0 + a, 9, 0)], [(0, 1, 2, 3)], m)
    netz('unten', [B(u0 - 9, -5, 0), B(u0 + 9, -5, 0), B(u0 + 9, v0, 0), B(u0 - 9, v0, 0)], [(0, 1, 2, 3)], m)

def nische(u0, v0, breit, hoch, tief, m_rahmen, m_innen, dick=.15, vor=.08):
    p = bogen(breit, hoch); mauer_mit_loch(p, u0, v0)
    # halbrund ausgehoehlt
    n, ringe = len(p), 9; e = []
    for k in range(ringe):
        w = math.pi / 2 * k / (ringe - 1)
        for x, y in p: e.append(B(u0 + x * math.cos(w * .98), v0 + y - (hoch * .12 * math.sin(w) * (y / hoch)), -tief * math.sin(w)))
    f = [(k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i) for k in range(ringe - 1) for i in range(n - 1)]
    o = netz('hoehlung', e, f, m_innen, True)
    netz('grund', [B(u0 - breit / 2, v0 + .004, .09), B(u0 + breit / 2, v0 + .004, .09), B(u0 + breit / 2, v0 + .004, -tief), B(u0 - breit / 2, v0 + .004, -tief)], [(0, 1, 2, 3)], m_rahmen)
    steinbogen(p, u0, v0, dick, vor, -.01, m_rahmen)
    kasten((u0 - breit / 2 - dick - .06, v0 - .14, -.05), (u0 + breit / 2 + dick + .06, v0, vor + .07), m_rahmen, .02)

def brocken(o, halb, m, g, fase=.02):
    k = kasten(tuple(a - b for a, b in zip(o, halb)), tuple(a + b for a, b in zip(o, halb)), m, fase, schief=.28, g=g)
    k.rotation_euler = (g.uniform(-.5, .5), g.uniform(-.5, .5), g.uniform(0, 6)); return k

def haufen(breit, tief, hoch, m, g, zahl=60):
    """Bruchsteine: grosse hinten an der Mauer, kleine vorn, Kiesel am Rand. t laeuft von -tief (Mauer) bis 0 (vordere Kante).
    Von der Spielkamera aus rueckt alles hinter der Ebene t = 0 im Bild nach rechts oben: nur Steine, die dort ganz im Bild liegen."""
    links = breit / 2 - tief * .45
    for i in range(zahl):
        k = i / zahl; r = .13 * (1 - k) ** 1.2 + .022
        u = g.gauss(0, .20 + .10 * k) * breit; t = -tief + r + abs(g.gauss(0, .30 + .25 * k)) * tief
        berg = hoch * max(0, 1 - abs(u) / (breit * .42)) * max(0, 1 - (t + tief) / (tief * .75)); v = max(r * .55, berg * g.uniform(.25, 1))
        im = links + u - t
        if t > -r * 1.2 or links + u - t * .5 < r * 1.6 or im < r * 2.6 or im > breit - r * 2.6: continue
        brocken((links + u, v, t), (r * g.uniform(.9, 1.3), r * g.uniform(.55, .8), r * g.uniform(.8, 1.1)), m, g)

def boden(): netz('boden', [B(-5, 0, 5), B(5, 0, 5), B(5, 0, -5), B(-5, 0, -5)], [(0, 1, 2, 3)], deckel())

def blattstoff(name, farbe):
    m = stoff(name, farbe=farbe); return m

def efeu(breit, hoch, zahl, g, dicht=1.0):
    """Efeu, der von oben herabhaengt: Straenge mit fuenflappigen Blaettern."""
    stoffe = [blattstoff(f'b{i}', c) for i, c in enumerate([(.050, .120, .028), (.070, .150, .034), (.036, .090, .024), (.110, .170, .045), (.120, .125, .035)])]
    holz = stoff('holz', farbe=(.07, .045, .022))
    form = [(0, 0), (.34, -.06), (.52, .18), (.36, .36), (.42, .66), (.16, .62), (0, 1.0), (-.16, .62), (-.42, .66), (-.36, .36), (-.52, .18), (-.34, -.06)]
    netze = []
    for m in stoffe:
        d = bpy.data.meshes.new('blatt'); e = [(x, y, -.10 * abs(x) - .10 * y * y) for x, y in form] + [(0, .35, .03)]
        d.from_pydata(e, [], [(12, i, (i + 1) % 12) for i in range(12)]); d.materials.append(m); netze.append(d)
    for s in range(zahl):
        u = breit / 2 + (s / (zahl - 1) - .5) * breit * .78 + g.uniform(-.05, .05); v = hoch - g.uniform(0, .10); lang = hoch * (.30 + .62 * g.random() ** .8 * (1 - .5 * abs(2 * s / (zahl - 1) - 1))); weg = 0; punkte = []
        while weg < lang and v > .05:
            punkte.append((u, v)); u += g.gauss(0, .016); u = min(breit - .1, max(.1, u)); v -= .03; weg += .03
        for (a, b), (c, d) in zip(punkte, punkte[1:]):
            w = .006 * (1 - weg * 0); netz('zweig', [B(a - w, b, .02), B(a + w, b, .02), B(c + w, d, .02), B(c - w, d, .02)], [(0, 1, 2, 3)], holz)
        for i, (a, b) in enumerate(punkte):
            ende = i / len(punkte)
            for _ in range(int((3.2 - 1.9 * ende) * dicht + g.random())):
                gr = g.uniform(.055, .105) * (1.12 - .5 * ende); o = bpy.data.objects.new('blatt', g.choices(netze, (4, 4, 4, 1.6, .7))[0])
                o.scale = (gr,) * 3; o.location = B(min(breit - .07, max(.07, a + g.gauss(0, .055))), min(hoch - .03, b + g.uniform(-.03, .03)), .03 + g.random() * .09)
                # Blattflaeche schaut aus der Mauer nach oben, Spitze haengt
                o.rotation_euler = Euler((math.radians(90 + 180 + g.uniform(-35, 25)), g.uniform(-.5, .5), g.uniform(-.5, .5)), 'XYZ'); o.rotation_euler.rotate(Euler((0, g.uniform(-.8, .8), 0)))
                S.collection.objects.link(o)

STUECKE = {}
def stueck(f): STUECKE[f.__name__] = f; return f

exec(compile(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'kulisse_stuecke.py')).read(), 'kulisse_stuecke.py', 'exec'))

os.makedirs(ZIEL, exist_ok=True)
for name, bau in STUECKE.items():
    if NUR and name not in NUR: continue
    leer(); random.seed(name); bau(random.Random(name))
