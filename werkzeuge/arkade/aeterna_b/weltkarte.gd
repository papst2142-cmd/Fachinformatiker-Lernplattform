# Die Insel Aeterna fuer die Missionskarte (Spielbild AEB-6 Nr. 4, szene_karte): Gelaende, Celestia, Obelisken, Wegpunkte.
# Ergebnis: das Netz des Gelaendes mit seinem gemalten Bild, ein Netz fuer alles darauf und die Angaben fuer das Spiel (Orte der Missionen, Gebietsnamen).
class_name Weltkarte
extends RefCounted

# Kennung (wie karte_gebiete in werte.json), Mitte, Bodenfarbe, Farbe des Obelisken, Berghoehe, Mass fuer die Grenze zum Nachbarn
const GEBIETE := [
	["azure", Vector2(-22, -12), Color(0.42, 0.55, 0.8), Color(0.35, 0.6, 1.0), 4.5, 1.0],
	["wilds", Vector2(-27, 3), Color(0.2, 0.5, 0.18), Color(0.3, 1.0, 0.4), 1.2, 1.0],
	["dunes", Vector2(-16, 15), Color(0.86, 0.72, 0.45), Color(1.0, 0.85, 0.4), 0.8, 1.12],
	["ignis", Vector2(3, 17), Color(0.17, 0.12, 0.12), Color(1.0, 0.3, 0.05), 3.5, 1.3],
	["celestia", Vector2(-1, 0), Color(0.5, 0.68, 0.28), Color(1.0, 0.85, 0.35), 0.6, 1.3],
	["frostfall", Vector2(20, -13), Color(0.86, 0.92, 0.97), Color(0.6, 0.9, 1.0), 2.5, 1.0],
	["forest", Vector2(25, 1), Color(0.12, 0.4, 0.3), Color(0.8, 0.6, 0.3), 1.4, 1.0],
	["ironcoast", Vector2(24, 15), Color(0.55, 0.38, 0.28), Color(0.95, 0.7, 0.25), 1.0, 1.05],
]
# Reihenfolge der Geschichte nach dem Prolog in Azure (Aris' Heimat)
const FOLGE := ["wilds", "ignis", "dunes", "azure", "frostfall", "forest", "ironcoast", "celestia"]
const MISSIONEN := 5
const SONNE := Vector3(-55, -30, 0)   # Grad
const RING := 3.8
const VULKAN := Vector2(3, 17)

const FLAECHE := Rect2(-40, -27, 80, 54)
const MEER := Rect2(-52, -39, 104, 78)   # kueste.png reicht weiter hinaus, bis nichts mehr davon zu sehen ist
const BILD := Vector2i(1024, 691)

var bau := Bau.new()
var boden: ArrayMesh
var rausch := FastNoiseLite.new()
var punkte := []      # [Gebiet, Nummer ab 1, Ort]
var namen := {}
var mitten := []     # je Gebiet die Mitte seines Rings

func _init() -> void:
	rausch.seed = 5
	rausch.frequency = 0.08
	bau.boden = func(x: float, z: float): return hoehe(Vector2(x, z))   # was im Boden steckt, faellt weg
	missionen()
	gelaende()
	vulkan()
	natur()
	celestia()
	for i in GEBIETE.size():
		var g: Array = GEBIETE[i]
		var m: Vector2 = mitten[i]
		if g[0] != "celestia":
			bau.zyl(an(m, -0.1), 0.9, 0.8, 0.3, 8, Figuren.STEIN)
			bau.kristall(Transform3D(Basis(Vector3.UP, PI / 4), Vector3(m.x, hoehe(m) + 1.6, m.y)), 0.35, 1.6, 0.6, 4, g[3], 3.0)
		namen[g[0]] = an(m - Vector2(0, RING + (3.0 if g[0] == "ignis" else 1.6)), 0.6).origin

# Mitte des Rings der Missionen: so weit zur Inselmitte gerueckt, dass alle fuenf Sockel fest an Land stehen
func mitte(i: int) -> Vector2:
	var m: Vector2 = GEBIETE[i][1]
	for _schritt in 20:
		var gut := true
		for k in MISSIONEN:
			gut = gut and land(m + sockel(i, k)) > 0.09
		if gut:
			break
		m = m.move_toward(Vector2.ZERO, 0.5)
	return m

func sockel(i: int, k: int) -> Vector2:
	# reihum um den Obelisken; so weit auseinander, dass jeder Punkt am Tablet seinen eigenen Finger hat.
	# Am Nordhang rueckt das Bild die Punkte zusammen, dort beginnt der Ring darum schraeg statt oben
	var hang: bool = GEBIETE[i][0] in ["azure", "frostfall"]
	var anfang := -PI / 2 + (PI / 5 if hang else 0.0)
	return Vector2.from_angle(anfang + k * TAU / MISSIONEN) * (RING + (1.2 if GEBIETE[i][0] == "celestia" else 0.7 if hang else 0.0))

func gebiet(p: Vector2) -> int:
	var beste := 0
	var nah := INF
	var q := p + Vector2(rausch.get_noise_2d(p.x, p.y + 50), rausch.get_noise_2d(p.x + 50, p.y)) * 5.0
	for i in GEBIETE.size():
		var d: float = q.distance_to(GEBIETE[i][1]) * GEBIETE[i][5]
		if d < nah:
			nah = d
			beste = i
	return beste

func land(p: Vector2) -> float:
	return 1.0 - Vector2(p.x / 37.0, p.y / 24.0).length() - rausch.get_noise_2d(p.x * 0.7, p.y * 0.7) * 0.12 - maxf(0.0, absf(p.x) - 34.0) * 0.04

# Berghoehe und Vulkan gehen an der Grenze zum Nachbarn weich ueber, sonst stuende dort eine gezackte Stufe
func hoehe(p: Vector2) -> float:
	var l := land(p)
	if l < 0.0:
		return l * 6.0
	var q := p + Vector2(rausch.get_noise_2d(p.x, p.y + 50), rausch.get_noise_2d(p.x + 50, p.y)) * 5.0
	var nah := INF
	for g in GEBIETE:
		nah = minf(nah, q.distance_to(g[1]) * g[5])
	var summe := 0.0
	var berg := 0.0
	for g in GEBIETE:
		var w := exp((nah - q.distance_to(g[1]) * g[5]) * 0.9)
		summe += w
		berg += w * g[4]
	return minf(l * 6.0, 0.4) + l * 2.0 + (rausch.get_noise_2d(p.x * 1.6, p.y * 1.6) * 0.5 + 0.5) * berg / summe * minf(l * 4.0, 1.0) + maxf(0.0, 10.0 - p.distance_to(VULKAN) * 0.95) * minf(l * 5.0, 1.0)

func an(p: Vector2, dy := 0.0) -> Transform3D:
	return Transform3D(Basis.IDENTITY, Vector3(p.x, hoehe(p) + dy, p.y))

# Farbklasse eines Orts: das Gebiet, dazu Strand und Hoehenstufen
const STRAND := -1
func klasse(o: Vector3) -> int:
	if o.y < 0.15:
		return STRAND
	var g := gebiet(Vector2(o.x, o.z))
	var stufe: float = {"frostfall": 2.6, "azure": 4.4, "ignis": 6.5}.get(GEBIETE[g][0], INF)
	return g + (10 if o.y > stufe else 0)

func bodenfarbe(k: int, m: Vector3, steil: float) -> Color:
	if k == STRAND:
		return Color(0.85, 0.78, 0.55)
	var f: Color = GEBIETE[k % 10][2]
	if k >= 10:
		f = {"frostfall": Color(0.95, 0.97, 1.0), "azure": Color(0.92, 0.95, 1.0), "ignis": Color(0.35, 0.12, 0.08)}[GEBIETE[k % 10][0]]
	return f.darkened(steil * 0.5).lightened(maxf(0.0, rausch.get_noise_2d(m.x * 3.0, m.z * 3.0)) * 0.08)

func gelaende() -> void:
	var f := Feinnetz.new(FLAECHE, func(x: float, z: float): return hoehe(Vector2(x, z)), func(p: Vector2): return 1.0 if land(p) > -0.05 else 0.1)
	f.unter = -0.5   # liegt ganz unter dem Meer
	boden = f.netz(0.13)

# Das Gelaende von oben gemalt: Farben der Gebiete mit weicher Grenze, Fels an steilen Stellen. A = Fels statt Laub (insel.gdshader)
func bild() -> Image:
	return _malen(FLAECHE, BILD, func(p: Vector2) -> Color:
		var o := Vector3(p.x, hoehe(p), p.y)
		var gefaelle := Vector2(hoehe(p + Vector2(0.3, 0)) - hoehe(p - Vector2(0.3, 0)), hoehe(p + Vector2(0, 0.3)) - hoehe(p - Vector2(0, 0.3))).length() / 0.6
		var k := klasse(o)
		var steil := smoothstep(0.7, 1.5, gefaelle)
		var f := bodenfarbe(k, o, 0.0)
		var gebiet_hier: String = GEBIETE[k % 10][0] if k != STRAND else ""
		if k < 10 and k != STRAND and gebiet_hier != "ignis":
			f = f.lerp(Color(0.5, 0.48, 0.46).lerp(f, 0.3), steil)
		f = f.darkened(0.12 * clampf(gefaelle - 0.3, 0.0, 1.0))
		# Flecken wie auf den Karten der Missionen: Wiesen, Duenen und Schnee sind nie einfarbig
		var fleck := rausch.get_noise_2d(p.x * 4.0, p.y * 4.0) * 0.22 + rausch.get_noise_2d(p.x * 14.0 + 90.0, p.y * 14.0) * 0.16
		f = f.lightened(fleck) if fleck > 0.0 else f.darkened(-fleck * 1.6)
		f.a = maxf(steil, 1.0 if k >= 10 or gebiet_hier in ["ignis", "ironcoast", "frostfall"] else 0.6 if gebiet_hier in ["dunes", ""] else 0.25)
		return f)

# Naehe zur Kueste im Meer: 1 am Strand, 0 weit draussen (meer.gdshader)
func kueste() -> Image:
	return _malen(MEER, BILD / 4, func(p: Vector2) -> Color:
		var d := 1.0 - smoothstep(0.0, 0.2, -land(p))
		return Color(d, d, d))

# farbe(Ort) fuer jeden Bildpunkt, zeilenweise auf allen Kernen
func _malen(wo: Rect2, gr: Vector2i, farbe: Callable) -> Image:
	var zeilen := []
	zeilen.resize(gr.y)
	var zeile := func(j: int) -> void:
		var d := PackedByteArray()
		d.resize(gr.x * 4)
		for i in gr.x:
			d.encode_u32(i * 4, (farbe.call(wo.position + wo.size * (Vector2(i, j) + Vector2(0.5, 0.5)) / Vector2(gr)) as Color).to_abgr32())
		zeilen[j] = d
	WorkerThreadPool.wait_for_group_task_completion(WorkerThreadPool.add_group_task(zeile, gr.y))
	var alle := PackedByteArray()
	for z in zeilen:
		alle.append_array(z)
	return Image.create_from_data(gr.x, gr.y, false, Image.FORMAT_RGBA8, alle)

func vulkan() -> void:
	var krater := Vector3(VULKAN.x, hoehe(VULKAN) - 0.3, VULKAN.y)
	bau.zyl(Transform3D(Basis.IDENTITY, krater), 1.8, 1.4, 0.4, 10, Color(1.0, 0.45, 0.1), 5.0)
	for k in 4:
		var w := 0.6 + k * 1.55
		var vor := krater
		for st in range(1, 6):
			var q := VULKAN + Vector2.from_angle(w + st * 0.12) * st * 1.1
			var o := Vector3(q.x, hoehe(q) + 0.08, q.y)
			bau.glied(vor, o, 0.2, 0.12, Color(1.0, 0.4, 0.08), 4, 2.2)
			vor = o

func natur() -> void:
	bau.stoff = Bau.LAUB
	var rng := RandomNumberGenerator.new()
	rng.seed = 21
	for k in 900:
		var p := Vector2(rng.randf_range(-36, 36), rng.randf_range(-23, 23))
		var h := hoehe(p)
		if h < 0.4 or not frei(p):
			continue
		match GEBIETE[gebiet(p)][0]:
			"wilds":
				bau.zyl(an(p, -0.05), 0.55, 0.0, 1.4, 5, Color(0.12, 0.42, 0.16))
			"forest":
				bau.zyl(an(p, -0.05), 0.55, 0.0, 1.4, 5, Color(0.08, 0.33, 0.26))
			"frostfall", "azure":
				if rng.randf() < 0.35 and h < 3.2:
					bau.zyl(an(p, -0.05), 0.4, 0.0, 1.2, 5, Color(0.18, 0.35, 0.3))
			"celestia":
				if rng.randf() < 0.12:
					bau.zyl(an(p, -0.05), 0.45, 0.0, 1.0, 5, Color(0.3, 0.5, 0.2))
			"ironcoast":
				if rng.randf() < 0.15:
					bau.stoff = Bau.FELS
					bau.quader(Transform3D(Basis(Vector3.UP, rng.randf() * 3), an(p, 0.25).origin), Vector3(0.5, 0.6, 1.2), Color(0.55, 0.35, 0.25))
					bau.stoff = Bau.LAUB

# Kein Baum auf oder dicht an einem Sockel oder Obelisken
func frei(p: Vector2) -> bool:
	for n in punkte:
		if p.distance_to(Vector2(n[2].x, n[2].z)) < 1.7:
			return false
	for i in GEBIETE.size():
		if p.distance_to(mitten[i]) < 1.8:
			return false
	return true

func celestia() -> void:
	bau.stoff = Bau.MAUER
	var c := an(Vector2(-1, 0)).origin
	bau.zyl(Transform3D(Basis.IDENTITY, c), 3.2, 3.0, 0.4, 12, Color(0.9, 0.88, 0.8))
	for k in 9:
		var w := TAU * k / 9.0
		var o := c + Vector3(cos(w) * 2.2, 0.4, sin(w) * 2.2)
		var hoch := 0.8 + 0.5 * (k % 3)
		bau.zyl(Transform3D(Basis.IDENTITY, o), 0.35, 0.32, hoch, 6, Color(0.95, 0.93, 0.88))
		bau.zyl(Transform3D(Basis.IDENTITY, o + Vector3(0, hoch, 0)), 0.42, 0.0, 0.6, 6, Color(0.95, 0.72, 0.25), 0.8)
	bau.zyl(Transform3D(Basis.IDENTITY, c + Vector3(0, 0.4, 0)), 0.9, 0.7, 2.4, 8, Color(0.97, 0.95, 0.9))
	bau.kristall(Transform3D(Basis.IDENTITY, c + Vector3(0, 4.3, 0)), 0.45, 1.8, 0.8, 4, Color(1.0, 0.82, 0.3), 3.0)

# Steinsockel der Missionen und die gepunkteten Wege dazwischen; das Spiel legt die farbigen Scheiben darauf
func missionen() -> void:
	bau.stoff = Bau.MAUER
	for i in GEBIETE.size():
		mitten.append(mitte(i))
	punkte.append(["prolog", 1, Vector2(-13.5, -9.0)])
	for id in FOLGE:
		for i in GEBIETE.size():
			if GEBIETE[i][0] == id:
				for k in MISSIONEN:
					punkte.append([id, k + 1, mitten[i] + sockel(i, k)])
	var vor := Vector3.ZERO
	for n in punkte.size():
		var o := an(punkte[n][2], 0.05).origin
		punkte[n][2] = o + Vector3(0, 0.35, 0)
		bau.zyl(Transform3D(Basis.IDENTITY, o), 0.95, 0.85, 0.35, 10, Figuren.STEIN_HELL)
		if n > 0:
			var teile := int(vor.distance_to(o) / 0.9)
			for k in range(2, teile - 1):
				var q := vor.lerp(o, float(k) / teile)
				var platte := []
				for e in 6:
					platte.append(an(Vector2(q.x, q.z) - Vector2.from_angle(-e * TAU / 6) * 0.17, 0.16).origin)
				bau.faecher(platte, Color(0.4, 0.37, 0.35))
		vor = o

# Kleinster Abstand zweier Punkte in Metern, so wie die Kamera der Karte sie sieht (DrSteuerung.KarteEinpassen)
func engste() -> float:
	var eng := INF
	for i in punkte.size():
		for j in i:
			var d: Vector3 = punkte[i][2] - punkte[j][2]
			eng = minf(eng, Vector2(d.x, d.z * 0.82 - d.y * 0.572).length())
	return eng

func angaben() -> Dictionary:
	var aus := {"punkte": [], "namen": {}, "licht": {"himmel": "#598cd9", "horizont": "#bfd9eb", "unten": "#1a3359", "sonne": "#fff2d9", "dreh": [SONNE.x, SONNE.y, SONNE.z], "kraft": 1.05, "nebel": "#bfd9f2", "dichte": 0.0004}}
	for p in punkte:
		aus["punkte"].append([p[0], p[1], snappedf(p[2].x, 0.01), snappedf(p[2].y, 0.01), snappedf(p[2].z, 0.01)])
	for n in namen:
		aus["namen"][n] = [snappedf(namen[n].x, 0.01), snappedf(namen[n].y, 0.01), snappedf(namen[n].z, 0.01)]
	return aus
