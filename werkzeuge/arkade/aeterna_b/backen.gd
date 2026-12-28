# Backt Modelle und Karten von "Die Drachen" (Teil B): godot --headless --path <projekt> -s backen.gd -- <zielordner>
# modelle.res (MeshLibrary: Tuerme je Stufe, leerer Sockel, Wesen, Drachen, Kartenteile, Insel der Missionskarte), karte_<name>.json, maske_<name>.png und
# modelle.json (Muendung, Drehpunkt und Dreiecke je Modell). Tuerme, Sockel und Wesen gibt es dreimal: voll, _fern und _grob (Schatten).
# Turm: CUSTOM0 = Drehpunkt x/z und ob das Teil zum Ziel mitdreht (Schuetzen, Rohr). Wesen: CUSTOM0 bis CUSTOM2 = Orte der Schritte 1 bis 3. Das Spiel-Paket enthaelt damit nur Daten, keinen GDScript-Code.
extends SceneTree

const PHASEN := 4
const TUERME := ["kristall", "bogen", "kanone", "gift", "wache"]
const WESEN := ["schatten", "laeufer", "schleicher"]
const DRACHEN := {"aris": [Color(0.6, 0.45, 0.95), Color(0.92, 0.85, 1.0)], "veyra": [Color(0.28, 0.62, 0.22), Color(0.7, 1.0, 0.35)]}
const SCHLEICHER_DECKKRAFT := 0.45

var lib := MeshLibrary.new()
var angaben := {}
var fehler := 0

func dazu(name: String, netz: ArrayMesh, dreiecke: int, mehr := {}) -> void:
	var n := lib.get_item_list().size()
	lib.create_item(n)
	lib.set_item_name(n, name)
	lib.set_item_mesh(n, netz)
	if dreiecke == 0:
		fehler += 1
	angaben[name] = {"dreiecke": dreiecke}
	angaben[name].merge(mehr)
	print("MODELL %s dreiecke=%d" % [name, dreiecke])

# Drei Fassungen eines Modells ablegen
func dazu_stufen(name: String, b: Bau, eigen: Array, mehr := {}) -> void:
	var st := Netze.stufen(Netze.felder(b, eigen), eigen.size())
	for i in 3:
		dazu(name + ["", "_fern", "_grob"][i], Netze.netz(st[i], eigen.size()), Netze.dreiecke(st[i]), mehr if i == 0 else {})

# Je Ecke eines Turms: (Drehpunkt x, Drehpunkt z, dreht mit 0/1); dazu der Drehpunkt des Teils, aus dem der Schuss kommt
func turmdrehung(b: Bau, art: String, stufe: int) -> Array:
	var aus := PackedVector3Array()
	aus.resize(b.v.size())
	var punkt := Vector2.ZERO
	var drehend := 0
	for t in Figuren.turm_teile:
		var name: String = t[0]
		if not (name.begins_with("mensch") and art == "bogen") and name != "rohr":
			continue
		var p := Vector2.ZERO
		if name != "rohr":
			# Drehpunkt eines Menschen = Mitte seiner Fuesse (die untersten 15 cm)
			var tief := INF
			for i in range(t[1] * 3, t[2] * 3):
				tief = minf(tief, b.v[i].y)
			var n := 0
			for i in range(t[1] * 3, t[2] * 3):
				if b.v[i].y < tief + 0.15:
					p += Vector2(b.v[i].x, b.v[i].z)
					n += 1
			p /= n
		for i in range(t[1] * 3, t[2] * 3):
			aus[i] = Vector3(p.x, p.y, 1.0)
		drehend += 1
		if name == "mensch%d" % (stufe / 2 + 1):
			punkt = p
	if drehend != {"bogen": stufe, "kanone": 1}.get(art, 0):
		print("FEHLER turm_%s_%d: %d Teile drehen mit" % [art, stufe, drehend])
		fehler += 1
	return [aus, punkt]

func _init() -> void:
	var ziel: String = OS.get_cmdline_user_args()[0]
	for art in TUERME:
		for stufe in [1, 2, 3]:
			var b := Bau.new()
			Figuren.turm2(b, Transform3D.IDENTITY, art, stufe)
			var m := muendung(b, art, stufe)
			var dreh := turmdrehung(b, art, stufe)
			dazu_stufen("turm_%s_%d" % [art, stufe], b, [dreh[0]], {"muendung": [snappedf(m.x, 0.01), snappedf(m.y, 0.01), snappedf(m.z, 0.01)],
				"drehpunkt": [snappedf(dreh[1].x, 0.01), snappedf(dreh[1].y, 0.01)]})
	var leer := Bau.new()
	Figuren.leerer_sockel(leer, Transform3D.IDENTITY)
	var still := PackedVector3Array()
	still.resize(leer.v.size())
	dazu_stufen("sockel", leer, [still])
	for art in WESEN:
		var schritte := []
		for p in PHASEN:
			var b := Bau.new()
			Figuren.gegner(b, Transform3D.IDENTITY, art, TAU * p / PHASEN)
			schritte.append(b)
		var b: Bau = schritte[0]
		if art == "schleicher":
			for i in b.c.size():
				b.c[i].a = SCHLEICHER_DECKKRAFT
				b.u2[i] = Vector2(b.u2[i].x * 0.5 + 0.25, 1.0)
		for p in range(1, PHASEN):
			if schritte[p].v.size() != b.v.size():
				print("FEHLER %s: Schritt %d hat %d Ecken statt %d" % [art, p, schritte[p].v.size(), b.v.size()])
				fehler += 1
		dazu_stufen("wesen_%s" % art, b, [schritte[1].v, schritte[2].v, schritte[3].v])
	for d in DRACHEN:
		for haltung in ["sitzt", "fliegt"]:
			var b := Bau.new()
			Figuren.drache(b, Transform3D.IDENTITY, DRACHEN[d][0], DRACHEN[d][1], haltung)
			dazu("drache_%s_%s" % [d, haltung], b.netz_lod(), b.anzahl())
	for name in Level.KARTEN:
		var l := Level.new(name)
		fehler += l.fehler
		dazu("karte_%s_welt" % name, l.welt.netz_lod(), l.welt.anzahl())
		var boden := l.g.netz(72, 50)
		dazu("karte_%s_boden" % name, boden, 72 * 50 * 2)
		if not l.wasser.is_empty():
			var w := ArrayMesh.new()
			w.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, l.wasser)
			dazu("karte_%s_wasser" % name, w, Netze.dreiecke(l.wasser))
		fehler += int(l.g.maske().save_png("%s/maske_%s.png" % [ziel, name]) != OK)
		schreiben("%s/karte_%s.json" % [ziel, name], JSON.stringify(l.angaben()))
	var insel := Weltkarte.new()
	dazu("weltkarte", insel.bau.netz_lod(), insel.bau.anzahl())
	fehler += int(insel.punkte.size() != 1 + Weltkarte.FOLGE.size() * Weltkarte.MISSIONEN)
	print("GEBACKEN engste Punkte der Karte ", snappedf(insel.engste(), 0.01), " m")
	fehler += int(insel.engste() < 4.0)
	schreiben(ziel + "/weltkarte.json", JSON.stringify(insel.angaben()))
	schreiben(ziel + "/modelle.json", JSON.stringify(angaben, " "))
	fehler += int(ResourceSaver.save(lib, ziel + "/modelle.res", ResourceSaver.FLAG_COMPRESS) != OK)
	print("GEBACKEN %d Modelle nach %s (Fehler %d)" % [lib.get_item_list().size(), ziel, fehler])
	quit(1 if fehler > 0 else 0)

func schreiben(pfad: String, text: String) -> void:
	var f := FileAccess.open(pfad, FileAccess.WRITE)
	f.store_string(text)
	f.close()

# Ort, von dem der Schuss kommt (wie muendung() der Spielbilder), in Grundgroesse des Turms
func muendung(b: Bau, art: String, stufe: int) -> Vector3:
	var top := 0.5 + (1.0 + 0.6 * stufe if art != "wache" else 2.0 + 0.9 * stufe)
	match art:
		"kanone":
			return Vector3(0, top + 0.66, -0.8 - 0.2 * stufe)
		"bogen":
			return Tuerme.bogen_muendung(Transform3D.IDENTITY, stufe, top, Figuren._plattform_breite("bogen", stufe))
		"wache":
			return Vector3(0.25, top + 1.0, 0.0)
	var hoch := 0.0
	for p in b.v:
		hoch = maxf(hoch, p.y)
	return Vector3(0, hoch - (0.2 if art == "gift" else 0.35), 0)
