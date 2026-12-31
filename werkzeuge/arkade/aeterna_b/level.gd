# Baut die Karten des spielbaren Ausschnitts (Weisung AE-63) aus denselben Zahlen wie die Spielbilder AEB-14 bis AEB-24:
# prolog (am Fuss der Azure Peaks, ein Weg) und wilds (Missionen 1 und 2, zwei Wege, Fluss mit Bruecke).
# Feste Welt = ein Netz (ein Zeichenaufruf), dazu Boden, Wasser, Maske und die Angaben fuer das Spiel (Dictionary).
# Tuerme und leere Sockel gehoeren NICHT in die feste Welt: das Spiel setzt sie an die Sockel.
class_name Level
extends RefCounted

const TURM_GROESSE := 1.45
const WEG_SAUM := 0.45
const WEG_LUFT := 1.0
const OBELISK_GROESSE := 1.3
const OBELISK_RAND := 3.2 * OBELISK_GROESSE  # unterste Stufe der Plattform
const FUSS := (1.35 + 0.22) * TURM_GROESSE   # leerer Sockel = groesster Fuss: an jedem Platz passt jeder Turm
const WASSER_HALB := 2.4
const VORN := 12.0                           # ab hier (z) stehen keine Baeume: sie wuerden der Uebersicht das Feld verdecken
const HOEHE_JE_M := 2                        # Hoehenfeld fuer das Spiel: 2 Punkte je Meter

const KARTEN := {
	"prolog": {
		"saat": 11, "huegel": 2.2, "rand": 9.0, "obelisk": Vector2(17.5, 1.0), "farbe": Color(0.72, 0.5, 1.0),
		"wege": [[Vector2(-44, -12), Vector2(-32, -9), Vector2(-23, -2), Vector2(-15, 5), Vector2(-6, 4), Vector2(0, -3.5), Vector2(7, -4), Vector2(12, 0), Vector2(14.6, 0.8)]],
		"fluss": [], "risse": [[Vector2(-31.0, -8.6), PI / 2.6]],
		"sockel": [Vector2(-19.0, -1.0), Vector2(-11.0, 9.0), Vector2(-3.0, 1.5), Vector2(3.0, -8.5), Vector2(9.5, 3.0), Vector2(-25.0, -12.0)],
		"ruinen": [], "frei": [], "baeume": 80, "blatt": Color(0.2, 0.5, 0.4), "pilze": 0, "pilzfarbe": Color(0.6, 0.8, 1.0), "fels": Color(0.52, 0.56, 0.66),
		"boden": {"gras_ton": Color(0.72, 0.9, 0.82), "weg_ton": Color(0.92, 0.88, 0.8)},
		"licht": {"himmel": Color(0.36, 0.55, 0.88), "horizont": Color(0.78, 0.86, 0.94), "unten": Color(0.25, 0.3, 0.3), "sonne": Color(1.0, 0.95, 0.88), "dreh": Vector3(-42, -30, 0), "kraft": 1.5, "nebel": Color(0.78, 0.86, 0.94), "dichte": 0.0016},
	},
	"wilds": {
		"saat": 7, "huegel": 1.6, "rand": 6.0, "obelisk": Vector2(17, -4), "farbe": Color(0.2, 1.0, 0.35),
		"wege": [
			[Vector2(-44, 7), Vector2(-31, 6.5), Vector2(-23, 3.2), Vector2(-16, 9), Vector2(-8, 10.5), Vector2(-2, 4), Vector2(5, 0.5), Vector2(11, -3), Vector2(14.2, -3.6)],
			[Vector2(-11, -34), Vector2(-10, -19.5), Vector2(-8, -13), Vector2(-9.6, -6.5), Vector2(-7.4, -0.8), Vector2(-3.8, 2.2), Vector2(-0.2, 3.1)]],
		"fluss": [Vector2(5, -36), Vector2(6, -16), Vector2(1.5, -6), Vector2(4.5, 2), Vector2(9, 12), Vector2(7, 36)],
		"risse": [[Vector2(-31.5, 6.6), PI / 2], [Vector2(-10.1, -19.6), 0.0]],
		"sockel": [Vector2(-24.5, 5.5), Vector2(-18.5, 5.2), Vector2(-12.5, 12.6), Vector2(-6.5, 7.0), Vector2(-7.5, -15.2), Vector2(-15.5, -8.5),
			Vector2(-3.0, -5.3), Vector2(-3.2, 13.0), Vector2(6.6, -6.4), Vector2(10.2, 0.7), Vector2(12.2, -7.0), Vector2(-0.5, 7.6)],
		"ruinen": [[Vector2(-19, -3), 2.4], [Vector2(-17.5, -4.5), 1.2], [Vector2(-20.5, -5.2), 3.0], [Vector2(9, 9), 1.8], [Vector2(10.5, 7.5), 2.6], [Vector2(24, 4), 2.2]],
		"frei": [[Vector2(-19, -4), 2.5], [Vector2(9.7, 8.3), 2.2], [Vector2(-16.0, 15), 3.2], [Vector2(-13.4, 15), 3.2], [Vector2(-10.8, 15), 3.2], [Vector2(-8.2, 15), 3.2], [Vector2(-5.6, 15), 3.2], [Vector2(-3.0, 15), 3.2]],
		"baeume": 100, "blatt": Color(0.22, 0.62, 0.2), "pilze": 40, "pilzfarbe": Color(0.4, 1.0, 0.8), "fels": Color(0.5, 0.48, 0.45),
		"boden": {"gras_ton": Color(0.78, 1.0, 0.7), "weg_ton": Color(1.0, 0.86, 0.66)},
		"licht": {"himmel": Color(0.32, 0.55, 0.86), "horizont": Color(0.72, 0.84, 0.9), "unten": Color(0.2, 0.3, 0.2), "sonne": Color(1.0, 0.93, 0.8), "dreh": Vector3(-48, -35, 0), "kraft": 1.5, "nebel": Color(0.72, 0.86, 0.92), "dichte": 0.0014},
	},
}

var g: Gelaende
var welt := Bau.new()
var wasser := []        # Felder eines Netzes, leer ohne Fluss
var hindernisse := []   # [x, z, Radius, Hoehe]: Baeume, Felsen und Saeulen, denen Kamera und Drache ausweichen
var kontakt := []       # [x, z, Radius] von allem, was auf dem Boden steht (Schatten am Fuss)
var k: Dictionary
var sockel := []
var stege := []
var fehler := 0

func _init(name: String) -> void:
	k = KARTEN[name]
	g = Gelaende.new(k.saat)
	g.huegel = k.huegel
	g.rand_hoehe = k.rand
	for w in k.wege:
		g.wege.append(Gelaende.glatt(w))
	if not k.fluss.is_empty():
		g.fluesse = [Gelaende.glatt(k.fluss, 0.5)]
	g.plateaus.append([k.obelisk, 5.0, 0.35])
	g.berechne()
	welt.boden = g.hoehe
	for p in k.sockel:
		sockel.append(_vom_weg(p))
	for i in sockel.size():
		var s: Vector2 = sockel[i]
		g.plateaus.append([s, 2.0, 0.12])
		for j in i:
			_abstand("Sockel %d und %d" % [j, i], s.distance_to(sockel[j]), 2.0 * FUSS + 0.2)
		_abstand("Sockel %d und Obelisk" % i, s.distance_to(k.obelisk), FUSS + OBELISK_RAND + 0.2)
		_abstand("Sockel %d und Fluss" % i, g.probe(g.flussd, s.x, s.y), FUSS + 1.9)
		kontakt.append([s.x, s.y, FUSS])
		print("SOCKEL %s %d %s" % [name, i, s])
	if not g.fluesse.is_empty():
		_wasser_und_bruecke()
	Figuren.obelisk(welt, Transform3D(Basis.IDENTITY.scaled(Vector3.ONE * OBELISK_GROESSE), Vector3(k.obelisk.x, 0.3, k.obelisk.y)), k.farbe, 1.6)
	kontakt.append([k.obelisk.x, k.obelisk.y, OBELISK_RAND])
	for r in k.risse:
		Figuren.riss(welt, Transform3D(Basis(Vector3.UP, r[1]), Vector3(r[0].x, 0, r[0].y)), 4.2, 2.6)
	for w in g.wege:
		_wegsteine(w)
	for r in k.ruinen:
		var vorher := welt.anzahl()
		Figuren.saeule(welt, Transform3D(Basis.IDENTITY, an(r[0].x, r[0].y, -0.05)), r[1])
		_hindernis(r[0].x, r[0].y, 0.7, vorher)
		kontakt.append([r[0].x, r[0].y, 0.45])
	if name == "wilds":
		welt.stoff = Bau.MAUER
		kontakt.append([-18.8, -1.8, 0.7])
		welt.quader(Transform3D(Basis(Vector3(0.3, 1, 0.2).normalized(), 0.6), an(-18.8, -1.8, 0.15)), Vector3(1.6, 0.5, 0.6), Figuren.STEIN_HELL)
	else:
		_felsnadeln()
	_natur()

func _abstand(was: String, ist: float, soll: float) -> void:
	if ist < soll:
		print("FEHLER %s: %.2f m, mindestens %.2f m" % [was, ist, soll])
		fehler += 1

func an(x: float, z: float, dy := 0.0) -> Vector3:
	return Vector3(x, g.hoehe(x, z) + dy, z)

func weg_frei(p: Vector2, r: float) -> bool:
	var grenze := g.weg_breite + WEG_SAUM + WEG_LUFT
	if g.probe(g.wegd, p.x, p.y) < grenze + r:
		return false
	for i in 24:
		if g.probe(g.wegd, p.x + cos(TAU * i / 24.0) * r, p.y + sin(TAU * i / 24.0) * r) < grenze:
			return false
	return true

func _vom_weg(p: Vector2) -> Vector2:
	for n in 120:
		if weg_frei(p, FUSS):
			return p
		var e := 0.2
		var weg := Vector2(g.probe(g.wegd, p.x + e, p.y) - g.probe(g.wegd, p.x - e, p.y), g.probe(g.wegd, p.x, p.y + e) - g.probe(g.wegd, p.x, p.y - e))
		p += (weg.normalized() if weg.length() > 1e-4 else Vector2(0, 1)) * 0.15
	print("FEHLER Sockel findet keinen Platz neben dem Weg: %s" % p)
	fehler += 1
	return p

func _wasser_und_bruecke() -> void:
	# Ein Band mit gemeinsamen Ecken (glatte Oberflaeche). Es reicht bis unter das Ufer: den Rand zeichnet der Boden, nicht das Band.
	for lin in g.fluesse:
		var v := PackedVector3Array()
		var n := PackedVector3Array()
		var uv := PackedVector2Array()
		var weit := 0.0
		var idx := PackedInt32Array()
		for i in lin.size():
			var richtung: Vector2 = lin[mini(i + 1, lin.size() - 1)] - lin[maxi(i - 1, 0)]
			var q := richtung.orthogonal().normalized() * WASSER_HALB
			for s in [1.0, -1.0]:
				v.append(Vector3(lin[i].x + q.x * s, -0.45, lin[i].y + q.y * s))
				n.append(Vector3.UP)
				uv.append(Vector2(WASSER_HALB * s, weit))
			if i < lin.size() - 1:
				weit += lin[i].distance_to(lin[i + 1])
			if i > 0:
				idx.append_array([i * 2 - 2, i * 2, i * 2 - 1, i * 2, i * 2 + 1, i * 2 - 1])
		wasser.resize(Mesh.ARRAY_MAX)
		wasser[Mesh.ARRAY_VERTEX] = v
		wasser[Mesh.ARRAY_NORMAL] = n
		wasser[Mesh.ARRAY_TEX_UV] = uv
		wasser[Mesh.ARRAY_INDEX] = idx
	var bp := Vector2(4.1, 0.95)
	var br := Basis(Vector3.UP, atan2(3.5, 7.0))
	stege.append({"mitte": [bp.x, bp.y], "dreh": atan2(3.5, 7.0), "halb": [2.86, 1.5], "oben": 0.18})
	welt.stoff = Bau.HOLZ
	welt.maserung = atan2(3.5, 7.0)
	for i in 11:
		welt.quader(Transform3D(br, Vector3(bp.x, 0.12, bp.y) + br * Vector3(-2.6 + i * 0.52, 0, 0)), Vector3(0.46, 0.12, 3.0), Color(0.45, 0.3, 0.17).lightened(0.05 * (i % 3)))
	for s in [-1.0, 1.0]:
		welt.quader(Transform3D(br, Vector3(bp.x, 0.55, bp.y) + br * Vector3(0, 0, 1.45 * s)), Vector3(5.6, 0.1, 0.1), Color(0.38, 0.25, 0.14))
		for j in 4:
			welt.quader(Transform3D(br, Vector3(bp.x, 0.35, bp.y) + br * Vector3(-2.4 + j * 1.6, 0, 1.45 * s)), Vector3(0.12, 0.55, 0.12), Color(0.35, 0.23, 0.13))
	welt.maserung = 0.0

func _wegsteine(lin: Array) -> void:
	welt.stoff = Bau.FELS
	var rng := RandomNumberGenerator.new()
	rng.seed = 5
	for i in range(0, lin.size() - 1, 6):
		var pa := Gelaende.auf_linie(lin, float(i) / lin.size())
		for s in [-1.0, 1.0]:
			if rng.randf() < 0.5:
				continue
			var p: Vector2 = pa[0] + pa[1].orthogonal() * 1.45 * s * rng.randf_range(0.95, 1.25)
			welt.kugel(Transform3D(Basis(Vector3.UP, rng.randf() * 3).scaled(Vector3(rng.randf_range(0.15, 0.3), 0.12, rng.randf_range(0.15, 0.3))), an(p.x, p.y, 0.02)), Figuren.STEIN.lerp(Color(0.5, 0.45, 0.38), rng.randf()), 2, 5)

# Vorberge der Azure Peaks: hohe blaugraue Felsnadeln am Rand
func _felsnadeln() -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = 77
	for i in 16:
		var x := rng.randf_range(-36, 30)
		var z := rng.randf_range(-27, -17)
		var vorher := welt.anzahl()
		Figuren.fels(welt, Transform3D(Basis(Vector3.UP, rng.randf() * TAU).scaled(Vector3(rng.randf_range(2.5, 4.0), rng.randf_range(4.0, 7.0), rng.randf_range(2.5, 4.0))), an(x, z, -0.3)), Color(0.5, 0.55, 0.66), rng)
		_hindernis(x, z, 3.5, vorher)
		kontakt.append([x, z, 2.6])

func _natur() -> void:
	var frei: Array = [[k.obelisk, 6.5]] + k.frei
	for r in k.risse:
		frei.append([r[0], 3.5])
	for s in sockel:
		frei.append([s, 2.9])
	var rng := RandomNumberGenerator.new()
	rng.seed = 42
	var r := g.spiel_rand
	var gesetzt := 0
	for versuch in 6000:
		if gesetzt >= k.baeume:
			break
		var x := rng.randf_range(r.position.x - 6, r.end.x + 6)
		var z := rng.randf_range(r.position.y - 7, r.end.y + 3)
		if g.probe(g.wegd, x, z) < 3.2 or g.probe(g.flussd, x, z) < 3.0 or frei.any(func(f): return Vector2(x, z).distance_to(f[0]) < f[1]):
			continue
		var rd := minf(minf(x - r.position.x, r.end.x - x), minf(z - r.position.y, r.end.y - z))
		if rd > 4.0 and rng.randf() < 0.45:
			continue
		var art := rng.randi() % 20
		# Vor einem Sockel (von der Kamera aus) und am vorderen Rand steht nichts Hohes: aus Baum wird Busch
		if art < 10 and (z > VORN or sockel.any(func(s): return absf(x - s.x) < 3.0 and z > s.y and z - s.y < 6.5)):
			art = 10
		var t := Transform3D(Basis(Vector3.UP, rng.randf() * TAU).scaled(Vector3.ONE * rng.randf_range(1.25, 1.9)), an(x, z, -0.1))
		var gruen: Color = [Color(0.13, 0.45, 0.14), Color(0.1, 0.5, 0.32), Color(0.32, 0.55, 0.12), Color(0.16, 0.38, 0.2)][rng.randi() % 4].lerp(k.blatt, 0.3)
		var fels: Color = k.fels.lerp(Color(0.3, 0.32, 0.28), rng.randf() * 0.5)
		var vorher := welt.anzahl()
		if art < 7:
			Figuren.baum(welt, t, gruen, rng, 0)
		elif art < 10:
			Figuren.baum(welt, t, gruen.darkened(0.15), rng, 1)
		elif art < 17:
			Figuren.busch(welt, t, gruen, rng)
		else:
			Figuren.fels(welt, t, fels, rng)
		if _in_sockel(vorher):
			welt.zurueck(vorher)
			continue
		gesetzt += 1
		var gr: float = t.basis.x.length()
		kontakt.append([x, z, (0.25 if art < 10 else 0.7) * gr])
		if art < 10:
			_hindernis(x, z, 1.5 * gr, vorher)
		elif art >= 17:
			_hindernis(x, z, 1.1 * gr, vorher)
	welt.stoff = Bau.GLATT
	for i in k.pilze:
		var x := rng.randf_range(-30, 30)
		var z := rng.randf_range(-18, 18)
		var dw := g.probe(g.wegd, x, z)
		if dw < 1.8 or dw > 6.0 or sockel.any(func(s): return s.distance_to(Vector2(x, z)) < FUSS + 0.8):
			continue
		for j in 3:
			var p := an(x + rng.randf_range(-0.5, 0.5), z + rng.randf_range(-0.5, 0.5))
			welt.zyl(Transform3D(Basis.IDENTITY, p), 0.03, 0.03, 0.18, 4, Color(0.85, 0.85, 0.75))
			welt.kugel(Transform3D(Basis.from_scale(Vector3(0.11, 0.06, 0.11)), p + Vector3(0, 0.2, 0)), k.pilzfarbe, 2, 5, 3.0)

func _hindernis(x: float, z: float, r: float, von: int) -> void:
	var hoch := 0.0
	for i in range(von * 3, welt.v.size()):
		hoch = maxf(hoch, welt.v[i].y)
	hindernisse.append([snappedf(x, 0.01), snappedf(z, 0.01), snappedf(r, 0.01), snappedf(hoch, 0.01)])

func _in_sockel(von: int) -> bool:
	for i in range(von * 3, welt.v.size()):
		var q := Vector2(welt.v[i].x, welt.v[i].z)
		for s in sockel:
			if q.distance_to(s) < FUSS:
				return true
	return false

# Nimmt den Knick an der Muendung eines Nebenwegs heraus (Mittel ueber 2,5 m nach beiden Seiten, zum Rand hin auslaufend): sonst drehten
# sich die Wesen dort in einem einzigen Schritt
func _rund(lin: Array, mitte: int) -> Array:
	var aus := lin.duplicate()
	for i in range(maxi(mitte - 20, 0), mini(mitte + 20, lin.size())):
		var halb := mini(10, 20 - absi(i - mitte))
		var von := maxi(i - halb, 0)
		var bis := mini(i + halb, lin.size() - 1)
		var summe := Vector2.ZERO
		for k in range(von, bis + 1):
			summe += lin[k]
		aus[i] = summe / (bis - von + 1)
	return aus

# Wege der Gruppen: jeder Weg fuehrt bis zum Obelisken (ein Nebenweg geht auf dem Hauptweg weiter)
func laufwege() -> Array:
	var aus := []
	for lin in g.wege:
		var ganz: Array = lin
		if lin != g.wege[0]:
			var haupt: Array = g.wege[0]
			var j := 0
			for i in haupt.size():
				if haupt[i].distance_to(lin[-1]) < haupt[j].distance_to(lin[-1]):
					j = i
			ganz = _rund(lin + haupt.slice(j + 1), lin.size())
		# sichtbar ab dem Schattenriss: was davor liegt, laeuft niemand
		var start := 0
		for i in ganz.size():
			for r in k.risse:
				if ganz[i].distance_to(r[0]) < 0.6:
					start = maxi(start, i)
		aus.append(ganz.slice(start))
	return aus

func angaben() -> Dictionary:
	var hoehen := []
	var nx := int(g.breite) * HOEHE_JE_M + 1
	var nz := int(g.tiefe) * HOEHE_JE_M + 1
	for j in nz:
		for i in nx:
			hoehen.append(snappedf(g.hoehe(g.x0 + float(i) / HOEHE_JE_M, g.z0 + float(j) / HOEHE_JE_M), 0.01))
	var f := func(c: Color): return "#" + c.to_html(false)
	var li: Dictionary = k.licht
	return {
		"bereich": [g.x0, g.z0, g.breite, g.tiefe], "spielfeld": [g.spiel_rand.position.x, g.spiel_rand.position.y, g.spiel_rand.size.x, g.spiel_rand.size.y],
		"obelisk": [k.obelisk.x, k.obelisk.y], "farbe": f.call(k.farbe), "risse": k.risse.map(func(r): return [r[0].x, r[0].y]),
		"sockel": sockel.map(func(s): return [snappedf(s.x, 0.001), snappedf(s.y, 0.001)]),
		"wege": laufwege().map(func(l): return l.map(func(p): return [snappedf(p.x, 0.001), snappedf(p.y, 0.001)])),
		"stege": stege, "hindernisse": hindernisse, "gras_ton": f.call(k.boden.gras_ton), "weg_ton": f.call(k.boden.weg_ton),
		"licht": {"himmel": f.call(li.himmel), "horizont": f.call(li.horizont), "unten": f.call(li.unten), "sonne": f.call(li.sonne), "dreh": [li.dreh.x, li.dreh.y, li.dreh.z], "kraft": li.kraft, "nebel": f.call(li.nebel), "dichte": li.dichte},
		"hoehe_je_m": HOEHE_JE_M, "hoehe_nx": nx, "hoehe_nz": nz, "hoehen": hoehen,
	}
