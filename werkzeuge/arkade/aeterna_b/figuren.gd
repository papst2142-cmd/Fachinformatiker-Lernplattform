# Selbst gebaute Figuren der Ansichtsprobe: Echsen, Drachen, Tuerme, Sockel,
# Obelisk, Schattenriss, Menschen, Ruinen. Alles aus einfachen Grundformen.
class_name Figuren
extends RefCounted

const STEIN := Color(0.46, 0.44, 0.42)
const STEIN_HELL := Color(0.62, 0.6, 0.56)
const MOOS := Color(0.28, 0.42, 0.16)

const ART := {
	"kristall": [Color(0.72, 0.45, 1.0), Color(0.95, 0.85, 1.0)],
	"gift": [Color(0.35, 0.95, 0.25), Color(0.75, 1.0, 0.4)],
	"blitz": [Color(0.35, 0.55, 1.0), Color(0.75, 0.85, 1.0)],
	"feuer": [Color(1.0, 0.38, 0.08), Color(1.0, 0.8, 0.3)],
	"eis": [Color(0.55, 0.9, 1.0), Color(0.92, 0.98, 1.0)],
	"tech": [Color(0.95, 0.72, 0.25), Color(0.4, 0.95, 1.0)],
}

static func tf(t: Transform3D, lokal: Vector3, form: Vector3, dreh := Basis.IDENTITY) -> Transform3D:
	return Transform3D(t.basis * dreh * Basis.from_scale(form), t * lokal)

# ---------------- Echsen (Schatten-Echsen) ----------------
# Blickrichtung lokal -Z. art: "schatten", "laeufer", "panzer", "schwinge", "schleicher", "glut"
static func echse(b: Bau, t: Transform3D, art := "schatten", schritt := 0.0) -> void:
	var haut := Color(0.16, 0.12, 0.24)
	var glut := Color(0.72, 0.3, 1.0)
	var bein_l := 0.42
	var schlank := 1.0
	match art:
		"laeufer":
			haut = Color(0.2, 0.15, 0.3); schlank = 0.75; bein_l = 0.55
		"schleicher":
			haut = Color(0.55, 1.0, 0.75); glut = Color(0.9, 1.0, 0.8)
	var y0 := bein_l * 0.9
	b.kugel(tf(t, Vector3(0, y0, 0.05), Vector3(0.36 * schlank, 0.27, 0.78)), haut, 4, 7)
	b.kugel(tf(t, Vector3(0, y0 + 0.1, -0.62), Vector3(0.25 * schlank, 0.22, 0.34)), haut, 3, 6)
	# Kopf mit Schnauze und Kiefer
	var kopf := tf(t, Vector3(0, y0 + 0.17, -0.98), Vector3(0.2, 0.13, 0.32), Basis(Vector3.RIGHT, 0.12))
	b.kugel(kopf, haut.lightened(0.05), 3, 6)
	b.kugel(tf(t, Vector3(0, y0 + 0.05, -1.02), Vector3(0.15, 0.06, 0.26), Basis(Vector3.RIGHT, -0.25)), haut.darkened(0.2), 2, 5)
	for s in [-1.0, 1.0]:
		b.kugel(tf(t, Vector3(0.12 * s, y0 + 0.25, -1.06), Vector3(0.05, 0.04, 0.05)), glut, 2, 5, 6.0)
		# Beine mit Laufbewegung
		for vorn in [true, false]:
			var z := -0.42 if vorn else 0.42
			var ph := schritt + (0.0 if (vorn == (s > 0)) else PI)
			var schulter := t * Vector3(0.26 * s * schlank, y0, z)
			var knie := t * Vector3(0.5 * s, y0 * 0.75 + 0.08 * sin(ph), z - 0.18 * cos(ph))
			var fuss := t * Vector3(0.52 * s, 0.03, z + 0.05 - 0.28 * cos(ph))
			b.glied(schulter, knie, 0.09, 0.07, haut, 5)
			b.glied(knie, fuss, 0.07, 0.05, haut, 5)
			b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3(0.09, 0.03, 0.13)), fuss), haut.darkened(0.2), 2, 5)
	# Schwanz in drei Gliedern, leicht geschwungen
	var p := t * Vector3(0, y0, 0.7)
	var r := 0.2
	for i in 3:
		var q := t * Vector3(0.18 * sin(schritt + i * 1.3), y0 - 0.1 * (i + 1), 0.7 + 0.5 * (i + 1))
		b.glied(p, q, r, r * 0.6, haut, 5)
		p = q; r *= 0.6
	# Rueckenstacheln, leuchtend
	for i in 6:
		var z2 := -0.75 + i * 0.28
		var hh := y0 + 0.24 - absf(z2 + 0.1) * 0.12
		b.zyl(tf(t, Vector3(0, hh, z2), Vector3.ONE, Basis(Vector3.RIGHT, 0.5)), 0.07, 0.0, 0.26 - i * 0.02, 4, glut, 2.2)
	if art == "schwinge":
		for s2 in [-1.0, 1.0]:
			var sh := t * Vector3(0.2 * s2, y0 + 0.15, -0.35)
			b.faecher([sh, t * Vector3(1.6 * s2, y0 + 0.55, -0.2), t * Vector3(1.9 * s2, y0 + 0.25, 0.35), t * Vector3(1.2 * s2, y0 + 0.05, 0.6), t * Vector3(0.25 * s2, y0, 0.45)], Color(0.32, 0.18, 0.45), 0.4)
			b.glied(sh, t * Vector3(1.6 * s2, y0 + 0.55, -0.2), 0.05, 0.03, haut)

# ---------------- Drachen ----------------
# Blickrichtung -Z. haltung: "sitzt" oder "fliegt". Echsenkopf mit Maul und Hoernern,
# kraeftiger Koerper, langer Schwanz, Fluegel mit Fingerknochen und Haut dazwischen.
# AE-53 (Flughaut-Probe): Teile des zuletzt gebauten Drachen als [Name, erstes Dreieck, Ende] in b.
static var drache_teile := []
static var schwanz_alt := false   # Gegenprobe AE-54: Schwanz wie bis AEB-18 (Spitze unter dem Bauch durch das Hinterbein)
# Schwanz sitzend (lokal x, z): Bogen nach rechts hinten um den Koerper, Spitze aussen neben dem rechten Hinterbein
const _SCHWANZ_STUETZ := [Vector2(0.0, 1.15), Vector2(0.0, 1.7), Vector2(0.12, 2.25), Vector2(0.45, 2.72), Vector2(0.92, 2.95), Vector2(1.38, 2.8),
	Vector2(1.66, 2.38), Vector2(1.76, 1.86), Vector2(1.7, 1.34), Vector2(1.55, 0.86), Vector2(1.45, 0.6)]
static var SCHWANZ_BOGEN: Array = _schwanz_bogen()
static func _schwanz_bogen() -> Array:
	var aus := []
	var n := _SCHWANZ_STUETZ.size()
	for k in range(1, n - 1):
		for u in [0.5, 1.0]:
			var p0: Vector2 = _SCHWANZ_STUETZ[maxi(k - 1, 0)]
			var p1: Vector2 = _SCHWANZ_STUETZ[k]
			var p2: Vector2 = _SCHWANZ_STUETZ[mini(k + 1, n - 1)]
			var p3: Vector2 = _SCHWANZ_STUETZ[mini(k + 2, n - 1)]
			# Catmull-Rom zwischen p1 und p2
			var tt: float = u
			aus.append(0.5 * ((2.0 * p1) + (-p0 + p2) * tt + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * tt * tt + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * tt * tt * tt))
	return aus
static func _teil(b: Bau, name: String) -> void:
	if not drache_teile.is_empty():
		drache_teile[drache_teile.size() - 1][2] = b.anzahl()
	if name != "":
		drache_teile.append([name, b.anzahl(), b.anzahl()])

# boden (AE-53): Hoehe des Gelaendes an (x, z) in Weltlage. Gesetzt im Feld: Fuesse und Schwanz liegen dann auf dem
# Gelaende statt auf einer flachen Ebene durch die Drachenmitte (am Hang steckten die Fuesse sonst bis 6 cm im Boden).
# hoechster Gelaendepunkt unter einem Kreis (Fuss mit Krallen bzw. Schwanzglied): am Hang liegt die Unterseite sonst im Boden
static func _boden_max(boden: Callable, p: Vector3, rad: float) -> float:
	var h: float = boden.call(p.x, p.z)
	for i in 8:
		var w := TAU * i / 8.0
		h = maxf(h, boden.call(p.x + cos(w) * rad, p.z + sin(w) * rad))
	return h
static func drache(b: Bau, t: Transform3D, haupt: Color, akzent: Color, haltung := "sitzt", boden := Callable()) -> void:
	drache_teile = []
	var sk := t.basis.get_scale().y
	var fl := haltung == "fliegt"
	var bauch := haupt.lightened(0.3)
	var dunkel := haupt.darkened(0.3)
	var y0 := 0.0 if fl else 0.3
	# Rumpf: kraeftig, Brust vorn hoeher
	_teil(b, "rumpf")
	b.kugel(tf(t, Vector3(0, y0 + 0.75, 0.1), Vector3(0.72, 0.62, 1.2)), haupt, 4, 8)
	_teil(b, "bauch")
	b.kugel(tf(t, Vector3(0, y0 + 0.6, 0.0), Vector3(0.55, 0.45, 1.0)), bauch, 3, 7)
	_teil(b, "brust")
	b.kugel(tf(t, Vector3(0, y0 + 0.95 - (0.1 if fl else 0.0), -0.85), Vector3(0.6, 0.6, 0.65)), haupt, 4, 8)
	# Hals als S-Bogen
	_teil(b, "hals")
	var hals: Array
	if fl:
		hals = [t * Vector3(0, y0 + 0.95, -1.2), t * Vector3(0, y0 + 1.15, -1.8), t * Vector3(0, y0 + 1.2, -2.4), t * Vector3(0, y0 + 1.15, -2.9)]
	else:
		hals = [t * Vector3(0, y0 + 1.15, -1.15), t * Vector3(0, y0 + 1.75, -1.45), t * Vector3(0, y0 + 2.25, -1.5), t * Vector3(0, y0 + 2.55, -1.75)]
	var r := 0.42
	for i in hals.size() - 1:
		b.glied(hals[i], hals[i + 1], r, r * 0.82, haupt, 6)
		b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3.ONE * r * 0.95), hals[i + 1]), haupt, 3, 6)
		r *= 0.82
	_teil(b, "kopf")
	# Kopf: Schaedel, lange Schnauze, offener Unterkiefer, Augen, Hoerner
	var kp: Vector3 = hals[hals.size() - 1]
	var kb := t.basis * Basis(Vector3.RIGHT, 0.0 if fl else 0.25)
	var vor := kb * Vector3(0, 0, -1)
	b.kugel(Transform3D(kb * Basis.from_scale(Vector3(0.34, 0.28, 0.4)), kp + kb * Vector3(0, 0.05, -0.15)), haupt, 4, 8)
	var sn_a := kp + kb * Vector3(0, 0.05, -0.35)
	var sn_b := kp + kb * Vector3(0, -0.02, -1.05)
	b.glied(sn_a, sn_b, 0.24, 0.13, haupt, 6)
	b.kugel(Transform3D(kb * Basis.from_scale(Vector3(0.14, 0.1, 0.14)), sn_b), haupt, 3, 6)
	var kiefer := kb * Basis(Vector3.RIGHT, -0.35)
	b.glied(kp + kb * Vector3(0, -0.12, -0.3), kp + kb * Vector3(0, -0.12, -0.3) + kiefer * Vector3(0, 0, -0.65), 0.17, 0.09, bauch.darkened(0.1), 6)
	# Zaehne (kleine helle Spitzen) und Maulglut
	for zi in 4:
		var zp := kp + kb * Vector3(0.1 * (1 if zi % 2 else -1), -0.08, -0.55 - 0.12 * (zi / 2))
		b.zyl(Transform3D(kb * Basis(Vector3.RIGHT, PI), zp), 0.03, 0.0, 0.1, 3, Color(0.95, 0.93, 0.85))
	b.kugel(Transform3D(kb * Basis.from_scale(Vector3(0.1, 0.06, 0.2)), kp + kb * Vector3(0, -0.07, -0.6)), akzent, 2, 5, 3.0)
	for s: float in [-1.0, 1.0]:
		b.kugel(Transform3D(kb * Basis.from_scale(Vector3(0.07, 0.05, 0.08)), kp + kb * Vector3(0.22 * s, 0.17, -0.38)), akzent, 2, 5, 6.0)
		# zwei Hoerner je Seite, nach hinten gebogen
		var h0 := kp + kb * Vector3(0.18 * s, 0.25, -0.05)
		var h1 := kp + kb * Vector3(0.28 * s, 0.5, 0.35)
		var h2 := kp + kb * Vector3(0.32 * s, 0.55, 0.8)
		b.glied(h0, h1, 0.08, 0.05, dunkel.lerp(akzent, 0.2), 5)
		b.glied(h1, h2, 0.05, 0.0, dunkel.lerp(akzent, 0.2), 5)
		b.glied(kp + kb * Vector3(0.25 * s, 0.0, 0.1), kp + kb * Vector3(0.45 * s, 0.05, 0.4), 0.05, 0.0, dunkel, 4)
	# Rueckenkamm aus leuchtenden Kristallen, vom Kopf bis in den Schwanz
	_teil(b, "kamm")
	for i in 7:
		var z := -1.2 + i * 0.42
		var yy := y0 + 1.32 - absf(z + 0.2) * 0.22
		b.kristall(tf(t, Vector3(0, yy, z), Vector3.ONE, Basis(Vector3.RIGHT, 0.45)), 0.1, 0.18, 0.3 - i * 0.025, 4, akzent, 2.2, 1.0)
	_teil(b, "schwanz_wurzel")
	# langer kraeftiger Schwanz in Gliedern, am Boden geschwungen (sitzend)
	var p := t * Vector3(0, y0 + 0.65, 1.15)
	r = 0.45
	var glieder := 9 if (fl or schwanz_alt) else SCHWANZ_BOGEN.size()
	var abnahme := 0.83 if (fl or schwanz_alt) else pow(0.83, 9.0 / SCHWANZ_BOGEN.size())
	for i in glieder:
		if i == 2:
			_teil(b, "schwanz")
		var q: Vector3
		if not fl and not schwanz_alt:
			# AE-54 (Fund G1): Bogen seitlich um den Koerper, Spitze AUSSEN neben dem Hinterbein (vorher lief die Spitze
			# unter dem Bauch durch das rechte Hinterbein). Punkte aus SCHWANZ_BOGEN (Catmull-Rom, darum ohne Knicke).
			var xz: Vector2 = SCHWANZ_BOGEN[i]
			var hy := maxf(y0 + 0.55 - 0.35 * (i + 1) * 9.0 / glieder, 0.12 + r * 0.5)
			q = t * Vector3(xz.x, hy, xz.y)
			if boden.is_valid():
				q = t * Vector3(xz.x, y0 + 0.55 - 0.35 * (i + 1) * 9.0 / glieder, xz.y)
				# Abstand Mitte-Boden mindestens der Rohrradius: bei dicken Gliedern (r > 0,24) lag die Unterseite sonst im Boden
				var luft := maxf(0.12 + r * 0.5, r + 0.02) * sk
				q.y = maxf(q.y, _boden_max(boden, q, r * sk) + luft)
				# auch die Mitte des Glieds frei halten: das Rohr zwischen zwei Punkten lag sonst ueber einer Kuppe im Boden
				var mitte := (p + q) * 0.5
				q.y = maxf(q.y, 2.0 * (_boden_max(boden, mitte, r * sk) + luft) - p.y)
		elif fl:
			q = t * Vector3(0.25 * sin(i * 0.8), y0 + 0.55 - 0.05 * i, 1.15 + 0.6 * (i + 1))
		else:
			var w := i * 0.38
			if boden.is_valid():
				q = t * Vector3(1.4 * sin(w) * (i / 8.0) * 1.4, y0 + 0.55 - 0.35 * (i + 1), 1.15 + 0.55 * (i + 1) * cos(w * 0.6))
				q.y = maxf(q.y, _boden_max(boden, q, r * sk) + (0.12 + r * 0.5) * sk)
			else:
				q = t * Vector3(1.4 * sin(w) * (i / 8.0) * 1.4, maxf(y0 + 0.55 - 0.35 * (i + 1), 0.12 + r * 0.5), 1.15 + 0.55 * (i + 1) * cos(w * 0.6))
		if fl or schwanz_alt:
			b.glied(p, q, r, r * 0.83, haupt, 5)
			b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3.ONE * r * 0.83), q), haupt, 2, 5)
		else:
			b.glied(p, q, r, r * abnahme, haupt, 6)
			b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3.ONE * r * abnahme), q), haupt, 3, 6)
		p = q
		r *= abnahme
	b.kristall(Transform3D(t.basis * Basis(Vector3.RIGHT, PI * 0.5) * Basis.from_scale(Vector3(1.6, 1.0, 0.4)), p), 0.12, 0.05, 0.35, 4, akzent, 2.0, 1.0)
	_teil(b, "beine")
	# Beine: kraeftige Oberschenkel, Unterschenkel, Fuss mit drei Krallen
	if not fl:
		for s: float in [-1.0, 1.0]:
			for z: float in [-0.8, 0.55]:
				var vorn: bool = z < 0.0
				var bn := "bein_%s_%s" % ["rechts" if s > 0 else "links", "vorn" if vorn else "hinten"]
				_teil(b, bn + "_oben")
				var sch := t * Vector3(0.55 * s, y0 + 0.5, z)
				b.kugel(tf(t, Vector3(0.55 * s, y0 + 0.45, z + (0.0 if vorn else 0.05)), Vector3(0.32, 0.45, 0.5) * (0.8 if vorn else 1.0)), haupt, 3, 6)
				var kn := t * Vector3(0.75 * s, 0.32, z + (-0.25 if vorn else 0.3))
				var fu := t * Vector3(0.72 * s, 0.07, z - (0.3 if vorn else 0.0))
				if boden.is_valid():
					# Fuss steht auf dem Gelaende, das Knie geht die halbe Hoehe mit
					var dy: float = _boden_max(boden, fu, 0.3 * sk) + 0.07 * sk - fu.y
					if not schwanz_alt:
						# AE-54 (Fund beim vollen Lauf): Krallenwurzel hat 0,06 Radius, darum Fuss mindestens 0,09 ueber dem
						# Boden; jede Krallenspitze (0,05 tiefer als der Fuss) mindestens 0,02 ueber dem Boden an ihrer Stelle
						dy = maxf(dy, _boden_max(boden, fu, 0.3 * sk) + 0.09 * sk - fu.y)
						for k in 3:
							var kw := -0.35 + k * 0.35
							var spitze := fu + t.basis * Vector3(sin(kw) * 0.28, -0.05, -cos(kw) * 0.3)
							dy = maxf(dy, _boden_max(boden, spitze, 0.03 * sk) + 0.02 * sk - spitze.y)
					fu.y += dy
					kn.y += dy * 0.5
				b.glied(sch, kn, 0.24, 0.17, haupt, 6)
				_teil(b, bn + "_unten")
				b.glied(kn, fu, 0.17, 0.13, haupt, 6)
				for k in 3:
					var kw := -0.35 + k * 0.35
					b.glied(fu, fu + t.basis * Vector3(sin(kw) * 0.28, -0.05, -cos(kw) * 0.3), 0.06, 0.0, dunkel, 4)
	else:
		for s: float in [-1.0, 1.0]:
			_teil(b, "bein_%s_hinten_oben" % ("rechts" if s > 0 else "links"))
			b.glied(t * Vector3(0.45 * s, y0 + 0.4, 0.6), t * Vector3(0.5 * s, y0 + 0.1, 1.4), 0.2, 0.1, haupt, 5)
			_teil(b, "bein_%s_vorn_oben" % ("rechts" if s > 0 else "links"))
			b.glied(t * Vector3(0.45 * s, y0 + 0.45, -0.7), t * Vector3(0.45 * s, y0 + 0.1, -0.9), 0.15, 0.08, haupt, 5)
	# Fluegel: Oberarm, Unterarm, vier Fingerknochen, Haut zwischen den Fingern
	for s: float in [-1.0, 1.0]:
		var sh := t * Vector3(0.45 * s, y0 + 1.25, -0.7)
		var el: Vector3
		var hg: Vector3
		var finger: Array
		if fl:
			el = t * Vector3(1.6 * s, y0 + 1.8, -0.6)
			hg = t * Vector3(2.9 * s, y0 + 2.0, -0.4)
			finger = [t * Vector3(4.4 * s, y0 + 1.5, -0.1), t * Vector3(4.2 * s, y0 + 1.0, 0.9), t * Vector3(3.3 * s, y0 + 0.75, 1.6), t * Vector3(2.1 * s, y0 + 0.7, 1.9)]
		else:
			el = t * Vector3(0.95 * s, y0 + 2.15, -0.2)
			hg = t * Vector3(1.05 * s, y0 + 2.85, 0.5)
			finger = [t * Vector3(1.25 * s, y0 + 2.3, 1.6), t * Vector3(1.15 * s, y0 + 1.6, 1.9), t * Vector3(0.95 * s, y0 + 1.0, 1.75), t * Vector3(0.75 * s, y0 + 0.7, 1.2)]
		var knochen := dunkel
		_teil(b, "arm_%d" % int(s))
		b.glied(sh, el, 0.13, 0.1, knochen, 6)
		_teil(b, "knochen_%d" % int(s))
		b.glied(el, hg, 0.1, 0.07, knochen, 6)
		b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3.ONE * 0.1), hg), knochen, 2, 5)
		b.glied(hg, hg + t.basis * Vector3(0.05 * s, 0.25, -0.15), 0.06, 0.0, akzent.darkened(0.2), 4)
		for fz: Vector3 in finger:
			b.glied(hg, fz, 0.05, 0.02, knochen, 4)
		var haut := haupt.darkened(0.5).lerp(akzent.darkened(0.3), 0.25)
		var rand_k := t * Vector3(0.4 * s, y0 + 1.0, 0.7)
		var kette: Array = [el] + finger + [rand_k]
		_teil(b, "haut_%d" % int(s))
		for i in range(1, kette.size() - 1):
			b.dreieck(hg, kette[i], kette[i + 1], haut, 0.3)
		b.dreieck(sh, el, hg, haut, 0.3)
		b.dreieck(sh, hg, rand_k, haut.darkened(0.1), 0.3)
	_teil(b, "")

# ---------------- Tuerme ----------------
static func sockel(b: Bau, t: Transform3D, rune := Color(0.4, 0.9, 1.0), leucht := 1.4) -> void:
	Tuerme._fein(b)
	Tuerme.sockel(b, t, rune, leucht)
	Tuerme._fein(b, false)

static func turm(b: Bau, t: Transform3D, art: String, stufe := 1) -> void:
	var f: Color = ART[art][0]
	var hell: Color = ART[art][1]
	sockel(b, t, f, 2.0)
	var h0 := 0.4
	# Steinfuss wird mit der Stufe hoeher
	var fh := 0.5 + 0.35 * stufe
	b.zyl(tf(t, Vector3(0, h0, 0), Vector3.ONE), 0.72, 0.55, fh, 6, STEIN, 0.0, 0.0, true, STEIN_HELL)
	for i in 6:
		var w := TAU * i / 6.0
		b.quader(tf(t, Vector3(cos(w) * 0.66, h0 + fh * 0.5, sin(w) * 0.66), Vector3.ONE, Basis(Vector3.UP, -w)), Vector3(0.12, fh * 0.9, 0.16), STEIN_HELL.darkened(0.1))
	var top := h0 + fh
	match art:
		"tech":
			b.zyl(tf(t, Vector3(0, top, 0), Vector3.ONE), 0.55, 0.5, 0.35, 8, Color(0.55, 0.5, 0.45), 0.0, 0.6)
			for i in 8:
				var w2 := TAU * i / 8.0
				b.quader(tf(t, Vector3(cos(w2) * 0.55, top + 0.17, sin(w2) * 0.55), Vector3.ONE, Basis(Vector3.UP, -w2)), Vector3(0.1, 0.25, 0.14), Color(0.7, 0.6, 0.4), 0.0, 0.7)
			b.kristall(tf(t, Vector3(0, top + 0.6, 0), Vector3.ONE), 0.32, 0.5 + 0.3 * stufe, 0.5, 6, hell, 2.6)
			b.zyl(tf(t, Vector3(0, top + 0.9 + 0.3 * stufe, 0), Vector3.ONE), 0.75, 0.75, 0.08, 10, f, 2.5, 0.8)
		"feuer":
			b.zyl(tf(t, Vector3(0, top, 0), Vector3.ONE), 0.45, 0.75, 0.4, 8, Color(0.2, 0.17, 0.16), 0.0, 0.3)
			b.kugel(tf(t, Vector3(0, top + 0.4, 0), Vector3(0.55, 0.25, 0.55)), Color(1.0, 0.45, 0.1), 2, 7, 4.0)
			for i in 3 + stufe:
				var w3 := TAU * i / float(3 + stufe)
				b.kristall(tf(t, Vector3(cos(w3) * 0.4, top + 0.3, sin(w3) * 0.4), Vector3.ONE, Basis(Vector3(sin(w3), 0, -cos(w3)), 0.35)), 0.15, 0.35 + 0.15 * stufe, 0.3, 5, f, 2.2)
		_:
			# Kristalltuerme (Kristall, Gift, Blitz, Eis): Kranz aus Kristallen um einen grossen
			var gross := 0.3 + 0.05 * stufe
			b.kristall(tf(t, Vector3(0, top, 0), Vector3.ONE), gross, 0.9 + 0.45 * stufe, 0.6, 6, f, 2.0)
			for i in 2 + stufe:
				var w4 := TAU * i / float(2 + stufe) + 0.4
				b.kristall(tf(t, Vector3(cos(w4) * 0.38, top - 0.05, sin(w4) * 0.38), Vector3.ONE, Basis(Vector3(sin(w4), 0, -cos(w4)), 0.45)), 0.14, 0.4 + 0.15 * stufe, 0.3, 5, hell.lerp(f, 0.4), 1.6)
			if art == "gift":
				b.zyl(tf(t, Vector3(0, top - 0.05, 0), Vector3.ONE), 0.62, 0.72, 0.22, 8, Color(0.3, 0.26, 0.22))
				b.kugel(tf(t, Vector3(0, top + 0.12, 0), Vector3(0.6, 0.1, 0.6)), f, 2, 8, 2.0)
			if art == "blitz":
				for k in 2:
					b.zyl(tf(t, Vector3(0, top + 0.5 + k * 0.55, 0), Vector3.ONE), 0.5 - k * 0.08, 0.5 - k * 0.08, 0.06, 10, Color(0.7, 0.62, 0.45), 0.0, 0.8)
	# Stufe 3: schwebende Splitter
	if stufe >= 3:
		for i in 3:
			var w5 := TAU * i / 3.0 + 1.0
			b.kristall(tf(t, Vector3(cos(w5) * 1.0, top + 1.3, sin(w5) * 1.0), Vector3(0.6, 0.6, 0.6)), 0.12, 0.2, 0.25, 4, hell, 3.0)

static func leerer_sockel(b: Bau, t: Transform3D) -> void:
	sockel(b, t, Color(0.45, 0.85, 1.0), 2.5)
	for i in 3:
		var w := TAU * i / 3.0 + 0.6
		b.kugel(tf(t, Vector3(cos(w) * 1.35, 0.1, sin(w) * 1.35), Vector3(0.22, 0.15, 0.18)), STEIN, 2, 5)

# ---------------- Obelisk ----------------
static func obelisk(b: Bau, t: Transform3D, farbe: Color, schwebe := 4.2) -> void:
	b.zyl(t, 3.2, 3.0, 0.35, 10, STEIN.darkened(0.2), 0.0, 0.0, true, STEIN)
	b.zyl(tf(t, Vector3(0, 0.35, 0), Vector3.ONE), 2.4, 2.25, 0.35, 10, STEIN, 0.0, 0.0, true, STEIN_HELL)
	b.zyl(tf(t, Vector3(0, 0.7, 0), Vector3.ONE), 1.6, 1.4, 0.3, 8, STEIN_HELL)
	for i in 10:
		var w := TAU * (i + 0.5) / 10.0
		b.quader(tf(t, Vector3(cos(w) * 1.95, 0.72, sin(w) * 1.95), Vector3.ONE, Basis(Vector3.UP, -w)), Vector3(0.1, 0.02, 0.45), farbe, 3.0)
	# vier zerbrochene Saeulen
	for i in 4:
		var w2 := TAU * i / 4.0 + PI / 4.0
		var hs := 1.4 + 0.6 * float(i % 2)
		b.zyl(tf(t, Vector3(cos(w2) * 2.7, 0.35, sin(w2) * 2.7), Vector3.ONE), 0.32, 0.3, hs, 6, STEIN_HELL)
		b.quader(tf(t, Vector3(cos(w2) * 2.7, 0.35 + hs, sin(w2) * 2.7), Vector3.ONE, Basis(Vector3(1, 0, 1).normalized(), 0.3)), Vector3(0.5, 0.18, 0.5), STEIN)
		b.kristall(tf(t, Vector3(cos(w2) * 2.7, 0.55 + hs, sin(w2) * 2.7), Vector3(0.6, 0.6, 0.6)), 0.15, 0.2, 0.3, 4, farbe, 3.0)
	# der schwebende Obelisk selbst
	var ob := tf(t, Vector3(0, 1.0 + schwebe, 0), Vector3.ONE, Basis(Vector3.UP, PI / 4.0))
	b.kristall(ob, 0.62, 3.6, 1.3, 4, farbe, 2.6, 1.0, 0.9)
	# Lichtschein auf dem Sockel unter dem schwebenden Obelisken
	b.zyl(tf(t, Vector3(0, 1.0, 0), Vector3.ONE), 1.1, 1.1, 0.03, 12, farbe.lightened(0.3), 3.0)
	for i in 8:
		var wk := TAU * i / 8.0
		b.kugel(tf(t, Vector3(cos(wk) * 0.5, 1.6 + 0.45 * (i % 4), sin(wk) * 0.5), Vector3.ONE * 0.07), farbe.lightened(0.5), 1, 4, 6.0)
	b.kristall(tf(ob, Vector3(0, 0.2, 0), Vector3.ONE), 0.5, 3.4, 1.2, 4, farbe.lightened(0.5), 1.2, 1.0, 1.2)
	# schwebende Steinsplitter
	for i in 6:
		var w3 := TAU * i / 6.0
		b.kugel(tf(t, Vector3(cos(w3) * 1.5, 1.6 + schwebe + 0.6 * sin(i * 1.7), sin(w3) * 1.5), Vector3(0.22, 0.32, 0.2), Basis(Vector3(1, 1, 0).normalized(), i)), STEIN_HELL, 2, 5)

# ---------------- Schattenriss (Eingang der Echsen) ----------------
static func riss(b: Bau, t: Transform3D, hoehe := 4.0, breite := 2.2) -> void:
	var dunkel := Color(0.08, 0.03, 0.14)
	var rand := Color(0.65, 0.25, 1.0)
	var pkt := []
	var anz := 18
	for i in anz:
		var w := TAU * i / anz
		var zack := 1.0 + 0.18 * sin(i * 2.7) + 0.12 * sin(i * 5.3)
		pkt.append(Vector3(cos(w) * breite * 0.5 * zack, (sin(w) * 0.5 + 0.5) * hoehe * zack * 0.95, 0))
	var mitte := t * Vector3(0, hoehe * 0.5, 0)
	for i in anz:
		var a: Vector3 = t * pkt[i]
		var d: Vector3 = t * pkt[(i + 1) % anz]
		b.dreieck(mitte, a, d, dunkel, 0.6)
		var a2: Vector3 = t * (pkt[i] * 1.12)
		var d2: Vector3 = t * (pkt[(i + 1) % anz] * 1.12)
		b.viereck(a, d, d2, a2, rand, 4.0)
	# Felsen links und rechts
	for s in [-1.0, 1.0]:
		b.kugel(tf(t, Vector3(s * (breite * 0.5 + 0.9), hoehe * 0.45, 0.2), Vector3(1.0, hoehe * 0.6, 0.9), Basis(Vector3.FORWARD, s * 0.15)), Color(0.3, 0.28, 0.3), 3, 6)
	for i in 5:
		b.kristall(tf(t, Vector3(sin(i * 2.1) * 1.8, hoehe + 0.3 + 0.4 * (i % 3), cos(i * 1.3) * 0.6), Vector3(0.5, 0.5, 0.5), Basis(Vector3(1, 0, 1).normalized(), i * 0.7)), 0.18, 0.3, 0.4, 4, Color(0.25, 0.1, 0.4), 1.2)

# ---------------- Menschen (Expedition) ----------------
static func mensch(b: Bau, t: Transform3D, jacke: Color, hose: Color, haar: Color, haut := Color(0.86, 0.68, 0.55), werkzeug := false, rucksack := true) -> void:
	for s in [-1.0, 1.0]:
		b.glied(t * Vector3(0.1 * s, 0.85, 0), t * Vector3(0.11 * s, 0.05, 0.03), 0.08, 0.07, hose, 5)
		b.quader(tf(t, Vector3(0.11 * s, 0.04, -0.05), Vector3.ONE), Vector3(0.12, 0.08, 0.24), Color(0.25, 0.17, 0.1))
	b.zyl(tf(t, Vector3(0, 0.8, 0), Vector3.ONE), 0.2, 0.24, 0.65, 6, jacke)
	b.glied(t * Vector3(0.27, 1.38, 0), t * Vector3(0.35, 0.95, -0.15), 0.065, 0.055, jacke, 5)
	if werkzeug:
		b.glied(t * Vector3(-0.27, 1.38, 0), t * Vector3(-0.3, 1.55, -0.45), 0.065, 0.055, jacke, 5)
		b.glied(t * Vector3(-0.3, 1.2, -0.3), t * Vector3(-0.32, 2.0, -0.62), 0.03, 0.03, Color(0.45, 0.3, 0.15), 4)
		b.quader(tf(t, Vector3(-0.32, 2.0, -0.62), Vector3.ONE), Vector3(0.1, 0.12, 0.3), Color(0.5, 0.5, 0.55), 0.0, 0.6)
	else:
		b.glied(t * Vector3(-0.27, 1.38, 0), t * Vector3(-0.32, 0.95, 0.05), 0.065, 0.055, jacke, 5)
	b.kugel(tf(t, Vector3(0, 1.62, 0), Vector3(0.15, 0.17, 0.15)), haut, 3, 6)
	b.kugel(tf(t, Vector3(0, 1.7, 0.03), Vector3(0.16, 0.12, 0.16)), haar, 2, 6)
	if not rucksack and (leicht or not leute_alt):
		return
	# Rucksack mit Schlafrolle
	b.kugel(tf(t, Vector3(0, 1.15, 0.3), Vector3(0.19, 0.25, 0.13)), Color(0.42, 0.3, 0.18), 3, 7)
	b.glied(t * Vector3(-0.2, 1.45, 0.3), t * Vector3(0.2, 1.45, 0.3), 0.08, 0.08, Color(0.3, 0.45, 0.35), 6)
	for sg in [-1.0, 1.0]:
		b.glied(t * Vector3(0.13 * sg, 1.42, 0.12), t * Vector3(0.13 * sg, 1.0, 0.18), 0.025, 0.025, Color(0.3, 0.2, 0.12), 4)

# ---------------- Ruinen ----------------
static func saeule(b: Bau, t: Transform3D, h := 2.0) -> void:
	b.zyl(t, 0.42, 0.42, 0.2, 6, STEIN)
	b.zyl(tf(t, Vector3(0, 0.2, 0), Vector3.ONE), 0.3, 0.28, h, 6, STEIN_HELL)
	b.kugel(tf(t, Vector3(0, 0.2 + h * 0.6, 0), Vector3(0.33, h * 0.25, 0.33)), MOOS, 2, 6)

# ---------------- Frage 1 b: Tuerme von Menschen gebaut ----------------
const HOLZ := Color(0.45, 0.3, 0.17)
static func turm_mensch(b: Bau, t: Transform3D, art: String, stufe := 1, bauanteil := 1.0) -> void:
	var f: Color = ART[art][0] if art != "" else Color.WHITE
	b.zyl(t, 1.2, 1.1, 0.3, 8, STEIN.darkened(0.15))
	var lagen := int((3 + stufe) * bauanteil)
	for k in lagen:
		var r := 0.85 - k * 0.04
		for i in 8:
			var w := TAU * (i + 0.5 * (k % 2)) / 8.0
			b.quader(tf(t, Vector3(cos(w) * r, 0.3 + 0.2 + k * 0.42, sin(w) * r), Vector3.ONE, Basis(Vector3.UP, -w)), Vector3(0.36, 0.4, 0.66), STEIN_HELL.darkened(0.05 * ((i + k) % 3)))
	if bauanteil < 1.0:
		return
	var top := 0.3 + lagen * 0.42
	b.zyl(tf(t, Vector3(0, top, 0), Vector3.ONE), 1.05, 1.05, 0.15, 8, HOLZ)
	for i in 4:
		var w2 := TAU * i / 4.0 + PI / 4
		b.glied(t * Vector3(cos(w2) * 0.8, top + 0.15, sin(w2) * 0.8), t * Vector3(cos(w2) * 0.8, top + 1.2, sin(w2) * 0.8), 0.06, 0.06, HOLZ, 4)
	b.zyl(tf(t, Vector3(0, top + 1.2, 0), Vector3.ONE), 1.2, 0.0, 0.8, 8, Color(0.55, 0.22, 0.15))
	# Laterne mit Kristall in der Turmfarbe
	b.kristall(tf(t, Vector3(0, top + 0.45, 0), Vector3.ONE), 0.22, 0.35, 0.25, 6, f, 3.0)

static func geruest(b: Bau, t: Transform3D, hoehe := 2.6) -> void:
	for i in 4:
		var w := TAU * i / 4.0 + PI / 4
		var p := Vector3(cos(w) * 1.25, 0, sin(w) * 1.25)
		b.glied(t * p, t * (p + Vector3(0, hoehe, 0)), 0.06, 0.06, HOLZ, 4)
	for k in 3:
		var y := 0.8 + k * 0.85
		for i in 4:
			var w0 := TAU * i / 4.0 + PI / 4
			var w1 := TAU * (i + 1) / 4.0 + PI / 4
			b.glied(t * Vector3(cos(w0) * 1.25, y, sin(w0) * 1.25), t * Vector3(cos(w1) * 1.25, y, sin(w1) * 1.25), 0.05, 0.05, HOLZ.lightened(0.1), 4)
	b.quader(tf(t, Vector3(0.9, 1.65, 0), Vector3.ONE), Vector3(0.5, 0.06, 1.9), HOLZ.lightened(0.15))
	# Kiste mit Latten und Steinblöcke daneben
	var kt := tf(t, Vector3(1.9, 0.25, 0.9), Vector3.ONE, Basis(Vector3.UP, 0.4))
	b.quader(kt, Vector3(0.5, 0.5, 0.5), HOLZ)
	for k in 3:
		b.quader(tf(kt, Vector3(0, -0.15 + k * 0.15, 0), Vector3.ONE), Vector3(0.54, 0.06, 0.54), HOLZ.darkened(0.25))
	b.quader(tf(kt, Vector3(0, 0, 0), Vector3.ONE, Basis(Vector3.FORWARD, 0.78)), Vector3(0.62, 0.05, 0.53), HOLZ.lightened(0.12))
	b.quader(tf(t, Vector3(2.2, 0.2, 0.1), Vector3.ONE, Basis(Vector3.UP, 0.2)), Vector3(0.45, 0.4, 0.7), STEIN_HELL)
	b.quader(tf(t, Vector3(1.6, 0.18, -0.7), Vector3.ONE, Basis(Vector3.UP, -0.3)), Vector3(0.45, 0.36, 0.7), STEIN_HELL)

# ---------------- Natur (selbst gebaut, statt fremder Modelle) ----------------
static func baum(b: Bau, t: Transform3D, blatt: Color, rng: RandomNumberGenerator, form := 0) -> void:
	var stamm := Color(0.36, 0.24, 0.15)
	var h := 1.6 + rng.randf() * 0.8
	b.zyl(t, 0.2, 0.13, h, 6, stamm, 0.0, 0.0, not leicht)
	if form == 1:
		# Nadelbaum: drei Kegel (leicht: Boden der oberen zwei Kegel weg, er steckt im Kegel darunter)
		for k in 3:
			b.zyl(tf(t, Vector3(0, h * 0.6 + k * 0.75, 0), Vector3.ONE), 1.3 - k * 0.35, 0.0, 1.3, 7, blatt.darkened(0.1 * k), 0.0, 0.0, not leicht or k == 0)
		return
	# Laubbaum: Aeste und mehrere Kronenballen
	if leicht:
		# leicht: zwei Aeste ohne Deckel (stecken in Stamm und Krone), zwei Seitenballen, Kronenmitte groesser
		for k in 2:
			var w := PI * k + rng.randf() * 1.2
			var ast := t * Vector3(cos(w) * 0.75, h + 0.35, sin(w) * 0.75)
			b.glied(t * Vector3(0, h * 0.75, 0), ast, 0.09, 0.05, stamm, 4, 0.0, false)
			b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3(0.9, 0.72, 0.9) * (0.9 + rng.randf() * 0.3)), ast + t.basis * Vector3(0, 0.3, 0)), blatt.lerp(blatt.lightened(0.25), rng.randf()), 3, 6)
		b.kugel(tf(t, Vector3(0, h + 1.0, 0), Vector3(1.2, 1.0, 1.2)), blatt.lightened(0.12), 3, 7)
		# gleich viele Zufallszahlen wie die volle Form (3 Aeste): die Natur danach steht vorher wie nachher am selben Ort
		# Gegenprobe ALTE_ZUFALL=1: ohne diesen Ausgleich (Stand der ersten Nahbilder AEB-14d) verschiebt sich die Natur
		if not alte_zufall:
			for k in 3:
				rng.randf()
		return
	for k in 3:
		var w := TAU * k / 3.0 + rng.randf()
		var ast := t * Vector3(cos(w) * 0.7, h + 0.4, sin(w) * 0.7)
		b.glied(t * Vector3(0, h * 0.75, 0), ast, 0.09, 0.05, stamm, 5)
		b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3(0.85, 0.7, 0.85) * (0.9 + rng.randf() * 0.3)), ast + t.basis * Vector3(0, 0.3, 0)), blatt.lerp(blatt.lightened(0.25), rng.randf()), 3, 7)
	b.kugel(tf(t, Vector3(0, h + 1.0, 0), Vector3(1.1, 0.95, 1.1)), blatt.lightened(0.12), 4, 8)

static func busch(b: Bau, t: Transform3D, blatt: Color, rng: RandomNumberGenerator) -> void:
	for k in 3:
		var w := TAU * k / 3.0 + rng.randf()
		b.kugel(tf(t, Vector3(cos(w) * 0.35, 0.3, sin(w) * 0.35), Vector3(0.55, 0.45, 0.55) * (0.8 + rng.randf() * 0.4)), blatt.lerp(blatt.lightened(0.2), rng.randf()), 3, 5 if leicht else 6)

static func fels(b: Bau, t: Transform3D, farbe: Color, rng: RandomNumberGenerator) -> void:
	b.kugel(tf(t, Vector3(0, 0.25, 0), Vector3(0.8 + rng.randf() * 0.5, 0.5 + rng.randf() * 0.4, 0.7 + rng.randf() * 0.4), Basis(Vector3(rng.randf(), 1, rng.randf()).normalized(), rng.randf() * 3)), farbe, 3, 5)
	if rng.randf() < 0.5:
		b.kugel(tf(t, Vector3(0.6, 0.12, 0.3), Vector3(0.35, 0.25, 0.3)), farbe.darkened(0.1), 2, 5)

# =====================================================================
# AE-6: zehn deutlich verschiedene Turm-Arten, jede Stufe aendert die Form
# Kristall-Tuerme (Drachenkraft): kristall, blitz, gift, eis, feuer, minen
# Wachtuerme (Menschen): kanone, ballista, bogen, wache
# =====================================================================
const ART2 := {
	"kristall": [Color(0.78, 0.55, 1.0), Color(0.97, 0.9, 1.0)],
	"blitz": [Color(0.3, 0.55, 1.0), Color(0.8, 0.9, 1.0)],
	"gift": [Color(0.35, 0.95, 0.25), Color(0.75, 1.0, 0.4)],
	"eis": [Color(0.55, 0.9, 1.0), Color(0.95, 1.0, 1.0)],
	"feuer": [Color(1.0, 0.38, 0.08), Color(1.0, 0.8, 0.3)],
	"minen": [Color(1.0, 0.65, 0.15), Color(1.0, 0.9, 0.5)],
	"kanone": [Color(0.25, 0.25, 0.27), Color(0.9, 0.75, 0.4)],
	"ballista": [Color(0.5, 0.33, 0.18), Color(0.85, 0.85, 0.85)],
	"bogen": [Color(0.3, 0.5, 0.25), Color(0.85, 0.75, 0.5)],
	"wache": [Color(0.75, 0.2, 0.2), Color(1.0, 0.85, 0.35)],
}
const KUPFER := Color(0.78, 0.48, 0.25)
const EISEN := Color(0.28, 0.28, 0.3)

static func turm2(b: Bau, t: Transform3D, art: String, stufe := 1) -> void:
	if art in ["bogen", "ballista", "wache"] and leute_alt:
		_wachturm(b, t, art, stufe)   # nur Gegenprobe LEUTE_ALT (Stand vor AE-58)
	elif art in ["kanone", "ballista", "bogen", "wache"]:
		Tuerme.wachturm(b, t, art, stufe, _plattform_breite(art, stufe))
	else:
		turm_teile = []
		Tuerme.kristallturm(b, t, art, stufe)

# AE-58/59 (Nico 26.12.2026 10:33/10:36): Bogenturm, Ballista und Wachposten neu: Leute (hoechstens 3) stehen NEBENEINANDER,
# nie ineinander oder im Turm; keine Rucksaecke, dafuer oben eine kleine Munitionskiste. Gegenprobe LEUTE_ALT=1 = Stand AEB-14d.
static var leute_alt := OS.get_environment("LEUTE_ALT") == "1"
# Teile des zuletzt gebauten Wachturms fuer die Pruefung "Leute stehen frei": [name, erstes Dreieck, Ende)
static var turm_teile := []
static func _tt(b: Bau, name: String) -> void:
	if not turm_teile.is_empty():
		turm_teile[turm_teile.size() - 1][2] = b.anzahl()
	if name != "":
		turm_teile.append([name, b.anzahl(), b.anzahl()])

static func _plattform_breite(art: String, stufe: int) -> float:
	if leute_alt:
		return 1.4 if art != "wache" else 0.9
	match art:
		"bogen": return 1.5 + 0.25 * (stufe - 1)
		"ballista": return [1.5, 1.75, 1.95][stufe - 1]
		"wache": return 1.45 if stufe < 3 else 1.8
	return 1.4

static func _wachturm(b: Bau, t: Transform3D, art: String, stufe: int) -> void:
	var holz := HOLZ
	turm_teile = []
	_tt(b, "turm")
	# Fundament: Steinsockel eckig
	b.quader(tf(t, Vector3(0, 0.2, 0), Vector3.ONE), Vector3(2.0, 0.4, 2.0), STEIN.darkened(0.1))
	var h := 1.0 + 0.6 * stufe if art != "wache" else 2.0 + 0.9 * stufe
	var breit := _plattform_breite(art, stufe)
	if art == "kanone":
		# Steinturm mit Zinnen
		b.zyl(tf(t, Vector3(0, 0.4, 0), Vector3.ONE, Basis(Vector3.UP, PI / 8)), 0.9, 0.8, h, 8, STEIN_HELL, 0.0, 0.0, true, STEIN)
		for i in 8:
			var w := TAU * i / 8.0
			b.quader(tf(t, Vector3(cos(w) * 0.75, 0.4 + h + 0.15, sin(w) * 0.75), Vector3.ONE, Basis(Vector3.UP, -w)), Vector3(0.25, 0.3, 0.3), STEIN_HELL)
	else:
		# Holzturm auf vier Pfosten mit Streben
		for i in 4:
			var w := TAU * i / 4.0 + PI / 4
			var unten := t * Vector3(cos(w) * breit * 0.62, 0.4, sin(w) * breit * 0.62)
			var oben := t * Vector3(cos(w) * breit * 0.5, 0.4 + h, sin(w) * breit * 0.5)
			b.glied(unten, oben, 0.09, 0.08, holz, 5, 0.0, not leicht)
			var w2 := w + PI / 2
			b.glied(unten, t * Vector3(cos(w2) * breit * 0.5, 0.4 + h * 0.6, sin(w2) * breit * 0.5), 0.04, 0.04, holz.darkened(0.15), 4, 0.0, not leicht)
		if leute_alt or art == "kanone":
			b.quader(tf(t, Vector3(0, 0.4 + h, 0), Vector3.ONE), Vector3(breit * 1.1, 0.15, breit * 1.1), holz.lightened(0.1))
			for s in [-1.0, 1.0]:
				b.quader(tf(t, Vector3(0, 0.4 + h + 0.3, breit * 0.55 * s), Vector3.ONE), Vector3(breit * 1.1, 0.4, 0.07), holz)
				b.quader(tf(t, Vector3(breit * 0.55 * s, 0.4 + h + 0.3, 0), Vector3.ONE), Vector3(0.07, 0.4, breit * 1.1), holz)
		else:
			# Bretterboden aus einzelnen Planken (zwei Holztoene), darunter ein Rahmen
			var w := breit * 1.1
			var planken := 5 + stufe
			for k in planken:
				var x := -w * 0.5 + w * (k + 0.5) / planken
				b.quader(tf(t, Vector3(x, 0.4 + h, 0), Vector3.ONE), Vector3(w / planken - 0.015, 0.15, w), holz.lightened(0.14 if k % 2 == 0 else 0.04))
			# niedrige Bretterbruestung (bis zum Knie) und ein offenes Gelaender darueber: man sieht die Leute ganz
			for s in [-1.0, 1.0]:
				b.quader(tf(t, Vector3(0, 0.4 + h + 0.2, w * 0.5 * s), Vector3.ONE), Vector3(w, 0.26, 0.06), holz)
				b.quader(tf(t, Vector3(w * 0.5 * s, 0.4 + h + 0.2, 0), Vector3.ONE), Vector3(0.06, 0.26, w), holz)
				b.quader(tf(t, Vector3(0, 0.4 + h + 0.78, w * 0.5 * s), Vector3.ONE), Vector3(w + 0.06, 0.06, 0.08), holz.lightened(0.08))
				b.quader(tf(t, Vector3(w * 0.5 * s, 0.4 + h + 0.78, 0), Vector3.ONE), Vector3(0.08, 0.06, w + 0.06), holz.lightened(0.08))
			for i in 4:
				var we := TAU * i / 4.0 + PI / 4
				var ecke := Vector3(cos(we), 0, sin(we)) * w * 0.5 * sqrt(2.0)
				b.quader(tf(t, ecke + Vector3(0, 0.4 + h + 0.45, 0), Vector3.ONE), Vector3(0.09, 0.66, 0.09), holz.darkened(0.1))
	var top := 0.4 + h + 0.1
	match art:
		"kanone":
			var rohre := 2 if stufe >= 3 else 1
			for r in rohre:
				var x := 0.0 if rohre == 1 else (-0.28 if r == 0 else 0.28)
				var dick := 0.16 + 0.05 * stufe
				b.zyl(tf(t, Vector3(x, top + 0.05, 0.1), Vector3.ONE), 0.3, 0.3, 0.3, 8, holz.darkened(0.2))
				b.glied(t * Vector3(x, top + 0.45, 0.4), t * Vector3(x, top + 0.65, -0.7 - 0.2 * stufe), dick, dick * 0.85, EISEN, 8, 0.0, not leicht)
				b.zyl(Transform3D(t.basis * Basis(Vector3.RIGHT, -PI / 2 + 0.18), t * Vector3(x, top + 0.66, -0.7 - 0.2 * stufe)), dick * 1.2, dick * 1.2, 0.1, 8, EISEN.darkened(0.3))
			if stufe >= 2:
				b.quader(tf(t, Vector3(0, top + 0.5, 0.15), Vector3.ONE), Vector3(0.9, 0.5, 0.08), Color(0.45, 0.45, 0.47), 0.0, 0.6)
			for k in stufe + 1:
				b.kugel(tf(t, Vector3(0.6, top + 0.12, 0.45 - k * 0.22), Vector3.ONE * 0.11), Color(0.1, 0.1, 0.1), 2, 5)
		"ballista":
			# AE-34: im Nahbild als grosse Armbrust erkennbar: auf einem Drehpfosten ueber dem Kastenrand, Schiene als
			# Balken, geschwungener heller Bogen mit Eisenspitzen, dicke Sehne, eingelegter Bolzen mit Eisenspitze.
			# AE-47: der Schuetze steht HINTER der Schiene (Teile und Platz aus ballista_teile/ballista_schuetze, Pruefung in main.gd).
			var alt := ballista_alt
			for teil in ballista_teile(stufe, top, alt):
				var pa: Vector3 = t * teil[0]
				var pb: Vector3 = t * teil[1]
				match teil[3]:
					"schiene":
						var mz: Vector3 = (teil[0] + teil[1]) * 0.5
						b.quader(tf(t, mz, Vector3.ONE), Vector3(0.16, 0.12, absf(teil[1].z - teil[0].z)), holz.darkened(0.1))
					"bogen":
						b.glied(pa, pb, teil[2], teil[4], Color(0.72, 0.55, 0.33), 5, 0.0, not leicht)
					"spitze":
						b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3.ONE * teil[2]), pa), EISEN, 2, 5)
					"sehne":
						b.glied(pa, pb, teil[2], teil[2], Color(0.92, 0.9, 0.82), 3, 0.0, false)
					"bolzen":
						b.glied(pa, pb, teil[2], teil[2], holz.lightened(0.2), 4, 0.0, false)
					"bolzenspitze":
						b.zyl(Transform3D(t.basis * Basis(Vector3.RIGHT, -PI / 2), pa), teil[2], 0.0, teil[0].distance_to(teil[1]), 4, EISEN, 0.0, 0.6, false)
					"pfosten":
						b.zyl(tf(t, teil[0], Vector3.ONE), teil[2], teil[2] * 0.75, teil[1].y - teil[0].y, 6, holz)
			if leute_alt:
				if stufe >= 2:
					_tt(b, "mensch1")
					mensch(b, Transform3D(t.basis * Basis.from_scale(Vector3.ONE * SCHUETZE_GROESSE), t * ballista_schuetze(top, alt)), Color(0.45, 0.35, 0.25), Color(0.3, 0.27, 0.2), Color(0.3, 0.2, 0.1), Color(0.86, 0.68, 0.55), false, false)
		"bogen":
			if leute_alt:
				var leute := stufe
				for k in leute:
					_tt(b, "mensch%d" % (k + 1))
					var w := -0.6 + k * 0.6
					var p := Vector3(sin(w) * 0.4, top, -0.2 + cos(w) * 0.1)
					var mt := Transform3D(t.basis * Basis(Vector3.UP, w) * Basis.from_scale(Vector3.ONE * 0.75), t * p)
					mensch(b, mt, [Color(0.25, 0.45, 0.22), Color(0.4, 0.3, 0.2), Color(0.3, 0.35, 0.5)][k], Color(0.3, 0.25, 0.2), Color(0.25, 0.15, 0.08), Color(0.86, 0.68, 0.55), false, false)
					# Bogen als gebogene Linie vor der Figur
					var bm := mt * Vector3(0.35, 1.3, -0.35)
					b.glied(bm + mt.basis * Vector3(0, -0.4, 0.1), bm, 0.03, 0.03, holz.darkened(0.3), 4, 0.0, not leicht)
					b.glied(bm, bm + mt.basis * Vector3(0, 0.4, 0.1), 0.03, 0.03, holz.darkened(0.3), 4, 0.0, not leicht)
				_tt(b, "turm")
				if stufe >= 2:
					b.zyl(tf(t, Vector3(0, top + 1.5, 0), Vector3.ONE, Basis(Vector3.UP, PI / 4)), 1.2, 0.0, 0.7, 4, Color(0.3, 0.45, 0.25))
					for i in 4:
						var w2 := TAU * i / 4.0 + PI / 4
						b.glied(t * Vector3(cos(w2) * 0.65, top, sin(w2) * 0.65), t * Vector3(cos(w2) * 0.65, top + 1.5, sin(w2) * 0.65), 0.04, 0.04, holz, 4, 0.0, not leicht)
		"wache":
			if leute_alt:
				_tt(b, "mensch1")
				mensch(b, Transform3D(t.basis * Basis.from_scale(Vector3.ONE * 0.7), t * Vector3(0, top, 0)), Color(0.6, 0.18, 0.18), Color(0.3, 0.25, 0.2), Color(0.25, 0.15, 0.08), Color(0.86, 0.68, 0.55), false, false)
				_tt(b, "turm")
				b.zyl(tf(t, Vector3(0, top + 1.3, 0), Vector3.ONE, Basis(Vector3.UP, PI / 4)), 0.85, 0.0, 0.8, 4, Color(0.6, 0.18, 0.18))
				for i in 4:
					var w3 := TAU * i / 4.0 + PI / 4
					b.glied(t * Vector3(cos(w3) * 0.5, top, sin(w3) * 0.5), t * Vector3(cos(w3) * 0.5, top + 1.3, sin(w3) * 0.5), 0.04, 0.04, holz, 4, 0.0, not leicht)
				# Fahne
				b.glied(t * Vector3(0, top + 2.0, 0), t * Vector3(0, top + 3.0, 0), 0.03, 0.03, holz, 4, 0.0, not leicht)
				b.faecher([t * Vector3(0, top + 3.0, 0), t * Vector3(0.7, top + 2.85, 0.1), t * Vector3(0, top + 2.6, 0)], Color(1.0, 0.85, 0.35), 0.5)
				if stufe >= 2:
					b.kugel(tf(t, Vector3(0.45, top + 1.0, 0.3), Vector3(0.14, 0.18, 0.14)), Color(0.85, 0.65, 0.25), 3, 6, 0.0, 0.8)
				if stufe >= 3:
					b.zyl(tf(t, Vector3(-0.6, top - 0.1, -0.6), Vector3.ONE), 0.25, 0.32, 0.2, 6, EISEN)
					b.kugel(tf(t, Vector3(-0.6, top + 0.3, -0.6), Vector3(0.25, 0.35, 0.25)), Color(1.0, 0.55, 0.15), 3, 6, 5.0)
	_tt(b, "")

const LEUTE_JACKEN := [Color(0.25, 0.45, 0.22), Color(0.55, 0.36, 0.2), Color(0.3, 0.35, 0.55)]
const LEUTE_HAARE := [Color(0.25, 0.15, 0.08), Color(0.55, 0.4, 0.2), Color(0.12, 0.1, 0.08)]
const LEUTE_HAUT := [Color(0.86, 0.68, 0.55), Color(0.7, 0.52, 0.4), Color(0.92, 0.76, 0.64)]

# ---------------- Wesen der Schatten-Welt (AE-20: mindestens 10 Gegnertypen) ----------------
# Blickrichtung lokal -Z, Boden y = 0. Jede Art hat eine eigene Koerperform, damit man sie am Umriss erkennt.
# Echsen-Familie (schatten, panzer, glut) kommt aus echse(); alle anderen sind eigene Formen.
const SCHATTEN_HAUT := Color(0.16, 0.12, 0.24)
# Feindfarbe (Nico, Nachtrag AE-20): Schleicher und Irrgeist lila/dunkelblau getoent; Gegenprobe setzt die alten Farben
const SCHLEICHER_HAUT := Color(0.36, 0.2, 0.78)
const STAHL_LILA := Color(0.24, 0.22, 0.46)   # Ahnen-Stahl, von der Schattenkraft dunkelblau verfaerbt
const IRRGEIST_MANTEL := Color(0.34, 0.24, 0.66)
# Leichtere Formen (AE-36 Frage 1 = a): weniger Dreiecke bei Laubbaum, Busch und Turm-Menschen.
# false = Stand vor AEB-14d (fuer Vorher-Bilder)
static var leicht := true
static var alte_zufall := OS.get_environment("ALTE_ZUFALL") == "1"
static var alte_farben := false   # nur Gegenprobe der Farbpruefung: Schleicher blass gruen-weiss, Irrgeist fast weiss (Stand AEB-9)
const SCHATTEN_GLUT := Color(0.72, 0.3, 1.0)
const GEGNER_ARTEN := ["schatten", "laeufer", "schwinge", "schwarm", "schleicher", "golem", "irrgeist", "netzweber", "brecher", "rostwaechter", "baumwandler", "panzerkaefer", "schildkroete", "krabbe", "glutkroete", "aschehirsch", "lavaschnecke"]

static func gegner(b: Bau, t: Transform3D, art: String, schritt := 0.0) -> void:
	if art not in GEGNER_ARTEN:
		push_error("unbekannte Gegnerart " + art)
		return
	Wesen.baue(b, t, art, schritt)

# ================= AEB-10a: Vorschlaege fuer die zwei neuen Tiere (Nico Nachtrag 2 zu AE-23) =================
# Platz "gepanzert" (statt Panzer-Echse): Panzer-Kaefer, Stein-Schildkroete, Schild-Krabbe.
# Platz "Feuer" (statt Glut-Echse): Glut-Kroete, Asche-Hirsch, Lava-Schnecke.
# Alle in Feindfarbe; das Feuer ist Schattenglut: kleine orange Kerne, der Koerper bleibt lila/dunkelblau.
const PANZER_PLATTE := Color(0.26, 0.24, 0.5)
const PANZER_HAUT := Color(0.18, 0.15, 0.34)
const GLUT_HAUT := Color(0.26, 0.14, 0.44)
const GLUT_KERN := Color(1.0, 0.45, 0.12)

# ---------------- Ballista: Teile und Platz des Schuetzen (eine Quelle fuer Zeichnen und Pruefung, AE-47) ----------------
# Jedes Teil: [von, bis, Radius, Art] in Koordinaten des Turms (vor Drehung und Turmgroesse).
# alt = Stand AEB-14 (Schuetze bei (0.45, 0.45) seitlich vor der Sehne) nur fuer die Gegenprobe.
static var ballista_alt := OS.get_environment("BALLISTA_ALT") == "1"
const SCHUETZE_GROESSE := 0.75
const BALLISTA_VOR := -0.4   # Armbrust um so viel nach vorn, der Schuetze steht hinter der Schiene
static func ballista_schuetze(top: float, alt := false) -> Vector3:
	return Vector3(0.45, top, 0.45) if alt else Vector3(0.0, top, 0.6)

static func ballista_teile(stufe: int, top: float, alt := false) -> Array:
	var aus := []
	var dz := 0.0 if alt else BALLISTA_VOR
	var boegen := 2 if stufe >= 3 else 1
	for k in boegen:
		var y := top + 0.8 + k * 0.5
		var sp := 0.8 + 0.2 * stufe
		aus.append([Vector3(0, y + 0.02, -0.925 + dz), Vector3(0, y + 0.02, 0.525 + dz), 0.1, "schiene"])
		for s in [-1.0, 1.0]:
			var mitte := Vector3(sp * 0.55 * s, y + 0.1, -0.78 + dz)
			var spitze := Vector3(sp * s, y + 0.08, -0.5 + dz)
			aus.append([Vector3(0, y + 0.1, -0.82 + dz), mitte, 0.075, "bogen", 0.06])
			aus.append([mitte, spitze, 0.06, "bogen", 0.04])
			aus.append([spitze, spitze, 0.07, "spitze"])
			aus.append([spitze, Vector3(0, y + 0.12, 0.25 + dz), 0.022, "sehne"])
		aus.append([Vector3(0, y + 0.16, 0.25 + dz), Vector3(0, y + 0.16, -0.95 + dz), 0.035, "bolzen"])
		aus.append([Vector3(0, y + 0.16, -0.95 + dz), Vector3(0, y + 0.16, -1.23 + dz), 0.07, "bolzenspitze"])
	aus.append([Vector3(0, top, 0.1 + dz), Vector3(0, top + 0.82, 0.1 + dz), 0.2, "pfosten"])
	return aus
