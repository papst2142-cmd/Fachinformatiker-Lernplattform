# Tuerme der Stufen I bis III mit Einzelheiten (AE-61, Nico 27.12.2026 22:14/22:15). Alles geht in das eine Welt-Netz:
# kein zusaetzlicher Zeichenaufruf. Teile werden fuer die Pruefung "Leute stehen frei" benannt (Figuren._tt):
# "mensch*", "kiste", "ding_*" = Dinge auf der Plattform, "turm" = alles Feste.
class_name Tuerme
extends RefCounted

const HOLZ := Color(0.47, 0.31, 0.17)
const HOLZ_HELL := Color(0.62, 0.43, 0.25)
const HOLZ_DUNKEL := Color(0.33, 0.21, 0.12)
const EISEN := Color(0.3, 0.31, 0.35)
const STEIN := Color(0.5, 0.48, 0.45)
const STEIN_HELL := Color(0.66, 0.64, 0.59)
const GOLD := Color(0.86, 0.66, 0.26)
const SEIL := Color(0.92, 0.9, 0.82)
const JACKEN := [Color(0.24, 0.46, 0.22), Color(0.58, 0.36, 0.18), Color(0.28, 0.36, 0.6)]

# Gelaender, Pfosten und Dachstuetzen des zuletzt gebauten Turms: [von, bis, halbe Dicke, Name]
static var hindernisse := []
# Gegenprobe zu Punkt 5: Feuerkorb und Laterne wie in AEB-22 (zu dicht am Gelaender)
static var dinge_alt := false

static func _fein(b: Bau, an := true) -> void:
	b.facette = 0.055 if an else 0.0
	b.verlauf = 0.12 if an else 0.0

# ---------------- Leute ----------------
# rolle: "schuetze" (Kapuze, Lederwams, Armschutz), "richt" (Ballista-Schuetze, Kappe, Schurz), "lader" (Bart, Bolzen),
# "wache" (Helm, Brustpanzer, Speer), "horn" (Wache mit Signalhorn)
static func person(b: Bau, t: Transform3D, rolle: String, jacke: Color, haar: Color, haut: Color) -> void:
	var leder := Color(0.36, 0.24, 0.14)
	var hose := Color(0.29, 0.25, 0.22)
	var wache := rolle in ["wache", "horn"]
	for s: float in [-1.0, 1.0]:
		Form.rohr(b, t, [Vector3(0.1 * s, 0.86, 0), Vector3(0.125 * s, 0.46, -0.03), Vector3(0.12 * s, 0.1, 0.02)], [0.095, 0.075, 0.055], hose, 5)
		b.zyl(Form.lage(t, Vector3(0.12 * s, 0.1, 0.01)), 0.08, 0.09, 0.2, 5, leder, 0.0, 0.0, false)
		Form.block(b, t, Vector3(0.125 * s, 0.05, -0.05), Vector3(0.14, 0.1, 0.28), leder.darkened(0.2))
	var flach := Transform3D(t.basis * Basis.from_scale(Vector3(1, 1, 0.78)), t.origin)
	# Rock des Wamses, Rumpf, Kragen
	Form.dreh(b, flach, [Vector2(0.25, 0.68), Vector2(0.18, 0.95), Vector2(0.25, 1.28), Vector2(0.21, 1.42), Vector2(0.08, 1.47)], 7, jacke, [jacke.darkened(0.12), jacke, jacke, jacke.lightened(0.08)])
	b.zyl(Form.lage(flach, Vector3(0, 0.92, 0)), 0.205, 0.205, 0.07, 7, leder, 0.0, 0.0, false)
	Form.kasten(b, t, Vector3(0, 0.955, -0.165), Vector3(0.07, 0.07, 0.02), GOLD, Basis.IDENTITY, 0.0, 0.7)
	# Arme: Ellenbogen und Hand je Rolle
	var hand_r := Vector3(0.35, 0.95, -0.19)
	var hand_l := Vector3(-0.3, 1.02, -0.22)
	if rolle == "richt":
		hand_r = Vector3(0.2, 0.93, -0.38)
		hand_l = Vector3(-0.2, 0.93, -0.38)
	elif rolle == "lader":
		hand_r = Vector3(0.36, 0.98, -0.16)
		hand_l = Vector3(-0.33, 0.92, -0.06)
	elif rolle == "wache":
		hand_l = Vector3(-0.33, 0.9, -0.02)
	elif rolle == "horn":
		hand_l = Vector3(-0.24, 1.32, -0.34)
	for s: float in [-1.0, 1.0]:
		var hand := hand_r if s > 0 else hand_l
		var sch := Vector3(0.25 * s, 1.36, 0.0)
		var ell := (sch + hand) * 0.5 + Vector3(0.07 * s, -0.05, 0.06)
		Form.rohr(b, t, [sch, ell, hand], [0.08, 0.062, 0.045], jacke.lightened(0.05), 5)
		Form.rohr(b, t, [ell.lerp(hand, 0.35), ell.lerp(hand, 0.9)], [0.066, 0.058], leder, 5)
		Form.kugel(b, t, hand, Vector3.ONE * 0.05, haut, Basis.IDENTITY, 2, 5)
		if wache:
			Form.kugel(b, t, sch + Vector3(0.03 * s, 0.03, 0), Vector3(0.12, 0.09, 0.12), EISEN.lightened(0.25), Basis.IDENTITY, 3, 6, 0.0, 0.6)
	# Kopf mit Nase, Augen
	Form.kugel(b, t, Vector3(0, 1.62, -0.02), Vector3(0.135, 0.165, 0.145), haut, Basis.IDENTITY, 4, 7)
	Form.dorn(b, t, Vector3(0, 1.63, -0.14), Vector3(0, -0.04, -0.06), 0.03, haut.darkened(0.08), 3)
	for s: float in [-1.0, 1.0]:
		Form.kasten(b, t, Vector3(0.05 * s, 1.655, -0.145), Vector3(0.03, 0.025, 0.02), Color(0.12, 0.09, 0.08))
	match rolle:
		"schuetze":
			# Kapuze mit Zipfel nach hinten, offen zum Gesicht, Schulterkragen
			Form.kugel(b, t, Vector3(0, 1.67, 0.055), Vector3(0.175, 0.19, 0.165), jacke.darkened(0.15), Basis.IDENTITY, 4, 7)
			Form.dorn(b, t, Vector3(0, 1.75, 0.14), Vector3(0, -0.02, 0.2), 0.1, jacke.darkened(0.2), 5)
			b.zyl(Form.lage(flach, Vector3(0, 1.36, 0)), 0.3, 0.1, 0.16, 7, jacke.darkened(0.2), 0.0, 0.0, false)
			# Schraeger Lederriemen (kein Koecher, kein Rucksack: Pfeile kommen aus der Kiste)
			Form.rohr(b, t, [Vector3(-0.17, 1.36, -0.13), Vector3(0.13, 1.0, -0.165)], [0.022, 0.022], leder, 4)
		"richt", "lader":
			Form.kugel(b, t, Vector3(0, 1.71, 0.02), Vector3(0.155, 0.12, 0.16), haar, Basis.IDENTITY, 3, 7)
			# Lederkappe mit Krempe
			b.zyl(Form.lage(t, Vector3(0, 1.735, 0.0)), 0.2, 0.17, 0.035, 8, leder.lightened(0.12))
			b.zyl(Form.lage(t, Vector3(0, 1.765, 0.0)), 0.15, 0.09, 0.1, 7, leder.lightened(0.05))
			# Schurz
			Form.platte(b, Form.lage(t, Vector3(0, 0.62, -0.2)), [Vector2(-0.13, 0), Vector2(0.13, 0), Vector2(0.11, 0.32), Vector2(0.09, 0.66), Vector2(-0.09, 0.66), Vector2(-0.11, 0.32)], 0.02, leder.lightened(0.1))
			if rolle == "lader":
				Form.kugel(b, t, Vector3(0, 1.53, -0.1), Vector3(0.11, 0.11, 0.08), haar, Basis.IDENTITY, 3, 6)
		_:
			# Helm mit Rand, Kamm und Nasenschutz; Brustpanzer mit Zeichen
			Form.kugel(b, t, Vector3(0, 1.7, 0.0), Vector3(0.165, 0.15, 0.17), EISEN.lightened(0.3), Basis.IDENTITY, 4, 8, 0.0, 0.7)
			b.zyl(Form.lage(t, Vector3(0, 1.685, 0.0)), 0.215, 0.18, 0.03, 8, EISEN.lightened(0.15), 0.0, 0.6)
			Form.platte(b, Form.lage(t, Vector3(0, 1.72, 0.0), Form.ry(PI / 2)), [Vector2(-0.17, 0.08), Vector2(0.14, 0.1), Vector2(0.17, 0.2), Vector2(0.0, 0.25), Vector2(-0.2, 0.18)], 0.045, jacke.lightened(0.1))
			Form.dreh(b, flach, [Vector2(0.2, 1.0), Vector2(0.265, 1.27), Vector2(0.225, 1.4)], 7, EISEN.lightened(0.2), [], 0.0, 0.6)
			Form.zeichen(b, Form.lage(t, Vector3(0, 1.21, -0.222), Form.ry(PI)), [[Vector2(-0.06, 0.05), Vector2(0, -0.05), Vector2(0.06, 0.05)]], 0.025, GOLD, 0.3)

static func langbogen(b: Bau, mt: Transform3D) -> void:
	var m := Vector3(0.35, 0.96, -0.21)
	Form.rohr(b, mt, [m + Vector3(0.02, -0.52, 0.17), m + Vector3(0.01, -0.3, 0.04), m, m + Vector3(0.01, 0.3, 0.04), m + Vector3(0.02, 0.52, 0.17)], [0.014, 0.028, 0.034, 0.028, 0.014], HOLZ_DUNKEL, 4)
	b.glied(mt * (m + Vector3(0.02, 0.52, 0.17)), mt * (m + Vector3(0.02, -0.52, 0.17)), 0.008, 0.008, SEIL, 3, 0.0, false)
	Form.rohr(b, mt, [m + Vector3(0, -0.08, 0), m + Vector3(0, 0.08, 0)], [0.042, 0.042], Color(0.7, 0.2, 0.15), 4)

# ---------------- Bauteile der Holztuerme ----------------
static func _balken(b: Bau, t: Transform3D, a: Vector3, e: Vector3, dick: float, f: Color) -> void:
	Form.rohr(b, t, [a, e], [dick * 0.72, dick * 0.72], f, 4)

static func _band(b: Bau, t: Transform3D, a: Vector3, e: Vector3, u: float, dick: float) -> void:
	var m := a.lerp(e, u)
	var d := (e - a).normalized() * 0.05
	Form.rohr(b, t, [m - d, m + d], [dick, dick], EISEN, 4, 0.0, false, null, 0.6)

static func fundament(b: Bau, t: Transform3D, stufe: int) -> void:
	b.quader(Form.lage(t, Vector3(0, 0.17, 0)), Vector3(1.86, 0.34, 1.86), STEIN.darkened(0.12))
	# behauene Randsteine, je Seite zwei bis drei, leicht verschieden hoch
	var n := 2 if stufe == 1 else 3
	for s in 4:
		var d := Form.ry(s * PI / 2)
		for k in n:
			var x := -0.96 + 1.92 * (k + 0.5) / n
			Form.block(b, t, d * Vector3(x, 0.19 + 0.015 * ((k + s) % 2), 0.9), Vector3(1.92 / n - 0.03, 0.4 + 0.03 * ((k + s) % 2), 0.24), STEIN_HELL.darkened(0.06 * ((k * 2 + s) % 3)), d, 0.25)
	# Platten obenauf
	for q in [Vector2(-0.42, -0.42), Vector2(0.42, -0.42), Vector2(-0.42, 0.42), Vector2(0.42, 0.42)]:
		b.quader(Form.lage(t, Vector3(q.x, 0.36, q.y)), Vector3(0.8, 0.05, 0.8), STEIN.lightened(0.04 if q.x * q.y > 0 else 0.1))

# Gestell: vier Kantholz-Pfosten mit Steinschuhen und Eisenbaendern, gekreuzte Streben, Riegel, Leiter hinten
static func gestell(b: Bau, t: Transform3D, h: float, breit: float, stufe: int, hoch: bool) -> void:
	var w := breit * 1.1
	var u := []
	var o := []
	for i in 4:
		var wi := TAU * i / 4.0 + PI / 4
		u.append(Vector3(cos(wi), 0, sin(wi)) * minf(breit * 0.62, 1.12) + Vector3(0, 0.4, 0))
		o.append(Vector3(cos(wi), 0, sin(wi)) * breit * 0.52 + Vector3(0, 0.34 + h, 0))
	for i in 4:
		_balken(b, t, u[i], o[i], 0.17, HOLZ)
		Form.block(b, t, u[i] + Vector3(0, 0.05, 0), Vector3(0.3, 0.16, 0.3), STEIN_HELL, Form.ry(-PI / 4 * (2 * i + 1)))
		_band(b, t, u[i], o[i], 0.86, 0.15)
		if stufe >= 2:
			_band(b, t, u[i], o[i], 0.2, 0.15)
		var j := (i + 1) % 4
		var felder := 2 if hoch else 1
		for k in felder:
			var ua: Vector3 = u[i].lerp(o[i], 0.1 + 0.42 * k if hoch else 0.12)
			var ub: Vector3 = u[j].lerp(o[j], 0.1 + 0.42 * k if hoch else 0.12)
			var oa: Vector3 = u[i].lerp(o[i], 0.5 + 0.42 * k if hoch else 0.86)
			var ob: Vector3 = u[j].lerp(o[j], 0.5 + 0.42 * k if hoch else 0.86)
			b.glied(t * ua, t * ob, 0.045, 0.045, HOLZ_DUNKEL, 4, 0.0, false)
			b.glied(t * ub, t * oa, 0.045, 0.045, HOLZ_DUNKEL.lightened(0.06), 4, 0.0, false)
			b.glied(t * oa, t * ob, 0.055, 0.055, HOLZ.darkened(0.08), 4, 0.0, false)
		# Kopfband (kurze Strebe) unter der Plattform
		var mitte: Vector3 = (o[i] + o[j]) * 0.5
		b.glied(t * u[i].lerp(o[i], 0.8), t * (mitte.lerp(o[i], 0.45)), 0.045, 0.045, HOLZ, 4, 0.0, false)
	# Unterzuege: zwei Balken, die unter der Plattform hervorstehen
	for s: float in [-1.0, 1.0]:
		b.quader(Form.lage(t, Vector3(w * 0.33 * s, 0.4 + h - 0.13, 0)), Vector3(0.13, 0.13, w + 0.26), HOLZ_DUNKEL)
	# Leiter hinten
	var z := w * 0.5 + 0.1
	var y0 := 0.36 if z < 1.02 else 0.03
	for s: float in [-1.0, 1.0]:
		b.glied(t * Vector3(0.19 * s, y0, z), t * Vector3(0.19 * s, 0.4 + h + 0.28, z), 0.035, 0.035, HOLZ_HELL.darkened(0.1), 4, 0.0, false)
	var sprossen := int((h - y0 + 0.5) / 0.3)
	for k in sprossen:
		b.glied(t * Vector3(-0.19, y0 + 0.2 + k * 0.3, z), t * Vector3(0.19, y0 + 0.2 + k * 0.3, z), 0.022, 0.022, HOLZ_HELL, 3, 0.0, false)

# Plattform: einzelne Planken, Randbalken, Bretterbruestung mit verschieden hohen Brettern, Gelaender mit Handlauf
static func plattform(b: Bau, t: Transform3D, h: float, breit: float, stufe: int, farbe: Color, vorn_offen := false) -> void:
	var w := breit * 1.1
	var planken := 5 + stufe
	for k in planken:
		var x := -w * 0.5 + w * (k + 0.5) / planken
		var ueber := 0.05 * ((k * 5) % 3 - 1)
		b.quader(Form.lage(t, Vector3(x, 0.4 + h, ueber * 0.5)), Vector3(w / planken - 0.022, 0.15, w + absf(ueber)), HOLZ_HELL.darkened([0.0, 0.14, 0.06][k % 3]))
	for s in 4:
		var d := Form.ry(s * PI / 2)
		var bretter := 4 + stufe
		for k in bretter:
			var x := -w * 0.5 + w * (k + 0.5) / bretter
			var hb := 0.34 + 0.05 * ((k * 3 + s) % 3)
			b.quader(Form.lage(t, d * Vector3(x, 0.4 + h + 0.05 + hb * 0.5 - 0.12, w * 0.5), d), Vector3(w / bretter - 0.02, hb, 0.05), HOLZ.lightened([0.1, 0.0, 0.05][(k + s) % 3]))
		# Querlatte aussen und Handlauf
		b.quader(Form.lage(t, d * Vector3(0, 0.4 + h + 0.14, w * 0.5 + 0.04), d), Vector3(w + 0.1, 0.07, 0.04), HOLZ_DUNKEL)
		if not (vorn_offen and s == 2):   # Ballista: vorn kein Handlauf, dort liegen Bogen und Bolzen
			b.quader(Form.lage(t, d * Vector3(0, 0.4 + h + 0.78, w * 0.5), d), Vector3(w + 0.08, 0.06, 0.1), HOLZ_HELL)
			hindernisse.append([d * Vector3(-w * 0.5, 0.4 + h + 0.78, w * 0.5), d * Vector3(w * 0.5, 0.4 + h + 0.78, w * 0.5), 0.05, "Handlauf"])
		hindernisse.append([d * Vector3(-w * 0.5, 0.4 + h + 0.2, w * 0.5), d * Vector3(w * 0.5, 0.4 + h + 0.2, w * 0.5), 0.025, "Bruestung"])
	for i in 4:
		var wi := TAU * i / 4.0 + PI / 4
		var ecke := Vector3(cos(wi), 0, sin(wi)) * w * 0.5 * sqrt(2.0)
		b.quader(Form.lage(t, ecke + Vector3(0, 0.4 + h + 0.4, 0)), Vector3(0.12, 0.86, 0.12), HOLZ_DUNKEL.lightened(0.05))
		hindernisse.append([ecke + Vector3(0, 0.4 + h, 0), ecke + Vector3(0, 0.4 + h + 0.83, 0), 0.06, "Pfosten"])
		if stufe >= 2:
			b.zyl(Form.lage(t, ecke + Vector3(0, 0.4 + h + 0.83, 0), Form.ry(PI / 4)), 0.1, 0.0, 0.16, 4, farbe if stufe >= 3 else EISEN.lightened(0.1), 0.0, 0.3)
			b.zyl(Form.lage(t, ecke + Vector3(0, 0.4 + h + 0.3, 0), Form.ry(PI / 4)), 0.1, 0.1, 0.06, 4, EISEN, 0.0, 0.6, false)

# Dach mit Schindelreihen, Traufbrettern, Gratbalken und Knauf; r = halbe Breite, steht auf schraegen Stuetzen
static func dach(b: Bau, t: Transform3D, top: float, w: float, hoehe: float, r: float, farbe: Color, spitze: float, reihen := 3, vor := 0.0) -> void:
	var q := sqrt(2.0)
	var m := Vector3(0, top + hoehe, vor)
	for i in 4:
		var wi := TAU * i / 4.0 + PI / 4
		var ri := Vector3(cos(wi), 0, sin(wi)) * q
		var fuss := ri * w * 0.5 + Vector3(0, top + 0.7, 0)
		var kopf := ri * (r - 0.06) + m
		b.glied(t * fuss, t * kopf, 0.045, 0.04, HOLZ, 4, 0.0, false)
		hindernisse.append([fuss, kopf, 0.045, "Dachstuetze"])
		# Kopfstrebe zur Traufe
		var wj := wi + PI / 2
		var kn := Vector3(cos(wj), 0, sin(wj)) * q * (r - 0.06) + m
		b.glied(t * fuss.lerp(kopf, 0.78), t * (kopf.lerp(kn, 0.3) + Vector3(0, -0.02, 0)), 0.03, 0.03, HOLZ_DUNKEL, 3, 0.0, false)
	for k in reihen:
		var u0 := float(k) / reihen
		var u1 := float(k + 1) / reihen
		var ra := (r + 0.06) * (1.0 - u0) + 0.05
		var ro := (r + 0.06) * (1.0 - u1)
		var y0 := spitze * u0
		var fa := farbe.lightened(0.07 * (k % 2)).darkened(0.05 * k)
		var tl := Form.lage(t, m + Vector3(0, y0 - 0.02, 0), Form.ry(PI / 4))
		b.zyl(tl, ra * q, maxf(ro, 0.0) * q, spitze / reihen + 0.02, 4, fa, 0.0, 0.0, false)
		b.zyl(Form.lage(t, m + Vector3(0, y0 - 0.055, 0), Form.ry(PI / 4)), ra * q, ra * q, 0.04, 4, fa.darkened(0.28), 0.0, 0.0, k == 0)
	# Fugen der Schindeln: je Seite schmale dunkle Leisten, versetzt
	for s in 4:
		var d := Form.ry(s * PI / 2)
		for k in reihen - 1:
			var u0 := float(k) / reihen
			var u1 := float(k + 1) / reihen
			var ra := (r + 0.06) * (1.0 - u0) + 0.05
			var ro := (r + 0.06) * (1.0 - u1)
			var anz := 4 - k
			for j in anz:
				var x := (float(j) + 0.5 + 0.25 * (k % 2)) / anz * 2.0 - 1.0
				if absf(x) > 0.85:
					continue
				var a := d * Vector3(x * ra * 0.9, spitze * u0 + 0.012, ra) + m
				var e := d * Vector3(x * ro * 0.98, spitze * u1 + 0.012, ro) + m
				var sb := d * Vector3(0.014, 0, 0)
				b.viereck(t * (a - sb), t * (a + sb), t * (e + sb), t * (e - sb), farbe.darkened(0.32), 0.0, 0.0, t * m)
	for i in 4:
		var wi := TAU * i / 4.0 + PI / 4
		b.glied(t * (Vector3(cos(wi), 0, sin(wi)) * q * (r + 0.1) + m), t * (m + Vector3(0, spitze, 0)), 0.035, 0.025, HOLZ_DUNKEL, 3, 0.0, false)
	Form.kugel(b, t, m + Vector3(0, spitze + 0.05, 0), Vector3.ONE * 0.08, GOLD, Basis.IDENTITY, 3, 6, 0.0, 0.8)

static func wimpel(b: Bau, t: Transform3D, fuss: Vector3, farbe: Color, hoch := 0.9) -> void:
	b.glied(t * fuss, t * (fuss + Vector3(0, hoch, 0)), 0.03, 0.022, HOLZ_DUNKEL, 4, 0.0, false)
	Form.dorn(b, t, fuss + Vector3(0, hoch, 0), Vector3(0, 0.12, 0), 0.035, GOLD)
	# Schwalbenschwanz mit Welle und Streifen
	var o := fuss + Vector3(0, hoch - 0.03, 0)
	var pk := [Vector3(0, 0, 0), Vector3(0.28, -0.03, 0.05), Vector3(0.62, -0.02, -0.02)]
	for i in 2:
		var a: Vector3 = o + pk[i]
		var e: Vector3 = o + pk[i + 1]
		var ha := 0.3 - 0.05 * i
		var he := 0.25 - 0.05 * i
		b.viereck(t * a, t * e, t * (e - Vector3(0, he, 0)), t * (a - Vector3(0, ha, 0)), farbe, 0.4)
		b.viereck(t * (a + Vector3(0, -ha * 0.4, 0.012)), t * (e + Vector3(0, -he * 0.4, 0.012)), t * (e + Vector3(0, -he * 0.62, 0.012)), t * (a + Vector3(0, -ha * 0.62, 0.012)), farbe.lightened(0.55), 0.4)
		b.viereck(t * (a + Vector3(0, -ha * 0.4, -0.012)), t * (e + Vector3(0, -he * 0.4, -0.012)), t * (e + Vector3(0, -he * 0.62, -0.012)), t * (a + Vector3(0, -ha * 0.62, -0.012)), farbe.lightened(0.55), 0.4)
	var en: Vector3 = o + pk[2]
	b.dreieck(t * en, t * (en + Vector3(0.16, 0.0, 0)), t * (en - Vector3(0, 0.1, 0)), farbe, 0.4)
	b.dreieck(t * (en - Vector3(0, 0.1, 0)), t * (en + Vector3(0.16, -0.22, 0)), t * (en - Vector3(0, 0.2, 0)), farbe, 0.4)

# Rundschild aussen an der Bruestung; p = Mitte, aus = Richtung nach aussen
static func schild(b: Bau, t: Transform3D, p: Vector3, dreh: float, farbe: Color) -> void:
	var l := Form.lage(t, p, Form.ry(dreh) * Form.rx(PI / 2))
	Form.dreh(b, l, [Vector2(0.25, 0.0), Vector2(0.25, 0.04), Vector2(0.2, 0.05)], 8, EISEN.lightened(0.15), [], 0.0, 0.6)
	Form.dreh(b, l, [Vector2(0.2, 0.05), Vector2(0.07, 0.085)], 8, farbe)
	Form.dreh(b, l, [Vector2(0.08, 0.07), Vector2(0.05, 0.12), Vector2(0.0, 0.13)], 6, GOLD, [], 0.0, 0.7)

static func kiste(b: Bau, t: Transform3D, p: Vector3, bolzen: bool, dreh := 0.0) -> void:
	var kt := Form.lage(t, p + Vector3(0, 0.14, 0), Form.ry(dreh))
	for s: float in [-1.0, 1.0]:
		for k in 2:
			b.quader(Form.lage(kt, Vector3(0, -0.06 + k * 0.13, 0.13 * s)), Vector3(0.38, 0.12, 0.025), HOLZ_HELL.darkened(0.1 * k))
		b.quader(Form.lage(kt, Vector3(0.19 * s, 0, 0)), Vector3(0.025, 0.26, 0.24), HOLZ)
		for z: float in [-1.0, 1.0]:
			b.quader(Form.lage(kt, Vector3(0.185 * s, 0.0, 0.13 * z)), Vector3(0.05, 0.28, 0.05), EISEN, 0.0, 0.5)
	b.quader(Form.lage(kt, Vector3(0, -0.02, 0)), Vector3(0.36, 0.2, 0.22), HOLZ_DUNKEL.darkened(0.3))
	var anzahl := 4 if bolzen else 6
	for k in anzahl:
		var x := -0.13 + 0.26 * k / maxf(anzahl - 1, 1)
		var z := 0.06 * sin(k * 2.3)
		var neig := Vector3(0.08 * sin(k * 1.7), 1.0, 0.07 * cos(k * 1.3)).normalized()
		var fuss := Vector3(x, 0.05, z)
		var lang := 0.46 if bolzen else 0.4
		var kopf := fuss + neig * lang
		Form.rohr(b, kt, [fuss, kopf], [0.028, 0.026] if bolzen else [0.014, 0.014], HOLZ_HELL.lightened(0.15), 3)
		if bolzen:
			Form.dorn(b, kt, kopf, neig * 0.13, 0.05, EISEN.lightened(0.2), 4)
		else:
			for d: Vector3 in [Vector3(0.045, 0, 0), Vector3(0, 0, 0.045)]:
				b.viereck(kt * (kopf + d), kt * (kopf - d), kt * (kopf - d - neig * 0.1), kt * (kopf + d - neig * 0.1), [Color(0.95, 0.93, 0.88), Color(0.85, 0.25, 0.2)][k % 2])

# ---------------- Wachtuerme ----------------
# Bogenturm und Wachposten sind feste Holzbauten: im Spiel dreht sich nicht der Turm, nur die Leute darauf wenden sich
# zum Ziel. Die offene Seite mit den Leuten zeigt immer zur Spielkamera (Kamera schaut nach -z), dadurch verdeckt das
# Dach sie nicht (AE-61 Punkt 6). dreh_fest = false: Turm samt Leuten wie uebergeben (Feldbuch, Nahbilder).
static var dreh_fest := true
static var leute_dreh := 0.0        # Blickrichtung der Leute gegenueber dem Turm
static var schuetzen_hinten := false  # Gegenprobe "Leute in der Spielkamera sichtbar": Leute an der abgewandten Seite

static func turm_lage(t: Transform3D, art: String) -> Transform3D:
	if not dreh_fest or not art in ["bogen", "wache"]:
		return t
	var fest := 0.35 * sin(t.origin.x * 1.7 + t.origin.z)
	return Transform3D(Basis(Vector3.UP, fest).scaled(Vector3.ONE * t.basis.x.length()), t.origin)

static func _yaw(t: Transform3D) -> float:
	return atan2(t.basis.z.x, t.basis.z.z)

# Lage eines Bogenschuetzen (k = 0 .. stufe-1) auf der Plattform
static func schuetze_lage(t: Transform3D, stufe: int, k: int, top: float, breit: float, dreh: float) -> Transform3D:
	var z := breit * 0.55 - 0.62
	return Transform3D(t.basis * Form.ry(dreh) * Basis.from_scale(Vector3.ONE * 0.75), t * Vector3((k - (stufe - 1) * 0.5) * (0.74 if stufe < 3 else 0.64), top, -z if schuetzen_hinten else z))

# Spitze des Pfeils des mittleren Schuetzen (Muendung im Spiel)
static func bogen_muendung(t: Transform3D, stufe: int, top: float, breit: float) -> Vector3:
	var tl := turm_lage(t, "bogen")
	return schuetze_lage(tl, stufe, stufe / 2, top, breit, _yaw(t) - _yaw(tl)) * Vector3(0.0, 1.32, -0.75)

static func wachturm(b: Bau, t0: Transform3D, art: String, stufe: int, breit: float) -> void:
	var t := turm_lage(t0, art)
	var dreh := _yaw(t0) - _yaw(t) + leute_dreh
	hindernisse = []
	Figuren.turm_teile = []
	_fein(b)
	Figuren._tt(b, "turm")
	fundament(b, t, stufe)
	var h := 1.0 + 0.6 * stufe if art != "wache" else 2.0 + 0.9 * stufe
	var top := 0.4 + h + 0.1
	if art == "kanone":
		_kanone(b, t, stufe, h, top)
	else:
		var farbe: Color = {"bogen": Color(0.3, 0.5, 0.26), "ballista": Color(0.72, 0.5, 0.2), "wache": Color(0.66, 0.18, 0.18)}[art]
		gestell(b, t, h, breit, stufe, art == "wache")
		plattform(b, t, h, breit, stufe, farbe, art == "ballista")
		match art:
			"bogen": _bogen(b, t, stufe, top, breit, dreh)
			"ballista": _ballista(b, t, stufe, top, breit)
			"wache": _wache(b, t, stufe, top, breit, dreh)
	Figuren._tt(b, "")
	_fein(b, false)

# Bogenturm: Schuetzen nebeneinander an der Vorderkante, Dach hoch und schmaler als die Plattform (Nico 22:15 "Mit Dach"),
# dadurch bleiben die Schuetzen auch in der schraegen Spielkamera zu sehen
static func _bogen(b: Bau, t: Transform3D, stufe: int, top: float, breit: float, dreh: float) -> void:
	var w := breit * 1.1
	var gruen := Color(0.3, 0.52, 0.26)
	for k in stufe:
		Figuren._tt(b, "mensch%d" % (k + 1))
		var mt := schuetze_lage(t, stufe, k, top, breit, dreh)
		person(b, mt, "schuetze", JACKEN[k], Figuren.LEUTE_HAARE[k], Figuren.LEUTE_HAUT[k])
		langbogen(b, mt)
	Figuren._tt(b, "kiste")
	kiste(b, t, Vector3(w * 0.5 - 0.38, top - 0.02, -w * 0.5 + 0.34), false)
	Figuren._tt(b, "turm")
	dach(b, t, top, w, 2.6 + 0.05 * stufe, 0.66 + 0.09 * stufe, gruen, 0.56 + 0.07 * stufe, 2 if stufe == 1 else 3)
	if stufe >= 2:
		for s: float in [-1.0, 1.0]:
			schild(b, t, Vector3(s * w * 0.3, top + 0.14, -w * 0.5 - 0.06), PI, gruen)
	if stufe >= 3:
		for s: float in [-1.0, 1.0]:
			schild(b, t, Vector3(w * 0.5 * s + 0.06 * s, top + 0.14, -w * 0.12), PI / 2 * s, gruen)
			schild(b, t, Vector3(w * 0.5 * s + 0.06 * s, top + 0.14, w * 0.25), PI / 2 * s, gruen)
		wimpel(b, t, Vector3(0, top + 2.75 + 0.77 + 0.08, 0), Color(0.35, 0.65, 0.3), 0.7)

# Teile der Ballista (AE-61): Schiene in Hueft- statt Augenhoehe, damit die Sehne nie im Gesicht des Schuetzen endet;
# Stufe III hat den zweiten Bogen dicht ueber dem ersten, Schuetze und Lader stehen beide frei dahinter.
const VOR := -0.85
static func ballista_teile(stufe: int, top: float) -> Array:
	var aus := []
	for k in (2 if stufe >= 3 else 1):
		var y := top + 0.62 + k * 0.32
		var sp := 0.75 + 0.18 * stufe
		aus.append([Vector3(0, y, -0.85 + VOR), Vector3(0, y, 0.55 + VOR), 0.1, "schiene"])
		for s: float in [-1.0, 1.0]:
			var p := [Vector3(0.08 * s, y + 0.09, -0.74 + VOR), Vector3(sp * 0.35 * s, y + 0.12, -0.82 + VOR), Vector3(sp * 0.72 * s, y + 0.1, -0.68 + VOR), Vector3(sp * s, y + 0.08, -0.42 + VOR)]
			for i in 3:
				aus.append([p[i], p[i + 1], [0.085, 0.075, 0.055][i], "bogen", [0.075, 0.055, 0.035][i]])
			aus.append([p[3], p[3], 0.06, "spitze"])
			aus.append([p[3], Vector3(0, y + 0.1, 0.12 + VOR), 0.018, "sehne"])
		aus.append([Vector3(0, y + 0.12, 0.12 + VOR), Vector3(0, y + 0.12, -0.95 + VOR), 0.035, "bolzen"])
		aus.append([Vector3(0, y + 0.12, -0.95 + VOR), Vector3(0, y + 0.12, -1.23 + VOR), 0.075, "bolzenspitze"])
	aus.append([Vector3(0, top, 0.28 + VOR), Vector3(0, top + 0.56, 0.28 + VOR), 0.16, "pfosten"])
	return aus

static func ballista_schuetze(top: float, stufe := 2) -> Vector3:
	return Vector3(0.0, top, 0.36 if stufe < 3 else 0.4)

static func _ballista(b: Bau, t: Transform3D, stufe: int, top: float, breit: float) -> void:
	var w := breit * 1.1
	var hell := Color(0.76, 0.58, 0.34)
	for teil in ballista_teile(stufe, top):
		var pa: Vector3 = teil[0]
		var pb: Vector3 = teil[1]
		match teil[3]:
			"schiene":
				var m := (pa + pb) * 0.5
				var l := absf(pb.z - pa.z)
				b.quader(Form.lage(t, m), Vector3(0.15, 0.1, l), HOLZ_DUNKEL.lightened(0.05))
				for s: float in [-1.0, 1.0]:
					b.quader(Form.lage(t, m + Vector3(0.065 * s, 0.065, 0)), Vector3(0.035, 0.05, l), HOLZ_HELL)
				# Eisenbeschlag am Bogen, Abzugsklotz mit Haken fuer die Sehne
				Form.block(b, t, pa + Vector3(0, 0.05, 0.11), Vector3(0.24, 0.2, 0.14), EISEN, Basis.IDENTITY, 0.2, 0.5)
				Form.block(b, t, Vector3(0, pa.y + 0.09, 0.17 + VOR), Vector3(0.13, 0.13, 0.12), EISEN.lightened(0.1), Basis.IDENTITY, 0.2, 0.5)
				# Kurbel hinten: Welle mit zwei Griffen
				var kz := 0.46 + VOR
				b.glied(t * Vector3(-0.2, pa.y, kz), t * Vector3(0.2, pa.y, kz), 0.05, 0.05, SEIL.darkened(0.3), 6, 0.0, true)
				for s: float in [-1.0, 1.0]:
					for g in 2:
						var gd := Vector3(0, cos(PI / 4 + g * PI / 2), sin(PI / 4 + g * PI / 2)) * 0.13
						b.glied(t * (Vector3(0.21 * s, pa.y, kz) - gd), t * (Vector3(0.21 * s, pa.y, kz) + gd), 0.018, 0.018, HOLZ_HELL, 3, 0.0, false)
			"bogen":
				Form.rohr(b, t, [pa, pb], [teil[2], teil[4]], hell, 5)
				if teil[4] > 0.06 or stufe >= 2:
					var bm := pa.lerp(pb, 0.5)
					var bd := (pb - pa).normalized() * 0.035
					var br: float = (teil[2] + teil[4]) * 0.5 + 0.012
					Form.rohr(b, t, [bm - bd, bm + bd], [br, br], EISEN if stufe >= 2 else SEIL.darkened(0.25), 5)
			"spitze":
				Form.kugel(b, t, pa, Vector3.ONE * teil[2], EISEN, Basis.IDENTITY, 2, 5, 0.0, 0.5)
			"sehne":
				b.glied(t * pa, t * pb, teil[2], teil[2], SEIL, 3, 0.0, false)
			"bolzen":
				b.glied(t * pa, t * pb, teil[2], teil[2], HOLZ_HELL.lightened(0.2), 4, 0.0, false)
				for d: Vector3 in [Vector3(0.08, 0.03, 0), Vector3(-0.08, 0.03, 0), Vector3(0, 0.1, 0)]:
					b.dreieck(t * (pa + Vector3(0, 0, -0.32)), t * (pa + Vector3(0, 0, -0.08)), t * (pa + d + Vector3(0, 0, -0.05)), Color(0.85, 0.25, 0.2))
			"bolzenspitze":
				Form.dorn(b, t, pa, pb - pa, teil[2], EISEN.lightened(0.25), 4)
			"pfosten":
				# Drehpfosten mit Fussstreben und Drehkranz
				b.zyl(Form.lage(t, pa), 0.14, 0.11, pb.y - pa.y, 6, HOLZ)
				b.zyl(Form.lage(t, pb - Vector3(0, 0.1, 0)), 0.19, 0.19, 0.08, 8, EISEN, 0.0, 0.5)
				for i in 4:
					var wi := TAU * i / 4.0 + PI / 4
					var fuss := Vector3(cos(wi) * 0.34, 0.03, sin(wi) * 0.34)
					b.glied(t * (pa + fuss), t * (pa + Vector3(cos(wi) * 0.1, 0.36, sin(wi) * 0.1)), 0.04, 0.035, HOLZ_DUNKEL, 4, 0.0, false)
	if stufe >= 2:
		Figuren._tt(b, "mensch1")
		person(b, Transform3D(t.basis * Basis.from_scale(Vector3.ONE * Figuren.SCHUETZE_GROESSE), t * ballista_schuetze(top, stufe)), "richt", Color(0.55, 0.4, 0.22), Figuren.LEUTE_HAARE[0], Figuren.LEUTE_HAUT[0])
	if stufe >= 3:
		Figuren._tt(b, "mensch2")
		# Lader frei links hinten neben dem Schuetzen, mit Ersatzbolzen in der Hand (Punkt 4)
		var lt := Transform3D(t.basis * Form.ry(-0.35) * Basis.from_scale(Vector3.ONE * Figuren.SCHUETZE_GROESSE), t * Vector3(-0.68, top, 0.42))
		person(b, lt, "lader", Color(0.28, 0.38, 0.6), Figuren.LEUTE_HAARE[1], Figuren.LEUTE_HAUT[1])
		Form.rohr(b, lt, [Vector3(0.37, 0.55, -0.18), Vector3(0.37, 1.42, -0.18)], [0.032, 0.032], HOLZ_HELL.lightened(0.15), 4)
		Form.dorn(b, lt, Vector3(0.37, 1.42, -0.18), Vector3(0, 0.2, 0), 0.06, EISEN.lightened(0.25))
	Figuren._tt(b, "kiste")
	kiste(b, t, Vector3(w * 0.5 - 0.3, top - 0.02, w * 0.5 - 0.36), true, PI / 2)
	Figuren._tt(b, "turm")
	if stufe >= 2:
		for s: float in [-1.0, 1.0]:
			schild(b, t, Vector3(w * 0.5 * s + 0.06 * s, top + 0.14, 0.0), PI / 2 * s, Color(0.72, 0.5, 0.2))
	if stufe >= 3:
		for s: float in [-1.0, 1.0]:
			wimpel(b, t, Vector3(w * 0.5 * s, top + 0.86, w * 0.5), Color(0.8, 0.55, 0.2), 0.75)

# Wachposten: Wachen mit Helm und Speer, II Laterne und Signalhorn, III zweite Wache und Feuerkorb
static func _wache(b: Bau, t: Transform3D, stufe: int, top: float, breit: float, dreh: float) -> void:
	var w := breit * 1.1
	var plaetze := [Vector3(-0.1, 0, 0.22)] if stufe < 3 else [Vector3(-0.42, 0, 0.36), Vector3(0.4, 0, 0.36)]
	for k in plaetze.size():
		Figuren._tt(b, "mensch%d" % (k + 1))
		var dr := 0.0 if plaetze.size() == 1 else (0.3 if k == 0 else -0.3)
		if schuetzen_hinten:
			plaetze[k].z = -plaetze[k].z - 0.1
		var mt := Transform3D(t.basis * Form.ry(dr + dreh) * Basis.from_scale(Vector3.ONE * 0.7), t * (plaetze[k] + Vector3(0, top, 0)))
		var horn: bool = k == 0 and stufe >= 2
		person(b, mt, "horn" if horn else "wache", Color(0.66, 0.18, 0.18), Figuren.LEUTE_HAARE[k], Figuren.LEUTE_HAUT[k])
		Form.rohr(b, mt, [Vector3(0.36, 0.03, -0.2), Vector3(0.36, 1.85, -0.2)], [0.02, 0.02], HOLZ_HELL, 4)
		Form.platte(b, Form.lage(mt, Vector3(0.36, 1.83, -0.2)), [Vector2(-0.03, 0), Vector2(0.03, 0), Vector2(0.065, 0.1), Vector2(0, 0.3), Vector2(-0.065, 0.1)], 0.025, EISEN.lightened(0.4), null, 0.0, 0.7)
		if horn:
			Form.rohr(b, mt, [Vector3(-0.1, 1.52, -0.22), Vector3(-0.22, 1.4, -0.35), Vector3(-0.28, 1.5, -0.55)], [0.018, 0.035, 0.085], Color(0.88, 0.78, 0.52), 6)
	Figuren._tt(b, "kiste")
	kiste(b, t, Vector3(w * 0.5 - 0.36, top - 0.02, -w * 0.5 + 0.32), false)
	Figuren._tt(b, "turm")
	dach(b, t, top, w, 2.5, w * 0.5 - 0.02, Color(0.66, 0.18, 0.18), 0.7)
	wimpel(b, t, Vector3(0, top + 3.3, 0), Color(1.0, 0.85, 0.35), 0.85)
	if stufe >= 2:
		var lp := Vector3(w * 0.5 + 0.12, top + 1.2, -w * 0.5 - 0.12) if dinge_alt else Vector3(w * 0.5 + 0.34, top + 1.28, -w * 0.5 + 0.02)
		if not dinge_alt:
			# Ausleger an der Dachstuetze, Laterne haengt an einer Kette frei neben dem Turm
			var an := Vector3(w * 0.5 - 0.01, top + 1.62, -w * 0.5 + 0.02)
			b.glied(t * an, t * Vector3(lp.x + 0.05, top + 1.62, lp.z), 0.025, 0.02, EISEN, 4, 0.0, true)
			b.glied(t * (an + Vector3(0, -0.22, 0)), t * Vector3(lp.x - 0.12, top + 1.61, lp.z), 0.016, 0.016, EISEN, 3, 0.0, false)
			b.glied(t * Vector3(lp.x, top + 1.61, lp.z), t * (lp + Vector3(0, 0.22, 0)), 0.012, 0.012, EISEN, 3, 0.0, false)
		Figuren._tt(b, "ding_laterne")
		if dinge_alt:
			b.kugel(Form.lage(t, lp, Basis.from_scale(Vector3(0.12, 0.16, 0.12))), GOLD, 3, 6)
		else:
			b.zyl(Form.lage(t, lp + Vector3(0, -0.14, 0)), 0.1, 0.12, 0.035, 6, EISEN)
			b.zyl(Form.lage(t, lp + Vector3(0, -0.1, 0)), 0.075, 0.085, 0.2, 6, Color(1.0, 0.75, 0.3), 3.0, 0.0, false)
			b.zyl(Form.lage(t, lp + Vector3(0, 0.1, 0)), 0.13, 0.03, 0.1, 6, EISEN)
			for i in 3:
				var wi := TAU * i / 3.0
				b.glied(t * (lp + Vector3(cos(wi) * 0.1, -0.12, sin(wi) * 0.1)), t * (lp + Vector3(cos(wi) * 0.1, 0.11, sin(wi) * 0.1)), 0.012, 0.012, EISEN, 3, 0.0, false)
		Figuren._tt(b, "turm")
	if stufe >= 3:
		var fp := Vector3(-w * 0.5 + 0.34, top - 0.02, -w * 0.5 + 0.34) if dinge_alt else Vector3(-w * 0.5 + 0.48, top, -w * 0.5 + 0.48)
		Figuren._tt(b, "ding_feuerkorb")
		if dinge_alt:
			b.zyl(Form.lage(t, fp), 0.2, 0.26, 0.22, 6, EISEN)
			b.kugel(Form.lage(t, fp + Vector3(0, 0.38, 0), Basis.from_scale(Vector3(0.2, 0.28, 0.2))), Color(1.0, 0.55, 0.15), 3, 6, 5.0)
		else:
			# Dreibein, offener Korb aus Stegen, Scheite, Flammen
			for i in 3:
				var wi := TAU * i / 3.0 + 0.5
				b.glied(t * (fp + Vector3(cos(wi) * 0.2, 0.01, sin(wi) * 0.2)), t * (fp + Vector3(cos(wi) * 0.1, 0.3, sin(wi) * 0.1)), 0.018, 0.018, EISEN, 3, 0.0, false)
			b.zyl(Form.lage(t, fp + Vector3(0, 0.27, 0)), 0.13, 0.15, 0.05, 6, EISEN)
			for i in 6:
				var wi := TAU * i / 6.0
				b.glied(t * (fp + Vector3(cos(wi) * 0.14, 0.3, sin(wi) * 0.14)), t * (fp + Vector3(cos(wi) * 0.21, 0.5, sin(wi) * 0.21)), 0.014, 0.014, EISEN, 3, 0.0, false)
			b.zyl(Form.lage(t, fp + Vector3(0, 0.46, 0)), 0.2, 0.21, 0.035, 6, EISEN.lightened(0.1), 0.0, 0.5, false)
			for i in 3:
				var wi := TAU * i / 3.0
				b.glied(t * (fp + Vector3(cos(wi) * 0.13, 0.34, sin(wi) * 0.13)), t * (fp + Vector3(-cos(wi) * 0.1, 0.44, -sin(wi) * 0.1)), 0.03, 0.03, HOLZ_DUNKEL, 4, 0.0, true)
			for i in 4:
				var wi := TAU * i / 4.0
				var gr := 0.42 if i == 0 else 0.26
				Form.rohr(b, t, [fp + Vector3(cos(wi) * 0.06 * float(i > 0), 0.4, sin(wi) * 0.06 * float(i > 0)), fp + Vector3(cos(wi) * 0.09 * float(i > 0), 0.4 + gr * 0.4, sin(wi) * 0.09 * float(i > 0)), fp + Vector3(cos(wi) * 0.05 * float(i > 0), 0.4 + gr, sin(wi) * 0.05)], [0.05, 0.075, 0.0], Color(1.0, 0.72, 0.25) if i == 0 else Color(1.0, 0.45, 0.1), 5, 4.0)
		Figuren._tt(b, "turm")

# Kanonenturm: Mauerwerk aus versetzten Bloecken, Zinnen, Schiessscharten, Tuer; Kanone auf Raederlafette
static func _kanone(b: Bau, t: Transform3D, stufe: int, h: float, top: float) -> void:
	var lagen := 3 + stufe
	b.zyl(Form.lage(t, Vector3(0, 0.36, 0)), 0.82, 0.72, h + 0.04, 8, STEIN.darkened(0.3), 0.0, 0.0, true, HOLZ_DUNKEL)
	for k in lagen:
		var u := (k + 0.5) / lagen
		var r := lerpf(0.84, 0.74, u)
		for i in 8:
			var wi := TAU * (i + 0.5 * (k % 2)) / 8.0
			Form.block(b, t, Vector3(cos(wi) * r, 0.4 + h * u, sin(wi) * r), Vector3(0.18, h / lagen - 0.025, r * 0.8 - 0.03), STEIN_HELL.darkened(0.05 * ((i * 3 + k * 5) % 4)), Form.ry(-wi), 0.3)
	# Kranz und Zinnen
	b.zyl(Form.lage(t, Vector3(0, 0.4 + h - 0.05, 0), Form.ry(PI / 8)), 0.86, 1.0, 0.12, 8, STEIN, 0.0, 0.0, true, HOLZ_HELL.darkened(0.15))
	for i in 8:
		var wi := TAU * i / 8.0
		Form.block(b, t, Vector3(cos(wi) * 0.86, 0.4 + h + 0.22, sin(wi) * 0.86), Vector3(0.2, 0.34 if i % 2 == 0 else 0.24, 0.36), STEIN_HELL, Form.ry(-wi), 0.3)
		if stufe >= 2 and i % 2 == 0:
			Form.block(b, t, Vector3(cos(wi) * 0.86, 0.4 + h + 0.42, sin(wi) * 0.86), Vector3(0.28, 0.08, 0.44), STEIN.darkened(0.1), Form.ry(-wi), 0.3)
	# Tuer hinten mit Beschlag, Schiessscharten seitlich
	Form.platte(b, Form.lage(t, Vector3(0, 0.42, 0.95)), [Vector2(-0.2, 0), Vector2(0.2, 0), Vector2(0.2, 0.5), Vector2(0.1, 0.66), Vector2(-0.1, 0.66), Vector2(-0.2, 0.5)], 0.07, HOLZ, STEIN.darkened(0.2))
	for y in [0.15, 0.42]:
		b.quader(Form.lage(t, Vector3(0, 0.42 + y, 0.99)), Vector3(0.36, 0.045, 0.02), EISEN)
	for s: float in [-1.0, 1.0]:
		b.quader(Form.lage(t, Vector3(0.9 * s, 0.4 + h * 0.55, 0)), Vector3(0.06, 0.34, 0.09), Color(0.08, 0.07, 0.08))
	Figuren._tt(b, "rohr")   # Rohr, Lafette und Schild drehen im Spiel zum Ziel
	var rohre := 2 if stufe >= 3 else 1
	for ri in rohre:
		var x := 0.0 if rohre == 1 else (-0.29 if ri == 0 else 0.29)
		var dick := (0.15 + 0.035 * stufe) * (0.86 if rohre == 2 else 1.0)
		var hi := Vector3(x, top + 0.42, 0.42)
		var vo := Vector3(x, top + 0.62, -0.72 - 0.18 * stufe)
		# Rohr: Knauf, Bodenstueck, Lauf, Muendungswulst, dunkle Muendung
		Form.rohr(b, t, [hi + Vector3(0, -0.03, 0.12), hi, hi.lerp(vo, 0.12), hi.lerp(vo, 0.55), hi.lerp(vo, 0.88), hi.lerp(vo, 0.92), vo], [dick * 0.4, dick * 1.05, dick * 1.1, dick * 0.86, dick * 0.76, dick * 1.12, dick * 1.05], EISEN, 9, 0.0, true, null, 0.6)
		var ri_v := (vo - hi).normalized()
		Form.rohr(b, t, [vo + ri_v * 0.001, vo + ri_v * 0.012], [dick * 0.66, dick * 0.64], Color(0.04, 0.04, 0.05), 8, 0.0, true)
		for u in [0.3, 0.6]:
			var m := hi.lerp(vo, u)
			Form.rohr(b, t, [m - ri_v * 0.035, m + ri_v * 0.035], [dick * 1.14 - 0.12 * dick * u, dick * 1.14 - 0.12 * dick * u], GOLD if stufe >= 2 else EISEN.lightened(0.2), 9, 0.0, false, null, 0.7)
		# Lafette mit zwei Raedern
		b.quader(Form.lage(t, Vector3(x, top + 0.2, 0.12), Form.rx(0.1)), Vector3(dick * 1.7, 0.16, 0.85), HOLZ_DUNKEL)
		for s: float in [-1.0, 1.0]:
			if rohre == 2 and s * x < 0:
				continue
			Form.dreh(b, Form.lage(t, Vector3(x + (dick * 0.85 + 0.03) * s, top + 0.2, 0.0), Form.rz(PI / 2)), [Vector2(0.0, -0.035), Vector2(0.2, -0.03), Vector2(0.2, 0.03), Vector2(0.0, 0.035)], 8, HOLZ_HELL, [HOLZ_HELL, EISEN, HOLZ_HELL])
	if stufe >= 2:
		# Schutzschild vor der Kanone, genietet
		for s: float in [-1.0, 1.0]:
			Form.platte(b, Form.lage(t, Vector3(0.5 * s, top + 0.02, -0.5), Form.ry(-0.35 * s)), [Vector2(-0.16, 0), Vector2(0.16, 0), Vector2(0.16, 0.5), Vector2(0.04, 0.66), Vector2(-0.16, 0.66)], 0.05, EISEN.lightened(0.18), null, 0.0, 0.6)
	# Kugelstapel
	Figuren._tt(b, "turm")
	for k in [3, 6, 10][stufe - 1]:
		var reihe := 0 if k < 6 else (1 if k < 9 else 2)
		var i: int = k if reihe == 0 else (k - 6 if reihe == 1 else 0)
		var br := 3 - reihe
		var px := -0.12 * (br - 1) + 0.24 * (i % br)
		var pz: float = 0.0 if reihe == 2 else (0.0 if i < br else 0.21)
		Form.kugel(b, t, Vector3(px * 0.75, top + 0.07 + reihe * 0.14, 0.62 + pz * 0.6 - 0.05), Vector3.ONE * 0.09, Color(0.13, 0.13, 0.15), Basis.IDENTITY, 3, 6, 0.0, 0.4)
	if stufe >= 3:
		wimpel(b, t, Vector3(0.62, top + 0.1, 0.62), Color(0.75, 0.5, 0.2), 1.3)

# ---------------- Kristalltuerme ----------------
static func sockel(b: Bau, t: Transform3D, rune: Color, leucht: float) -> void:
	b.zyl(t, 1.12, 1.1, 0.3, 8, STEIN.darkened(0.25), 0.0, 0.0, true, STEIN)
	for i in 8:
		var w := TAU * (i + 0.5) / 8.0
		Form.block(b, t, Vector3(cos(w) * 1.08, 0.15 + 0.01 * (i % 2), sin(w) * 1.08), Vector3(0.26, 0.3 + 0.02 * (i % 2), 0.86), STEIN_HELL.darkened(0.12 + 0.05 * (i % 3)), Form.ry(-w), 0.3)
	b.zyl(Form.lage(t, Vector3(0, 0.28, 0)), 1.0, 0.94, 0.12, 8, STEIN, 0.0, 0.0, true, STEIN_HELL)
	for i in 8:
		var w := TAU * (i + 0.5) / 8.0
		b.quader(Form.lage(t, Vector3(cos(w) * 0.8, 0.41, sin(w) * 0.8), Form.ry(-w)), Vector3(0.08, 0.02, 0.3), rune, leucht)
		# schmale Fugen zwischen den Platten
		var wf := TAU * i / 8.0
		b.viereck(t * Vector3(cos(wf - 0.015) * 0.92, 0.403, sin(wf - 0.015) * 0.92), t * Vector3(cos(wf + 0.015) * 0.92, 0.403, sin(wf + 0.015) * 0.92), t * Vector3(cos(wf + 0.04) * 0.4, 0.403, sin(wf + 0.04) * 0.4), t * Vector3(cos(wf - 0.04) * 0.4, 0.403, sin(wf - 0.04) * 0.4), STEIN.darkened(0.25), 0.0, 0.0, t * Vector3(0, 0, 0))

static func _ring(b: Bau, t: Transform3D, p: Vector3, d: Basis, r: float, dick: float, seg: int, f: Color, glanz := 0.8, leucht := 0.0) -> void:
	Form.dreh(b, Form.lage(t, p, d), [Vector2(r - dick, 0), Vector2(r, -dick * 0.8), Vector2(r + dick, 0), Vector2(r, dick * 0.8), Vector2(r - dick, 0)], seg, f, [f.darkened(0.15), f.darkened(0.05), f.lightened(0.1), f], leucht, glanz)

# Splitterkranz am Fuss, je Turmart in ihrer Farbe
static func _splitter(b: Bau, t: Transform3D, r: float, y: float, n: int, f: Color, gr: float, neig := 0.5) -> void:
	for i in n:
		var w := TAU * i / n + 0.35
		var g := gr * (0.7 + 0.3 * ((i * 5) % 3))
		b.kristall(Form.lage(t, Vector3(cos(w) * r, y, sin(w) * r), Basis(Vector3(sin(w), 0, -cos(w)), neig)), 0.07 * g / 0.4, g * 0.6, g * 0.6, 4, f.lightened(0.12 * (i % 2)), 1.3, 1.0, 0.05)

static func kristallturm(b: Bau, t: Transform3D, art: String, stufe: int) -> void:
	var f: Color = Figuren.ART2[art][0]
	var hell: Color = Figuren.ART2[art][1]
	_fein(b)
	sockel(b, t, f, 2.0)
	var o := 0.4
	match art:
		"kristall":
			# Lichtturm: gemauerte Saeule mit Kapitell, Runen, Krallen halten das Prisma
			var hs := 1.2 + 0.3 * stufe
			Form.dreh(b, Form.lage(t, Vector3(0, o, 0)), [Vector2(0.62, 0), Vector2(0.62, 0.14), Vector2(0.5, 0.2), Vector2(0.4, hs * 0.55), Vector2(0.44, hs * 0.58), Vector2(0.44, hs * 0.66), Vector2(0.36, hs * 0.7), Vector2(0.34, hs - 0.18), Vector2(0.52, hs), Vector2(0.52, hs + 0.08), Vector2(0.0, hs + 0.1)], 8, STEIN_HELL, [STEIN, STEIN, STEIN_HELL, STEIN, GOLD, STEIN, STEIN_HELL, STEIN_HELL.lightened(0.1), GOLD, STEIN])
			var top := o + hs
			var schwebe := 0.6 if stufe >= 3 else 0.0
			for i in 4:
				var w := TAU * i / 4.0 + PI / 4
				# Lichtrune an jeder zweiten Seite
				var nn := Vector3(cos(w), 0, sin(w))
				Form.zeichen(b, Form.lage(t, nn * 0.462 + Vector3(0, o + hs * 0.32, 0), Form.ry(-w + PI / 2)), [[Vector2(0, -0.16), Vector2(0, 0.16)], [Vector2(-0.07, 0.03), Vector2(0, 0.12), Vector2(0.07, 0.03)]], 0.03, hell, 2.5)
				Form.rohr(b, t, [nn * 0.44 + Vector3(0, top - 0.02, 0), nn * 0.56 + Vector3(0, top + 0.28, 0), nn * 0.42 + Vector3(0, top + 0.62, 0)], [0.075, 0.06, 0.0], GOLD if stufe >= 2 else STEIN, 4, 0.0, false, null, 0.7)
			b.kristall(Form.lage(t, Vector3(0, top + 0.3 + schwebe, 0)), 0.3, 0.9 + 0.2 * stufe, 0.5, 6, f, 2.2)
			_splitter(b, t, 0.3, top + 0.08, 3 + stufe, f, 0.4, 0.4)
			if stufe >= 2:
				var n := 4 + 2 * (stufe - 2)
				for i in n:
					var w := TAU * i / float(n)
					var l := Form.lage(t, Vector3(cos(w) * 0.78, top + 0.62 + schwebe, sin(w) * 0.78), Form.ry(-w + PI / 2) * Form.rx(-0.3))
					Form.platte(b, l, [Vector2(-0.13, -0.24), Vector2(0.13, -0.24), Vector2(0.18, 0.08), Vector2(0, 0.34), Vector2(-0.18, 0.08)], 0.05, Color(0.85, 0.9, 1.0), GOLD, 0.8, 1.0)
			if stufe >= 3:
				_ring(b, t, Vector3(0, top + 0.75 + schwebe, 0), Basis.IDENTITY, 0.62, 0.04, 14, GOLD)
				_ring(b, t, Vector3(0, top + 2.42, 0), Basis.IDENTITY, 0.36, 0.045, 12, hell, 1.0, 3.0)
		"blitz":
			# Spulenturm: Kupferwicklungen, Isolatoren, Kabel vom Sockel, Stufe III drei Zinken mit Kugel
			Form.dreh(b, Form.lage(t, Vector3(0, o, 0)), [Vector2(0.62, 0), Vector2(0.62, 0.12), Vector2(0.5, 0.18), Vector2(0.48, 0.42), Vector2(0.56, 0.46), Vector2(0.56, 0.54), Vector2(0.0, 0.56)], 8, EISEN, [EISEN, EISEN.lightened(0.15), EISEN, EISEN.lightened(0.1), KUPFER(), EISEN], 0.0, 0.5)
			var hs := 1.2 + 0.5 * stufe
			b.zyl(Form.lage(t, Vector3(0, o + 0.5, 0)), 0.18, 0.14, hs, 6, KUPFER(), 0.0, 0.7)
			for k in 2 + stufe:
				var y := o + 0.72 + k * (hs - 0.3) / (2 + stufe)
				var r := 0.42 - k * 0.04
				_ring(b, t, Vector3(0, y + 0.05, 0), Basis.IDENTITY, r - 0.07, 0.085, 12, KUPFER().darkened(0.12 * (k % 2)))
				b.zyl(Form.lage(t, Vector3(0, y + 0.13, 0)), r * 0.72, r * 0.5, 0.1, 8, Color(0.86, 0.88, 0.95), 0.0, 0.7, false)
			for i in 4:
				var w := TAU * i / 4.0 + PI / 4
				var a := Vector3(cos(w), 0, sin(w))
				# Streben und Kabel, Bolzen auf dem Fuss
				Form.rohr(b, t, [a * 0.86 + Vector3(0, o + 0.02, 0), a * 0.78 + Vector3(0, o + 0.3, 0), a * 0.5 + Vector3(0, o + 0.5, 0)], [0.05, 0.045, 0.04], Color(0.16, 0.17, 0.24), 5)
				Form.block(b, t, a * 0.86 + Vector3(0, o + 0.05, 0), Vector3(0.18, 0.12, 0.18), KUPFER(), Form.ry(-w), 0.2, 0.7)
				Form.kasten(b, t, a * 0.505 + Vector3(0, o + 0.3, 0), Vector3(0.03, 0.12, 0.05), f, Form.ry(-w), 3.0)
			var spitze := o + 0.5 + hs
			if stufe >= 3:
				for i in 3:
					var w := TAU * i / 3.0
					var a := Vector3(cos(w), 0, sin(w))
					Form.rohr(b, t, [Vector3(0, spitze - 0.3, 0), a * 0.45 + Vector3(0, spitze - 0.12, 0), a * 0.68 + Vector3(0, spitze + 0.25, 0), a * 0.58 + Vector3(0, spitze + 0.62, 0)], [0.07, 0.07, 0.055, 0.04], KUPFER(), 5, 0.0, false, null, 0.7)
					b.kristall(Form.lage(t, a * 0.58 + Vector3(0, spitze + 0.6, 0), Basis.from_scale(Vector3.ONE * 0.7)), 0.12, 0.15, 0.22, 5, f, 3.0)
				b.kugel(Form.lage(t, Vector3(0, spitze + 1.1, 0), Basis.from_scale(Vector3.ONE * 0.32)), hell, 4, 8, 5.0)
				_ring(b, t, Vector3(0, spitze + 1.1, 0), Form.rx(0.4), 0.46, 0.03, 12, KUPFER())
			else:
				b.zyl(Form.lage(t, Vector3(0, spitze - 0.04, 0)), 0.16, 0.24, 0.08, 6, KUPFER(), 0.0, 0.8)
				b.kristall(Form.lage(t, Vector3(0, spitze, 0)), 0.2 + 0.05 * stufe, 0.3, 0.4, 6, f, 3.0)
				for i in 2 + stufe:
					var w := TAU * i / float(2 + stufe)
					Form.dorn(b, t, Vector3(cos(w) * 0.2, spitze, sin(w) * 0.2), Vector3(cos(w) * 0.12, 0.3, sin(w) * 0.12), 0.04, KUPFER(), 4)
		"gift":
			# Giftkelch: Steinschale mit Rippen und Wurzeln, Blasen, Stufe III offene Kristallbluete
			var sr := 0.6 + 0.12 * stufe
			var erde := Color(0.36, 0.32, 0.26)
			Form.dreh(b, Form.lage(t, Vector3(0, o, 0)), [Vector2(0.5, 0), Vector2(0.46, 0.1), Vector2(0.28, 0.24), Vector2(0.26, 0.45), Vector2(0.4, 0.62), Vector2(sr * 0.92, 0.85), Vector2(sr, 1.0), Vector2(sr, 1.07), Vector2(sr * 0.86, 1.07), Vector2(sr * 0.84, 0.98)], 9, erde, [STEIN, STEIN, STEIN, erde, erde, erde.lightened(0.08), STEIN_HELL, STEIN_HELL, erde.darkened(0.3)])
			b.zyl(Form.lage(t, Vector3(0, o + 0.98, 0)), sr * 0.86, sr * 0.86, 0.03, 9, f, 2.0)
			for i in 5:
				var w := TAU * i / 5.0 + 0.2
				var a := Vector3(cos(w), 0, sin(w))
				# Wurzelranken klettern am Kelch hoch, Gift laeuft ueber den Rand
				Form.rohr(b, t, [a * 0.85 + Vector3(0, o, 0), a * 0.5 + Vector3(0, o + 0.18, 0), a * 0.36 + Vector3(0, o + 0.5, 0), a * (sr * 0.98) + Vector3(0, o + 0.86, 0)], [0.07, 0.06, 0.05, 0.02], Color(0.24, 0.32, 0.16), 4)
				if i < 2 + stufe:
					var wt := w + 0.6
					var g := Vector3(cos(wt), 0, sin(wt))
					Form.rohr(b, t, [g * (sr * 0.9) + Vector3(0, o + 1.075, 0), g * (sr + 0.02) + Vector3(0, o + 1.03, 0), g * (sr * 0.95) + Vector3(0, o + 0.8 - 0.06 * (i % 3), 0)], [0.06, 0.055, 0.0], f, 4, 1.8)
			if stufe == 1:
				b.kristall(Form.lage(t, Vector3(0, o + 1.0, 0)), 0.15, 0.3, 0.3, 6, f, 2.0)
				_splitter(b, t, 0.18, o + 1.0, 3, f, 0.3, 0.5)
			if stufe >= 2:
				for i in 7:
					var w := TAU * i / 7.0
					Form.kugel(b, t, Vector3(cos(w) * (0.3 + 0.12 * (i % 2)), o + 1.06 + 0.07 * (i % 3), sin(w) * (0.3 + 0.12 * (i % 2))), Vector3.ONE * (0.07 + 0.02 * (i % 3)), hell, Basis.IDENTITY, 3, 6, 3.0)
			if stufe >= 3:
				for i in 6:
					var w := TAU * i / 6.0
					b.kristall(Form.lage(t, Vector3(cos(w) * 0.4, o + 1.05, sin(w) * 0.4), Basis(Vector3(sin(w), 0, -cos(w)), 0.8)), 0.13, 0.6, 0.35, 5, f.lerp(hell, 0.3), 1.8)
					var w2 := w + PI / 6
					b.kristall(Form.lage(t, Vector3(cos(w2) * 0.25, o + 1.05, sin(w2) * 0.25), Basis(Vector3(sin(w2), 0, -cos(w2)), 0.4)), 0.09, 0.4, 0.28, 4, f, 1.8)
				Form.kugel(b, t, Vector3(0, o + 2.0, 0), Vector3.ONE * 0.3, f, Basis.IDENTITY, 4, 8, 3.0)
		"eis":
			# Eisturm: Splitterbuendel aus dem gefrorenen Sockel, Schneestern, Eiszapfen, Stufe III schwebender Ring
			var schnee := Color(0.9, 0.96, 1.0)
			for i in 6:
				var w := TAU * i / 6.0 + 0.3
				Form.kugel(b, t, Vector3(cos(w) * 0.72, o + 0.02, sin(w) * 0.72), Vector3(0.26, 0.1, 0.2), schnee, Form.ry(-w), 3, 6, 0.0, 0.3)
			var n := 5 + 2 * stufe
			for i in n:
				var w := TAU * i / n
				var neig := 0.25 + 0.1 * (i % 3)
				b.kristall(Form.lage(t, Vector3(cos(w) * 0.3, o, sin(w) * 0.3), Basis(Vector3(sin(w), 0, -cos(w)), neig)), 0.13, 0.5 + 0.25 * stufe * float(i % 2 + 1) * 0.5, 0.3, 5, f.lerp(hell, float(i % 2) * 0.5), 1.0)
			_splitter(b, t, 0.62, o, 4 + stufe, hell, 0.42, 0.75)
			if stufe >= 2:
				b.kristall(Form.lage(t, Vector3(0, o, 0)), 0.27, 1.0 + 0.6 * stufe, 0.6, 6, hell, 1.4)
				var sh := o + 1.6 + 0.6 * stufe
				for i in 6:
					var w := TAU * i / 6.0
					var l := Form.lage(t, Vector3(0, sh, 0), Form.ry(-w))
					Form.platte(b, Transform3D(l.basis * Form.rx(PI / 2), l.origin), [Vector2(0.1, -0.04), Vector2(0.38, -0.045), Vector2(0.5, -0.15), Vector2(0.52, -0.05), Vector2(0.72, 0.0), Vector2(0.52, 0.05), Vector2(0.5, 0.15), Vector2(0.38, 0.045), Vector2(0.1, 0.04)], 0.06, hell, null, 1.8, 1.0)
					# Eiszapfen am Stern
					Form.dorn(b, t, Vector3(cos(w) * 0.42, sh - 0.03, sin(w) * 0.42), Vector3(0, -0.24 - 0.06 * (i % 2), 0), 0.045, hell, 4, 0.8)
			if stufe >= 3:
				for i in 12:
					var w := TAU * i / 12.0
					b.kristall(Form.lage(t, Vector3(cos(w) * 0.95, o + 2.6, sin(w) * 0.95), Basis(Vector3(cos(w), 0, sin(w)), PI / 2) * Basis.from_scale(Vector3.ONE * 0.5)), 0.13, 0.22, 0.27, 4, f, 2.5)
		"feuer":
			# Glutturm: Ruestung aus dunklem Stein, Kohlenbecken mit Rand, Flammen, Ketten; Stufe III kleiner Vulkan
			var russ := Color(0.24, 0.19, 0.18)
			if stufe < 3:
				var hsaeule := 0.3 + 0.9 * (stufe - 1)
				var top := o + hsaeule + 0.3
				Form.dreh(b, Form.lage(t, Vector3(0, o, 0)), [Vector2(0.6, 0), Vector2(0.6, 0.1), Vector2(0.46, 0.16), Vector2(0.38, hsaeule * 0.6 + 0.15), Vector2(0.4, hsaeule + 0.22), Vector2(0.32, hsaeule + 0.3)], 8, russ, [EISEN, EISEN, russ, russ, EISEN])
				Form.dreh(b, Form.lage(t, Vector3(0, top, 0)), [Vector2(0.3, 0), Vector2(0.6, 0.12), Vector2(0.78, 0.36), Vector2(0.82, 0.38), Vector2(0.82, 0.48), Vector2(0.7, 0.48), Vector2(0.66, 0.4)], 10, EISEN, [EISEN, EISEN.lightened(0.05), EISEN, EISEN.lightened(0.2), EISEN.lightened(0.2), russ], 0.0, 0.5)
				b.zyl(Form.lage(t, Vector3(0, top + 0.38, 0)), 0.68, 0.68, 0.03, 10, Color(1.0, 0.42, 0.08), 3.5)
				for i in 4:
					var w := TAU * i / 4.0 + PI / 4
					var a := Vector3(cos(w), 0, sin(w))
					# Glutfugen im Schaft, Fuesse des Beckens
					Form.zeichen(b, Form.lage(t, a * 0.455 + Vector3(0, o + 0.16 + hsaeule * 0.4, 0), Form.ry(-w + PI / 2)), [[Vector2(-0.05, -0.1 - hsaeule * 0.2), Vector2(0.03, 0), Vector2(-0.03, 0.08), Vector2(0.04, 0.12 + hsaeule * 0.2)]], 0.03, Color(1.0, 0.45, 0.08), 3.5)
					Form.rohr(b, t, [a * 0.4 + Vector3(0, top - 0.18, 0), a * 0.72 + Vector3(0, top + 0.12, 0), a * 0.86 + Vector3(0, top + 0.44, 0), a * 0.8 + Vector3(0, top + 0.72, 0)], [0.05, 0.06, 0.055, 0.0], russ.lightened(0.08), 4)
				# Kohlen und Flammenzungen
				for i in 6:
					var w := TAU * i / 6.0
					Form.kugel(b, t, Vector3(cos(w) * 0.44, top + 0.43, sin(w) * 0.44), Vector3(0.13, 0.09, 0.12), russ.darkened(0.3) if i % 2 else Color(1.0, 0.5, 0.1), Form.ry(i), 2, 5, 0.0 if i % 2 else 3.0)
				for i in 5:
					var w := TAU * i / 5.0 + 0.4
					var r := 0.0 if i == 0 else 0.3
					var g := 0.8 if i == 0 else 0.5
					var a := Vector3(cos(w) * r, top + 0.42, sin(w) * r)
					Form.rohr(b, t, [a, a + Vector3(cos(w) * 0.06, g * 0.35, sin(w) * 0.06), a + Vector3(0, g * 0.65, 0), a + Vector3(-sin(w) * 0.07, g, cos(w) * 0.07)], [0.1, 0.15, 0.09, 0.0], hell if i == 0 else f, 5, 3.5)
				if stufe == 2:
					for s: float in [-1.0, 1.0]:
						Form.rohr(b, t, [Vector3(0.72 * s, top + 0.25, 0), Vector3(1.02 * s, top + 0.5, 0.05), Vector3(1.12 * s, top + 0.9, 0.15), Vector3(0.98 * s, top + 1.25, 0.2)], [0.13, 0.11, 0.07, 0.0], Color(0.3, 0.22, 0.2), 6)
						for k in 2:
							Form.rohr(b, t, [Vector3((0.84 + 0.2 * k) * s, top + 0.34 + 0.28 * k, 0.02 + 0.05 * k), Vector3((0.89 + 0.19 * k) * s, top + 0.4 + 0.29 * k, 0.03 + 0.05 * k)], [0.135 - 0.02 * k, 0.128 - 0.02 * k], GOLD, 6, 0.0, false, null, 0.7)
			else:
				var fels := Color(0.23, 0.17, 0.16)
				# Vulkan aus unregelmaessigen Felsrippen, Lavastroeme dazwischen
				Form.dreh(b, Form.lage(t, Vector3(0, o, 0)), [Vector2(0.98, 0), Vector2(0.84, 0.45), Vector2(0.62, 1.1), Vector2(0.47, 1.75), Vector2(0.5, 2.0), Vector2(0.38, 2.02), Vector2(0.34, 1.86)], 9, fels, [fels.darkened(0.1), fels, fels.lightened(0.05), fels.lightened(0.1), fels.lightened(0.15), Color(0.5, 0.2, 0.1)])
				b.zyl(Form.lage(t, Vector3(0, o + 1.88, 0)), 0.37, 0.37, 0.04, 9, Color(1.0, 0.45, 0.08), 5.0)
				for i in 5:
					var w := TAU * i / 5.0
					var a := Vector3(cos(w), 0, sin(w))
					var q := Vector3(-sin(w), 0, cos(w))
					Form.rohr(b, t, [a * 0.44 + Vector3(0, o + 2.0, 0), a * 0.52 + Vector3(0, o + 1.7, 0) + q * 0.05, a * 0.66 + Vector3(0, o + 1.0, 0) - q * 0.07, a * 0.82 + Vector3(0, o + 0.5, 0) + q * 0.05, a * 0.98 + Vector3(0, o + 0.03, 0)], [0.06, 0.07, 0.075, 0.09, 0.12], Color(1.0, 0.42, 0.07), 4, 3.0)
					var wr := w + TAU / 10.0
					var ar := Vector3(cos(wr), 0, sin(wr))
					Form.rohr(b, t, [ar * 0.98 + Vector3(0, o, 0), ar * 0.86 + Vector3(0, o + 0.5, 0), ar * 0.62 + Vector3(0, o + 1.25, 0), ar * 0.56 + Vector3(0, o + 1.6, 0)], [0.2, 0.17, 0.12, 0.0], fels.lightened(0.06 * (i % 3)), 5)
				b.kugel(Form.lage(t, Vector3(0, o + 2.6, 0), Basis.from_scale(Vector3.ONE * 0.3)), hell, 4, 8, 5.0)
				for i in 5:
					var w := TAU * i / 5.0 + 0.3
					Form.rohr(b, t, [Vector3(cos(w) * 0.2, o + 1.9, sin(w) * 0.2), Vector3(cos(w) * 0.36, o + 2.25, sin(w) * 0.36), Vector3(cos(w + 0.5) * 0.26, o + 2.7, sin(w + 0.5) * 0.26)], [0.09, 0.1, 0.0], f, 5, 3.5)
		"minen":
			_minen(b, t, stufe, o, hell)
	_fein(b, false)

static func KUPFER() -> Color:
	return Color(0.8, 0.49, 0.26)

# Splitterwerfer: Bernstein-Druse in einer gefassten Steinschale, Greifkrallen, Goldring, kreisende Splitter-Minen
static func _minen(b: Bau, t: Transform3D, stufe: int, o: float, hell: Color) -> void:
	var f := Color(0.95, 0.48, 0.08)
	var bh := o + (0.0 if stufe == 1 else 0.55 * (stufe - 1))
	if stufe >= 2:
		var hs := bh - o
		Form.dreh(b, Form.lage(t, Vector3(0, o, 0)), [Vector2(0.64, 0), Vector2(0.64, 0.1), Vector2(0.52, 0.16), Vector2(0.4, hs * 0.6), Vector2(0.48, hs - 0.1), Vector2(0.48, hs)], 8, STEIN_HELL, [STEIN, STEIN, STEIN_HELL, STEIN_HELL, GOLD])
		for i in 4:
			var w := TAU * i / 4.0
			Form.kasten(b, t, Vector3(cos(w) * 0.47, o + hs * 0.42, sin(w) * 0.47), Vector3(0.04, 0.18, 0.12), f, Form.ry(-w) * Form.rz(0.12), 2.0)
	Form.dreh(b, Form.lage(t, Vector3(0, bh, 0)), [Vector2(0.45, 0), Vector2(0.78, 0.2), Vector2(0.88, 0.3), Vector2(0.88, 0.4), Vector2(0.74, 0.4), Vector2(0.62, 0.3), Vector2(0.0, 0.26)], 9, STEIN, [STEIN.darkened(0.08), STEIN, GOLD, STEIN_HELL, STEIN.darkened(0.2), STEIN.darkened(0.3)])
	for i in 6 + 2 * stufe:
		var w := TAU * i / float(6 + 2 * stufe)
		Form.dorn(b, t, Vector3(cos(w) * 0.82, bh + 0.38, sin(w) * 0.82), Vector3(cos(w) * 0.08, 0.16, sin(w) * 0.08), 0.06, STEIN_HELL, 4)
	var dm := Vector3(0, bh + 0.3 + (0.9 if stufe >= 3 else 0.0), 0)
	var n := 3 + 2 * stufe
	b.kristall(Form.lage(t, dm), 0.26 + 0.04 * stufe, 0.4 + 0.15 * stufe, 0.4, 6, f, 0.6, 1.0, 0.3)
	for i in n:
		var w := TAU * i / n + 0.4
		var neig := Basis(Vector3(sin(w), 0, -cos(w)), 0.55 + 0.1 * (i % 2))
		var gr := 0.55 + 0.25 * float((i * 7) % 3) / 2.0
		b.kristall(Form.lage(t, dm + Vector3(cos(w) * 0.22, 0.0, sin(w) * 0.22), neig * Basis.from_scale(Vector3.ONE * gr)), 0.13, 0.35 + 0.1 * stufe, 0.3, 5, f.lerp(Color(0.85, 0.35, 0.08), 0.35 * float(i % 2)), 0.7, 1.0, 0.15)
	_splitter(b, t, 0.5, bh + 0.3, 4 + stufe, f, 0.26, 0.7)
	if stufe == 2:
		for s: float in [-1.0, 1.0]:
			Form.rohr(b, t, [Vector3(0.7 * s, bh + 0.15, 0), Vector3(1.02 * s, bh + 0.6, 0.06), Vector3(0.98 * s, bh + 1.15, 0.1), Vector3(0.55 * s, bh + 1.65, 0.0)], [0.17, 0.15, 0.11, 0.0], STEIN_HELL, 6)
			_ring(b, t, Vector3(1.03 * s, bh + 0.72, 0.07), Basis.IDENTITY, 0.14, 0.04, 6, GOLD)
	if stufe >= 3:
		var rb := Form.rx(0.35)
		var rm := dm + Vector3(0, 0.45, 0)
		_ring(b, t, rm, rb, 1.05, 0.06, 16, GOLD)
		for i in 8:
			var w := TAU * i / 8.0
			Form.kasten(b, t, rm + rb * Vector3(cos(w) * 1.05, 0, sin(w) * 1.05), Vector3(0.16, 0.15, 0.1), GOLD.darkened(0.15), rb * Form.ry(-w), 0.0, 0.8)
		for i in 6:
			var w := TAU * i / 6.0
			var aus := Vector3(cos(w), 0.15, sin(w)).normalized()
			b.kristall(Form.lage(t, rm + aus * 0.55, Basis(Quaternion(Vector3.UP, aus))), 0.08, 0.25, 0.45, 4, f, 1.2, 1.0, 0.05)
		for i in 3:
			var w := TAU * i / 3.0 + 0.5
			var ziel := rm + rb * Vector3(cos(w) * 1.0, 0, sin(w) * 1.0)
			var fuss := Vector3(cos(w) * 0.7, bh + 0.3, sin(w) * 0.7)
			Form.rohr(b, t, [fuss, fuss.lerp(ziel, 0.5) + Vector3(cos(w), 0, sin(w)) * 0.15, ziel], [0.07, 0.055, 0.045], GOLD, 5, 0.0, false, null, 0.8)
	var minen: int = [2, 4, 6][stufe - 1]
	var mr: float = [0.85, 1.15, 1.5][stufe - 1]
	var mh: float = [1.1, 1.5, 1.9][stufe - 1]
	for i in minen:
		var w := TAU * i / minen + 0.3
		var mp := Vector3(cos(w) * mr, bh + mh + 0.2 * sin(w * 2.0), sin(w) * mr)
		b.kristall(Form.lage(t, mp, Basis(Vector3(1, 0, 1).normalized(), w)), 0.16, 0.06, 0.26, 5, Color(0.95, 0.45, 0.1), 1.0, 1.0, 0.26)
		_ring(b, t, mp + Vector3(0, 0.03, 0), Basis(Vector3(1, 0, 1).normalized(), w), 0.17, 0.02, 6, GOLD)
		Form.kugel(b, t, mp + Vector3(0, 0.03, 0), Vector3.ONE * 0.07, hell, Basis.IDENTITY, 2, 5, 4.0)
