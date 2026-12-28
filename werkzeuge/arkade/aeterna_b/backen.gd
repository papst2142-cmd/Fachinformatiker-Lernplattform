# Backt Modelle und Karten von "Die Drachen" (Teil B): godot --headless --path <projekt> -s backen.gd -- <zielordner>
# modelle.res (MeshLibrary: Tuerme je Stufe, leerer Sockel, Wesen, Kartenteile, Insel der Missionskarte), karte_<name>.json, maske_<name>.png und
# modelle.json (Muendung, Drehpunkt und Dreiecke je Modell). Tuerme, Sockel und Wesen gibt es dreimal: voll, _fern und _grob (Schatten).
# Die Drachen kommen fertig aus Blender (drache.py), die Wesen als .glb mit Laufbewegung (wesen.py), die hier gebacken wird.
# Turm: CUSTOM0 = Drehpunkt x/z und ob das Teil zum Ziel mitdreht (Schuetzen, Rohr). Wesen: UV.x = Spalte in bewegung_<art>.res (je Phase eine Zeile Orte, darunter ebenso die Normalen). Das Spiel-Paket enthaelt damit nur Daten, keinen GDScript-Code.
extends SceneTree

const PHASEN := 20     # Phasen eines Umlaufs der Laufbewegung
const TUERME := ["kristall", "bogen", "kanone", "gift", "wache"]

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

# Kanten, an denen nur ein Dreieck haengt, obwohl sie nicht am Rand der Karte liegen: dort klaffte eine Ritze
func ritzen(netz: ArrayMesh, rand: Rect2) -> int:
	var arr := netz.surface_get_arrays(0)
	var v: PackedVector3Array = arr[Mesh.ARRAY_VERTEX]
	var idx: PackedInt32Array = arr[Mesh.ARRAY_INDEX]
	var kanten := {}
	for i in idx.size():
		var a := idx[i]
		var b := idx[i + 1 if i % 3 < 2 else i - 2]
		var k := Vector2i(mini(a, b), maxi(a, b))
		kanten[k] = kanten.get(k, 0) + 1
	var n := 0
	var innen := rand.grow(-0.01)
	for k in kanten:
		var m := (v[k.x] + v[k.y]) / 2.0
		n += int(kanten[k] != 2 and innen.has_point(Vector2(m.x, m.z)) and m.y > -0.4)
	print("GEBACKEN Boden mit %d Ritzen" % n)
	return n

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

# wie get_bone_global_pose(), das ausserhalb des Szenenbaums immer die Ruhelage liefert
func lage_im_koerper(skelett: Skeleton3D, k: int) -> Transform3D:
	var eltern := skelett.get_bone_parent(k)
	return skelett.get_bone_pose(k) if eltern < 0 else lage_im_koerper(skelett, eltern) * skelett.get_bone_pose(k)

# Ein Wesen aus Blender: Netz in drei Fassungen und seine Laufbewegung als Bild. So bleibt eine ganze Horde ein Zeichenaufruf.
func wesen(ziel: String, art: String, umlauf: float) -> void:
	var lesen := GLTFDocument.new()
	var st := GLTFState.new()
	fehler += int(lesen.append_from_file("%s/wesen_%s.glb" % [ziel, art], st) != OK)
	var szene := lesen.generate_scene(st)
	var teil: MeshInstance3D = szene.find_children("*", "MeshInstance3D", true, false)[0]
	var skelett: Skeleton3D = szene.find_children("*", "Skeleton3D", true, false)[0]
	var ablauf: AnimationPlayer = szene.find_children("*", "AnimationPlayer", true, false)[0]
	var laufen := ablauf.get_animation("laufen-loop")
	var roh := teil.mesh.surface_get_arrays(0)
	var orte: PackedVector3Array = roh[Mesh.ARRAY_VERTEX]
	var normalen: PackedVector3Array = roh[Mesh.ARRAY_NORMAL]
	var je: int = roh[Mesh.ARRAY_BONES].size() / orte.size()
	var bild := Image.create(orte.size(), PHASEN * 2, false, Image.FORMAT_RGBAH)
	for p in PHASEN:
		var zeit := laufen.length * p / PHASEN
		for spur in laufen.get_track_count():
			var k := skelett.find_bone(laufen.track_get_path(spur).get_concatenated_subnames())
			match laufen.track_get_type(spur):
				Animation.TYPE_POSITION_3D: skelett.set_bone_pose_position(k, laufen.position_track_interpolate(spur, zeit))
				Animation.TYPE_ROTATION_3D: skelett.set_bone_pose_rotation(k, laufen.rotation_track_interpolate(spur, zeit))
		var lagen := []
		for b in teil.skin.get_bind_count():
			var k := skelett.find_bone(teil.skin.get_bind_name(b)) if teil.skin.get_bind_name(b) else teil.skin.get_bind_bone(b)
			lagen.append(lage_im_koerper(skelett, k) * teil.skin.get_bind_pose(b))
		for i in orte.size():
			var lage: Transform3D = lagen[roh[Mesh.ARRAY_BONES][i * je]]   # jede Ecke haengt an genau einem Knochen
			var o := lage * orte[i]
			var n := lage.basis * normalen[i]
			bild.set_pixel(i, p, Color(o.x, o.y, o.z))
			bild.set_pixel(i, PHASEN + p, Color(n.x, n.y, n.z))
	fehler += int(ResourceSaver.save(ImageTexture.create_from_image(bild), "%s/bewegung_%s.res" % [ziel, art], ResourceSaver.FLAG_COMPRESS) != OK)
	var spalte := PackedVector2Array()
	for i in orte.size():
		spalte.append(Vector2(i, 0))
	var arr := []
	arr.resize(Mesh.ARRAY_MAX)
	for feld in [Mesh.ARRAY_VERTEX, Mesh.ARRAY_NORMAL, Mesh.ARRAY_COLOR, Mesh.ARRAY_INDEX]:
		arr[feld] = roh[feld]
	arr[Mesh.ARRAY_TEX_UV] = spalte
	arr[Mesh.ARRAY_TEX_UV2] = roh[Mesh.ARRAY_TEX_UV]   # (Leuchten, Glanz)
	var stufen := Netze.stufen(arr, 0)
	for i in 3:
		dazu("wesen_" + art + ["", "_fern", "_grob"][i], Netze.netz(stufen[i], 0), Netze.dreiecke(stufen[i]), {"umlauf": umlauf} if i == 0 else {})
	szene.free()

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
	var umlauf: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(ziel + "/umlauf.json"))
	for art in umlauf:
		wesen(ziel, art, umlauf[art])
	for name in Level.KARTEN:
		var l := Level.new(name)
		fehler += l.fehler
		dazu("karte_%s_welt" % name, l.welt.netz_lod(), l.welt.anzahl())
		var grob := Netze.schatten(l.welt, l.k.licht.dreh)
		dazu("karte_%s_schatten" % name, grob, Netze.dreiecke(grob.surface_get_arrays(0)))
		var boden := l.g.netz(0.17)
		dazu("karte_%s_boden" % name, boden, Netze.dreiecke(boden.surface_get_arrays(0)))
		fehler += ritzen(boden, Rect2(l.g.x0, l.g.z0, l.g.breite, l.g.tiefe))
		if not l.wasser.is_empty():
			var w := ArrayMesh.new()
			w.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, l.wasser)
			dazu("karte_%s_wasser" % name, w, Netze.dreiecke(l.wasser))
		fehler += int(l.g.maske(l.kontakt).save_png("%s/maske_%s.png" % [ziel, name]) != OK)
		schreiben("%s/karte_%s.json" % [ziel, name], JSON.stringify(l.angaben()))
	var insel := Weltkarte.new()
	dazu("weltkarte", insel.bau.netz_lod(), insel.bau.anzahl())
	dazu("weltkarte_boden", insel.boden, Netze.dreiecke(insel.boden.surface_get_arrays(0)))
	fehler += ritzen(insel.boden, Weltkarte.FLAECHE)
	fehler += int(insel.bild().save_png(ziel + "/insel.png") != OK) + int(insel.kueste().save_png(ziel + "/kueste.png") != OK)
	var insel_grob := Netze.schatten(insel.bau, Weltkarte.SONNE)
	dazu("weltkarte_schatten", insel_grob, Netze.dreiecke(insel_grob.surface_get_arrays(0)))
	fehler += int(insel.punkte.size() != 1 + Weltkarte.FOLGE.size() * Weltkarte.MISSIONEN)
	print("GEBACKEN engste Punkte der Karte ", snappedf(insel.engste(), 0.01), " m")
	fehler += int(insel.engste() < 3.2)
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
