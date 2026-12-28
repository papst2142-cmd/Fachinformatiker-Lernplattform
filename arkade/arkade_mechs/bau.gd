# Baukasten: sammelt Formen mit gebrochenen Kanten in EINEM Netz (ein Zeichenaufruf)
# und daneben ein einfaches Schattennetz ohne Kanten.
extends RefCounted
enum {LACK, METALL, GUMMI, STREIFEN, BILD, GLAS, HAUPT, KULISSE}      # HAUPT = Lack in der Hauptfarbe, darauf liegen die Muster; KULISSE = Bild aus tex/kulisse.png
var haupt := Color(0, 0, 0, 0)      # Lack in genau dieser Farbe wird zu HAUPT
var v := PackedVector3Array()
var n := PackedVector3Array()
var c := PackedColorArray()
var uv := PackedVector2Array()
var u2 := PackedVector2Array()
var sv := PackedVector3Array()
var schatten := true
var kn := 0             # Knochen fuer alles, was ab jetzt gebaut wird
var kn2 := -1          # zweiter Knochen (Kolben): Gewicht laeuft entlang ka -> kb
var ka := Vector3.ZERO
var kb := Vector3.ZERO
var bo := PackedInt32Array()
var gw := PackedFloat32Array()
var sbo := PackedInt32Array()
var fein := 1.0        # 1 = volle Rundungen, kleiner = weniger Ecken
var versatz := 0
var uvm := 1.0        # Massstab des Oberflaechenmusters (Cockpit: feiner)
var grob := 0.0       # Teile, deren kleinste Kante darunter liegt, bekommen keine gebrochenen Kanten

# ka = Kantennaehe je Ecke (1 = Kante): dort platzt der Lack zuerst ab. Steht im Alphawert der Farbe.
func tri(p: Array, nn: Array, f: Color, typ: int, l: float, w: Array, ka_ := []) -> void:
	var g: Vector3 = (p[1] - p[0]).cross(p[2] - p[0])
	if g.length_squared() < 1e-14: return
	var s: Vector3 = nn[0] + nn[1] + nn[2]
	var o := [0, 2, 1] if g.dot(s) > 0.0 else [0, 1, 2]
	if typ == LACK and haupt.a > 0.0 and absf(f.r - haupt.r) + absf(f.g - haupt.g) + absf(f.b - haupt.b) < 0.002: typ = HAUPT
	for i in o:
		v.append(p[i]); n.append(nn[i]); c.append(f if ka_.is_empty() else Color(f.r, f.g, f.b, ka_[i])); uv.append(w[i] * (uvm if typ != BILD and typ != KULISSE else 1.0)); u2.append(Vector2(l, float(typ)))
		if kn2 < 0:
			bo.append(kn); bo.append(0); bo.append(0); bo.append(0); gw.append(1.0); gw.append(0.0); gw.append(0.0); gw.append(0.0)
		else:
			var q := clampf((p[i] - ka).dot(kb - ka) / maxf((kb - ka).length_squared(), 1e-6), 0.0, 1.0)
			bo.append(kn); bo.append(kn2); bo.append(0); bo.append(0); gw.append(1.0 - q); gw.append(q); gw.append(0.0); gw.append(0.0)

func vier(p: Array, no: Vector3, f: Color, typ := LACK, l := 0.0, w := []) -> void:
	if w.is_empty(): w = [Vector2(0, 0), Vector2(1, 0), Vector2(1, 1), Vector2(0, 1)]
	tri([p[0], p[1], p[2]], [no, no, no], f, typ, l, [w[0], w[1], w[2]])
	tri([p[0], p[2], p[3]], [no, no, no], f, typ, l, [w[0], w[2], w[3]])

func _proj(q: Vector3, ax: int, o: Vector2) -> Vector2:
	return (Vector2(q.z, -q.y) if ax == 0 else (Vector2(q.x, q.z) if ax == 1 else Vector2(q.x, -q.y))) + o

# Koerper mit Unter- und Oberseite verschiedener Groesse, mittig um t. vers = Verschiebung der Oberseite.
func keil(t: Transform3D, un: Vector2, ob: Vector2, h: float, f: Color, typ := LACK, vers := Vector2.ZERO, k := -1.0, l := 0.0) -> void:
	var P := []
	for i in 8:
		var g := ob if i & 2 else un
		var vs := vers if i & 2 else Vector2.ZERO
		P.append(Vector3((0.5 if i & 1 else -0.5) * g.x + vs.x, 0.5 * h if i & 2 else -0.5 * h, (0.5 if i & 4 else -0.5) * g.y + vs.y))
	var kl: float = min(min(min(un.x, un.y), min(ob.x, ob.y)), h) * t.basis.get_scale().x
	if schatten and kl > grob * 0.6:
		for q in [[0,2,3,1],[4,5,7,6],[0,1,5,4],[2,6,7,3],[0,4,6,2],[1,3,7,5]]:
			for j in [0, 1, 2, 0, 2, 3]: sv.append(t * P[q[j]])
	kl /= t.basis.get_scale().x
	var glatt := kl < grob
	if glatt: k = 0.0
	if k < 0.0: k = clampf(kl * 0.24, 0.015, 0.22)
	k = min(k, kl * 0.45)
	versatz += 1
	var o := Vector2(fmod(versatz * 0.377, 1.0) * 2.0, fmod(versatz * 0.619, 1.0) * 2.0)
	var nb := t.basis.inverse().transposed()
	var Q := []   # Q[ecke][achse]
	for i in 8:
		var e := [(P[i ^ 1] - P[i]).normalized(), (P[i ^ 2] - P[i]).normalized(), (P[i ^ 4] - P[i]).normalized()]
		Q.append([P[i] + (e[1] + e[2]) * k, P[i] + (e[0] + e[2]) * k, P[i] + (e[0] + e[1]) * k])
	var fn := {}
	for ax in 3:
		for s in 2:
			var b1 := 1 << ((ax + 1) % 3)
			var b2 := 1 << ((ax + 2) % 3)
			var i0 := (1 << ax) * s
			var ids := [i0, i0 | b1, i0 | b1 | b2, i0 | b2]
			var no: Vector3 = (P[ids[1]] - P[ids[0]]).cross(P[ids[3]] - P[ids[0]])
			if no.length_squared() < 1e-12: no = (P[ids[2]] - P[ids[1]]).cross(P[ids[3]] - P[ids[1]])
			no = no.normalized()
			if no.dot((P[ids[0]] + P[ids[2]]) * 0.5) < 0.0: no = -no
			fn[ax * 2 + s] = no
			var pp := []; var ww := []
			for i in ids:
				pp.append(t * Q[i][ax]); ww.append(_proj(Q[i][ax], ax, o))
			vier(pp, (nb * no).normalized(), Color(f.r, f.g, f.b, 0.0), typ, l, ww)
	if glatt: return
	var fw := func(i: int, ax: int) -> Vector3: return (nb * (fn[ax * 2 + (1 if i & (1 << ax) else 0)] as Vector3)).normalized()
	for i in 8:       # Kanten: Normalen gehen weich von Flaeche zu Flaeche
		for ax in 3:
			if i & (1 << ax): continue
			var j := i | (1 << ax)
			var a1 := (ax + 1) % 3
			var a2 := (ax + 2) % 3
			var pp := [Q[i][a1], Q[j][a1], Q[j][a2], Q[i][a2]]
			var nn := [fw.call(i, a1), fw.call(j, a1), fw.call(j, a2), fw.call(i, a2)]
			var ww := []
			for q in pp: ww.append(_proj(q, (ax + 1) % 3, o))
			tri([t * pp[0], t * pp[1], t * pp[2]], [nn[0], nn[1], nn[2]], f, typ, l, [ww[0], ww[1], ww[2]])
			tri([t * pp[0], t * pp[2], t * pp[3]], [nn[0], nn[2], nn[3]], f, typ, l, [ww[0], ww[2], ww[3]])
	for i in 8:
		tri([t * Q[i][0], t * Q[i][1], t * Q[i][2]], [fw.call(i, 0), fw.call(i, 1), fw.call(i, 2)], f, typ, l, [o, o, o])

# ---- Runde Formen -------------------------------------------------------
# Drehkoerper um Y. pr = [[Radius, Hoehe], ...] von unten nach oben; weiche Uebergaenge unter 50 Grad
# Kugel, die auch aus der Naehe rund bleibt: feste Teilung, unabhaengig von der Feinheit des Mechs
const KUGEL_SEG := 24; const KUGEL_RING := 12
func kugel(t: Transform3D, r: float, f: Color, typ := METALL, l := 0.0) -> void:
	var pr := []; for i in KUGEL_RING + 1: var w := PI * i / KUGEL_RING; pr.append([maxf(r * sin(w), 0.0005), -r * cos(w)])
	var alt := fein; fein = 1.0; dreh(t, pr, f, typ, KUGEL_SEG, l); fein = alt
func dreh(t: Transform3D, pr: Array, f: Color, typ := METALL, seg := 16, l := 0.0) -> void:
	f.a = 0.0; seg = maxi(6, int(seg * fein)); var nb := t.basis.inverse().transposed(); var N := []
	for i in pr.size() - 1:
		var d := Vector2(pr[i + 1][0] - pr[i][0], pr[i + 1][1] - pr[i][1]); N.append(Vector2(d.y, -d.x).normalized())
	for i in pr.size() - 1:
		var na: Vector2 = N[i]; var ne: Vector2 = N[i]
		if i > 0 and N[i].dot(N[i - 1]) > 0.62: na = (N[i] + N[i - 1]).normalized()
		if i < N.size() - 1 and N[i].dot(N[i + 1]) > 0.62: ne = (N[i] + N[i + 1]).normalized()
		for j in seg:
			var P := []; var Q := []; var W := []
			for q in [[i, j, na], [i, j + 1, na], [i + 1, j + 1, ne], [i + 1, j, ne]]:
				var w: float = TAU * q[1] / seg; var c0 := cos(w); var s0 := sin(w); var r: float = pr[q[0]][0]
				P.append(t * Vector3(c0 * r, pr[q[0]][1], s0 * r)); Q.append((nb * Vector3(c0 * q[2].x, q[2].y, s0 * q[2].x)).normalized()); W.append(Vector2(w * r, pr[q[0]][1]))
			tri([P[0], P[1], P[2]], [Q[0], Q[1], Q[2]], f, typ, l, [W[0], W[1], W[2]]); tri([P[0], P[2], P[3]], [Q[0], Q[2], Q[3]], f, typ, l, [W[0], W[2], W[3]])
	if schatten:
		var rm := 0.0
		for q in pr: rm = maxf(rm, q[0])
		if rm * t.basis.get_scale().x > 0.22: _sch(t, [[pr[0][1], rm, rm, 0, 0, 2.0], [pr[-1][1], rm, rm, 0, 0, 2.0]])

static func _rp(R: Array, w: float, plus := 0.0) -> Vector3:
	var c0 := cos(w); var s0 := sin(w); var e: float = 2.0 / R[5]
	return Vector3(R[3] + signf(c0) * pow(absf(c0), e) * (R[1] + plus), R[0], R[4] + signf(s0) * pow(absf(s0), e) * (R[2] + plus))
func _sch(t: Transform3D, R: Array, seg := 6) -> void:
	if R.size() > 3:      # Schatten braucht nur Enden und dickste Stelle
		var d := 1
		for i in range(1, R.size() - 1):
			if R[i][1] + R[i][2] > R[d][1] + R[d][2]: d = i
		R = [R[0], R[d], R[-1]]
	for r in R.size() - 1:
		for i in seg:
			var a := TAU * (i + 0.5) / seg; var c2 := TAU * (i + 1.5) / seg
			for q in [[r, a], [r, c2], [r + 1, c2], [r, a], [r + 1, c2], [r + 1, a]]: sv.append(t * _rp(R[q[0]], q[1]))
	for r in [0, R.size() - 1]:
		for i in seg - 2:
			for q in [0, i + 1, i + 2]: sv.append(t * _rp(R[r], TAU * (q + 0.5) / seg))

# Schale aus Querschnitten. Ring = [y, halbe Breite x, halbe Tiefe z, Versatz x, Versatz z, Form (2 = Ellipse, 4 = rundes Viereck)]
# runde > 0 rundet beide Enden ab
func loft(t: Transform3D, ringe: Array, f: Color, typ := LACK, seg := 16, runde := 0.0, l := 0.0) -> void:
	f.a = 0.0; var R := ringe
	if runde > 0.0:
		R = []; var A: Array = ringe[0]; var Z: Array = ringe[-1]; var vz: float = signf(Z[0] - A[0])
		for q in [[0.0, 1.0], [0.22, 0.38], [0.75, 0.05]]: R.append([A[0] + vz * runde * q[0], maxf(A[1] - runde * q[1], 0.01), maxf(A[2] - runde * q[1], 0.01), A[3], A[4], A[5]])
		for i in range(1, ringe.size() - 1): R.append(ringe[i])
		for q in [[0.75, 0.05], [0.22, 0.38], [0.0, 1.0]]: R.append([Z[0] - vz * runde * q[0], maxf(Z[1] - runde * q[1], 0.01), maxf(Z[2] - runde * q[1], 0.01), Z[3], Z[4], Z[5]])
	seg = maxi(8, int(seg * fein)); var nr := R.size(); var nb := t.basis.inverse().transposed(); var up: float = signf(R[-1][0] - R[0][0])
	var P := []; var N := []; var W := []; var ofs := Vector2(fmod(versatz * 0.377, 1.0), fmod(versatz * 0.619, 1.0)) * 2.0; versatz += 1
	for r in nr:
		var p := []; var no := []; var ww := []; var bog := 0.0
		for i in seg + 1:
			var w := TAU * (i + 0.5) / seg; var q := _rp(R[r], w); p.append(t * q)
			var tu := _rp(R[r], w + TAU * 0.5 / seg) - _rp(R[r], w - TAU * 0.5 / seg)
			var tv := _rp(R[mini(r + 1, nr - 1)], w) - _rp(R[maxi(r - 1, 0)], w)
			var x := tv.cross(tu).normalized() * up
			if runde > 0.0 and r == 0: x = (x * 0.25 + Vector3(0, -up, 0)).normalized()
			if runde > 0.0 and r == nr - 1: x = (x * 0.25 + Vector3(0, up, 0)).normalized()
			no.append((nb * x).normalized())
			if i > 0: bog += (_rp(R[r], w) - _rp(R[r], TAU * (i - 0.5) / seg)).length()
			ww.append(Vector2(bog, q.y) + ofs)
		P.append(p); N.append(no); W.append(ww)
	var kr := func(q: int) -> float: return 0.0 if runde <= 0.0 else {0: 0.4, 1: 0.9, 2: 0.8, nr - 1: 0.4, nr - 2: 0.9, nr - 3: 0.8}.get(q, 0.0)
	for r in nr - 1:
		for i in seg:
			var k0 := kr.call(r) as float; var k1 := kr.call(r + 1) as float
			tri([P[r][i], P[r][i + 1], P[r + 1][i + 1]], [N[r][i], N[r][i + 1], N[r + 1][i + 1]], f, typ, l, [W[r][i], W[r][i + 1], W[r + 1][i + 1]], [k0, k0, k1])
			tri([P[r][i], P[r + 1][i + 1], P[r + 1][i]], [N[r][i], N[r + 1][i + 1], N[r + 1][i]], f, typ, l, [W[r][i], W[r + 1][i + 1], W[r + 1][i]], [k0, k1, k1])
	for r in [0, nr - 1]:
		var no := (nb * Vector3(0, up if r > 0 else -up, 0)).normalized()
		var ns: Array = N[r] if runde > 0.0 else []
		for i in range(1, seg - 1):
			var k := [0, i, i + 1]
			var L: Array = R[r]; var uw := []
			for q in k: var z := _rp(L, TAU * (q + 0.5) / seg); uw.append(Vector2(z.x, z.z) + ofs)
			tri([P[r][0], P[r][i], P[r][i + 1]], [no, no, no] if ns.is_empty() else [ns[0], ns[i], ns[i + 1]], f, typ, l, uw)
	if schatten and maxf(R[nr / 2][1], R[nr / 2][2]) * t.basis.get_scale().x > 0.2: _sch(t, ringe)

# Schlauch/Bogen durch Punkte [Vector3, halbe Breite, halbe Tiefe], runder Querschnitt mit Form e; seite = Breitenrichtung
var teiler := 1      # Zwischenpunkte fuer weiche Boegen (Cockpit)
func zug(t: Transform3D, roh: Array, seite: Vector3, f: Color, typ := LACK, seg := 10, e := 2.6, l := 0.0) -> void:
	f.a = 0.0; var pts := roh
	if teiler > 1 and roh.size() > 2:
		pts = []
		for i in roh.size() - 1:
			var A: Array = roh[maxi(i - 1, 0)]; var B: Array = roh[i]; var C: Array = roh[i + 1]; var D: Array = roh[mini(i + 2, roh.size() - 1)]
			for q in teiler:
				var u := float(q) / teiler
				pts.append([(B[0] as Vector3).cubic_interpolate(C[0], A[0], D[0], u), maxf(cubic_interpolate(B[1], C[1], A[1], D[1], u), 0.001), maxf(cubic_interpolate(B[2], C[2], A[2], D[2], u), 0.001)])
		pts.append(roh[-1])
	var nb := t.basis.inverse().transposed(); var P := []; var N := []; var W := []; var L := 0.0; var np := pts.size()
	for i in np:
		var p: Vector3 = pts[i][0]; var d: Vector3 = ((pts[mini(i + 1, np - 1)][0] as Vector3) - pts[maxi(i - 1, 0)][0]).normalized()
		var x := (seite - d * d.dot(seite)).normalized(); var z := x.cross(d); var a := []; var no := []; var w := []
		if i > 0: L += p.distance_to(pts[i - 1][0])
		for j in seg + 1:
			var c0 := cos(TAU * j / seg); var s0 := sin(TAU * j / seg); var cx := signf(c0) * pow(absf(c0), 2.0 / e); var cz := signf(s0) * pow(absf(s0), 2.0 / e)
			a.append(t * (p + x * cx * pts[i][1] + z * cz * pts[i][2]))
			var nn: Vector3 = (x * signf(c0) * pow(absf(c0), 2.0 - 2.0 / e) / pts[i][1] + z * signf(s0) * pow(absf(s0), 2.0 - 2.0 / e) / pts[i][2]).normalized()
			if i == 0: nn = (nn - d * 0.8).normalized()
			if i == np - 1: nn = (nn + d * 0.8).normalized()
			no.append((nb * nn).normalized()); w.append(Vector2(TAU * j / seg * maxf(pts[i][1], pts[i][2]), L))
		P.append(a); N.append(no); W.append(w)
	for i in np - 1:
		for j in seg:
			tri([P[i][j], P[i][j + 1], P[i + 1][j + 1]], [N[i][j], N[i][j + 1], N[i + 1][j + 1]], f, typ, l, [W[i][j], W[i][j + 1], W[i + 1][j + 1]])
			tri([P[i][j], P[i + 1][j + 1], P[i + 1][j]], [N[i][j], N[i + 1][j + 1], N[i + 1][j]], f, typ, l, [W[i][j], W[i + 1][j + 1], W[i + 1][j]])
	for i in [0, np - 1]:
		for j in range(1, seg - 1): tri([P[i][0], P[i][j], P[i][j + 1]], [N[i][0], N[i][j], N[i][j + 1]], f, typ, l, [W[i][0], W[i][j], W[i][j + 1]])

# Gewoelbte Panzerplatte: Ausschnitt einer Schale. Ring wie oben, dazu [6] und [7] = Winkel von/bis in Grad (0 = +x, -90 = vorn)
func platte(t: Transform3D, R: Array, f: Color, dicke := 0.08, plus := 0.0, seg := 8, typ := LACK, l := 0.0, innen := false) -> void:
	seg = maxi(4, int(seg * fein)); var nr := R.size(); var nb := t.basis.inverse().transposed(); var P := []; var N := []; var I := []; var W := []; var up: float = signf(R[-1][0] - R[0][0])
	var ofs := Vector2(fmod(versatz * 0.377, 1.0), fmod(versatz * 0.619, 1.0)) * 2.0; versatz += 1
	for r in nr:
		var p := []; var no := []; var q2 := []; var ww := []; var bog := 0.0; var da := deg_to_rad(R[r][7] - R[r][6]) / seg; var vor := Vector3.ZERO
		for i in seg + 1:
			var w := deg_to_rad(R[r][6]) + da * i; var q := _rp(R[r], w, plus)
			var tu := _rp(R[r], w + 0.12, plus) - _rp(R[r], w - 0.12, plus); var tv := _rp(R[mini(r + 1, nr - 1)], w, plus) - _rp(R[maxi(r - 1, 0)], w, plus)
			var x := tv.cross(tu).normalized() * up
			if i > 0: bog += q.distance_to(vor)
			vor = q; p.append(q); no.append(x); q2.append(q - x * dicke); ww.append(Vector2(bog, q.y) + ofs)
		P.append(p); N.append(no); I.append(q2); W.append(ww)
	var rand := func(r: int, i: int) -> Vector3:   # Richtung nach aussen an der Plattenkante
		var d := Vector3.ZERO
		if r == 0: d += (P[0][i] - P[1][i]).normalized()
		if r == nr - 1: d += (P[r][i] - P[r - 1][i]).normalized()
		if i == 0: d += (P[r][0] - P[r][1]).normalized()
		if i == seg: d += (P[r][seg] - P[r][seg - 1]).normalized()
		return d.normalized()
	var fa := dicke * 0.55     # Fase: Rand der Aussenflaeche ist eingezogen und abgesenkt
	var G := func(r: int, i: int, art: int) -> Array:   # art 0 Flaeche, 1 Kante, 2 innen
		var d: Vector3 = rand.call(r, i)
		if art == 0: return [P[r][i] - d * fa, N[r][i]]
		if art == 1: return [P[r][i] - N[r][i] * fa, (N[r][i] * 0.35 + d).normalized()]
		return [I[r][i] - d * fa * 0.5, d]
	var st := func(A: Array, w: Array, e := [1.0, 1.0, 1.0, 1.0]) -> void:
		tri([t * A[0][0], t * A[1][0], t * A[2][0]], [(nb * A[0][1]).normalized(), (nb * A[1][1]).normalized(), (nb * A[2][1]).normalized()], f, typ, l, [w[0], w[1], w[2]], [e[0], e[1], e[2]])
		tri([t * A[0][0], t * A[2][0], t * A[3][0]], [(nb * A[0][1]).normalized(), (nb * A[2][1]).normalized(), (nb * A[3][1]).normalized()], f, typ, l, [w[0], w[2], w[3]], [e[0], e[2], e[3]])
	var ke := func(r: int, i: int) -> float: return 1.0 if r == 0 or r == nr - 1 or i == 0 or i == seg else 0.0
	for r in nr - 1:
		for i in seg: st.call([G.call(r, i, 0), G.call(r, i + 1, 0), G.call(r + 1, i + 1, 0), G.call(r + 1, i, 0)], [W[r][i], W[r][i + 1], W[r + 1][i + 1], W[r + 1][i]], [ke.call(r, i), ke.call(r, i + 1), ke.call(r + 1, i + 1), ke.call(r + 1, i)])
	if innen:
		for r in nr - 1:
			for i in seg: st.call([[I[r][i], -N[r][i]], [I[r][i + 1], -N[r][i + 1]], [I[r + 1][i + 1], -N[r + 1][i + 1]], [I[r + 1][i], -N[r + 1][i]]], [ofs, ofs, ofs, ofs])
	var um := []
	for i in seg: um.append([0, i])
	for r in nr - 1: um.append([r, seg])
	for i in seg: um.append([nr - 1, seg - i])
	for r in nr - 1: um.append([nr - 1 - r, 0])
	for k in um.size():
		var a: Array = um[k]; var z: Array = um[(k + 1) % um.size()]; var o := [ofs, ofs, ofs, ofs]
		st.call([G.call(a[0], a[1], 0), G.call(z[0], z[1], 0), G.call(z[0], z[1], 1), G.call(a[0], a[1], 1)], o)
		st.call([G.call(a[0], a[1], 1), G.call(z[0], z[1], 1), G.call(z[0], z[1], 2), G.call(a[0], a[1], 2)], o)
	if schatten:
		for r in nr - 1:
			var h := seg / 2
			for q in [[r, 0], [r, h], [r + 1, h], [r, 0], [r + 1, h], [r + 1, 0], [r, h], [r, seg], [r + 1, seg], [r, h], [r + 1, seg], [r + 1, h]]: sv.append(t * P[q[0]][q[1]])

# ---- Kantige Formen ----------------------------------------------------
# Geschlossener Koerper aus ebenen Flaechen. P = Ecken, F = Flaechen (gleicher Umlauf). Jede Flaeche bekommt einen schmalen Rand,
# dessen Normalen zur Nachbarflaeche laufen: sieht aus wie eine gebrochene Kante und kostet nur ebene Dreiecke.
func poly(t: Transform3D, P: Array, F: Array, f: Color, typ := LACK, k := -1.0, l := 0.0) -> void:
	versatz += 1; var ofs := Vector2(fmod(versatz * 0.377, 1.0), fmod(versatz * 0.619, 1.0)) * 2.0
	var vol := 0.0; var mi := Vector3.ZERO
	for p in P: mi += p / P.size()
	var FN := []; var VN := []; VN.resize(P.size()); VN.fill(Vector3.ZERO); var G := []
	for q in F:
		var z := []
		for i in q:
			if z.is_empty() or (P[i] as Vector3).distance_to(P[z[-1]]) > 0.002: z.append(i)
		if z.size() > 2 and (P[z[0]] as Vector3).distance_to(P[z[-1]]) < 0.002: z.pop_back()
		if z.size() < 3: continue
		var n0 := Vector3.ZERO
		for i in range(1, z.size() - 1): var cr: Vector3 = (P[z[i]] - P[z[0]]).cross(P[z[i + 1]] - P[z[0]]); n0 += cr; vol += (P[z[0]] - mi).dot(cr)
		if n0.length() < 1e-6: continue
		G.append(z); FN.append(n0.normalized())
	var nb := t.basis.inverse().transposed(); var um := vol < 0.0; var gr0 := t.basis.get_scale().x; var wurf := 0.0
	for p in P: wurf = maxf(wurf, (p as Vector3).distance_to(mi))
	for q in G.size():
		if um: G[q].reverse(); FN[q] = -FN[q]
		for i in G[q]: VN[i] += FN[q]
	for q in G.size():
		var z: Array = G[q]; var n0: Vector3 = FN[q]; var m := z.size(); var ax := 0 if absf(n0.x) > maxf(absf(n0.y), absf(n0.z)) else (1 if absf(n0.y) > absf(n0.z) else 2)
		var kurz := 1e9
		for i in m: kurz = minf(kurz, (P[z[i]] as Vector3).distance_to(P[z[(i + 1) % m]]))
		var kk := clampf(kurz * 0.16, 0.012, 0.055) if k < 0.0 else minf(k, kurz * 0.3); var fl := kurz * gr0 < 0.10 or fein < 0.3 or typ == GLAS; var I := []; var wn := (nb * n0).normalized()
		for i in m:
			var p: Vector3 = P[z[i]]; var a := n0.cross((p - P[z[(i + m - 1) % m]]).normalized()); var c1 := n0.cross(((P[z[(i + 1) % m]] as Vector3) - p).normalized())
			I.append(p if fl else p + (a + c1) / maxf(0.35, 1.0 + a.dot(c1)) * kk)
		var tr := []
		if m <= 4: tr = [0, 1, 2] if m == 3 else [0, 1, 2, 0, 2, 3]
		else:
			var u: Vector3 = ((P[z[1]] as Vector3) - P[z[0]]).normalized(); var w := n0.cross(u); var E := PackedVector2Array()
			for i in m: E.append(Vector2((P[z[i]] as Vector3).dot(u), (P[z[i]] as Vector3).dot(w)))
			tr = Array(Geometry2D.triangulate_polygon(E))
		for i in range(0, tr.size(), 3): tri([t * I[tr[i]], t * I[tr[i + 1]], t * I[tr[i + 2]]], [wn, wn, wn], Color(f.r, f.g, f.b, 0.0), typ, l, [_proj(I[tr[i]], ax, ofs), _proj(I[tr[i + 1]], ax, ofs), _proj(I[tr[i + 2]], ax, ofs)])
		if schatten and wurf * gr0 > 0.35:
			for i in tr: sv.append(t * P[z[i]])
		if fl: continue
		for i in m:
			var j := (i + 1) % m; var a: Vector3 = P[z[i]]; var c1: Vector3 = P[z[j]]; var na := (nb * (n0 * 0.5 + (VN[z[i]] as Vector3).normalized())).normalized(); var nc := (nb * (n0 * 0.5 + (VN[z[j]] as Vector3).normalized())).normalized()
			tri([t * a, t * c1, t * I[j]], [na, nc, wn], f, typ, l, [_proj(a, ax, ofs), _proj(c1, ax, ofs), _proj(I[j], ax, ofs)], [1.0, 1.0, 0.0]); tri([t * a, t * I[j], t * I[i]], [na, wn, wn], f, typ, l, [_proj(a, ax, ofs), _proj(I[j], ax, ofs), _proj(I[i], ax, ofs)], [1.0, 0.0, 0.0])
func _mantel(R: Array) -> Array:      # Ringe gleicher Eckenzahl -> [Ecken, Flaechen]
	var P := []; var F := []; var m: int = R[0].size()
	for r in R: P.append_array(r)
	for r in R.size() - 1:
		for i in m: F.append([r * m + i, r * m + (i + 1) % m, (r + 1) * m + (i + 1) % m, (r + 1) * m + i])
	var a := range(m); a.reverse(); F.append(a); F.append(range((R.size() - 1) * m, R.size() * m)); return [P, F]
# Seitenriss: P = [[z, y, halbe Breite], ...], quer ueber x
func riss(t: Transform3D, P: Array, f: Color, typ := LACK, k := -1.0, l := 0.0) -> void:
	var q := _mantel([P.map(func(p): return Vector3(-p[2], p[1], p[0])), P.map(func(p): return Vector3(p[2], p[1], p[0]))]); poly(t, q[0], q[1], f, typ, k, l)
# Vorderriss: P = [[x, y, halbe Tiefe, z], ...]; x wird mit xs gespiegelt
func front(t: Transform3D, P: Array, f: Color, xs := 1.0, typ := LACK, k := -1.0, l := 0.0) -> void:
	var q := _mantel([P.map(func(p): return Vector3(p[0] * xs, p[1], p[3] - p[2])), P.map(func(p): return Vector3(p[0] * xs, p[1], p[3] + p[2]))]); poly(t, q[0], q[1], f, typ, k, l)
# Schnitte uebereinander: R = [[y, [[x, z], ...] rechte Haelfte von vorn nach hinten], ...], links gespiegelt
func facett(t: Transform3D, R: Array, f: Color, typ := LACK, k := -1.0, l := 0.0) -> void:
	var L := []
	for r in R:
		var a: Array = r[1].map(func(p): return Vector3(p[0], r[0], p[1])); var e := a.duplicate(); e.reverse()
		for p in e:
			if absf(p.x) > 0.001: a.append(Vector3(-p.x, p.y, p.z))
		L.append(a)
	var q := _mantel(L); poly(t, q[0], q[1], f, typ, k, l)
static func acht(w: float, d: float, e: float, dz := 0.0) -> Array: return [[w - e, dz - d], [w, dz - d + e], [w, dz + d - e], [w - e, dz + d]]

func kasten(t: Transform3D, g: Vector3, f: Color, typ := LACK, k := -1.0, l := 0.0) -> void:
	keil(t, Vector2(g.x, g.z), Vector2(g.x, g.z), g.y, f, typ, Vector2.ZERO, k, l)

# Zylinder/Kegel mittig um t entlang Y, runde Seite, gebrochene Randkante
func rohr(t: Transform3D, r1: float, r2: float, h: float, f: Color, typ := METALL, seg := 12, l := 0.0, zu := true) -> void:
	seg = maxi(6, int(seg * fein))
	var k: float = min(min(r1, r2) * 0.14, h * 0.2)
	var nb := t.basis.inverse().transposed()
	if grob > 0.0: k = 0.0
	var ganz := k > 0.03
	if not ganz: k = 0.0      # ohne Fase schliesst der Deckel buendig ab, vorher stand er bis 3 cm vor dem Mantel (N3)
	var ringe := [[-0.5 * h, r1 - k], [-0.5 * h + k, r1], [0.5 * h - k, r2], [0.5 * h, r2 - k]]
	for i in seg:
		var a0 := TAU * i / seg; var a1 := TAU * (i + 1) / seg
		var d0 := Vector3(cos(a0), 0, sin(a0)); var d1 := Vector3(cos(a1), 0, sin(a1))
		for r in ([0, 1, 2] if ganz else [1]):
			var A = ringe[r]; var B = ringe[r + 1]
			var ny: float = [-1.0, (r1 - r2) / h, 1.0][r]
			var n0 := (nb * (d0 + Vector3(0, ny, 0))).normalized(); var n1 := (nb * (d1 + Vector3(0, ny, 0))).normalized()
			var p := [t * (d0 * A[1] + Vector3(0, A[0], 0)), t * (d1 * A[1] + Vector3(0, A[0], 0)), t * (d1 * B[1] + Vector3(0, B[0], 0)), t * (d0 * B[1] + Vector3(0, B[0], 0))]
			var w := [Vector2(a0 * r1, A[0]), Vector2(a1 * r1, A[0]), Vector2(a1 * r1, B[0]), Vector2(a0 * r1, B[0])]
			var ff := Color(f.r, f.g, f.b, 0.0 if r == 1 else 0.8)
			tri([p[0], p[1], p[2]], [n0, n1, n1], ff, typ, l, [w[0], w[1], w[2]])
			tri([p[0], p[2], p[3]], [n0, n1, n0], ff, typ, l, [w[0], w[2], w[3]])
		if zu:
			for s in 2:
				var R = ringe[3 * s]; var no := (nb * Vector3(0, 1 if s else -1, 0)).normalized()
				var m := t * Vector3(0, R[0], 0)
				tri([m, t * (d0 * R[1] + Vector3(0, R[0], 0)), t * (d1 * R[1] + Vector3(0, R[0], 0))], [no, no, no], Color(f.r, f.g, f.b, 0.0), typ, l, [Vector2(0, 0), Vector2(d0.x, d0.z) * R[1], Vector2(d1.x, d1.z) * R[1]])
	if schatten and (grob == 0.0 or max(r1, r2) * t.basis.get_scale().x > 0.25):
		for i in 6:
			var d0 := Vector3(cos(TAU * i / 6.0), 0, sin(TAU * i / 6.0)); var d1 := Vector3(cos(TAU * (i + 1) / 6.0), 0, sin(TAU * (i + 1) / 6.0))
			var u := Vector3(0, 0.5 * h, 0)
			for q in [d0 * r1 - u, d1 * r2 + u, d1 * r1 - u, d0 * r1 - u, d0 * r2 + u, d1 * r2 + u]: sv.append(t * q)

# Transform mittig zwischen a und b, Y zeigt von a nach b, -Z moeglichst nach vorn
static func zw(a: Vector3, b: Vector3, vor := Vector3(0, 0, -1)) -> Transform3D:
	var y := (b - a).normalized()
	var x := y.cross(-vor)
	if x.length() < 0.05: x = y.cross(Vector3.UP)
	x = x.normalized()
	return Transform3D(Basis(x, y, x.cross(y)), (a + b) * 0.5)

func stab(a: Vector3, b: Vector3, r: float, f: Color, typ := METALL, seg := 8, l := 0.0) -> void:
	rohr(zw(a, b), r, r, a.distance_to(b), f, typ, seg, l)

# Hydraulikzylinder: dicke Huelse, blanke Kolbenstange
func kolben(a: Vector3, b: Vector3, r: float, k2 := -1) -> void:   # k2 = Knochen am Ende b (Anfang a haengt an kn)
	var m := a.lerp(b, 0.55); kn2 = k2; ka = a; kb = b; var ss := schatten; schatten = false
	stab(a, m, r, Color(0.13, 0.13, 0.14), METALL, 8)
	stab(m, b, r * 0.55, Color(0.85, 0.86, 0.88), METALL, 6)
	kn2 = -1; schatten = ss

# Ort und Richtung auf einer Schale (Ringe wie bei loft): q = Ring (auch dazwischen), w = Winkel in Grad. Y zeigt nach aussen
static func auf(R: Array, q: float, w: float, plus := 0.0) -> Transform3D:
	var i := clampi(int(q), 0, R.size() - 2); var u := q - i; var a := deg_to_rad(w); var A: Array = R[i]; var B: Array = R[i + 1]
	var p := _rp(A, a, plus).lerp(_rp(B, a, plus), u); var tu := _rp(A, a + 0.1, plus).lerp(_rp(B, a + 0.1, plus), u) - _rp(A, a - 0.1, plus).lerp(_rp(B, a - 0.1, plus), u)
	var tv := (_rp(B, a, plus) - _rp(A, a, plus)) * signf(B[0] - A[0]); var y := tv.cross(tu).normalized(); var x := tu.normalized()
	return Transform3D(Basis(x, y, x.cross(y)), p)
# Aufkleber, der sich der Schale anschmiegt: Ringe q0..q1, Winkel w0..w1
func aufkleber(t: Transform3D, R: Array, q0: float, q1: float, w0: float, w1: float, plus: float, nr: int, f := Color.WHITE, nx := 4, ny := 2) -> void:
	var nb := t.basis.inverse().transposed(); var hoch: bool = R[-1][0] > R[0][0]; var P := []; var N := []; var W := []
	for j in ny + 1:
		for i in nx + 1:
			var u := float(i) / nx; var h := float(j) / ny; var T := auf(R, lerpf(q0, q1, h), lerpf(w0, w1, u), plus)
			P.append(t * (T.origin + T.basis.y * 0.012)); N.append((nb * T.basis.y).normalized()); W.append(Vector2((nr % 4) * 0.25 + 0.25 * (1.0 - u), (nr / 4) * 0.25 + 0.25 * (1.0 - h if hoch else h)))
	for j in ny:
		for i in nx:
			var a := j * (nx + 1) + i; var c4 := [a, a + 1, a + nx + 2, a + nx + 1]
			for k in [[0, 1, 2], [0, 2, 3]]: tri([P[c4[k[0]]], P[c4[k[1]]], P[c4[k[2]]]], [N[c4[k[0]]], N[c4[k[1]]], N[c4[k[2]]]], Color(f.r, f.g, f.b, 0.0), BILD, 0.0, [W[c4[k[0]]], W[c4[k[1]]], W[c4[k[2]]]])
# Bolzenkoepfe auf einer Schale, orte = [[Ring, Winkel], ...]
func bolzen(t: Transform3D, R: Array, orte: Array, plus: float, r: float, f := Color(0.62, 0.64, 0.67)) -> void:
	var alt := schatten; schatten = false; var fa := fein; fein = 0.375
	for o in orte: dreh(t * auf(R, o[0], o[1], plus), [[r, -r * 0.3], [r * 0.92, r * 0.42], [r * 0.45, r * 0.60], [0.001, r * 0.60]], f, METALL, 16)
	schatten = alt; fein = fa
func bild(t: Transform3D, g: Vector2, nr: int, f := Color.WHITE) -> void:   # Abziehbild, schaut nach -Z von t
	var x0 := (nr % 4) * 0.25; var y0 := (nr / 4) * 0.25
	var p := [t * Vector3(g.x * 0.5, g.y * 0.5, 0), t * Vector3(-g.x * 0.5, g.y * 0.5, 0), t * Vector3(-g.x * 0.5, -g.y * 0.5, 0), t * Vector3(g.x * 0.5, -g.y * 0.5, 0)]
	vier(p, (t.basis * Vector3(0, 0, -1)).normalized(), Color(f.r, f.g, f.b, 0), BILD, 0.0, [Vector2(x0, y0), Vector2(x0 + 0.25, y0), Vector2(x0 + 0.25, y0 + 0.25), Vector2(x0, y0 + 0.25)])

# Kulissenbild (ARK-104): Rechteck welt (x links, y unten, Meter) in der Ebene z = tiefe von t, schaut nach -Z; uv = Ausschnitt im Atlas (0..1).
# Die Kamera schaut nach +Z, links im Bild liegt also +X.
func kulisse(t: Transform3D, welt: Rect2, uv_: Rect2, tiefe := 0.0) -> void:
	var x0 := welt.position.x; var x1 := welt.end.x; var y0 := welt.position.y; var y1 := welt.end.y
	vier([t * Vector3(x1, y1, tiefe), t * Vector3(x0, y1, tiefe), t * Vector3(x0, y0, tiefe), t * Vector3(x1, y0, tiefe)], (t.basis * Vector3(0, 0, -1)).normalized(), Color.WHITE, KULISSE, 0.0, [uv_.position, Vector2(uv_.end.x, uv_.position.y), uv_.end, Vector2(uv_.position.x, uv_.end.y)])

# Schatten-Ecken bekommen ihren Knochen gesammelt: jeder Aufruf merkt sich nur, bis wohin er reicht
var _sk := []
func knochen(k: int) -> void:
	_sk.append([sv.size(), kn]); kn = k
func _schattenknochen() -> PackedInt32Array:
	_sk.append([sv.size(), kn]); var o := PackedInt32Array(); var a := 0
	for e in _sk:
		for i in range(a, e[0]): o.append(e[1]); o.append(0); o.append(0); o.append(0)
		a = e[0]
	_sk = []; return o
func netz(mit_knochen := false, mit_ort := false) -> ArrayMesh:
	var m := ArrayMesh.new(); var a := []; a.resize(Mesh.ARRAY_MAX)
	a[Mesh.ARRAY_VERTEX] = v; a[Mesh.ARRAY_NORMAL] = n; a[Mesh.ARRAY_COLOR] = c; a[Mesh.ARRAY_TEX_UV] = uv; a[Mesh.ARRAY_TEX_UV2] = u2
	if mit_knochen: a[Mesh.ARRAY_BONES] = bo; a[Mesh.ARRAY_WEIGHTS] = gw
	var art := 0
	if mit_ort:      # Ruhelage je Ecke: Lackmuster kleben am Mech und wandern nicht
		var o := PackedFloat32Array(); o.resize(v.size() * 3)
		for i in v.size(): o[i * 3] = v[i].x; o[i * 3 + 1] = v[i].y; o[i * 3 + 2] = v[i].z
		a[Mesh.ARRAY_CUSTOM0] = o; art = Mesh.ARRAY_CUSTOM_RGB_FLOAT << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT
	m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a, [], {}, art); return m
func schattennetz(mit_knochen := false) -> ArrayMesh:
	var m := ArrayMesh.new(); var a := []; a.resize(Mesh.ARRAY_MAX); a[Mesh.ARRAY_VERTEX] = sv
	if mit_knochen:
		sbo = _schattenknochen(); var g := PackedFloat32Array(); g.resize(sbo.size())
		for i in sv.size(): g[i * 4] = 1.0
		a[Mesh.ARRAY_BONES] = sbo; a[Mesh.ARRAY_WEIGHTS] = g
	m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a); return m
# Alle Dreiecke bestimmter Knochen als eigenes Netz (abgefallene Teile), um den Punkt mitte verschoben
func teilnetz(kn_liste: Array, mitte: Vector3) -> ArrayMesh:
	var a := []; a.resize(Mesh.ARRAY_MAX); var V := PackedVector3Array(); var N := PackedVector3Array(); var C := PackedColorArray(); var U := PackedVector2Array(); var W := PackedVector2Array()
	for i in range(0, v.size(), 3):
		if bo[i * 4] in kn_liste:
			for j in 3: V.append(v[i + j] - mitte); N.append(n[i + j]); C.append(c[i + j]); U.append(uv[i + j]); W.append(u2[i + j])
	if V.is_empty(): return null
	a[Mesh.ARRAY_VERTEX] = V; a[Mesh.ARRAY_NORMAL] = N; a[Mesh.ARRAY_COLOR] = C; a[Mesh.ARRAY_TEX_UV] = U; a[Mesh.ARRAY_TEX_UV2] = W
	var m := ArrayMesh.new(); m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a); return m
# Schattennetz bestimmter Knochen (abgefallene Teile)
func teilschatten(kn_liste: Array, mitte: Vector3) -> ArrayMesh:
	var a := []; a.resize(Mesh.ARRAY_MAX); var V := PackedVector3Array()
	for i in sv.size():
		if sbo[i * 4] in kn_liste: V.append(sv[i] - mitte)
	if V.is_empty(): return null
	a[Mesh.ARRAY_VERTEX] = V; var m := ArrayMesh.new(); m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a); return m
# Netz ohne bestimmte Knochen: abgefallene Teile kosten am Mech nichts mehr
func netz_ohne(weg: Array, mit_ort := false) -> ArrayMesh:
	var q = get_script().new()
	var ab := {}
	for k in weg: ab[k] = true
	for i in range(0, v.size(), 3):
		if ab.has(bo[i * 4]): continue
		q.v.append_array(v.slice(i, i + 3)); q.n.append_array(n.slice(i, i + 3)); q.c.append_array(c.slice(i, i + 3)); q.uv.append_array(uv.slice(i, i + 3)); q.u2.append_array(u2.slice(i, i + 3)); q.bo.append_array(bo.slice(i * 4, i * 4 + 12)); q.gw.append_array(gw.slice(i * 4, i * 4 + 12))
	return q.netz(true, mit_ort)
func rein(eltern: Node3D, mat: Material) -> void:
	var i := MeshInstance3D.new(); i.mesh = netz(); i.material_override = mat; i.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; eltern.add_child(i)
	if sv.size() > 0:
		var s := MeshInstance3D.new(); s.mesh = schattennetz(); s.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY
		var mm := StandardMaterial3D.new(); mm.cull_mode = BaseMaterial3D.CULL_DISABLED; s.material_override = mm; eltern.add_child(s)
