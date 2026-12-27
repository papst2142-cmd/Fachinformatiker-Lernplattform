# Baukasten fuer die Ansichtsprobe: sammelt Dreiecke mit Farbe, Leuchten und Glanz
# und macht daraus EIN Netz (ein Zeichenaufruf je Material).
class_name Bau
extends RefCounted

var v := PackedVector3Array()
var n := PackedVector3Array()
var c := PackedColorArray()
var u2 := PackedVector2Array()

static var _obj := {}

func dreieck(a: Vector3, b: Vector3, d: Vector3, f: Color, leucht := 0.0, glanz := 0.0, mitte = null) -> void:
	var nn := (b - a).cross(d - a)
	if nn.length_squared() < 1e-14:
		return
	nn = nn.normalized()
	if mitte != null and nn.dot((a + b + d) / 3.0 - mitte) < 0.0:
		nn = -nn
	var fl := f.srgb_to_linear()
	for p in [a, b, d]:
		v.append(p); n.append(nn); c.append(fl); u2.append(Vector2(leucht, glanz))

# Alles bisher Gebaute um 180 Grad drehen (Front nach +Z, zur Grundstellung der Spielkamera hin).
func umdrehen() -> void:
	for i in v.size():
		v[i] = Vector3(-v[i].x, v[i].y, -v[i].z)
		n[i] = Vector3(-n[i].x, n[i].y, -n[i].z)

func viereck(a: Vector3, b: Vector3, d: Vector3, e: Vector3, f: Color, leucht := 0.0, glanz := 0.0, mitte = null) -> void:
	dreieck(a, b, d, f, leucht, glanz, mitte)
	dreieck(a, d, e, f, leucht, glanz, mitte)

# Kegelstumpf/Zylinder entlang der lokalen Y-Achse, Boden bei y=0.
func zyl(t: Transform3D, r_u: float, r_o: float, hoehe: float, seg: int, f: Color, leucht := 0.0, glanz := 0.0, deckel := true, f_oben = null) -> void:
	var m := t * Vector3(0, hoehe * 0.5, 0)
	var fo: Color = f if f_oben == null else f_oben
	for i in seg:
		var w0 := TAU * i / seg
		var w1 := TAU * (i + 1) / seg
		var a := t * Vector3(cos(w0) * r_u, 0, sin(w0) * r_u)
		var b := t * Vector3(cos(w1) * r_u, 0, sin(w1) * r_u)
		var d := t * Vector3(cos(w1) * r_o, hoehe, sin(w1) * r_o)
		var e := t * Vector3(cos(w0) * r_o, hoehe, sin(w0) * r_o)
		if r_o > 0.0001:
			viereck(a, b, d, e, f, leucht, glanz, m)
			if deckel:
				dreieck(t * Vector3(0, hoehe, 0), e, d, fo, leucht, glanz, m)
		else:
			dreieck(a, b, t * Vector3(0, hoehe, 0), f, leucht, glanz, m)
		if deckel:
			dreieck(t * Vector3(0, 0, 0), a, b, f, leucht, glanz, m)

func quader(t: Transform3D, gr: Vector3, f: Color, leucht := 0.0, glanz := 0.0) -> void:
	var h := gr * 0.5
	var p := []
	for i in 8:
		p.append(t * Vector3(h.x * (1 if i & 1 else -1), h.y * (1 if i & 2 else -1), h.z * (1 if i & 4 else -1)))
	var m := t * Vector3.ZERO
	for q in [[0, 1, 3, 2], [4, 5, 7, 6], [0, 1, 5, 4], [2, 3, 7, 6], [0, 2, 6, 4], [1, 3, 7, 5]]:
		viereck(p[q[0]], p[q[1]], p[q[2]], p[q[3]], f, leucht, glanz, m)

# Kantige Kugel (Low-Poly), Form ueber die Basis von t.
func kugel(t: Transform3D, f: Color, ringe := 4, teile := 7, leucht := 0.0, glanz := 0.0) -> void:
	var m := t * Vector3.ZERO
	var pkt := []
	for r in ringe + 1:
		var th := PI * r / ringe
		var reihe := []
		for s in teile:
			var ph := TAU * s / teile + (0.5 if r % 2 else 0.0) * TAU / teile
			reihe.append(t * Vector3(sin(th) * cos(ph), cos(th), sin(th) * sin(ph)))
		pkt.append(reihe)
	for r in ringe:
		for s in teile:
			var s1 := (s + 1) % teile
			if r == 0:
				dreieck(pkt[0][0], pkt[1][s], pkt[1][s1], f, leucht, glanz, m)
			elif r == ringe - 1:
				dreieck(pkt[r][s], pkt[r][s1], pkt[ringe][0], f, leucht, glanz, m)
			else:
				viereck(pkt[r][s], pkt[r][s1], pkt[r + 1][s1], pkt[r + 1][s], f, leucht, glanz, m)

# Kristall: Spitze unten, Schaft, Spitze oben (entlang Y).
func kristall(t: Transform3D, r: float, schaft: float, spitze: float, seg: int, f: Color, leucht := 1.0, glanz := 1.0, unten := -1.0) -> void:
	if unten < 0.0:
		unten = r * 0.8
	var m := t * Vector3(0, schaft * 0.5, 0)
	var top := t * Vector3(0, schaft + spitze, 0)
	var bot := t * Vector3(0, -unten, 0)
	for i in seg:
		var w0 := TAU * i / seg
		var w1 := TAU * (i + 1) / seg
		var a := t * Vector3(cos(w0) * r, 0, sin(w0) * r)
		var b := t * Vector3(cos(w1) * r, 0, sin(w1) * r)
		var d := t * Vector3(cos(w1) * r, schaft, sin(w1) * r)
		var e := t * Vector3(cos(w0) * r, schaft, sin(w0) * r)
		var hell := f.lightened(0.18 * float(i % 2))
		viereck(a, b, d, e, hell, leucht, glanz, m)
		dreieck(e, d, top, hell.lightened(0.1), leucht, glanz, m)
		dreieck(a, b, bot, hell.darkened(0.15), leucht, glanz, m)

# Flache Flaeche aus Punkten (Faecher um den ersten Punkt), z. B. Fluegelhaut.
func faecher(pkt: Array, f: Color, leucht := 0.0, glanz := 0.0) -> void:
	for i in range(1, pkt.size() - 1):
		dreieck(pkt[0], pkt[i], pkt[i + 1], f, leucht, glanz)

# Glied von a nach b (Bein, Hals, Ast) als kantiger Kegelstumpf.
func glied(a: Vector3, b: Vector3, r_a: float, r_b: float, f: Color, seg := 5, leucht := 0.0) -> void:
	var y := b - a
	var l := y.length()
	if l < 0.0001:
		return
	y /= l
	var x := y.cross(Vector3.UP if absf(y.y) < 0.95 else Vector3.RIGHT).normalized()
	var z := x.cross(y)
	zyl(Transform3D(Basis(x, y, z), a), r_a, r_b, l, seg, f, leucht)

static func lade_obj(name: String) -> Array:
	if _obj.has(name):
		return _obj[name]
	var farben := {}
	var mt := FileAccess.open("res://daten/obj/%s.mtl" % name, FileAccess.READ)
	var akt := ""
	if mt:
		while not mt.eof_reached():
			var z := mt.get_line().strip_edges().split(" ", false)
			if z.size() >= 2 and z[0] == "newmtl":
				akt = z[1]
			elif z.size() >= 4 and z[0] == "Kd":
				farben[akt] = Color(float(z[1]), float(z[2]), float(z[3]))
	var pos := []
	var nor := []
	var flaechen := []  # [ [p0,p1,p2], normal, material ]
	var f := FileAccess.open("res://daten/obj/%s.obj" % name, FileAccess.READ)
	var mat := ""
	while not f.eof_reached():
		var z := f.get_line().strip_edges().split(" ", false)
		if z.is_empty():
			continue
		match z[0]:
			"v": pos.append(Vector3(float(z[1]), float(z[2]), float(z[3])))
			"vn": nor.append(Vector3(float(z[1]), float(z[2]), float(z[3])))
			"usemtl": mat = z[1]
			"f":
				var idx := []
				var nsum := Vector3.ZERO
				for k in range(1, z.size()):
					var teile := z[k].split("/")
					idx.append(int(teile[0]) - 1)
					if teile.size() >= 3 and teile[2] != "":
						nsum += nor[int(teile[2]) - 1]
				for k in range(1, idx.size() - 1):
					flaechen.append([pos[idx[0]], pos[idx[k]], pos[idx[k + 1]], nsum, farben.get(mat, Color(0.5, 0.5, 0.5)), mat])
	_obj[name] = flaechen
	return flaechen

# OBJ-Modell (Quaternius CC0) einsetzen; farbe_tausch: Materialname -> neue Farbe.
func obj(name: String, t: Transform3D, farbe_tausch := {}, leucht := 0.0) -> void:
	for fl in lade_obj(name):
		var a: Vector3 = t * fl[0]
		var b: Vector3 = t * fl[1]
		var d: Vector3 = t * fl[2]
		var fa: Color = fl[4]
		if farbe_tausch.has(fl[5]):
			fa = farbe_tausch[fl[5]].srgb_to_linear()
		elif farbe_tausch.has("*"):
			fa = farbe_tausch["*"].srgb_to_linear()
		var nn := (b - a).cross(d - a)
		if nn.length_squared() < 1e-14:
			continue
		nn = nn.normalized()
		var soll: Vector3 = t.basis * fl[3]
		if soll.length_squared() > 0.0 and nn.dot(soll) < 0.0:
			nn = -nn
		for p in [a, b, d]:
			v.append(p); n.append(nn); c.append(fa); u2.append(Vector2(leucht, 0.0))

func anzahl() -> int:
	return v.size() / 3

func netz() -> ArrayMesh:
	var m := ArrayMesh.new()
	if v.is_empty():
		return m
	var arr := []
	arr.resize(Mesh.ARRAY_MAX)
	arr[Mesh.ARRAY_VERTEX] = v
	arr[Mesh.ARRAY_NORMAL] = n
	arr[Mesh.ARRAY_COLOR] = c
	arr[Mesh.ARRAY_TEX_UV2] = u2
	m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arr)
	return m
