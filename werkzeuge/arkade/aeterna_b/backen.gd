# Backt Modelle und Karten von "Die Drachen" (Teil B): godot --headless --path <projekt> -s backen.gd -- <zielordner>
# modelle.res (MeshLibrary: Tuerme je Stufe, leerer Sockel, Wesen in vier Schrittphasen, Drachen, Kartenteile), karte_<name>.json,
# maske_<name>.png und modelle.json (Muendung und Dreiecke je Modell). Das Spiel-Paket enthaelt damit nur Daten, keinen GDScript-Code.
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

func _init() -> void:
	var ziel: String = OS.get_cmdline_user_args()[0]
	for art in TUERME:
		for stufe in [1, 2, 3]:
			var b := Bau.new()
			Figuren.turm2(b, Transform3D.IDENTITY, art, stufe)
			var m := muendung(b, art, stufe)
			dazu("turm_%s_%d" % [art, stufe], b.netz_lod(), b.anzahl(), {"muendung": [snappedf(m.x, 0.01), snappedf(m.y, 0.01), snappedf(m.z, 0.01)]})
	var leer := Bau.new()
	Figuren.leerer_sockel(leer, Transform3D.IDENTITY)
	dazu("sockel", leer.netz_lod(), leer.anzahl())
	for art in WESEN:
		for p in PHASEN:
			var b := Bau.new()
			Figuren.gegner(b, Transform3D.IDENTITY, art, TAU * p / PHASEN)
			if art == "schleicher":
				for i in b.c.size():
					b.c[i].a = SCHLEICHER_DECKKRAFT
					b.u2[i] = Vector2(b.u2[i].x * 0.5 + 0.25, 1.0)
			dazu("wesen_%s_%d" % [art, p], b.netz_lod(), b.anzahl())
	for d in DRACHEN:
		for haltung in ["sitzt", "fliegt"]:
			var b := Bau.new()
			Figuren.drache(b, Transform3D.IDENTITY, DRACHEN[d][0], DRACHEN[d][1], haltung)
			dazu("drache_%s_%s" % [d, haltung], b.netz_lod(), b.anzahl())
	for name in Level.KARTEN:
		var l := Level.new(name)
		fehler += l.fehler
		var teile := l.viertel()
		for i in 4:
			dazu("karte_%s_%d" % [name, i], teile[i].netz_lod(), teile[i].anzahl())
		var boden := l.g.netz(72, 50)
		dazu("karte_%s_boden" % name, boden, 72 * 50 * 2)
		if l.wasser.anzahl() > 0:
			dazu("karte_%s_wasser" % name, l.wasser.netz(), l.wasser.anzahl())
		fehler += int(l.g.maske().save_png("%s/maske_%s.png" % [ziel, name]) != OK)
		schreiben("%s/karte_%s.json" % [ziel, name], JSON.stringify(l.angaben()))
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
