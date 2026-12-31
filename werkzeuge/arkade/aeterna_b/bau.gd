# Baukasten fuer die Ansichtsprobe: sammelt Dreiecke mit Farbe, Leuchten und Glanz
# und macht daraus EIN Netz (ein Zeichenaufruf je Material).
class_name Bau
extends RefCounted

var v := PackedVector3Array()
var n := PackedVector3Array()
var c := PackedColorArray()
var u2 := PackedVector2Array()
var u1 := PackedVector2Array()

# Stoff der naechsten Dreiecke fuer welt.gdshader (Zeichnung aus stoffe.png) und Richtung der Maserung auf waagrechten Flaechen.
# Leuchtendes und Glaenzendes bleibt glatt. Tuerme und Sockel bekommen keinen Stoff (netze.gd nimmt ihn nicht mit).
enum {GLATT, FELS, HOLZ, LAUB, MAUER}
var stoff := GLATT
var maserung := 0.0

# Boden unter der Welt (Hoehe an x, z). Gesetzt nur fuer Welt-Bauten, nie fuer Figuren-Vorlagen.
# Die Kamera ist immer ueber dem Boden und der Boden ist undurchsichtig: Dreiecke, die ganz im Boden
# liegen oder am Boden nach unten zeigen, sind nie zu sehen und werden gar nicht erst angelegt.
var boden: Callable
var weggelassen := 0
# AE-61: Form ohne Mehrkosten. facette = kleine Helligkeitsunterschiede je Flaeche (aus der Normalen, darum bei beiden
# Dreiecken einer ebenen Flaeche gleich), verlauf = Flaechen nach oben heller, nach unten dunkler. 0 = wie bisher.
var facette := 0.0
var verlauf := 0.0

func dreieck(a: Vector3, b: Vector3, d: Vector3, f: Color, leucht := 0.0, glanz := 0.0, mitte = null) -> void:
	var nn := (b - a).cross(d - a)
	if nn.length_squared() < 1e-14:
		return
	nn = nn.normalized()
	if mitte != null and nn.dot((a + b + d) / 3.0 - mitte) < 0.0:
		nn = -nn
	if boden.is_valid():
		var ha: float = boden.call(a.x, a.z)
		var hb: float = boden.call(b.x, b.z)
		var hd: float = boden.call(d.x, d.z)
		var tief := a.y <= ha - 0.05 and b.y <= hb - 0.05 and d.y <= hd - 0.05
		var unten := nn.y < -0.5 and a.y <= ha + 0.02 and b.y <= hb + 0.02 and d.y <= hd + 0.02
		if tief or unten:
			weggelassen += 1
			return
	if leucht <= 0.0 and (facette > 0.0 or verlauf > 0.0):
		var h := fposmod(sin(snappedf(nn.x, 0.02) * 127.1 + snappedf(nn.y, 0.02) * 311.7 + snappedf(nn.z, 0.02) * 74.7) * 437.58, 1.0)
		var hell := 1.0 + verlauf * nn.y + facette * (h * 2.0 - 1.0)
		f = Color(minf(f.r * hell, 1.0), minf(f.g * hell, 1.0), minf(f.b * hell, 1.0), f.a)
	var fl := f.srgb_to_linear()
	for p in [a, b, d]:
		v.append(p); n.append(nn); c.append(fl); u2.append(Vector2(leucht, glanz))
		u1.append(Vector2(stoff if leucht <= 0.0 and glanz <= 0.0 else GLATT, maserung))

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
func glied(a: Vector3, b: Vector3, r_a: float, r_b: float, f: Color, seg := 5, leucht := 0.0, deckel := true) -> void:
	var y := b - a
	var l := y.length()
	if l < 0.0001:
		return
	y /= l
	var x := y.cross(Vector3.UP if absf(y.y) < 0.95 else Vector3.RIGHT).normalized()
	var z := x.cross(y)
	zyl(Transform3D(Basis(x, y, z), a), r_a, r_b, l, seg, f, leucht, 0.0, deckel)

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
	arr[Mesh.ARRAY_TEX_UV] = u1
	arr[Mesh.ARRAY_TEX_UV2] = u2
	m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arr)
	return m

# Netz mit Godots eigener Detailstufe (LOD): gleiche Ecken zusammenfassen, dann vereinfachte Stufen
# erzeugen lassen. Godot waehlt je Bild die Stufe, deren Fehler unter einem Bildpunkt bleibt.
func netz_lod() -> ArrayMesh:
	var roh := netz()
	if roh.get_surface_count() == 0:
		return roh
	var st := SurfaceTool.new()
	st.create_from(roh, 0)
	st.index()
	var am := st.commit()
	var im := ImporterMesh.new()
	im.add_surface(am.surface_get_primitive_type(0), am.surface_get_arrays(0), [], {}, null, "", am.surface_get_format(0))
	im.generate_lods(25, 60, [])
	return im.get_mesh()

# Netz auf eine fruehere Dreieckszahl zuruecksetzen (z. B. ein Natur-Teil wieder wegnehmen, das einen Sockel beruehrt)
func zurueck(dreiecke: int) -> void:
	var k := dreiecke * 3
	v.resize(k); n.resize(k); c.resize(k); u2.resize(k); u1.resize(k)
