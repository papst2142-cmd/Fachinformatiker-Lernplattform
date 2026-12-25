# Pruefungen ohne Mensch. Aufruf: godot --path . -- <probe> [Angaben]
extends Node
var m: Node
func start(a: PackedStringArray) -> void: call(a[0], a)
# Dreiecke und Aufrufe: hoechster Wert ueber mehrere Bilder, sichtbar und Schatten getrennt gezaehlt
var hoch := {summe = 0, aufrufe = 0}
func zaehlen(n := 6) -> Array:
	var v := get_viewport(); var g := [0, 0, 0, 0]
	for i in n:
		if m.kampf and m.kampf.eingabe.is_valid(): m.kampf.eff.l.clear(); m.kampf.takt(1.0 / 60.0)      # stehende Lichter zeichnen ihren Schatten sonst nicht neu
		if m.kampf: m.kampf.bild()
		await get_tree().process_frame
		for q in 4: g[q] = maxi(g[q], v.get_render_info(q / 2, 1 + q % 2))
	hoch.summe = maxi(hoch.summe, g[0] + g[2]); hoch.aufrufe = maxi(hoch.aufrufe, g[1] + g[3]); return g
func bild(pfad: String) -> void:
	var g: Array = await zaehlen()
	if m.kampf: m.kampf.bild()
	await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_png(pfad); print("BILD %s sichtbar %d/%d Schatten %d/%d zusammen %d/%d" % [pfad.get_file(), g[0], g[1], g[2], g[3], g[0] + g[2], g[1] + g[3]])
const GUT := {rahmen = "zange", unten = "zweibein", arm0 = "schild", arm1 = "gatling", schulter0 = "moerser", schulter1 = "raketen", motor = "3", steuerung = "2", zielhilfe = "2", modul = "kuehler", panzer = "2"}
# kampf <gegner> <unterteil> <ordner> <sekunden,...> [innen]   spielt mit dem Bot und macht Bilder
func kampf(a: PackedStringArray) -> void:
	var b: Dictionary = GUT.duplicate() if a[2] not in BAUTEN else BAUTEN[a[2]].duplicate(); b.unten = a[2] if a[2] not in BAUTEN else b.unten; seed(7)
	var k := Kampf.new(); m.add_child(k); k.bauen(m.mat, m.klang, b, int(a[1])); m.kampf = k
	m.anzeige(k)
	var bot := Bot.new(k); if a.has("innen"): k.innen = true
	k.set_process(false); var t := 0.0; var n := 0
	for s in a[4].split(","):
		k.hud.queue_redraw()
		while t < float(s): k.eingabe = bot.eingabe; k.takt(1.0 / 60.0); t += 1.0 / 60.0; k.eff.l.clear()
		for i in 4: k.bild(); await get_tree().process_frame
		await bild("%s/k%s_%s_%s.png" % [a[3], a[1], a[2], s]); n += 1
	for q in Mech.vorrat: print("MECH ", Mech.vorrat[q].dreiecke, " fein ", Mech.vorrat[q].fein, " Schatten ", Mech.vorrat[q].schatten.surface_get_array_len(0) / 3, " ", q.left(70))
	get_tree().quit()
const BAUTEN := {
	"start": {rahmen = "niete", unten = "zweibein", arm0 = "", arm1 = "kanone", schulter0 = "", schulter1 = "", motor = "1", steuerung = "1", zielhilfe = "1", modul = "", panzer = "0"},
	"start+": {rahmen = "niete", unten = "zweibein", arm0 = "gatling", arm1 = "kanone", schulter0 = "", schulter1 = "", motor = "1", steuerung = "1", zielhilfe = "1", modul = "", panzer = "1"},
	"real1": {rahmen = "niete", unten = "zweibein", arm0 = "laser", arm1 = "kanone", schulter0 = "", schulter1 = "", motor = "2", steuerung = "1", zielhilfe = "1", modul = "", panzer = "1"},
	"real1k": {rahmen = "niete", unten = "vierbein", arm0 = "kanone", arm1 = "kanone", schulter0 = "", schulter1 = "raketen", motor = "2", steuerung = "1", zielhilfe = "1", modul = "", panzer = "1"},
	"real2": {rahmen = "zange", unten = "zweibein", arm0 = "laser", arm1 = "kanone", schulter0 = "moerser", schulter1 = "", motor = "2", steuerung = "1", zielhilfe = "1", modul = "kuehler", panzer = "2"},
	"wucht": {rahmen = "zange", unten = "vierbein", arm0 = "kanone", arm1 = "kanone", schulter0 = "moerser", schulter1 = "raketen", motor = "2", steuerung = "1", zielhilfe = "1", modul = "", panzer = "1"},
	"laser": {rahmen = "zange", unten = "vierbein", arm0 = "laser", arm1 = "kanone", schulter0 = "moerser", schulter1 = "raketen", motor = "2", steuerung = "1", zielhilfe = "1", modul = "kuehler", panzer = "1"},
	"kugel": {rahmen = "zange", unten = "vierbein", arm0 = "gatling", arm1 = "gatling", schulter0 = "moerser", schulter1 = "", motor = "2", steuerung = "1", zielhilfe = "1", modul = "kuehler", panzer = "1"},
	"saeure": {rahmen = "zange", unten = "vierbein", arm0 = "spritze", arm1 = "spritze", schulter0 = "moerser", schulter1 = "raketen", motor = "2", steuerung = "1", zielhilfe = "1", modul = "kuehler", panzer = "1"},
	"energie": {rahmen = "zange", unten = "vierbein", arm0 = "laser", arm1 = "plasma", schulter0 = "", schulter1 = "raketen", motor = "2", steuerung = "1", zielhilfe = "1", modul = "kuehler", panzer = "1"},
	"stark": {rahmen = "ramme", unten = "zweibein", arm0 = "kanone", arm1 = "schiene", schulter0 = "moerser", schulter1 = "raketen", motor = "4", steuerung = "3", zielhilfe = "3", modul = "kuehler", panzer = "4"}}
# messen <gegner> <koennen> <wie oft> <bau,...>   Kaempfe ohne Bild: Sieg, Dauer, Rest
func messen(a: PackedStringArray) -> void:
	for n in a[4].split(","):
		var zt := []; var siege := 0; var rest := 0.0; var schwer := 0; var aus := 0; var ab_ := 0; var hoch := 0.0
		for i in int(a[3]):
			seed(100 + i); var k := Kampf.new(); m.add_child(k); k.bauen(m.mat, m.klang, BAUTEN[n], int(a[1]), false); k.set_process(false); var bot := Bot.new(k, float(a[2])); bot.uhr = i * 1.7; k.eingabe = bot.eingabe
			var t := 0.0
			while k.phase != "ende" and t < 400.0: k.takt(1.0 / 60.0); k.eff.l.clear(); t += 1.0 / 60.0
			if k.gegner.tot: siege += 1; zt.append(k.zeit); rest += k.spieler.anteil("rumpf")
			schwer += k.schwere; aus += k.notaus_zahl; ab_ += k.getrennt; k.free()
		zt.sort(); print("G%s %-8s gut %s Siege %d/%s Zeit %s Rest %.2f schwer %.1f notaus %.1f ab %.1f" % [a[1], n, a[2], siege, a[3], zt.map(func(x): return roundi(x)), rest / maxf(siege, 1), schwer / float(a[3]), aus / float(a[3]), ab_ / float(a[3])])
	get_tree().quit()
# groesse   schwerste Bauplaene des Spielers und alle Gegner: Dreiecke je Mech
func groesse(_a: PackedStringArray) -> void:
	for ra in ["niete", "zange", "ramme"]:
		for un in ["zweibein", "vierbein", "ketten", "raeder"]:
			var g := [0, 0, 9.0, 1, ""]; var t0 := Time.get_ticks_msec()
			for ar in [["kanone", "kanone"], ["gatling", "gatling"], ["laser", "laser"], ["plasma", "plasma"], ["spritze", "spritze"], ["schild", "gatling"], ["schiene", "schiene"]]:
				for su in [["moerser", "moerser"], ["raketen", "raketen"]]:
					var f := Mech.forme({rahmen = ra, unten = un, arme = ar, schultern = su, panzer = 4, module = ["duese"], det = 1}, Kampf.ROT, Kampf.CREME, Kampf.GLUT, 0.8, Kampf.GRENZE_S); var sch: int = f.schatten.surface_get_array_len(0) / 3
					if f.dreiecke + sch > g[0] + g[1]: g = [f.dreiecke, sch, f.fein, f.det, str(ar, su)]
			print("GROESSE %s %s %s ms %d" % [ra, un, g, Time.get_ticks_msec() - t0])
	get_tree().quit()
# teile <ordner>   freigestellte Vorschaubilder aller Teile fuer Hangar und Kampfanzeige
func teile(a: PackedStringArray) -> void:
	var v := SubViewport.new(); v.size = Vector2i(420, 260); v.transparent_bg = true; v.msaa_3d = Viewport.MSAA_4X; v.render_target_update_mode = SubViewport.UPDATE_ALWAYS; v.own_world_3d = true; add_child(v)
	var w := WorldEnvironment.new(); w.environment = Arena.umwelt("empty_warehouse_01.hdr", 1.0); w.environment.ssao_enabled = false; w.environment.glow_enabled = false; v.add_child(w)
	var l := DirectionalLight3D.new(); v.add_child(l); l.rotation_degrees = Vector3(-40, 205, 0); l.light_energy = 2.4
	var c := Camera3D.new(); v.add_child(c); c.projection = Camera3D.PROJECTION_ORTHOGONAL; c.position = Vector3(0, 0, -40); c.rotation_degrees = Vector3(0, 180, 0); c.current = true
	var B := Basis.from_euler(Vector3(deg_to_rad(-14), deg_to_rad(35), 0)); var R := Kampf.ROT; var C := Kampf.CREME
	for u in ["zweibein", "vierbein", "ketten", "raeder", "kanone", "gatling", "schiene", "raketen", "moerser", "schild", "niete", "zange", "ramme", "motor", "steuerung", "zielhilfe", "kuehler", "duese", "platten", "flicker", "panzer", "laser", "plasma", "spritze", "granat", "schwarm", "kuppel", "hover", "darksider", "huelle"]:
		var n := Node3D.new(); v.add_child(n); var b := Bau.new(); b.schatten = false; var ST := MechBau.ST; var DK := MechBau.DK
		if u in ["zweibein", "vierbein", "ketten", "raeder", "hover"]:
			var me := MechBau.new(b, Transform3D(), R, C); me.K("unten", Transform3D()); me.call("_" + u, {"zweibein": 3.65, "vierbein": 3.3, "ketten": 2.2, "raeder": 2.0, "hover": 3.2}[u], 1.0, 1.0, {})
		elif u in ["niete", "zange", "ramme", "darksider"]:
			var me := MechBau.new(b, Transform3D(), R, C); me.baue({rahmen = u, unten = "zweibein", arme = ["", ""], schultern = ["", ""]})
		else:
			match u:
				"motor":
					b.loft(Transform3D(), [[-1.0, 0.8, 0.7, 0, 0, 3.4], [0.6, 0.85, 0.75, 0, 0, 3.4], [1.0, 0.6, 0.5, 0, 0, 3.0]], R, Bau.LACK, 24, 0.12)
					for i in 3: b.dreh(Transform3D(Basis(), Vector3(0, -0.6 + i * 0.5, 0)), [[0.90, -0.10], [0.98, -0.05], [0.98, 0.05], [0.90, 0.10]], DK, Bau.METALL, 28)
					for x in [-1, 1]: b.dreh(Transform3D(Basis(), Vector3(x * 0.45, 1.0, 0)), [[0.16, 0.0], [0.2, 0.1], [0.2, 0.55], [0.12, 0.6]], ST, Bau.METALL, 16)
					b.kasten(Transform3D(Basis(), Vector3(0, 0.1, -0.86)), Vector3(0.5, 0.9, 0.14), Kampf.GLUT, Bau.GLAS, 0.04, 3.0)
				"steuerung":
					b.kasten(Transform3D(), Vector3(2.4, 0.35, 1.7), DK, Bau.LACK); b.kasten(Transform3D(Basis(), Vector3(-0.3, 0.26, 0)), Vector3(0.9, 0.22, 0.9), ST, Bau.METALL)
					for i in 5: b.kasten(Transform3D(Basis(), Vector3(0.55, 0.24, -0.6 + i * 0.3)), Vector3(0.45, 0.16, 0.16), R if i % 2 else Kampf.GLUT, Bau.LACK)
					for i in 6: b.kasten(Transform3D(Basis(), Vector3(-1.0 + i * 0.4, 0.0, -0.95)), Vector3(0.18, 0.12, 0.3), Color(0.9, 0.65, 0.2), Bau.METALL)
				"zielhilfe":
					b.dreh(Transform3D(Basis(Vector3.RIGHT, -PI / 2), Vector3.ZERO), [[0.5, -0.9], [0.62, -0.7], [0.62, 0.3], [0.80, 0.5], [0.80, 0.8], [0.70, 0.9], [0.62, 0.8]], R, Bau.LACK, 28); b.dreh(Transform3D(Basis(Vector3.RIGHT, -PI / 2), Vector3.ZERO), [[0.64, 0.74], [0.4, 0.86], [0.01, 0.92]], Color(0.25, 0.7, 1.0), Bau.GLAS, 24, 1.6)
					b.kasten(Transform3D(Basis(), Vector3(0, 0.72, 0.2)), Vector3(0.3, 0.3, 0.8), DK, Bau.METALL)
				"kuehler":
					for i in 7: b.loft(Transform3D(Basis(), Vector3(-0.9 + i * 0.3, 0, 0)), [[-0.9, 0.07, 0.8, 0, 0, 3.4], [0.9, 0.07, 0.8, 0, 0, 3.4]], ST, Bau.METALL, 16, 0.03)
					for y in [-0.5, 0.5]: b.stab(Vector3(-1.2, y, 0), Vector3(1.2, y, 0), 0.16, R, Bau.LACK, 14)
				"duese":
					for x in [-0.6, 0.6]: b.dreh(Transform3D(Basis(Vector3.RIGHT, 0.3), Vector3(x, 0, 0)), [[0.36, -1.0], [0.55, -0.95], [0.58, -0.7], [0.42, -0.2], [0.5, 0.3], [0.4, 0.8], [0.01, 0.95]], ST if x < 0 else ST, Bau.METALL, 24); b.dreh(Transform3D(Basis(Vector3.RIGHT, 0.3), Vector3(x, 0, 0)), [[0.01, -0.97], [0.45, -0.97]], Color(0.35, 0.72, 1.0), Bau.GLAS, 20, 3.0)
					b.kasten(Transform3D(Basis(), Vector3(0, 0.4, 0.1)), Vector3(1.0, 0.4, 0.5), R)
				"huelle":
					b.dreh(Transform3D(), [[0.55, -0.8], [0.75, -0.65], [0.75, -0.35], [0.5, -0.2], [0.4, 0.0]], DK, Bau.METALL, 26); b.dreh(Transform3D(), [[0.40, 0.0], [0.62, 0.25], [0.66, 0.6], [0.45, 0.95], [0.01, 1.08]], Color(0.25, 0.68, 1.0), Bau.GLAS, 26, 2.2)
					for i in 3: b.stab(Basis(Vector3.UP, TAU * i / 3.0) * Vector3(0.72, -0.4, 0), Basis(Vector3.UP, TAU * i / 3.0) * Vector3(0.60, 0.95, 0), 0.08, ST, Bau.METALL, 10)
				"platten", "panzer":
					for i in (3 if u == "panzer" else 2): b.platte(Transform3D(Basis(), Vector3(0.25 * i - 0.2, 0.12 * i, 0.5 - 0.45 * i)), [[-1.0, 1.3, 1.0, 0, 0, 2.4, -130, -50], [0.0, 1.6, 1.2, 0, 0, 2.4, -140, -40], [1.0, 1.3, 1.0, 0, 0, 2.4, -130, -50]], [MechBau.PZ.lightened(0.15), R, C][i] if u == "panzer" else [R, C][i], 0.16, 0.0, 12, Bau.LACK, 0.0, true)
				"flicker":
					b.dreh(Transform3D(Basis(), Vector3(-0.8, -1.0, 0)), [[0.6, 0.0], [0.6, 0.2], [0.35, 0.4], [0.3, 0.6]], R, Bau.LACK, 22); b.stab(Vector3(-0.8, -0.4, 0), Vector3(-0.3, 0.8, 0), 0.18, ST, Bau.METALL, 14); b.dreh(Bau.zw(Vector3(-0.3, 0.8, -0.3), Vector3(-0.3, 0.8, 0.3)), [[0.01, -0.35], [0.32, -0.3], [0.32, 0.3], [0.01, 0.35]], C, Bau.LACK, 18); b.stab(Vector3(-0.3, 0.8, 0), Vector3(0.9, 0.3, 0), 0.15, ST, Bau.METALL, 14); b.dreh(Bau.zw(Vector3(0.9, 0.3, 0), Vector3(1.15, -0.4, 0)), [[0.2, -0.45], [0.22, -0.1], [0.06, 0.37]], R, Bau.LACK, 16); b.dreh(Transform3D(Basis(), Vector3(1.17, -0.45, 0)), [[0.01, -0.12], [0.12, 0.0], [0.01, 0.12]], Color(0.5, 0.8, 1.0), Bau.GLAS, 12, 4.0)
				_:
					var me := MechBau.new(b, Transform3D(), R, C); me.waffe(Transform3D(), u)
			B = Basis.from_euler(Vector3(deg_to_rad(-10), deg_to_rad(68), 0)) if u in ["kanone", "gatling", "schiene", "raketen", "moerser", "schild", "laser", "plasma", "spritze"] else Basis.from_euler(Vector3(deg_to_rad(-22), deg_to_rad(28), 0))
		b.rein(n, m.mat); var bx := AABB(b.v[0], Vector3.ZERO)
		if u in ["zweibein", "vierbein", "ketten", "raeder"]: B = Basis.from_euler(Vector3(deg_to_rad(-14), deg_to_rad(35), 0))
		if u in ["niete", "zange", "ramme"]: B = Basis.from_euler(Vector3(deg_to_rad(-6), deg_to_rad(24), 0))
		bx = AABB(B * b.v[0], Vector3.ZERO)
		for p in b.v: bx = bx.expand(B * p)
		n.basis = B; n.position = -bx.get_center(); c.size = maxf(bx.size.y, bx.size.x * 260.0 / 420.0) * 1.14
		for i in 3: await get_tree().process_frame
		await RenderingServer.frame_post_draw
		v.get_texture().get_image().save_png("%s/teil_%s.png" % [a[1], u]); n.queue_free(); await get_tree().process_frame
	get_tree().quit()
func mx3(a: PackedStringArray) -> void: var n = load("res://bilder3.gd").new(); n.m = m; add_child(n); n.start(a)
