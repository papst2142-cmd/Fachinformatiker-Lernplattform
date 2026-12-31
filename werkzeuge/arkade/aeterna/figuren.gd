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

static func tp(pos: Vector3, dreh := 0.0, gr := 1.0) -> Transform3D:
	return Transform3D(Basis(Vector3.UP, dreh).scaled(Vector3.ONE * gr), pos)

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
		"panzer":
			haut = Color(0.18, 0.15, 0.3); glut = Color(1.0, 0.45, 0.85)
		"schleicher":
			haut = Color(0.55, 1.0, 0.75); glut = Color(0.9, 1.0, 0.8)
		"glut":
			haut = Color(0.24, 0.13, 0.4); glut = Color(1.0, 0.42, 0.06)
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
	if art == "panzer" or art == "glut":
		for i in 4:
			var z3 := -0.45 + i * 0.3
			b.quader(tf(t, Vector3(0, y0 + 0.2, z3), Vector3.ONE, Basis(Vector3.RIGHT, -0.2)), Vector3(0.62, 0.12, 0.28), Color(0.27, 0.23, 0.4) if art == "panzer" else Color(0.26, 0.14, 0.42))
			if art == "glut":
				b.quader(tf(t, Vector3(0, y0 + 0.21, z3 + 0.16), Vector3.ONE), Vector3(0.56, 0.1, 0.04), glut, 5.0)
	if art == "schwinge":
		for s2 in [-1.0, 1.0]:
			var sh := t * Vector3(0.2 * s2, y0 + 0.15, -0.35)
			b.faecher([sh, t * Vector3(1.6 * s2, y0 + 0.55, -0.2), t * Vector3(1.9 * s2, y0 + 0.25, 0.35), t * Vector3(1.2 * s2, y0 + 0.05, 0.6), t * Vector3(0.25 * s2, y0, 0.45)], Color(0.32, 0.18, 0.45), 0.4)
			b.glied(sh, t * Vector3(1.6 * s2, y0 + 0.55, -0.2), 0.05, 0.03, haut)

# ---------------- Drachen ----------------
# Blickrichtung -Z. haltung: "sitzt" oder "fliegt". Echsenkopf mit Maul und Hoernern,
# kraeftiger Koerper, langer Schwanz, Fluegel mit Fingerknochen und Haut dazwischen.
static func drache(b: Bau, t: Transform3D, haupt: Color, akzent: Color, haltung := "sitzt") -> void:
	var fl := haltung == "fliegt"
	var bauch := haupt.lightened(0.3)
	var dunkel := haupt.darkened(0.3)
	var y0 := 0.0 if fl else 0.3
	# Rumpf: kraeftig, Brust vorn hoeher
	b.kugel(tf(t, Vector3(0, y0 + 0.75, 0.1), Vector3(0.72, 0.62, 1.2)), haupt, 4, 8)
	b.kugel(tf(t, Vector3(0, y0 + 0.6, 0.0), Vector3(0.55, 0.45, 1.0)), bauch, 3, 7)
	b.kugel(tf(t, Vector3(0, y0 + 0.95 - (0.1 if fl else 0.0), -0.85), Vector3(0.6, 0.6, 0.65)), haupt, 4, 8)
	# Hals als S-Bogen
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
	for i in 7:
		var z := -1.2 + i * 0.42
		var yy := y0 + 1.32 - absf(z + 0.2) * 0.22
		b.kristall(tf(t, Vector3(0, yy, z), Vector3.ONE, Basis(Vector3.RIGHT, 0.45)), 0.1, 0.18, 0.3 - i * 0.025, 4, akzent, 2.2, 1.0)
	# langer kraeftiger Schwanz in Gliedern, am Boden geschwungen (sitzend)
	var p := t * Vector3(0, y0 + 0.65, 1.15)
	r = 0.45
	for i in 9:
		var q: Vector3
		if fl:
			q = t * Vector3(0.25 * sin(i * 0.8), y0 + 0.55 - 0.05 * i, 1.15 + 0.6 * (i + 1))
		else:
			var w := i * 0.38
			q = t * Vector3(1.4 * sin(w) * (i / 8.0) * 1.4, maxf(y0 + 0.55 - 0.35 * (i + 1), 0.12 + r * 0.5), 1.15 + 0.55 * (i + 1) * cos(w * 0.6))
		b.glied(p, q, r, r * 0.83, haupt, 5)
		b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3.ONE * r * 0.83), q), haupt, 2, 5)
		p = q
		r *= 0.83
	b.kristall(Transform3D(t.basis * Basis(Vector3.RIGHT, PI * 0.5) * Basis.from_scale(Vector3(1.6, 1.0, 0.4)), p), 0.12, 0.05, 0.35, 4, akzent, 2.0, 1.0)
	# Beine: kraeftige Oberschenkel, Unterschenkel, Fuss mit drei Krallen
	if not fl:
		for s: float in [-1.0, 1.0]:
			for z: float in [-0.8, 0.55]:
				var vorn: bool = z < 0.0
				var sch := t * Vector3(0.55 * s, y0 + 0.5, z)
				b.kugel(tf(t, Vector3(0.55 * s, y0 + 0.45, z + (0.0 if vorn else 0.05)), Vector3(0.32, 0.45, 0.5) * (0.8 if vorn else 1.0)), haupt, 3, 6)
				var kn := t * Vector3(0.75 * s, 0.32, z + (-0.25 if vorn else 0.3))
				var fu := t * Vector3(0.72 * s, 0.07, z - (0.3 if vorn else 0.0))
				b.glied(sch, kn, 0.24, 0.17, haupt, 6)
				b.glied(kn, fu, 0.17, 0.13, haupt, 6)
				for k in 3:
					var kw := -0.35 + k * 0.35
					b.glied(fu, fu + t.basis * Vector3(sin(kw) * 0.28, -0.05, -cos(kw) * 0.3), 0.06, 0.0, dunkel, 4)
	else:
		for s: float in [-1.0, 1.0]:
			b.glied(t * Vector3(0.45 * s, y0 + 0.4, 0.6), t * Vector3(0.5 * s, y0 + 0.1, 1.4), 0.2, 0.1, haupt, 5)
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
		b.glied(sh, el, 0.13, 0.1, knochen, 6)
		b.glied(el, hg, 0.1, 0.07, knochen, 6)
		b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3.ONE * 0.1), hg), knochen, 2, 5)
		b.glied(hg, hg + t.basis * Vector3(0.05 * s, 0.25, -0.15), 0.06, 0.0, akzent.darkened(0.2), 4)
		for fz: Vector3 in finger:
			b.glied(hg, fz, 0.05, 0.02, knochen, 4)
		var haut := haupt.darkened(0.5).lerp(akzent.darkened(0.3), 0.25)
		var rand_k := t * Vector3(0.4 * s, y0 + 1.0, 0.7)
		var kette: Array = [el] + finger + [rand_k]
		for i in range(1, kette.size() - 1):
			b.dreieck(hg, kette[i], kette[i + 1], haut, 0.3)
		b.dreieck(sh, el, hg, haut, 0.3)
		b.dreieck(sh, hg, rand_k, haut.darkened(0.1), 0.3)

# ---------------- Tuerme ----------------
static func sockel(b: Bau, t: Transform3D, rune := Color(0.4, 0.9, 1.0), leucht := 1.4) -> void:
	b.zyl(t, 1.25, 1.15, 0.28, 8, STEIN.darkened(0.15), 0.0, 0.0, true, STEIN)
	b.zyl(tf(t, Vector3(0, 0.28, 0), Vector3.ONE), 1.05, 0.98, 0.12, 8, STEIN_HELL)
	# Runenring als 8 leuchtende Kerben
	for i in 8:
		var w := TAU * (i + 0.5) / 8.0
		b.quader(tf(t, Vector3(cos(w) * 0.8, 0.41, sin(w) * 0.8), Vector3.ONE, Basis(Vector3.UP, -w)), Vector3(0.08, 0.02, 0.3), rune, leucht)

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
static func mensch(b: Bau, t: Transform3D, jacke: Color, hose: Color, haar: Color, haut := Color(0.86, 0.68, 0.55), werkzeug := false) -> void:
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
	b.zyl(t, 0.2, 0.13, h, 6, stamm)
	if form == 1:
		# Nadelbaum: drei Kegel
		for k in 3:
			b.zyl(tf(t, Vector3(0, h * 0.6 + k * 0.75, 0), Vector3.ONE), 1.3 - k * 0.35, 0.0, 1.3, 7, blatt.darkened(0.1 * k))
		return
	# Laubbaum: Aeste und mehrere Kronenballen
	for k in 3:
		var w := TAU * k / 3.0 + rng.randf()
		var ast := t * Vector3(cos(w) * 0.7, h + 0.4, sin(w) * 0.7)
		b.glied(t * Vector3(0, h * 0.75, 0), ast, 0.09, 0.05, stamm, 5)
		b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3(0.85, 0.7, 0.85) * (0.9 + rng.randf() * 0.3)), ast + t.basis * Vector3(0, 0.3, 0)), blatt.lerp(blatt.lightened(0.25), rng.randf()), 3, 7)
	b.kugel(tf(t, Vector3(0, h + 1.0, 0), Vector3(1.1, 0.95, 1.1)), blatt.lightened(0.12), 4, 8)

static func busch(b: Bau, t: Transform3D, blatt: Color, rng: RandomNumberGenerator) -> void:
	for k in 3:
		var w := TAU * k / 3.0 + rng.randf()
		b.kugel(tf(t, Vector3(cos(w) * 0.35, 0.3, sin(w) * 0.35), Vector3(0.55, 0.45, 0.55) * (0.8 + rng.randf() * 0.4)), blatt.lerp(blatt.lightened(0.2), rng.randf()), 3, 6)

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
	var f: Color = ART2[art][0]
	var hell: Color = ART2[art][1]
	if art in ["kanone", "ballista", "bogen", "wache"]:
		_wachturm(b, t, art, stufe)
		return
	sockel(b, t, f, 2.0)
	var o := 0.4
	match art:
		"kristall":
			# Lichtturm: schlanke Saeule, oben ein Prisma; Stufe 2 Spiegelkranz, Stufe 3 schwebendes Prisma mit Linse
			b.zyl(tf(t, Vector3(0, o, 0), Vector3.ONE), 0.5, 0.35, 1.2 + 0.3 * stufe, 6, STEIN_HELL)
			var top := o + 1.2 + 0.3 * stufe
			var schwebe := 0.6 if stufe >= 3 else 0.0
			b.kristall(tf(t, Vector3(0, top + 0.3 + schwebe, 0), Vector3.ONE), 0.3, 0.9 + 0.2 * stufe, 0.5, 3, f, 2.2)
			if stufe >= 2:
				for i in 4 + 2 * (stufe - 2):
					var w := TAU * i / (4.0 + 2 * (stufe - 2))
					b.quader(tf(t, Vector3(cos(w) * 0.75, top + 0.6 + schwebe, sin(w) * 0.75), Vector3.ONE, Basis(Vector3.UP, -w) * Basis(Vector3.FORWARD, 0.4)), Vector3(0.05, 0.55, 0.35), Color(0.85, 0.9, 1.0), 1.0, 1.0)
			if stufe >= 3:
				b.zyl(tf(t, Vector3(0, top + 2.4, 0), Vector3.ONE), 0.35, 0.35, 0.05, 10, hell, 4.0, 1.0)
		"blitz":
			# Spulenturm: Kupferspulen, Stufe 3 drei Zinken mit schwebender Kugel
			b.zyl(tf(t, Vector3(0, o, 0), Vector3.ONE), 0.55, 0.45, 0.5, 8, EISEN, 0.0, 0.5)
			var hs := 1.2 + 0.5 * stufe
			b.zyl(tf(t, Vector3(0, o + 0.5, 0), Vector3.ONE), 0.18, 0.14, hs, 6, KUPFER, 0.0, 0.7)
			for k in 2 + stufe:
				b.zyl(tf(t, Vector3(0, o + 0.7 + k * (hs - 0.3) / (2 + stufe), 0), Vector3.ONE), 0.42 - k * 0.04, 0.42 - k * 0.04, 0.12, 10, KUPFER.darkened(0.2), 0.0, 0.8)
			var spitze := o + 0.5 + hs
			if stufe >= 3:
				for i in 3:
					var w := TAU * i / 3.0
					b.glied(t * Vector3(0, spitze - 0.3, 0), t * Vector3(cos(w) * 0.6, spitze + 0.6, sin(w) * 0.6), 0.06, 0.03, KUPFER, 4)
					b.kristall(tf(t, Vector3(cos(w) * 0.6, spitze + 0.6, sin(w) * 0.6), Vector3.ONE * 0.6), 0.12, 0.15, 0.2, 4, f, 3.0)
				b.kugel(tf(t, Vector3(0, spitze + 1.1, 0), Vector3.ONE * 0.32), hell, 3, 8, 5.0)
			else:
				b.kristall(tf(t, Vector3(0, spitze, 0), Vector3.ONE), 0.2 + 0.05 * stufe, 0.3, 0.4, 5, f, 3.0)
		"gift":
			# Giftkelch: Steinschale, Stufe 2 gruener Tuempel mit Blasen, Stufe 3 offene Kristallbluete
			b.zyl(tf(t, Vector3(0, o, 0), Vector3.ONE), 0.35, 0.3, 0.6, 6, STEIN)
			var sr := 0.6 + 0.12 * stufe
			b.zyl(tf(t, Vector3(0, o + 0.6, 0), Vector3.ONE), 0.35, sr, 0.45, 8, Color(0.35, 0.3, 0.25))
			b.zyl(tf(t, Vector3(0, o + 0.98, 0), Vector3.ONE), sr * 0.9, sr * 0.9, 0.04, 10, f, 2.0)
			if stufe == 1:
				b.kristall(tf(t, Vector3(0, o + 1.0, 0), Vector3.ONE), 0.15, 0.3, 0.3, 5, f, 2.0)
			if stufe >= 2:
				for i in 5:
					var w := TAU * i / 5.0
					b.kugel(tf(t, Vector3(cos(w) * 0.35, o + 1.1 + 0.1 * (i % 2), sin(w) * 0.35), Vector3.ONE * 0.1), hell, 2, 5, 3.0)
			if stufe >= 3:
				for i in 6:
					var w := TAU * i / 6.0
					b.kristall(tf(t, Vector3(cos(w) * 0.4, o + 1.05, sin(w) * 0.4), Vector3.ONE, Basis(Vector3(sin(w), 0, -cos(w)), 0.8)), 0.13, 0.6, 0.35, 4, f.lerp(hell, 0.3), 1.8)
				b.kugel(tf(t, Vector3(0, o + 2.0, 0), Vector3(0.3, 0.3, 0.3)), f, 3, 7, 3.0)
		"eis":
			# Eisturm: Stufe 1 Splitterbuendel, Stufe 2 Eisspitze mit Stern, Stufe 3 Eissaeule mit schwebendem Ring
			var n := 5 + 2 * stufe
			for i in n:
				var w := TAU * i / n
				var neig := 0.25 + 0.1 * (i % 3)
				b.kristall(tf(t, Vector3(cos(w) * 0.3, o, sin(w) * 0.3), Vector3.ONE, Basis(Vector3(sin(w), 0, -cos(w)), neig)), 0.13, 0.5 + 0.25 * stufe * float(i % 2 + 1) * 0.5, 0.3, 4, f.lerp(hell, float(i % 2) * 0.5), 1.0)
			if stufe >= 2:
				b.kristall(tf(t, Vector3(0, o, 0), Vector3.ONE), 0.25, 1.0 + 0.6 * stufe, 0.6, 6, hell, 1.4)
				var sh := o + 1.6 + 0.6 * stufe
				for i in 6:
					var w := TAU * i / 6.0
					b.quader(tf(t, Vector3(cos(w) * 0.35, sh, sin(w) * 0.35), Vector3.ONE, Basis(Vector3.UP, -w)), Vector3(0.6, 0.06, 0.1), hell, 2.0, 1.0)
			if stufe >= 3:
				for i in 12:
					var w := TAU * i / 12.0
					b.kristall(tf(t, Vector3(cos(w) * 0.95, o + 2.6, sin(w) * 0.95), Vector3.ONE * 0.5, Basis(Vector3(cos(w), 0, sin(w)), PI / 2)), 0.12, 0.2, 0.25, 4, f, 2.5)
		"feuer":
			# Glutturm: Stufe 1 Feuerschale, Stufe 2 Schale auf Saeule mit Hoernern, Stufe 3 kleiner Vulkan
			if stufe < 3:
				var hsaeule := 0.3 + 0.9 * (stufe - 1)
				b.zyl(tf(t, Vector3(0, o, 0), Vector3.ONE), 0.5, 0.4, hsaeule + 0.3, 6, Color(0.22, 0.18, 0.17))
				var top := o + hsaeule + 0.3
				b.zyl(tf(t, Vector3(0, top, 0), Vector3.ONE), 0.35, 0.8, 0.45, 8, EISEN)
				b.kugel(tf(t, Vector3(0, top + 0.45, 0), Vector3(0.65, 0.25, 0.65)), Color(1.0, 0.5, 0.1), 2, 7, 4.0)
				for i in 4:
					var w := TAU * i / 4.0 + 0.4
					b.kristall(tf(t, Vector3(cos(w) * 0.35, top + 0.45, sin(w) * 0.35), Vector3.ONE, Basis(Vector3(sin(w), 0, -cos(w)), 0.3)), 0.1, 0.3, 0.25, 4, hell, 3.0)
				if stufe == 2:
					for s in [-1.0, 1.0]:
						b.glied(t * Vector3(0.7 * s, top + 0.3, 0), t * Vector3(1.1 * s, top + 1.2, 0.2), 0.12, 0.0, Color(0.2, 0.15, 0.14), 5)
			else:
				b.zyl(tf(t, Vector3(0, o, 0), Vector3.ONE), 1.0, 0.45, 2.0, 8, Color(0.2, 0.15, 0.14))
				b.zyl(tf(t, Vector3(0, o + 1.95, 0), Vector3.ONE), 0.42, 0.42, 0.08, 8, Color(1.0, 0.45, 0.08), 5.0)
				for i in 4:
					var w := TAU * i / 4.0
					b.glied(t * Vector3(cos(w) * 0.42, o + 1.95, sin(w) * 0.42), t * Vector3(cos(w) * 0.95, o + 0.15, sin(w) * 0.95), 0.08, 0.1, Color(1.0, 0.45, 0.08), 4, 3.0)
				b.kugel(tf(t, Vector3(0, o + 2.6, 0), Vector3.ONE * 0.35), hell, 3, 7, 5.0)
		"minen":
			# Splitterwerfer (neu, AE-8): Bernstein-Druse, die Splitter-Minen abstoesst.
			# I: Steinschale mit kleiner Druse, 2 schwebende Minen
			# II: Druse auf Sockel, zwei Steinkrallen halten sie, Ring aus 4 Minen
			# III: Druse schwebt in einem goldenen Ring, Sternkranz aus 6 Splittern, 6 Minen kreisen
			var gold := Color(0.86, 0.66, 0.26)
			f = Color(0.95, 0.48, 0.08)   # tiefer Bernstein
			var bh := o + (0.0 if stufe == 1 else 0.55 * (stufe - 1))
			if stufe >= 2:
				b.zyl(tf(t, Vector3(0, o, 0), Vector3.ONE), 0.55, 0.42, bh - o, 8, STEIN_HELL, 0.0, 0.0, true, STEIN)
				b.zyl(tf(t, Vector3(0, bh - 0.12, 0), Vector3.ONE), 0.47, 0.47, 0.1, 8, gold, 0.0, 0.8)
			# Schale
			b.zyl(tf(t, Vector3(0, bh, 0), Vector3.ONE), 0.45, 0.85, 0.35, 8, STEIN.darkened(0.05), 0.0, 0.0, true, STEIN.darkened(0.3))
			var dm := Vector3(0, bh + 0.3 + (0.9 if stufe >= 3 else 0.0), 0)
			# Druse: Buendel schraeger Kristalle, Mitte gross
			var n := 3 + 2 * stufe
			b.kristall(tf(t, dm, Vector3.ONE), 0.26 + 0.04 * stufe, 0.4 + 0.15 * stufe, 0.4, 6, f, 0.6, 1.0, 0.3)
			for i in n:
				var w := TAU * i / n + 0.4
				var neig := Basis(Vector3(sin(w), 0, -cos(w)), 0.55 + 0.1 * (i % 2))
				var gr := 0.55 + 0.25 * float((i * 7) % 3) / 2.0
				b.kristall(tf(t, dm + Vector3(cos(w) * 0.22, 0.0, sin(w) * 0.22), Vector3.ONE * gr, neig), 0.13, 0.35 + 0.1 * stufe, 0.3, 5, f.lerp(Color(0.85, 0.35, 0.08), 0.35 * float(i % 2)), 0.7, 1.0, 0.15)
			if stufe == 2:
				# zwei Steinkrallen greifen um die Druse
				for sgn: float in [-1.0, 1.0]:
					var k0 := t * Vector3(0.75 * sgn, bh + 0.1, 0)
					var k1 := t * Vector3(1.0 * sgn, bh + 1.0, 0.1)
					var k2 := t * Vector3(0.55 * sgn, bh + 1.65, 0.0)
					b.glied(k0, k1, 0.16, 0.12, STEIN_HELL, 5)
					b.glied(k1, k2, 0.12, 0.0, STEIN_HELL, 5)
			if stufe >= 3:
				# goldener Ring (schraeg) um die schwebende Druse und Sternkranz aus Splittern
				var rb := Basis(Vector3.RIGHT, 0.35)
				for i in 14:
					var w := TAU * i / 14.0
					b.quader(tf(t, dm + Vector3(0, 0.45, 0) + rb * Vector3(cos(w) * 1.05, 0, sin(w) * 1.05), Vector3.ONE, rb * Basis(Vector3.UP, -w)), Vector3(0.09, 0.09, 0.5), gold, 0.3, 0.9)
				for i in 6:
					var w := TAU * i / 6.0
					var aus := Vector3(cos(w), 0.15, sin(w)).normalized()
					var bas := Basis(Quaternion(Vector3.UP, aus))
					b.kristall(tf(t, dm + Vector3(0, 0.45, 0) + aus * 0.55, Vector3.ONE, bas), 0.08, 0.25, 0.45, 4, f, 1.2, 1.0, 0.05)
				# Stuetzen vom Sockel zum Ring
				for i in 3:
					var w := TAU * i / 3.0 + 0.5
					b.glied(t * Vector3(cos(w) * 0.6, bh + 0.2, sin(w) * 0.6), t * (dm + Vector3(0, 0.45, 0) + rb * Vector3(cos(w) * 1.0, 0, sin(w) * 1.0)), 0.06, 0.05, gold, 4)
			# schwebende Splitter-Minen (Doppelspitzen mit Glut)
			var minen: int = [2, 4, 6][stufe - 1]
			var mr: float = [0.85, 1.15, 1.5][stufe - 1]
			var mh: float = [1.1, 1.5, 1.9][stufe - 1]
			for i in minen:
				var w := TAU * i / minen + 0.3
				var mp := Vector3(cos(w) * mr, bh + mh + 0.2 * sin(w * 2.0), sin(w) * mr)
				b.kristall(tf(t, mp, Vector3.ONE, Basis(Vector3(1, 0, 1).normalized(), w)), 0.16, 0.06, 0.26, 4, Color(0.95, 0.45, 0.1), 1.0, 1.0, 0.26)
				b.kugel(tf(t, mp + Vector3(0, 0.03, 0), Vector3.ONE * 0.07), hell, 2, 5, 4.0)

static func _wachturm(b: Bau, t: Transform3D, art: String, stufe: int) -> void:
	var holz := HOLZ
	# Fundament: Steinsockel eckig
	b.quader(tf(t, Vector3(0, 0.2, 0), Vector3.ONE), Vector3(2.0, 0.4, 2.0), STEIN.darkened(0.1))
	var h := 1.0 + 0.6 * stufe if art != "wache" else 2.0 + 0.9 * stufe
	var breit := 1.4 if art != "wache" else 0.9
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
			b.glied(unten, oben, 0.09, 0.08, holz, 5)
			var w2 := w + PI / 2
			b.glied(unten, t * Vector3(cos(w2) * breit * 0.5, 0.4 + h * 0.6, sin(w2) * breit * 0.5), 0.04, 0.04, holz.darkened(0.15), 4)
		b.quader(tf(t, Vector3(0, 0.4 + h, 0), Vector3.ONE), Vector3(breit * 1.1, 0.15, breit * 1.1), holz.lightened(0.1))
		for s in [-1.0, 1.0]:
			b.quader(tf(t, Vector3(0, 0.4 + h + 0.3, breit * 0.55 * s), Vector3.ONE), Vector3(breit * 1.1, 0.4, 0.07), holz)
			b.quader(tf(t, Vector3(breit * 0.55 * s, 0.4 + h + 0.3, 0), Vector3.ONE), Vector3(0.07, 0.4, breit * 1.1), holz)
	var top := 0.4 + h + 0.1
	match art:
		"kanone":
			var rohre := 2 if stufe >= 3 else 1
			for r in rohre:
				var x := 0.0 if rohre == 1 else (-0.28 if r == 0 else 0.28)
				var dick := 0.16 + 0.05 * stufe
				b.zyl(tf(t, Vector3(x, top + 0.05, 0.1), Vector3.ONE), 0.3, 0.3, 0.3, 8, holz.darkened(0.2))
				b.glied(t * Vector3(x, top + 0.45, 0.4), t * Vector3(x, top + 0.65, -0.7 - 0.2 * stufe), dick, dick * 0.85, EISEN, 8)
				b.zyl(Transform3D(t.basis * Basis(Vector3.RIGHT, -PI / 2 + 0.18), t * Vector3(x, top + 0.66, -0.7 - 0.2 * stufe)), dick * 1.2, dick * 1.2, 0.1, 8, EISEN.darkened(0.3))
			if stufe >= 2:
				b.quader(tf(t, Vector3(0, top + 0.5, 0.15), Vector3.ONE), Vector3(0.9, 0.5, 0.08), Color(0.45, 0.45, 0.47), 0.0, 0.6)
			for k in stufe + 1:
				b.kugel(tf(t, Vector3(0.6, top + 0.12, 0.45 - k * 0.22), Vector3.ONE * 0.11), Color(0.1, 0.1, 0.1), 2, 5)
		"ballista":
			var boegen := 2 if stufe >= 3 else 1
			for k in boegen:
				var y := top + 0.5 + k * 0.45
				var sp := 0.7 + 0.2 * stufe
				b.glied(t * Vector3(0, y, 0.5), t * Vector3(0, y + 0.1, -0.9), 0.07, 0.06, holz.darkened(0.1), 5)
				for s in [-1.0, 1.0]:
					b.glied(t * Vector3(0, y + 0.1, -0.6), t * Vector3(sp * s, y + 0.05, -0.35), 0.05, 0.035, holz.darkened(0.3), 5)
					b.glied(t * Vector3(sp * s, y + 0.05, -0.35), t * Vector3(0, y + 0.1, 0.2), 0.012, 0.012, Color(0.9, 0.88, 0.8), 3)
				b.glied(t * Vector3(0, y + 0.18, 0.2), t * Vector3(0, y + 0.2, -1.1), 0.03, 0.02, Color(0.8, 0.8, 0.82), 4, 0.0)
			b.zyl(tf(t, Vector3(0, top, 0.1), Vector3.ONE), 0.2, 0.15, 0.5, 6, holz)
			if stufe >= 2:
				mensch(b, Transform3D(t.basis * Basis.from_scale(Vector3.ONE * 0.75), t * Vector3(0.45, top, 0.45)), Color(0.45, 0.35, 0.25), Color(0.3, 0.27, 0.2), Color(0.3, 0.2, 0.1))
		"bogen":
			var leute := stufe
			for k in leute:
				var w := -0.6 + k * 0.6
				var p := Vector3(sin(w) * 0.4, top, -0.2 + cos(w) * 0.1)
				var mt := Transform3D(t.basis * Basis(Vector3.UP, w) * Basis.from_scale(Vector3.ONE * 0.75), t * p)
				mensch(b, mt, [Color(0.25, 0.45, 0.22), Color(0.4, 0.3, 0.2), Color(0.3, 0.35, 0.5)][k], Color(0.3, 0.25, 0.2), Color(0.25, 0.15, 0.08))
				# Bogen als gebogene Linie vor der Figur
				var bm := mt * Vector3(0.35, 1.3, -0.35)
				b.glied(bm + mt.basis * Vector3(0, -0.4, 0.1), bm, 0.03, 0.03, holz.darkened(0.3), 4)
				b.glied(bm, bm + mt.basis * Vector3(0, 0.4, 0.1), 0.03, 0.03, holz.darkened(0.3), 4)
			if stufe >= 2:
				b.zyl(tf(t, Vector3(0, top + 1.5, 0), Vector3.ONE, Basis(Vector3.UP, PI / 4)), 1.2, 0.0, 0.7, 4, Color(0.3, 0.45, 0.25))
				for i in 4:
					var w2 := TAU * i / 4.0 + PI / 4
					b.glied(t * Vector3(cos(w2) * 0.65, top, sin(w2) * 0.65), t * Vector3(cos(w2) * 0.65, top + 1.5, sin(w2) * 0.65), 0.04, 0.04, holz, 4)
		"wache":
			mensch(b, Transform3D(t.basis * Basis.from_scale(Vector3.ONE * 0.7), t * Vector3(0, top, 0)), Color(0.6, 0.18, 0.18), Color(0.3, 0.25, 0.2), Color(0.25, 0.15, 0.08))
			b.zyl(tf(t, Vector3(0, top + 1.3, 0), Vector3.ONE, Basis(Vector3.UP, PI / 4)), 0.85, 0.0, 0.8, 4, Color(0.6, 0.18, 0.18))
			for i in 4:
				var w3 := TAU * i / 4.0 + PI / 4
				b.glied(t * Vector3(cos(w3) * 0.5, top, sin(w3) * 0.5), t * Vector3(cos(w3) * 0.5, top + 1.3, sin(w3) * 0.5), 0.04, 0.04, holz, 4)
			# Fahne
			b.glied(t * Vector3(0, top + 2.0, 0), t * Vector3(0, top + 3.0, 0), 0.03, 0.03, holz, 4)
			b.faecher([t * Vector3(0, top + 3.0, 0), t * Vector3(0.7, top + 2.85, 0.1), t * Vector3(0, top + 2.6, 0)], Color(1.0, 0.85, 0.35), 0.5)
			if stufe >= 2:
				b.kugel(tf(t, Vector3(0.45, top + 1.0, 0.3), Vector3(0.14, 0.18, 0.14)), Color(0.85, 0.65, 0.25), 3, 6, 0.0, 0.8)
			if stufe >= 3:
				b.zyl(tf(t, Vector3(-0.6, top - 0.1, -0.6), Vector3.ONE), 0.25, 0.32, 0.2, 6, EISEN)
				b.kugel(tf(t, Vector3(-0.6, top + 0.3, -0.6), Vector3(0.25, 0.35, 0.25)), Color(1.0, 0.55, 0.15), 3, 6, 5.0)

# ---------------- Wesen der Schatten-Welt (AE-20: mindestens 10 Gegnertypen) ----------------
# Blickrichtung lokal -Z, Boden y = 0. Jede Art hat eine eigene Koerperform, damit man sie am Umriss erkennt.
# Echsen-Familie (schatten, panzer, glut) kommt aus echse(); alle anderen sind eigene Formen.
const SCHATTEN_HAUT := Color(0.16, 0.12, 0.24)
# Feindfarbe (Nico, Nachtrag AE-20): Schleicher und Irrgeist lila/dunkelblau getoent; Gegenprobe setzt die alten Farben
const SCHLEICHER_HAUT := Color(0.36, 0.2, 0.78)
const STAHL_LILA := Color(0.24, 0.22, 0.46)   # Ahnen-Stahl, von der Schattenkraft dunkelblau verfaerbt
const IRRGEIST_MANTEL := Color(0.34, 0.24, 0.66)
static var alte_farben := false   # nur Gegenprobe der Farbpruefung: Schleicher blass gruen-weiss, Irrgeist fast weiss (Stand AEB-9)
const SCHATTEN_GLUT := Color(0.72, 0.3, 1.0)
const GEGNER_ARTEN := ["schatten", "panzer", "glut", "laeufer", "schwinge", "schwarm", "schleicher", "golem", "irrgeist", "netzweber", "brecher", "rostwaechter", "baumwandler"]

static func gegner(b: Bau, t: Transform3D, art: String, schritt := 0.0) -> void:
	match art:
		"schatten", "panzer", "glut":
			echse(b, t, art, schritt)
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

static func _augen(b: Bau, t: Transform3D, mitte: Vector3, abstand: float, gr: float, farbe: Color) -> void:
	for s in [-1.0, 1.0]:
		b.kugel(tf(t, mitte + Vector3(abstand * s, 0, 0), Vector3.ONE * gr), farbe, 2, 5, 6.0)

# Laeufer: zweibeinig, schlank, vorgebeugt, langer Schwanz zum Ausgleich (schnell)
static func _laeufer(b: Bau, t: Transform3D, schritt: float) -> void:
	var haut := Color(0.2, 0.15, 0.3)
	b.kugel(tf(t, Vector3(0, 1.05, 0.0), Vector3(0.26, 0.28, 0.55), Basis(Vector3.RIGHT, -0.25)), haut, 4, 7)
	b.glied(t * Vector3(0, 1.15, -0.4), t * Vector3(0, 1.55, -0.72), 0.14, 0.1, haut)
	b.kugel(tf(t, Vector3(0, 1.62, -0.88), Vector3(0.13, 0.12, 0.26)), haut.lightened(0.05), 3, 6)
	b.zyl(tf(t, Vector3(0, 1.72, -0.78), Vector3.ONE, Basis(Vector3.RIGHT, -0.9)), 0.05, 0.0, 0.3, 4, SCHATTEN_GLUT, 2.0)
	_augen(b, t, Vector3(0, 1.67, -0.98), 0.08, 0.035, SCHATTEN_GLUT)
	for s in [-1.0, 1.0]:
		var ph := schritt + (0.0 if s > 0 else PI)
		var huefte := t * Vector3(0.17 * s, 1.0, 0.1)
		var knie := t * Vector3(0.2 * s, 0.62, -0.18 + 0.15 * sin(ph))
		var ferse := t * Vector3(0.2 * s, 0.25, 0.12 + 0.1 * sin(ph))
		var fuss := t * Vector3(0.2 * s, 0.03, -0.12 + 0.22 * sin(ph))
		b.glied(huefte, knie, 0.11, 0.07, haut)
		b.glied(knie, ferse, 0.07, 0.05, haut)
		b.glied(ferse, fuss, 0.05, 0.04, haut)
		# kleine Greifarme
		b.glied(t * Vector3(0.14 * s, 1.15, -0.35), t * Vector3(0.18 * s, 0.9, -0.5), 0.04, 0.03, haut)
	var p := t * Vector3(0, 1.05, 0.5)
	var r := 0.13
	for i in 4:
		var q := t * Vector3(0.12 * sin(schritt + i), 1.05 + 0.05 * i, 0.5 + 0.42 * (i + 1))
		b.glied(p, q, r, r * 0.65, haut)
		p = q; r *= 0.65
	for i in 4:
		b.zyl(tf(t, Vector3(0, 1.3 - i * 0.03, -0.2 + i * 0.22), Vector3.ONE, Basis(Vector3.RIGHT, 0.6)), 0.05, 0.0, 0.2, 4, SCHATTEN_GLUT, 2.0)

# Schwinge: Flieger mit grossen Flughaeuten, haengt in der Luft ueber dem Weg
static func _schwinge(b: Bau, t: Transform3D, schritt: float) -> void:
	var haut := Color(0.2, 0.13, 0.3)
	var hh := 0.15 * sin(schritt)   # Hoehe ueber dem Weg setzt echse_auf (+2,4)
	b.kugel(tf(t, Vector3(0, hh, 0), Vector3(0.22, 0.2, 0.5)), haut, 3, 6)
	b.kugel(tf(t, Vector3(0, hh + 0.05, -0.52), Vector3(0.15, 0.13, 0.2)), haut.lightened(0.05), 3, 6)
	for s in [-1.0, 1.0]:
		# spitze Ohren
		b.zyl(tf(t, Vector3(0.09 * s, hh + 0.14, -0.55), Vector3.ONE, Basis(Vector3.FORWARD, -0.35 * s)), 0.05, 0.0, 0.22, 3, haut)
		var schlag := 0.8 * sin(schritt * 2.0)
		var sh := t * Vector3(0.15 * s, hh + 0.08, -0.15)
		var ell := t * Vector3(0.9 * s, hh + 0.45 + schlag, -0.25)
		var spitze := t * Vector3(2.0 * s, hh + 0.2 + schlag * 1.6, 0.05)
		b.glied(sh, ell, 0.05, 0.035, haut)
		b.glied(ell, spitze, 0.035, 0.02, haut)
		var f1 := t * Vector3(1.7 * s, hh - 0.1 + schlag, 0.55)
		var f2 := t * Vector3(1.0 * s, hh - 0.15 + schlag * 0.5, 0.75)
		b.glied(ell, f1, 0.025, 0.015, haut)
		b.glied(ell, f2, 0.025, 0.015, haut)
		b.faecher([ell, spitze, f1, f2, t * Vector3(0.2 * s, hh - 0.05, 0.35), sh], Color(0.38, 0.2, 0.52), 0.5)
	_augen(b, t, Vector3(0, hh + 0.08, -0.7), 0.06, 0.035, SCHATTEN_GLUT)
	b.glied(t * Vector3(0, hh, 0.45), t * Vector3(0, hh - 0.3, 1.4), 0.06, 0.01, haut)

# Schwarm: viele kleine Flatterwesen in einer lockeren Wolke
static func _schwarm(b: Bau, t: Transform3D, schritt: float) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = 17
	for i in 16:
		var p := Vector3(rng.randf_range(-0.9, 0.9), 1.3 + rng.randf_range(-0.6, 0.6), rng.randf_range(-0.9, 0.9))
		var w := rng.randf() * TAU
		var tt := Transform3D(t.basis * Basis(Vector3.UP, w) * Basis.from_scale(Vector3.ONE * rng.randf_range(1.1, 1.5)), t * p)
		b.kugel(tf(tt, Vector3.ZERO, Vector3(0.08, 0.07, 0.11)), Color(0.18, 0.12, 0.26), 2, 5)
		var schlag := 0.5 * sin(schritt * 3.0 + i)
		for s in [-1.0, 1.0]:
			b.faecher([tt * Vector3(0.04 * s, 0, 0), tt * Vector3(0.26 * s, 0.1 + schlag * 0.2, -0.05), tt * Vector3(0.22 * s, 0.02, 0.12)], Color(0.42, 0.22, 0.6), 0.8)
		b.kugel(tf(tt, Vector3(0, 0.02, -0.1), Vector3.ONE * 0.03), SCHATTEN_GLUT, 2, 4, 6.0)

# Schleicher: halbdurchsichtige Schlange mit Haube, kaum zu sehen
static func _schleicher(b: Bau, t: Transform3D, schritt: float) -> void:
	var haut := Color(0.55, 1.0, 0.75) if alte_farben else SCHLEICHER_HAUT
	var vorher := t * Vector3(0.0, 0.18, 1.6)
	for i in 10:
		var z := 1.6 - i * 0.3
		var q := t * Vector3(0.28 * sin(schritt + i * 0.8), 0.18 + (0.0 if i < 7 else (i - 6) * 0.17), z)
		b.glied(vorher, q, 0.11 + i * 0.016, 0.11 + (i + 1) * 0.016, haut)
		vorher = q
	var kopf := Transform3D(t.basis, vorher)
	b.kugel(tf(kopf, Vector3(0, 0.08, -0.15), Vector3(0.18, 0.1, 0.25)), haut, 3, 6)
	for s in [-1.0, 1.0]:
		b.faecher([kopf * Vector3(0, 0.05, 0.05), kopf * Vector3(0.38 * s, 0.25, 0.1), kopf * Vector3(0.32 * s, -0.15, 0.2)], haut.darkened(0.15), 0.3)
	_augen(b, kopf, Vector3(0, 0.15, -0.3), 0.08, 0.035, SCHATTEN_GLUT)

# Runen-Golem: Steinwesen, langsam und zaeh, leuchtende Runen
static func _golem(b: Bau, t: Transform3D, schritt: float) -> void:
	var stein := Color(0.27, 0.26, 0.4)
	var rune := SCHATTEN_GLUT
	b.quader(tf(t, Vector3(0, 1.55, 0), Vector3.ONE, Basis(Vector3.RIGHT, 0.15)), Vector3(1.3, 1.1, 0.8), stein)
	b.quader(tf(t, Vector3(0, 0.85, 0.05), Vector3.ONE), Vector3(0.9, 0.5, 0.6), stein.darkened(0.1))
	b.quader(tf(t, Vector3(0, 2.25, -0.25), Vector3.ONE, Basis(Vector3.RIGHT, 0.2)), Vector3(0.5, 0.42, 0.45), stein.lightened(0.05))
	_augen(b, t, Vector3(0, 2.28, -0.5), 0.12, 0.05, rune)
	for s in [-1.0, 1.0]:
		var ph := schritt + (0.0 if s > 0 else PI)
		# Schultern und lange Arme bis fast zum Boden
		b.quader(tf(t, Vector3(0.85 * s, 1.95, -0.05), Vector3.ONE, Basis(Vector3.FORWARD, 0.3 * s)), Vector3(0.55, 0.45, 0.55), stein.lightened(0.08))
		b.glied(t * Vector3(0.9 * s, 1.8, -0.05), t * Vector3(1.0 * s, 1.0, -0.3 + 0.15 * sin(ph)), 0.24, 0.2, stein)
		b.quader(tf(t, Vector3(1.02 * s, 0.6, -0.35 + 0.15 * sin(ph)), Vector3.ONE), Vector3(0.48, 0.55, 0.48), stein.darkened(0.05))
		# kurze Saeulenbeine
		b.quader(tf(t, Vector3(0.3 * s, 0.32, 0.1 - 0.12 * sin(ph)), Vector3.ONE), Vector3(0.38, 0.64, 0.42), stein.darkened(0.12))
	# Runen auf der Brust
	for i in 3:
		b.quader(tf(t, Vector3(-0.3 + i * 0.3, 1.6, -0.43), Vector3.ONE, Basis(Vector3.RIGHT, 0.15)), Vector3(0.08, 0.38 - i * 0.08, 0.02), rune, 4.0)

# Irrgeist: schwebender Lichtfresser ohne Beine, ausgefranster Saum
static func _irrgeist(b: Bau, t: Transform3D, schritt: float) -> void:
	var hh := 0.5 + 0.12 * sin(schritt)
	var mantel := Color(0.62, 0.55, 0.85) if alte_farben else IRRGEIST_MANTEL
	b.zyl(tf(t, Vector3(0, hh, 0), Vector3.ONE), 0.55, 0.22, 1.4, 7, mantel, 1.2, 0.0, false)
	b.kugel(tf(t, Vector3(0, hh + 1.55, -0.05), Vector3(0.32, 0.36, 0.32)), mantel, 3, 6, 1.0)
	b.kugel(tf(t, Vector3(0, hh + 1.5, -0.22), Vector3(0.22, 0.22, 0.14)), Color(0.04, 0.02, 0.08), 3, 6)
	_augen(b, t, Vector3(0, hh + 1.55, -0.33), 0.08, 0.04, Color(0.85, 0.95, 1.0))
	# ausgefranster Saum
	for i in 8:
		var w := i * TAU / 8.0
		var a := t * Vector3(0.55 * cos(w), hh, 0.55 * sin(w))
		var c := t * Vector3(0.55 * cos(w + TAU / 8.0), hh, 0.55 * sin(w + TAU / 8.0))
		var m := t * Vector3(0.5 * cos(w + TAU / 16.0), hh - 0.35 - 0.1 * sin(schritt + i), 0.5 * sin(w + TAU / 16.0))
		b.dreieck(a, m, c, mantel.darkened(0.2), 0.8)
	# lange duenne Arme
	for s in [-1.0, 1.0]:
		b.glied(t * Vector3(0.25 * s, hh + 1.2, -0.1), t * Vector3(0.75 * s, hh + 0.6, -0.45), 0.06, 0.02, mantel, 4, 1.0)

# Netzweber: Spinne mit grossem Hinterleib, acht Beinen und vielen Augen
static func _netzweber(b: Bau, t: Transform3D, schritt: float) -> void:
	var haut := Color(0.2, 0.12, 0.4)
	b.kugel(tf(t, Vector3(0, 0.75, 0.45), Vector3(0.55, 0.45, 0.65)), haut, 4, 7)
	for i in 3:
		b.quader(tf(t, Vector3(0, 1.17 - i * 0.04, 0.2 + i * 0.25), Vector3.ONE, Basis(Vector3.RIGHT, 0.25)), Vector3(0.5 - i * 0.1, 0.03, 0.08), SCHATTEN_GLUT, 3.0)
	b.kugel(tf(t, Vector3(0, 0.6, -0.35), Vector3(0.32, 0.25, 0.35)), haut.lightened(0.05), 3, 6)
	for k in 4:
		_augen(b, t, Vector3(0, 0.72 + (k % 2) * 0.07, -0.63 + k * 0.02), 0.05 + k * 0.04, 0.03, SCHATTEN_GLUT)
	for s in [-1.0, 1.0]:
		for k in 4:
			var z := -0.55 + k * 0.22
			var ph := schritt + k * 1.1 + (0.0 if s > 0 else PI)
			var ansatz := t * Vector3(0.22 * s, 0.6, z * 0.5 - 0.2)
			var knie := t * Vector3((0.85 + 0.05 * k) * s, 1.05 + 0.08 * sin(ph), z * 1.3 - 0.2)
			var fuss := t * Vector3((1.25 + 0.05 * k) * s, 0.03, z * 1.7 - 0.2 + 0.12 * cos(ph))
			b.glied(ansatz, knie, 0.06, 0.045, haut)
			b.glied(knie, fuss, 0.045, 0.02, haut)
	# Spinnfaden hinten
	b.glied(t * Vector3(0, 0.6, 1.05), t * Vector3(0, 0.05, 1.7), 0.02, 0.01, Color(0.85, 0.8, 0.95), 4, 1.5)

# Brecher: Rammbock-Bestie, massig, Hornplatte vorn, stuermt
static func _brecher(b: Bau, t: Transform3D, schritt: float) -> void:
	var haut := Color(0.22, 0.14, 0.32)
	b.kugel(tf(t, Vector3(0, 1.0, 0.1), Vector3(0.75, 0.62, 1.0)), haut, 4, 7)
	b.kugel(tf(t, Vector3(0, 0.95, -0.85), Vector3(0.45, 0.42, 0.45)), haut.lightened(0.04), 3, 6)
	# Hornplatte (Rammbock) und zwei Hoerner
	b.quader(tf(t, Vector3(0, 1.05, -1.22), Vector3.ONE, Basis(Vector3.RIGHT, -0.25)), Vector3(0.75, 0.55, 0.16), Color(0.4, 0.36, 0.55))
	for s in [-1.0, 1.0]:
		b.zyl(tf(t, Vector3(0.28 * s, 1.15, -1.25), Vector3.ONE, Basis(Vector3.RIGHT, -1.2) * Basis(Vector3.FORWARD, -0.4 * s)), 0.1, 0.0, 0.55, 5, Color(0.62, 0.58, 0.78))
	_augen(b, t, Vector3(0, 1.05, -1.12), 0.26, 0.045, SCHATTEN_GLUT)
	# Rueckenplatten
	for i in 4:
		b.quader(tf(t, Vector3(0, 1.58 - i * 0.04, -0.4 + i * 0.35), Vector3.ONE, Basis(Vector3.RIGHT, -0.3)), Vector3(0.5, 0.1, 0.3), Color(0.3, 0.2, 0.42))
	for s in [-1.0, 1.0]:
		for vorn in [true, false]:
			var z := -0.45 if vorn else 0.6
			var ph := schritt + (0.0 if (vorn == (s > 0)) else PI)
			b.glied(t * Vector3(0.45 * s, 0.8, z), t * Vector3(0.5 * s, 0.05, z - 0.2 * cos(ph)), 0.2, 0.16, haut)
	b.glied(t * Vector3(0, 1.0, 1.05), t * Vector3(0, 0.7, 1.45), 0.1, 0.03, haut)

# Rost-Waechter: von Schatten besessene Maschine der Ahnen, vier mechanische Beine, ein Linsenauge
static func _rostwaechter(b: Bau, t: Transform3D, schritt: float) -> void:
	var rost := Color(0.2, 0.2, 0.36)
	var kupfer := Color(0.5, 0.36, 0.42)
	b.quader(tf(t, Vector3(0, 1.35, 0), Vector3.ONE), Vector3(1.0, 0.7, 1.2), rost)
	b.quader(tf(t, Vector3(0, 1.78, 0.1), Vector3.ONE), Vector3(0.75, 0.18, 0.9), kupfer.darkened(0.2))
	b.zyl(tf(t, Vector3(0, 1.35, -0.6), Vector3.ONE, Basis(Vector3.RIGHT, -PI / 2)), 0.28, 0.28, 0.12, 8, STAHL_LILA)
	b.zyl(tf(t, Vector3(0, 1.35, -0.7), Vector3.ONE, Basis(Vector3.RIGHT, -PI / 2)), 0.17, 0.17, 0.05, 8, SCHATTEN_GLUT, 5.0)
	# Antennen
	for s in [-1.0, 1.0]:
		b.glied(t * Vector3(0.3 * s, 1.85, 0.3), t * Vector3(0.45 * s, 2.5, 0.55), 0.03, 0.02, STAHL_LILA)
		b.kugel(tf(t, Vector3(0.45 * s, 2.52, 0.55), Vector3.ONE * 0.06), SCHATTEN_GLUT, 2, 4, 4.0)
	for s in [-1.0, 1.0]:
		for vorn in [true, false]:
			var z := -0.45 if vorn else 0.45
			var ph := schritt + (0.0 if (vorn == (s > 0)) else PI)
			var gelenk := t * Vector3(0.5 * s, 1.2, z)
			var knie := t * Vector3(0.95 * s, 1.1 + 0.1 * sin(ph), z * 1.3)
			var fuss := t * Vector3(1.0 * s, 0.05, z * 1.4 - 0.15 * cos(ph))
			b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3.ONE * 0.12), gelenk), STAHL_LILA, 2, 5)
			b.glied(gelenk, knie, 0.08, 0.07, rost.darkened(0.1))
			b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3.ONE * 0.1), knie), kupfer, 2, 5)
			b.glied(knie, fuss, 0.07, 0.05, STAHL_LILA)

# Baumwandler: von der Dunkelheit verseuchter Baum, geht auf Wurzelbeinen, Aeste als Arme (Nico: "wandelnde Baeume")
static func _baumwandler(b: Bau, t: Transform3D, schritt: float) -> void:
	var borke := Color(0.2, 0.17, 0.32)
	var laub := Color(0.24, 0.2, 0.5)
	# Stamm leicht verdreht und gebeugt
	b.glied(t * Vector3(0, 0.7, 0.05), t * Vector3(0.05, 2.0, -0.1), 0.42, 0.32, borke, 6)
	b.glied(t * Vector3(0.05, 2.0, -0.1), t * Vector3(-0.1, 2.9, -0.25), 0.32, 0.2, borke, 6)
	# Gesicht im Stamm
	_augen(b, t, Vector3(0, 2.15, -0.45), 0.14, 0.06, SCHATTEN_GLUT)
	b.quader(tf(t, Vector3(0, 1.8, -0.42), Vector3.ONE), Vector3(0.3, 0.07, 0.05), SCHATTEN_GLUT, 3.0)
	# Krone aus wenigen dunklen Ballen
	var krone := [Vector3(-0.1, 3.3, -0.2), Vector3(0.55, 3.0, 0.1), Vector3(-0.6, 3.05, 0.15), Vector3(0.1, 3.05, 0.5)]
	for i in krone.size():
		b.kugel(tf(t, krone[i], Vector3(0.62, 0.48, 0.6) * (1.0 - 0.1 * i)), laub.lightened(0.04 * i), 3, 6)
	# Ast-Arme mit Krallen
	for s in [-1.0, 1.0]:
		var ph := schritt + (0.0 if s > 0 else PI)
		var schulter := t * Vector3(0.25 * s, 2.3, -0.1)
		var ell := t * Vector3(0.95 * s, 1.95 + 0.1 * sin(ph), -0.3)
		var hand := t * Vector3(1.15 * s, 1.2, -0.55 + 0.1 * sin(ph))
		b.glied(schulter, ell, 0.12, 0.08, borke)
		b.glied(ell, hand, 0.08, 0.05, borke)
		for k in 3:
			b.glied(hand, hand + t.basis * Vector3((0.1 * k - 0.1) * s, -0.35, -0.12), 0.04, 0.01, borke, 4)
	# Wurzelbeine: drei je Seite, gespreizt
	for s in [-1.0, 1.0]:
		var ph := schritt + (0.0 if s > 0 else PI)
		for k in 3:
			var w := (-0.6 + 0.6 * k)
			var a := t * Vector3(0.2 * s, 0.75, 0.05)
			var m := t * Vector3((0.55 + 0.1 * k) * s, 0.45, w * 0.6 + 0.12 * sin(ph))
			var e := t * Vector3((0.75 + 0.15 * k) * s, 0.02, w + 0.2 * sin(ph))
			b.glied(a, m, 0.14, 0.09, borke)
			b.glied(m, e, 0.09, 0.03, borke)
	# Risse mit Feindglut im Stamm
	for i in 3:
		b.quader(tf(t, Vector3(0.12 * (i - 1), 1.1 + i * 0.25, -0.38 + 0.02 * i), Vector3.ONE, Basis(Vector3.FORWARD, 0.3 * (i - 1))), Vector3(0.04, 0.3, 0.03), SCHATTEN_GLUT, 3.0)


# ================= AEB-10a: Vorschlaege fuer die zwei neuen Tiere (Nico Nachtrag 2 zu AE-23) =================
# Platz "gepanzert" (statt Panzer-Echse): Panzer-Kaefer, Stein-Schildkroete, Schild-Krabbe.
# Platz "Feuer" (statt Glut-Echse): Glut-Kroete, Asche-Hirsch, Lava-Schnecke.
# Alle in Feindfarbe; das Feuer ist Schattenglut: kleine orange Kerne, der Koerper bleibt lila/dunkelblau.
const PANZER_PLATTE := Color(0.26, 0.24, 0.5)
const PANZER_HAUT := Color(0.18, 0.15, 0.34)
const GLUT_HAUT := Color(0.26, 0.14, 0.44)
const GLUT_KERN := Color(1.0, 0.45, 0.12)

static func _beinpaar(b: Bau, t: Transform3D, z: float, y: float, breite: float, weite: float, dicke: float, ph: float, farbe: Color) -> void:
	for s in [-1.0, 1.0]:
		var p2 := ph + (0.0 if s > 0 else PI)
		var an := t * Vector3(breite * s, y, z)
		var knie := t * Vector3((breite + weite * 0.6) * s, y + 0.25 + 0.08 * sin(p2), z - 0.1 * cos(p2))
		var fuss := t * Vector3((breite + weite) * s, 0.03, z - 0.2 * cos(p2))
		b.glied(an, knie, dicke, dicke * 0.8, farbe, 4)
		b.glied(knie, fuss, dicke * 0.8, dicke * 0.4, farbe, 4)

# 1a Panzer-Kaefer: gewoelbte Deckfluegel, Kopfhorn, Zangen, sechs Beine
static func _panzerkaefer(b: Bau, t: Transform3D, schritt: float) -> void:
	for s in [-1.0, 1.0]:
		b.kugel(tf(t, Vector3(0.27 * s, 0.78, 0.25), Vector3(0.36, 0.42, 0.95), Basis(Vector3.FORWARD, 0.12 * s)), PANZER_PLATTE, 4, 7, 0.0, 0.6)
	b.quader(tf(t, Vector3(0, 1.16, 0.25), Vector3.ONE), Vector3(0.04, 0.06, 1.5), SCHATTEN_GLUT, 3.0)
	b.kugel(tf(t, Vector3(0, 0.72, -0.72), Vector3(0.45, 0.32, 0.3)), PANZER_HAUT, 3, 6)
	b.kugel(tf(t, Vector3(0, 0.62, -1.02), Vector3(0.3, 0.24, 0.24)), PANZER_HAUT.lightened(0.05), 3, 6)
	b.zyl(tf(t, Vector3(0, 0.75, -1.15), Vector3.ONE, Basis(Vector3.RIGHT, -0.9)), 0.1, 0.0, 0.75, 5, PANZER_PLATTE.lightened(0.1))
	for s in [-1.0, 1.0]:
		b.glied(t * Vector3(0.15 * s, 0.5, -1.18), t * Vector3(0.05 * s, 0.42, -1.48), 0.06, 0.02, PANZER_PLATTE)
	_augen(b, t, Vector3(0, 0.7, -1.2), 0.18, 0.05, SCHATTEN_GLUT)
	for i in 3:
		_beinpaar(b, t, -0.55 + i * 0.45, 0.55, 0.35, 0.55, 0.07, schritt + i * 2.1, PANZER_HAUT)

# 1b Stein-Schildkroete: hoher Panzer aus Steinplatten mit Runenfugen, Hals, vier Saeulenbeine
static func _schildkroete(b: Bau, t: Transform3D, schritt: float) -> void:
	b.kugel(tf(t, Vector3(0, 0.6, 0.05), Vector3(0.95, 0.62, 1.15)), PANZER_PLATTE, 4, 8, 0.0, 0.3)
	b.zyl(tf(t, Vector3(0, 0.42, 0.05), Vector3(1.0, 1.0, 1.2)), 1.02, 1.0, 0.12, 10, PANZER_HAUT)
	# Platten obenauf, Fugen leuchten lila
	for q in [Vector3(0, 1.2, 0.05), Vector3(0.45, 1.02, -0.35), Vector3(-0.45, 1.02, -0.35), Vector3(0.45, 1.02, 0.45), Vector3(-0.45, 1.02, 0.45), Vector3(0, 1.08, -0.6), Vector3(0, 1.08, 0.7)]:
		var n: Vector3 = (q - Vector3(0, 0.3, 0.05)).normalized()
		var basis := Basis(Vector3.UP.cross(n).normalized(), Vector3.UP.angle_to(n)) if n.y < 0.999 else Basis.IDENTITY
		b.zyl(tf(t, q, Vector3.ONE, basis), 0.3, 0.24, 0.12, 6, PANZER_PLATTE.lightened(0.08), 0.0, 0.0, true, SCHATTEN_GLUT.darkened(0.3))
	b.glied(t * Vector3(0, 0.55, -0.95), t * Vector3(0, 0.75, -1.35), 0.2, 0.17, PANZER_HAUT, 6)
	b.kugel(tf(t, Vector3(0, 0.8, -1.5), Vector3(0.24, 0.2, 0.3)), PANZER_HAUT.lightened(0.05), 3, 6)
	_augen(b, t, Vector3(0, 0.88, -1.62), 0.13, 0.045, SCHATTEN_GLUT)
	for s in [-1.0, 1.0]:
		for vorn in [true, false]:
			var z := -0.6 if vorn else 0.65
			var ph := schritt + (0.0 if (vorn == (s > 0)) else PI)
			b.glied(t * Vector3(0.75 * s, 0.45, z), t * Vector3(0.9 * s, 0.03, z - 0.12 * cos(ph)), 0.2, 0.18, PANZER_HAUT, 6)
	b.glied(t * Vector3(0, 0.4, 1.15), t * Vector3(0, 0.2, 1.45), 0.1, 0.02, PANZER_HAUT)

# 1c Schild-Krabbe: breiter flacher Panzer, zwei grosse Scheren, acht Beine zur Seite, Stielaugen
static func _krabbe(b: Bau, t: Transform3D, schritt: float) -> void:
	b.kugel(tf(t, Vector3(0, 0.75, 0), Vector3(1.05, 0.34, 0.72)), PANZER_PLATTE, 4, 8, 0.0, 0.5)
	b.quader(tf(t, Vector3(0, 0.95, -0.1), Vector3.ONE), Vector3(1.2, 0.08, 0.06), SCHATTEN_GLUT, 3.0)
	for s in [-1.0, 1.0]:
		b.glied(t * Vector3(0.18 * s, 0.95, -0.6), t * Vector3(0.24 * s, 1.3, -0.72), 0.04, 0.03, PANZER_HAUT)
		b.kugel(tf(t, Vector3(0.24 * s, 1.33, -0.72), Vector3.ONE * 0.07), SCHATTEN_GLUT, 2, 5, 6.0)
		# Schere
		var arm := t * Vector3(0.7 * s, 0.7, -0.5)
		var gel := t * Vector3(1.05 * s, 0.75, -1.0)
		b.glied(arm, gel, 0.12, 0.11, PANZER_HAUT)
		b.kugel(tf(t, Vector3(0.95 * s, 0.82, -1.35), Vector3(0.24, 0.2, 0.36)), PANZER_PLATTE.lightened(0.06), 3, 6)
		b.zyl(tf(t, Vector3(0.88 * s, 0.9, -1.6), Vector3.ONE, Basis(Vector3.RIGHT, -1.4)), 0.1, 0.0, 0.4, 5, PANZER_PLATTE.lightened(0.1))
		b.zyl(tf(t, Vector3(1.02 * s, 0.72, -1.6), Vector3.ONE, Basis(Vector3.RIGHT, -1.7)), 0.08, 0.0, 0.35, 5, PANZER_PLATTE.lightened(0.1))
	for i in 4:
		_beinpaar(b, t, -0.3 + i * 0.22, 0.65, 0.85, 0.55, 0.06, schritt + i * 1.6, PANZER_HAUT)

# 2a Glut-Kroete: gedrungen, breites Maul, Glutwarzen und leuchtender Kehlsack, Sprungbeine
static func _glutkroete(b: Bau, t: Transform3D, schritt: float) -> void:
	b.kugel(tf(t, Vector3(0, 0.72, 0.15), Vector3(0.8, 0.6, 0.85)), GLUT_HAUT, 4, 8)
	b.kugel(tf(t, Vector3(0, 0.85, -0.6), Vector3(0.62, 0.38, 0.45)), GLUT_HAUT.lightened(0.04), 3, 7)
	b.kugel(tf(t, Vector3(0, 0.55, -0.72), Vector3(0.4, 0.22, 0.3)), GLUT_KERN, 3, 6, 2.5)
	b.quader(tf(t, Vector3(0, 0.78, -1.02), Vector3.ONE), Vector3(0.9, 0.05, 0.06), Color(0.1, 0.05, 0.16))
	for s in [-1.0, 1.0]:
		b.kugel(tf(t, Vector3(0.32 * s, 1.18, -0.68), Vector3.ONE * 0.16), GLUT_HAUT, 3, 6)
		b.kugel(tf(t, Vector3(0.34 * s, 1.24, -0.78), Vector3.ONE * 0.08), SCHATTEN_GLUT, 2, 5, 6.0)
		# Hinterbeine gefaltet, Vorderbeine gestemmt
		var ph := schritt + (0.0 if s > 0 else PI)
		b.kugel(tf(t, Vector3(0.75 * s, 0.45, 0.55), Vector3(0.3, 0.32, 0.55)), GLUT_HAUT.darkened(0.1), 3, 6)
		b.glied(t * Vector3(0.85 * s, 0.25, 0.85), t * Vector3(0.95 * s, 0.04, 0.2 - 0.1 * cos(ph)), 0.12, 0.08, GLUT_HAUT.darkened(0.1))
		b.glied(t * Vector3(0.45 * s, 0.55, -0.45), t * Vector3(0.6 * s, 0.04, -0.75 - 0.08 * cos(ph)), 0.11, 0.08, GLUT_HAUT)
	var rng := RandomNumberGenerator.new(); rng.seed = 7
	for i in 9:
		var w := rng.randf_range(-1.2, 1.2)
		var z := rng.randf_range(-0.2, 0.7)
		b.kugel(tf(t, Vector3(sin(w) * 0.55, 0.9 + cos(w) * 0.35, z), Vector3.ONE * 0.07), GLUT_KERN, 2, 4, 4.0)

# 2b Asche-Hirsch: hoch und schlank, Geweih aus Schattenglut, verkohlte Flanken
static func _aschehirsch(b: Bau, t0: Transform3D, schritt: float) -> void:
	var t := t0.scaled_local(Vector3.ONE * 0.8)   # Hirsch nicht hoeher als der Golem
	b.kugel(tf(t, Vector3(0, 1.45, 0.05), Vector3(0.42, 0.42, 0.95)), GLUT_HAUT, 4, 7)
	b.glied(t * Vector3(0, 1.6, -0.7), t * Vector3(0, 2.25, -1.05), 0.2, 0.14, GLUT_HAUT, 6)
	b.kugel(tf(t, Vector3(0, 2.35, -1.25), Vector3(0.17, 0.18, 0.36), Basis(Vector3.RIGHT, 0.4)), GLUT_HAUT.lightened(0.05), 3, 6)
	_augen(b, t, Vector3(0, 2.45, -1.3), 0.13, 0.04, SCHATTEN_GLUT)
	# Geweih: je Seite Stange mit drei Enden, Spitzen gluehen
	for s in [-1.0, 1.0]:
		var a := t * Vector3(0.1 * s, 2.5, -1.15)
		var m := t * Vector3(0.45 * s, 3.0, -1.0)
		var o := t * Vector3(0.55 * s, 3.45, -0.85)
		b.glied(a, m, 0.05, 0.04, SCHATTEN_GLUT.darkened(0.35), 4, 1.0)
		b.glied(m, o, 0.04, 0.02, SCHATTEN_GLUT.darkened(0.2), 4, 2.0)
		b.glied(m, t * Vector3(0.75 * s, 3.25, -1.2), 0.03, 0.015, SCHATTEN_GLUT.darkened(0.2), 4, 2.0)
		b.glied(a.lerp(m, 0.4), t * Vector3(0.35 * s, 2.95, -1.4), 0.03, 0.015, SCHATTEN_GLUT.darkened(0.2), 4, 2.0)
		for spitze in [o, t * Vector3(0.75 * s, 3.25, -1.2), t * Vector3(0.35 * s, 2.95, -1.4)]:
			b.kugel(Transform3D(t.basis * Basis.from_scale(Vector3.ONE * 0.07), spitze), GLUT_KERN, 2, 4, 5.0)
		for vorn in [true, false]:
			var z := -0.6 if vorn else 0.65
			var ph := schritt + (0.0 if (vorn == (s > 0)) else PI)
			var knie := t * Vector3(0.24 * s, 0.7, z + 0.1 * sin(ph))
			b.glied(t * Vector3(0.24 * s, 1.3, z), knie, 0.1, 0.06, GLUT_HAUT)
			b.glied(knie, t * Vector3(0.24 * s, 0.03, z - 0.2 * cos(ph)), 0.06, 0.04, GLUT_HAUT.darkened(0.25))
	# Glutriss an der Flanke
	b.quader(tf(t, Vector3(0, 1.55, 0.2), Vector3.ONE, Basis(Vector3.RIGHT, 0.3)), Vector3(0.86, 0.05, 0.4), GLUT_KERN, 3.0)
	b.glied(t * Vector3(0, 1.6, 0.95), t * Vector3(0, 1.75, 1.15), 0.08, 0.02, GLUT_HAUT)

# 2c Lava-Schnecke: langer Kriechfuss, gewundenes Haus mit Glutfugen, Fuehleraugen, Glutspur
static func _lavaschnecke(b: Bau, t: Transform3D, schritt: float) -> void:
	b.kugel(tf(t, Vector3(0, 0.25, 0.0), Vector3(0.5, 0.25, 1.45)), GLUT_HAUT, 4, 8)
	b.glied(t * Vector3(0, 0.35, -1.0), t * Vector3(0, 0.75, -1.35), 0.32, 0.26, GLUT_HAUT.lightened(0.04), 6)
	for s in [-1.0, 1.0]:
		b.glied(t * Vector3(0.1 * s, 0.9, -1.4), t * Vector3(0.28 * s, 1.45, -1.55), 0.05, 0.03, GLUT_HAUT)
		b.kugel(tf(t, Vector3(0.28 * s, 1.48, -1.56), Vector3.ONE * 0.08), SCHATTEN_GLUT, 2, 5, 6.0)
	# Haus: Windungen werden kleiner und steigen nach hinten auf
	var r := 0.8
	for i in 4:
		var w := i * 1.4
		var p := Vector3(0, 0.95 + i * 0.22, 0.3 + sin(w) * 0.25 * (1.0 - i * 0.2))
		b.kugel(tf(t, p, Vector3(r * 0.75, r, r)), PANZER_PLATTE.lerp(GLUT_HAUT, 0.5), 4, 8, 0.0, 0.3)
		b.zyl(tf(t, p + Vector3(0, 0, 0), Vector3.ONE, Basis(Vector3.FORWARD, PI / 2)), r * 1.01, r * 1.01, 0.05, 10, GLUT_KERN, 2.5, 0.0, false)
		r *= 0.68
	# Glutspur hinter ihr
	for i in 3:
		b.kugel(tf(t, Vector3(0, 0.02, 1.6 + i * 0.35), Vector3(0.28 - i * 0.06, 0.02, 0.18)), GLUT_KERN, 2, 5, 2.0)
