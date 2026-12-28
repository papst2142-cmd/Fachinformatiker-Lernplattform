# Backt alle Modelle des Prototyps "Flussschlucht" (Teil A) in eine MeshLibrary:
#   godot --headless --path <projekt> -s backen.gd -- <ziel.res>
# Quelle: modelle_a.gd (Teil A) und figuren.gd/bau.gd (Teil B, gemeinsame Wesen-Datei, unveraendert). So bleibt fuer A und B eine
# Quelle der Wesen, und das Spiel-Paket enthaelt nur Daten (das fertige Netz), keinen GDScript-Code.
extends SceneTree

# Figuren, Werkzeug und Wesen bleiben unveraendert (Weisung ARK-104 Punkt 2: dort kein Bild statt Form)
const OHNE_STOFF := ["mensch", "hut", "zubehoer", "drache"]
# Breite einer Bildwiederholung in m je Stoff (Reihenfolge wie bilder/kulisse.py)
const WEITE := [1.0, 1.2, 1.1, 1.3, 1.7, 0.9, 2.2, 1.4, 2.4, 2.2, 1.0]
const RINDE := 1; const HOLZ := 2; const BRETT := 3; const STEIN := 4; const STROH := 7

# Netz aus Teil B ohne Stoff-Angabe (Wachturm, Obelisk): Stoff nach der Farbe, grau = Stein, braun = Holz; Leuchtendes und Buntes bleibt glatt
func stoff_nach_farbe(f: Color, leucht: float) -> int:
	if leucht > 0.0: return 0
	var s := f.linear_to_srgb()
	if s.s < 0.22 and s.v < 0.75: return STEIN
	return HOLZ if s.h > 0.04 and s.h < 0.12 and s.s < 0.75 else 0

# Haengt die Bildlage je Ecke an (CUSTOM0 = u, v in Bildbreiten). Faser laeuft laengs: die laengere der beiden Kanten am rechten Winkel
# (die laengste ist bei halbierten Vierecken die Diagonale). Dach, Tuch, Stein und Erde liegen waagrecht mit "oben" bergauf.
func mit_stoff(b: Bau) -> ArrayMesh:
	var lage := PackedFloat32Array(); lage.resize(b.v.size() * 2)
	for d in range(0, b.v.size(), 3):
		var stoff := roundi(b.c[d].a * 32.0)
		if stoff == 32:
			stoff = stoff_nach_farbe(b.c[d], b.u2[d].x)
		for k in 3: b.c[d + k].a = stoff / 32.0
		if stoff == 0: continue
		var nn := b.n[d]
		var v: Vector3
		if stoff in [RINDE, HOLZ, BRETT]:
			var kanten := [b.v[d + 1] - b.v[d], b.v[d + 2] - b.v[d + 1], b.v[d] - b.v[d + 2]]
			kanten.sort_custom(func(x, y): return x.length_squared() > y.length_squared())
			v = kanten[1].normalized()
		else:
			v = (Vector3.UP - nn * nn.y).normalized() if absf(nn.y) < 0.97 else Vector3.FORWARD
		var u := v.cross(nn).normalized()
		# gegenlaeufige Kanten geben dieselbe Lage
		if u.x + u.y * 0.37 + u.z * 0.71 < 0.0: u = -u
		if stoff in [RINDE, HOLZ, BRETT] and v.x + v.y * 0.37 + v.z * 0.71 < 0.0: v = -v
		for k in 3:
			var p := b.v[d + k]
			lage[(d + k) * 2] = p.dot(u) / WEITE[stoff]
			lage[(d + k) * 2 + 1] = -p.dot(v) / WEITE[stoff]
	return netz(b.v, b.n, b.c, b.u2, lage)

func netz(v: PackedVector3Array, n: PackedVector3Array, c: PackedColorArray, u2: PackedVector2Array, lage: PackedFloat32Array) -> ArrayMesh:
	var arr := []
	arr.resize(Mesh.ARRAY_MAX)
	arr[Mesh.ARRAY_VERTEX] = v
	arr[Mesh.ARRAY_NORMAL] = n
	arr[Mesh.ARRAY_COLOR] = c
	arr[Mesh.ARRAY_TEX_UV2] = u2
	arr[Mesh.ARRAY_CUSTOM0] = lage
	var m := ArrayMesh.new()
	m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arr, [], {}, Mesh.ARRAY_CUSTOM_RG_FLOAT << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT)
	return m

# glTF aus Blender: alle Stoffe eines Modells in EIN Netz, Stoff-Nummer aus dem Materialnamen "schicht_<n>"
func aus_blender(q: ImporterMesh) -> ArrayMesh:
	var v := PackedVector3Array(); var n := PackedVector3Array(); var c := PackedColorArray(); var u2 := PackedVector2Array(); var lage := PackedFloat32Array()
	for s in q.get_surface_count():
		var arr := q.get_surface_arrays(s)
		var stoff := int(q.get_surface_material(s).resource_name.trim_prefix("schicht_"))
		for i in arr[Mesh.ARRAY_INDEX]:
			v.append(arr[Mesh.ARRAY_VERTEX][i]); n.append(arr[Mesh.ARRAY_NORMAL][i])
			var f: Color = arr[Mesh.ARRAY_COLOR][i]
			c.append(Color(f, stoff / 32.0)); u2.append(Vector2.ZERO)
			var uv: Vector2 = arr[Mesh.ARRAY_TEX_UV][i]
			lage.append(uv.x); lage.append(uv.y)
	return netz(v, n, c, u2, lage)

func _init():
	var ziel: String = OS.get_cmdline_user_args()[0]
	var lib := MeshLibrary.new()
	var n := 0
	var teile := {}
	teile["lager1"] = func(b): ModelleA.lager1(b)
	teile["lager2"] = func(b): ModelleA.lager2(b)
	teile["zelt"] = func(b): ModelleA.zelt_geb(b)
	teile["holzfaeller"] = func(b): ModelleA.holzfaeller(b)
	teile["steinbruch"] = func(b): ModelleA.steinbruch(b)
	teile["sammler"] = func(b): ModelleA.sammler(b)
	teile["fischer"] = func(b): ModelleA.fischer(b)
	teile["vorrat"] = func(b): ModelleA.vorrat(b)
	teile["palisade"] = func(b): ModelleA.palisade(b)
	teile["tor"] = func(b): ModelleA.tor(b)
	teile["wachturm"] = func(b): ModelleA.wachturm(b)
	teile["leuchtfeuer"] = func(b): ModelleA.leuchtfeuer(b, false)
	teile["leuchtfeuer_an"] = func(b): ModelleA.leuchtfeuer(b, true)
	teile["vorposten"] = func(b): ModelleA.vorposten(b)
	teile["saegewerk"] = func(b): ModelleA.saegewerk(b)
	teile["schmiede"] = func(b): ModelleA.schmiede(b)
	teile["kristallgrube"] = func(b): ModelleA.kristallgrube(b)
	teile["acker"] = func(b): ModelleA.acker(b)
	teile["foerster"] = func(b): ModelleA.foerster(b)
	teile["uebungsplatz"] = func(b): ModelleA.uebungsplatz(b)
	teile["heilerzelt"] = func(b): ModelleA.heilerzelt(b)
	teile["werkstatt"] = func(b): ModelleA.werkstatt(b)
	teile["blockhaus"] = func(b): ModelleA.blockhaus_geb(b)
	teile["steinmauer"] = func(b): ModelleA.steinmauer(b)
	teile["balliste"] = func(b): ModelleA.balliste(b)
	teile["laternenpfahl"] = func(b): ModelleA.laternenpfahl(b, false)
	teile["laternenpfahl_an"] = func(b): ModelleA.laternenpfahl(b, true)
	teile["ader"] = func(b): ModelleA.ader(b)
	teile["ahnenstein"] = func(b): ModelleA.ahnenstein(b, false)
	teile["ahnenstein_an"] = func(b): ModelleA.ahnenstein(b, true)
	teile["runenstein"] = func(b): ModelleA.runenstein(b, false)
	teile["runenstein_gelesen"] = func(b): ModelleA.runenstein(b, true)
	teile["obelisk"] = func(b): ModelleA.obelisk_wurzeln(b, false)
	teile["obelisk_wach"] = func(b): ModelleA.obelisk_wurzeln(b, true)
	teile["riss"] = func(b): Figuren.riss(b, Transform3D.IDENTITY)
	teile["mensch"] = func(b): ModelleA.mensch(b)
	teile["hut"] = func(b): ModelleA.hut(b)
	teile["zubehoer"] = func(b):
		for k in ModelleA.ZUBEHOER.size(): ModelleA.zubehoer(b, k)
	for k in ModelleA.ZUBEHOER.size():
		teile["zub_" + ModelleA.ZUBEHOER[k]] = func(b): ModelleA.zubehoer(b, k)
	# Wesen von Teil B, unveraendert (Figuren.gegner)
	for art in ["schatten", "baumwandler", "netzweber", "schwarm", "golem", "irrgeist"]:
		teile["wesen_" + art] = func(b): Figuren.gegner(b, Transform3D.IDENTITY, art, 0.0)
	# Drache des Gebiets (landet in der Ferne, Ende)
	teile["drache"] = func(b): Figuren.drache(b, Figuren.tp(Vector3.ZERO, 0.0, 1.0), Color(0.3, 0.75, 0.3), Color(0.8, 0.95, 0.5), "sitzt")
	var kulisse := {} # Name -> Netz aus Blender
	var g := GLTFDocument.new(); var gs := GLTFState.new()
	if g.append_from_file("res://kulisse.glb", gs) != OK:
		push_error("SCRIPT ERROR: kulisse.glb nicht lesbar"); quit(1); return
	for m in gs.get_meshes():
		kulisse[String(m.mesh.resource_name) if m.original_name == "" else m.original_name] = aus_blender(m.mesh)
	for name in ["baum0", "baum1", "baum0_fern", "baum1_fern", "stumpf", "busch", "busch_beeren", "fels", "fels_ufer", "gras", "blumen"]:
		var m: ArrayMesh = kulisse[name]
		lib.create_item(n)
		lib.set_item_name(n, name)
		lib.set_item_mesh(n, m)
		print("MODELL %s dreiecke=%d" % [name, m.surface_get_array_len(0) / 3])
		n += 1
	for name in teile:
		var b := Bau.new()
		teile[name].call(b)
		if name in ["saegewerk", "schmiede", "kristallgrube", "acker", "foerster", "uebungsplatz", "heilerzelt", "werkstatt", "blockhaus"]:
			b.umdrehen() # Tuer, Werkbank und Schild zeigen zur Kamera
		lib.create_item(n)
		lib.set_item_name(n, name)
		lib.set_item_mesh(n, mit_stoff(b) if not name in OHNE_STOFF and not name.begins_with("wesen_") and not name.begins_with("zub_") else b.netz())
		print("MODELL %s dreiecke=%d" % [name, b.anzahl()])
		n += 1
	var e := ResourceSaver.save(lib, ziel, ResourceSaver.FLAG_COMPRESS)
	print("GEBACKEN %d Modelle nach %s (Fehler %d)" % [n, ziel, e])
	quit(e)
