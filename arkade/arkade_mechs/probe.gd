# Pruefungen ohne Mensch. Aufruf: godot --path . -- <probe> [Angaben]
extends Node
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Arena = preload("res://arkade/arkade_mechs/arena.gd")
const Bau = preload("res://arkade/arkade_mechs/bau.gd")
const Bot = preload("res://arkade/arkade_mechs/bot.gd")
const Chassis = preload("res://arkade/arkade_mechs/chassis.gd")
const Daten = preload("res://arkade/arkade_mechs/daten.gd")
const Entwurf = preload("res://arkade/arkade_mechs/entwurf.gd")
const Hangar = preload("res://arkade/arkade_mechs/hangar.gd")
const Kampf = preload("res://arkade/arkade_mechs/kampf.gd")
const Menue = preload("res://arkade/arkade_mechs/menue.gd")
const Mech = preload("res://arkade/arkade_mechs/mech.gd")
const MechBau = preload("res://arkade/arkade_mechs/mechbau.gd")
const Stand = preload("res://arkade/arkade_mechs/stand.gd")
const Stil = preload("res://arkade/arkade_mechs/stil.gd")
const Trefferform = preload("res://arkade/arkade_mechs/trefferform.gd")
var m: Node
func start(a: PackedStringArray) -> void: call(a[0], a)
# Dreiecke und Aufrufe: hoechster Wert ueber mehrere Bilder, sichtbar, Schatten und Anzeige (2D, ARK-107: zaehlt zur Grenze 32) getrennt gezaehlt
var hoch := {summe = 0, aufrufe = 0}
func zaehlen(n := 6) -> Array:
	var v := get_viewport(); var g := [0, 0, 0, 0, 0, 0]
	for i in n:
		if m.kampf and m.kampf.eingabe.is_valid(): m.kampf.eff.l.clear(); m.kampf.takt(1.0 / 60.0)      # stehende Lichter zeichnen ihren Schatten sonst nicht neu
		if m.kampf: m.kampf.bild()
		await get_tree().process_frame
		for q in 6: g[q] = maxi(g[q], v.get_render_info(q / 2, 1 + q % 2))
	hoch.summe = maxi(hoch.summe, g[0] + g[2] + g[4]); hoch.aufrufe = maxi(hoch.aufrufe, g[1] + g[3] + g[5]); return g
func bild(pfad: String) -> void:
	var g: Array = await zaehlen()
	if m.kampf: m.kampf.bild()
	await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_png(pfad); print("BILD %s sichtbar %d/%d Schatten %d/%d Anzeige %d/%d zusammen %d/%d" % [pfad.get_file(), g[0], g[1], g[2], g[3], g[4], g[5], g[0] + g[2] + g[4], g[1] + g[3] + g[5]])
const GUT := {rahmen = "meissel", unten = "zweibein", arm0 = "schild", arm1 = "gatling", schulter0 = "moerser", schulter1 = "raketen", motor = "3", steuerung = "2", zielhilfe = "2", modul = "kuehler", panzer = "2"}
# kampf <gegner> <unterteil oder Bau[:teil=wert]> <ordner> <sekunden,...> [innen] [pause]   spielt mit dem Bot und macht Bilder
func kampf(a: PackedStringArray) -> void:
	var bn := a[2].split(":")[0]; var b: Dictionary = GUT.duplicate() if bn not in BAUTEN else BAUTEN[bn].duplicate(); b.unten = bn if bn not in BAUTEN else b.unten; seed(7)
	for q in a[2].split(":").slice(1): b[q.split("=")[0]] = q.split("=")[1]      # Bau mit Aenderungen: titan2:arm1=praezision
	var k := Kampf.new(); m.add_child(k); k.bauen(m.mat, m.klang, b, int(a[1])); m.kampf = k
	m.anzeige(k)
	var bot := Bot.new(k); if a.has("innen"): k.innen = true
	k.set_process(false); var t := 0.0; var n := 0
	for s in a[4].split(","):
		k.hud.queue_redraw()
		while t < float(s): k.eingabe = bot.eingabe; k.takt(1.0 / 60.0); t += 1.0 / 60.0; k.eff.l.clear()
		for i in 4: k.bild(); await get_tree().process_frame
		await bild("%s/k%s_%s_%s.png" % [a[3], a[1], a[2], s]); n += 1
	if a.has("pause"): m.pausieren(); await bild("%s/k%s_%s_pause.png" % [a[3], a[1], a[2]])      # Pausentafel ueber dem Kampf (ARK-107: zaehlt mit)
	for q in Mech.vorrat: print("MECH ", Mech.vorrat[q].dreiecke, " fein ", Mech.vorrat[q].fein, " Schatten ", Mech.vorrat[q].schatten.surface_get_array_len(0) / 3, " ", q.left(70))
	get_tree().quit()
const BAUTEN := {
	"scout": {rahmen = "scout", unten = "zweibein", arm0 = "", arm1 = "mini", schulter0 = "", schulter1 = "", motor = "1", steuerung = "1", zielhilfe = "1", modul = "", panzer = "0"},
	"scout2": {rahmen = "scout", unten = "zweibein", arm0 = "klinge", arm1 = "mini", schulter0 = "", schulter1 = "raketen", motor = "2", steuerung = "1", zielhilfe = "1", modul = "kuehler", panzer = "1"},
	"scout3": {rahmen = "scout", unten = "raeder", arm0 = "emp", arm1 = "mini", schulter0 = "moerser", schulter1 = "raketen", motor = "2", steuerung = "2", zielhilfe = "2", modul = "kuehler", panzer = "2"},
	"bastion": {rahmen = "bastion", unten = "zweibein", arm0 = "", arm1 = "zwilling", schulter0 = "kasten9", schulter1 = "kasten9", motor = "1", steuerung = "1", zielhilfe = "1", modul = "", panzer = "0"},
	"bastion2": {rahmen = "bastion", unten = "ketten", arm0 = "laser", arm1 = "kanone", schulter0 = "kasten9", schulter1 = "kasten9", motor = "2", steuerung = "2", zielhilfe = "1", modul = "kuehler", panzer = "2"},
	"bastion3": {rahmen = "bastion", unten = "vierbein", arm0 = "emp", arm1 = "laser", schulter0 = "kasten9", schulter1 = "kasten9", motor = "3", steuerung = "2", zielhilfe = "3", modul = "huelle", panzer = "3"},
	"titan1": {rahmen = "titan", unten = "zweibein", arm0 = "", arm1 = "schwer", schulter0 = "", schulter1 = "", motor = "1", steuerung = "1", zielhilfe = "1", modul = "", panzer = "0"},
	"titan2": {rahmen = "titan", unten = "zweibein", arm0 = "klinge", arm1 = "schwer", schulter0 = "", schulter1 = "raketen", motor = "2", steuerung = "2", zielhilfe = "2", modul = "kuehler", panzer = "2"},
	"titan3": {rahmen = "titan", unten = "vierbein", arm0 = "emp", arm1 = "schwer", schulter0 = "moerser", schulter1 = "raketen", motor = "3", steuerung = "2", zielhilfe = "2", modul = "kuehler", panzer = "2"},
	"beste": {rahmen = "titan", unten = "zweibein", arm0 = "schwer", arm1 = "schwer", schulter0 = "moerser", schulter1 = "raketen", motor = "4", steuerung = "3", zielhilfe = "3", modul = "kuehler", panzer = "4"},
	"viper": {rahmen = "viper", unten = "zweibein", arm0 = "", arm1 = "sturm", schulter0 = "vipergewehr", schulter1 = "", motor = "2", steuerung = "1", zielhilfe = "2", modul = "kuehler", panzer = "1"},
	"specter": {rahmen = "specter", unten = "raeder", arm0 = "emp", arm1 = "sturm", schulter0 = "", schulter1 = "raketen", motor = "2", steuerung = "2", zielhilfe = "1", modul = "kuehler", panzer = "2"},
	"atlas": {rahmen = "atlas", unten = "ketten", arm0 = "klaue", arm1 = "rotation", schulter0 = "moerser", schulter1 = "raketen", motor = "2", steuerung = "2", zielhilfe = "2", modul = "kuehler", panzer = "2"},
	"spider": {rahmen = "spider", unten = "vierbein", arm0 = "gatling", arm1 = "laser", schulter0 = "artillerie", schulter1 = "", motor = "3", steuerung = "2", zielhilfe = "2", modul = "kuehler", panzer = "2"},
	"crusher": {rahmen = "crusher", unten = "zweibein", arm0 = "faust", arm1 = "faust", schulter0 = "", schulter1 = "raketen", motor = "2", steuerung = "2", zielhilfe = "2", modul = "kuehler", panzer = "3"},
	"phantom": {rahmen = "phantom", unten = "zweibein", arm0 = "klinge", arm1 = "klinge", schulter0 = "", schulter1 = "", motor = "2", steuerung = "2", zielhilfe = "1", modul = "kuehler", panzer = "3"},
	"aegis": {rahmen = "aegis", unten = "hover", arm0 = "waben", arm1 = "laser", schulter0 = "doppel", schulter1 = "doppel", motor = "4", steuerung = "2", zielhilfe = "2", modul = "huelle", panzer = "2"},
	"start": {rahmen = "niete", unten = "zweibein", arm0 = "", arm1 = "kanone", schulter0 = "", schulter1 = "", motor = "1", steuerung = "1", zielhilfe = "1", modul = "", panzer = "0"},
	"start+": {rahmen = "niete", unten = "zweibein", arm0 = "gatling", arm1 = "kanone", schulter0 = "", schulter1 = "", motor = "1", steuerung = "1", zielhilfe = "1", modul = "", panzer = "1"},
	"real1": {rahmen = "niete", unten = "zweibein", arm0 = "laser", arm1 = "kanone", schulter0 = "", schulter1 = "", motor = "2", steuerung = "1", zielhilfe = "1", modul = "", panzer = "1"},
	"real1k": {rahmen = "niete", unten = "vierbein", arm0 = "kanone", arm1 = "kanone", schulter0 = "", schulter1 = "raketen", motor = "2", steuerung = "1", zielhilfe = "1", modul = "", panzer = "1"},
	"real2": {rahmen = "meissel", unten = "zweibein", arm0 = "laser", arm1 = "kanone", schulter0 = "moerser", schulter1 = "", motor = "2", steuerung = "1", zielhilfe = "1", modul = "kuehler", panzer = "2"},
	"wucht": {rahmen = "meissel", unten = "vierbein", arm0 = "kanone", arm1 = "kanone", schulter0 = "moerser", schulter1 = "raketen", motor = "2", steuerung = "1", zielhilfe = "1", modul = "", panzer = "1"},
	"laser": {rahmen = "meissel", unten = "vierbein", arm0 = "laser", arm1 = "kanone", schulter0 = "moerser", schulter1 = "raketen", motor = "2", steuerung = "1", zielhilfe = "1", modul = "kuehler", panzer = "1"},
	"kugel": {rahmen = "meissel", unten = "vierbein", arm0 = "gatling", arm1 = "gatling", schulter0 = "moerser", schulter1 = "", motor = "2", steuerung = "1", zielhilfe = "1", modul = "kuehler", panzer = "1"},
	"saeure": {rahmen = "meissel", unten = "vierbein", arm0 = "spritze", arm1 = "spritze", schulter0 = "moerser", schulter1 = "raketen", motor = "2", steuerung = "1", zielhilfe = "1", modul = "kuehler", panzer = "1"},
	"energie": {rahmen = "meissel", unten = "vierbein", arm0 = "laser", arm1 = "plasma", schulter0 = "", schulter1 = "raketen", motor = "2", steuerung = "1", zielhilfe = "1", modul = "kuehler", panzer = "1"},
	"stark": {rahmen = "ramme", unten = "zweibein", arm0 = "kanone", arm1 = "schiene", schulter0 = "moerser", schulter1 = "raketen", motor = "4", steuerung = "3", zielhilfe = "3", modul = "kuehler", panzer = "4"}}
# messen <gegner> <koennen> <wie oft> <bau,...>   Kaempfe ohne Bild: Sieg, Dauer, Rest
func messen(a: PackedStringArray) -> void:
	for n in a[4].split(","):      # Bau, danach Aenderungen: beste:arm0=klinge:panzer=2
		var bau: Dictionary = BAUTEN[n.split(":")[0]].duplicate(); for q in n.split(":").slice(1): bau[q.split("=")[0]] = q.split("=")[1]
		if not Daten.werte(bau).geht: print("GEHT NICHT ", n); continue
		var zt := []; var siege := 0; var rest := 0.0; var schwer := 0; var aus := 0; var ab_ := 0; var hoch := 0.0
		for i in int(a[3]):
			seed(100 + i); var k := Kampf.new(); m.add_child(k); k.bauen(m.mat, m.klang, bau, int(a[1]), false); k.set_process(false); var bot := Bot.new(k, float(a[2])); bot.uhr = i * 1.7; k.eingabe = bot.eingabe
			var t := 0.0
			while k.phase != "ende" and t < 400.0: k.takt(1.0 / 60.0); k.eff.l.clear(); t += 1.0 / 60.0
			if k.gegner.tot: siege += 1; zt.append(k.zeit); rest += k.spieler.anteil("rumpf")
			schwer += k.schwere; aus += k.notaus_zahl; ab_ += k.getrennt; k.free()
		zt.sort(); print("G%s %-8s gut %s Siege %d/%s Zeit %s Rest %.2f schwer %.1f notaus %.1f ab %.1f" % [a[1], n, a[2], siege, a[3], zt.map(func(x): return snappedf(x, 0.1)), rest / maxf(siege, 1), schwer / float(a[3]), aus / float(a[3]), ab_ / float(a[3])])
	get_tree().quit()
# bestbau <gegner> <startbau> [sekunden]   sucht den schnellsten Bauplan gegen einen Gegner: ein Platz nach dem anderen, alle Teile, bis nichts mehr schneller wird (MX-W22)
func _dauer(bau: Dictionary, nr: int, koennen: float, lauf: int, grenze := 200.0) -> float:      # Zeit bis zum Sieg, 999 ohne Sieg
	seed(100 + lauf); var k := _kampf(bau, nr); var bot := Bot.new(k, koennen); bot.uhr = lauf * 1.7; k.eingabe = bot.eingabe; var t := 0.0
	while k.phase != "ende" and t < grenze + 6.0 and k.zeit < grenze: k.takt(1.0 / 60.0); k.eff.l.clear(); t += 1.0 / 60.0
	var z: float = k.zeit if k.gegner.tot else 999.0; k.free(); return z
func _mittel(bau: Dictionary, nr: int, koennen: float, n: int, grenze := 200.0) -> float:
	var g := 0.0
	for i in n: g += _dauer(bau, nr, koennen, i, grenze)
	return g / n
func bestbau(a: PackedStringArray) -> void:
	var nr := int(a[1]); var b: Dictionary = BAUTEN[a[2]].duplicate(); var ende := Time.get_ticks_msec() + (float(a[3]) if a.size() > 3 else 100.0) * 1000.0
	var best := _mittel(b, nr, 1.0, 2); var neu := true; var n := 0
	while neu and Time.get_ticks_msec() < ende:
		neu = false
		for p in ["arm0", "arm1", "schulter0", "schulter1", "rahmen", "modul", "unten", "panzer"]:
			for q in Daten.waehlbar(Daten.GRUPPE[p], b.rahmen if p != "rahmen" else "", p):
				if q == b[p] or Time.get_ticks_msec() > ende: continue
				var c: Dictionary = Daten.umbau(b, q) if p == "rahmen" else b.merged({p: q}, true)
				for mo in ["4", "3", "2", "1"]:
					if Daten.passt("motor", mo, c.rahmen) and Daten.gueltig(c.merged({motor = mo}, true)): c.motor = mo; break
				if not Daten.gueltig(c): continue
				n += 1; var t := _dauer(c, nr, 1.0, 0, best * 1.2)
				if t < best * 1.1: t = (t + _dauer(c, nr, 1.0, 1, best * 1.3)) * 0.5
				if t < best - 0.05: best = t; b = c; neu = true
	print("BESTBAU G%d %.2f %s %s Versuche %d %s" % [nr, best, "fertig" if not neu else "abgebrochen", a[2], n, JSON.stringify(b)]); get_tree().quit()
# kassebau <gegner> <startzahl> <sekunden> [bau als JSON]   schnellster Bauplan, den man vor diesem Gegner bezahlen kann (MX-W23): zufaellig ein bis drei Plaetze aendern, behalten was schneller ist
func kassebau(a: PackedStringArray) -> void:
	var nr := int(a[1]); var wahl := RandomNumberGenerator.new(); wahl.seed = int(a[2]); var ende := Time.get_ticks_msec() + float(a[3]) * 1000.0; var b: Dictionary = JSON.parse_string(a[4]) if a.size() > 4 else Daten.START.bau.duplicate(); var n := 0; var schon := {}
	for i in 40:      # zu teurer Anfang: Stufe fuer Stufe billiger, bis die Kasse reicht
		if Daten.leistbar(b, nr) and Daten.gueltig(b): break
		var p: String = ["panzer", "zielhilfe", "steuerung", "motor", "unten", "modul", "schulter1"][i % 7]; var c := b.duplicate()
		if p in ["panzer", "zielhilfe", "steuerung", "motor"]: c[p] = str(maxi(int(b[p]) - 1, 0 if p == "panzer" else 1))
		elif i > 13: c[p] = "zweibein" if p == "unten" else ""
		if Daten.werte(c).geht: b = c
	var best := _mittel(b, nr, 1.0, 2); var seit := 0
	while Time.get_ticks_msec() < ende:
		var c := b.duplicate()
		for i in wahl.randi_range(1, 2 if seit < 60 else 4):
			var p: String = Daten.PLAETZE[wahl.randi() % Daten.PLAETZE.size()]; var L: Array = Daten.waehlbar(Daten.GRUPPE[p], c.rahmen if p != "rahmen" else "", p).keys(); var q: String = L[wahl.randi() % L.size()]
			c = Daten.umbau(c, q) if p == "rahmen" else c.merged({p: q}, true)
		if schon.has(c.hash()) or not Daten.gueltig(c) or not Daten.leistbar(c, nr): continue
		schon[c.hash()] = true; n += 1; seit += 1; var t := _dauer(c, nr, 1.0, 0, minf(best, 200.0) * 1.2)
		if t < best * 1.1: t = (t + _dauer(c, nr, 1.0, 1, best * 1.3)) * 0.5
		if t < best - 0.05: best = t; b = c; seit = 0
	print("BESTBAU ", JSON.stringify({nr = nr, saat = int(a[2]), zeit = snappedf(best, 0.01), versuche = n, seit = seit, kosten = Daten.kosten(b), kasse = Daten.kasse(nr), bau = b})); get_tree().quit()
# typbau <gegner> <startzahl> <anzahl>   uebliche Mechs an dieser Stelle der Leiter (MX-W23): zufaellige Art und Waffen, dann ausgebaut, bis die Kasse leer ist; Zeit eines sehr guten Menschen, nur Siege
func typbau(a: PackedStringArray) -> void:
	var nr := int(a[1]); var wahl := RandomNumberGenerator.new(); wahl.seed = int(a[2]); var o := []; var n := 0
	while n < int(a[3]):
		var b: Dictionary = Daten.umbau(Daten.START.bau, Daten.rahmenwahl[wahl.randi() % Daten.rahmenwahl.size()])
		for i in 60:
			var p: String = Daten.PLAETZE[wahl.randi() % Daten.PLAETZE.size()]; if p == "rahmen": continue
			var L: Array = Daten.waehlbar(Daten.GRUPPE[p], b.rahmen, p).keys(); var q: String = L[wahl.randi() % L.size()]
			if q == "" or (p in ["motor", "panzer", "steuerung", "zielhilfe"] and int(q) < int(b[p])) or (p in ["arm0", "arm1", "schulter0", "schulter1", "modul", "unten"] and i > 25 and b[p] != ""): continue
			var c := b.merged({p: q}, true); if Daten.gueltig(c) and Daten.leistbar(c, nr): b = c
		if not Daten.gueltig(b) or not Daten.leistbar(b, nr) or (b.arm0 == "" and b.arm1 == ""): continue
		n += 1; var t0 := _dauer(b, nr, MENSCH, 0); var t1 := _dauer(b, nr, MENSCH, 1) if t0 < 999.0 else 999.0
		if t1 < 999.0: o.append({zeit = snappedf((t0 + t1) * 0.5, 0.1), bau = b})
	print("BESTBAU ", JSON.stringify({nr = nr, versuche = n, siege = o.size(), alle = o})); get_tree().quit()
# Derselbe Kampf mit demselben Zufall endet immer gleich, auch wenn der Rechner zwischendurch stockt (vorher zogen Klaenge aus dem Zufall des Kampfes, je nach echter Uhr)
func p_gleich() -> void:
	const Klang = preload("res://arkade/arkade_mechs/klang.gd")
	var o := []
	for eigen in [true, false]:
		Klang.eigen = eigen; var z := []
		for stockt in [0, 1, 3]:
			seed(100); var k := _kampf(Daten.BESTBAU[9].duplicate(), 9); var bot := Bot.new(k, MENSCH); k.eingabe = bot.eingabe
			for i in 900:
				k.takt(1.0 / 60.0); k.eff.l.clear()
				if stockt: OS.delay_msec(stockt * 2)
			z.append([k.spieler.global_position, k.gegner.global_position, k.gegner.anteil("rumpf"), k.spieler.anteil("rumpf"), k.zeit]); k.free()
		o.append(z)
	Klang.eigen = true
	sagt("Kampf wiederholbar, auch wenn der Rechner stockt", o[0][0] == o[0][1] and o[0][0] == o[0][2], str(o[0].map(func(q): return [snappedf(q[2], 0.001), snappedf(q[3], 0.001)])))
	sagt("Gegenprobe: Klang aus dem Zufall des Kampfes faellt auf", o[1][0] != o[1][1] or o[1][0] != o[1][2], str(o[1].map(func(q): return [snappedf(q[2], 0.001), snappedf(q[3], 0.001)])))
# Bestenliste (MX-W22): kein Platz schneller als die gemessene Untergrenze, Platz 1 fuer einen sehr guten Menschen zu schaffen, gemessene Werte noch gueltig
func p_liste() -> void: _liste(range(0, 5)); _liste_nico()
func p_liste2() -> void: _liste(range(5, 10))
func _liste(welche: Array) -> void:
	var unter := []; var hart := []; var alt := []; var tafel := []
	for n in welche:
		var bau: Dictionary = Daten.BESTBAU[n].duplicate(); var w: Array = Array(m.wirt.Werte(n)); var g := _mittel(bau, n, 1.0, 4); var me := _mittel(Daten.TYPBAU[n], n, MENSCH, 8)
		if w[0] < g: unter.append(n)
		if me > w[0] * 1.05: hart.append(n)
		if absf(g - Daten.GRENZE[n]) > Daten.GRENZE[n] * 0.10: alt.append([n, snappedf(g, 0.1), Daten.GRENZE[n]])
		tafel.append("%s Grenze %.1f, Mensch %.1f, Liste %.1f bis %.1f" % [Daten.GEGNER[n].name, g, me, w[0], w[9]])
	sagt("Bestenliste: kein Platz unter der Untergrenze", unter.is_empty(), "; ".join(tafel)); sagt("Bestenliste: Platz 1 ist zu schaffen", hart.is_empty(), str(hart)); sagt("Bestenliste: Messwerte passen noch zu den Mechs", alt.is_empty(), str(alt))
func _liste_nico() -> void:
	var w: Array = Array(m.wirt.Werte(1)); var platz := 1 + w.filter(func(x): return x < 68.5).size(); sagt("Nicos 1:08.5 gegen die Zwickmuehle steht in der Liste", platz <= 10, "Platz %d, Liste %.1f bis %.1f" % [platz, w[0], w[9]]); sagt("  Gegenprobe: in der Liste aus Testprogramm 2 (0:11.6 bis 0:37) nicht", 68.5 > 11.6 / 1.25 * 4.0)
	var lang: Dictionary = m.wirt.Ergebnis(1, 171.4, true, "Nico"); var kurz: Dictionary = m.wirt.Ergebnis(1, 20.0, true, "Nico"); var satz := [Menue.platz(lang.platz, "Nico"), Menue.platz(kurz.platz, "Nico")]
	sagt("Zeit ausserhalb der ersten zehn nennt keinen Platz 0", not satz[0].contains("0.") and satz[1].contains(". Nico"), str(satz))
	w = Array(m.wirt.Werte(0)); platz = 1 + w.filter(func(x): return x < 23.1).size(); sagt("Nicos 0:23.1 gegen Blechkopf ist ein guter Platz", platz <= 3, "Platz %d" % platz)
	sagt("Zwickmuehle: der uebliche Mech ist beim ersten Mal bezahlbar", Daten.gueltig(Daten.TYPBAU[1]) and Daten.leistbar(Daten.TYPBAU[1], 1), "%s von %s" % [Daten.kosten(Daten.TYPBAU[1]), Daten.kasse(1)]); sagt("  Gegenprobe: der schnellste Mech ist es dort nicht", not Daten.leistbar(Daten.BESTBAU[1], 1), str(Daten.kosten(Daten.BESTBAU[1])))
	var me := _mittel(Daten.BESTBAU[0].duplicate(), 0, MENSCH, 4); sagt("  Gegenprobe: Platz 1 aus Testprogramm 1d (0:05.5) ist nicht zu schaffen", me > 5.5 * 1.05, "%.1f s" % me)
	var g := _mittel(Daten.BESTBAU[1].duplicate(), 2, 1.0, 2); sagt("  Gegenprobe: ein anderer Gegner passt nicht zum Messwert", absf(g - Daten.GRENZE[1]) > Daten.GRENZE[1] * 0.10, "%.1f statt %.1f" % [g, Daten.GRENZE[1]])
	var L: Array = Array(m.wirt.Werte(Daten.GEGNER.size())); sagt("Ganze Leiter nicht schneller als alle Untergrenzen zusammen", L[0] > Daten.GRENZE.reduce(func(x, y): return x + y), "Liste %.0f bis %.0f s" % [L[0], L[9]])
# Platz 1 im echten Ablauf (Nico 28.12.2026: "es soll immer erreichbar sein", MX-W25): Kampf ueber main.kaempfen mit Einmarsch, Anlauf, Nachladen und Eintrag in die Bestenliste.
# Es spielt der Probespieler mit dem Koennen eines sehr guten Menschen und einem Mech, den man dort beim ersten Mal bezahlen kann. [Lauf-Nummer oder 0, Zeit, Platz, alle Zeiten]
func _echt(nr: int, bau: Dictionary, laeufe: int, koennen: float) -> Array:
	var alle := []
	for lauf in laeufe:
		m.stand.d.bau = bau.duplicate(); seed(700 + lauf); m.kaempfen(nr)
		for i in 5: await get_tree().process_frame
		var k: Kampf = m.kampf; var bot := Bot.new(k, koennen); bot.uhr = lauf * 1.7; k.eingabe = bot.eingabe; var i := 0
		while m.kampf_offen and i < 60 * 300: i += 1; await get_tree().process_frame
		k.set_process(false)
		alle.append(snappedf(k.zeit, 0.1) if k.gegner.tot else -1.0); var e: Dictionary = m.wirt.Eigen(nr)
		if e.platz == 1: return [lauf + 1, snappedf(e.best, 0.1), 1, alle]
	return [0, 0.0, 0, alle]
func p_platz1() -> void:
	var fehlt := []; var teuer := []; var tafel := []
	for n in Daten.GEGNER.size():
		if OS.has_environment("GEGNER") and not str(n) in OS.get_environment("GEGNER").split(","): continue
		var b: Dictionary = Daten.TYPBAU[n]; var w: float = m.wirt.Werte(n)[0]; if not (Daten.gueltig(b) and Daten.leistbar(b, n)): teuer.append(n)
		var e: Array = await _echt(n, b, 6, MENSCH); if e[0] == 0: fehlt.append(n)
		tafel.append("%s: Platz 1 %.1f, erreicht %.1f in Lauf %d (%s), Mech %s %s von %s" % [Daten.GEGNER[n].name, w, e[1], e[0], e[3], b.rahmen, Daten.kosten(b), Daten.kasse(n)])
	sagt("Platz 1 im echten Ablauf erreicht", fehlt.is_empty() and not tafel.is_empty(), "; ".join(tafel)); sagt("Mechs dafuer sind dort beim ersten Mal bezahlbar", teuer.is_empty(), str(teuer))
func p_platz1alt() -> void:      # Gegenprobe: die Liste aus Testprogramm 2b mit demselben Mech
	m.wirt.Bestwerte(PackedFloat64Array([18.4, 37.5, 25.3, 34.6, 31.3, 35.9, 30.4, 36.4, 23.4, 61.5].map(func(x): return x / 1.25)), 512.0)
	var e: Array = await _echt(0, Daten.TYPBAU[0], 6, MENSCH); sagt("  Gegenprobe: Platz 1 beim Blechkopf aus Testprogramm 2b (0:18.4) ist mit diesem Mech nicht zu schaffen", e[0] == 0, str(e[3])); Daten.bestwerte(m.wirt)
# kreuz <gegner,...> <datei>   jeder Bauplan der Datei (JSON-Liste) gegen jeden Gegner: schnellster mit fehlerfreiem Spieler, dazu die Zeit eines sehr guten Menschen (MX-W22)
func kreuz(a: PackedStringArray) -> void:
	var L: Array = JSON.parse_string(FileAccess.get_file_as_string(a[2])).filter(func(b): return Daten.gueltig(b))
	for nr in a[1].split(","):
		var best := 999.0; var bb := {}
		for b in L:
			var t := _mittel(b, int(nr), 1.0, 2, best * 1.4)
			if t < best: best = t; bb = b
		print("KREUZ ", JSON.stringify({nr = int(nr), grenze = snappedf(_mittel(bb, int(nr), 1.0, 4), 0.1), mensch = snappedf(_mittel(bb, int(nr), MENSCH, 4), 0.1), schwach = snappedf(_mittel(bb, int(nr), 0.0, 4), 0.1), bau = bb}))
	get_tree().quit()
const MENSCH := 0.2      # Koennen eines sehr guten Menschen am Probespieler; Nicos 0:23.1 gegen Blechkopf entspricht Koennen 0,0 (gemessen 0:23.6)
# koennen <gegner> <bau als JSON>   dieselbe Maschine mit verschieden guten Spielern
func koennen(a: PackedStringArray) -> void:
	var b: Dictionary = JSON.parse_string(a[2]); var o := []
	for g in [1.0, 0.8, 0.6, 0.4, 0.2, 0.0]: o.append("%.1f: %.1f" % [g, _mittel(b, int(a[1]), g, 4)])
	print("KOENNEN G%s %s" % [a[1], ", ".join(o)]); get_tree().quit()
# leiterzeit <kauf|kauf|kauf> <kaempfe je Gegner>   ganze Leiter vom Start mit selbst verdientem Geld, schnellster Lauf ohne Niederlage. kauf = platz:teil,... vor jedem Gegner
func leiterzeit(a: PackedStringArray) -> void:
	for plan in a.slice(1):
		var zeiten := []
		for lauf in 2:
			var s := Stand.new("user://leiterzeit_%d.json" % OS.get_process_id()); s.neu(); var ok := true; var ges := 0.0; var einzeln := []
			for nr in plan.split("|").size():
				for q in plan.split("|")[nr].split(",", false): if not s.einbauen(q.split(":")[0], q.split(":")[1]): einzeln.append("NICHT " + q + " " + s.hindernis(q.split(":")[0], q.split(":")[1]))
				seed(100 + lauf); var k := _kampf(s.d.bau, nr); var bot := Bot.new(k, 1.0); bot.uhr = lauf * 1.7; k.eingabe = bot.eingabe; var t := 0.0
				while k.phase != "ende" and t < 200.0: k.takt(1.0 / 60.0); k.eff.l.clear(); t += 1.0 / 60.0
				ok = ok and k.gegner.tot; ges += k.zeit; einzeln.append(snappedf(k.zeit, 0.1)); s.eintragen(k.ergebnis()); k.free()
			zeiten.append([snappedf(ges, 0.1) if ok else -1.0, einzeln])
		zeiten.sort_custom(func(x, y): return x[0] < y[0]); print("LEITER ", plan, " ", zeiten)
	get_tree().quit()
# kulissefilm <ordner>: Video der Hangar-Kulisse (ARK-104/ARK-97): Kamera faehrt von nah nach weit und zurueck, dann dreht sich der Mech einmal. Jedes zweite Bild als jpg (30 je Sekunde)
func kulissefilm(a: PackedStringArray) -> void:
	if OS.get_environment("MX_KULISSE_ECHT") != "": Hangar.backen = true      # Vergleich: Kulisse als echte Dreiecke wie vor ARK-104
	m.stand.d.siege = 2; m.stand.d.kronen = 5400; m.stand.d.stahl = 420; m.stand.d.kupfer = 160; m.werkstatt(); var h: Hangar = m.hangar
	DirAccess.make_dir_recursive_absolute(a[1]); h._platz("motor"); await _warte(30)
	var schreiben := func() -> void: if Engine.get_process_frames() % 2 == 0: get_viewport().get_texture().get_image().save_jpg("%s/b%06d.jpg" % [a[1], Engine.get_process_frames()], 0.92)
	RenderingServer.frame_post_draw.connect(schreiben)
	await _warte(30); h.set_process(false)      # die Kamera faehrt selbst zwischen den beiden Blicken der Werkstatt (nah = weit 0, ueber zwei Kartenreihen = weit 1)
	for i in 240: h._kamera(0.5 + 0.5 * cos(i / 240.0 * TAU)); h._haltung(1.0 / 60.0); await _warte(1)
	h.set_process(true)
	for i in 120: h.dreh += 3.0; await _warte(1)
	RenderingServer.frame_post_draw.disconnect(schreiben); print("FILM fertig"); get_tree().quit()
# werkstatt <ordner> [a|b|c|mechs:bau,...]   (Teile einzeln, laufen nebeneinander) Bilder von Starttafel, Werkstatt, Gegnerwahl, Bestenliste, Pause, Ergebnis
func werkstatt(a: PackedStringArray) -> void:
	if OS.get_environment("MX_KULISSE_ECHT") != "": Hangar.backen = true      # Vergleich: Kulisse als echte Dreiecke wie vor ARK-104
	m.stand.d.siege = 2; m.stand.d.kronen = 5400; m.stand.d.stahl = 420; m.stand.d.kupfer = 160; m.wirt.Ergebnis(0, 52.3, true, "Nico"); m.werkstatt(); var h: Hangar = m.hangar
	var nur := a[2] if a.size() > 2 else "abc"; var alle := [["arm0", "klinge"], ["arm1", "mini"], ["rahmen", "bastion"], ["rahmen", "titan"], ["titan", "emp"], ["unten", "ketten"], ["schulter1", "raketen"], ["modul", "huelle"], ["motor", "2"]]
	for i in alle.size():
		var q: Array = alle[i]; if nur.begins_with("mechs:") or not nur.contains("a" if i < 4 else "b"): continue
		if q[0] == "titan": m.stand.d.bau = BAUTEN.titan2.duplicate(); q[0] = "arm0"      # grosser Mech ueber zwei Kartenreihen
		h._platz(q[0]); h._waehlen(q[1]); await _warte(30); await bild(a[1] + "/w2_%s_%s.png" % q)
	if nur.begins_with("mechs:"):      # jede Art mit ihrem Bauplan in der Werkstatt, mechs:scout2,titan2
		for n in nur.substr(6).split(","): m.stand.d.bau = BAUTEN[n].duplicate(); m.werkstatt(); h.zeigen(m.stand.d.bau); h.auffrischen(); h._platz("rahmen"); await _warte(20); await bild("%s/ws_%s.png" % [a[1], n])
	if nur.begins_with("mechs:") or not nur.contains("c"): get_tree().quit(); return
	m.start_tafel(); await bild(a[1] + "/w1_start.png"); m._zu(); h._arena_auf(); await bild(a[1] + "/w3_gegner.png"); h._arena_auf(true); await bild(a[1] + "/w4_liste.png"); h._arena_zu()
	m.pausieren(); await bild(a[1] + "/w5_pause.png"); m.weiter()
	for s in [true, false]:
		var e := {sieg = s, zeit = 71.4, nummer = 1, getrennt = 2, rumpf = 0.6, stahl = 100, kupfer = 45, kronen = 1980 if s else 150, zeilen = [["Preisgeld", 1300], ["Abgetrennte Teile: 2", 200], ["Heiler Rumpf: 60 %", 230], ["Kühler Kopf, keine Abschaltung", 130]] if s else [["Antrittsgeld", 150]]}
		m.stand.d.siege = 1; m.fertig(e); await bild(a[1] + "/w6_%s.png" % ("sieg" if s else "niederlage")); m._zu()
	get_tree().quit()
# groesse [rahmen,...]   schwerster Bauplan je Rahmen und Unterteil: erst jede Armwaffe, dann mit der schwersten jede Schulter, alle kaufbaren Teile
func groesse(a: PackedStringArray) -> void:
	for ra in (a[1].split(",") if a.size() > 1 else PackedStringArray(Daten.rahmenwahl)):
		var arme := Daten.waehlbar("arm", ra, "arm0").keys().filter(func(w): return w != "" and Daten.passt("arm0", w, ra)); var sch := Daten.waehlbar("schulter", ra, "schulter0").keys().filter(func(w): return w != "" and Daten.passt("schulter0", w, ra))
		for un in Daten.waehlbar("unten", ra):
			var g := [0, 0, 9.0, "", ""]
			for q in arme.map(func(w): return [w, "raketen"]) + sch.map(func(w): return ["", w]):
				var ar: String = q[0] if q[0] != "" else g[3]; var su: String = q[1] if q[1] in sch else sch[0]
				var f := Mech.forme({rahmen = ra, unten = un, arme = [ar, ar], schultern = [su, su], panzer = 4, module = ["duese"], det = 1}, Kampf.ROT, Kampf.CREME, Kampf.GLUT, 0.8, Kampf.GRENZE_S); var sc: int = f.schatten.surface_get_array_len(0) / 3
				if f.dreiecke + sc > g[0] + g[1]: g = [f.dreiecke, sc, f.fein, ar, su]
			print("GROESSE %s %s %s" % [ra, un, g])
	get_tree().quit()
# ende   spielt Klaenge und beendet wie der Knopf in der Pause (Gegenprobe: ende hart). Ausgabe des Programms darf keine liegengebliebenen Klaenge nennen
func ende(a: PackedStringArray) -> void:
	m.klang.musik_an("musik_kampf"); await get_tree().process_frame; m.klang.spiel("kanone"); m.klang.spiel("raketen"); await get_tree().process_frame
	if a.has("hart"): get_tree().quit()
	else: m.beenden()
# hieb <ordner>   Laserschwert in vier Augenblicken des Hiebs, von hinten wie im Spiel
func hieb(a: PackedStringArray) -> void:
	seed(7); var k := Kampf.new(); m.add_child(k); k.bauen(m.mat, m.klang, BAUTEN.titan2, 0); m.kampf = k; m.anzeige(k); k.set_process(false); k.phase = "kampf"; k.ki.t = 99.0; var f := {an = false}
	k.gegner.global_position = Vector3(0, 0, 10); k.spieler.global_position = Vector3(0, 0, 19); k.eingabe = func(_dt): return {lauf = Vector3.ZERO, feuer = f.an}
	for i in 60: k.takt(1.0 / 60.0); k.eff.l.clear()
	f.an = true; var n := 0; var s: Dictionary = k.spieler.waffe.arm0
	for i in 60:
		k.takt(1.0 / 60.0)
		if s.hieb > 0.0 and 1.0 - s.hieb >= [0.2, 0.42, 0.6, 0.85][n]:
			for j in 5: k.eff.l.clear(); k.bild(); await get_tree().process_frame
			await RenderingServer.frame_post_draw
			get_viewport().get_texture().get_image().save_png("%s/hieb%d.png" % [a[1], n]); n += 1
			if n == 4: break
		k.eff.l.clear()
	get_tree().quit()
# nah <datei> [1c]   der schlechteste Blick der Sichtpruefung: Titan 4 m vor dem Gegner, Blick steil nach unten (MX-W16); 1c = Kamera aus Testprogramm 1c
func nah(a: PackedStringArray) -> void:
	if a.has("1c"): Kampf.kam = Kampf.KAM_1C.duplicate()
	seed(7); var k := Kampf.new(); m.add_child(k); k.bauen(m.mat, m.klang, BAUTEN.titan2, 0); m.kampf = k; m.anzeige(k); k.set_process(false); k.phase = "kampf"; k.ki.t = 99.0
	k.spieler.global_position = Vector3(-1.3, 0, -24.8); k.gegner.global_position = Vector3(-5.3, 0, -24.2); k.ki.d = k.ki.d.duplicate(); k.ki.d.feuer = 0.0
	var q := k.gegner.global_position - k.spieler.global_position; k.gier = atan2(-q.x, -q.z); k.nick = -1.2
	k.eingabe = func(_dt): return {lauf = Vector3.ZERO}
	for i in 40: k.takt(1.0 / 60.0); k.eff.l.clear(); k.gegner.global_position = Vector3(-5.3, 0, -24.2); k.spieler.global_position = Vector3(-1.3, 0, -24.8); k.nick = -1.2
	for j in 5: k.eff.l.clear(); k.bild(); await get_tree().process_frame
	await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_png(a[1]); get_tree().quit()
# feinheit   Dreiecke der Kampf-Mechs je Rundungsstufe, mit und ohne aufgesetzte Technik
func feinheit(_a: PackedStringArray) -> void:
	for n in ["scout2", "bastion3", "titan2", "titan3"]:
		for det in [1, 0]:
			var z := []
			for f in [0.8, 0.6, 0.5, 0.4, 0.35, 0.3, 0.25, 0.2, 0.15]:
				var b: Dictionary = BAUTEN[n]; var r := Mech.forme({rahmen = b.rahmen, unten = b.unten, arme = [b.arm0, b.arm1], schultern = [b.schulter0, b.schulter1], panzer = int(b.panzer), module = [b.modul], spiel = true, det = det}, Kampf.ROT, Kampf.CREME, Kampf.GLUT, f)
				z.append("%.2f: %d+%d" % [f, r.dreiecke, r.schatten.surface_get_array_len(0) / 3])
			print("FEIN ", n, " det ", det, "  ", "  ".join(z))
	get_tree().quit()
# teile <ordner> [namen,...]   freigestellte Vorschaubilder aller Teile fuer Hangar und Kampfanzeige
func teile(a: PackedStringArray) -> void:
	var v := SubViewport.new(); v.size = Vector2i(420, 260); v.transparent_bg = true; v.msaa_3d = Viewport.MSAA_4X; v.render_target_update_mode = SubViewport.UPDATE_ALWAYS; v.own_world_3d = true; add_child(v)
	var w := WorldEnvironment.new(); w.environment = Arena.umwelt("empty_warehouse_01.hdr", 1.0); w.environment.glow_enabled = false; v.add_child(w)
	var l := DirectionalLight3D.new(); v.add_child(l); l.rotation_degrees = Vector3(-40, 205, 0); l.light_energy = 2.4
	var c := Camera3D.new(); v.add_child(c); c.projection = Camera3D.PROJECTION_ORTHOGONAL; c.position = Vector3(0, 0, -40); c.rotation_degrees = Vector3(0, 180, 0); c.current = true
	var B := Basis.from_euler(Vector3(deg_to_rad(-14), deg_to_rad(35), 0)); var R := Kampf.ROT; var C := Kampf.CREME
	var NW := ["mini", "schwer", "zwilling", "klinge", "emp", "kasten9", "sturm", "praezision", "faust", "rotation", "klaue", "waben", "doppel", "vipergewehr", "artillerie"]
	for u in a[2].split(",") if a.size() > 2 else PackedStringArray(NEU + NW + ["zweibein", "vierbein", "ketten", "raeder", "kanone", "gatling", "schiene", "raketen", "moerser", "schild", "niete", "feile", "meissel", "ramme", "amboss", "hochofen", "motor", "steuerung", "zielhilfe", "kuehler", "duese", "platten", "flicker", "panzer", "laser", "plasma", "spritze", "huelle"]):
		var n := Node3D.new(); v.add_child(n); var b := Bau.new(); b.schatten = false; var ST := MechBau.ST; var DK := MechBau.DK
		if u in ["zweibein", "vierbein", "ketten", "raeder", "hover"]:
			var me := Chassis.new(b, Transform3D(), R, C, Kampf.GLUT); me.det = 1; me.K("unten", Transform3D()); me.call("_" + u, {"zweibein": 3.65, "vierbein": 3.3, "ketten": 2.2, "raeder": 2.0, "hover": 3.2}[u], 1.0, 1.0, {})
		elif u in SPIELBAR:
			var me: Chassis = (Entwurf if u in NEU else Chassis).new(b, Transform3D(), R, C, Kampf.GLUT); me.det = 1; var pl := Daten.umbau(BAUTEN.start, u) if u in NEU else {arm0 = "", arm1 = "", schulter0 = "", schulter1 = ""}; me.baue({spiel = true, rahmen = u, unten = "zweibein", arme = [pl.arm0, pl.arm1], schultern = [pl.schulter0, pl.schulter1], det = 1})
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
					for i in (3 if u == "panzer" else 2): b.platte(Transform3D(Basis(), Vector3(0.25 * i - 0.2, 0.12 * i, 0.8 - 0.8 * i)), [[-1.0, 1.3, 1.0, 0, 0, 2.4, -130, -50], [0.0, 1.6, 1.2, 0, 0, 2.4, -140, -40], [1.0, 1.3, 1.0, 0, 0, 2.4, -130, -50]], [MechBau.PZ.lightened(0.15), R, C][i] if u == "panzer" else [R, C][i], 0.16, 0.0, 12, Bau.LACK, 0.0, true)
				"flicker":
					b.dreh(Transform3D(Basis(), Vector3(-0.8, -1.0, 0)), [[0.6, 0.0], [0.6, 0.2], [0.35, 0.4], [0.3, 0.6]], R, Bau.LACK, 22); b.stab(Vector3(-0.8, -0.4, 0), Vector3(-0.3, 0.8, 0), 0.18, ST, Bau.METALL, 14); b.dreh(Bau.zw(Vector3(-0.3, 0.8, -0.3), Vector3(-0.3, 0.8, 0.3)), [[0.01, -0.35], [0.32, -0.3], [0.32, 0.3], [0.01, 0.35]], C, Bau.LACK, 18); b.stab(Vector3(-0.3, 0.8, 0), Vector3(0.9, 0.3, 0), 0.15, ST, Bau.METALL, 14); b.dreh(Bau.zw(Vector3(0.9, 0.3, 0), Vector3(1.15, -0.4, 0)), [[0.2, -0.45], [0.22, -0.1], [0.06, 0.37]], R, Bau.LACK, 16); b.dreh(Transform3D(Basis(), Vector3(1.17, -0.45, 0)), [[0.01, -0.12], [0.12, 0.0], [0.01, 0.12]], Color(0.5, 0.8, 1.0), Bau.GLAS, 12, 4.0)
				_:
					var me := Chassis.new(b, Transform3D(), R, C, Kampf.GLUT); me.det = 1
					if u in NW: me = Entwurf.new(b, Transform3D(), R, C, Kampf.GLUT); me.ra = "bastion"; me.det = 1
					if u == "zwilling": (me as Entwurf)._zwillingsrohr(Transform3D(), 1.0, 1.0)
					elif u == "vipergewehr": (me as Entwurf)._vipergewehr(Transform3D())
					else: me.waffe(Transform3D(), u)
			B = Basis.from_euler(Vector3(deg_to_rad(-10), deg_to_rad(68), 0)) if u in ["kanone", "gatling", "schiene", "raketen", "moerser", "schild", "laser", "plasma", "spritze"] + NW else Basis.from_euler(Vector3(deg_to_rad(-22), deg_to_rad(28), 0))
		b.rein(n, m.mat); var bx := AABB(b.v[0], Vector3.ZERO)
		if u in ["zweibein", "vierbein", "ketten", "raeder"]: B = Basis.from_euler(Vector3(deg_to_rad(-14), deg_to_rad(35), 0))
		if u in ["panzer", "platten"]: B = Basis.from_euler(Vector3(deg_to_rad(-16), deg_to_rad(-62 if u == "panzer" else -48), 0))
		if u in SPIELBAR: B = Basis.from_euler(Vector3(deg_to_rad(-6), deg_to_rad(24), 0))
		bx = AABB(B * b.v[0], Vector3.ZERO)
		for p in b.v: bx = bx.expand(B * p)
		n.basis = B; n.position = -bx.get_center(); c.size = maxf(bx.size.y, bx.size.x * 260.0 / 420.0) * 1.14
		for i in 3: await get_tree().process_frame
		await RenderingServer.frame_post_draw
		v.get_texture().get_image().save_png("%s/teil_%s.png" % [a[1], u]); n.queue_free(); await get_tree().process_frame
	get_tree().quit()
func mx3(a: PackedStringArray) -> void: var n = load("res://arkade/arkade_mechs/bilder3.gd").new(); n.m = m; add_child(n); n.start(a)
# gegner <ordner>   Bilder der drei Gegner fuer die Gegnerwahl
func gegner(a: PackedStringArray) -> void:
	var v := SubViewport.new(); v.size = Vector2i(920, 420); v.transparent_bg = true; v.msaa_3d = Viewport.MSAA_4X; v.render_target_update_mode = SubViewport.UPDATE_ALWAYS; v.own_world_3d = true; add_child(v)
	var w := WorldEnvironment.new(); w.environment = Arena.umwelt("empty_warehouse_01.hdr", 1.0); w.environment.glow_enabled = false; v.add_child(w)
	var l := DirectionalLight3D.new(); v.add_child(l); l.rotation_degrees = Vector3(-35, 215, 0); l.light_energy = 2.2; var c := Camera3D.new(); v.add_child(c); c.fov = 24; c.current = true
	for n in Daten.GEGNER.size():
		if a.size() > 2 and not str(n) in a[2].split(","): continue
		var d: Dictionary = Daten.GEGNER[n]; var h := Mech.new(); v.add_child(h); h.kurs = deg_to_rad(24); h.rumpf = h.kurs; h.panzerart = d.panzer; h.aufbauen(d.bau.merged({det = 1}), d.farbe[0], d.farbe[1], d.licht, m.mat, 1.0, 0.8)
		for i in 60: h.bewegen(1.0 / 60.0, Vector3(-3, 3.0, -20))
		var ho := 0.0; var br := 0.0      # Hoehe und halbe Breite dieses Mechs, damit jeder ganz im Bild steht
		for q in _koerperteile(h): ho = maxf(ho, (q[0] as AABB).end.y); br = maxf(br, maxf((q[0] as AABB).end.x, -(q[0] as AABB).position.x))
		ho = maxf(ho * 1.06, br * 1.30)
		c.look_at_from_position(Vector3(0, ho * 0.52, -ho * 2.55), Vector3(0, ho * 0.47, 0))
		for i in 4: await get_tree().process_frame
		await RenderingServer.frame_post_draw
		v.get_texture().get_image().save_png("%s/gegner%d.png" % [a[1], n]); h.queue_free(); await get_tree().process_frame
	get_tree().quit()

# =============================================================== Pruefungen mit Gegenprobe:  pruefen <name,...>
var rot := 0
func sagt(n: String, gut: bool, t := "") -> void:
	if not gut: rot += 1
	print("%s %s%s" % ["GUT   " if gut else "FEHLER", n, "  " + t if t != "" else ""])
func pruefen(a: PackedStringArray) -> void:
	for n in a[1].split(","): await call("p_" + n)
	print("PRUEFUNG %s: %d Fehler" % [a[1], rot]); get_tree().quit(1 if rot else 0)
func _kampf(bau: Dictionary, nr := 0) -> Kampf:
	var k := Kampf.new(); m.add_child(k); k.bauen(m.mat, m.klang, bau, nr, false); k.set_process(false); return k
const NEU := ["scout", "bastion", "titan", "viper", "specter", "atlas", "spider", "crusher", "phantom", "aegis"]      # im Testprogramm waehlbar
const SPIELBAR := ["scout", "bastion", "titan", "viper", "specter", "atlas", "spider", "crusher", "phantom", "aegis", "niete", "feile", "meissel", "ramme", "amboss", "hochofen"]
# Alle Spieler-Bauplaene fuer Bewegung und Schuss: 9 Rahmen x 4 Unterteile
func _plaene() -> Array:
	var o := []
	for r in SPIELBAR:
		if OS.has_environment("RAHMEN") and not r in OS.get_environment("RAHMEN").split(","): continue      # Teile einzeln, laufen nebeneinander
		for u in ["zweibein", "vierbein", "ketten", "raeder"]: o.append(BAUTEN.stark.merged({rahmen = r, unten = u}, true))
		if r == "aegis": o.append(BAUTEN.stark.merged({rahmen = r, unten = "hover"}, true))
	return o
# 1  Der Schuss kommt aus der Muendung und fliegt durch den Mauspunkt
func _schussfehler(schief: float) -> Array:
	var weit := 0.0; var zahl := 0
	for b in _plaene():
		for w in ["kanone", "gatling", "laser", "plasma", "spritze", "schiene", "emp", "mini", "schwer", "zwilling", "sturm", "rotation", "praezision"]:
			if not Daten.passt("arm0", w, b.rahmen): continue
			var bb: Dictionary = b.merged({arm0 = w, arm1 = "", schulter0 = "", schulter1 = "", zielhilfe = "3"}, true); var k := _kampf(bb); k.phase = "kampf"; k.gegner.global_position = Vector3(20, 0, 24); var sp := k.spieler
			for z in [Vector3(0, 0.0, 2), Vector3(-9, 6.0, -8), Vector3(8, 3.0, -20)]:
				k.geschosse.clear(); var g0: int = sp.gefeuert; sp.hitze = 0.0; sp.aus = 0.0; var art0: float = Daten.TEILE.arm[w].streu
				for i in 260:
					sp.tick(1.0 / 60.0, {ziel = z, feuer = true}); sp.hitze = 0.0
					if sp.gefeuert > g0 + 1 or (sp.gefeuert > g0 and i > 60): break
				if sp.gefeuert == g0: sagt("Schuss faellt", false, "%s %s" % [bb.unten, w]); continue
				var mu := sp.muendung("arm0"); zahl += 1; var ab := 0.0
				if w in ["laser", "schiene", "praezision"]:
					var ende: Vector3 = sp.waffe.arm0.ende if w == "laser" else k.geschosse[-1].z; var st: Vector3 = k.geschosse[-1].o if w != "laser" else mu
					ab = Geometry3D.get_closest_point_to_segment_uncapped(z + Vector3(schief, 0, 0), st, ende).distance_to(z)
				else:
					var g: Dictionary = k.geschosse[-1]; var p: Vector3 = g.o; var v: Vector3 = g.v; ab = INF; var t := 0.0
					if (p - mu).length() > 0.9: ab = 99.0      # nicht aus der Muendung
					while t < 2.0 and ab < 90.0 or t == 0.0:
						ab = minf(ab, p.distance_to(z + Vector3(schief, 0, 0)))
						if w == "spritze": v.y -= 18.0 * 0.002
						p += v * 0.002; t += 0.002
					var streu := deg_to_rad(art0) * mu.distance_to(z) * 1.5; ab = maxf(0.0, ab - streu)      # gewollte Streuung abziehen
					if w == "spritze" and mu.distance_to(z) > 25.0: ab = 0.0      # reicht mit Absicht nicht so weit
				weit = maxf(weit, ab)
			k.free()
	return [weit, zahl]
func p_schuss() -> void:
	var g := _schussfehler(0.0); sagt("Schuss trifft den Mauspunkt", g[0] < 0.25, "%d Schuesse, groesste Abweichung %.2f m" % [g[1], g[0]]); var s := _schussfehler(1.5); sagt("  Gegenprobe: 1,5 m versetzt faellt auf", s[0] >= 0.25, "%.2f m" % s[0])
# 2  Ein stehender Fuss bleibt fest und kein Fuss steckt im Boden
func _fuesse(schub: float) -> Array:
	var rutsch := 0.0; var tief := 0.0
	for b in _plaene():
		if b.unten in ["ketten", "raeder"]: continue
		var k := _kampf(b); k.gegner.global_position = Vector3(0, 0, -30); var sp := k.spieler; var alt := []
		for i in 900:
			var u := i / 60.0; sp.tick(1.0 / 60.0, {ziel = sp.global_position + Vector3(sin(u) * 20.0, 3, -20), lauf = Vector3(sin(u * 0.9), 0, cos(u * 0.63)) if fmod(u, 5.0) < 4.0 else Vector3.ZERO, stoss = i % 190 == 0})
			for f in sp.fuss: if schub > 0.0 and f.steht: f.p += Vector3(schub, -schub, 0)
			for j in sp.fuss.size():
				var f: Dictionary = sp.fuss[j]
				if j < alt.size() and f.steht and alt[j][1]: rutsch = maxf(rutsch, (f.p as Vector3).distance_to(alt[j][0]))
				tief = minf(tief, f.p.y)
			alt = sp.fuss.map(func(f): return [f.p, f.steht])
		k.free()
	return [rutsch, tief]
func p_fuss() -> void:
	var g := _fuesse(0.0); sagt("Fuss rutscht nicht und steht nicht im Boden", g[0] < 0.002 and g[1] > -0.001, "Rutschen %.4f m, tiefster Punkt %.4f m" % g); var s := _fuesse(0.02); sagt("  Gegenprobe: 2 cm Schub faellt auf", s[0] > 0.002 and s[1] < -0.001, "%.4f m" % s[0])
# 3  Getroffen wird genau, wer auf der gezeichneten roten Flaeche steht
func _bahnfehler(breiter: float) -> int:
	var k := _kampf(BAUTEN.real2, 2); var falsch := 0; seed(3)
	for i in 60:
		var w := randf() * TAU; var b := k.bahn(Vector3(randf_range(-15, 15), 0, randf_range(-15, 15)), Vector3(cos(w), 0, sin(w)), 4.2, 1.0, 10.0, k.gegner, "arm1"); b.t = 0.5; k._bahnbild()
		var V: PackedVector3Array = (k.bahnnetz.mesh as ArrayMesh).surface_get_arrays(0)[Mesh.ARRAY_VERTEX]; var P := PackedVector2Array([Vector2(V[0].x, V[0].z), Vector2(V[1].x, V[1].z), Vector2(V[2].x, V[2].z), Vector2(V[5].x, V[5].z)]); b.br += breiter
		for j in 200:
			var p := Vector3(randf_range(-33, 33), 0, randf_range(-33, 33)); if j % 2: p = b.a + b.ri * randf_range(-1, b.l + 1) + (b.ri as Vector3).cross(Vector3.UP) * randf_range(-3, 3)
			if Geometry2D.is_point_in_polygon(Vector2(p.x, p.z), P) != Kampf.auf_bahn(b, p):
				var rand := 9.0
				for e in 4: rand = minf(rand, Geometry2D.get_closest_point_to_segment(Vector2(p.x, p.z), P[e], P[(e + 1) % 4]).distance_to(Vector2(p.x, p.z)))
				if rand < 0.001: continue      # genau auf der Kante: Rechengenauigkeit, unter 1 mm
				falsch += 1
		k.bahnen.clear()
	k.free(); return falsch
func p_bahn() -> void:
	var g := _bahnfehler(0.0); sagt("Bahn trifft genau ihre Flaeche", g == 0, "12000 Punkte, %d falsch" % g); var s := _bahnfehler(0.6); sagt("  Gegenprobe: 60 cm breiter faellt auf", s > 0, "%d falsch" % s)
# 4  Man kann nie mehr Energie verbauen, als der Motor liefert, und nie Geld ausgeben, das man nicht hat
func p_energie() -> void:
	var s := Stand.new("user://pruefung_e.json"); seed(5); var falsch := 0; var ein := 0; var nein := 0
	for i in 6000:
		if i % 400 == 0: s.neu(); s.d.kronen = randi() % 12000; s.d.stahl = randi() % 900; s.d.kupfer = randi() % 400
		var p: String = Daten.PLAETZE.pick_random(); var w: String = Daten.waehlbar(Daten.GRUPPE[p]).keys().pick_random()
		if s.einbauen(p, w): ein += 1
		else: nein += 1
		var q := Daten.werte(s.d.bau)
		if q.verbrauch > q.liefert or not q.motor_passt or s.d.kronen < 0 or s.d.stahl < 0 or s.d.kupfer < 0: falsch += 1
	sagt("Energie und Kasse nie ueberzogen", falsch == 0 and ein > 200 and nein > 200, "%d Einbauten, %d abgelehnt, %d falsch" % [ein, nein, falsch])
	s.d.bau = BAUTEN.stark.merged({motor = "1"}, true); sagt("  Gegenprobe: starker Bauplan mit kleinem Motor faellt auf", not Daten.werte(s.d.bau).geht and s.hindernis("panzer", "0") != "")
# 5  Jede Schadensart wirkt im Kampf genau so, wie die Tabelle sagt
func p_schaden() -> void:
	var falsch := []; var n := 0
	for sa in Daten.ARTEN:
		for sch in ["", "huelle", "front"]:
			for pz in Daten.GEGEN_PANZER:
				var k := _kampf(BAUTEN.real2, {"": 0, "huelle": 1, "front": 2}[sch]); k.phase = "kampf"; var g := k.gegner; g.panzerart = pz; var r0: float = g.zonen.rumpf[0]; var h0 := g.huelle; var s0 := g.schild; var s := 20.0; n += 1
				var w: Array = Daten.GEGEN_SCHILD.get(sch, {}).get(sa, [0.0, 1.0]); var rest := s
				if sch == "front": k._wirkt(g, "", s, sa, g.global_position, Vector3.FORWARD, k.spieler, "kanone", Vector3.ZERO, true); rest = s * w[1]
				k._wirkt(g, "rumpf", rest, sa, g.global_position, Vector3.FORWARD, k.spieler, "kanone", Vector3.ZERO, false)
				for i in 900: k._saeure(g, 1.0 / 60.0)
				var soll_p: float = s * w[1] * Daten.GEGEN_PANZER[pz][sa]; var soll_s: float = s * (1.0 - w[1]) * w[0]; var ist_p: float = r0 - g.zonen.rumpf[0]; var ist_s: float = (h0 - g.huelle) + (s0 - g.schild)
				if absf(soll_p - ist_p) > 0.03 or absf(soll_s - ist_s) > 0.03: falsch.append([sa, sch, pz, soll_p, ist_p, soll_s, ist_s])
				k.free()
	sagt("Schadensarten wie in der Tabelle", falsch.is_empty(), "%d Faelle, falsch: %s" % [n, falsch])
	sagt("  Gegenprobe: Projektil auf Verbund ist nicht gleich Projektil auf Stahl", Daten.GEGEN_PANZER.verbund.projektil != Daten.GEGEN_PANZER.stahl.projektil)
# 6  Die Leiter ist mit selbst verdientem Geld zu schaffen, auch fuer schwache Spieler
const EINKAUF := [["arm0:kanone"], ["motor:2", "arm0:laser", "schulter1:raketen", "panzer:1"], ["rahmen:?", "modul:kuehler", "schulter1:raketen", "schulter0:moerser", "panzer:2"]]
# Ab dem vierten Gegner: der Reihe nach alles, was das Geld gerade hergibt
const WUNSCH := ["panzer:2", "motor:3", "arm1:kanone", "steuerung:2", "zielhilfe:2", "panzer:3", "motor:4", "arm0:?", "arm1:?", "steuerung:3", "zielhilfe:3", "panzer:4"]
const WAFFE := {"bastion": "faust", "titan": "schwer"}
func _einkaufen(s: Stand, nr: int, kauf: String) -> void:
	for q in EINKAUF[nr] if nr < EINKAUF.size() else WUNSCH:
		var p: String = q.split(":")[0]; var k: String = q.split(":")[1].replace("?", kauf if p == "rahmen" else WAFFE[kauf])
		if s.d.bau[p] != k and not (p in ["motor", "panzer", "steuerung", "zielhilfe"] and int(s.d.bau[p]) >= int(k)): s.einbauen(p, k)
func p_leiter() -> void: _leiter("bastion", 0.4)
func p_leiter2() -> void: _leiter("titan", 0.4)
func p_leiter3() -> void: _leiter("bastion", 0.9)
func p_leiter4() -> void: _leiter("titan", 0.9); _nichtstun()
func _leiter(kauf: String, gut: float) -> void:
	var zeiten := []; var meist := 0; var je := {}
	for lauf in 2:
		var s := Stand.new("user://pruefung_%s%.1f.json" % [kauf, gut]); s.neu(); var nr := 0; var vers := 0; var ges := 0.0
		while nr < Daten.GEGNER.size() and vers < 40:
			_einkaufen(s, nr, kauf)
			seed(200 + lauf * 17 + vers); var k := _kampf(s.d.bau, nr); var bot := Bot.new(k, gut); bot.uhr = lauf * 1.3 + vers; k.eingabe = bot.eingabe; var t := 0.0
			while k.phase != "ende" and t < 400.0: k.takt(1.0 / 60.0); k.eff.l.clear(); t += 1.0 / 60.0
			s.eintragen(k.ergebnis()); ges += k.zeit; je[nr] = je.get(nr, 0) + 1; if k.gegner.tot: nr += 1
			vers += 1; k.free()
		meist = maxi(meist, vers); zeiten.append(roundi(ges)); if nr < Daten.GEGNER.size(): zeiten.append(-1)
	sagt("Leiter mit %s zu schaffen, Koennen %.1f" % [kauf, gut], not zeiten.has(-1), "Sekunden %s, hoechstens %d Kaempfe, Versuche je Gegner %s" % [zeiten, meist, je])
# kandidat <gegner> <kaempfe> <datei>   Bauplaene (JSON-Liste) mit frischem Zufall nachmessen: sehr guter Mensch, Siege und Zeiten (MX-W25)
func kandidat(a: PackedStringArray) -> void:
	for b in JSON.parse_string(FileAccess.get_file_as_string(a[3])):
		var z := []
		for i in int(a[2]): z.append(snappedf(_dauer(b, int(a[1]), MENSCH, 10 + i), 0.1))
		print("KREUZ ", JSON.stringify({nr = int(a[1]), siege = z.filter(func(x): return x < 999.0).size(), zeiten = z, bau = b}))
	get_tree().quit()
# leiterlauf <bastion|titan> <koennen> <erster Zufall> <laeufe>   ganze Leiter vom Start mit selbst verdientem Geld, jeder Fehlversuch zaehlt mit (MX-W25)
func leiterlauf(a: PackedStringArray) -> void:
	for lauf in range(int(a[3]), int(a[3]) + int(a[4])):
		var s := Stand.new("user://leiterlauf_%d.json" % OS.get_process_id()); s.neu(); var nr := 0; var vers := 0; var ges := 0.0; var je := []; je.resize(Daten.GEGNER.size()); je.fill(0)
		while nr < Daten.GEGNER.size() and vers < 60:
			_einkaufen(s, nr, a[1]); seed(5000 + lauf * 101 + vers); var k := _kampf(s.d.bau, nr); var bot := Bot.new(k, float(a[2])); bot.uhr = lauf * 1.3 + vers; k.eingabe = bot.eingabe; var t := 0.0
			while k.phase != "ende" and t < 400.0: k.takt(1.0 / 60.0); k.eff.l.clear(); t += 1.0 / 60.0
			s.eintragen(k.ergebnis()); ges += k.zeit; je[nr] += 1; if k.gegner.tot: nr += 1
			vers += 1; k.free()
		print("LEITER ", JSON.stringify({kauf = a[1], koennen = float(a[2]), lauf = lauf, geschafft = nr, zeit = snappedf(ges, 0.1), kaempfe = vers, je = je}))
	get_tree().quit()
func _nichtstun() -> void:
	var k2 := _kampf(BAUTEN.scout, 0); k2.eingabe = func(_dt): return {lauf = Vector3.ZERO}
	var t2 := 0.0
	while k2.phase != "ende" and t2 < 300.0: k2.takt(1.0 / 60.0); k2.eff.l.clear(); t2 += 1.0 / 60.0
	sagt("  Gegenprobe: wer nichts tut, verliert", k2.spieler.tot, "nach %.0f s" % k2.zeit); k2.free()
# 9  Die Trefferformen passen zum sichtbaren Netz: Strahlen gegen das Netz und gegen die Kapseln
func _deckung(ra: String, form_von: String) -> Array:
	var f := Mech.forme({spiel = true, rahmen = ra, unten = "zweibein", arme = ["", ""], schultern = ["", ""], panzer = 0, module = [""], det = 1}, Kampf.ROT, Kampf.CREME, Kampf.GLUT, 0.5); var o := []; seed(4)
	for teil in ["rumpf", "arm0", "arm1"]:
		var k: int = f.nr[teil]; var tm: TriangleMesh = f.bau.teilnetz([k], Vector3.ZERO).generate_triangle_mesh(); var R: Transform3D = f.ruhe[k]; var e: float = f.masse.r if teil == "rumpf" else f.masse.s
		var L := Trefferform.liste(form_von, "rumpf" if teil == "rumpf" else "arm", -1.0 if teil == "arm0" else 1.0); var bx: AABB = f.bau.teilnetz([k], Vector3.ZERO).get_aabb().grow(0.3); var netz := 0; var beide := 0; var nur := 0
		for i in 3000:
			var p := bx.position + Vector3(randf(), randf(), randf()) * bx.size; var w := randf() * TAU; var h := randf_range(-0.05, 0.45); var d := Vector3(cos(w) * cos(h), -sin(h), sin(w) * cos(h)); var a := p - d * 12.0; var b := p + d * 12.0
			var im := not tm.intersect_segment(a, b).is_empty(); var ik := false
			for c in L:
				var q := Geometry3D.get_closest_points_between_segments(a, b, R * (c[0] * e), R * (c[1] * e))
				if q[0].distance_to(q[1]) < c[2] * e: ik = true; break
			if im: netz += 1; beide += int(ik)
			elif ik: nur += 1
		o.append([teil, float(beide) / netz, float(nur) / netz])
	return o
func p_treffer() -> void:
	for ra in SPIELBAR:
		var schlecht := 1.0; var zuviel := 0.0
		for q in _deckung(ra, ra): schlecht = minf(schlecht, q[1]); zuviel = maxf(zuviel, q[2])
		sagt("Trefferform passt zum Netz: " + ra, schlecht > 0.80 and zuviel < 0.16, "mindestens %.0f %% getroffen, hoechstens %.0f %% daneben" % [schlecht * 100, zuviel * 100])
	var g: Array = _deckung("feile", "amboss")[0]; sagt("  Gegenprobe: Form des Amboss an der Feile faellt auf", g[2] > 0.16, "%.0f %% daneben" % (g[2] * 100))
# 10 Was die Rahmen koennen: jede Besonderheit wirkt, ohne sie nicht
func p_rahmen() -> void:
	for ra in ["feile", "hochofen"]:
		var e := []
		for z in [30.0, -30.0]:      # Gegner schaut nach vorn; Spieler davor oder dahinter
			var k := _kampf(BAUTEN.real2.merged({rahmen = ra}, true), 0); var g := k.gegner; g.rumpf = 0.0; k.phase = "kampf"; k.spieler.global_position = g.global_position + Vector3(0, 0, -z); var r0: float = g.zonen.rumpf[0]
			k._wirkt(g, "rumpf", 20.0, "wucht", g.global_position, Vector3.FORWARD, k.spieler, "kanone", Vector3.ZERO, false); e.append(r0 - g.zonen.rumpf[0]); k.free()
		sagt("Von hinten %s: %s" % ["staerker" if ra == "feile" else "gleich (Gegenprobe)", ra], is_equal_approx(e[1], e[0] * (1.25 if ra == "feile" else 1.0)), "%.1f vorn, %.1f hinten" % e)
	for ra in ["scout", "titan"]:
		var e := []
		for z in [30.0, -30.0]:
			var k := _kampf(BAUTEN[{"scout": "scout", "titan": "titan1"}[ra]], 0); var g := k.gegner; g.rumpf = 0.0; k.phase = "kampf"; k.spieler.global_position = g.global_position + Vector3(0, 0, -z); var r0: float = g.zonen.rumpf[0]
			k._wirkt(g, "rumpf", 20.0, "wucht", g.global_position, Vector3.FORWARD, k.spieler, "kanone", Vector3.ZERO, false); e.append(r0 - g.zonen.rumpf[0]); k.free()
		sagt("Von hinten %s: %s" % ["staerker" if ra == "scout" else "gleich (Gegenprobe)", ra], is_equal_approx(e[1], e[0] * (1.25 if ra == "scout" else 1.0)), "%.1f vorn, %.1f hinten" % e)
	var la := []      # Nachladezeit des leeren Raketenkastens
	for ra in ["bastion", "titan"]:
		var k := _kampf(BAUTEN.bastion.merged({rahmen = ra}, true), 0); var sp := k.spieler; sp.waffe.schulter1.mun = 0; var t := 0.0
		while sp.waffe.schulter1.mun == 0 and t < 30.0: sp.tick(1.0 / 60.0, {ziel = Vector3(0, 3, -20)}); t += 1.0 / 60.0
		la.append(t); k.free()
	sagt("Bastion laedt Raketen in 75 % der Zeit", absf(la[0] / la[1] - 0.75) < 0.01, "%.2f s statt %.2f s" % la)
	for ra in ["ramme", "hochofen"]:
		var k := _kampf(BAUTEN.real2.merged({rahmen = ra}, true), 0); k.phase = "kampf"; k.gegner.global_position = Vector3(0, 0, 0); k.spieler.global_position = Vector3(0, 0, 6.0); k.ki.d = k.ki.d.duplicate(); k.ki.d.feuer = 0.0; k.ki.t = 99.0; var r0: float = k.gegner.zonen.rumpf[0]; var i := 0; k.eingabe = func(_dt): i += 1; return {lauf = Vector3(0, 0, -1), stoss = true}
		for q in 25: k.takt(1.0 / 60.0)
		var ab: float = r0 - k.gegner.zonen.rumpf[0]; k.free(); sagt("Stoss rammt %s: %s" % ["einmal" if ra == "ramme" else "nicht (Gegenprobe)", ra], is_equal_approx(ab, Kampf.RAMMSCHADEN * Daten.GEGEN_PANZER.stahl.wucht if ra == "ramme" else 0.0), "%.1f Schaden" % ab)
	for ra in ["amboss", "hochofen"]:
		var k := _kampf(BAUTEN.real2.merged({rahmen = ra, arm0 = "schild"}, true), 0); var sp := k.spieler; sp.rumpf = 0.0; sp.schild_an = true; var seite := sp.schild_deckt(sp.global_position + Vector3(10, 0, 0)); var vorn := sp.schild_deckt(sp.global_position + Vector3(0, 0, -10)); var hinten := sp.schild_deckt(sp.global_position + Vector3(0, 0, 10)); k.free()
		sagt("Schild deckt %s: %s" % ["auch die Seite" if ra == "amboss" else "nur vorn (Gegenprobe)", ra], vorn and not hinten and seite == (ra == "amboss"))
# 10b Die sieben neuen Arten (MX-6): jede Besonderheit wirkt, am Titan nicht (Gegenprobe)
func p_arten() -> void:
	var basis: Dictionary = BAUTEN.titan1.merged({motor = "3"}, true); var mit := func(ra: String, dazu := {}) -> Dictionary: return Daten.umbau(basis, ra).merged({unten = "zweibein"}, true).merged(dazu, true)
	var e := {}
	for ra in ["viper", "titan"]:      # Schaden auf 30 m gegen 10 m
		var k := _kampf(mit.call(ra), 0); k.phase = "kampf"; var g := k.gegner; g.rumpf = 0.0; var r := []
		for ab in [10.0, 30.0]: var r0: float = g.zonen.rumpf[0]; k._wirkt(g, "rumpf", 20.0, "wucht", g.global_position, Vector3.FORWARD, k.spieler, "kanone", g.global_position + Vector3(0, 0, -ab), false); r.append(r0 - g.zonen.rumpf[0])
		e[ra] = r[1] / r[0]; k.free()
	sagt("Viper trifft auf 30 m 25 % staerker als auf 10 m, Titan nicht", is_equal_approx(e.viper, 1.25) and is_equal_approx(e.titan, 1.0), str(e)); e = {}
	for ra in ["specter", "titan"]:      # Sekunden von EMP zu EMP
		var k := _kampf(mit.call(ra, {arm0 = "emp", arm1 = ""}), 0); var sp := k.spieler; var t := 0.0; var g0 := sp.gefeuert
		while sp.gefeuert == g0 and t < 9.0: sp.tick(1.0 / 60.0, {ziel = Vector3(0, 4, 0), feuer = true}); t += 1.0 / 60.0
		t = 0.0
		while sp.gefeuert == g0 + 1 and t < 9.0: sp.tick(1.0 / 60.0, {ziel = Vector3(0, 4, 0), feuer = true}); sp.hitze = 0.0; t += 1.0 / 60.0
		e[ra] = t; k.free()
	sagt("Specter laedt das EMP in 60 % der Zeit", absf(e.specter / e.titan - 0.6) < 0.01, str(e)); e = {}
	for ra in ["atlas", "titan"]:
		var k := _kampf(mit.call(ra), 0); var sp := k.spieler; sp.zonen.rumpf[0] = 50.0
		for i in 600: sp.tick(1.0 / 60.0, {ziel = Vector3(0, 4, 0)})
		e[ra] = sp.zonen.rumpf[0] - 50.0; k.free()
	sagt("Atlas flickt in 10 s %d Panzerung, Titan nichts" % roundi(Mech.FLICKT * 10.0), absf(e.atlas - Mech.FLICKT * 10.0) < 0.1 and e.titan == 0.0, str(e)); e = {}
	for ra in ["spider", "titan"]:      # groesste Abweichung des Artillerie-Einschlags im Stand und im Laufen
		var k := _kampf(mit.call(ra, {schulter0 = "artillerie"}), 0); var sp := k.spieler; seed(9); var q := Daten.teil("schulter0", "artillerie"); var r := []
		for v in [0.0, 6.0]:
			var weit := 0.0; sp.v = Vector3(v, 0, 0)
			for i in 40: k.geschosse.clear(); k.schuss(sp, "schulter0", "artillerie", q, sp.muendung("schulter0"), Vector3(0, 0, -10)); weit = maxf(weit, (k.geschosse[-1].z as Vector3).distance_to(Vector3(0, 0, -10)))
			r.append(snappedf(weit, 0.01))
		e[ra] = r; k.free()
	sagt("Spider trifft im Stand genau, im Laufen nicht; Titan streut immer", e.spider[0] < 0.01 and e.spider[1] > 0.5 and e.titan[0] > 0.5, str(e)); e = {}
	for ra in ["crusher", "titan"]:      # Weg des Gegners nach einem Faustschlag
		var k := _kampf(mit.call(ra, {arm0 = "faust", arm1 = ""}), 0); k.phase = "kampf"; var g := k.gegner; g.global_position = Vector3.ZERO; k.spieler.global_position = Vector3(0, 0, 6.0); k.spieler.rumpf = 0.0; k.hieb(k.spieler, "arm0", Daten.teil("arm0", "faust"), Vector3(0, 4, 0))
		for i in 90: g.tick(1.0 / 60.0, {ziel = Vector3(0, 4, 20)})
		e[ra] = snappedf(-g.global_position.z, 0.01); k.free()
	sagt("Crusher wirft doppelt so weit wie der Titan", e.titan > 0.5 and absf(e.crusher / e.titan - 2.0) < 0.15, str(e)); e = {}
	for ra in ["phantom", "titan"]:      # Satz aus 20 m
		var k := _kampf(mit.call(ra, {arm0 = "klinge", arm1 = ""}), 0); k.phase = "kampf"; var sp := k.spieler; k.gegner.global_position = Vector3.ZERO; sp.global_position = Vector3(0, 0, 20.0); sp.rumpf = 0.0; k.schuss(sp, "arm0", "klinge", Daten.teil("arm0", "klinge"), sp.muendung("arm0"), Vector3(0, 4, 0)); e[ra] = snappedf(sp.v.length(), 0.1); k.free()
	sagt("Phantom springt aus 20 m, Titan nicht", e.phantom > 20.0 and e.titan < 0.1, str(e)); e = {}
	for ra in ["aegis", "titan"]: var k := _kampf(mit.call(ra, {modul = "huelle", motor = "4"}), 0); e[ra] = k.spieler.huelle_voll; k.free()
	sagt("Huellschild der Aegis haelt 60 % mehr", is_equal_approx(e.aegis / e.titan, 1.6), str(e))
# 10c Die neuen Waffen (MX-6) wirken, wie sie beschrieben sind
func p_waffen() -> void:
	var bau := func(dazu: Dictionary) -> Dictionary: return BAUTEN.titan1.merged({motor = "4", arm1 = ""}, true).merged(dazu, true)
	var zeiten := func(dazu: Dictionary, wie_lange: float) -> Array:      # Zeitpunkte aller Schuesse bei gehaltenem Knopf
		var k := _kampf(bau.call(dazu), 0); var sp := k.spieler; var o := []; var n := sp.gefeuert; var t := 0.0
		while t < 1.0: sp.tick(1.0 / 60.0, {ziel = Vector3(0, 4, 0)}); t += 1.0 / 60.0
		t = 0.0
		while t < wie_lange:
			sp.tick(1.0 / 60.0, {ziel = Vector3(0, 4, 0), feuer = true, feuer2 = true}); sp.hitze = 0.0; t += 1.0 / 60.0
			if sp.gefeuert > n: n = sp.gefeuert; o.append(t)
		k.free(); return o
	var g: Array = zeiten.call({arm0 = "gatling"}, 3.0); var r: Array = zeiten.call({arm0 = "rotation"}, 3.0); var s: Array = zeiten.call({arm0 = "sturm"}, 3.0)
	sagt("Rotationskanone laeuft laenger an als die Gatling, Sturmgewehr schiesst sofort", r[0] > g[0] + 0.4 and s[0] < 0.1, "%.2f s, %.2f s, %.2f s" % [r[0], g[0], s[0]])
	var stoesse := [1]
	for i in range(1, s.size()):
		if s[i] - s[i - 1] > 0.2: stoesse.append(1)
		else: stoesse[-1] += 1
	sagt("Sturmgewehr: Feuerstoesse zu drei", stoesse.slice(0, -1).all(func(x): return x == 3) and stoesse.size() > 3, str(stoesse)); sagt("  Gegenprobe: die Gatling feuert durch", range(1, g.size()).all(func(i): return g[i] - g[i - 1] < 0.2), "%d Schuesse" % g.size())
	var d: Array = zeiten.call({schulter0 = "doppel"}, 4.0); var d2: Array = zeiten.call({schulter0 = "doppel", schulter1 = "doppel"}, 4.0)
	sagt("Doppelkanone: zwei Schuesse kurz nacheinander, zwei Kanonen feuern abwechselnd", d[1] - d[0] < 0.2 and d[2] - d[1] > 1.0 and d2.size() > d.size() * 1.5, "%d gegen %d Schuesse in 4 s" % [d.size(), d2.size()])
	for w in ["klaue", "klinge"]:
		var k := _kampf(bau.call({arm0 = w}), 0); k.phase = "kampf"; var f := k.gegner; f.global_position = Vector3.ZERO; k.spieler.global_position = Vector3(0, 0, 6.0); k.spieler.rumpf = 0.0; k.hieb(k.spieler, "arm0", Daten.teil("arm0", w), Vector3(0, 4, 0)); var weg := []
		for q in 3:
			var p := f.global_position; for i in [66, 60, 0][q]: f.tick(1.0 / 60.0, {ziel = Vector3(0, 4, 20), lauf = Vector3(1, 0, 0), stoss = true})
			weg.append(snappedf(f.global_position.distance_to(p), 0.01))
		sagt("Bergeklaue haelt 1,2 s fest, danach laeuft er weiter und ist geschuetzt" if w == "klaue" else "  Gegenprobe: das Schwert haelt niemanden fest", (weg[0] < 0.01 and weg[1] > 1.0 and not f.packen(1.2)) if w == "klaue" else weg[0] > 1.0, str(weg)); k.free()
	var sch := {}
	for w in ["waben", "schild"]:
		var k := _kampf(bau.call({arm0 = w}), 0); var sp := k.spieler; sp.schild = 10.0
		for i in 30: sp.tick(1.0 / 60.0, {ziel = Vector3(0, 4, 0)})
		sch[w] = [sp.w.schild_voll, snappedf(sp.schild - 10.0, 0.1), sp.hat_schild()]; k.free()
	sagt("Wabenschild haelt weniger, laedt schneller", sch.waben[0] < sch.schild[0] and sch.waben[1] > sch.schild[1] * 1.5 and sch.waben[2] == 0, str(sch))
	for w in ["praezision", "schiene"]:      # Durchschlag: wie viele Teile trifft ein Schuss quer durch beide Arme
		var k := _kampf(bau.call({arm0 = w}), 0); k.phase = "kampf"; var f := k.gegner; f.global_position = Vector3.ZERO; f.rumpf = PI * 0.5; f.kurs = PI * 0.5; f.bewegen(0.1, Vector3(-20, 4, 0)); var vor := {}; for z in f.zonen: vor[z] = f.zonen[z][0]
		var z0 := k._zonenmitte(f, "arm0"); var z1 := k._zonenmitte(f, "arm1"); var ri := (z1 - z0).normalized(); k.schuss(k.spieler, "arm0", w, Daten.teil("arm0", w), z0 - ri * 12.0, z1); var n := 0; for z in f.zonen: if f.zonen[z][0] < vor[z]: n += 1
		sagt("Praezisionsgewehr bleibt im ersten Teil stecken" if w == "praezision" else "  Gegenprobe: die Schienenkanone geht durch", n == 1 if w == "praezision" else n > 1, "%d Teile" % n); k.free()
# 11 EMP: 2 s weder laufen noch schiessen, danach 8 s Schutz, der Schild haelt es ab
func p_emp() -> void:
	var trifft := func(k: Kampf, wand := false) -> void: k._wirkt(k.gegner, "rumpf", 5.0, "energie", k.gegner.global_position + Vector3(0, 4, 0), Vector3.FORWARD, k.spieler, "emp", Vector3.ZERO, wand)
	for emp in [true, false]:
		var k := _kampf(BAUTEN.scout3, 0); k.phase = "kampf"; var g := k.gegner; k.spieler.global_position = Vector3(18, 0, 18); k.eingabe = func(_dt): return {lauf = Vector3.ZERO}
		for i in 240: k.takt(1.0 / 60.0); k.spieler.zonen.rumpf[0] = 9999.0
		k.bahn(g.global_position, Vector3.FORWARD, 4.0, 1.0, 10.0, g, "arm1"); if emp: trifft.call(k)
		var bahnen_weg: bool = k.bahnen.filter(func(b): return is_same(b.von, g) and b.nach <= 0.0).is_empty(); var p0 := g.global_position; var s0 := g.gefeuert; var weg := 0.0; var dauer := 0.0; var neue := 0
		for i in 108: k.takt(1.0 / 60.0); weg = maxf(weg, g.global_position.distance_to(p0)); neue = maxi(neue, k.bahnen.size())
		var still: bool = weg < 0.05 and g.gefeuert == s0 and neue == 0; dauer = 1.8
		while g.gelaehmt > 0.0 and dauer < 9.0: k.takt(1.0 / 60.0); dauer += 1.0 / 60.0
		if emp:
			sagt("EMP laehmt: kein Schritt, kein Schuss, Angriffe fallen aus", still and bahnen_weg, "%.2f m, %d Schuesse" % [weg, g.gefeuert - s0]); sagt("EMP dauert 2 s", absf(dauer - 2.0) < 0.04, "%.2f s" % dauer)
			var frueh := 0.0
			for i in 900:
				trifft.call(k); if g.gelaehmt > 0.0: break
				g.zonen.rumpf[0] = 9999.0; k.takt(1.0 / 60.0); frueh += 1.0 / 60.0
			sagt("Danach 8 s Schutz", absf(frueh - 8.0) < 0.05, "%.2f s" % frueh); p0 = g.global_position; g.gelaehmt = 0.0; g.emp_schutz = 0.0; weg = 0.0
			for i in 200: k.takt(1.0 / 60.0); weg = maxf(weg, g.global_position.distance_to(p0))
			sagt("Danach laeuft er wieder", weg > 1.0, "%.1f m" % weg)
		else: sagt("  Gegenprobe: ohne EMP bewegt er sich oder schiesst", not still, "%.2f m, %d Schuesse" % [weg, g.gefeuert - s0])
		k.free()
	var k := _kampf(BAUTEN.scout3, 1); trifft.call(k); var h := k.gegner.gelaehmt; k.gegner.huelle = 0.0; trifft.call(k); sagt("Huellschild haelt EMP ab, ohne ihn wirkt es", h == 0.0 and k.gegner.gelaehmt > 0.0); k.free()
	k = _kampf(BAUTEN.scout3, 2); trifft.call(k, true); sagt("Frontschild haelt EMP ab", k.gegner.gelaehmt == 0.0); k.free()
# 12 Das Laserschwert trifft nur in Reichweite
func p_schwert() -> void:
	for ab in [6.0, 24.0]:
		var k := _kampf(BAUTEN.scout2, 0); k.phase = "kampf"; k.gegner.global_position = Vector3.ZERO; k.spieler.global_position = Vector3(0, 0, ab); k.spieler.rumpf = 0.0; k.spieler.kurs = 0.0; var r0: float = k.gegner.zonen.values().reduce(func(a, z): return a + z[0], 0.0); var sp := k.spieler; sp.waffe.erase("arm1")
		for i in 50: sp.tick(1.0 / 60.0, {ziel = Vector3(0, 4, 0), feuer = true}); sp.global_position = Vector3(0, 0, ab)
		var r1: float = k.gegner.zonen.values().reduce(func(a, z): return a + z[0], 0.0); sagt("Schwert auf %d m: %s" % [ab, "Treffer" if ab < 10.0 else "nichts (Gegenprobe)"], (r1 < r0) == (ab < 10.0), "%.0f Schaden, %d Hiebe" % [r0 - r1, sp.gefeuert]); k.free()
# 13 Jede Handwaffe sitzt im Griff: Mitte und Richtung des Griffstuecks gegen die geschlossene Faust, in jedem Bild von Gehen, Schiessen, Schlagen
func _griffe(versatz: Vector3) -> Array:
	var weit := 0.0; var schief := 0.0; var bilder := 0; var haende := 0; var wo := ""; var durch := 0; var starr := true; var wo_durch := ""; Mech.vorrat.clear(); Entwurf.griff_versatz = versatz
	for ra in Entwurf.ARTEN:
		for w in ["schwer", "emp", "klinge", "sturm", "praezision"]:
			if not Daten.erlaubt("arm0", w, ra) and not OS.has_environment("GESPERRT"): continue      # gesperrte Paare gibt es im Spiel nicht (MX-W17); GESPERRT nur zum Messen
			var h := Mech.new(); add_child(h); h.aufbauen(_koerper_bau(ra, w), Kampf.ROT, Kampf.CREME, Kampf.GLUT, m.mat, 1.0, 0.3)
			var F: Array = h.masse.get("faeuste", []); haende += F.size()
			var du := _durch(h.form); durch += du[0]; if not du[1]: starr = false
			if du[0] > 0 and wo_durch == "": wo_durch = ra + " " + w
			if F.is_empty() and ra not in ["scout", "spider"]: weit = 99.0; wo = ra + " ohne Faust"
			for n in 150:
				var u := n / 25.0; h.tick(1.0 / 60.0, {lauf = Vector3(sin(u), 0, -1), ziel = h.global_position + Vector3(sin(u * 2.0) * 14.0, 4.0 + 3.0 * cos(u), -14), feuer = true, stoss = n == 90}); h.hitze = 0.0; bilder += 1
				for i in F.size():
					var f: Dictionary = F[i]; var g: Dictionary = h.masse.griffe.filter(func(q): return q.wo == w)[i]; var A: Transform3D = h.L[f.kn] * h.umk[f.kn]; var B: Transform3D = h.L[g.kn] * h.umk[g.kn]
					var d: float = (A * (f.p as Vector3)).distance_to(B * (g.p as Vector3)); var q := rad_to_deg((A.basis * (f.a as Vector3)).angle_to(B.basis * (g.a as Vector3)))
					if d > weit: weit = d; wo = ra + " " + w
					schief = maxf(schief, q)
			h.free()
	for ra in ["titan", "phantom", "specter"]:      # Bildhaltung der Vorbilder
		var f := Mech.forme({rahmen = ra, unten = "raeder" if ra == "specter" else "zweibein", arme = ["", ""], schultern = ["", ""], panzer = 0, module = [""], det = 0}, Kampf.ROT, Kampf.CREME, Kampf.GLUT, 0.3)
		var du := _durch(f); durch += du[0]; if not du[1]: starr = false
		if du[0] > 0 and wo_durch == "": wo_durch = ra + " Bildhaltung"
		for e in f.masse.faeuste:
			var best := 99.0; var sch := 0.0; haende += 1
			for g in f.masse.griffe: if (g.p as Vector3).distance_to(e.p) < best: best = g.p.distance_to(e.p); sch = rad_to_deg((g.a as Vector3).angle_to(e.a))
			if best > weit: weit = best; wo = ra + " Bildhaltung"
			schief = maxf(schief, sch)
	Entwurf.griff_versatz = Vector3.ZERO; Mech.vorrat.clear(); return [weit, schief, haende, bilder, wo, durch, starr, wo_durch]
# Unterarm gegen Waffe: jede Kante des einen Netzes gegen jedes Dreieck des anderen (beide Richtungen). Unterarm und Waffe haengen am selben Knochen, die Lage ist in jedem Bild gleich
func _durch(f: Dictionary) -> Array:
	var b: Bau = f.bau; var n := 0; var starr := true
	for u in f.masse.get("unterarme", []):
		var A := []; var W := []; var ba := AABB(); var bw := AABB(); var erst := [true, true]
		for i in range(u.von, u.bis, 3):
			if b.bo[i * 4] != u.kn or b.gw[i * 4] < 0.999 or b.bo[i * 4 + 4] != u.kn or b.bo[i * 4 + 8] != u.kn: continue
			A.append([b.v[i], b.v[i + 1], b.v[i + 2]])
		for i in range(u.wv, u.wb, 3):
			if b.bo[i * 4] != u.kn: starr = false
			W.append([b.v[i], b.v[i + 1], b.v[i + 2]])
		for t in A: for p in t: ba = AABB(p, Vector3.ZERO) if erst[0] else ba.expand(p); erst[0] = false
		for t in W: for p in t: bw = AABB(p, Vector3.ZERO) if erst[1] else bw.expand(p); erst[1] = false
		var Ak := A.filter(func(t): return _box(t).intersects(bw)); var Wk := W.filter(func(t): return _box(t).intersects(ba))
		for X in [[Ak, Wk], [Wk, Ak]]:
			for t in X[0]:
				for k in 3:
					var p: Vector3 = t[k]; var q: Vector3 = t[(k + 1) % 3]; var bq := AABB(p, Vector3.ZERO).expand(q)
					for r in X[1]:
						if not _box(r).intersects(bq): continue
						if Geometry3D.segment_intersects_triangle(p, q, r[0], r[1], r[2]) != null: n += 1
	return [n, starr]
static func _box(t: Array) -> AABB: return AABB(t[0], Vector3.ZERO).expand(t[1]).expand(t[2]).grow(0.001)
func p_griff() -> void:
	_halt_env()
	var g := _griffe(Vector3.ZERO); sagt("Jede Handwaffe sitzt fest im Griff", g[0] < 0.02 and g[1] < 1.0, "%d Haende, %d Bilder, groesster Abstand %.3f m, %.1f Grad, %s" % [g[2], g[3], g[0], g[1], g[4]])
	sagt("Kein Unterarm steckt in seiner Waffe", g[5] == 0 and g[6], "%d Schnitte Unterarm/Waffe, %s, %s" % [g[5], "starr am Unterarm" if g[6] else "NICHT starr", g[7] if g[7] != "" else "nirgends"])
	Entwurf.haltung_alt = "tp1a"; Entwurf.gewehr_tp1a = true; var t := _griffe(Vector3.ZERO); Entwurf.haltung_alt = ""; Entwurf.gewehr_tp1a = false
	sagt("  Gegenprobe: Haltung und Schaft aus Testprogramm 1a fallen auf", t[5] > 0, "%d Schnitte, zuerst %s" % [t[5], t[7]])
	var s := _griffe(Vector3(0, 0.05, 0)); sagt("  Gegenprobe: 5 cm neben der Hand faellt auf", s[0] >= 0.02, "%.3f m" % s[0])
	s = _griffe(Vector3(-0.04, 0.44, -0.10)); sagt("  Gegenprobe: alte Lage des Titan-Gewehrs faellt auf", s[0] >= 0.02, "%.2f m" % s[0])
# 13b Jede Handwaffe gegen ALLE Teile des eigenen Mechs (Schulter, Rumpf, Kopf, Oberarm, Ruecken, andere Waffe), in jedem Bild von Gehen, Schiessen, Schlagen und bei Zielen nach oben, unten und zur Seite (MX-W15).
# Gerechnet im Raum der Waffe: jedes andere Teil wird mit seinem Knochen dorthin gebracht, dann jede Kante gegen jedes Dreieck in beide Richtungen. Ausgenommen sind nur die Waffe selbst und die eigene Faust, die den Griff umschliesst.
func _koerper_vorbereiten(h: Mech) -> Array:
	var b: Bau = h.form.bau; var A := []
	for u in h.masse.get("unterarme", []):
		var W := []; var bw := AABB(); var erst := true; var G := {}; var weich := []
		for i in range(u.wv, u.wb, 3):
			W.append([b.v[i], b.v[i + 1], b.v[i + 2]])
			for q in 3: bw = AABB(b.v[i + q], Vector3.ZERO) if erst else bw.expand(b.v[i + q]); erst = false
		for i in range(0, b.v.size(), 3):
			if (i >= u.bis and i < u.wb): continue      # Faust, Handgelenk und die Waffe selbst
			var k: int = b.bo[i * 4]; var starr := true
			for q in 3: if b.bo[(i + q) * 4] != k or b.gw[(i + q) * 4] < 0.999: starr = false
			if starr:
				if not G.has(k) or G[k].back().t.size() >= 48: G.get_or_add(k, []).append({t = [], box = AABB(b.v[i], Vector3.ZERO)})      # Stuecke zu 48 Dreiecken mit eigener Kiste
				var g: Dictionary = G[k].back(); g.t.append([b.v[i], b.v[i + 1], b.v[i + 2]]); for q in 3: g.box = (g.box as AABB).expand(b.v[i + q])
			else: weich.append(i)
		for k in G:
			var bx: AABB = G[k][0].box; for g in G[k]: bx = bx.merge(g.box)
			G[k] = {box = bx, teile = G[k]}
		A.append({u = u, W = W, Wb = W.map(func(t): return _box(t)), bw = bw.grow(0.01), G = G, weich = weich})
	return A
func _koerper_bild(h: Mech, A: Array) -> Array:      # [Schnitte, wo]
	var b: Bau = h.form.bau; var n := 0; var wo := ""
	for e in A:
		var Ti: Transform3D = (h.L[e.u.kn] * h.umk[e.u.kn]).affine_inverse(); var K := []; var TT := {}
		for k in e.G:
			var R: Transform3D = Ti * (h.L[k] * h.umk[k])
			if not (R * (e.G[k].box as AABB)).intersects(e.bw): continue
			for g in e.G[k].teile:
				if not (R * (g.box as AABB)).intersects(e.bw): continue
				for t in g.t:
					var q := [R * (t[0] as Vector3), R * (t[1] as Vector3), R * (t[2] as Vector3)]; if _box(q).intersects(e.bw): K.append([q, h.nr.find_key(k)])
		for i in e.weich:      # Kolben und Kabel: zwei Knochen, Ecken nach Gewicht gemischt
			var q := []
			for j in 3:
				var o: int = (i + j) * 4; var p: Vector3 = b.v[i + j]; var w: float = b.gw[o]
				for k in [b.bo[o], b.bo[o + 1]]: if not TT.has(k): TT[k] = Ti * (h.L[k] * h.umk[k])
				q.append((TT[b.bo[o]] as Transform3D) * p * w + (TT[b.bo[o + 1]] as Transform3D) * p * (1.0 - w))
			if _box(q).intersects(e.bw): K.append([q, "Kolben/Kabel"])
		if K.is_empty(): continue
		var kb := _box(K[0][0]); for c in K: kb = kb.merge(_box(c[0]))
		for c in K: c.append(_box(c[0]))
		for wi in e.W.size():
			var bt: AABB = e.Wb[wi]; if not bt.intersects(kb): continue
			var t: Array = e.W[wi]
			for c in K:
				var r: Array = c[0]; if not (c[2] as AABB).intersects(bt): continue
				for k in 3:
					if Geometry3D.segment_intersects_triangle(t[k], t[(k + 1) % 3], r[0], r[1], r[2]) != null or Geometry3D.segment_intersects_triangle(r[k], r[(k + 1) % 3], t[0], t[1], t[2]) != null:
						if OS.has_environment("ORT"): print("ORT waffe ", (t[0] + t[1] + t[2]) / 3.0, " mech ", (h.L[e.u.kn] * h.umk[e.u.kn]) * ((r[0] + r[1] + r[2]) / 3.0))
						return [1, "%s (%s) an %s" % [e.u.art, h.nr.find_key(e.u.kn), c[1]]]      # ein Schnitt reicht: dieses Bild ist rot
	return [0, wo]
func _koerper_bau(ra: String, w: String) -> Dictionary:      # Hauptwaffen der Art wie im Spiel, freie Schultern mit Raketenwerfer (groesster Kasten; SCHULTER nur zum Messen)
	var b := Daten.umbau(BAUTEN.titan1, ra).merged({arm0 = w, arm1 = w}, true)
	for p in ["schulter0", "schulter1"]: if b[p] == "": b[p] = OS.get_environment("SCHULTER") if OS.has_environment("SCHULTER") else "raketen"
	return b
func _koerper(alt: bool) -> Array:
	var n := 0; var bilder := 0; var wo := ""; var proben := 0; var je := {}; Mech.vorrat.clear()
	if alt: Entwurf.haltung_alt = "tp1b"
	elif OS.has_environment("HALTALT"): Entwurf.haltung_alt = OS.get_environment("HALTALT")
	for ra in Entwurf.ARTEN:
		for w in ["schwer", "emp", "klinge", "sturm", "praezision"]:
			if not Daten.erlaubt("arm0", w, ra) and not OS.has_environment("GESPERRT"): continue      # gesperrte Paare gibt es im Spiel nicht (MX-W17); GESPERRT nur zum Messen
			var h := Mech.new(); add_child(h); h.aufbauen(_koerper_bau(ra, w), Kampf.ROT, Kampf.CREME, Kampf.GLUT, m.mat, 1.0, 0.3)
			if OS.has_environment("NUR") and OS.get_environment("NUR") != ra + ":" + w: h.free(); continue
			if OS.has_environment("WAFFE") and not w in OS.get_environment("WAFFE").split(","): h.free(); continue
			var t0 := Time.get_ticks_msec(); var A := _koerper_vorbereiten(h); if A.is_empty(): h.free(); continue
			if OS.has_environment("NUR"): print("vorb ", Time.get_ticks_msec() - t0, " G ", A[0].G.size(), " weich ", A[0].weich.size(), " W ", A[0].W.size())
			proben += 1; var n0 := n; var wo_m := ""
			for i in 150:      # Gehen, Schiessen, ein Hieb (wie die Griffpruefung)
				var u := i / 25.0; h.tick(1.0 / 60.0, {lauf = Vector3(sin(u), 0, -1), ziel = h.global_position + Vector3(sin(u * 2.0) * 14.0, 4.0 + 3.0 * cos(u), -14), feuer = true, stoss = i == 90}); h.hitze = 0.0; bilder += 1
				var r := _koerper_bild(h, A); n += r[0]; if r[0] > 0 and wo == "": wo = "%s %s, Bild %d: %s" % [ra, w, i, r[1]]
				if r[0] > 0 and (wo_m == "" or OS.has_environment("ALLE")): wo_m += " Bild %d %s" % [i, r[1]]
			for gier in [-70.0, -35.0, 0.0, 35.0, 70.0]:      # Zielen: weit zur Seite, steil nach oben und unten
				for nick in [-40.0, -20.0, 0.0, 25.0, 50.0]:
					var d := Vector3(sin(deg_to_rad(gier)) * cos(deg_to_rad(nick)), sin(deg_to_rad(nick)), -cos(deg_to_rad(gier)) * cos(deg_to_rad(nick)))
					for j in 30: h.tick(1.0 / 60.0, {lauf = Vector3.ZERO, ziel = h.global_position + Vector3(0, h.rumpfhoehe(), 0) + d * 20.0}); h.hitze = 0.0
					bilder += 1; var r := _koerper_bild(h, A); n += r[0]; if r[0] > 0 and wo == "": wo = "%s %s, Ziel %d/%d Grad: %s" % [ra, w, gier, nick, r[1]]
					if r[0] > 0 and (wo_m == "" or OS.has_environment("ALLE")): wo_m += " Ziel %d/%d %s" % [gier, nick, r[1]]
			if OS.has_environment("NUR"): print("gesamt ", Time.get_ticks_msec() - t0, " ms")
			if OS.has_environment("ZEIGEN"): print("KOERPER ", ra, " ", w, " ", n - n0, " ", wo_m)
			if n > n0: je[ra + " " + w] = n - n0
			h.free()
	Entwurf.haltung_alt = ""; Mech.vorrat.clear(); return [n, bilder, proben, wo, je]
func _halt_env() -> void:      # nur Messhilfe beim Einstellen (MX-W15)
	if OS.has_environment("KAM"):
		for q in OS.get_environment("KAM").split(","): Kampf.kam[q.split("=")[0]] = float(q.split("=")[1])
	if OS.has_environment("HALTALT"): Entwurf.haltung_alt = OS.get_environment("HALTALT")
	if OS.has_environment("NICK"): var f := OS.get_environment("NICK").split_floats(","); Mech.ARM_NICK = Vector2(f[0], f[1])
	if OS.has_environment("HIEB"): var f := OS.get_environment("HIEB").split_floats(","); Mech.HIEB_DURCH = Vector2(f[0], f[1]); Mech.HIEB_AUS = Vector2(f[2], f[3])
	if OS.has_environment("NICKART"):
		for q in OS.get_environment("NICKART").split(";"): var w := q.split(":"); var f := w[1].split_floats(","); Mech.ARM_NICK_ART[w[0]] = Vector2(f[0], f[1])
	if OS.has_environment("GIER"): var f := OS.get_environment("GIER").split_floats(","); Mech.ARM_GIER = Vector2(f[0], f[1])
	if OS.has_environment("HALT"):
		for q in OS.get_environment("HALT").split(";"): var w := q.split(":"); var f := w[1].split_floats(","); Entwurf.HALTUNG[w[0]] = [Vector3(f[0], f[1], f[2]), f[3]]
func p_koerper() -> void:
	_halt_env()
	var g := _koerper(false); sagt("Keine Handwaffe schneidet den eigenen Mech", g[0] == 0, "%d Bilder mit Schnitt, %d Mechs, %d Bilder, %s" % [g[0], g[2], g[1], g[3] if g[3] != "" else "nirgends"])
	for ra in g[4]: print("         %s: %d Bilder mit Schnitt" % [ra, g[4][ra]])
	var s := _koerper(true); sagt("  Gegenprobe: Haltung aus Testprogramm 1b faellt auf", s[0] > 0, "%d Bilder mit Schnitt, zuerst %s" % [s[0], s[3]])
# 13c Kein Teil schwebt frei (Fund N3: Kappe des leeren Waffenplatzes am Scout neben dem Arm). Das Netz wird in zusammenhaengende Koerper zerlegt;
# jeder muss den Mech beruehren, direkt oder ueber andere Koerper (hoechstens SPALT Abstand). Geprueft in Ruhe und mit gehobenen, gesenkten und seitlich zielenden Armen.
const SPALT := 0.03
func _koerperteile(h: Mech) -> Array:      # je Koerper [Kiste, Dreiecke] in der jetzigen Haltung
	var b: Bau = h.form.bau; var P := PackedVector3Array(); P.resize(b.v.size()); var T_ := []
	for i in h.umk.size(): T_.append(h.L[i] * h.umk[i])
	for i in P.size():
		var g: float = b.gw[i * 4]; P[i] = (T_[b.bo[i * 4]] as Transform3D) * b.v[i]
		if g < 0.999: P[i] = P[i] * g + ((T_[b.bo[i * 4 + 1]] as Transform3D) * b.v[i]) * (1.0 - g)
	if _inselform != h.form.bau: _inselform = b; _insel = _inseln(b.v)
	var K := []
	for q in _insel:
		var D := []; var bx := AABB(P[q[0]], Vector3.ZERO)
		for i in q: D.append([P[i], P[i + 1], P[i + 2]]); bx = bx.expand(P[i]).expand(P[i + 1]).expand(P[i + 2])
		K.append([bx, D, q[0]])
	return K
var _insel := []; var _inselform: Bau
func _inseln(v: PackedVector3Array) -> Array:      # Dreiecke mit gemeinsamen Ecken gehoeren zu einem Koerper
	var wer := {}; var chef := range(v.size() / 3); var G := {}
	var kopf := func(i: int) -> int:
		while chef[i] != i: chef[i] = chef[chef[i]]; i = chef[i]
		return i
	for i in v.size():
		var s := Vector3i((v[i] * 2000.0).round()); var d := i / 3
		if wer.has(s): chef[kopf.call(d)] = kopf.call(wer[s])
		else: wer[s] = d
	for d in chef.size(): G.get_or_add(kopf.call(d), []).append(d * 3)
	return G.values()
static func _beruehrt(a: Array, b: Array) -> bool:
	var A: Array = a[1].filter(func(t): return _box(t).grow(SPALT).intersects(b[0])); var B: Array = b[1].filter(func(t): return _box(t).grow(SPALT).intersects(a[0]))
	for t in A:
		var bt := _box(t).grow(SPALT); var nt: Vector3 = (t[1] - t[0]).cross(t[2] - t[0]).normalized() * SPALT
		for r in B:
			if not bt.intersects(_box(r)): continue
			var nr_: Vector3 = (r[1] - r[0]).cross(r[2] - r[0]).normalized() * SPALT
			for k in 3:
				if Geometry3D.segment_intersects_triangle(t[k], t[(k + 1) % 3], r[0], r[1], r[2]) != null or Geometry3D.segment_intersects_triangle(r[k], r[(k + 1) % 3], t[0], t[1], t[2]) != null: return true
				if Geometry3D.segment_intersects_triangle(t[k] - nr_, t[k] + nr_, r[0], r[1], r[2]) != null or Geometry3D.segment_intersects_triangle(r[k] - nt, r[k] + nt, t[0], t[1], t[2]) != null: return true
				for q in 3: if (t[k] as Vector3).distance_to(r[q]) < SPALT: return true
	return false
static func _drin(a: Array, b: Array) -> bool:      # a liegt ganz im Inneren von b, also unsichtbar
	if not (b[0] as AABB).encloses(a[0]): return false
	var p: Vector3 = (a[0] as AABB).get_center(); var n := 0; var ri := Vector3(0.3713, 0.8391, 0.3977) * 40.0
	for r in b[1]: if Geometry3D.segment_intersects_triangle(p, p + ri, r[0], r[1], r[2]) != null: n += 1
	return n % 2 == 1
func _schwebende(h: Mech) -> Array:      # [Zahl, Abstandstext]
	var K := _koerperteile(h); K.sort_custom(func(x, y): return (x[0] as AABB).get_volume() > (y[0] as AABB).get_volume())
	var fest := [K[0]]; var los := K.slice(1); var i := 0
	while i < fest.size() and not los.is_empty():
		var f: Array = fest[i]; var fb := (f[0] as AABB).grow(SPALT); var rest := []; i += 1
		for q in los:
			if fb.intersects(q[0]) and (_beruehrt(f, q) or _drin(q, f)): fest.append(q)
			else: rest.append(q)
		los = rest
	# was uebrig ist, zu Gruppen verbinden und den Abstand jeder Gruppe zum Mech messen
	var wo := []; var gruppen := 0
	while not los.is_empty():
		var g := [los.pop_back()]; var j := 0
		while j < g.size():
			var rest := []
			for q in los:
				if (g[j][0] as AABB).grow(SPALT).intersects(q[0]) and _beruehrt(g[j], q): g.append(q)
				else: rest.append(q)
			los = rest; j += 1
		var weg := _abstand(g, fest)
		if weg <= SPALT: fest.append_array(g); continue      # Kante knapp an Kante: beruehrt auch
		gruppen += 1; var bx: AABB = g[0][0]; for q in g: bx = bx.merge(q[0])
		wo.append([weg, "%s bei %s, Groesse %s" % [h.nr.find_key(h.form.bau.bo[g[0][2] * 4]), bx.get_center().snappedf(0.01), bx.size.snappedf(0.01)]])
	wo.sort_custom(func(x, y): return x[0] > y[0]); return [gruppen, wo]
static func _abstand(g: Array, fest: Array) -> float:      # kleinster Abstand Ecke gegen Dreieck, beide Richtungen
	var best := 9.0
	for q in g:
		for f in fest:
			if not (q[0] as AABB).grow(best).intersects(f[0]): continue
			for X in [[q, f], [f, q]]:
				for r in X[1][1]:
					if not _box(r).grow(best).intersects(X[0][0]): continue
					for t in X[0][1]: best = minf(best, _punkt_dreieck(t[0], r))
	return best
static func _punkt_dreieck(p: Vector3, r: Array) -> float:
	var n: Vector3 = (r[1] - r[0]).cross(r[2] - r[0]); var d := INF
	if n.length_squared() > 1e-14:
		n = n.normalized(); var q := p - n * n.dot(p - r[0]); var rein := true
		for k in 3: if ((r[(k + 1) % 3] - r[k]) as Vector3).cross(q - r[k]).dot(n) < 0.0: rein = false
		if rein: return p.distance_to(q)
	for k in 3: d = minf(d, p.distance_to(Geometry3D.get_closest_point_to_segment(p, r[k], r[(k + 1) % 3])))
	return d
func _schweben(bauten: Array) -> Array:      # [schwebende Teile, Mechs, Haltungen, wo]
	var n := 0; var hal := 0; var wo := []; Mech.vorrat.clear()
	for b in bauten:
		var h := Mech.new(); add_child(h); h.aufbauen(b, Kampf.ROT, Kampf.CREME, Kampf.GLUT, m.mat, 1.0, 0.8)
		for ziel in [Vector3(0, 0, -20), Vector3(14, 12, -14), Vector3(-14, -8, -14)]:
			for j in 40: h.tick(1.0 / 60.0, {lauf = Vector3.ZERO, ziel = h.global_position + Vector3(0, h.rumpfhoehe(), 0) + ziel}); h.hitze = 0.0
			var r := _schwebende(h); hal += 1; n += r[0]
			if r[0] > 0: wo.append("%s/%s %s|%s|%s|%s: %d, %s" % [b.rahmen, b.unten, b.arm0, b.arm1, b.schulter0, b.schulter1, r[0], "; ".join(r[1].slice(0, 60).map(func(q): return "%.2f %s" % q))]); break
		h.free()
	Mech.vorrat.clear(); return [n, bauten.size(), hal, wo]
func inseln(a: PackedStringArray) -> void:      # inseln <rahmen> <unten>: Liste der Koerper (Messhilfe)
	var h := Mech.new(); add_child(h); h.aufbauen(Daten.umbau(BAUTEN.titan1, a[1]).merged({arm0 = "", arm1 = "", schulter0 = "schwarm", schulter1 = "schwarm", unten = a[2], panzer = "0"}, true), Kampf.ROT, Kampf.CREME, Kampf.GLUT, m.mat, 1.0, 0.8)
	for q in _koerperteile(h): if (q[0] as AABB).get_volume() > 0.05: print(h.nr.find_key(h.form.bau.bo[q[2] * 4]), " ", (q[0] as AABB).position.snappedf(0.01), " ", (q[0] as AABB).end.snappedf(0.01))
	print(_schwebende(h)); get_tree().quit()
func p_schwebt() -> void: for t in 5: _schwebt(t)
func p_schwebt0() -> void: _schwebt(0)      # je zwei Arten, damit die Teile nebeneinander laufen
func p_schwebt1() -> void: _schwebt(1)
func p_schwebt2() -> void: _schwebt(2)
func p_schwebt3() -> void: _schwebt(3)
func p_schwebt4() -> void: _schwebt(4)
func _schwebt(teil: int) -> void:
	var B := []; var U := ["zweibein", "vierbein", "ketten", "raeder", "hover"]; var S: Array = Daten.TEILE.schulter.keys()
	var n := 0; 
	for ra in Entwurf.ARTEN.slice(teil * 2, teil * 2 + 2):
		for w in Daten.TEILE.arm:
			if not Daten.erlaubt("arm0", w, ra): continue
			var s: String = S[n % S.size()]; var nr_ := n; n += 1
			if Daten.teil("schulter0", s).get("nur", ra) != ra: s = ""
			var b := Daten.umbau(BAUTEN.titan1, ra).merged({arm0 = w, arm1 = w, schulter0 = s, schulter1 = s, unten = U[nr_ % U.size()], panzer = str(nr_ % 5)}, true); B.append(b)
	var r := _schweben(B); sagt("Kein Teil schwebt frei, jedes beruehrt seinen Traeger", r[0] == 0, "%d schwebende Teile, %d Mechs in %d Haltungen" % [r[0], r[1], r[2]])
	for t in r[3]: print("         ", t)
	if teil > 0: return
	Entwurf.halter_alt = true; var g := _schweben([Daten.umbau(BAUTEN.titan1, "scout").merged({arm0 = "", arm1 = "mini"}, true)]); Entwurf.halter_alt = false
	sagt("  Gegenprobe: leerer Platz des Scout aus Testprogramm 1d faellt auf", g[0] > 0, "%d schwebend, %s" % [g[0], g[3][0] if g[0] else ""])
# 14 Kein Fenster aendert Groesse oder Lage, solange es offen ist (ARK-59)
func p_fenster() -> void:
	m.stand.d.siege = 2; m.werkstatt(); var h: Hangar = m.hangar; await _warte(3); var tafeln := {}
	for p in Daten.PLAETZE:
		for k in Daten.waehlbar(Daten.GRUPPE[p], h.stand.d.bau.rahmen, p):
			h._platz(p); h._waehlen(k); await _warte(2)
			if h.wissentafel.visible: tafeln[h.wissentafel.get_global_rect()] = true
	sagt("Wissenstafel bleibt gleich gross", tafeln.size() == 1, str(tafeln.keys()))
	h.wissen.custom_minimum_size.y = 0.0; var ohne := {}
	for t in Daten.WISSEN.values(): h.wissen.text = t; h.wissentafel.reset_size(); await _warte(2); h.wissentafel.reset_size(); ohne[h.wissentafel.size] = true
	sagt("  Gegenprobe: ohne feste Hoehe springt sie", ohne.size() > 1, "%d Groessen" % ohne.size()); var g := []
	for b in [false, true]: h._arena_auf(b); await _warte(3); g.append((h.arena_tafel.get_child(0).get_child(0) as Control).get_global_rect())
	sagt("Gegnerwahl und Bestenliste gleich gross", g[0] == g[1], str(g))
	# Jeder der zehn Gegner, gesperrt und frei: die Tafel bleibt stehen, alles liegt im Bild
	var gr := {}; var zu := []
	for si in [2, Daten.GEGNER.size()]:
		m.stand.d.siege = si; h._arena_auf(false); await _warte(3)
		for n in Daten.GEGNER.size():
			h.arena_tafel.find_child("gegner%d" % n, true, false).pressed.emit(); await _warte(3)
			var kn: Button = h.arena_tafel.find_child("kampf%d" % n, true, false); gr[(kn.get_parent().get_parent() as Control).get_global_rect()] = true
			if kn.disabled != (n > si): zu.append(n)
	sagt("Gegnertafel bleibt bei allen zehn gleich gross und im Bild", gr.size() == 1 and get_viewport().get_visible_rect().encloses(gr.keys()[0]), str(gr.keys())); sagt("Nur besiegte und der naechste Gegner sind offen", zu.is_empty(), str(zu))
# 7  Alle Texte passen in ihre Felder
func p_text() -> void:
	var f := []; var alt := Daten.rahmenwahl
	for w in [["scout", "bastion", "titan"], ["viper", "specter", "atlas"], ["spider", "crusher"], ["phantom", "aegis"], ["niete", "feile", "meissel"], ["ramme", "amboss", "hochofen"]]: Daten.rahmenwahl = w; f.append_array(_texte())
	Daten.rahmenwahl = alt
	sagt("Texte passen", f.is_empty(), str(f)); sagt("  Gegenprobe: zu langer Name faellt auf", Stil.breite("Schienenkanone Schienenkanone", 19, 3) > 120); var doppelt: String = Daten.GEGNER[0].text + " " + Daten.GEGNER[0].text; sagt("  Gegenprobe: zu langer Gegnertext faellt auf", _zeilen(Stil.f1, doppelt, 460, 22) > 3, "%d Zeilen" % _zeilen(Stil.f1, doppelt, 460, 22))
	# Gesperrte Teile (MX-W17): die Werkstatt nennt den Grund in zwei Zeilen der festen Tafel, ein Rahmenwechsel baut das Teil aus
	var st := Stand.new("user://pruefung_s.json"); st.neu(); var fehlt := []; var lang := []; var raus := []
	for g in ["arm"]:
		for k in Daten.TEILE[g]:
			for ra in Daten.TEILE[g][k].get("nicht", []):
				if Daten.erlaubt("arm0", k, ra): fehlt.append(ra + " " + k)
				var h: String = "Nicht am Rahmen %s: %s" % [Daten.rahmenname(ra), Daten.TEILE[g][k].warum]      # Viper und Aegis haben noch keine Werte: dort nur der Text
				if Daten.TEILE.rahmen.has(ra): st.d.bau = BAUTEN.titan1.merged({rahmen = ra}, true); h = st.hindernis("arm0", k)
				if not (h.begins_with("Nicht am Rahmen") and Daten.rahmenname(ra) in h): fehlt.append(ra + " " + k)
				if Stil.f2.get_multiline_string_size(h, HORIZONTAL_ALIGNMENT_LEFT, 346, 22).y > 2.05 * Stil.f2.get_height(22): lang.append(h)
				if Daten.umbau(BAUTEN.titan1.merged({arm0 = k, arm1 = k}, true), ra).arm0 == k: raus.append(ra + " " + k)
	sagt("Gesperrte Teile nennen den Grund und passen in die Tafel", fehlt.is_empty() and lang.is_empty() and raus.is_empty(), "fehlt %s, zu lang %s, bleibt nach Rahmenwechsel %s" % [fehlt, lang, raus])
	st.d.bau = BAUTEN.titan1.duplicate(); sagt("  Gegenprobe: am Titan ist das Praezisionsgewehr nicht gesperrt", not st.hindernis("arm0", "praezision").begins_with("Nicht am Rahmen"), st.hindernis("arm0", "praezision"))
func _texte() -> Array:
	var f := []
	for z in Daten.PLAETZE.size() * Daten.rahmenwahl.size():
		var p: String = Daten.PLAETZE[z / Daten.rahmenwahl.size()]; var al := Daten.waehlbar(Daten.GRUPPE[p], Daten.rahmenwahl[z % Daten.rahmenwahl.size()], p); var br := Hangar.kartenbreite(al.size()); var g1 := 25 if br > 170 else 19; var g2 := 21 if br > 170 else 18
		if Stil.breite(Daten.PLATZNAME[p], 19) > 270: f.append(p)
		for k in al:
			var t: Dictionary = al[k]
			if Stil.breite(Hangar.kartenname(t, g1, br), g1, 3) > br - 8: f.append("Karte " + t.n)
			if Stil.breite("%s Kronen" % Stil.geld(t.k), g2) > br - 8: f.append("Preis " + t.n)
			if _zeilen(Stil.f1, t.t, 346, 21) > 2: f.append("Beschreibung " + t.n)
			if Stil.breite((Daten.PLATZNAME[p] + " " if t.n.begins_with("Stufe") else "") + t.n, 32, 3) > 346: f.append("Titel " + t.n)
	for g in ["arm", "schulter"]:      # Waffenkarten im Kampf (Fund F3): Kurzname neben Munition oder Schildstand
		for k in Daten.TEILE[g]:
			var t: Dictionary = Daten.TEILE[g][k]; if k == "" or t.get("bald", false): continue
			var platz := 146.0 - (Stil.breite("100 %", 25, 3) if g == "arm" and Daten.ist_schild(k) else (Stil.breite("9", 25, 3) if t.has("munition") else 0.0)) - (6.0 if t.has("munition") or (g == "arm" and Daten.ist_schild(k)) else 0.0)
			if Stil.breite(t.get("kurz", t.n), 21) > platz: f.append("Waffenkarte %s %d > %d" % [t.get("kurz", t.n), Stil.breite(t.get("kurz", t.n), 21), platz])
	for d in Daten.GEGNER:
		if _zeilen(Stil.f1, d.text, 460, 22) > 3: f.append("Gegner " + d.name)      # Zeilen gezaehlt: MSDF-Schrift rundet die Zeilenhoehe anders (ARK-107)
	return f
static func _zeilen(fo: Font, t: String, br: float, g: int) -> int:      # wie viele Zeilen der Text bei dieser Breite braucht
	var p := TextParagraph.new(); p.add_string(t, fo, g); p.width = br; return p.get_line_count()
# 14 Der eigene Mech verdeckt den Gegner nicht. Strahlen von der Kamera durch das Bild gegen die echten Netze beider Mechs, nur was im Bild liegt.
# Wert: sichtbarer Anteil der Gegnerflaeche. Verdeckt eine Saeule den Gegner, zaehlt der Strahl nicht (das ist Deckung). Dazu: wie viel vom Bild der eigene Mech fuellt.
class Schau:
	var t := []; var h: Mech
	func _init(q: Mech) -> void:
		h = q
		for i in q.ruhe.size():
			var n: ArrayMesh = q.form.bau.teilnetz([i], Vector3.ZERO); if n: t.append([i, n.generate_triangle_mesh(), n.get_aabb()])
	func lagen() -> Array:
		var o := []
		for e in t:
			if not h.ab.has(zone(e[0])): o.append([h.global_transform * h.L[e[0]] * h.umk[e[0]], e[1], e[2]])
		return o
	func zone(i: int) -> String:
		for z in h.teile: if i in h.teile[z][2]: return z
		return ""
	static func naechst(l: Array, a: Vector3, b: Vector3) -> float:
		var best := INF
		for e in l:
			var T: Transform3D = e[0].affine_inverse(); var x := T * a; var y := T * b
			if not (e[2] as AABB).intersects_segment(x, y): continue
			var q: Dictionary = e[1].intersect_segment(x, y)
			if not q.is_empty(): best = minf(best, a.distance_to(e[0] * q.position))
		return best
# [sichtbarer Anteil oder -1, Anteil des Bildes, den der eigene Mech fuellt]
func _frei(k: Kampf, ich: Schau, er: Schau, voll := false) -> Array:
	var K := k._kamlage(); var o := K.origin; var ty := tan(deg_to_rad(k.bildwinkel() * 0.5)); var tx := ty * 16.0 / 9.0; var le := er.lagen(); var li := ich.lagen(); var r := Rect2(); var erst := true; var inv := K.affine_inverse()
	for e in le:
		for i in 8:
			var p: Vector3 = inv * ((e[0] as Transform3D) * (e[2] as AABB).get_endpoint(i)); if p.z > -0.3: continue
			var q := Vector2(p.x / -p.z / tx, p.y / -p.z / ty); if erst: r = Rect2(q, Vector2.ZERO); erst = false
			else: r = r.expand(q)
	r = r.intersection(Rect2(-1, -1, 2, 2)) if not erst else Rect2(); var da := 0; var zu := 0; var n := 11
	if r.size.x > 0.02 and r.size.y > 0.02:
		for i in n:
			for j in n:
				var q := r.position + r.size * Vector2((i + 0.5) / n, (j + 0.5) / n); var ri := (K.basis * Vector3(q.x * tx, q.y * ty, -1)).normalized(); var b := o + ri * 90.0
				var g := Schau.naechst(le, o, b); if g == INF: continue
				if k.arena.saeule_auf(o, o + ri * g) < g: continue
				da += 1; if Schau.naechst(li, o, b) < g: zu += 1
	var fuell := 0; var tafel := 0
	if voll:
		for i in 16:
			for j in 9: if Schau.naechst(li, o, o + (K.basis * Vector3(((i + 0.5) / 8.0 - 1.0) * tx, ((j + 0.5) / 4.5 - 1.0) * ty, -1)) * 60.0) < INF: fuell += 1
		for i in 12:      # Lebensanzeige unten links: 28 bis 498 von 1920, 880 bis 1052 von 1080
			for j in 5: if Schau.naechst(li, o, o + (K.basis * Vector3(((28 + 470 * (i + 0.5) / 12.0) / 960.0 - 1.0) * tx, (1.0 - (880 + 172 * (j + 0.5) / 5.0) / 540.0) * ty, -1)) * 60.0) < INF: tafel += 1
	return [1.0 - float(zu) / da if da >= 6 else -1.0, fuell / 144.0, tafel / 60.0]
# Anteil des eigenen Mechs (Hoehe Boden bis Rumpfmitte und darueber), der im Bild liegt
const EIGEN_MIN := 0.4; const EIGEN_RAUS := 0.05      # NICOS GRENZWERT (28.12.2026, MX-W23), nur mit Nico aendern: mindestens 40 % des eigenen Mechs sichtbar, hoechstens 5 von 100 Blicken (oder ein einzelner) darunter
const NAHKAMPF := 9.0      # Reichweite von Schwert, Faust und Klaue
const AN_BANDE := 22.0      # ab hier stiesse die Kamera (12 m hinter dem Mech) an die Bande
func _eigen(k: Kampf) -> float:
	var o := k._kamlage().origin; var inv := k._kamlage().affine_inverse(); var ol := Vector2(o.x, o.z).length(); var ty := tan(deg_to_rad(k.bildwinkel() * 0.5)); var n := 0; var h := k.spieler.rumpfhoehe() * 1.35
	for i in 10:
		var z := k.spieler.global_position + Vector3(0, h * (i + 0.5) / 10.0, 0); var p := inv * z
		if k.arena.saeule_auf(o, z) < o.distance_to(z): continue      # hinter einer Saeule
		if ol > Arena.R:      # Kamera hinter der Bande: verdeckt die Bande diesen Teil des Mechs?
			var q := Geometry2D.segment_intersects_circle(Vector2(o.x, o.z), Vector2(z.x, z.z), Vector2.ZERO, Arena.R); if q >= 0.0 and lerpf(o.y, z.y, q) < Arena.HOCH: continue
		if p.z < -0.3 and absf(p.x / -p.z / (ty * 16.0 / 9.0)) < 0.97 and absf(p.y / -p.z / ty) < 0.97: n += 1
	return n / 10.0
# Kaempfe mit dem Probespieler, vier Blicke je Sekunde: [alle Anteile sortiert, Fuellung sortiert, schlechteste Stelle]
func _sichtlauf(bauten: Array, zeit := 45.0, irre := 0.0) -> Array:
	var A := []; var F := []; var wo := [2.0]; var bodenlos := 0; var N := []; var P := []; var eig := [0, 0, "", [], 0, 0, "", 0, 0, ""]
	for nr in Daten.GEGNER.size():
		if OS.has_environment("GEGNER") and not str(nr) in OS.get_environment("GEGNER").split(","): continue      # Teile einzeln, laufen nebeneinander
		for bn in bauten:
			seed(7); var k := _kampf(BAUTEN[bn], nr); var ich := Schau.new(k.spieler); var er := Schau.new(k.gegner); var bot := Bot.new(k, 0.9); k.eingabe = bot.eingabe; var i := 0; if nr == 0: print("BREIT ", bn, " ", k.spieler.halbbreit, " hoch ", k.spieler.rumpfhoehe())
			if OS.has_environment("VH"): print("VH ", bn, " ", nr, " ", snappedf(k.spieler.rumpfhoehe() / k.gegner.rumpfhoehe(), 0.01), " breit ", snappedf(k.gegner.halbbreit, 0.1))
			while k.phase != "ende" and i < zeit * 60:
				k.takt(1.0 / 60.0); k.eff.l.clear(); i += 1
				if i % 15 == 0:
					var g0 := k.gier; if irre > 0.0: k.gier += sin(i * 0.031) * irre      # der Blick liegt neben dem Gegner
					var q := _frei(k, ich, er, i % 60 == 0); if i % 60 == 0: F.append(q[1]); P.append(q[2])
					var K := k._kamlage(); if K.origin.y < 0.4: bodenlos += 1
					N.append(k.nick)
					if k.phase == "kampf" and not k.gegner.tot and not k.spieler.tot:      # jeder Kampfblick
						eig[7] += 1
						if _eigen(k) < EIGEN_MIN: eig[8] += 1; if eig[9] == "": eig[9] = "Gegner %d %s %.1f s Blick %.2f Anteil %.2f Ort %s" % [nr + 1, bn, i / 60.0, k.nick, _eigen(k), k.spieler.global_position.snappedf(0.1)]
					if k.phase == "kampf" and not k.gegner.tot and not k.spieler.tot and Vector2(k.spieler.global_position.x, k.spieler.global_position.z).length() > AN_BANDE:      # an der Bande, jeder Abstand (MX-W23)
						eig[4] += 1
						if _eigen(k) < EIGEN_MIN: eig[5] += 1; if eig[6] == "": eig[6] = "Gegner %d %s %.1f s Abstand %.1f Blick %.2f Anteil %.2f Ort %s" % [nr + 1, bn, i / 60.0, k.spieler.global_position.distance_to(k.gegner.global_position), k.nick, _eigen(k), k.spieler.global_position.snappedf(0.1)]
					if k.phase == "kampf" and not k.gegner.tot and not k.spieler.tot and k.spieler.global_position.distance_to(k.gegner.global_position) < NAHKAMPF:      # eigener Mech im Bild (Fund F2)
						eig[0] += 1; eig[3].append(k._kamlage().origin.y)
						if _eigen(k) < EIGEN_MIN: eig[1] += 1; if eig[2] == "": eig[2] = "Gegner %d %s %.1f s Abstand %.1f Blick %.2f Anteil %.2f Ort %s" % [nr + 1, bn, i / 60.0, k.spieler.global_position.distance_to(k.gegner.global_position), k.nick, _eigen(k), k.spieler.global_position.snappedf(0.1)]
					k.gier = g0
					if q[0] >= 0.0:
						A.append(q[0]); if q[0] < wo[0]: wo = [q[0], nr + 1, bn, snappedf(i / 60.0, 0.01), k.spieler.global_position.snapped(Vector3.ONE * 0.1), k.gegner.global_position.snapped(Vector3.ONE * 0.1), snappedf(k.nick, 0.01)]
			k.free()
	A.sort(); F.sort(); N.sort(); P.sort(); return [A, F, wo, bodenlos, N, P, eig]

# 15 Waffenformen: die Plasmakugel ist rund, das Praezisionsgewehr hat genau einen Lauf. Gegenproben: grobe Kugel, Doppelrohr der Viper
func _netz(bauen: Callable, fein := 0.2) -> Bau:
	var b := Bau.new(); b.fein = fein; bauen.call(Entwurf.new(b, Transform3D(), Kampf.ROT, Kampf.CREME, Kampf.GLUT)); return b
func _rund(b: Bau) -> float:      # kleinster Abstand einer Flaechenmitte vom Mittelpunkt, geteilt durch den Halbmesser (1 = vollkommen rund)
	var P := []; for i in b.v.size(): if b.c[i].b > 0.95 and b.c[i].r < 0.2: P.append(b.v[i])
	if P.is_empty(): return 0.0
	var bx := AABB(P[0], Vector3.ZERO); for p in P: bx = bx.expand(p)
	var r := 0.0; for p in P: r = maxf(r, bx.get_center().distance_to(p))
	var o := 1.0; for i in range(0, P.size(), 3): o = minf(o, bx.get_center().distance_to((P[i] + P[i + 1] + P[i + 2]) / 3.0) / r)
	return o
func _vorlack(b: Bau) -> Array:      # vor dem Gehaeuse (z < -1.0) bis zum Lauf (z > -2.3): Ecken in der Hauptfarbe des Mechs und Hoehe des Handschutzes (unter dem Zielfernrohr)
	var n := 0; var lo := INF; var hi := -INF
	for i in b.v.size():
		var p := b.v[i]; if p.z > -1.0 or p.z < -2.15: continue
		if absf(b.c[i].r - Kampf.ROT.r) + absf(b.c[i].g - Kampf.ROT.g) + absf(b.c[i].b - Kampf.ROT.b) < 0.01: n += 1
	for i in range(0, b.v.size(), 3):      # Mittelschnitt des Handschutzes bei z = -1.6, x = 0 (ohne Zweibein und Fernrohr)
		var P := []
		for k in 3:
			var a: Vector3 = b.v[i + k]; var c: Vector3 = b.v[i + (k + 1) % 3]
			if (a.z + 1.6) * (c.z + 1.6) < 0.0: P.append(a.lerp(c, (-1.6 - a.z) / (c.z - a.z)))
		if P.size() == 2 and P[0].x * P[1].x <= 0.0 and absf(P[0].x - P[1].x) > 1e-6:
			var y: float = lerpf(P[0].y, P[1].y, -P[0].x / (P[1].x - P[0].x)); if y < 0.3: lo = minf(lo, y); hi = maxf(hi, y)
	return [n, hi - lo]
func _laeufe(b: Bau, z: float) -> int:      # wie viele getrennte Rohre ein Schnitt quer durch den Lauf zeigt
	var I := []
	for i in range(0, b.v.size(), 3):
		var t := [b.v[i], b.v[i + 1], b.v[i + 2]]; if minf(t[0].z, minf(t[1].z, t[2].z)) > z or maxf(t[0].z, maxf(t[1].z, t[2].z)) < z: continue
		I.append([minf(t[0].y, minf(t[1].y, t[2].y)), maxf(t[0].y, maxf(t[1].y, t[2].y))])
	I.sort(); var n := 0; var bis := -INF
	for q in I:
		if q[0] > bis + 0.01: n += 1
		bis = maxf(bis, q[1])
	return n
func p_formen() -> void:
	var g := _rund(_netz(func(e): e.waffe(Transform3D(), "plasma"))); sagt("Plasmakugel ist rund, auch beim groebsten Mech", g > 0.97, "%.3f" % g)
	var s := _rund(_netz(func(e): e.b.dreh(Transform3D(), [[0.10, 0.45], [0.30, 0.55], [0.42, 0.82], [0.38, 1.10], [0.20, 1.32], [0.01, 1.36]], Color(0.16, 0.42, 1.0), Bau.GLAS, 16, 1.1))); sagt("  Gegenprobe: Kugel aus Testprogramm 1 faellt auf", s < 0.97, "%.3f" % s)
	var vl := _vorlack(_netz(func(e): e.waffe(Transform3D(), "praezision"))); sagt("Praezisionsgewehr: vor dem Gehaeuse kein Mech-Lack, Handschutz schlank", vl[0] == 0 and vl[1] <= 0.22, "%d Ecken in Lackfarbe, Handschutz %.2f m hoch" % vl)
	Entwurf.gewehr_tp1a = true; vl = _vorlack(_netz(func(e): e.waffe(Transform3D(), "praezision"))); Entwurf.gewehr_tp1a = false; sagt("  Gegenprobe: Handschutz aus Testprogramm 1a faellt auf", vl[0] > 0 or vl[1] > 0.22, "%d Ecken, %.2f m" % vl)
	var l := _laeufe(_netz(func(e): e.waffe(Transform3D(), "praezision")), -3.4); sagt("Praezisionsgewehr hat einen Lauf", l == 1, "%d" % l)
	l = _laeufe(_netz(func(e): e._vipergewehr(Transform3D())), -3.4); sagt("  Gegenprobe: Doppelrohr der Viper zaehlt zwei", l == 2, "%d" % l)
const SICHT_MIN := 0.5; const SICHT_5 := 0.75      # Vorschlag MX-5a, die Grenze legt Nico fest
func _sichtsagt(name: String, e: Array, soll := true) -> void:
	var A: Array = e[0]; var ok: bool = A.size() > 200 and A[0] >= SICHT_MIN and A[A.size() / 20] >= SICHT_5 and e[6][1] <= maxf(1.0, e[6][0] * EIGEN_RAUS) and e[6][5] <= maxf(1.0, e[6][4] * EIGEN_RAUS) and e[6][8] <= maxf(1.0, e[6][7] * EIGEN_RAUS)
	sagt(name, ok == soll, "%d Blicke, schlechtester %.0f %%, 95 von 100 mindestens %.0f %%, Mitte %.0f %%, eigener Mech fuellt hoechstens %.0f %% des Bildes, eigener Mech im Bild in %d von %d Blicken, davon im Nahkampf %d von %d, an der Bande %d von %d, schlechteste Stelle %s" % [A.size(), A[0] * 100, A[A.size() / 20] * 100, A[A.size() / 2] * 100, e[1][-1] * 100, e[6][7] - e[6][8], e[6][7], e[6][0] - e[6][1], e[6][0], e[6][4] - e[6][5], e[6][4], e[2]])
func p_sicht() -> void:
	_halt_env(); _sichtsagt("Gegner frei zu sehen, mittlere Bauplaene", _sichtlauf(["scout2", "bastion3", "titan2"]))
func p_sicht2() -> void: _sichtsagt("Gegner frei zu sehen, einfache und volle Bauplaene", _sichtlauf(["scout", "scout3", "bastion", "bastion2", "titan1", "titan3"]))
func p_sicht3() -> void: _sichtsagt("Gegner frei zu sehen, Viper, Specter, Atlas", _sichtlauf(["viper", "specter", "atlas"]))
func p_sicht4() -> void: _sichtsagt("Gegner frei zu sehen, Spider, Crusher, Phantom, Aegis", _sichtlauf(["spider", "crusher", "phantom", "aegis"]))
# Kamera rueckt bei nahem Gegner weich: der Gegner kommt von 12 m auf 2 m heran, groesster Sprung der Kamera je Schritt (MX-W16).
# Weich heisst: halber Schritt, halber Sprung. Ein echter Sprung bleibt gleich gross, wie fein man auch misst (keine feste Grenze in Metern)
func _kamsprung(schritt: float) -> float:
	var g := 0.0
	for bn in ["scout2", "bastion3", "titan2"]:
		var k := _kampf(BAUTEN[bn], 0); k.spieler.global_position = Vector3(0, 0, 0); k.gier = 0.0; k.nick = -0.3; var alt := Vector3.INF
		for i in int(10.0 / schritt) + 1:
			k.gegner.global_position = Vector3(0.8, 0, -12.0 + i * schritt); var o := k._kamlage().origin
			if alt != Vector3.INF: g = maxf(g, o.distance_to(alt))
			alt = o
		k.free()
	return g
func p_kamweich() -> void:
	var a := _kamsprung(0.04); var b := _kamsprung(0.01); sagt("Kamera rueckt bei nahem Gegner weich, ohne Sprung", b <= a * 0.5, "groesster Schritt %.3f m bei 4 cm, %.3f m bei 1 cm Gegnerweg" % [a, b])
	Kampf.hart = true; var c := _kamsprung(0.04); var d := _kamsprung(0.01); Kampf.hart = false; sagt("  Gegenprobe: Uebergang mit Sprung faellt auf", d > c * 0.5, "%.3f m bei 4 cm, %.3f m bei 1 cm" % [c, d])
# Eigener Mech mit dem Ruecken an der Bande im Bild (MX-W23): alle Arten rundum am Rand, Gegner nah bis fern vor ihm. [Lagen, Lagen unter Nicos Grenzwert, kleinster Anteil, Lagen mitten in der Arena darunter, wo]
func _bandebild() -> Array:
	var o := [0, 0, 1.0, 0, ""]
	for bn in NEU:
		var k := _kampf(BAUTEN[{"scout": "scout2", "titan": "titan2", "bastion": "bastion3"}.get(bn, bn)], 0); k.phase = "kampf"
		for w in 24:
			var r := Vector3(sin(TAU * w / 24.0), 0, cos(TAU * w / 24.0)); k.gier = atan2(r.x, r.z)
			for ab in [8.0, 14.0, 24.0, 40.0]:
				for ni in [-0.35, -0.2, -0.05]:
					k.nick = ni; k.spieler.global_position = r * (Arena.INNEN - 1.5); k.gegner.global_position = k.spieler.global_position - r * ab; var e := _eigen(k); o[0] += 1
					if e < o[2]: o[2] = e; o[4] = "%s Abstand %.0f Blick %.2f" % [bn, ab, ni]
					if e < EIGEN_MIN: o[1] += 1
					k.spieler.global_position = r * 8.0; k.gegner.global_position = r * (8.0 - ab); if _eigen(k) < EIGEN_MIN: o[3] += 1
		k.free()
	return o
func p_bandebild() -> void:
	var a := _bandebild(); sagt("Eigener Mech mit dem Ruecken an der Bande im Bild", a[1] <= a[0] * EIGEN_RAUS, "%d von %d Lagen darunter, mitten in der Arena %d, kleinster Anteil %.0f %%, %s" % [a[1], a[0], a[3], a[2] * 100, a[4]])
	Arena.kamera = 32.9; a = _bandebild(); Arena.kamera = Arena.KAMERA; sagt("  Gegenprobe: Arena aus Testprogramm 2 faellt auf", a[1] > a[0] * EIGEN_RAUS, "%d von %d Lagen darunter, kleinster Anteil %.0f %%" % [a[1], a[0], a[2] * 100])
func p_bandealt() -> void:      # die drei Kaempfe aus MX-7, in denen der eigene Mech fehlte, in der alten Arena
	OS.set_environment("GEGNER", "3,4,9"); Arena.kamera = 32.9; var e: Array = _sichtlauf(["viper", "specter", "aegis"])[6]; Arena.kamera = Arena.KAMERA; var n: Array = _sichtlauf(["viper", "specter", "aegis"])[6]; OS.unset_environment("GEGNER")
	sagt("Viper, Specter, Aegis gegen Sandnatter, Stoerfunk, Bollwerk im Bild", n[8] <= n[7] * EIGEN_RAUS and n[5] <= n[4] * EIGEN_RAUS, "%d von %d Blicken darunter, an der Bande %d von %d" % [n[8], n[7], n[5], n[4]])
	sagt("  Gegenprobe: dieselben Kaempfe in der Arena aus Testprogramm 2 fallen auf", e[5] > e[4] * EIGEN_RAUS, "%d von %d Blicken darunter, an der Bande %d von %d" % [e[8], e[7], e[5], e[4]])
# Kamera nie in Bande, Tor, Saeule oder Boden (Fund F1): alle Arten rundum am Rand und an den Saeulen, Blick in alle Richtungen
func _kamwand() -> Array:      # [Lagen, Lagen im Hindernis, wo]
	var n := 0; var f := 0; var wo := ""
	for bn in NEU:
		for nr in ([0, 6, 9] if bn in ["scout", "phantom", "titan", "spider"] else [0]):
			var k := _kampf(BAUTEN[{"scout": "scout2", "titan": "titan2", "bastion": "bastion3"}.get(bn, bn)], nr); var orte := []
			for w in 24: orte.append(Vector3(sin(TAU * w / 24.0), 0, cos(TAU * w / 24.0)) * Arena.INNEN)
			for s in k.arena.saeulen: for w in 8: orte.append(s[0] + Vector3(sin(TAU * w / 8.0), 0, cos(TAU * w / 8.0)) * (s[1] + k.spieler.halbbreit))
			for o in orte:
				o.y = 0.0; k.spieler.global_position = o; k.gegner.global_position = -o * 0.7
				for g in 16:
					for ni in [-0.7, -0.3, 0.0, 0.4]:
						k.gier = TAU * g / 16.0; k.nick = ni; var K := k._kamlage().origin; n += 1; var drin := Vector2(K.x, K.z).length() > Arena.AUSSEN - 1.0 or K.y < 0.3 or (absf(Vector2(K.x, K.z).length() - Arena.R - 0.35) < 1.3 and K.y < Arena.HOCH + 0.3)
						for s in k.arena.saeulen: drin = drin or (Vector2(K.x - s[0].x, K.z - s[0].z).length() < s[1] + 0.1 and K.y < s[2])
						if drin: f += 1
						if drin and wo == "": wo = "%s Ort %s Blick %.1f/%.1f Kamera %s" % [bn, o.snappedf(0.1), k.gier, ni, K.snappedf(0.1)]
			k.free()
	return [n, f, wo]
func p_kamwand() -> void:
	var g := _kamwand(); sagt("Kamera nie in Bande, Tor, Saeule oder Boden", g[1] == 0, "%d von %d Lagen, %s" % [g[1], g[0], g[2]])
	Kampf.wand_alt = true; g = _kamwand(); Kampf.wand_alt = false; sagt("  Gegenprobe: ohne Halt vor der Bande faellt auf", g[1] > 0, "%d von %d Lagen, %s" % [g[1], g[0], g[2]])
# Saeule vor der Kamera (Fund MX-W24): Anteil des Bildes, den Saeulen naeher als 8 m vor der Kamera zudecken; blasse Saeulen zaehlen nach ihrer Deckkraft
static func _zylinder(o: Vector3, d: Vector3, s: Array) -> float:      # Strahl von o in Richtung d bis Mantel oder Deckel, sonst INF
	var x: float = o.x - s[0].x; var z: float = o.z - s[0].z; var r: float = s[1]; var h: float = s[2]
	if o.y > h and d.y < 0.0:
		var t := (h - o.y) / d.y; if Vector2(x + d.x * t, z + d.z * t).length() < r: return t
	var A := d.x * d.x + d.z * d.z; var B := x * d.x + z * d.z; var D := B * B - A * (x * x + z * z - r * r); if D <= 0.0 or A < 1e-6: return INF
	var q := (-B - sqrt(D)) / A; var y := o.y + d.y * q; return q if q > 0.0 and y > 0.0 and y < h else INF
const NAEHER := 8.0; const DECKT := 0.03; const VOR := 0.5      # gemessen (MX-W24, 51 840 Lagen): vorher bis 6,2 % des Bildes, jetzt hoechstens 2,5 %; vor dem eigenen Mech vorher 1,0, jetzt 0,4
# Im Schub ist das Bild 7 Grad weiter (Kampf._kamera), dann deckt eine nahe Saeule am meisten: so wird gemessen
func _saeulendeckung(k: Kampf) -> float:
	var K := k._kamlage(); var o := K.origin; var ty := tan(deg_to_rad(k.bildwinkel() * 0.5 + 3.5)); var p := k.spieler.global_position; var bis := Vector2(o.x - p.x, o.z - p.z).length(); var su := 0.0; var S := []
	for s in k.arena.saeulen: if Vector2(o.x - s[0].x, o.z - s[0].z).length() - s[1] < bis: S.append([s, Arena.deckkraft(s, o, p, k.spieler.halbbreit)])
	if S.is_empty(): return 0.0
	for i in 32:
		for j in 18:
			var d := K.basis * Vector3(((i + 0.5) / 16.0 - 1.0) * ty * 16.0 / 9.0, ((j + 0.5) / 9.0 - 1.0) * ty, -1); var frei := 1.0; var lang := Vector2(d.x, d.z).length()
			for s in S:
				var t := _zylinder(o, d, s[0]); if t < INF and t * lang < bis and t * d.length() < NAEHER: frei *= 1.0 - s[1]
			su += 1.0 - frei
	return su / 576.0
# groesste Deckkraft einer Saeule zwischen Kamera und einem Punkt des eigenen Mechs (Mitte und beide Seiten, Boden bis Kopf), 0 = nichts davor
func _saeulevormech(k: Kampf) -> float:
	var K := k._kamlage(); var o := K.origin; var p := k.spieler.global_position; var g := 0.0; var h := k.spieler.rumpfhoehe() * 1.35
	for s in k.arena.saeulen:
		var d := Arena.deckkraft(s, o, p, k.spieler.halbbreit); if d <= g: continue
		for i in 10:
			for x in [-0.8, 0.0, 0.8]: if _zylinder(o, p + K.basis.x * x * k.spieler.halbbreit + Vector3(0, h * (i + 0.5) / 10.0, 0) - o, s) < 1.0: g = d
	return g
# alle Arten rund um jede Saeule, Blick in alle Richtungen: [Anteile sortiert, schlechteste Stelle]
func _saeulenlagen() -> Array:
	var A := []; var wo := [0.0, ""]; var V := []; var wv := [0.0, ""]
	for bn in NEU:
		for nr in ([1, 3, 6] if OS.get_environment("GEGNER") == "" else [int(OS.get_environment("GEGNER"))]):
			var k := _kampf(BAUTEN[{"scout": "scout2", "titan": "titan2", "bastion": "bastion3"}.get(bn, bn)], nr); k.phase = "kampf"
			for s in k.arena.saeulen:
				for ab in [0.3, 4.0, 8.0]:
					for w in 12:
						var o: Vector3 = s[0] + Vector3(sin(TAU * w / 12.0), 0, cos(TAU * w / 12.0)) * (s[1] + k.spieler.halbbreit + ab); if Vector2(o.x, o.z).length() > Arena.INNEN - 1.5: continue
						for g in 12:
							k.gier = TAU * g / 12.0; k.spieler.global_position = o; k.gegner.global_position = o + Vector3(-sin(k.gier), 0, -cos(k.gier)) * 16.0
							for ni in [-0.35, -0.1]:
								k.nick = ni; var a := _saeulendeckung(k); A.append(a); var v := _saeulevormech(k); V.append(v)
								if v > wv[0]: wv = [v, "%s Gegner %d Ort %s Blick %.2f/%.2f" % [bn, nr + 1, o.snappedf(0.1), k.gier, ni]]
								if a > wo[0]: wo = [a, "%s Gegner %d Ort %s Blick %.2f/%.2f" % [bn, nr + 1, o.snappedf(0.1), k.gier, ni]]
			k.free()
	A.sort(); V.sort(); return [A, wo[1], V, wv[1]]
func p_saeulen() -> void:
	for alt in [false, true]:
		Arena.blass = not alt; var e := _saeulenlagen(); var A: Array = e[0]; var V: Array = e[2]; var n := A.size(); var a := A.filter(func(x): return x > DECKT).size(); var v := V.filter(func(x): return x > VOR).size(); var k := _fundlage(); var fund := _saeulevormech(k); k.free()
		var t := "%d Lagen: naeher als 8 m ueber %.0f %% des Bildes %d, groesster Anteil %.1f %% (%s); undurchsichtig vor dem Mech %d, dichteste %.2f; Fundlage %.2f" % [n, DECKT * 100, a, A[-1] * 100, e[1], v, V[-1], fund]
		if alt: sagt("  Gegenprobe: Stand Testprogramm 2b faellt auf", a > 0 and v > 0 and fund > VOR, t)
		else: sagt("Keine Saeule verdeckt den eigenen Mech oder das Bild", a == 0 and v == 0 and fund > 0.0 and fund <= VOR and n > 10000, t)
	Arena.blass = true
# saeulenbild <ordner>: dieselben Lagen mit der Saeule wie in Testprogramm 2b (alt) und jetzt (neu)
func saeulenbild(a: PackedStringArray) -> void:
	for q in [["scout", BAUTEN.scout2, 6, Vector3(-12, 0, 14), 2.62, -0.1], ["phantom", BAUTEN.phantom, 1, Vector3(-12, 0, 0.8), 2.09, -0.3]]:
		var k := Kampf.new(); m.add_child(k); k.bauen(m.mat, m.klang, q[1], q[2]); m.kampf = k; m.anzeige(k); k.set_process(false); k.phase = "kampf"; k.eingabe = func(_dt): return {lauf = Vector3.ZERO}; k.ki.d = k.ki.d.duplicate(); k.ki.d.pause = 999.0; k.ki.d.feuer = 0.0; k.ki.t = 999.0; k.uhr = 5.0
		k.spieler.global_position = q[3]; k.gier = q[4]; k.nick = q[5]; k.gegner.global_position = q[3] + Vector3(-sin(k.gier), 0, -cos(k.gier)) * 16.0 + Vector3(cos(k.gier), 0, -sin(k.gier)) * 3.0
		var og := k.gegner.global_position; for i in 90: k.takt(1.0 / 60.0); k.spieler.global_position = q[3]; k.gegner.global_position = og; k.gier = q[4]; k.nick = q[5]; k.eff.l.clear()
		for neu in [false, true]:
			Arena.blass = neu
			for i in 40: k.uhr += 1.0 / 60.0; k.bild(); k.eff.l.clear(); await get_tree().process_frame
			await RenderingServer.frame_post_draw; get_viewport().get_texture().get_image().save_png("%s/%s_%s.png" % [a[1], q[0], "neu" if neu else "alt"]); print("BILD %s neu=%s deckt %.3f vor %.2f Kamera %s" % [q[0], neu, _saeulendeckung(k), _saeulevormech(k), k._kamlage().origin])
		k.queue_free(); await get_tree().process_frame
	get_tree().quit()
# genau die Lage aus dem Fund: Viper gegen Sandnatter, Sekunde 4
func _fundlage() -> Kampf:
	var k := _kampf(BAUTEN.viper, 3); k.phase = "kampf"; k.spieler.global_position = Vector3(4.288, 0, -2.906); k.gegner.global_position = Vector3(-7.534, 0, -22.069); k.gier = 0.552; k.nick = -0.092; return k
func p_sichtalt() -> void:
	Kampf.kam = Kampf.KAM_ALT; Kampf.ineinander = true; _sichtsagt("  Gegenprobe: Kamera aus Testprogramm 1 faellt auf", _sichtlauf(["scout2", "bastion3", "titan2"]), false); Kampf.kam = Kampf.KAM.duplicate(); Kampf.ineinander = false
func sichttest(a: PackedStringArray) -> void:      # sichttest <bauten> [wert=zahl ...]   Kamera ausmessen
	if OS.has_environment("KAMERA"): Arena.kamera = float(OS.get_environment("KAMERA"))
	for q in a.slice(2): if q.contains("="): Kampf.kam[q.split("=")[0]] = float(q.split("=")[1])
	var e := _sichtlauf(a[1].split(","), 45.0, 0.35 if a.has("irre") else 0.0); var A: Array = e[0]; var F: Array = e[1]
	(e[6][3] as Array).sort(); print("EIGEN ", e[6].slice(0, 3), " BANDE ", e[6].slice(4, 7), " ALLE ", e[6].slice(7, 10), " HOCH %.0f %.0f" % [e[6][3][e[6][3].size() / 2], e[6][3][e[6][3].size() * 95 / 100]] if e[6][3].size() else ""); print("SICHT %s n %d min %.2f 1%% %.2f 5%% %.2f 20%% %.2f Mitte %.2f | unter 0.5: %d, unter 0.7: %d | Fuellung Mitte %.2f 95%% %.2f max %.2f | %s boden %d | Blick nach unten 5%% %.2f 20%% %.2f Mitte %.2f | Anzeige verdeckt Mitte %.2f 95%% %.2f" % [" ".join(a.slice(2)), A.size(), A[0], A[A.size() / 100], A[A.size() / 20], A[A.size() / 5], A[A.size() / 2], A.filter(func(x): return x < 0.5).size(), A.filter(func(x): return x < 0.7).size(), F[F.size() / 2], F[F.size() * 95 / 100], F[-1], e[2], e[3], e[4][e[4].size() / 20], e[4][e[4].size() / 5], e[4][e[4].size() / 2], e[5][e[5].size() / 2], e[5][e[5].size() * 95 / 100]]); get_tree().quit()
# 8  Echte Tasten, Maus und Controller laufen durch das ganze Spiel
func _geraete() -> Array: return [2, 3] if m.wirt.Finger() else [0, 1]      # mit --touch: Finger und Controller am Tablet
# Finger auf dem Bildschirm (ARK-86a): echte Beruehrungen, Orte aus der Anzeige des Kampfs
func _tipp(nr: int, ort: Vector2, an: bool) -> void:
	var e := InputEventScreenTouch.new(); e.index = nr; e.pressed = an; e.position = get_tree().root.get_final_transform() * ort; Input.parse_input_event(e)
func _zug(nr: int, ort: Vector2, weg := Vector2.ONE) -> void:
	var e := InputEventScreenDrag.new(); e.index = nr; e.position = get_tree().root.get_final_transform() * ort; e.relative = get_tree().root.get_final_transform().basis_xform(weg); Input.parse_input_event(e)
var _fasst := {}
func _stick(rechts: bool, v: Vector2) -> void:      # v: x nach rechts, y nach unten, Laenge bis 1; Null laesst los
	var nr := 1 if rechts else 0; var g: Vector2 = m.kampf.hud.size; var o := Vector2(g.x - 520 if rechts else 240.0, g.y - 230)
	if v == Vector2.ZERO:
		if _fasst.has(nr): _fasst.erase(nr); _tipp(nr, o, false)
		return
	if not _fasst.has(nr): _fasst[nr] = true; _tipp(nr, o, true)
	_zug(nr, o + v * 140.0)
func _taste(n: String) -> Vector2:
	for q in m.kampf.hud.tasten(): if q[0] == n: return q[2]
	return Vector2(-999, -999)
func _druck(e: Variant, an: bool) -> void:
	if e is String:      # Finger
		if e == "vor": _stick(false, Vector2(0, -1.0) if an else Vector2.ZERO)
		elif e == "blick_rechts": _stick(true, Vector2(1.0, 0) if an else Vector2.ZERO)
		else: _tipp(5, _taste(e), an)
		return
	e = e.duplicate(); e.device = 0
	if e is InputEventJoypadMotion: e.axis_value = e.axis_value if an else 0.0
	else: e.pressed = an
	Input.parse_input_event(e)
func _warte(n: int) -> void:
	for i in n: await get_tree().process_frame
# Aufgabe des Mech-Spiels zur Aktion der Grundlage (Gehen mit dem Controller ueber den Stick, Blick ueber das Ziel)
func _akt(n: String, controller: bool) -> String:
	var g := {vor = "geh_vor", zurueck = "geh_zurueck", links = "geh_links", rechts = "geh_rechts"}
	if g.has(n): return ("stick_" if controller else "") + g[n]
	if n.begins_with("blick_"): return "arkade_ziel_" + {links = "links", rechts = "rechts", hoch = "hoch", runter = "runter"}[n.trim_prefix("blick_")]
	return m.aktion(n)
# N1 (MX-W20, ARK-80): ein ausgeschalteter, noch angemeldeter Controller (Xbox Elite Series 2) meldet stehende Achsen. 60 s Kampf ohne Eingabe und
# danach 2 s Taste W: Blick, Ort und Schuesse muessen genau so sein wie ohne Geisterachse. Gegenprobe: dieselbe Achse als echte Bewegung wirkt.
const GEIST := [[JOY_AXIS_RIGHT_X, 0.35], [JOY_AXIS_RIGHT_Y, -0.25], [JOY_AXIS_LEFT_X, 0.5], [JOY_AXIS_LEFT_Y, 0.3], [JOY_AXIS_TRIGGER_RIGHT, 0.6], [JOY_AXIS_TRIGGER_LEFT, 1.0]]
func _geist_lauf(geist: bool, echt := false) -> Array:      # [Blick, Ort, Schuesse] nach 60 s ohne Eingabe und 2 s W
	seed(11); m.stand.d.bau = BAUTEN.scout2.duplicate(); m.kaempfen(0); await _warte(6); var k: Kampf = m.kampf; var sp := k.spieler; k.phase = "kampf"; m.menue = null
	k.gegner.global_position = Vector3(25, 0, -20); k.ki.d = k.ki.d.duplicate(); k.ki.d.pause = 999.0; k.ki.t = 999.0; k.ki.d.feuer = 0.0
	k.set_process(false); var g0 := k.gier; var p0 := sp.global_position; var s0 := sp.gefeuert
	for t in 62 * 60:
		if geist and t % 60 == 0:      # das Geraet meldet seine stehenden Achsen immer wieder (Funkempfaenger)
			for q in GEIST:
				var e := InputEventJoypadMotion.new(); e.device = 0; e.axis = q[0]; e.axis_value = q[1] * (1.0 if not echt else (0.0 if t == 0 else 1.0 + 0.5 * sin(t))); Input.parse_input_event(e)
		if t == 60 * 60: var w := InputEventKey.new(); w.keycode = KEY_W; w.physical_keycode = KEY_W; w.pressed = true; Input.parse_input_event(w)
		k.eingabe = m.eingabe; k.takt(1.0 / 60.0); k.eff.l.clear()
		if t % 30 == 0: await get_tree().process_frame
	var w := InputEventKey.new(); w.keycode = KEY_W; w.physical_keycode = KEY_W; w.pressed = false; Input.parse_input_event(w)
	for q in GEIST: var e := InputEventJoypadMotion.new(); e.device = 0; e.axis = q[0]; e.axis_value = 0.0; Input.parse_input_event(e)
	var r := [snappedf(angle_difference(g0, k.gier), 0.001), sp.global_position - p0, sp.gefeuert - s0]; m.werkstatt(); await _warte(4); return r
# Pausetafel mit Geisterachse: Fokus und Lautstaerkeregler duerfen sich nicht bewegen (Fund N4: die stehende Achse schob den Regler auf fast 0, das wurde gespeichert und das Spiel blieb stumm)
func _geist_regler(geist: bool, echt := false) -> Array:
	var vor: float = m.stand.d.optionen.laut; m.pausieren(); await _warte(5); var f0 := get_viewport().gui_get_focus_owner(); var x := PackedStringArray()
	for t in 400:
		if geist:
			for q in [[JOY_AXIS_LEFT_Y, 0.55 if not echt or t > 2 else 0.0], [JOY_AXIS_LEFT_X, -0.62 if t % 30 > 3 else (-0.40 if not echt else 0.0)]]:
				var e := InputEventJoypadMotion.new(); e.device = 0; e.axis = q[0]; e.axis_value = q[1]; Input.parse_input_event(e)
		await get_tree().process_frame
	var gleich := get_viewport().gui_get_focus_owner() == f0; var r := [m.stand.d.optionen.laut - vor, gleich]
	for a in [JOY_AXIS_LEFT_X, JOY_AXIS_LEFT_Y]: var e := InputEventJoypadMotion.new(); e.device = 0; e.axis = a; e.axis_value = 0.0; Input.parse_input_event(e)
	m.stand.d.optionen.laut = vor; m.weiter(); await _warte(3); return r
# N4 Klang: Musik und Geraeusche kommen wirklich am Tonkanal der Grundlage an, im Hangar und im Kampf
func _pegel(sek: float, tut := Callable()) -> Array:      # [Spitze dB, Mittel dB] der naechsten Sekunden (echte Zeit)
	var bus := AudioServer.get_bus_index("Arkade"); if bus < 0: return [-200.0, -200.0]
	var auf := AudioEffectRecord.new(); AudioServer.add_bus_effect(bus, auf); auf.set_recording_active(true); var t0 := Time.get_ticks_msec()
	while Time.get_ticks_msec() - t0 < sek * 1000.0:
		if tut.is_valid(): tut.call()
		await get_tree().process_frame; OS.delay_msec(4)
	var w := auf.get_recording(); auf.set_recording_active(false); AudioServer.remove_bus_effect(bus, AudioServer.get_bus_effect_count(bus) - 1)
	if w == null: return [-200.0, -200.0]
	var sp := 0.0; var su := 0.0; var d := w.data; var n := d.size() / 2      # einmal holen: w.data kopiert bei jedem Zugriff die ganze Aufnahme
	for i in n: var q := d.decode_s16(i * 2) / 32768.0; sp = maxf(sp, absf(q)); su += q * q
	return [linear_to_db(maxf(sp, 1e-9)), linear_to_db(maxf(sqrt(su / maxi(n, 1)), 1e-9))]
func p_klang() -> void:
	m.werkstatt(); await _warte(5); await _pegel(6.0); var h: Array = await _pegel(3.0)      # Musik blendet ein, die Grundlage hebt den Pegel nach 5 s an
	sagt("Im Hangar spielt Musik", h[0] > -30.0 and h[1] > -42.0, "Spitze %.1f dB, Mittel %.1f dB" % h)
	m.stand.d.bau = BAUTEN.scout2.duplicate(); m.kaempfen(0); await _warte(6); var k: Kampf = m.kampf; m.menue = null; k.phase = "kampf"; k.set_process(false)
	var schuss := func(): k.eingabe = func(_dt): return {gier = 0.0, nick = 0.0, lauf = Vector3.ZERO, feuer = true, feuer2 = true, schild = false, stoss = false, einheit = false, sicht = false, wechsel = false}; k.takt(1.0 / 60.0)
	var ka: Array = await _pegel(4.0, schuss); sagt("Im Kampf sind Schuesse und Musik zu hoeren", ka[0] > -20.0 and ka[1] > -34.0, "Spitze %.1f dB, Mittel %.1f dB" % ka)
	m.klang.stumm = true; m.klang.musik.stop(); for a in m.klang.frei: a.stop()
	await _pegel(1.0); var st: Array = await _pegel(2.0); sagt("  Gegenprobe: ohne Klang faellt die Pruefung durch", st[0] < -60.0, "Spitze %.1f dB" % st[0])
	m.klang.stumm = false; m.klang.lautstaerke(0.05); m.klang.musik_an("musik_kampf", MUSIK_DB); await _pegel(3.0); var le: Array = await _pegel(2.0); m.klang.lautstaerke(0.8)
	sagt("  Gegenprobe: Regler auf 5 %, so wie ihn die Geisterachse in TP1d hinterliess, faellt durch", le[1] < -42.0, "Mittel %.1f dB" % le[1])
const MUSIK_DB := -9.0
func p_geister() -> void:
	# Geraet 0 gilt als echtes Gamepad (Xbox Elite 2, ausgeschaltet, aber angemeldet): die Achsen stehen schon beim ersten Ereignis ausserhalb der Ruhe
	m.wirt.GamepadProbe(true, false); var ruhig: Array = await _geist_lauf(false); m.wirt.GamepadProbe(true, false); var geist: Array = await _geist_lauf(true)
	sagt("Geisterachse 60 s: Blick, Weg und Schuesse wie ohne Geraet, Taste W wirkt", absf(geist[0] - ruhig[0]) < 0.01 and geist[1].distance_to(ruhig[1]) < 0.05 and geist[2] == ruhig[2] and ruhig[1].length() > 1.0, "Blick %+.2f rad, Weg %.2f m daneben, Schuesse %d statt %d" % [geist[0] - ruhig[0], geist[1].distance_to(ruhig[1]), geist[2], ruhig[2]])
	m.wirt.GamepadProbe(true, true); var alt: Array = await _geist_lauf(true)
	sagt("  Gegenprobe: mit der alten Eingabe dreht der Mech von selbst und schiesst", absf(alt[0] - ruhig[0]) > 0.5 and alt[2] > 0, "Blick %+.2f rad, Weg %.2f m daneben, Schuesse %d" % [alt[0] - ruhig[0], alt[1].distance_to(ruhig[1]), alt[2]])
	m.wirt.GamepadProbe(true, false); var echt: Array = await _geist_lauf(true, true)
	sagt("  Gegenprobe: bewegt sich die Achse wirklich, dreht der Mech", absf(echt[0] - ruhig[0]) > 0.5, "Blick %+.2f rad" % (echt[0] - ruhig[0]))
	m.wirt.GamepadProbe(true, false); var rg: Array = await _geist_regler(true); sagt("Geisterachse in der Pause: Lautstaerke und Auswahl bleiben stehen", absf(rg[0]) < 0.001 and rg[1], "Lautstaerke %+.2f, Auswahl %s" % [rg[0], "gleich" if rg[1] else "gewandert"])
	m.wirt.GamepadProbe(true, true); var ra: Array = await _geist_regler(true); sagt("  Gegenprobe: mit der alten Eingabe wandert die Lautstaerke gegen 0", ra[0] < -0.3, "Lautstaerke %+.2f" % ra[0])
	m.wirt.GamepadProbe(true, false); var re: Array = await _geist_regler(true, true); sagt("  Gegenprobe: ein bewegter Stick stellt die Lautstaerke", absf(re[0]) > 0.05, "Lautstaerke %+.2f" % re[0])
	m.wirt.GamepadProbe(true, false); var ha := await _geist_halten(); sagt("Maustaste gehalten, der stehende Abzug meldet sich: schiesst weiter, nach dem Loslassen nichts mehr", ha[0] > 3 and ha[1] == 0, "%d und %d Schuesse" % ha)
	m.wirt.GamepadProbe(true, true); ha = await _geist_halten(); sagt("  Gegenprobe: mit der alten Eingabe schiesst der stehende Abzug nach dem Loslassen weiter", ha[1] > 0, "%d und %d Schuesse" % ha)
	m.wirt.GamepadProbe(false, false)
func _geist_halten() -> Array:      # [Schuesse, waehrend die Maus haelt und der stehende Abzug meldet, Schuesse nach dem Loslassen]
	m.stand.d.bau = BAUTEN.scout2.duplicate(); m.kaempfen(0); await _warte(6); var k: Kampf = m.kampf; var sp := k.spieler; k.phase = "kampf"; m.menue = null
	k.gegner.global_position = Vector3(25, 0, -20); k.ki.d = k.ki.d.duplicate(); k.ki.d.pause = 999.0; k.ki.t = 999.0; k.ki.d.feuer = 0.0
	var maus := func(an: bool): var e := InputEventMouseButton.new(); e.button_index = MOUSE_BUTTON_LEFT; e.pressed = an; e.button_mask = 1 if an else 0; Input.parse_input_event(e)
	_achse(JOY_AXIS_TRIGGER_RIGHT, 0.6); await _warte(3); maus.call(true); await _warte(20); _achse(JOY_AXIS_TRIGGER_RIGHT, 0.6); await _warte(6)
	var n := sp.gefeuert; for i in 90: sp.hitze = 0.0; await _warte(1)
	var r := [sp.gefeuert - n]; _achse(JOY_AXIS_TRIGGER_RIGHT, 0.6); await _warte(6); maus.call(false); await _warte(30); n = sp.gefeuert
	for i in 60: sp.hitze = 0.0; await _warte(1)
	r.append(sp.gefeuert - n); _achse(JOY_AXIS_TRIGGER_RIGHT, 0.0); m.werkstatt(); await _warte(4); return r
func p_abbruch() -> void:      # MX-W22: ein abgebrochener Kampf zaehlt zur Zeit des naechsten Sieges
	for zaehlt in [true, false]:
		m.kaempfen(0); await _warte(6); m.kampf.zeit = 12.0; if not zaehlt: m.kampf_offen = false
		m.werkstatt(); await _warte(3); var r: Dictionary = m.wirt.Ergebnis(0, 20.0, true, "")
		if zaehlt: sagt("Abgebrochener Kampf zaehlt als Fehlversuch", absf(r.zeit - 32.0) < 0.1, "%.1f s" % r.zeit)
		else: sagt("  Gegenprobe: ohne die Meldung fehlt seine Zeit", absf(r.zeit - 20.0) < 0.1, "%.1f s" % r.zeit)
func p_eingabe() -> void:
	m.stand.d.bau = BAUTEN.real2.merged({arm0 = "schild", schulter1 = "raketen"}, true); m.kaempfen(0); await _warte(6); var k: Kampf = m.kampf; var sp := k.spieler; k.phase = "kampf"; m.menue = null
	k.gegner.global_position = Vector3(25, 0, -20); k.ki.d = k.ki.d.duplicate(); k.ki.d.pause = 999.0; k.ki.t = 999.0; k.ki.d.feuer = 0.0
	for geraet in _geraete():
		var E := func(n: String) -> Variant:
			if geraet == 2: return n
			for e in InputMap.action_get_events(_akt(n, geraet % 2 == 1)): if (e is InputEventJoypadButton or e is InputEventJoypadMotion) == (geraet % 2 == 1): return e
			return null
		var na: String = ["Maus und Tasten", "Controller", "Finger", "Controller am Tablet, unbekanntes Modell"][geraet]; var p0 := sp.global_position
		if geraet % 2 == 1:      # ein echter Controller meldet seine Achsen in der Ruhe, bevor sie jemand bewegt (ARK-80)
			if geraet == 1: m.wirt.GamepadProbe(true, false)
			else: m.wirt.TabletProbe(true)
			for q in 6: var e := InputEventJoypadMotion.new(); e.device = 0; e.axis = q; e.axis_value = 0.0; Input.parse_input_event(e)
			await _warte(2)
		_druck(E.call("vor"), true); await _warte(40); _druck(E.call("vor"), false); sagt(na + ": Laufen", sp.global_position.distance_to(p0) > 1.0, "%.1f m" % sp.global_position.distance_to(p0))
		var g0 := k.gier
		if geraet == 0: Input.mouse_mode = Input.MOUSE_MODE_CAPTURED; m.maus += Vector2(200, 0)
		else: _druck(E.call("blick_rechts"), true)
		await _warte(6); if geraet: _druck(E.call("blick_rechts"), false)
		sagt(na + ": Blick nach rechts", k.gier < g0 - 0.05); await _warte(60); sp.hitze = 0.0
		var s0 := sp.gefeuert; _druck(E.call("feuer"), true); await _warte(90); _druck(E.call("feuer"), false); sagt(na + ": Armwaffe", sp.gefeuert > s0); sp.hitze = 0.0
		var sw := sp.schulterwahl; _druck(E.call("wechsel"), true); await _warte(2); _druck(E.call("wechsel"), false); await _warte(2); sagt(na + ": Schulter wechseln", sp.schulterwahl != sw)
		s0 = sp.gefeuert; _druck(E.call("feuer2"), true); await _warte(60); _druck(E.call("feuer2"), false); sagt(na + ": Schulterwaffe", sp.gefeuert > s0); await _warte(3)
		_druck(E.call("schild"), true); await _warte(3); sagt(na + ": Frontschild", sp.schild_an); _druck(E.call("schild"), false); await _warte(3); sagt(na + ": Frontschild weg", not sp.schild_an)
		var st := sp.stoss_vorrat; _druck(E.call("stoss"), true); await _warte(2); sagt(na + ": Ausweichen", sp.stoss > 0.0 and sp.stoss_vorrat == st - 1); _druck(E.call("stoss"), false); await _warte(130)
		var inn := k.innen; _druck(E.call("sicht"), true); await _warte(3); _druck(E.call("sicht"), false); await _warte(2); sagt(na + ": Sicht wechselt genau einmal", k.innen != inn)
		sp.einheit = 100.0; _druck(E.call("einheit"), true); await _warte(3); _druck(E.call("einheit"), false); sagt(na + ": Einheit", sp.einheit_an > 0.0); sp.einheit_an = 0.0
		_druck(E.call("pause"), true); await _warte(3); _druck(E.call("pause"), false); await _warte(3); var z0 := k.zeit; await _warte(10); sagt(na + ": Pause haelt an", get_tree().paused and k.zeit == z0)
		if geraet == 2: await _nimm("Weiter")      # in der Pause sind die Knoepfe des Kampfs weg, der Finger nimmt "Weiter" auf der Tafel
		else: _druck(E.call("pause"), true); await _warte(3); _druck(E.call("pause"), false)
		await _warte(5); sagt(na + ": Pause endet", not get_tree().paused and k.zeit > z0)
	k.gegner.zonen.rumpf[0] = 1.0; k._trifft(k.gegner, "rumpf", 9.0, Vector3.ZERO, Vector3.FORWARD, sp, "kanone"); var t := 0.0
	while (m.menue == null or m.menue.name != "Ergebnis") and t < 30.0: t += 0.016; await get_tree().process_frame
	sagt("Ergebnistafel kommt", m.menue != null and m.menue.name == "Ergebnis"); await _warte(70); var a := InputEventAction.new(); a.action = "ui_accept"; a.pressed = true; Input.parse_input_event(a); await _warte(2); a = a.duplicate(); a.pressed = false; Input.parse_input_event(a); await _warte(8); sagt("Zurueck in die Werkstatt", m.hangar != null and m.kampf == null)
# Controller so gut wie die Maus (ARK-86): rechter Stick zielt in 8 Richtungen rundum, waehrend der linke laeuft; rechter Trigger trifft den Gegner dort, der Schuss kommt aus der Muendung
func _achse(a: int, w: float) -> void: var e := InputEventJoypadMotion.new(); e.device = 0; e.axis = a; e.axis_value = w; Input.parse_input_event(e)
var _mit_finger := false
func _lenken(links: Vector2, rechts: Vector2, feuer: bool) -> void:
	if not _mit_finger:
		_achse(JOY_AXIS_RIGHT_X, rechts.x); _achse(JOY_AXIS_RIGHT_Y, rechts.y); _achse(JOY_AXIS_LEFT_X, links.x); _achse(JOY_AXIS_TRIGGER_RIGHT, 1.0 if feuer else 0.0); return
	_stick(false, links); _stick(true, rechts)
	if feuer != _fasst.has(2): _tipp(2, _taste("feuer"), feuer); if feuer: _fasst[2] = true
	if not feuer: _fasst.erase(2)
func _zielrunde(rechts: bool) -> Array:      # [getroffene Richtungen, groesster Abstand Schussanfang zur Muendung, gelaufen]
	var k: Kampf = m.kampf; var sp := k.spieler; var g := k.gegner; var treffer := []; var weit := 0.0; var weg := 0.0
	for r in 8:
		sp.global_position = Vector3.ZERO; sp.hitze = 0.0; k.nick = -0.1; k.gier = 0.0; var w := TAU * r / 8.0; var ort := Vector3(-sin(w), 0, -cos(w)) * 14.0; g.global_position = ort; g.v = Vector3.ZERO; g.zonen.rumpf[0] = g.zonen.rumpf[1]; var tr := false; var hp: float = g.huelle + g.schild; var p0 := sp.global_position
		for z in g.zonen: hp += g.zonen[z][0]
		for i in 220:
			g.global_position = ort      # der Gegner steht, der Spieler laeuft
			var l := (k._zonenmitte(g, "rumpf") - k._kamlage().origin).normalized(); var dg := angle_difference(k.gier, atan2(-l.x, -l.z)); var dn := asin(clampf(l.y, -1.0, 1.0)) - k.nick
			var st := Vector2.ZERO
			if rechts: st = Vector2(-dg, -dn) * 4.0; st = st.limit_length(1.0) if st.length() > 1.0 else st.normalized() * sqrt(st.length())      # wie eine Hand: weit weg voll, nah dran fein
			_lenken(Vector2(0.8 if i % 60 < 30 else -0.8, 0), st, i > 40); var n0 := k.geschosse.size(); await _warte(1); weg = maxf(weg, sp.global_position.distance_to(p0))
			if k.geschosse.size() > n0: weit = maxf(weit, minf((k.geschosse[-1].o as Vector3).distance_to(sp.muendung("arm1")), (k.geschosse[-1].o as Vector3).distance_to(sp.muendung("arm0"))))
			var h: float = g.huelle + g.schild
			for z in g.zonen: h += g.zonen[z][0]
			if h < hp - 0.01: tr = true; break
		_lenken(Vector2.ZERO, Vector2.ZERO, false)
		await _warte(30); if tr: treffer.append(r)
	return [treffer, weit, weg]
func p_zielstick() -> void:
	m.stand.d.bau = BAUTEN.titan1.merged({schulter0 = "", schulter1 = ""}, true); m.kaempfen(0); await _warte(6); var k: Kampf = m.kampf; k.phase = "kampf"; m.menue = null; k.ki.d = k.ki.d.duplicate(); k.ki.d.pause = 999.0; k.ki.t = 999.0; k.ki.d.feuer = 0.0
	m.wirt.GamepadProbe(true, false)
	for q in 6: _achse(q, 0.0)
	await _warte(2); var a := await _zielrunde(true); sagt("Controller: rechter Stick zielt in alle 8 Richtungen, Trigger trifft", a[0].size() == 8, "getroffen %s" % [a[0]]); sagt("Controller: Schuss kommt aus der Muendung", a[1] < 3.5, "%.2f m nach einem Bild Flug" % a[1]); sagt("Controller: laeuft dabei mit dem linken Stick", a[2] > 1.0, "%.1f m" % a[2])
	var b := await _zielrunde(false); sagt("  Gegenprobe: nur mit dem linken Stick trifft man nicht rundum", b[0].size() < 4, "getroffen %s" % [b[0]])
	for q in [-1.0, 1.0]:
		_achse(JOY_AXIS_RIGHT_Y, q); await _warte(120); _achse(JOY_AXIS_RIGHT_Y, 0.0); var mit := k.nick; await _warte(2); m.maus = Vector2(0, 4000.0 * q); await _warte(2); sagt("Controller: Blick ganz nach %s so weit wie mit der Maus" % ("oben" if q < 0.0 else "unten"), is_equal_approx(mit, k.nick), "%.2f und %.2f" % [mit, k.nick])
# Einmal durchs ganze Spiel ohne Maus: Starttafel, Werkstatt, Teil einbauen, Mech drehen, Gegner, Kampf, Pause (ARK-86a); mit --touch per Finger, sonst mit dem Controller
func _hin(b: Control, a := true) -> bool:      # kuerzester Weg mit dem Steuerkreuz zum Knopf suchen, dann wirklich druecken, am Ende A
	var kreuz := {SIDE_RIGHT: JOY_BUTTON_DPAD_RIGHT, SIDE_LEFT: JOY_BUTTON_DPAD_LEFT, SIDE_BOTTOM: JOY_BUTTON_DPAD_DOWN, SIDE_TOP: JOY_BUTTON_DPAD_UP}
	var druck := func(t: int) -> void: _pad(t, true); await _warte(2); _pad(t, false); await _warte(2)
	if get_viewport().gui_get_focus_owner() == null: await druck.call(JOY_BUTTON_DPAD_DOWN)
	var f := get_viewport().gui_get_focus_owner(); if f == null: return false
	var weg := {f: []}; var offen: Array = [f]
	while not offen.is_empty() and not weg.has(b):
		var c: Control = offen.pop_front()
		for s in kreuz:
			if c is Slider and s in [SIDE_LEFT, SIDE_RIGHT]: continue      # dort stellt links und rechts den Regler
			var n := c.find_valid_focus_neighbor(s)
			if n and not weg.has(n): weg[n] = weg[c] + [kreuz[s]]; offen.append(n)
	if not weg.has(b): return false
	for t in weg[b]: await druck.call(t)
	if get_viewport().gui_get_focus_owner() != b: return false
	if a: await druck.call(JOY_BUTTON_A); await _warte(2)
	return true
func _pad(t: int, an: bool) -> void: var e := InputEventJoypadButton.new(); e.device = 0; e.button_index = t; e.pressed = an; Input.parse_input_event(e)
func _nimm(text: String) -> bool:
	for b in get_tree().root.find_children("*", "BaseButton", true, false):
		if b.is_visible_in_tree() and (b.name == text or str(b.get("text")).strip_edges().begins_with(text)):
			if not m.wirt.Finger(): return await _hin(b)
			return await _finger_auf(b)
	return false
func film(a: PackedStringArray) -> void: var f = load("res://arkade/arkade_mechs/film.gd").new(self); add_child(f); await f.drehen(a)
# Jeder Knopf in jedem Zustand (MX-W26), siehe knopfprobe.gd
func _knopfsagt(was: String, tut: Callable) -> void:
	var k = load("res://arkade/arkade_mechs/knopfprobe.gd").new(self); add_child(k); await k.beginnen(); await tut.call(k); var n := 0
	for q in k.gedrueckt.values(): n += q
	sagt("%s, %s: jeder Knopf in jedem Zustand" % [was, k.geraet], k.fehler.is_empty() and n > 0, "%d Drucke %s%s%s" % [n, k.gedrueckt, " Teile " + str(k.klassen) if not k.klassen.is_empty() else "", "" if k.fehler.is_empty() else "\n    " + "\n    ".join(k.fehler.slice(0, 12)) + "\n    zusammen %d" % k.fehler.size()])
func p_knopfwerkstatt() -> void: var pl: Array = Array(OS.get_environment("PLATZ").split(",")) if OS.has_environment("PLATZ") else Daten.PLAETZE; var bau := OS.get_environment("BAU"); await _knopfsagt("Werkstatt %s, %s" % [bau if bau else "Startmech", "alle Plaetze" if pl.size() == Daten.PLAETZE.size() else ",".join(pl)], func(k): await k.werkstatt(pl, bau))
func p_knopfarena() -> void: await _knopfsagt("Arena-Tafel und Bestenliste", func(k): await k.arena())
func p_knopfkaempfe() -> void: await _knopfsagt("Kaempfen und Pause bei jedem Gegner", func(k): await k.kaempfe())
func p_knopftafeln() -> void: await _knopfsagt("Starttafel, Pause, Ergebnis", func(k): await k.starttafel(); await k.pause(false); await k.pause(true); await k.ergebnis())
func p_knopfkampf() -> void: await _knopfsagt("Kampf", func(k): await k.kampf())
func p_knopfende() -> void: await _knopfsagt("", func(k): await k.beenden(OS.has_environment("IMKAMPF")))
func knopfende(k: Node) -> void: sagt("Spiel beenden %s, %s" % ["im Kampf" if OS.has_environment("IMKAMPF") else "in der Werkstatt", k.geraet], m._endet and k.fehler.is_empty(), str(k.fehler)); print("PRUEFUNG knopfende: %d Fehler" % rot); get_tree().quit(1 if rot else 0)
func p_knopfgegen() -> void:
	var k = load("res://arkade/arkade_mechs/knopfprobe.gd").new(self); add_child(k); await k.beginnen()
	for q in await k.gegenprobe(): sagt("  Gegenprobe %s: %s faellt auf" % [k.geraet, q[0]], q[1], q[2])
func _dahinter(tafel: Control) -> int:      # von der Auswahl aus erreichbare Knoepfe, die nicht zur Tafel gehoeren
	var f := get_viewport().gui_get_focus_owner(); var da := {f: 1}; var offen: Array = [f]; var n := 0
	while not offen.is_empty():
		var c: Control = offen.pop_front()
		for s in 4: var w := c.find_valid_focus_neighbor(s); if w and not da.has(w): da[w] = 1; offen.append(w); n += int(not tafel.is_ancestor_of(w))
	return n
func p_weg() -> void:
	var f: bool = m.wirt.Finger(); var na := "Finger" if f else "Controller"
	if not f:
		m.wirt.GamepadProbe(true, false)
		for q in 6: _achse(q, 0.0)
	else: _tipp(9, Vector2(900, 500), true); _tipp(9, Vector2(900, 500), false)
	m.stand.d.kronen = 90000; m.stand.d.stahl = 900; m.stand.d.kupfer = 900; m.stand.d.bau = BAUTEN.start.duplicate(true); m.werkstatt(); m.start_tafel(); await _warte(8)
	var a := await _nimm("In die Werkstatt"); sagt(na + ": Starttafel zu", a and m.menue == null); var h: Hangar = m.hangar; await _warte(5)
	a = (await _finger_auf(h.knoepfe.arm0)) if f else (await _hin(h.knoepfe.arm0)); sagt(na + ": Platz am Mech gewaehlt", a and h.platz == "arm0", h.platz)
	a = await _nimm("k_kanone"); sagt(na + ": Teil gewaehlt", a and h.wahl == "kanone", h.wahl)
	a = await _nimm("Kaufen und einbauen"); if not a: a = await _nimm("Einbauen")
	sagt(na + ": Teil eingebaut", a and m.stand.d.bau.arm0 == "kanone", str(m.stand.d.bau.arm0))
	var d := h.dreh; await _drehen(f); sagt(na + ": Mech in der Werkstatt gedreht", absf(h.dreh - d) > 20.0, "%.0f Grad" % (h.dreh - d))
	a = await _nimm("Arena"); await _warte(3); sagt(na + ": Gegnerwahl offen", a and h.arena_tafel != null)
	if not f:
		sagt(na + ": Auswahl bleibt auf der Tafel, nichts dahinter", _dahinter(h.arena_tafel) == 0)
		for q in h.oben.get_children():      # Gegenprobe: beide Sperren auf (Fokus und Ausblenden)
			q.focus_behavior_recursive = Control.FOCUS_BEHAVIOR_INHERITED
			if q.has_meta("war_sichtbar"): q.visible = q.get_meta("war_sichtbar")
		sagt("  Gegenprobe: ohne die Sperre laeuft sie in die Werkstatt dahinter", _dahinter(h.arena_tafel) > 0)
		for q in h.oben.get_children():
			if q == h.arena_tafel: continue
			q.focus_behavior_recursive = Control.FOCUS_BEHAVIOR_DISABLED
			if q.has_meta("war_sichtbar"): q.visible = false
	a = await _nimm("Bestenliste"); var c := await _nimm("Gegner"); sagt(na + ": Bestenliste auf und zurueck", a and c, "%s %s, Auswahl %s" % [a, c, get_viewport().gui_get_focus_owner()])
	a = await _nimm("Kämpfen"); await _warte(8); sagt(na + ": Kampf beginnt", a and m.kampf != null and m.hangar == null)
	if m.kampf == null: return
	if f: _druck("pause", true); await _warte(3); _druck("pause", false)
	else: _pad(JOY_BUTTON_START, true); await _warte(3); _pad(JOY_BUTTON_START, false)
	await _warte(5); sagt(na + ": Pause", m.menue != null and m.menue.name == "Pause"); a = await _nimm("Kampf abbrechen"); await _warte(5); sagt(na + ": zurueck in die Werkstatt", a and m.hangar != null and m.kampf == null)
func _finger_auf(b: Control) -> bool: var o: Vector2 = b.get_global_transform_with_canvas() * (b.size * 0.5); _tipp(6, o, true); await _warte(3); _tipp(6, o, false); await _warte(3); return true
func _drehen(f: bool) -> void:
	if not f: _achse(JOY_AXIS_RIGHT_X, 1.0); await _warte(30); _achse(JOY_AXIS_RIGHT_X, 0.0); await _warte(3); return
	var o := Vector2(960, 520); _tipp(6, o, true); await _warte(2)
	for i in 20: _zug(6, o + Vector2(8 * i, 0), Vector2(8, 0)); await _warte(1)
	_tipp(6, o + Vector2(160, 0), false); await _warte(2)
# Dasselbe am Tablet (mit --touch): Finger auf den Sticks und Knoepfen, dann ein Controller, den Godot nicht beim Namen kennt (ARK-86a)
func p_tablet() -> void:
	if not m.wirt.Finger(): sagt("Tablet: braucht --touch (tablet@TOUCH=1)", false); return
	m.stand.d.bau = BAUTEN.titan2.merged({arm0 = "schild", schulter0 = "moerser"}, true); m.kaempfen(0); await _warte(6); var k: Kampf = m.kampf; k.phase = "kampf"; m.menue = null; k.ki.d = k.ki.d.duplicate(); k.ki.d.pause = 999.0; k.ki.t = 999.0; k.ki.d.feuer = 0.0
	_mit_finger = true; _tipp(9, Vector2(900, 500), true); _tipp(9, Vector2(900, 500), false); await _warte(3); var a := await _zielrunde(true)
	sagt("Finger: rechter Stick zielt in alle 8 Richtungen, Feuer trifft", a[0].size() == 8, "getroffen %s" % [a[0]]); sagt("Finger: laeuft dabei mit dem linken Stick", a[2] > 1.0, "%.1f m" % a[2])
	var f := _taste("feuer"); var g0 := k.gier; var n0 := k.spieler.gefeuert; k.spieler.hitze = 0.0; _tipp(3, f, true)
	for i in 30: _zug(3, f + Vector2(-i * 6, 0), Vector2(-6, 0)); await _warte(1)
	var g1 := k.gier; _tipp(3, f, false); await _warte(3); sagt("Finger: Feuer halten und ziehen schiesst und zielt zugleich", g1 > g0 + 0.2 and k.spieler.gefeuert > n0, "%.2f rad, %d Schuesse" % [g1 - g0, k.spieler.gefeuert - n0])
	var o: Array = k.hud.tasten(); var eng := INF; var raus := 0
	for i in o.size():
		for j in i: eng = minf(eng, (o[i][2] as Vector2).distance_to(o[j][2]) - o[i][3] - o[j][3])
		if not Rect2(Vector2.ZERO, k.hud.size).encloses(Rect2(o[i][2] - Vector2.ONE * o[i][3], Vector2.ONE * 2.0 * o[i][3])): raus += 1
	sagt("Finger: Knoepfe im Bild und ohne Ueberschneidung", eng >= 0.0 and raus == 0 and o.size() == 8, "%d Knoepfe, kleinster Abstand %.0f" % [o.size(), eng])
	m.wirt.TabletProbe(true); for q in 6: _achse(q, 0.0)      # zuletzt der Finger, dann der Controller mit einem einzigen Ausschlag: der gehaltene Stick bleibt gehalten (JR-30c)
	k.spieler.global_position = Vector3.ZERO; _stick(false, Vector2(0, -1)); await _warte(10); _stick(false, Vector2.ZERO); await _warte(40); _achse(JOY_AXIS_LEFT_Y, -1.0); await _warte(8)
	var v0 := k.spieler.global_position; await _warte(40); var lief := k.spieler.global_position.distance_to(v0); _achse(JOY_AXIS_LEFT_Y, 0.0); await _warte(40); v0 = k.spieler.global_position; await _warte(20)
	sagt("Wechsel vom Finger zum Controller: der gehaltene Stick laeuft weiter, losgelassen steht der Mech", lief > 1.0 and k.spieler.global_position.distance_to(v0) < 0.3, "%.1f m, danach %.2f m" % [lief, k.spieler.global_position.distance_to(v0)])
	for t in [true, false]:
		_mit_finger = false; m.wirt.TabletProbe(t)
		for q in 6: _achse(q, 0.0)
		await _warte(2); var b := await _zielrunde(true)
		if t: sagt("Controller am Tablet, unbekanntes Modell: zielt in alle 8 Richtungen", b[0].size() == 8, "getroffen %s" % [b[0]])
		else: sagt("  Gegenprobe: ohne die Android-Regel sind die Sticks tot", b[0].size() < 4 and b[2] < 0.5, "getroffen %s, gelaufen %.1f m" % [b[0], b[2]])
# arenabild <ordner> [gegner]   MX-W23: Arena aus 4 Blickwinkeln, vorher und nachher gleiche Orte (1 Ruecken an der Bande, 2 Ruecken am Tor, 3 Uebersicht, 4 Blick zur Bande)
func arenabild(a: PackedStringArray) -> void:
	DirAccess.make_dir_recursive_absolute(a[1]); var nr := int(a[2]) if a.size() > 2 else 0; m.stand.d.siege = nr; m.stand.d.bau = BAUTEN.viper.duplicate(); m.kaempfen(nr); await _warte(8); var k = m.kampf; if m.menue: m._zu()
	k.set_process(false); k.phase = "kampf"; k.ki.d = k.ki.d.duplicate(); k.ki.d.pause = 999.0; k.ki.t = 999.0; k.ki.d.feuer = 0.0
	for q in [[1, 90.0], [2, 180.0], [3, 0.0], [4, 0.0]]:
		var w: float = deg_to_rad(q[1]); var r := Vector3(sin(w), 0, -cos(w)); k.spieler.global_position = r * (31.0 if q[0] < 3 else 8.0); k.gegner.global_position = r * (17.0 if q[0] < 3 else -8.0); k.gier = PI - w if q[0] < 3 else 0.0; k.spieler.kurs = k.gier; k.spieler.rumpf = k.gier
		for j in 12:
			k.eingabe = func(_dt): return {gier = 0.0, nick = 0.0, lauf = Vector3.ZERO}
			k.nick = -0.12; k.takt(1.0 / 60.0); k.eff.l.clear(); k.bild()
			if q[0] == 3: k.cam.look_at_from_position(Vector3(-24, 24, 24), Vector3(6, 0, -8))
			if q[0] == 4: k.cam.look_at_from_position(Vector3(-6, 6.0, 12), Vector3(8, 4.0, -40))
			await get_tree().process_frame
		if q[0] < 3: await bild("%s/arena_%d_%d.png" % [a[1], nr, q[0]])
		else: await RenderingServer.frame_post_draw; get_viewport().get_texture().get_image().save_png("%s/arena_%d_%d.png" % [a[1], nr, q[0]]); print("BILD arena_%d_%d" % [nr, q[0]])
	get_tree().quit()
# licht <ordner>   N2 (MX-W20): Licht im Hangar und in der Arena aus 4 Blickwinkeln (Bilder vorher/nachher)
func licht(a: PackedStringArray) -> void:
	DirAccess.make_dir_recursive_absolute(a[1]); m.stand.d.bau = BAUTEN.scout2.duplicate(); m.werkstatt(); if m.menue: m._zu()
	var h = m.hangar; await _warte(20); h.oben.visible = false; await _warte(8); await RenderingServer.frame_post_draw; get_viewport().get_texture().get_image().save_png(a[1] + "/hangar_spiel.png")
	for i in 4:
		var w := TAU * i / 4.0 + 0.5; h.cam.h_offset = 0.0; h.cam.look_at_from_position(Vector3(sin(w) * 15.0, 4.5, cos(w) * 15.0), Vector3(0, 2.0, 0))
		for j in 8: await get_tree().process_frame
		await RenderingServer.frame_post_draw; get_viewport().get_texture().get_image().save_png("%s/hangar_%d.png" % [a[1], i]); print("BILD hangar_%d" % i)
	m.kaempfen(0); await _warte(8); var k = m.kampf; if m.menue: m._zu()
	k.set_process(false); k.phase = "kampf"; k.ki.d = k.ki.d.duplicate(); k.ki.d.pause = 999.0; k.ki.t = 999.0; k.ki.d.feuer = 0.0
	for i in 4:
		var w := TAU * i / 4.0 + 0.3
		for j in 8:
			k.eingabe = func(_dt): return {gier = 0.0, nick = 0.0, lauf = Vector3.ZERO}
			k.takt(1.0 / 60.0); k.bild(); k.cam.look_at_from_position(Vector3(sin(w) * 26.0, 7.0, cos(w) * 26.0), Vector3(0, 1.5, 0)); await get_tree().process_frame
		await RenderingServer.frame_post_draw; get_viewport().get_texture().get_image().save_png("%s/arena_%d.png" % [a[1], i]); print("BILD arena_%d" % i)
	get_tree().quit()
# N2: jede Potenz in den Shadern hat eine nie negative Basis. Die Bildpruefung ohne Grafikkarte sieht den Fehler nicht (lavapipe rechnet weiter), diese schon
func _potenzen(t: String) -> Array:
	var r := RegEx.create_from_string("pow\\((?!max\\(|abs\\(|clamp\\()[^,]*"); return r.search_all(t).map(func(x): return x.get_string())
func p_shader() -> void:
	var o := "res://arkade/arkade_mechs/s/"; var schlecht := []; var n := 0
	for f in DirAccess.get_files_at(o):
		if f.trim_suffix(".remap").ends_with(".gdshader"):
			n += 1; var c := (load(o + f.trim_suffix(".remap")) as Shader).code; c = RegEx.create_from_string("//[^\\n]*").sub(c, "", true)
			for q in _potenzen(c): schlecht.append(f + ": " + q)
	sagt("Shader: keine Potenz mit negativer Basis", schlecht.is_empty() and n >= 8, "%d Shader, offen %s" % [n, schlecht])
	sagt("  Gegenprobe: die Zeile aus TP1d faellt auf", _potenzen("e=q*pow(1.0-UV.y,1.6)*st;").size() == 1)
# lichtprobe <ordner> <hangar|arena> <name:wert=zahl:...> ...   mehrere Umgebungswerte in einem Lauf vergleichen (zum Einstellen)
func lichtprobe(a: PackedStringArray) -> void:
	DirAccess.make_dir_recursive_absolute(a[1]); m.stand.d.bau = BAUTEN.scout2.duplicate(); m.werkstatt(); if m.menue: m._zu()
	if a[2] == "arena": m.kaempfen(0)
	await _warte(12); if m.menue: m._zu()
	var en: Environment = m.kampf.arena.en if m.kampf else m.hangar.env
	if m.kampf: m.kampf.set_process(false); m.kampf.eingabe = func(_dt): return {gier = 0.0, nick = 0.0, lauf = Vector3.ZERO}
	else: m.hangar.oben.visible = false
	for v in a.slice(3):
		for q in v.split(":").slice(1):
			var w := q.split("="); en.set(w[0], Color.from_string(w[1], Color.RED) if w[0].ends_with("color") else float(w[1]))
		await _warte(6); await RenderingServer.frame_post_draw; get_viewport().get_texture().get_image().save_png("%s/%s.png" % [a[1], v.split(":")[0]])
	get_tree().quit()
# halterbild <ordner>   N3: leerer Waffenplatz am Arm aus 4 Blickwinkeln, alt (Kappe schwebt) und neu
func halterbild(a: PackedStringArray) -> void:
	DirAccess.make_dir_recursive_absolute(a[1]); var bau: Dictionary = BAUTEN.scout2.duplicate(); bau.arm0 = ""; m.stand.d.bau = bau
	for alt in [true, false]:
		Entwurf.halter_alt = alt; Mech.vorrat.clear(); m.werkstatt(); if m.menue: m._zu()
		var h = m.hangar; await _warte(6); h.oben.visible = false; h.set_process(false); var ziel := Vector3(0, 3.6, 0)
		for i in 4:
			var w := TAU * i / 4.0 + 0.6; h.cam.h_offset = 0.0; h.cam.look_at_from_position(ziel + Vector3(sin(w) * 6.0, 1.0, cos(w) * 6.0), ziel); await _warte(4)
			await RenderingServer.frame_post_draw; get_viewport().get_texture().get_image().save_png("%s/%s_%d.png" % [a[1], "alt" if alt else "neu", i])
		m.hangar.queue_free(); m.hangar = null; await _warte(2)
	Entwurf.halter_alt = false; get_tree().quit()
func bandetest(a: PackedStringArray) -> void:      # bandetest <kamera> [wert=zahl ...]   wie weit muss die Kamera hinter die Bande?
	Arena.kamera = float(a[1])
	for q in a.slice(2): Kampf.kam[q.split("=")[0]] = float(q.split("=")[1])
	print("GROESSE Kamera ", a[1], " ", a.slice(2), " ", _bandebild()); get_tree().quit()
# Siegquote mit dem Bauplan, den der Probespieler bei diesem Gegner hat: [Siege, Zeiten, Rest des Gegners, Bauplan]
func _leiterstand(kauf: String, gut: float, nr: int, n: int, ab := 0) -> Array:      # ab: erster Zufall, fuer mehrere Laeufe nebeneinander
	var s := Stand.new("user://leiterstand_%d.json" % OS.get_process_id()); s.neu(); var o := [0, [], [], {}]
	for i in nr + 1:
		_einkaufen(s, i, kauf); if i < nr: s.d.kronen += roundi(Daten.GEGNER[i].preis * 1.3); s.d.stahl += Daten.GEGNER[i].stahl; s.d.kupfer += Daten.GEGNER[i].kupfer; s.d.siege = i + 1
	for i in range(ab, ab + n):
		seed(900 + i); var k := _kampf(s.d.bau, nr); var bot := Bot.new(k, gut); bot.uhr = i * 0.37; k.eingabe = bot.eingabe; var t := 0.0
		while k.phase != "ende" and t < 400.0: k.takt(1.0 / 60.0); k.eff.l.clear(); t += 1.0 / 60.0
		o[0] += int(k.gegner.tot); o[1].append(roundi(k.zeit)); o[2].append(snappedf(k.gegner.anteil("rumpf"), 0.01)); k.free()
	o[3] = s.d.bau; return o
func leiterstand(a: PackedStringArray) -> void:      # leiterstand <titan|bastion> <koennen> <gegner> <kaempfe> <erster Zufall> [stur]
	Bot.kreise = not a.has("stur"); print("LEITER ", a.slice(1), " Siege, Zeiten, Rest, Bau ", _leiterstand(a[1], float(a[2]), int(a[3]), int(a[4]), int(a[5]) if a.size() > 5 else 0)); get_tree().quit()
func p_kreise() -> void:      # der Probespieler laeuft aus dem roten Kreis der Schwarzen Witwe
	# wahre Siegquote 64 von 80 (gemessen); 8 Kaempfe waren zu wenig, um "meist" sicher zu beurteilen
	var a := _leiterstand("titan", 0.9, 6, 20); sagt("Schwarze Witwe: wer aus dem roten Kreis laeuft, gewinnt meist mit dem Titan", a[0] >= 12, "%d von 20 Siegen, Sekunden %s" % a.slice(0, 2))
	Bot.kreise = false; a = _leiterstand("titan", 0.9, 6, 4); Bot.kreise = true; sagt("  Gegenprobe: wer darin stehen bleibt, verliert", a[0] == 0, "%d von 4 Siegen" % a[0])

# kulisse <datei.png>: backt die Kulisse des Hangars (ARK-104) aus den echten Teilen in ein Bild. Jede Kachel von vorn,
# ohne Licht (nur Farbe), durchsichtiger Grund; im Spiel beleuchtet die Halle die Bilder wie vorher die Teile.
func kulisse(a: PackedStringArray) -> void:
	var gr: Vector2i = Hangar.KULISSE_GROESSE; var bild := Image.create_empty(gr.x, gr.y, false, Image.FORMAT_RGBA8)
	var auftrag := [["wand", "wand", Vector3(7.0, 0, Hangar.WAND_Z)], ["fahne", "wand", Vector3(0, 0, Hangar.WAND_Z)], ["binder", "binder", Vector3(0, 0, 16.0)], ["staender0", "staender0", Vector3.ZERO], ["staender1", "staender1", Vector3.ZERO]]
	for q in auftrag:
		var k: Array = Hangar.KULISSE[q[0]]; var r: Rect2i = k[0]; var w: Rect2 = k[1]
		var sv := SubViewport.new(); sv.size = r.size; sv.transparent_bg = true; sv.own_world_3d = true; sv.msaa_3d = Viewport.MSAA_4X; sv.debug_draw = Viewport.DEBUG_DRAW_UNSHADED; sv.render_target_update_mode = SubViewport.UPDATE_ALWAYS; add_child(sv)
		var n := Node3D.new(); sv.add_child(n); var b := Bau.new(); var h := Hangar.new()
		if q[1] in ["wand", "binder"]: b.grob = 0.6; b.schatten = false; h._kulisse_echt(b, q[1])
		else: b.grob = 0.2; b.fein = 0.5; var st: Array = Hangar.STAENDER[int(str(q[1]).right(1))]; h.waffenstaender(b, Vector3.ZERO, 0.0, st[2])
		b.rein(n, m.mat); h.free()
		var c := Camera3D.new(); c.projection = Camera3D.PROJECTION_ORTHOGONAL; c.size = w.size.y; c.near = 0.05; c.far = 200.0; n.add_child(c)
		var mi := Vector3(q[2].x + w.position.x + w.size.x * 0.5, w.position.y + w.size.y * 0.5, 0.0)      # Mitte des Ausschnitts; links im Bild liegt +X
		c.look_at_from_position(Vector3(mi.x, mi.y, q[2].z - 60.0), Vector3(mi.x, mi.y, q[2].z), Vector3.UP); c.current = true
		for i in 6: await RenderingServer.frame_post_draw
		var img := sv.get_texture().get_image(); img.convert(Image.FORMAT_RGBA8); bild.blit_rect(img, Rect2i(Vector2i.ZERO, r.size), r.position)
		print("KULISSE %s %s Bildpunkte, %.1f je Meter" % [q[0], r.size, r.size.y / w.size.y]); sv.queue_free()
	bild.save_png(a[1]); print("KULISSE gespeichert ", a[1]); get_tree().quit()
