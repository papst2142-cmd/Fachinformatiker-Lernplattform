# Netze fuer das Spielfeld: gleiche Ecken zusammenfassen, Zusatzangaben je Ecke (CUSTOM0 bis CUSTOM2) mitfuehren und die
# Detailstufen von Godot als EIGENE Netze ablegen. Noetig, weil das Spiel alle Tuerme zu einem Netz und alle Wesen einer Art
# zu einem MultiMesh zusammenfasst: dort waehlt Godot keine Detailstufe je Stueck, das Spiel sucht sie selbst aus.
class_name Netze
extends RefCounted

const FERN := 0.32     # groebste Fassung, deren Fehler (Godots Mass der Detailstufe) hoechstens so gross ist
const GROB := 0.6      # ebenso fuer den Schatten: noch groebere Fassungen haben keinen erkennbaren Umriss mehr

# b = Dreiecke, eigen = je Zusatzkanal ein PackedVector3Array mit einem Wert je Ecke von b
static func felder(b: Bau, eigen: Array) -> Array:
	var platz := {}
	var arr := []
	arr.resize(Mesh.ARRAY_MAX)
	var v := PackedVector3Array()
	var n := PackedVector3Array()
	var c := PackedColorArray()
	var u2 := PackedVector2Array()
	var idx := PackedInt32Array()
	var zusatz := []
	for e in eigen:
		zusatz.append(PackedFloat32Array())
	for i in b.v.size():
		var schluessel := [b.v[i].snappedf(0.0001), b.n[i].snappedf(0.001), b.c[i], b.u2[i]]
		for e in eigen:
			schluessel.append(e[i].snappedf(0.0001))
		var k: int = platz.get(schluessel, -1)
		if k < 0:
			k = v.size()
			platz[schluessel] = k
			v.append(b.v[i]); n.append(b.n[i]); c.append(b.c[i]); u2.append(b.u2[i])
			for e in eigen.size():
				var w: Vector3 = eigen[e][i]
				zusatz[e].append_array([w.x, w.y, w.z])
		idx.append(k)
	arr[Mesh.ARRAY_VERTEX] = v
	arr[Mesh.ARRAY_NORMAL] = n
	arr[Mesh.ARRAY_COLOR] = c
	arr[Mesh.ARRAY_TEX_UV2] = u2
	arr[Mesh.ARRAY_INDEX] = idx
	for e in zusatz.size():
		arr[Mesh.ARRAY_CUSTOM0 + e] = zusatz[e]
	return arr

static func format(kanaele: int) -> int:
	var f := 0
	for e in kanaele:
		f |= Mesh.ARRAY_CUSTOM_RGB_FLOAT << (Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT + e * Mesh.ARRAY_FORMAT_CUSTOM_BITS)
	return f

static func netz(arr: Array, kanaele: int) -> ArrayMesh:
	var m := ArrayMesh.new()
	m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arr, [], {}, format(kanaele))
	return m

# [voll, fern, grob]: Felder mit denselben Ecken, nur die Dreiecksliste wird kuerzer (grob = nur fuer den Schatten)
static func stufen(arr: Array, kanaele: int) -> Array:
	var im := ImporterMesh.new()
	im.add_surface(Mesh.PRIMITIVE_TRIANGLES, arr, [], {}, null, "", format(kanaele))
	im.generate_lods(25, 60, [])
	var fern: PackedInt32Array = arr[Mesh.ARRAY_INDEX]
	var grob := fern
	for l in im.get_surface_lod_count(0):
		var idx := im.get_surface_lod_indices(0, l)
		if idx.size() < fern.size() and im.get_surface_lod_size(0, l) <= FERN:
			fern = idx
		if idx.size() < grob.size() and im.get_surface_lod_size(0, l) <= GROB:
			grob = idx
	return [arr, _knapp(arr, fern, kanaele), _knapp(arr, grob, kanaele)]

# Netz nur fuer den Schatten: allein die Seiten, die zur Sonne zeigen. Bei geschlossenen Koerpern ist das derselbe Schatten mit halb so vielen
# Dreiecken. Leuchtendes (Risse, Kristalle) bleibt ganz, dort gibt es einzelne Flaechen. dreh = Drehung der Sonne in Grad wie im Spiel.
static func schatten(b: Bau, dreh: Vector3) -> ArrayMesh:
	var sonne := Basis.from_euler(dreh * PI / 180.0).z
	var platz := {}
	var arr := []
	arr.resize(Mesh.ARRAY_MAX)
	var v := PackedVector3Array()
	var idx := PackedInt32Array()
	for i in b.v.size():
		if b.n[i].dot(sonne) <= 0.0 and b.u2[i].x <= 0.0:
			continue
		var k := b.v[i].snappedf(0.0001)
		if not platz.has(k):
			platz[k] = v.size()
			v.append(k)
		idx.append(platz[k])
	arr[Mesh.ARRAY_VERTEX] = v
	arr[Mesh.ARRAY_INDEX] = idx
	return netz(arr, 0)

# nur die Ecken behalten, die idx noch braucht
static func _knapp(arr: Array, idx: PackedInt32Array, kanaele: int) -> Array:
	var neu := {}
	var liste := PackedInt32Array()
	var i2 := PackedInt32Array()
	for i in idx:
		if not neu.has(i):
			neu[i] = liste.size()
			liste.append(i)
		i2.append(neu[i])
	var aus := arr.duplicate()
	for feld in [Mesh.ARRAY_VERTEX, Mesh.ARRAY_NORMAL, Mesh.ARRAY_COLOR, Mesh.ARRAY_TEX_UV, Mesh.ARRAY_TEX_UV2]:
		var alt = arr[feld]
		if alt == null:
			continue
		var f = alt.duplicate()
		f.resize(liste.size())
		for j in liste.size():
			f[j] = alt[liste[j]]
		aus[feld] = f
	for e in kanaele:
		var alt: PackedFloat32Array = arr[Mesh.ARRAY_CUSTOM0 + e]
		var f := PackedFloat32Array()
		for i in liste:
			f.append_array([alt[i * 3], alt[i * 3 + 1], alt[i * 3 + 2]])
		aus[Mesh.ARRAY_CUSTOM0 + e] = f
	aus[Mesh.ARRAY_INDEX] = i2
	return aus

static func dreiecke(arr: Array) -> int:
	return arr[Mesh.ARRAY_INDEX].size() / 3
