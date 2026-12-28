# Bausteine fuer Einzelheiten (AE-61): alles landet in EINEM Bau-Netz, darum kein zusaetzlicher Zeichenaufruf.
# t = Lage der Figur, alle Punkte in ihren eigenen Koordinaten.
class_name Form
extends RefCounted

# Ellipsoid; gibt seine Lage zurueck (fuer naht)
static func kugel(b: Bau, t: Transform3D, p: Vector3, r: Vector3, f: Color, dreh := Basis.IDENTITY, ringe := 4, teile := 7, leucht := 0.0, glanz := 0.0) -> Transform3D:
	var k := Transform3D(t.basis * dreh * Basis.from_scale(r), t * p)
	b.kugel(k, f, ringe, teile, leucht, glanz)
	return k

static func kasten(b: Bau, t: Transform3D, p: Vector3, gr: Vector3, f: Color, dreh := Basis.IDENTITY, leucht := 0.0, glanz := 0.0) -> void:
	b.quader(Transform3D(t.basis * dreh, t * p), gr, f, leucht, glanz)

# Block mit abgeschraegten Kanten oben (18 Dreiecke, ohne Boden)
static func block(b: Bau, t: Transform3D, p: Vector3, gr: Vector3, f: Color, dreh := Basis.IDENTITY, fase := 0.18, glanz := 0.0) -> void:
	var k := Transform3D(t.basis * dreh, t * p)
	var h := gr * 0.5
	var e := minf(gr.x, minf(gr.y, gr.z)) * fase
	var m := k * Vector3.ZERO
	var u := []
	var s := []
	var o := []
	for q in [Vector2(-1, -1), Vector2(1, -1), Vector2(1, 1), Vector2(-1, 1)]:
		u.append(k * Vector3(q.x * h.x, -h.y, q.y * h.z))
		s.append(k * Vector3(q.x * h.x, h.y - e, q.y * h.z))
		o.append(k * Vector3(q.x * (h.x - e), h.y, q.y * (h.z - e)))
	for i in 4:
		var j := (i + 1) % 4
		b.viereck(u[i], u[j], s[j], s[i], f, 0.0, glanz, m)
		b.viereck(s[i], s[j], o[j], o[i], f.lightened(0.08), 0.0, glanz, m)
	b.viereck(o[0], o[1], o[2], o[3], f.lightened(0.05), 0.0, glanz, m)

# Koerper aus zwei verschieden grossen Vierecken (Rumpf, Panzerplatte): unten gr_u, oben gr_o, dazwischen Hoehe h
static func keil(b: Bau, t: Transform3D, p: Vector3, gr_u: Vector2, gr_o: Vector2, h: float, f: Color, dreh := Basis.IDENTITY, versatz := Vector2.ZERO, leucht := 0.0, glanz := 0.0) -> void:
	var k := Transform3D(t.basis * dreh, t * p)
	var m := k * Vector3(versatz.x * 0.5, h * 0.5, versatz.y * 0.5)
	var u := []
	var o := []
	for q in [Vector2(-0.5, -0.5), Vector2(0.5, -0.5), Vector2(0.5, 0.5), Vector2(-0.5, 0.5)]:
		u.append(k * Vector3(q.x * gr_u.x, 0, q.y * gr_u.y))
		o.append(k * Vector3(q.x * gr_o.x + versatz.x, h, q.y * gr_o.y + versatz.y))
	for i in 4:
		var j := (i + 1) % 4
		b.viereck(u[i], u[j], o[j], o[i], f, leucht, glanz, m)
	b.viereck(o[0], o[1], o[2], o[3], f, leucht, glanz, m)
	b.viereck(u[0], u[1], u[2], u[3], f, leucht, glanz, m)

# Rohr durch Punkte mit Radien, Ringe geteilt (Bein, Schwanz, Horn, Hals). Radius 0 am Ende = Spitze.
static func rohr(b: Bau, t: Transform3D, pkt: Array, rad: Array, f: Color, seg := 5, leucht := 0.0, deckel := false, f_ende = null, glanz := 0.0) -> void:
	var n := pkt.size()
	var ringe := []
	var x := Vector3.ZERO
	for i in n:
		var d: Vector3 = (pkt[mini(i + 1, n - 1)] - pkt[maxi(i - 1, 0)]).normalized()
		if i == 0:
			x = d.cross(Vector3.UP if absf(d.y) < 0.9 else Vector3.RIGHT).normalized()
		else:
			x = (x - d * x.dot(d)).normalized()
		var z := x.cross(d)
		var ring := []
		for k in seg:
			var w := TAU * k / seg
			ring.append(t * (pkt[i] + (x * cos(w) + z * sin(w)) * rad[i]))
		ringe.append(ring)
	for i in n - 1:
		var fa: Color = f if f_ende == null else f.lerp(f_ende, float(i) / maxf(n - 2, 1))
		var m: Vector3 = t * ((pkt[i] + pkt[i + 1]) * 0.5)
		for k in seg:
			var l := (k + 1) % seg
			if rad[i + 1] <= 0.0001:
				b.dreieck(ringe[i][k], ringe[i][l], t * pkt[i + 1], fa, leucht, glanz, m)
			elif rad[i] <= 0.0001:
				b.dreieck(t * pkt[i], ringe[i + 1][l], ringe[i + 1][k], fa, leucht, glanz, m)
			else:
				b.viereck(ringe[i][k], ringe[i][l], ringe[i + 1][l], ringe[i + 1][k], fa, leucht, glanz, m)
	if deckel:
		for i in [0, n - 1]:
			if rad[i] > 0.0001:
				var m2: Vector3 = t * ((pkt[0] + pkt[n - 1]) * 0.5)
				for k in range(1, seg - 1):
					b.dreieck(ringe[i][0], ringe[i][k], ringe[i][k + 1], f, leucht, glanz, m2)

# Stachel, Kralle, Zahn
static func dorn(b: Bau, t: Transform3D, p: Vector3, richtung: Vector3, r: float, f: Color, seg := 4, leucht := 0.0) -> void:
	rohr(b, t, [p, p + richtung], [r, 0.0], f, seg, leucht)

# Zehen/Krallen vorn an einem Fuss oder einer Hand
static func krallen(b: Bau, t: Transform3D, p: Vector3, richtung: Vector3, seite: Vector3, r: float, f: Color, anzahl := 3) -> void:
	for k in anzahl:
		var u := (k - (anzahl - 1) * 0.5)
		dorn(b, t, p + seite * u, richtung + seite * u * 0.5, r, f, 3)

# Zahnreihe von a nach b, Zaehne in Richtung d
static func zaehne(b: Bau, t: Transform3D, a: Vector3, e: Vector3, d: Vector3, r: float, anzahl: int, f := Color(0.86, 0.82, 0.92)) -> void:
	for k in anzahl:
		var p := a.lerp(e, (k + 0.5) / anzahl)
		dorn(b, t, p, d * (1.0 if k % 2 == 0 else 0.7), r, f, 3)

# Leuchtende Naht auf einem Ellipsoid (Lage k aus kugel()); punkte = Richtungen in der Einheitskugel
static func naht(b: Bau, k: Transform3D, punkte: Array, breite: float, f: Color, leucht := 3.0, hoch := 1.03) -> void:
	for i in punkte.size() - 1:
		var da: Vector3 = punkte[i].normalized()
		var de: Vector3 = punkte[i + 1].normalized()
		var a := k * (da * hoch)
		var e := k * (de * hoch)
		var n: Vector3 = ((a + e) * 0.5 - k.origin).normalized()
		var s: Vector3 = (e - a).cross(n).normalized() * breite * 0.5
		b.viereck(a - s, a + s, e + s, e - s, f, leucht, 0.0, k.origin)

# Linienzeichen in der xy-Ebene von t (Rune, Leiterbahn, Symbol), z zeigt nach aussen
static func zeichen(b: Bau, t: Transform3D, linien: Array, breite: float, f: Color, leucht := 3.0) -> void:
	var m := t * Vector3(0, 0, -1)
	for l in linien:
		for i in l.size() - 1:
			var a: Vector2 = l[i]
			var e: Vector2 = l[i + 1]
			var d := (e - a).normalized() * breite * 0.5
			var s := Vector2(-d.y, d.x)
			a -= d
			e += d
			b.viereck(t * v3(a - s), t * v3(a + s), t * v3(e + s), t * v3(e - s), f, leucht, 0.0, m)

static func v3(p: Vector2) -> Vector3:
	return Vector3(p.x, p.y, 0.0)

# Flaeche in der xy-Ebene (Symbol als Vieleck)
static func flaeche(b: Bau, t: Transform3D, poly: Array, f: Color, leucht := 0.0) -> void:
	var pp := PackedVector2Array(poly)
	var idx := Geometry2D.triangulate_polygon(pp)
	for i in range(0, idx.size(), 3):
		b.dreieck(t * v3(pp[idx[i]]), t * v3(pp[idx[i + 1]]), t * v3(pp[idx[i + 2]]), f, leucht, 0.0, t * Vector3(0, 0, -1))

# Platte: Vieleck in der xy-Ebene, Dicke in z (Klinge, Panzerplatte, Fluegel)
static func platte(b: Bau, t: Transform3D, poly: Array, dicke: float, f: Color, f_rand = null, leucht := 0.0, glanz := 0.0) -> void:
	var pp := PackedVector2Array(poly)
	var idx := Geometry2D.triangulate_polygon(pp)
	var fr: Color = f.darkened(0.15) if f_rand == null else f_rand
	for s: float in [-0.5, 0.5]:
		var z := Vector3(0, 0, dicke * s)
		for i in range(0, idx.size(), 3):
			b.dreieck(t * (v3(pp[idx[i]]) + z), t * (v3(pp[idx[i + 1]]) + z), t * (v3(pp[idx[i + 2]]) + z), f, leucht, glanz, t * (v3(pp[idx[i]]) - z))
	var flip := Geometry2D.is_polygon_clockwise(pp)
	for i in pp.size():
		var a := pp[i]
		var e := pp[(i + 1) % pp.size()]
		var aus := (e - a).orthogonal() * (-1.0 if flip else 1.0)
		var innen := t * v3((a + e) * 0.5 - aus.normalized() * 0.01)
		b.viereck(t * (v3(a) + Vector3(0, 0, -dicke * 0.5)), t * (v3(e) + Vector3(0, 0, -dicke * 0.5)), t * (v3(e) + Vector3(0, 0, dicke * 0.5)), t * (v3(a) + Vector3(0, 0, dicke * 0.5)), fr, leucht, glanz, innen)

# Drehkoerper aus Profil [Vector2(Radius, Hoehe), ...] (unten nach oben), Farben je Abschnitt moeglich
static func dreh(b: Bau, t: Transform3D, profil: Array, seg: int, f: Color, farben := [], leucht := 0.0, glanz := 0.0, start := 0.0) -> void:
	for i in profil.size() - 1:
		var p0: Vector2 = profil[i]
		var p1: Vector2 = profil[i + 1]
		var fa: Color = farben[i] if i < farben.size() else f
		# Mitte so legen, dass Schalen (nach innen gerichtete Flaechen) auch richtig herum zeigen
		var hoch := p1.y - p0.y
		for k in seg:
			var w0 := TAU * k / seg + start
			var w1 := TAU * (k + 1) / seg + start
			var a := t * Vector3(cos(w0) * p0.x, p0.y, sin(w0) * p0.x)
			var c := t * Vector3(cos(w1) * p0.x, p0.y, sin(w1) * p0.x)
			var d := t * Vector3(cos(w1) * p1.x, p1.y, sin(w1) * p1.x)
			var e := t * Vector3(cos(w0) * p1.x, p1.y, sin(w0) * p1.x)
			# Aussennormale des Profils: (hoch, -(p1.x - p0.x))
			var wm := (w0 + w1) * 0.5
			var nn := Vector3(cos(wm) * hoch, p0.x - p1.x, sin(wm) * hoch)
			var mitte := (a + c + d + e) * 0.25 - t.basis * nn.normalized() * 0.05
			if p0.x > 0.0001:
				b.dreieck(a, c, d if p1.x > 0.0001 else t * Vector3(0, p1.y, 0), fa, leucht, glanz, mitte)
			if p1.x > 0.0001:
				b.dreieck(a if p0.x > 0.0001 else t * Vector3(0, p0.y, 0), d, e, fa, leucht, glanz, mitte)

static func lage(t: Transform3D, p: Vector3, d := Basis.IDENTITY) -> Transform3D:
	return Transform3D(t.basis * d, t * p)
static func rx(w: float) -> Basis: return Basis(Vector3.RIGHT, w)
static func ry(w: float) -> Basis: return Basis(Vector3.UP, w)
static func rz(w: float) -> Basis: return Basis(Vector3.BACK, w)
