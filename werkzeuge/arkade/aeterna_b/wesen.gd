# Die 17 Wesen der Schatten-Welt mit Einzelheiten (AE-61 Punkt 11). Masse wie bisher (Grundriss-Pruefungen),
# alles in einem Netz je Wesen: kein zusaetzlicher Zeichenaufruf. Blick nach -z, Boden y = 0.
class_name Wesen
extends RefCounted

const GLUT := Color(0.72, 0.3, 1.0)
const KERN := Color(1.0, 0.45, 0.12)
const HORN := Color(0.62, 0.56, 0.8)
const PLATTE := Color(0.26, 0.24, 0.5)
const HAUT := Color(0.2, 0.14, 0.33)
const STAHL := Color(0.24, 0.22, 0.46)

static func baue(b: Bau, t: Transform3D, art: String, schritt: float) -> void:
	b.verlauf = 0.16
	match art:
		"schatten": _schatten(b, t, schritt)
		"laeufer": _laeufer(b, t, schritt)
		"schwinge": _schwinge(b, t, schritt)
		"schwarm": _schwarm(b, t, schritt)
		"schleicher": _schleicher(b, t, schritt)
		"golem": _golem(b, t, schritt)
		"irrgeist": _irrgeist(b, t, schritt)
		"netzweber": _netzweber(b, t, schritt)
		"brecher": _brecher(b, t, schritt)
		"rostwaechter": _rostwaechter(b, t, schritt)
		"baumwandler": _baumwandler(b, t, schritt)
		"panzerkaefer": _panzerkaefer(b, t, schritt)
		"schildkroete": _schildkroete(b, t, schritt)
		"krabbe": _krabbe(b, t, schritt)
		"glutkroete": _glutkroete(b, t, schritt)
		"aschehirsch": _aschehirsch(b, t, schritt)
		"lavaschnecke": _lavaschnecke(b, t, schritt)
		_:
			push_error("unbekannte Gegnerart " + art)
	b.verlauf = 0.0

# Auge mit Brauenwulst darueber
static func _augen(b: Bau, t: Transform3D, p: Vector3, abst: float, r: float, haut: Color, f := GLUT) -> void:
	for s: float in [-1.0, 1.0]:
		Form.kugel(b, t, p + Vector3(abst * s, 0, 0), Vector3(r, r * 0.8, r), f, Basis.IDENTITY, 2, 5, 6.0)
		Form.keil(b, t, p + Vector3(abst * s, r * 0.6, -r * 0.3), Vector2(r * 2.6, r * 2.4), Vector2(r * 1.6, r * 1.6), r * 0.7, haut.lightened(0.08), Form.rz(-0.35 * s))

# Kopf mit Schnauze, offenem Unterkiefer und Zaehnen; p = Ansatz hinten, gr = halbe Masse des Schaedels
static func _echsenkopf(b: Bau, t: Transform3D, p: Vector3, gr: Vector3, haut: Color, neig := 0.0) -> void:
	var k := Transform3D(t.basis * Form.rx(neig), t * p)
	Form.kugel(b, k, Vector3(0, 0, -gr.z * 0.5), Vector3(gr.x, gr.y, gr.z * 0.6), haut, Basis.IDENTITY, 3, 7)
	Form.keil(b, k, Vector3(0, -gr.y * 0.15, -gr.z * 1.25), Vector2(gr.x * 1.15, gr.z * 1.3), Vector2(gr.x * 0.8, gr.z * 1.1), gr.y * 0.75, haut.lightened(0.05), Form.rx(0.06))
	Form.keil(b, k, Vector3(0, -gr.y * 0.72, -gr.z * 1.12), Vector2(gr.x * 0.8, gr.z * 1.1), Vector2(gr.x * 1.0, gr.z * 1.2), gr.y * 0.3, haut.darkened(0.2), Form.rx(-0.18))
	for s: float in [-1.0, 1.0]:
		Form.zaehne(b, k, Vector3(gr.x * 0.52 * s, -gr.y * 0.12, -gr.z * 1.85), Vector3(gr.x * 0.52 * s, -gr.y * 0.12, -gr.z * 0.9), Vector3(0, -gr.y * 0.4, 0), gr.y * 0.11, 3)
		Form.dorn(b, k, Vector3(gr.x * 0.5 * s, gr.y * 0.75, -gr.z * 0.25), Vector3(gr.x * 0.5 * s, gr.y * 0.75, gr.z * 0.9), gr.y * 0.24, HORN, 4)
	_augen(b, k, Vector3(0, gr.y * 0.45, -gr.z * 0.95), gr.x * 0.66, gr.y * 0.3, haut)

# Bein ueber Huefte, Knie, Ferse, Fuss mit drei Krallen
static func _bein(b: Bau, t: Transform3D, pkt: Array, rad: Array, haut: Color, kralle := 0.09, seg := 5) -> void:
	Form.rohr(b, t, pkt, rad, haut, seg, 0.0, false, haut.darkened(0.2))
	var f: Vector3 = pkt[pkt.size() - 1]
	var r: float = rad[rad.size() - 1]
	Form.keil(b, t, Vector3(f.x, 0.0, f.z - r * 0.8), Vector2(r * 3.0, r * 4.4), Vector2(r * 1.8, r * 2.4), r * 1.3, haut.darkened(0.15))
	if kralle > 0.0:
		Form.krallen(b, t, Vector3(f.x, r * 0.5, f.z - r * 2.6), Vector3(0, -r * 0.35, -kralle), Vector3(r * 1.1, 0, 0), r * 0.42, HORN)

static func _schatten(b: Bau, t: Transform3D, schritt: float) -> void:
	var haut := Color(0.17, 0.12, 0.27)
	var y := 0.4
	# Rumpf mit Brust, Bauch heller, Hals
	Form.rohr(b, t, [Vector3(0, y + 0.1, -0.72), Vector3(0, y + 0.03, -0.4), Vector3(0, y, 0.05), Vector3(0, y + 0.02, 0.5), Vector3(0, y, 0.78)], [0.17, 0.29, 0.33, 0.27, 0.17], haut, 8)
	Form.rohr(b, t, [Vector3(0, y - 0.13, -0.6), Vector3(0, y - 0.2, 0.0), Vector3(0, y - 0.12, 0.6)], [0.12, 0.2, 0.1], haut.lightened(0.18), 6)
	_echsenkopf(b, t, Vector3(0, y + 0.17, -0.72), Vector3(0.2, 0.15, 0.3), haut.lightened(0.04), 0.1)
	for s: float in [-1.0, 1.0]:
		for vorn in [true, false]:
			var z := -0.42 if vorn else 0.42
			var ph := schritt + (0.0 if (vorn == (s > 0)) else PI)
			_bein(b, t, [Vector3(0.22 * s, y + 0.04, z), Vector3(0.5 * s, y * 0.8 + 0.08 * sin(ph), z - 0.18 * cos(ph)), Vector3(0.52 * s, 0.05, z + 0.05 - 0.28 * cos(ph))], [0.12, 0.075, 0.05], haut)
			Form.kugel(b, t, Vector3(0.27 * s, y + 0.07, z), Vector3(0.12, 0.13, 0.17), haut.lightened(0.06), Basis.IDENTITY, 3, 6)
	var sw := [Vector3(0, y, 0.72)]
	for i in 4:
		sw.append(Vector3(0.18 * sin(schritt + i), y - 0.075 * (i + 1), 0.72 + 0.38 * (i + 1)))
	Form.rohr(b, t, sw, [0.18, 0.14, 0.1, 0.06, 0.0], haut, 6)
	# Kamm: grosse Glutstacheln mit Schuppenplatte am Fuss, bis auf den Schwanz
	for i in 8:
		var z2 := -0.72 + i * 0.25
		var hh := y + 0.29 - absf(z2 + 0.05) * 0.14
		Form.keil(b, t, Vector3(0, hh - 0.05, z2), Vector2(0.17, 0.2), Vector2(0.06, 0.08), 0.08, haut.lightened(0.14))
		Form.dorn(b, t, Vector3(0, hh, z2), Vector3(0, 0.24 - i * 0.016, 0.14), 0.06, GLUT, 4, 2.2)
	for s: float in [-1.0, 1.0]:
		for i in 3:
			Form.kasten(b, t, Vector3(0.315 * s, y + 0.06, -0.12 + i * 0.16), Vector3(0.02, 0.16, 0.035), GLUT, Form.rx(0.5) * Form.rz(0.25 * s), 2.0)

static func _laeufer(b: Bau, t: Transform3D, schritt: float) -> void:
	var haut := Color(0.21, 0.15, 0.32)
	Form.rohr(b, t, [Vector3(0, 0.98, 0.55), Vector3(0, 1.0, 0.3), Vector3(0, 1.08, -0.05), Vector3(0, 1.17, -0.38), Vector3(0, 1.38, -0.6), Vector3(0, 1.58, -0.72)], [0.13, 0.23, 0.27, 0.2, 0.12, 0.1], haut, 7)
	Form.rohr(b, t, [Vector3(0, 0.86, 0.3), Vector3(0, 0.9, -0.1), Vector3(0, 1.05, -0.42), Vector3(0, 1.32, -0.68)], [0.1, 0.17, 0.12, 0.05], haut.lightened(0.2), 5)
	_echsenkopf(b, t, Vector3(0, 1.62, -0.68), Vector3(0.13, 0.12, 0.22), haut.lightened(0.04), -0.05)
	for s: float in [-1.0, 1.0]:
		var ph := schritt + (0.0 if s > 0 else PI)
		Form.kugel(b, t, Vector3(0.18 * s, 0.93, 0.12), Vector3(0.13, 0.22, 0.2), haut.lightened(0.05), Basis.IDENTITY, 3, 6)
		_bein(b, t, [Vector3(0.18 * s, 0.98, 0.1), Vector3(0.2 * s, 0.62, -0.18 + 0.15 * sin(ph)), Vector3(0.2 * s, 0.27, 0.12 + 0.1 * sin(ph)), Vector3(0.2 * s, 0.05, -0.08 + 0.22 * sin(ph))], [0.14, 0.085, 0.05, 0.045], haut, 0.11)
		Form.rohr(b, t, [Vector3(0.15 * s, 1.16, -0.36), Vector3(0.23 * s, 0.98, -0.34), Vector3(0.2 * s, 0.9, -0.52)], [0.055, 0.04, 0.03], haut, 4)
		Form.krallen(b, t, Vector3(0.2 * s, 0.9, -0.52), Vector3(0, -0.05, -0.1), Vector3(0.03, 0, 0), 0.016, HORN)
		# Glutstreifen an der Flanke
		for i in 3:
			Form.kasten(b, t, Vector3(0.245 * s, 1.09 - i * 0.012, -0.16 + i * 0.15), Vector3(0.025, 0.17, 0.03), GLUT, Form.rx(0.55) * Form.rz(0.2 * s), 2.0)
	var sw := [Vector3(0, 0.99, 0.5)]
	for i in 5:
		sw.append(Vector3(0.12 * sin(schritt + i), 1.02 + 0.045 * i, 0.5 + 0.34 * (i + 1)))
	Form.rohr(b, t, sw, [0.14, 0.11, 0.08, 0.055, 0.03, 0.0], haut, 5)
	# Federkamm vom Nacken bis zum Schwanz
	for i in 7:
		var q: Array = [[1.66, -0.6, 0.24], [1.5, -0.55, 0.26], [1.36, -0.36, 0.26], [1.34, -0.1, 0.24], [1.28, 0.14, 0.2], [1.2, 0.38, 0.17], [1.12, 0.66, 0.14]][i]
		Form.platte(b, Form.lage(t, Vector3(0, q[0] - 0.06, q[1]), Form.ry(-PI / 2)), [Vector2(-0.05, 0), Vector2(0.06, 0), Vector2(0.16, q[2]), Vector2(0.02, q[2] * 0.6)], 0.03, GLUT, null, 1.8)

static func _schwinge(b: Bau, t: Transform3D, schritt: float) -> void:
	var haut := Color(0.21, 0.14, 0.33)
	var hell := Color(0.4, 0.22, 0.56)
	var hh := 0.15 * sin(schritt)
	Form.rohr(b, t, [Vector3(0, hh + 0.05, -0.42), Vector3(0, hh, -0.18), Vector3(0, hh - 0.02, 0.2), Vector3(0, hh, 0.5)], [0.12, 0.22, 0.17, 0.07], haut, 7)
	Form.kugel(b, t, Vector3(0, hh - 0.05, -0.16), Vector3(0.17, 0.17, 0.22), haut.lightened(0.2), Basis.IDENTITY, 3, 7)
	Form.kugel(b, t, Vector3(0, hh + 0.09, -0.54), Vector3(0.14, 0.13, 0.17), haut.lightened(0.05), Basis.IDENTITY, 4, 7)
	Form.keil(b, t, Vector3(0, hh, -0.73), Vector2(0.13, 0.14), Vector2(0.09, 0.11), 0.08, haut.lightened(0.14))
	Form.zaehne(b, t, Vector3(-0.05, hh + 0.01, -0.79), Vector3(0.05, hh + 0.01, -0.79), Vector3(0, -0.08, 0), 0.018, 2)
	_augen(b, t, Vector3(0, hh + 0.13, -0.67), 0.075, 0.038, haut)
	for s: float in [-1.0, 1.0]:
		# Ohren mit heller Innenseite
		Form.platte(b, Form.lage(t, Vector3(0.09 * s, hh + 0.17, -0.5), Form.rz(-0.35 * s)), [Vector2(-0.075, 0), Vector2(0.075, 0), Vector2(0.03 * s, 0.3)], 0.04, haut, hell)
		var schlag := 0.8 * sin(schritt * 2.0)
		var sh := Vector3(0.15 * s, hh + 0.08, -0.15)
		var ell := Vector3(0.9 * s, hh + 0.45 + schlag, -0.25)
		var spitze := Vector3(2.0 * s, hh + 0.2 + schlag * 1.6, 0.05)
		var f1 := Vector3(1.75 * s, hh - 0.02 + schlag, 0.5)
		var f2 := Vector3(1.35 * s, hh - 0.12 + schlag * 0.8, 0.72)
		var f3 := Vector3(0.9 * s, hh - 0.15 + schlag * 0.45, 0.8)
		var hueft := Vector3(0.16 * s, hh - 0.03, 0.38)
		Form.rohr(b, t, [sh, sh.lerp(ell, 0.5) + Vector3(0, 0.03, -0.05), ell], [0.075, 0.05, 0.045], haut, 5)
		Form.rohr(b, t, [ell, ell.lerp(spitze, 0.5) + Vector3(0, 0.06, -0.06), spitze], [0.04, 0.03, 0.0], haut, 4)
		Form.dorn(b, t, ell, Vector3(0.03 * s, 0.16, -0.14), 0.035, HORN, 4)
		var f := [spitze, f1, f2, f3]
		for i in range(1, 4):
			Form.rohr(b, t, [ell, ell.lerp(f[i], 0.55) + Vector3(0, 0.05, 0), f[i]], [0.03, 0.022, 0.0], haut, 3)
		# Flughaut je Feld mit eingezogenem Saum
		var felder := [[ell, spitze, f1], [ell, f1, f2], [ell, f2, f3], [ell, f3, hueft]]
		for i in felder.size():
			var fe: Array = felder[i]
			var m: Vector3 = (fe[1] + fe[2]) * 0.5
			m = m.lerp(fe[0], 0.2)
			var fa: Color = hell.darkened(0.12 * (i % 2))
			b.faecher([t * fe[0], t * fe[1], t * m, t * fe[2]], fa, 0.5)
		b.faecher([t * ell, t * hueft, t * sh], hell.darkened(0.1), 0.4)
		# Fuesse mit Krallen
		Form.rohr(b, t, [Vector3(0.08 * s, hh - 0.1, 0.3), Vector3(0.1 * s, hh - 0.26, 0.38)], [0.04, 0.025], haut, 4)
		Form.krallen(b, t, Vector3(0.1 * s, hh - 0.26, 0.38), Vector3(0, -0.09, -0.05), Vector3(0.03, 0, 0), 0.015, HORN)
	Form.rohr(b, t, [Vector3(0, hh, 0.45), Vector3(0.03, hh - 0.12, 0.85), Vector3(0, hh - 0.28, 1.2)], [0.07, 0.04, 0.02], haut, 5)
	Form.platte(b, Form.lage(t, Vector3(0, hh - 0.28, 1.18), Form.rx(PI / 2 + 0.3)), [Vector2(0, 0), Vector2(0.13, 0.13), Vector2(0, 0.3), Vector2(-0.13, 0.13)], 0.03, GLUT, null, 1.5)
	for i in 4:
		Form.dorn(b, t, Vector3(0, hh + 0.2 - i * 0.015, -0.2 + i * 0.17), Vector3(0, 0.12, 0.08), 0.035, GLUT, 3, 2.0)

static func _schwarm(b: Bau, t: Transform3D, schritt: float) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = 17
	for i in 16:
		var p := Vector3(rng.randf_range(-0.9, 0.9), 1.3 + rng.randf_range(-0.6, 0.6), rng.randf_range(-0.9, 0.9))
		var w := rng.randf() * TAU
		var tt := Transform3D(t.basis * Basis(Vector3.UP, w) * Basis.from_scale(Vector3.ONE * rng.randf_range(1.15, 1.6)), t * p)
		var koerper := Color(0.2, 0.13, 0.3)
		var fl := Color(0.44, 0.23, 0.64) if i % 3 != 0 else Color(0.34, 0.24, 0.72)
		Form.rohr(b, tt, [Vector3(0, 0, -0.1), Vector3(0, 0.01, -0.02), Vector3(0, -0.02, 0.16)], [0.03, 0.055, 0.0], koerper, 4)
		Form.kugel(b, tt, Vector3(0, 0.015, -0.12), Vector3.ONE * 0.04, koerper.lightened(0.1), Basis.IDENTITY, 2, 4)
		var schlag := 0.5 * sin(schritt * 3.0 + i)
		for s: float in [-1.0, 1.0]:
			# Vorder- und Hinterfluegel, Augenfleck, Fuehler
			b.faecher([tt * Vector3(0.03 * s, 0.02, -0.06), tt * Vector3(0.2 * s, 0.1 + schlag * 0.2, -0.17), tt * Vector3(0.3 * s, 0.13 + schlag * 0.25, -0.08), tt * Vector3(0.2 * s, 0.07 + schlag * 0.15, 0.03)], fl, 0.8)
			b.faecher([tt * Vector3(0.03 * s, 0.02, -0.01), tt * Vector3(0.2 * s, 0.05 + schlag * 0.15, 0.05), tt * Vector3(0.15 * s, 0.02 + schlag * 0.1, 0.17)], fl.darkened(0.2), 0.6)
			var fm := tt * Vector3(0.19 * s, 0.1 + schlag * 0.18, -0.08)
			var o := tt.basis * Vector3(0, 0.006, 0)
			b.dreieck(fm + o + tt.basis * Vector3(0.03, 0, 0), fm + o + tt.basis * Vector3(-0.02, 0, 0.03), fm + o + tt.basis * Vector3(-0.02, 0, -0.03), GLUT, 4.0)
			Form.dorn(b, tt, Vector3(0.015 * s, 0.04, -0.14), Vector3(0.06 * s, 0.07, -0.08), 0.008, koerper.lightened(0.3), 3)
			Form.kasten(b, tt, Vector3(0.025 * s, 0.025, -0.15), Vector3.ONE * 0.022, GLUT, Basis.IDENTITY, 6.0)

static func _schleicher(b: Bau, t: Transform3D, schritt: float) -> void:
	var haut := Color(0.55, 1.0, 0.75) if Figuren.alte_farben else Figuren.SCHLEICHER_HAUT
	var pkt := [Vector3(0.28 * sin(schritt - 0.8), 0.1, 1.95)]
	var rad := [0.0]
	for i in 12:
		pkt.append(Vector3(0.28 * sin(schritt + i * 0.66), 0.18 + (0.0 if i < 8 else (i - 7) * 0.14), 1.7 - i * 0.26))
		rad.append(0.1 + i * 0.0145)
	Form.rohr(b, t, pkt, rad, haut, 6)
	# Schuppenbaender und Rueckenkamm
	for i in range(1, 11):
		var p: Vector3 = pkt[i]
		var d: Vector3 = (pkt[i + 1] - pkt[i - 1]).normalized()
		var r: float = rad[i]
		Form.rohr(b, t, [p - d * 0.03, p + d * 0.03], [r * 1.12, r * 1.12], haut.lightened(0.22), 6)
		Form.dorn(b, t, p + Vector3(0, r * 0.9, 0), Vector3(0, 0.13, 0.1), 0.035, GLUT, 3, 1.5)
	var kopf := Transform3D(t.basis, t * pkt[12])
	Form.kugel(b, kopf, Vector3(0, 0.08, -0.13), Vector3(0.18, 0.11, 0.24), haut, Basis.IDENTITY, 4, 7)
	Form.keil(b, kopf, Vector3(0, 0.02, -0.36), Vector2(0.2, 0.2), Vector2(0.13, 0.14), 0.1, haut.lightened(0.08))
	for s: float in [-1.0, 1.0]:
		# Haube mit Rippen
		var a := Vector3(0.05 * s, 0.1, 0.02)
		var h := [Vector3(0.14 * s, 0.4, 0.08), Vector3(0.4 * s, 0.3, 0.12), Vector3(0.44 * s, 0.02, 0.18), Vector3(0.26 * s, -0.22, 0.2), Vector3(0.06 * s, -0.2, 0.1)]
		for i in 4:
			b.dreieck(kopf * a, kopf * h[i], kopf * h[i + 1], haut.darkened(0.12 + 0.1 * (i % 2)), 0.3)
		for i in 3:
			Form.rohr(b, kopf, [a, h[i + 1] * 1.02], [0.02, 0.0], haut.lightened(0.25), 3)
		Form.dorn(b, kopf, Vector3(0.05 * s, 0.03, -0.42), Vector3(0, -0.13, 0.03), 0.018, Color(0.9, 0.86, 1.0), 3)
	Form.rohr(b, kopf, [Vector3(0, 0.02, -0.44), Vector3(0, 0.0, -0.58)], [0.012, 0.01], GLUT, 3, 1.0)
	for s: float in [-1.0, 1.0]:
		Form.dorn(b, kopf, Vector3(0, 0.0, -0.58), Vector3(0.05 * s, -0.01, -0.08), 0.01, GLUT, 3, 1.0)
	_augen(b, kopf, Vector3(0, 0.15, -0.28), 0.09, 0.04, haut)

static func _golem(b: Bau, t: Transform3D, schritt: float) -> void:
	var stein := Color(0.29, 0.27, 0.43)
	# Rumpf aus Bloecken mit Spalten, Glut dazwischen
	Form.kasten(b, t, Vector3(0, 1.5, 0.02), Vector3(1.0, 0.95, 0.6), GLUT.darkened(0.45), Form.rx(0.15), 1.2)
	for s: float in [-1.0, 1.0]:
		Form.block(b, t, Vector3(0.33 * s, 1.72, -0.1), Vector3(0.62, 0.62, 0.72), stein.lightened(0.04 * (1.0 + s)), Form.rx(0.15) * Form.rz(-0.06 * s), 0.25)
		Form.block(b, t, Vector3(0.27 * s, 1.22, -0.02), Vector3(0.5, 0.38, 0.66), stein.darkened(0.08), Form.rx(0.1) * Form.rz(0.05 * s), 0.25)
		Form.block(b, t, Vector3(0.3 * s, 1.78, 0.3), Vector3(0.55, 0.7, 0.35), stein.darkened(0.04), Form.rx(0.2), 0.25)
	Form.block(b, t, Vector3(0, 0.86, 0.05), Vector3(0.9, 0.36, 0.6), stein.darkened(0.14), Basis.IDENTITY, 0.25)
	# Kopf: Block mit Stirnplatte, Kiefer, Hoernern aus Stein
	Form.block(b, t, Vector3(0, 2.26, -0.25), Vector3(0.46, 0.4, 0.44), stein.lightened(0.06), Form.rx(0.2), 0.25)
	Form.kasten(b, t, Vector3(0, 2.38, -0.5), Vector3(0.5, 0.1, 0.12), stein.lightened(0.16), Form.rx(0.2))
	Form.kasten(b, t, Vector3(0, 2.09, -0.46), Vector3(0.36, 0.12, 0.14), stein.darkened(0.12), Form.rx(0.2))
	for s: float in [-1.0, 1.0]:
		Form.kugel(b, t, Vector3(0.12 * s, 2.28, -0.48), Vector3(0.06, 0.04, 0.04), GLUT, Basis.IDENTITY, 2, 5, 6.0)
		Form.dorn(b, t, Vector3(0.22 * s, 2.4, -0.2), Vector3(0.2 * s, 0.2, 0.05), 0.08, stein.lightened(0.18), 4)
		var ph := schritt + (0.0 if s > 0 else PI)
		var hz := -0.35 + 0.15 * sin(ph)
		Form.block(b, t, Vector3(0.87 * s, 1.97, -0.04), Vector3(0.56, 0.48, 0.58), stein.lightened(0.1), Form.rz(-0.3 * s), 0.3)
		for k in 2:
			Form.dorn(b, t, Vector3((0.8 + 0.2 * k) * s, 2.16 - 0.07 * k, 0.02 + 0.1 * k), Vector3(0.1 * s, 0.24, 0.06), 0.08, GLUT, 4, 1.8)
		Form.rohr(b, t, [Vector3(0.92 * s, 1.75, -0.05), Vector3(0.98 * s, 1.35, hz * 0.5), Vector3(1.0 * s, 0.95, hz)], [0.19, 0.17, 0.2], stein.darkened(0.06), 6)
		Form.rohr(b, t, [Vector3(0.975 * s, 1.42, hz * 0.42), Vector3(0.985 * s, 1.3, hz * 0.6)], [0.21, 0.21], GLUT, 6, 2.5)
		Form.block(b, t, Vector3(1.02 * s, 0.66, hz), Vector3(0.5, 0.42, 0.48), stein, Basis.IDENTITY, 0.25)
		for k in 3:
			Form.kasten(b, t, Vector3((0.86 + 0.16 * k) * s, 0.4, hz - 0.14), Vector3(0.13, 0.2, 0.2), stein.darkened(0.12), Form.rx(0.25))
		Form.kasten(b, t, Vector3(1.02 * s, 0.68, hz - 0.245), Vector3(0.2, 0.05, 0.02), GLUT, Basis.IDENTITY, 4.0)
		var fz := 0.1 - 0.12 * sin(ph)
		Form.block(b, t, Vector3(0.3 * s, 0.5, fz), Vector3(0.36, 0.34, 0.4), stein.darkened(0.08), Basis.IDENTITY, 0.25)
		Form.block(b, t, Vector3(0.31 * s, 0.17, fz - 0.05), Vector3(0.44, 0.34, 0.54), stein.darkened(0.16), Basis.IDENTITY, 0.25)
	# Runen auf der Brust
	var rt := Form.lage(t, Vector3(0, 1.72, -0.475), Form.ry(PI) * Form.rx(-0.15))
	Form.zeichen(b, rt, [[Vector2(-0.34, 0.16), Vector2(-0.34, -0.16), Vector2(-0.2, 0.0), Vector2(-0.34, 0.16)], [Vector2(-0.08, -0.18), Vector2(0.0, 0.18), Vector2(0.08, -0.18)], [Vector2(0.22, 0.16), Vector2(0.36, 0.05), Vector2(0.22, -0.04), Vector2(0.36, -0.17)]], 0.045, GLUT, 4.5)

static func _irrgeist(b: Bau, t: Transform3D, schritt: float) -> void:
	var hh := 0.5 + 0.12 * sin(schritt)
	var mantel := Color(0.62, 0.55, 0.85) if Figuren.alte_farben else Figuren.IRRGEIST_MANTEL
	# Kutte mit Falten: Radius wechselt je Kante
	var ringe := []
	var profil := [Vector2(0.56, 0.0), Vector2(0.42, 0.45), Vector2(0.31, 0.95), Vector2(0.27, 1.25), Vector2(0.12, 1.42)]
	for p in profil:
		var ring := []
		for k in 12:
			var w := TAU * k / 12.0
			var r: float = p.x * (1.0 + (0.13 if k % 2 == 0 else -0.1) * (1.0 - p.y / 1.5))
			ring.append(t * Vector3(cos(w) * r, hh + p.y, sin(w) * r))
		ringe.append(ring)
	for i in 4:
		for k in 12:
			var l := (k + 1) % 12
			b.viereck(ringe[i][k], ringe[i][l], ringe[i + 1][l], ringe[i + 1][k], mantel.darkened(0.16 * (k % 2)), 0.9, 0.0, t * Vector3(0, hh + 0.7, 0))
	# ausgefranster Saum in zwei Laengen
	for k in 12:
		var a: Vector3 = ringe[0][k]
		var c: Vector3 = ringe[0][(k + 1) % 12]
		var tief := (0.46 if k % 3 == 0 else 0.26) + 0.08 * sin(schritt + k)
		b.dreieck(a, (a + c) * 0.5 - t.basis.y * tief, c, mantel.darkened(0.22), 0.8)
	# Kapuze mit Zipfel, dunkles Gesicht, Lichtaugen
	Form.kugel(b, t, Vector3(0, hh + 1.56, -0.02), Vector3(0.31, 0.35, 0.31), mantel, Basis.IDENTITY, 4, 8, 0.9)
	Form.rohr(b, t, [Vector3(0, hh + 1.75, 0.12), Vector3(0, hh + 1.8, 0.36), Vector3(0, hh + 1.62, 0.52)], [0.18, 0.09, 0.0], mantel.darkened(0.1), 6, 0.8)
	Form.kugel(b, t, Vector3(0, hh + 1.52, -0.2), Vector3(0.21, 0.24, 0.14), Color(0.05, 0.02, 0.1), Basis.IDENTITY, 3, 7)
	for s: float in [-1.0, 1.0]:
		Form.kugel(b, t, Vector3(0.08 * s, hh + 1.56, -0.32), Vector3(0.045, 0.03, 0.03), Color(0.85, 0.95, 1.0), Form.rz(-0.35 * s), 2, 5, 6.0)
		var ph := schritt + s
		Form.rohr(b, t, [Vector3(0.22 * s, hh + 1.22, -0.05), Vector3(0.5 * s, hh + 0.95, -0.25), Vector3(0.7 * s, hh + 0.75 + 0.05 * sin(ph), -0.5)], [0.09, 0.08, 0.13], mantel.lightened(0.05), 5, 0.9)
		Form.krallen(b, t, Vector3(0.7 * s, hh + 0.75 + 0.05 * sin(ph), -0.5), Vector3(0.02 * s, -0.12, -0.18), Vector3(0.05, 0, 0), 0.022, Color(0.72, 0.66, 1.0), 4)
	# gefangenes Licht vor der Brust: Kristall im Drahtring, Kette
	Form.kugel(b, t, Vector3(0, hh + 0.8, -0.44), Vector3(0.09, 0.13, 0.09), Color(0.85, 0.95, 1.0), Basis.IDENTITY, 2, 5, 5.0)
	for s: float in [-1.0, 1.0]:
		Form.rohr(b, t, [Vector3(0.0, hh + 0.94, -0.44), Vector3(0.14 * s, hh + 1.2, -0.26)], [0.014, 0.014], GLUT, 3, 2.0)
	# Rune auf dem Ruecken
	Form.zeichen(b, Form.lage(t, Vector3(0, hh + 0.72, 0.41), Form.rx(-0.22)), [[Vector2(0, 0.22), Vector2(0, -0.22)], [Vector2(-0.12, 0.1), Vector2(0, -0.02), Vector2(0.12, 0.1)]], 0.035, GLUT, 3.0)

static func _netzweber(b: Bau, t: Transform3D, schritt: float) -> void:
	var haut := Color(0.21, 0.13, 0.42)
	var ab := Form.kugel(b, t, Vector3(0, 0.76, 0.48), Vector3(0.55, 0.46, 0.66), haut, Basis.IDENTITY, 6, 9)
	# Zeichnung auf dem Hinterleib: Sanduhr und Rippen
	Form.naht(b, ab, [Vector3(-0.35, 0.8, -0.55), Vector3(0.0, 0.95, 0.0), Vector3(0.35, 0.8, -0.55), Vector3(-0.35, 0.8, -0.55)], 0.06, GLUT, 3.0, 1.07)
	Form.naht(b, ab, [Vector3(-0.35, 0.75, 0.6), Vector3(0.0, 0.95, 0.0), Vector3(0.35, 0.75, 0.6), Vector3(-0.35, 0.75, 0.6)], 0.06, GLUT, 3.0, 1.07)
	for s: float in [-1.0, 1.0]:
		for i in 3:
			Form.naht(b, ab, [Vector3(0.5 * s, 0.75, -0.5 + i * 0.5), Vector3(0.95 * s, 0.25, -0.45 + i * 0.5)], 0.045, haut.lightened(0.25), 0.0, 1.02)
	for i in 3:
		Form.dorn(b, t, Vector3(0.1 * (i - 1), 0.62, 1.1), Vector3(0.05 * (i - 1), -0.03, 0.14), 0.05, haut.darkened(0.2), 4)
	Form.kugel(b, t, Vector3(0, 0.6, -0.33), Vector3(0.31, 0.25, 0.35), haut.lightened(0.06), Basis.IDENTITY, 4, 7)
	Form.keil(b, t, Vector3(0, 0.74, -0.22), Vector2(0.4, 0.4), Vector2(0.22, 0.24), 0.12, haut.lightened(0.16))
	# acht Augen, Kieferklauen, Taster
	for s: float in [-1.0, 1.0]:
		for k in 4:
			Form.kugel(b, t, Vector3((0.055 + k * 0.055) * s, 0.69 + (k % 2) * 0.075, -0.65 + k * 0.035), Vector3.ONE * (0.045 if k == 0 else 0.03), GLUT, Basis.IDENTITY, 2, 4, 6.0)
		Form.rohr(b, t, [Vector3(0.09 * s, 0.55, -0.6), Vector3(0.12 * s, 0.42, -0.74), Vector3(0.05 * s, 0.26, -0.76)], [0.075, 0.055, 0.0], HORN, 5)
		Form.rohr(b, t, [Vector3(0.2 * s, 0.56, -0.55), Vector3(0.27 * s, 0.62, -0.8), Vector3(0.2 * s, 0.42, -0.92)], [0.04, 0.032, 0.02], haut, 4)
		for k in 4:
			var z := -0.55 + k * 0.22
			var ph := schritt + k * 1.1 + (0.0 if s > 0 else PI)
			var an := Vector3(0.2 * s, 0.6, z * 0.5 - 0.2)
			var knie := Vector3((0.85 + 0.05 * k) * s, 1.05 + 0.08 * sin(ph), z * 1.3 - 0.2)
			var fuss := Vector3((1.25 + 0.05 * k) * s, 0.0, z * 1.7 - 0.2 + 0.12 * cos(ph))
			var mitte := knie.lerp(fuss, 0.5) + Vector3(0.06 * s, 0.05, 0)
			Form.rohr(b, t, [an, knie, mitte, fuss], [0.07, 0.055, 0.04, 0.0], haut.lightened(0.04), 5)
			Form.rohr(b, t, [knie.lerp(an, 0.1), knie.lerp(mitte, 0.14)], [0.07, 0.065], GLUT.darkened(0.25), 5, 1.2)
			Form.dorn(b, t, knie, Vector3(0.04 * s, 0.15, 0), 0.035, HORN, 3)
	b.glied(t * Vector3(0, 0.6, 1.15), t * Vector3(0, 0.05, 1.7), 0.02, 0.01, Color(0.85, 0.8, 0.95), 4, 1.5)

static func _brecher(b: Bau, t: Transform3D, schritt: float) -> void:
	var haut := Color(0.24, 0.16, 0.35)
	var pl := Color(0.33, 0.24, 0.5)
	Form.rohr(b, t, [Vector3(0, 0.95, 1.1), Vector3(0, 1.0, 0.85), Vector3(0, 1.0, 0.3), Vector3(0, 1.06, -0.3), Vector3(0, 1.0, -0.75)], [0.22, 0.52, 0.68, 0.7, 0.42], haut, 9)
	Form.kugel(b, t, Vector3(0, 0.8, 0.1), Vector3(0.6, 0.48, 0.85), haut.lightened(0.12), Basis.IDENTITY, 4, 8)
	Form.kugel(b, t, Vector3(0, 0.95, -0.9), Vector3(0.42, 0.42, 0.42), haut.lightened(0.05), Basis.IDENTITY, 4, 8)
	# Rueckenpanzer: ueberlappende Platten in drei Reihen, Glutfuge dazwischen
	for i in 5:
		var z := -0.55 + i * 0.35
		var hy := 1.72 - absf(i - 1.4) * 0.05
		Form.keil(b, t, Vector3(0, hy - 0.05, z), Vector2(0.62, 0.42), Vector2(0.3, 0.2), 0.16, pl.lightened(0.03 * i), Form.rx(-0.25))
		for s: float in [-1.0, 1.0]:
			Form.keil(b, t, Vector3(0.47 * s, hy - 0.26, z), Vector2(0.5, 0.4), Vector2(0.3, 0.2), 0.12, pl.darkened(0.08), Form.rz(-0.8 * s) * Form.rx(-0.25))
			Form.kasten(b, t, Vector3(0.28 * s, hy - 0.05, z + 0.02), Vector3(0.035, 0.05, 0.34), GLUT, Form.rz(-0.4 * s), 2.5)
	# Kopfschild (Rammbock) mit Nieten-Rand, drei Hoerner
	var ks := Form.lage(t, Vector3(0, 1.05, -1.2), Form.rx(-0.25))
	Form.platte(b, ks, [Vector2(-0.3, -0.34), Vector2(0.3, -0.34), Vector2(0.44, 0.0), Vector2(0.36, 0.3), Vector2(0.0, 0.42), Vector2(-0.36, 0.3), Vector2(-0.44, 0.0)], 0.16, Color(0.42, 0.37, 0.6), HORN)
	Form.zeichen(b, Form.lage(ks, Vector3(0, 0, -0.085), Form.ry(PI)), [[Vector2(-0.2, 0.18), Vector2(0, -0.02), Vector2(0.2, 0.18)], [Vector2(0, -0.02), Vector2(0, -0.24)]], 0.04, GLUT, 3.0)
	for s: float in [-1.0, 1.0]:
		Form.rohr(b, t, [Vector3(0.3 * s, 1.12, -1.22), Vector3(0.42 * s, 1.16, -1.5), Vector3(0.36 * s, 1.36, -1.76)], [0.12, 0.085, 0.0], HORN, 6, 0.0, false, HORN.lightened(0.25))
		Form.dorn(b, t, Vector3(0.18 * s, 0.72, -1.2), Vector3(0.05 * s, 0.1, -0.24), 0.05, HORN.lightened(0.1), 4)
		Form.kugel(b, t, Vector3(0.36 * s, 1.0, -1.08), Vector3(0.05, 0.045, 0.06), GLUT, Basis.IDENTITY, 2, 5, 6.0)
		Form.dorn(b, t, Vector3(0.36 * s, 1.3, -0.85), Vector3(0.22 * s, 0.1, 0.12), 0.09, haut, 4)
		for vorn in [true, false]:
			var z := -0.45 if vorn else 0.6
			var ph := schritt + (0.0 if (vorn == (s > 0)) else PI)
			var fz := z - 0.2 * cos(ph)
			Form.kugel(b, t, Vector3(0.48 * s, 0.86, z), Vector3(0.24, 0.32, 0.3), haut.lightened(0.04), Basis.IDENTITY, 3, 7)
			Form.rohr(b, t, [Vector3(0.48 * s, 0.75, z), Vector3(0.52 * s, 0.4, (z + fz) * 0.5 - 0.05), Vector3(0.5 * s, 0.0, fz)], [0.21, 0.16, 0.19], haut.darkened(0.06), 7)
			Form.krallen(b, t, Vector3(0.5 * s, 0.07, fz - 0.14), Vector3(0, -0.04, -0.12), Vector3(0.11, 0, 0), 0.055, HORN)
			Form.kasten(b, t, Vector3(0.535 * s, 0.42, (z + fz) * 0.5 - 0.17), Vector3(0.22, 0.2, 0.07), pl)
	Form.rohr(b, t, [Vector3(0, 0.98, 1.0), Vector3(0.05, 0.85, 1.25), Vector3(0, 0.6, 1.4)], [0.12, 0.07, 0.05], haut, 5)
	Form.kugel(b, t, Vector3(0, 0.56, 1.42), Vector3.ONE * 0.1, HORN.darkened(0.2), Basis.IDENTITY, 2, 5)

static func _rostwaechter(b: Bau, t: Transform3D, schritt: float) -> void:
	var rost := Color(0.22, 0.21, 0.4)
	var kupfer := Color(0.5, 0.35, 0.46)
	Form.block(b, t, Vector3(0, 1.35, 0), Vector3(0.96, 0.66, 1.16), rost, Basis.IDENTITY, 0.16)
	Form.keil(b, t, Vector3(0, 0.88, 0), Vector2(0.55, 0.75), Vector2(0.9, 1.1), 0.16, rost.darkened(0.2))
	# Panzerplatten mit Nieten, Lueftungsschlitze, Schornsteine
	for s: float in [-1.0, 1.0]:
		Form.kasten(b, t, Vector3(0.5 * s, 1.42, 0.05), Vector3(0.06, 0.42, 0.62), kupfer.darkened(0.15))
		for k in 4:
			Form.kasten(b, t, Vector3(0.535 * s, 1.27 + 0.3 * (k / 2), -0.2 + 0.5 * (k % 2)), Vector3(0.03, 0.05, 0.05), HORN, Basis.IDENTITY, 0.0, 0.6)
		for k in 3:
			Form.kasten(b, t, Vector3(0.535 * s, 1.32 + 0.09 * k, 0.05), Vector3(0.02, 0.035, 0.28), GLUT, Basis.IDENTITY, 2.5)
		Form.rohr(b, t, [Vector3(0.24 * s, 1.75, 0.38), Vector3(0.24 * s, 2.05, 0.42), Vector3(0.24 * s, 2.1, 0.43)], [0.09, 0.08, 0.1], STAHL, 6, 0.0, true, null, 0.4)
		b.zyl(Form.lage(t, Vector3(0.24 * s, 2.09, 0.43)), 0.06, 0.06, 0.03, 6, GLUT, 3.0)
		Form.rohr(b, t, [Vector3(0.3 * s, 1.72, -0.2), Vector3(0.38 * s, 2.15, -0.02), Vector3(0.46 * s, 2.5, 0.2)], [0.03, 0.022, 0.015], STAHL.lightened(0.2), 4)
		Form.kugel(b, t, Vector3(0.46 * s, 2.52, 0.21), Vector3.ONE * 0.06, GLUT, Basis.IDENTITY, 2, 5, 4.0)
	Form.block(b, t, Vector3(0, 1.76, -0.02), Vector3(0.72, 0.18, 0.7), kupfer.darkened(0.2), Basis.IDENTITY, 0.3)
	b.zyl(Form.lage(t, Vector3(0, 1.84, -0.06)), 0.2, 0.14, 0.1, 8, STAHL.lightened(0.1), 0.0, 0.5)
	# Linsenauge mit Blende
	var vorn_b := Form.rx(-PI / 2)
	b.zyl(Form.lage(t, Vector3(0, 1.36, -0.56), vorn_b), 0.33, 0.29, 0.14, 10, STAHL, 0.0, 0.5)
	b.zyl(Form.lage(t, Vector3(0, 1.36, -0.69), vorn_b), 0.24, 0.2, 0.05, 10, kupfer, 0.0, 0.5)
	b.zyl(Form.lage(t, Vector3(0, 1.36, -0.735), vorn_b), 0.15, 0.13, 0.03, 8, GLUT, 5.0)
	for k in 6:
		var w := TAU * k / 6.0
		Form.kasten(b, t, Vector3(cos(w) * 0.27, 1.36 + sin(w) * 0.27, -0.7), Vector3(0.05, 0.05, 0.04), HORN, Form.rz(w), 0.0, 0.6)
	Form.kasten(b, t, Vector3(0, 1.64, -0.68), Vector3(0.5, 0.06, 0.24), rost.lightened(0.1), Form.rx(0.2))
	for s: float in [-1.0, 1.0]:
		for vorn in [true, false]:
			var z := -0.45 if vorn else 0.45
			var ph := schritt + (0.0 if (vorn == (s > 0)) else PI)
			var ge := Vector3(0.5 * s, 1.18, z)
			var kn := Vector3(0.95 * s, 1.1 + 0.1 * sin(ph), z * 1.3)
			var fu := Vector3(1.0 * s, 0.08, z * 1.4 - 0.15 * cos(ph))
			Form.kugel(b, t, ge, Vector3.ONE * 0.13, STAHL.lightened(0.1), Basis.IDENTITY, 3, 6, 0.0, 0.5)
			Form.rohr(b, t, [ge, kn], [0.085, 0.075], rost, 6)
			Form.rohr(b, t, [ge + Vector3(0, -0.12, 0), kn + Vector3(-0.08 * s, -0.12, 0)], [0.03, 0.03], kupfer, 4)
			Form.kugel(b, t, kn, Vector3.ONE * 0.115, kupfer, Basis.IDENTITY, 3, 6, 0.0, 0.5)
			Form.rohr(b, t, [kn, kn.lerp(fu, 0.5), kn.lerp(fu, 0.52), fu], [0.09, 0.08, 0.055, 0.05], STAHL, 6)
			b.zyl(Form.lage(t, Vector3(fu.x, 0.0, fu.z)), 0.15, 0.07, 0.1, 6, rost.darkened(0.1))

static func _baumwandler(b: Bau, t: Transform3D, schritt: float) -> void:
	var borke := Color(0.23, 0.19, 0.36)
	var laub := Color(0.27, 0.22, 0.56)
	Form.rohr(b, t, [Vector3(0, 0.62, 0.05), Vector3(0.0, 0.95, 0.04), Vector3(0.05, 1.5, -0.04), Vector3(0.05, 2.1, -0.12), Vector3(-0.02, 2.55, -0.2), Vector3(-0.1, 2.95, -0.25)], [0.36, 0.46, 0.37, 0.36, 0.27, 0.18], borke, 9)
	# Borkenrippen
	for k in 7:
		var w := TAU * k / 7.0 + 0.45
		var r := Vector3(cos(w), 0, sin(w))
		if r.z < -0.7:
			continue   # vorn liegt das Gesicht
		Form.rohr(b, t, [r * 0.44 + Vector3(0, 0.75, 0.04), r * 0.4 + Vector3(0.04, 1.4, -0.03), r * 0.36 + Vector3(0.05, 2.0, -0.12), r * 0.24 + Vector3(-0.03, 2.6, -0.2)], [0.06, 0.055, 0.045, 0.0], borke.lightened(0.12), 3)
	# Gesicht: Astloch-Augen, gezacktes Maul, Nase, Brauen
	for s: float in [-1.0, 1.0]:
		Form.kugel(b, t, Vector3(0.05 + 0.15 * s, 2.14, -0.44), Vector3(0.095, 0.075, 0.05), Color(0.06, 0.03, 0.12), Form.rz(-0.3 * s), 2, 6)
		Form.kugel(b, t, Vector3(0.05 + 0.15 * s, 2.14, -0.475), Vector3(0.055, 0.04, 0.035), GLUT, Form.rz(-0.3 * s), 2, 5, 6.0)
		Form.rohr(b, t, [Vector3(0.05 + 0.04 * s, 2.2, -0.47), Vector3(0.05 + 0.3 * s, 2.33, -0.38)], [0.045, 0.02], borke.lightened(0.2), 4)
	Form.dorn(b, t, Vector3(0.05, 2.12, -0.44), Vector3(0.0, -0.12, -0.16), 0.06, borke.lightened(0.15), 4)
	Form.zeichen(b, Form.lage(t, Vector3(0.05, 1.78, -0.425), Form.ry(PI)), [[Vector2(-0.24, 0.07), Vector2(-0.14, -0.05), Vector2(-0.06, 0.05), Vector2(0.02, -0.06), Vector2(0.1, 0.05), Vector2(0.17, -0.04), Vector2(0.24, 0.08)]], 0.06, GLUT, 3.5)
	for i in 3:
		Form.zeichen(b, Form.lage(t, Vector3(0.13 * (i - 1), 1.05 + i * 0.12, -0.455 + 0.02 * i), Form.ry(PI + 0.25 * (i - 1))), [[Vector2(0.0, 0.16), Vector2(0.04, 0.04), Vector2(-0.03, -0.03), Vector2(0.02, -0.17)]], 0.035, GLUT, 3.0)
	# Krone: Laubballen mit Blattspitzen, Aeste sichtbar
	var krone := [[Vector3(-0.1, 3.32, -0.2), 0.6], [Vector3(0.52, 3.05, 0.08), 0.5], [Vector3(-0.58, 3.08, 0.12), 0.48], [Vector3(0.05, 3.02, 0.45), 0.46], [Vector3(0.3, 3.4, 0.2), 0.36], [Vector3(-0.38, 3.36, 0.25), 0.34]]
	for i in krone.size():
		var p: Vector3 = krone[i][0]
		var r: float = krone[i][1]
		Form.rohr(b, t, [Vector3(-0.08, 2.7, -0.2), p - Vector3(0, r * 0.5, 0)], [0.09, 0.05], borke, 4)
		Form.kugel(b, t, p, Vector3(r, r * 0.76, r * 0.96), laub.lightened(0.035 * i), Form.ry(i * 0.8), 4, 7)
		for k in 4:
			var w := TAU * k / 4.0 + i
			var ri := Vector3(cos(w), 0.15, sin(w))
			Form.dorn(b, t, p + ri * r * 0.8, ri * 0.2 + Vector3(0, -0.12, 0), 0.09, laub.lightened(0.16), 3)
	for i in 5:
		var w := TAU * i / 5.0
		Form.kugel(b, t, Vector3(cos(w) * 0.55, 2.72 + 0.06 * (i % 2), sin(w) * 0.5), Vector3(0.045, 0.06, 0.045), GLUT, Basis.IDENTITY, 2, 4, 4.0)
	for s: float in [-1.0, 1.0]:
		var ph := schritt + (0.0 if s > 0 else PI)
		var hand := Vector3(1.15 * s, 1.2, -0.55 + 0.1 * sin(ph))
		Form.rohr(b, t, [Vector3(0.22 * s, 2.3, -0.1), Vector3(0.6 * s, 2.2 + 0.05 * sin(ph), -0.18), Vector3(0.95 * s, 1.92 + 0.1 * sin(ph), -0.3), Vector3(1.1 * s, 1.55, -0.45), hand], [0.15, 0.12, 0.1, 0.075, 0.07], borke, 6)
		Form.rohr(b, t, [Vector3(0.72 * s, 2.15, -0.2), Vector3(0.95 * s, 2.45, -0.1)], [0.045, 0.0], borke.lightened(0.1), 4)
		Form.kugel(b, t, Vector3(1.0 * s, 2.48, -0.08), Vector3(0.16, 0.11, 0.15), laub, Basis.IDENTITY, 3, 5)
		for k in 4:
			var fx := (0.09 * k - 0.13) * s
			Form.rohr(b, t, [hand, hand + Vector3(fx, -0.18, -0.12), hand + Vector3(fx * 1.6, -0.4, -0.1)], [0.04, 0.028, 0.0], borke.lightened(0.08), 4)
		for k in 3:
			var w := -0.6 + 0.6 * k
			Form.rohr(b, t, [Vector3(0.18 * s, 0.8, 0.05), Vector3((0.52 + 0.1 * k) * s, 0.5, w * 0.6 + 0.12 * sin(ph)), Vector3((0.7 + 0.12 * k) * s, 0.14, w * 0.9 + 0.18 * sin(ph)), Vector3((0.88 + 0.12 * k) * s, 0.0, w * 1.1 + 0.2 * sin(ph))], [0.17, 0.11, 0.075, 0.0], borke.darkened(0.06), 5)

static func _panzerkaefer(b: Bau, t0: Transform3D, schritt: float) -> void:
	var t := t0.scaled_local(Vector3.ONE * 1.25)
	for s: float in [-1.0, 1.0]:
		var fl := Form.kugel(b, t, Vector3(0.27 * s, 0.78, 0.25), Vector3(0.36, 0.42, 0.95), PLATTE, Form.rz(-0.12 * s), 6, 9, 0.0, 0.6)
		# Laengsrillen und Glutflecken auf den Deckfluegeln
		for k in 2:
			var x := (0.25 + 0.42 * k) * s
			Form.naht(b, fl, [Vector3(x, 0.75, -0.75), Vector3(x * 1.25, 0.85, -0.2), Vector3(x * 1.25, 0.8, 0.35), Vector3(x, 0.55, 0.85)], 0.03, PLATTE.lightened(0.25), 0.0, 1.015)
		for k in 3:
			var ri := Vector3(0.5 * s, 0.85, -0.45 + 0.5 * k)
			Form.naht(b, fl, [ri + Vector3(0.09, 0, -0.08), ri + Vector3(-0.09, 0, 0.08)], 0.09, GLUT, 2.5, 1.02)
		Form.rohr(b, t, [Vector3(0.62 * s, 0.6, -0.45), Vector3(0.68 * s, 0.58, 0.25), Vector3(0.46 * s, 0.58, 0.88)], [0.05, 0.055, 0.02], PLATTE.lightened(0.16), 4)
	Form.rohr(b, t, [Vector3(0, 0.9, -0.5), Vector3(0, 1.05, -0.2), Vector3(0, 1.1, 0.25), Vector3(0, 1.05, 0.7), Vector3(0, 0.86, 1.05)], [0.02, 0.045, 0.045, 0.045, 0.02], GLUT, 4, 3.0)
	Form.kugel(b, t, Vector3(0, 0.62, 0.25), Vector3(0.5, 0.26, 0.9), HAUT, Basis.IDENTITY, 3, 8)
	Form.kugel(b, t, Vector3(0, 0.76, -0.7), Vector3(0.47, 0.34, 0.3), PLATTE.darkened(0.1), Basis.IDENTITY, 4, 8, 0.0, 0.5)
	Form.kugel(b, t, Vector3(0, 0.62, -1.0), Vector3(0.29, 0.23, 0.24), HAUT.lightened(0.06), Basis.IDENTITY, 3, 7)
	# gegabeltes Kopfhorn, Nackenhorn
	Form.rohr(b, t, [Vector3(0, 0.76, -1.12), Vector3(0, 0.96, -1.42), Vector3(0, 1.28, -1.56)], [0.11, 0.08, 0.06], HORN.darkened(0.15), 6)
	for s: float in [-1.0, 1.0]:
		Form.dorn(b, t, Vector3(0, 1.26, -1.55), Vector3(0.13 * s, 0.16, -0.02), 0.05, HORN, 4)
		Form.dorn(b, t, Vector3(0.3 * s, 0.95, -0.8), Vector3(0.14 * s, 0.2, -0.16), 0.07, HORN.darkened(0.1), 4)
		Form.rohr(b, t, [Vector3(0.16 * s, 0.52, -1.15), Vector3(0.27 * s, 0.48, -1.34), Vector3(0.06 * s, 0.44, -1.5)], [0.07, 0.055, 0.0], HORN, 5)
		Form.rohr(b, t, [Vector3(0.15 * s, 0.78, -1.13), Vector3(0.36 * s, 0.92, -1.28), Vector3(0.5 * s, 0.86, -1.4)], [0.018, 0.015, 0.03], HAUT.lightened(0.2), 3)
		for i in 3:
			var z := -0.55 + i * 0.45
			var ph := schritt + i * 2.1 + (0.0 if s > 0 else PI)
			var kn := Vector3(0.65 * s, 0.8 + 0.08 * sin(ph), z - 0.1 * cos(ph))
			var fu := Vector3(0.85 * s, 0.0, z - 0.2 * cos(ph))
			Form.rohr(b, t, [Vector3(0.35 * s, 0.55, z), kn, kn.lerp(fu, 0.75), fu], [0.12, 0.1, 0.06, 0.04], HAUT.lightened(0.04), 5)
			Form.krallen(b, t, fu + Vector3(0, 0.04, 0), Vector3(0.1 * s, -0.03, -0.07), Vector3(0, 0, 0.05), 0.025, HORN, 2)
			Form.dorn(b, t, kn, Vector3(0.1 * s, 0.08, 0), 0.04, HORN.darkened(0.1), 3)
	_augen(b, t, Vector3(0, 0.7, -1.18), 0.19, 0.05, HAUT)

static func _schildkroete(b: Bau, t: Transform3D, schritt: float) -> void:
	# Panzer: Kuppel, Randschilde, sechseckige Platten mit Glutfugen und Steinspitzen
	Form.kugel(b, t, Vector3(0, 0.6, 0.05), Vector3(0.96, 0.6, 1.16), GLUT.darkened(0.4), Basis.IDENTITY, 5, 10, 0.8)
	Form.kugel(b, t, Vector3(0, 0.36, 0.05), Vector3(0.88, 0.22, 1.05), HAUT.lightened(0.08), Basis.IDENTITY, 3, 9)
	for k in 14:
		var w := TAU * k / 14.0
		var p := Vector3(cos(w) * 0.98, 0.48, 0.05 + sin(w) * 1.18)
		Form.keil(b, t, p, Vector2(0.44, 0.2), Vector2(0.34, 0.1), 0.15, PLATTE.lightened(0.05 * (k % 2)), Form.ry(-w + PI / 2) * Form.rx(-0.4))
	var platten := [[Vector3(0, 1, -0.02), 0.34]]
	for k in 6:
		var w := TAU * k / 6.0
		platten.append([Vector3(cos(w) * 0.62, 0.72, sin(w) * 0.62), 0.33])
	for k in 9:
		var w := TAU * k / 9.0 + 0.2
		platten.append([Vector3(cos(w) * 0.93, 0.3, sin(w) * 0.93), 0.27])
	for i in platten.size():
		var n: Vector3 = platten[i][0].normalized()
		var p := Vector3(n.x * 0.95, 0.6 + n.y * 0.59, 0.05 + n.z * 1.15)
		var nn := Vector3(n.x / 0.96, n.y / 0.6, n.z / 1.16).normalized()
		var ba := Basis(Vector3.UP.cross(nn).normalized(), Vector3.UP.angle_to(nn)) if nn.y < 0.999 else Basis.IDENTITY
		var r: float = platten[i][1]
		b.zyl(Form.lage(t, p - nn * 0.03, ba), r, r * 0.72, 0.13, 6, PLATTE.lightened(0.05 + 0.03 * (i % 3)), 0.0, 0.3, true, PLATTE.lightened(0.14))
		if i < 7:
			Form.dorn(b, t, p + nn * 0.08, nn * 0.17, 0.1, HORN.darkened(0.2), 5)
	# Hals, Kopf mit Hornschnabel
	Form.rohr(b, t, [Vector3(0, 0.55, -0.95), Vector3(0, 0.62, -1.2), Vector3(0, 0.76, -1.38)], [0.24, 0.2, 0.17], HAUT.lightened(0.04), 7)
	Form.kugel(b, t, Vector3(0, 0.82, -1.48), Vector3(0.23, 0.2, 0.27), HAUT.lightened(0.08), Basis.IDENTITY, 4, 7)
	Form.keil(b, t, Vector3(0, 0.7, -1.7), Vector2(0.2, 0.18), Vector2(0.24, 0.26), 0.12, HORN.darkened(0.15), Basis.IDENTITY, Vector2(0, 0.04))
	Form.dorn(b, t, Vector3(0, 0.78, -1.76), Vector3(0, -0.14, -0.08), 0.06, HORN, 4)
	Form.keil(b, t, Vector3(0, 0.96, -1.42), Vector2(0.3, 0.3), Vector2(0.14, 0.16), 0.08, PLATTE.lightened(0.1))
	_augen(b, t, Vector3(0, 0.88, -1.64), 0.15, 0.045, HAUT)
	for s: float in [-1.0, 1.0]:
		for vorn in [true, false]:
			var z := -0.6 if vorn else 0.65
			var ph := schritt + (0.0 if (vorn == (s > 0)) else PI)
			var fz := z - 0.12 * cos(ph)
			Form.rohr(b, t, [Vector3(0.7 * s, 0.45, z), Vector3(0.9 * s, 0.28, (z + fz) * 0.5), Vector3(0.9 * s, 0.0, fz)], [0.2, 0.19, 0.22], HAUT, 7)
			Form.krallen(b, t, Vector3(0.93 * s, 0.06, fz - 0.17), Vector3(0, -0.03, -0.12), Vector3(0.12, 0, 0), 0.045, HORN)
			Form.keil(b, t, Vector3(0.99 * s, 0.26, fz), Vector2(0.22, 0.24), Vector2(0.1, 0.12), 0.09, PLATTE, Form.rz(-1.2 * s))
	Form.rohr(b, t, [Vector3(0, 0.42, 1.1), Vector3(0, 0.3, 1.32), Vector3(0, 0.18, 1.5)], [0.12, 0.07, 0.0], HAUT, 5)

static func _krabbe(b: Bau, t0: Transform3D, schritt: float) -> void:
	var t := t0.scaled_local(Vector3.ONE * 1.2)
	var pz := Form.kugel(b, t, Vector3(0, 0.75, 0), Vector3(1.05, 0.34, 0.72), PLATTE, Basis.IDENTITY, 5, 11, 0.0, 0.5)
	Form.kugel(b, t, Vector3(0, 0.62, 0), Vector3(0.88, 0.22, 0.6), HAUT.lightened(0.14), Basis.IDENTITY, 3, 9)
	# Schildzeichen und Hoecker
	Form.naht(b, pz, [Vector3(-0.85, 0.7, -0.15), Vector3(-0.4, 0.9, -0.45), Vector3(0, 0.95, -0.1), Vector3(0.4, 0.9, -0.45), Vector3(0.85, 0.7, -0.15)], 0.06, GLUT, 3.0, 1.02)
	Form.naht(b, pz, [Vector3(0, 0.95, -0.1), Vector3(0, 0.8, 0.6)], 0.05, GLUT, 3.0, 1.02)
	for q in [Vector2(-0.55, 0.1), Vector2(0.55, 0.1), Vector2(-0.3, 0.35), Vector2(0.3, 0.35), Vector2(-0.75, -0.05), Vector2(0.75, -0.05)]:
		Form.dorn(b, t, Vector3(q.x, 0.98 - 0.16 * absf(q.x) - 0.2 * q.y * q.y, q.y), Vector3(q.x * 0.12, 0.14, 0.02), 0.08, HORN.darkened(0.15), 5)
	for k in 5:
		Form.dorn(b, t, Vector3(-0.44 + k * 0.22, 0.8, -0.62 - 0.04 * (2 - absi(k - 2))), Vector3(0, 0.03, -0.13), 0.05, PLATTE.lightened(0.2), 3)
	Form.kasten(b, t, Vector3(0, 0.66, -0.66), Vector3(0.34, 0.05, 0.08), Color(0.08, 0.04, 0.14))
	for s: float in [-1.0, 1.0]:
		Form.rohr(b, t, [Vector3(0.18 * s, 0.92, -0.55), Vector3(0.2 * s, 1.12, -0.68), Vector3(0.24 * s, 1.28, -0.72)], [0.05, 0.035, 0.04], HAUT.lightened(0.1), 5)
		Form.kugel(b, t, Vector3(0.24 * s, 1.33, -0.73), Vector3.ONE * 0.075, GLUT, Basis.IDENTITY, 3, 6, 6.0)
		Form.dorn(b, t, Vector3(0.07 * s, 0.62, -0.66), Vector3(0.02 * s, -0.13, -0.05), 0.04, HORN, 3)
		# Schere: Arm mit Gelenk, dicke Hand, fester und beweglicher Finger mit Zaehnen
		Form.rohr(b, t, [Vector3(0.7 * s, 0.7, -0.45), Vector3(1.08 * s, 0.76, -0.75), Vector3(1.02 * s, 0.8, -1.08)], [0.13, 0.12, 0.1], HAUT.lightened(0.05), 6)
		Form.kugel(b, t, Vector3(1.08 * s, 0.78, -0.78), Vector3.ONE * 0.15, PLATTE.lightened(0.1), Basis.IDENTITY, 3, 6)
		Form.kugel(b, t, Vector3(0.95 * s, 0.82, -1.28), Vector3(0.25, 0.23, 0.32), PLATTE.lightened(0.08), Basis.IDENTITY, 4, 8, 0.0, 0.4)
		Form.rohr(b, t, [Vector3(0.95 * s, 0.94, -1.45), Vector3(0.9 * s, 1.02, -1.75), Vector3(0.84 * s, 0.88, -1.98)], [0.12, 0.085, 0.0], HORN.darkened(0.1), 6)
		Form.rohr(b, t, [Vector3(0.98 * s, 0.72, -1.45), Vector3(0.95 * s, 0.67, -1.72), Vector3(0.87 * s, 0.76, -1.95)], [0.1, 0.075, 0.0], HORN.darkened(0.18), 6)
		Form.zaehne(b, t, Vector3(0.94 * s, 0.89, -1.55), Vector3(0.88 * s, 0.93, -1.85), Vector3(0, -0.07, 0), 0.03, 3)
		Form.kasten(b, t, Vector3(0.95 * s, 1.045, -1.25), Vector3(0.24, 0.02, 0.05), GLUT, Basis.IDENTITY, 2.5)
		for i in 4:
			var z := -0.3 + i * 0.22
			var ph := schritt + i * 1.6 + (0.0 if s > 0 else PI)
			var kn := Vector3(1.15 * s, 0.9 + 0.08 * sin(ph), z * 1.25 - 0.1 * cos(ph))
			var fu := Vector3(1.38 * s, 0.0, z * 1.5 - 0.2 * cos(ph))
			Form.rohr(b, t, [Vector3(0.82 * s, 0.65, z), kn, kn.lerp(fu, 0.55), fu], [0.1, 0.085, 0.06, 0.0], HAUT.lightened(0.06), 5)
			Form.kasten(b, t, kn + Vector3(0, 0.05, 0), Vector3(0.14, 0.08, 0.13), PLATTE.lightened(0.06), Form.rz(-0.5 * s))

static func _glutkroete(b: Bau, t: Transform3D, schritt: float) -> void:
	var haut := Color(0.28, 0.16, 0.46)
	var ru := Form.kugel(b, t, Vector3(0, 0.72, 0.15), Vector3(0.8, 0.6, 0.85), haut, Basis.IDENTITY, 6, 10)
	Form.kugel(b, t, Vector3(0, 0.5, -0.05), Vector3(0.66, 0.42, 0.78), haut.lightened(0.16), Basis.IDENTITY, 3, 8)
	Form.kugel(b, t, Vector3(0, 0.88, -0.58), Vector3(0.64, 0.36, 0.45), haut.lightened(0.05), Basis.IDENTITY, 4, 9)
	# Kehlsack mit Glutadern, breites Maul mit Zaehnen
	var ks := Form.kugel(b, t, Vector3(0, 0.5, -0.72), Vector3(0.42, 0.25, 0.32), KERN, Basis.IDENTITY, 4, 8, 2.0)
	for k in 4:
		var x := -0.6 + k * 0.4
		Form.naht(b, ks, [Vector3(x, 0.1, -0.9), Vector3(x * 0.8, -0.7, -0.6)], 0.03, haut, 0.0, 1.02)
	Form.rohr(b, t, [Vector3(-0.56, 0.86, -0.76), Vector3(-0.3, 0.74, -0.99), Vector3(0, 0.77, -1.05), Vector3(0.3, 0.74, -0.99), Vector3(0.56, 0.86, -0.76)], [0.02, 0.045, 0.045, 0.045, 0.02], Color(0.1, 0.05, 0.16), 4)
	Form.zaehne(b, t, Vector3(-0.32, 0.76, -1.02), Vector3(0.32, 0.76, -1.02), Vector3(0, -0.09, -0.01), 0.03, 6)
	for s: float in [-1.0, 1.0]:
		Form.kugel(b, t, Vector3(0.33 * s, 1.17, -0.66), Vector3(0.17, 0.17, 0.17), haut.lightened(0.02), Basis.IDENTITY, 4, 7)
		Form.kugel(b, t, Vector3(0.36 * s, 1.21, -0.77), Vector3(0.095, 0.085, 0.07), GLUT, Basis.IDENTITY, 3, 6, 5.0)
		Form.kasten(b, t, Vector3(0.365 * s, 1.21, -0.84), Vector3(0.09, 0.02, 0.02), Color(0.06, 0.03, 0.1))
		Form.keil(b, t, Vector3(0.34 * s, 1.27, -0.7), Vector2(0.28, 0.26), Vector2(0.12, 0.14), 0.09, haut.lightened(0.14), Form.rz(-0.3 * s))
		Form.kasten(b, t, Vector3(0.07 * s, 1.0, -1.0), Vector3(0.035, 0.03, 0.03), Color(0.08, 0.04, 0.14))
		var ph := schritt + (0.0 if s > 0 else PI)
		Form.kugel(b, t, Vector3(0.75 * s, 0.47, 0.55), Vector3(0.29, 0.33, 0.52), haut.darkened(0.08), Form.rx(0.25), 4, 7)
		Form.rohr(b, t, [Vector3(0.82 * s, 0.32, 0.95), Vector3(0.95 * s, 0.14, 0.62), Vector3(0.96 * s, 0.04, 0.2 - 0.1 * cos(ph))], [0.14, 0.1, 0.07], haut.darkened(0.08), 5)
		Form.krallen(b, t, Vector3(0.96 * s, 0.03, 0.18 - 0.1 * cos(ph)), Vector3(0.03 * s, 0, -0.26), Vector3(0.12, 0, 0), 0.045, haut.darkened(0.2))
		var fz := -0.78 - 0.08 * cos(ph)
		Form.rohr(b, t, [Vector3(0.45 * s, 0.55, -0.4), Vector3(0.68 * s, 0.34, -0.5), Vector3(0.62 * s, 0.04, fz)], [0.14, 0.1, 0.075], haut, 6)
		Form.krallen(b, t, Vector3(0.62 * s, 0.03, fz), Vector3(0.02 * s, 0, -0.2), Vector3(0.09, 0, 0), 0.04, haut.darkened(0.15))
	# Glutwarzen in Ringen, Risse auf dem Ruecken
	for i in 11:
		var w := -1.25 + 0.25 * i
		var z := [-0.05, 0.4, 0.7][i % 3] as float
		var d := Vector3(sin(w) * 0.85, 0.55 + cos(w) * 0.5, z).normalized()
		var p := ru * d
		var r := 0.1 if i % 2 == 0 else 0.07
		b.zyl(Transform3D(t.basis * Basis(Vector3.UP.cross(d).normalized() if absf(d.y) < 0.999 else Vector3.RIGHT, Vector3.UP.angle_to(d)), p - t.basis * d * 0.04), r * 1.5, r * 0.8, 0.09, 5, haut.lightened(0.12), 0.0, 0.0, false)
		Form.kugel(b, t, t.affine_inverse() * p + d * 0.045, Vector3.ONE * r * 0.75, KERN, Basis.IDENTITY, 2, 5, 4.0)
	for s: float in [-1.0, 1.0]:
		Form.naht(b, ru, [Vector3(0.2 * s, 0.95, -0.3), Vector3(0.35 * s, 0.9, 0.1), Vector3(0.22 * s, 0.85, 0.45), Vector3(0.4 * s, 0.6, 0.75)], 0.035, KERN, 3.0, 1.012)

static func _aschehirsch(b: Bau, t0: Transform3D, schritt: float) -> void:
	var t := t0.scaled_local(Vector3.ONE * 0.8)
	var haut := Color(0.27, 0.16, 0.45)
	Form.rohr(b, t, [Vector3(0, 1.5, 0.95), Vector3(0, 1.5, 0.7), Vector3(0, 1.42, 0.2), Vector3(0, 1.46, -0.35), Vector3(0, 1.62, -0.72), Vector3(0, 1.95, -0.92), Vector3(0, 2.28, -1.08)], [0.16, 0.36, 0.36, 0.42, 0.29, 0.19, 0.14], haut, 8)
	Form.rohr(b, t, [Vector3(0, 1.2, 0.5), Vector3(0, 1.18, -0.2), Vector3(0, 1.36, -0.72)], [0.2, 0.28, 0.14], haut.lightened(0.16), 6)
	# Kopf mit Schnauze, Ohren
	Form.kugel(b, t, Vector3(0, 2.4, -1.15), Vector3(0.17, 0.18, 0.22), haut.lightened(0.05), Form.rx(0.3), 4, 7)
	Form.keil(b, t, Vector3(0, 2.2, -1.42), Vector2(0.16, 0.34), Vector2(0.12, 0.3), 0.15, haut.lightened(0.08), Form.rx(0.3))
	Form.kasten(b, t, Vector3(0, 2.27, -1.6), Vector3(0.11, 0.08, 0.05), Color(0.08, 0.04, 0.14))
	_augen(b, t, Vector3(0, 2.45, -1.3), 0.13, 0.045, haut)
	# Halsmaehne aus Aschezotteln
	for k in 6:
		var u := k / 5.0
		for s: float in [-1.0, 1.0]:
			Form.dorn(b, t, Vector3(0.12 * s, 2.2 - 0.62 * u, -0.98 + 0.34 * u), Vector3(0.1 * s, -0.26, 0.02 - 0.06 * (1.0 - u)), 0.09, Color(0.4, 0.36, 0.55) if k % 2 == 0 else haut.lightened(0.12), 3)
	for k in 6:
		Form.dorn(b, t, Vector3(0, 2.36 - 0.13 * k, -0.95 + 0.12 * k), Vector3(0, 0.16, 0.18), 0.06, KERN if k % 2 == 0 else GLUT, 3, 2.0)
	for s: float in [-1.0, 1.0]:
		Form.platte(b, Form.lage(t, Vector3(0.13 * s, 2.48, -1.02), Form.rz(-1.0 * s)), [Vector2(-0.05, 0), Vector2(0.05, 0), Vector2(0.06, 0.12), Vector2(0, 0.27), Vector2(-0.05, 0.12)], 0.03, haut.lightened(0.1))
		# Geweih: gebogene Stange, vier Enden, Glutspitzen
		var st := [Vector3(0.08 * s, 2.52, -1.1), Vector3(0.28 * s, 2.72, -0.98), Vector3(0.48 * s, 3.0, -0.95), Vector3(0.56 * s, 3.25, -0.95), Vector3(0.5 * s, 3.48, -1.0)]
		var gf := GLUT.darkened(0.35)
		Form.rohr(b, t, st, [0.06, 0.05, 0.045, 0.035, 0.015], gf, 5, 1.0, false, GLUT)
		for e in [[st[1], Vector3(0.24 * s, 2.98, -1.4)], [st[2], Vector3(0.52 * s, 3.2, -1.32)], [st[2], Vector3(0.82 * s, 3.18, -0.85)], [st[3], Vector3(0.78 * s, 3.45, -1.02)], [st[4] - Vector3(0, 0.02, 0), st[4]]]:
			if e[0].distance_to(e[1]) > 0.1:
				var mi: Vector3 = e[0].lerp(e[1], 0.55) + Vector3(0, -0.04, 0)
				Form.rohr(b, t, [e[0], mi, e[1]], [0.035, 0.028, 0.012], gf.lightened(0.1), 4, 1.5)
			Form.kugel(b, t, e[1], Vector3.ONE * 0.06, KERN, Basis.IDENTITY, 2, 5, 5.0)
		for vorn in [true, false]:
			var z := -0.5 if vorn else 0.62
			var ph := schritt + (0.0 if (vorn == (s > 0)) else PI)
			var fz := z - 0.2 * cos(ph)
			Form.kugel(b, t, Vector3(0.24 * s, 1.38, z), Vector3(0.17, 0.3, 0.24), haut.lightened(0.03), Basis.IDENTITY, 3, 6)
			var knie := Vector3(0.24 * s, 0.75, z + 0.1 * sin(ph) - (0.05 if vorn else -0.06))
			Form.rohr(b, t, [Vector3(0.24 * s, 1.28, z), knie, Vector3(0.24 * s, 0.42, (knie.z + fz) * 0.5 + (0.0 if vorn else 0.05)), Vector3(0.24 * s, 0.12, fz)], [0.13, 0.075, 0.05, 0.05], haut, 6, 0.0, false, haut.darkened(0.35))
			Form.keil(b, t, Vector3(0.24 * s, 0.0, fz - 0.03), Vector2(0.15, 0.2), Vector2(0.1, 0.12), 0.13, Color(0.12, 0.08, 0.2))
			Form.rohr(b, t, [Vector3(0.24 * s, 0.16, fz), Vector3(0.24 * s, 0.11, fz)], [0.065, 0.065], KERN, 5, 2.5)
		# verkohlte Rippen mit Glut
		for k in 4:
			Form.rohr(b, t, [Vector3(0.2 * s, 1.76 - 0.01 * k, -0.2 + k * 0.17), Vector3(0.41 * s, 1.52, -0.16 + k * 0.17), Vector3(0.33 * s, 1.24, -0.1 + k * 0.17)], [0.0, 0.03, 0.0], KERN, 3, 2.5)
	Form.rohr(b, t, [Vector3(0, 1.58, 0.92), Vector3(0, 1.7, 1.08), Vector3(0, 1.62, 1.2)], [0.08, 0.09, 0.0], haut.lightened(0.25), 5)

static func _lavaschnecke(b: Bau, t: Transform3D, schritt: float) -> void:
	var haut := Color(0.27, 0.16, 0.46)
	var haus := PLATTE.lerp(haut, 0.4)
	Form.rohr(b, t, [Vector3(0, 0.1, 1.45), Vector3(0, 0.2, 0.9), Vector3(0, 0.27, 0.0), Vector3(0, 0.3, -0.75), Vector3(0, 0.45, -1.1), Vector3(0, 0.8, -1.32), Vector3(0, 0.95, -1.5)], [0.02, 0.25, 0.32, 0.33, 0.31, 0.25, 0.14], haut, 8)
	# Kriechsohle mit Saumlappen
	var saum := []
	for k in 24:
		var w := TAU * k / 24.0
		var r := 1.0 + 0.09 * sin(k * PI + schritt)
		saum.append(Vector2(cos(w) * 0.52 * r, -sin(w) * 1.38 * (0.98 + 0.02 * r)))
	Form.platte(b, Form.lage(t, Vector3(0, 0.05, 0.02), Form.rx(-PI / 2)), saum, 0.1, haut.lightened(0.12), haut.lightened(0.2))
	for s: float in [-1.0, 1.0]:
		Form.rohr(b, t, [Vector3(0.1 * s, 0.95, -1.42), Vector3(0.2 * s, 1.22, -1.48), Vector3(0.28 * s, 1.43, -1.56)], [0.065, 0.045, 0.045], haut.lightened(0.05), 5)
		Form.kugel(b, t, Vector3(0.28 * s, 1.48, -1.57), Vector3.ONE * 0.09, GLUT, Basis.IDENTITY, 3, 6, 5.0)
		Form.rohr(b, t, [Vector3(0.1 * s, 0.78, -1.55), Vector3(0.17 * s, 0.72, -1.74)], [0.045, 0.03], haut.lightened(0.1), 4)
		for k in 5:
			Form.kugel(b, t, Vector3((0.3 - 0.01 * k) * s, 0.4, -0.95 + 0.4 * k), Vector3(0.05, 0.05, 0.07), KERN, Basis.IDENTITY, 2, 4, 3.0)
	Form.zaehne(b, t, Vector3(-0.1, 0.8, -1.6), Vector3(0.1, 0.8, -1.6), Vector3(0, -0.08, -0.03), 0.022, 4)
	# Haus: echte Spirale (Windungen werden kleiner), Rippen und Glutnaht
	var m := Vector3(0, 1.0, 0.32)
	var n := 26
	var pkt := []
	var rad := []
	for i in n + 1:
		var u := float(i) / n
		var w := u * TAU * 2.15 + 2.4
		var g := pow(1.0 - u, 1.15)
		var r := 0.6 * g + 0.02
		pkt.append(m + Vector3(0.0, sin(-w) * r, cos(w) * r))
		rad.append(0.4 * g + 0.05)
	for s: float in [1.0]:
		Form.rohr(b, t, pkt, rad, haus, 8, 0.0, true, haus.lightened(0.22), 0.3)
	for i in range(0, 15, 1):
		var p: Vector3 = pkt[i]
		var a: Vector3 = (p - m).normalized()
		var r: float = rad[i]
		if i % 2 == 0 and i > 1:
			for s: float in [-1.0, 1.0]:
				Form.rohr(b, t, [p + a * r * 0.95, p + a * r * 0.62 + Vector3(r * 0.8 * s, 0, 0), p + Vector3(r * 1.02 * s, 0, 0)], [0.05, 0.045, 0.02], haus.lightened(0.3), 3)
		if i % 3 == 1 and p.y > 0.8:
			Form.dorn(b, t, p + a * r * 0.92, a * 0.2, 0.09, KERN, 4, 2.0)
	for s: float in [-1.0, 1.0]:
		var nz := []
		var nr := []
		for i in range(4, n - 1, 2):
			var a: Vector3 = (pkt[i] - m).normalized()
			nz.append(pkt[i] - a * rad[i] * 0.72 + Vector3(rad[i] * 0.72 * s, 0, 0))
			nr.append(0.035)
		Form.rohr(b, t, nz, nr, KERN, 3, 3.0)
	for i in 3:
		Form.kugel(b, t, Vector3(0.05 * (i % 2), 0.02, 1.6 + i * 0.35), Vector3(0.28 - i * 0.06, 0.025, 0.18), KERN, Basis.IDENTITY, 2, 6, 2.0)
