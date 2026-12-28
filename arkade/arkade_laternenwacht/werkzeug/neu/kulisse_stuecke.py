# Die einzelnen Kulissenstuecke; wird von erzeuge_kulisse.py geladen (dort stehen die Bausteine und die Masse).
# Namen: k_ Klosterruine, g_ Gruft, s_ Glutschlund, d_ Dinge in allen Abschnitten.

STATUE = dict(grau=.75, farbe=(.95, .90, .82), gamma=.62)
# nur die Figur, ohne Schleppe und Bodenplatte (Masse des Modells)
STEHEND = [((.40, 0, 0), (1, 0, 0)), ((-.21, 0, 0), (-1, 0, 0)), ((0, .34, 0), (0, 1, 0))]
LIEGEND = [((.33, 0, 0), (1, 0, 0)), ((-.24, 0, 0), (-1, 0, 0)), ((0, .17, 0), (0, 1, 0)), ((0, 0, .07), (0, 0, -1))]

def nischenstatue(name, modell, hoehe, dreh, m_r, m_i, **k):
    nische(1.0, .22, 1.12, 2.25, .55, m_r, m_i)
    kasten((.46, .22, -.50), (1.06, .44, -.03), m_r, .03)
    holen(modell, hoehe=hoehe, dreh=dreh, ort=(.75, .43, -.25), schnitte=STEHEND, **k)
    aufnehmen(name, 2.0, 2.75)

@stueck
def k_nische(g): nischenstatue('k_nische', 'gothic_statue', 1.36, (-10, 0, 38), rahmenstoff(), mauerstoff(), **STATUE)

@stueck
def k_fenster(g):
    # Masswerkfenster mit Bleiglas, durch das der Mond scheint
    m, p = rahmenstoff(), bogen(1.3, 2.05); u0, v0 = 1.0, .55; mauer_mit_loch(p, u0, v0); leibung(p, u0, v0, -.012, -.34, m); steinbogen(p, u0, v0, .15, .08, -.01, m)
    netz('sims', [B(.35, v0 + .004, .10), B(1.65, v0 + .004, .10), B(1.65, v0 + .004, -.34), B(.35, v0 + .004, -.34)], [(0, 1, 2, 3)], m); kasten((.2, v0 - .14, -.05), (1.8, v0, .15), m, .02)
    def stab(punkte, r):
        c = bpy.data.curves.new('stab', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; c.bevel_resolution = 2; s = c.splines.new('POLY'); s.points.add(len(punkte) - 1)
        for q, (x, y) in zip(s.points, punkte): q.co = (*B(u0 + x, v0 + y, -.24), 1)
        c.materials.append(m); S.collection.objects.link(bpy.data.objects.new('stab', c))
    halb = bogen(.62, 1.28)
    for x in (-.325, .325): stab([(x + a, b) for a, b in halb], .032)
    stab([(0, 0), (0, 1.0)], .045); stab([(.24 * math.cos(w), 1.50 + .24 * math.sin(w)) for w in np.linspace(0, 2 * math.pi, 33)], .034)
    for k in range(4): w = math.pi / 4 + k * math.pi / 2; stab([(.115 * math.cos(w) + .09 * math.cos(a), 1.50 + .115 * math.sin(w) + .09 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 17)], .012)
    blei = stoff('blei', farbe=(.02, .02, .022)); netz('blei', [B(u0 - .7, v0, -.285), B(u0 + .7, v0, -.285), B(u0 + .7, v0 + 2.1, -.285), B(u0 - .7, v0 + 2.1, -.285)], [(0, 1, 2, 3)], blei)
    glas = [stoff(f'glas{i}', farbe=c, leuchtet=1.0) for i, c in enumerate([(.06, .13, .34), (.10, .22, .46), (.05, .20, .26), (.30, .16, .07), (.26, .05, .07)])]
    # Rauten
    for i in range(-9, 10):
        for j in range(0, 24):
            x, y = (i + .5 * (j % 2)) * .135, j * .094; a = .060
            if g.random() < .06: continue
            netz('raute', [B(u0 + x - a, v0 + y, -.28), B(u0 + x, v0 + y - a * 1.4, -.28), B(u0 + x + a, v0 + y, -.28), B(u0 + x, v0 + y + a * 1.4, -.28)], [(0, 1, 2, 3)], g.choices(glas, (5, 5, 3, 1.2, .8))[0])
    aufnehmen('k_fenster', 2.0, 2.75)

@stueck
def k_efeu_a(g): efeu(1.9, 2.55, 13, g); aufnehmen('k_efeu_a', 1.9, 2.55)

@stueck
def k_efeu_b(g): efeu(1.15, 2.55, 8, g, .95); aufnehmen('k_efeu_b', 1.15, 2.55)

def gang(name, licht, m_wand, m_boden):
    # Blick durch die Tuer: Gewoelbegang, der in der Tiefe dunkel wird; die Ebene steht hinten an der Mauer (WachtHalle: Dick)
    b, h, lang = 1.9, 3.0, 7; p = bogen(b, h); u0 = 1.1
    n, e = len(p), []
    for t in (.6, -lang): e += [B(u0 + x, y, t) for x, y in p]
    netz('gewoelbe', e, [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)], m_wand)
    for k in range(5):
        # Stufen hinab
        netz('stufe', [B(u0 - b, -.16 * k, .6 if k == 0 else -.75 * k), B(u0 + b, -.16 * k, .6 if k == 0 else -.75 * k), B(u0 + b, -.16 * k, -.75 * (k + 1)), B(u0 - b, -.16 * k, -.75 * (k + 1))], [(0, 1, 2, 3)], m_boden)
        netz('setz', [B(u0 - b, -.16 * k, -.75 * (k + 1)), B(u0 + b, -.16 * k, -.75 * (k + 1)), B(u0 + b, -.16 * (k + 1), -.75 * (k + 1)), B(u0 - b, -.16 * (k + 1), -.75 * (k + 1))], [(0, 1, 2, 3)], m_boden)
    aufnehmen(name, 2.2, 2.9, tiefenschwarz=licht, fein=128)

def bodenstoff(): return stoff('boden', GRAFIK + '/boden.png', (1, 1, 1), 1 / 3)

@stueck
def k_gang(g): gang('k_gang', [1.5, .055, .065, .10], mauerstoff(), bodenstoff())
@stueck
def g_gang(g): gang('g_gang', [1.4, .035, .075, .065], mauerstoff(), bodenstoff())
@stueck
def s_gang(g): gang('s_gang', [1.6, .24, .045, .012], mauerstoff(), bodenstoff())

def bruch(name, m, g, dazu=None):
    boden(); haufen(1.5, .62, .42, m, g, 90)
    if dazu: dazu()
    aufnehmen(name, 1.5, 1.25)

@stueck
def k_haufen(g): bruch('k_haufen', stoff('bruch', GRAFIK + '/mauer.png', (1.75, 1.62, 1.5), .06), g, lambda: (holen('fern_02', breite=.48, ort=(.92, .02, -.12), nur=[0], farbe=(.8, .9, .7)), holen('grass_medium_02', hoehe=.40, nur=[3], ort=(.28, .0, -.16), farbe=(.8, .9, .6))))
@stueck
def g_haufen(g): bruch('g_haufen', stoff('bruch', GRAFIK + '/mauer.png', (1.35, 1.5, 1.45), .06), g)
@stueck
def s_haufen(g): bruch('s_haufen', stoff('bruch', GRAFIK + '/mauer.png', (1.15, .95, .86), .06), g)

def schutt(name, m, g, stein, dazu=None):
    # freier Haufen mitten im Raum (0,95 m breit, 0,9 m tief, 0,4 m hoch); vordere Kante bei t = 0, gelegt von WachtKulisse.Liegend
    boden()
    for i in range(130):
        k = i / 130; r = .085 * (1 - k) ** 1.1 + .014; w, weit = g.uniform(0, 2 * math.pi), abs(g.gauss(0, .13 + .19 * k)); weit = min(weit, .45 - r)
        berg = .26 * max(0, 1 - weit / .30); brocken((.5 + weit * math.cos(w), max(r * .5, berg * g.uniform(.45, 1)), -.46 + weit * .95 * math.sin(w)), (r * g.uniform(.9, 1.3), r * g.uniform(.55, .8), r * g.uniform(.8, 1.1)), m, g, .006)
    # einige gewachsene Steine dazwischen, damit es nicht nur Quader sind
    for k in range(7):
        w = k * 2.4 + g.random(); holen('rock_moss_set_01', breite=g.uniform(.10, .17), nur=[k % 4], dreh=(g.uniform(-25, 25), 0, g.uniform(0, 360)), ort=(.5 + .27 * math.cos(w), .03, -.46 + .27 * math.sin(w)), grau=.75, farbe=stein)
    if dazu: dazu()
    aufnehmen(name, 1.0, 1.05, frei=True)

@stueck
def k_schutt(g): schutt('k_schutt', stoff('bruch', GRAFIK + '/mauer.png', (2.7, 2.5, 2.35), .06), g, (1.9, 1.75, 1.6), lambda: (holen('grass_medium_02', hoehe=.26, nur=[3], ort=(.17, 0, -.30), farbe=(.8, .9, .6)), holen('fern_02', breite=.34, ort=(.80, .02, -.50), nur=[0], farbe=(.8, .9, .7))))
@stueck
def g_schutt(g): schutt('g_schutt', stoff('bruch', GRAFIK + '/mauer.png', (2.0, 2.3, 2.2), .06), g, (1.2, 1.4, 1.32))
@stueck
def s_schutt(g): schutt('s_schutt', stoff('bruch', GRAFIK + '/mauer.png', (3.0, 2.4, 2.1), .06), g, (1.7, 1.35, 1.2))

def buschel(g, hoch, arten):
    for a in arten: holen('grass_medium_02', hoehe=hoch * g.uniform(.8, 1.0), nur=[a], dreh=(0, 0, g.uniform(0, 360)), ort=(.28 + g.uniform(-.05, .05), 0, -.13 + g.uniform(-.05, .05)), farbe=(1.7, 1.8, 1.1))

@stueck
def k_gras_a(g): boden(); buschel(g, .42, (4, 3, 4, 2, 4)); aufnehmen('k_gras_a', .7, .7)
@stueck
def k_gras_b(g): boden(); buschel(g, .33, (3, 4, 3, 2)); holen('periwinkle_plant', hoehe=.24, nur=[5], ort=(.32, 0, -.10)); aufnehmen('k_gras_b', .7, .7)
@stueck
def k_farn(g): boden(); holen('fern_02', breite=.55, nur=[0], ort=(.34, 0, -.24), farbe=(.8, .9, .7)); aufnehmen('k_farn', 1.1, .85)

def ranken(breit, hoch, zahl, dick, farbe, g, dornen=False, rand=0.0):
    """Wurzeln (Gruft) oder verbranntes Dornengestruepp (Glutschlund), das von oben ueber die Mauer waechst und sich verzweigt."""
    m = stoff('rinde', MODELLE + '/rinde.jpg', farbe, 1.6)
    def ast(u, v, t, richt, r, lang):
        p, weg = [], 0
        while weg < lang and v > .04 and r > .0025:
            p.append((min(breit - .05, max(.05, u)), v, t, r)); richt += g.gauss(0, .30 if dornen else .16); richt = max(-1.5, min(1.5, richt * (.93 if dornen else .86)))
            u += math.sin(richt) * .05; v -= math.cos(richt) * .05; t = max(r * .4, min(.16, t + g.gauss(0, .012))); r *= .965; weg += .05
            if len(p) > 3 and g.random() < (.20 if dornen else .13): ast(u, v, t, richt + g.choice((-1, 1)) * g.uniform(.5, 1.1), r * g.uniform(.45, .75), (lang - weg) * g.uniform(.35, .8))
        if len(p) < 3: return
        c = bpy.data.curves.new('ast', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = 1; c.bevel_resolution = 3; s = c.splines.new('NURBS'); s.points.add(len(p) - 1); s.use_endpoint_u = True
        for q, (a, b, d, w) in zip(s.points, p): q.co = (*B(a, b, d), 1); q.radius = w
        c.materials.append(m); S.collection.objects.link(bpy.data.objects.new('ast', c))
        if dornen:
            for a, b, d, w in p[1::1]:
                w0 = g.uniform(0, 6.28); l = g.uniform(.03, .07); q = [B(a - w, b, d), B(a + w, b, d), B(a, b + w, d + w), B(a + math.cos(w0) * l, b + math.sin(w0) * l, d + .03)]
                netz('dorn', q, [(0, 1, 3), (1, 2, 3), (2, 0, 3)], m)
    for k in range(zahl): ast(breit / 2 + ((k + .5) / zahl - .5) * breit * .8 + g.uniform(-.06, .06), hoch, .03 + .03 * g.random(), g.uniform(-.3, .3), dick * g.uniform(.55, 1.2), hoch * g.uniform(.45, .95) * (1 - rand * abs(2 * k / (zahl - 1) - 1)))

@stueck
def g_wurzel_a(g): ranken(1.9, 2.55, 9, .042, (1.5, 1.35, 1.0), g); aufnehmen('g_wurzel_a', 1.9, 2.55)
@stueck
def g_wurzel_b(g): ranken(1.15, 2.55, 6, .034, (1.5, 1.35, 1.0), g); aufnehmen('g_wurzel_b', 1.15, 2.55)
@stueck
def s_dorn_a(g): ranken(1.9, 2.55, 11, .026, (1.15, .95, .84), g, True, .55); aufnehmen('s_dorn_a', 1.9, 2.55)
@stueck
def s_dorn_b(g): ranken(1.15, 2.55, 7, .024, (1.15, .95, .84), g, True); aufnehmen('s_dorn_b', 1.15, 2.55)

@stueck
def g_grabnische(g):
    # zwei Grabkammern uebereinander: liegende Steinfigur, davor Kerzen
    m, w = rahmenstoff((.8, .92, .88)), mauerstoff((.8, .92, .88)); loch = deckel()
    for v0, h in ((.35, .85), (1.55, .85)):
        netz('rueck', [B(.15, v0, -.62), B(1.85, v0, -.62), B(1.85, v0 + h, -.62), B(.15, v0 + h, -.62)], [(0, 1, 2, 3)], w)
        for u in (.156, 1.844): netz('seite', [B(u, v0, 0), B(u, v0, -.62), B(u, v0 + h, -.62), B(u, v0 + h, 0)], [(0, 1, 2, 3)], w)
        netz('bank', [B(.15, v0 + .004, .10), B(1.85, v0 + .004, .10), B(1.85, v0 + .004, -.62), B(.15, v0 + .004, -.62)], [(0, 1, 2, 3)], m)
        kasten((.05, v0 - .12, -.05), (1.95, v0, .11), m, .02); kasten((.05, v0 + h, -.05), (1.95, v0 + h + .12, .09), m, .02)
        for a, b in ((.03, .15), (1.85, 1.97)): kasten((a, v0, -.05), (b, v0 + h, .07), m, .02)
        kasten((.32, v0, -.52), (1.72, v0 + .09, -.10), m, .02)
    for v0 in (.35, 1.55): holen('gothic_statue', breite=1.24, dreh=(-90, 0, 90), ort=(.90, v0 + .08, -.29), schnitte=LIEGEND, **STATUE)
    holen('brass_candleholders', hoehe=.30, nur=[0], ort=(1.66, .35, -.10)); holen('brass_candleholders', hoehe=.34, nur=[0], ort=(.36, 1.55, -.10))
    # Mauer mit zwei Loechern: verdeckt, was hinter ihr liegt
    for a, b, c, d in ((-5, -5, .15, 9), (1.85, -5, 9, 9), (.15, -5, 1.85, .35), (.15, 1.20, 1.85, 1.55), (.15, 2.40, 1.85, 9)): netz('wand', [B(a, b, 0), B(c, b, 0), B(c, d, 0), B(a, d, 0)], [(0, 1, 2, 3)], loch)
    aufnehmen('g_grabnische', 2.0, 2.75)

@stueck
def g_loewe(g):
    # Loewenkopf ueber einem Becken
    m = rahmenstoff((.8, .92, .88)); nische(1.05, .95, 1.05, 1.55, .36, m, mauerstoff((.7, .85, .8)))
    holen('lion_head', hoehe=.90, dreh=(-16, 0, 26), ort=(.88, 1.12, -.12), grau=.8, farbe=(1.5, 1.6, 1.5), gamma=.75, schnitte=[((0, 0, .046), (0, 0, -1))])
    kasten((.50, .60, -.05), (1.60, .72, .24), m, .03); kasten((.44, .70, -.05), (1.66, .98, .30), m, .05)
    netz('wasser', [B(.52, .985, .22), B(1.58, .985, .22), B(1.58, .985, 0), B(.52, .985, 0)], [(0, 1, 2, 3)], stoff('wasser', farbe=(.012, .05, .042)))
    aufnehmen('g_loewe', 2.0, 2.75)

@stueck
def s_nische(g):
    m, i = rahmenstoff((.60, .46, .40)), mauerstoff((.55, .42, .36)); nische(1.0, .22, 1.12, 2.25, .55, m, i)
    kasten((.62, .22, -.45), (1.38, .80, -.02), m, .03); holen('bull_head', hoehe=.92, dreh=(-30, 0, 45), ort=(.78, .74, -.20), schnitte=[((0, 0, .03), (0, 0, -1))], farbe=(2.0, 1.6, 1.45), grau=.5, gamma=.62)
    glut = stoff('glut', farbe=(1.0, .20, .03), leuchtet=1.0)
    for k in range(26): u = 1.0 + g.uniform(-.52, .52); brocken((u, .25, g.uniform(-.10, .0)), (g.uniform(.02, .045),) * 3, glut if g.random() < .6 else i, g)
    aufnehmen('s_nische', 2.0, 2.75)

@stueck
def s_gitter(g):
    # Fallgitter, dahinter glueht es
    m, p = rahmenstoff((.60, .46, .40)), bogen(1.3, 2.25); u0, v0 = 1.0, .22; mauer_mit_loch(p, u0, v0); leibung(p, u0, v0, -.012, -.5, m); steinbogen(p, u0, v0, .16, .08, -.01, m)
    kasten((.2, v0 - .14, -.05), (1.8, v0, .15), m, .02)
    eisen = stoff('eisen', farbe=(.050, .040, .036))
    for x in np.arange(-.56, .6, .16): kasten((u0 + x - .022, v0, -.20), (u0 + x + .022, v0 + 2.4, -.156), eisen, .008)
    for y in np.arange(.22, 2.3, .27): kasten((u0 - .66, v0 + y - .02, -.185), (u0 + .66, v0 + y + .02, -.14), eisen, .008)
    for k in range(90):
        w = g.random(); heiss = (1.0, .10 + .35 * w * w, .02 + .05 * w); y = 0; r = g.uniform(.03, .10)
        brocken((u0 + g.uniform(-.8, .8), v0 + r * .4, g.uniform(-1.8, -.32)), (r, r * .7, r), stoff('kohle', farbe=heiss, leuchtet=.35 + .65 * w) if g.random() < .5 else mauerstoff((.18, .14, .13)), g)
    netz('glutboden', [B(u0 - .65, v0 - .004, -.04), B(u0 + .65, v0 - .004, -.04), B(u0 + 1.5, v0 - .004, -2.4), B(u0 - 1.5, v0 - .004, -2.4)], [(0, 1, 2, 3)], stoff('glutboden', farbe=(.55, .06, .01), leuchtet=.6))
    aufnehmen('s_gitter', 2.0, 2.75)

# ---------- Dinge: gerade aufgenommene Seiten der Kaesten ----------

@stueck
def d_truhe_vorn(g): holen('treasure_chest', breite=.92, ort=(.46, .0, -.27), nur=None); aufnehmen('d_truhe_vorn', .92, .60, schraeg=False)
@stueck
def d_truhe_oben(g): holen('treasure_chest', breite=.92, dreh=(90, 0, 0), ort=(.46, .30, -.4), fuss=False); aufnehmen('d_truhe_oben', .92, .60, schraeg=False)
@stueck
def d_truhe_seite(g): holen('treasure_chest', breite=.60, dreh=(0, 0, 90), ort=(.30, .0, -.4)); aufnehmen('d_truhe_seite', .60, .60, schraeg=False)

@stueck
def d_regal(g):
    holen('wooden_bookshelf_worn', breite=1.6, ort=(.8, 0, -.3))
    kasten((.06, .06, -1.0), (1.54, 2.34, -.55), stoff('rueckwand', farbe=(.030, .019, .012)), .0)
    for v, h in ((.08, .30), (.42, .29), (.76, .26), (1.07, .36), (1.49, .38), (1.95, .30)):
        u = .10
        while u < 1.30:
            k = g.randint(4, 9); ab = g.randint(0, 20 - k); s = holen('book_encyclopedia_set_01', hoehe=h * g.uniform(.72, .92), nur=range(ab, ab + k), farbe=g.choice([(1, 1, 1), (.55, .35, .3), (.45, .55, .42), (.4, .42, .6)]), ort=(0, v + .02, -.40))
            bpy.context.view_layer.update(); ec = [o.matrix_world @ Vector(q) for o in s.children for q in o.bound_box]; lo, hi = min(q.x for q in ec), max(q.x for q in ec)
            if u + hi - lo > 1.50: bpy.data.batch_remove([o for o in s.children] + [s]); break
            s.location.x += u - lo; u += hi - lo + g.choice((.004, .01, .16))
    aufnehmen('d_regal', 1.6, 2.4, schraeg=False)

@stueck
def d_sargdeckel(g):
    # liegende Figur auf der Platte, von oben
    m = rahmenstoff((.82, .80, .78)); kasten((.0, .0, -.30), (1.0, 2.0, -.12), m, .03); kasten((.06, .06, -.2), (.94, 1.94, -.08), m, .02)
    holen('gothic_statue', hoehe=1.72, ort=(.5, .14, .12), **STATUE); aufnehmen('d_sargdeckel', 1.0, 2.0, schraeg=False)

@stueck
def d_sargseite(g):
    m = rahmenstoff((.82, .80, .78)); kasten((0, 0, -.2), (1.9, .55, -.06), m, .02); kasten((0, 0, -.1), (1.9, .07, 0), m, .015); kasten((0, .48, -.1), (1.9, .55, 0), m, .015)
    for k in range(5):
        u = .19 + k * .38; p = bogen(.30, .38); steinbogen(p, u, .08, .035, -.01, -.1, m, .12)
        if k in (1, 3): holen('lion_head', hoehe=.25, ort=(u, .12, -.05), grau=.8, farbe=(2, 1.9, 1.8), gamma=.7)
        else: holen('kite_shield', hoehe=.30, ort=(u, .11, -.05), grau=.9, farbe=(.8, .76, .7))
    aufnehmen('d_sargseite', 1.9, .55, schraeg=False)

@stueck
def d_altarseite(g):
    m = rahmenstoff((.95, .92, .88)); kasten((0, 0, -.25), (1.5, .9, -.10), m, .02); kasten((0, 0, -.1), (1.5, .10, 0), m, .02); kasten((0, .80, -.1), (1.5, .90, 0), m, .02)
    for k in range(3): steinbogen(bogen(.38, .62), .28 + k * .47, .12, .05, -.01, -.12, m, .16)
    holen('marble_bust_01', hoehe=.46, ort=(.75, .13, -.10), farbe=(.9, .84, .75))
    for u in (.28, 1.22): holen('kite_shield', hoehe=.46, ort=(u, .14, -.10), grau=.6, farbe=(.8, .76, .7))
    aufnehmen('d_altarseite', 1.5, .9, schraeg=False)

@stueck
def d_altartuch(g):
    # Platte mit Tuch, Schwert und Buechern, von oben
    m = rahmenstoff((1, .97, .92)); kasten((0, 0, -.3), (1.7, 1.2, -.1), m, .02)
    tuch = stoff('tuch', farbe=(.20, .018, .022)); saum = stoff('saum', farbe=(.42, .27, .07))
    n = 40; e = [B(.42 + .86 * i / n, 1.2 * j / n, -.07 + .012 * math.sin(i * .9 + .4 * math.sin(j * .3)) + .006 * math.sin(j * .7 + i)) for i in range(n + 1) for j in range(n + 1)]
    netz('tuch', e, [(i * (n + 1) + j, (i + 1) * (n + 1) + j, (i + 1) * (n + 1) + j + 1, i * (n + 1) + j + 1) for i in range(n) for j in range(n)], tuch, True)
    for a in (.45, 1.21): kasten((a, 0, -.06), (a + .04, 1.2, -.042), saum, .004)
    holen('antique_estoc', hoehe=1.05, dreh=(0, 38, 0), ort=(.85, .60, -.02), fuss=False); aufnehmen('d_altartuch', 1.7, 1.2, schraeg=False)

@stueck
def d_grabstein(g):
    # Vorderseite des Grabsteins ueber der Platte; Umriss wie WachtHalle.Grab (halb .36, Bogen ab .765)
    m, tief = rahmenstoff((1.15, 1.12, 1.08)), rahmenstoff((.78, .75, .72)); a, h = .36, .765
    um = [(-a, 0)] + [(a * math.cos(w), h + a * math.sin(w)) for w in np.linspace(math.pi, 0, 25)] + [(a, 0)]
    netz('grund', [B(a + x, y, -.05) for x, y in um], [tuple(range(len(um)))], tief)
    innen = rand_nach_aussen(um, -.075); steinbogen(innen, a, 0, .075, -.002, -.06, m, .20)
    kasten((0, 0, -.06), (2 * a, .13, .0), m, .015)
    # betende Figur in einer kleinen Nische, wie auf den Saergen
    holen('gothic_statue', hoehe=.60, ort=(a, .435, -.035), schnitte=STEHEND, **STATUE); kasten((a - .15, .415, -.06), (a + .15, .445, .012), m, .008)
    for s in (-1, 1): kasten((a + s * .205 - .018, .445, -.06), (a + s * .205 + .018, .80, -.018), m, .012)
    # eingehauene Zeilen, von der Zeit angefressen
    kasten((.10, .165, -.055), (2 * a - .10, .425, -.030), m, .008); schrift = stoff('schrift', farbe=(.030, .026, .022))
    for v in (.375, .325, .275, .225):
        u = .135
        while u < 2 * a - .15:
            b = g.uniform(.012, .034)
            if g.random() < .84: kasten((u, v, -.032), (min(u + b, 2 * a - .13), v + g.choice((.020, .026)), -.0285), schrift, 0)
            u += b + g.choice((.009, .009, .024))
    aufnehmen('d_grabstein', 2 * a, h + a, schraeg=False)

@stueck
def d_grabplatte(g):
    # Platte vor dem Stein von oben: Rand, vertieftes Feld, Schild und Schwert des Toten
    m, tief = rahmenstoff((.82, .80, .78)), rahmenstoff((.56, .54, .52)); s = .93
    kasten((0, 0, -.2), (s, s, -.05), tief, 0)
    for a, b in (((0, 0), (s, .085)), ((0, s - .085), (s, s)), ((0, .087), (.085, s - .087)), ((s - .085, .087), (s, s - .087))): kasten((*a, -.1), (*b, 0), m, .014)
    holen('kite_shield', hoehe=.66, ort=(s / 2, .13, .03), grau=.7, farbe=(.36, .32, .28), gamma=.35); holen('antique_estoc', hoehe=.74, dreh=(0, 38, 0), ort=(s / 2, s / 2, .16), fuss=False)
    aufnehmen('d_grabplatte', s, s, schraeg=False)
