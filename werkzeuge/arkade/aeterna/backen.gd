# Backt alle Modelle des Prototyps "Flussschlucht" (Teil A) in eine MeshLibrary:
#   godot --headless --path <projekt> -s backen.gd -- <ziel.res>
# Quelle: modelle_a.gd (Teil A) und figuren.gd/bau.gd (Teil B, gemeinsame Wesen-Datei, unveraendert). So bleibt fuer A und B eine
# Quelle der Wesen, und das Spiel-Paket enthaelt nur Daten (das fertige Netz), keinen GDScript-Code.
extends SceneTree

func _init():
	var ziel: String = OS.get_cmdline_user_args()[0]
	var lib := MeshLibrary.new()
	var n := 0
	var teile := {}
	var gr := Color(0.24, 0.44, 0.15)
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
	teile["baum0"] = func(b): ModelleA.baum(b, 0, gr)
	teile["baum1"] = func(b): ModelleA.baum(b, 1, gr.darkened(0.1))
	teile["stumpf"] = func(b): ModelleA.stumpf(b)
	teile["busch"] = func(b): ModelleA.busch(b, false)
	teile["busch_beeren"] = func(b): ModelleA.busch(b, true)
	teile["fels"] = func(b): ModelleA.fels(b, 1.0)
	teile["fels_ufer"] = func(b): ModelleA.fels(b, 1.3, Color(0.45, 0.47, 0.42))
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
	for name in teile:
		var b := Bau.new()
		teile[name].call(b)
		if name in ["saegewerk", "schmiede", "kristallgrube", "acker", "foerster", "uebungsplatz", "heilerzelt", "werkstatt", "blockhaus"]:
			b.umdrehen() # Tuer, Werkbank und Schild zeigen zur Kamera
		lib.create_item(n)
		lib.set_item_name(n, name)
		lib.set_item_mesh(n, b.netz())
		print("MODELL %s dreiecke=%d" % [name, b.anzahl()])
		n += 1
	var e := ResourceSaver.save(lib, ziel, ResourceSaver.FLAG_COMPRESS)
	print("GEBACKEN %d Modelle nach %s (Fehler %d)" % [n, ziel, e])
	quit(e)
