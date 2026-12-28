# Die Insel Aeterna fuer die Missionskarte (Spielbild AEB-6 Nr. 4, szene_karte): Gelaende, Celestia, Obelisken, Wegpunkte.
# Ergebnis: ein Netz und die Angaben fuer das Spiel (Orte der Missionen und Gebietsnamen).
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
const VULKAN := Vector2(3, 17)

var bau := Bau.new()
var rausch := FastNoiseLite.new()
var punkte := []      # [Gebiet, Nummer ab 1, Ort]
var namen := {}

func _init() -> void:
	rausch.seed = 5
	rausch.frequency = 0.08
	gelaende()
	vulkan()
	natur()
	celestia()
	for g in GEBIETE:
		var hh := hoehe(g[1])
		if g[0] != "celestia":
			bau.zyl(an(g[1], -0.1), 0.9, 0.8, 0.3, 8, Figuren.STEIN)
			bau.kristall(Transform3D(Basis(Vector3.UP, PI / 4), Vector3(g[1].x, hh + 1.6, g[1].y)), 0.35, 1.6, 0.6, 4, g[3], 3.0)
		namen[g[0]] = Vector3(g[1].x, hh + 4.5, g[1].y + (-5.0 if g[0] == "celestia" else 0.0))
	missionen()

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

func hoehe(p: Vector2) -> float:
	var land := 1.0 - Vector2(p.x / 37.0, p.y / 24.0).length() - rausch.get_noise_2d(p.x * 0.7, p.y * 0.7) * 0.12
	if land < 0.0:
		return land * 6.0
	var g: Array = GEBIETE[gebiet(p)]
	var h: float = 0.4 + land * 2.0 + (rausch.get_noise_2d(p.x * 1.6, p.y * 1.6) * 0.5 + 0.5) * g[4] * minf(land * 4.0, 1.0)
	if g[0] == "ignis":
		h += maxf(0.0, 10.0 - p.distance_to(VULKAN) * 0.95)
	return h

func an(p: Vector2, dy := 0.0) -> Transform3D:
	return Transform3D(Basis.IDENTITY, Vector3(p.x, hoehe(p) + dy, p.y))

func bodenfarbe(a: Vector3, b: Vector3, c: Vector3) -> Color:
	var m := (a + b + c) / 3.0
	if m.y < 0.15:
		return Color(0.85, 0.78, 0.55) if m.y > -0.4 else Color(0.25, 0.45, 0.55)
	var g: Array = GEBIETE[gebiet(Vector2(m.x, m.z))]
	var f: Color = g[2]
	if g[0] == "frostfall" and m.y > 2.6:
		f = Color(0.95, 0.97, 1.0)
	elif g[0] == "azure" and m.y > 4.4:
		f = Color(0.92, 0.95, 1.0)
	elif g[0] == "ignis" and m.y > 6.5:
		f = Color(0.35, 0.12, 0.08)
	var steil := 1.0 - absf((b - a).cross(c - a).normalized().y)
	return f.darkened(steil * 0.5).lightened(maxf(0.0, rausch.get_noise_2d(m.x * 3.0, m.z * 3.0)) * 0.08)

func gelaende() -> void:
	var nx := 96
	var nz := 66
	var pk := []
	for j in nz + 1:
		var reihe := []
		for i in nx + 1:
			var p := Vector2(-40.0 + 80.0 * i / nx, -27.0 + 54.0 * j / nz)
			reihe.append(Vector3(p.x, hoehe(p), p.y))
		pk.append(reihe)
	for j in nz:
		for i in nx:
			var a: Vector3 = pk[j][i]
			var b: Vector3 = pk[j][i + 1]
			var c: Vector3 = pk[j + 1][i]
			var d: Vector3 = pk[j + 1][i + 1]
			if maxf(maxf(a.y, b.y), maxf(c.y, d.y)) < -0.5:
				continue   # liegt ganz unter dem Meer
			var unten := Vector3(a.x, -50, a.z)
			bau.dreieck(a, b, c, bodenfarbe(a, b, c), 0.0, 0.0, unten)
			bau.dreieck(b, d, c, bodenfarbe(b, d, c), 0.0, 0.0, unten)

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
	var rng := RandomNumberGenerator.new()
	rng.seed = 21
	for k in 900:
		var p := Vector2(rng.randf_range(-36, 36), rng.randf_range(-23, 23))
		var h := hoehe(p)
		if h < 0.4:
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
					bau.quader(Transform3D(Basis(Vector3.UP, rng.randf() * 3), an(p, 0.25).origin), Vector3(0.5, 0.6, 1.2), Color(0.55, 0.35, 0.25))

func celestia() -> void:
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
	punkte.append(["prolog", 1, Vector2(-17.5, -8.5)])
	for id in FOLGE:
		for i in GEBIETE.size():
			if GEBIETE[i][0] == id:
				for k in MISSIONEN:
					punkte.append([id, k + 1, GEBIETE[i][1] + Vector2.from_angle(-1.3 + k * 0.65 + i) * 3.6])
	var vor := Vector3.ZERO
	for n in punkte.size():
		var o := an(punkte[n][2], 0.05).origin
		punkte[n][2] = o + Vector3(0, 0.35, 0)
		bau.zyl(Transform3D(Basis.IDENTITY, o), 0.95, 0.85, 0.35, 10, Figuren.STEIN_HELL)
		if n > 0:
			var teile := int(vor.distance_to(o) / 0.9)
			for k in range(2, teile - 1):
				var q := vor.lerp(o, float(k) / teile)
				bau.zyl(an(Vector2(q.x, q.z), 0.1), 0.16, 0.16, 0.08, 5, Color(0.4, 0.37, 0.35))
		vor = o

func angaben() -> Dictionary:
	var aus := {"punkte": [], "namen": {}, "licht": {"himmel": "#598cd9", "horizont": "#bfd9eb", "unten": "#1a3359", "sonne": "#fff2d9", "dreh": [-55, -30, 0], "kraft": 1.15, "nebel": "#bfd9f2", "dichte": 0.002}}
	for p in punkte:
		aus["punkte"].append([p[0], p[1], snappedf(p[2].x, 0.01), snappedf(p[2].y, 0.01), snappedf(p[2].z, 0.01)])
	for n in namen:
		aus["namen"][n] = [snappedf(namen[n].x, 0.01), snappedf(namen[n].y, 0.01), snappedf(namen[n].z, 0.01)]
	return aus
