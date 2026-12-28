# film <ordner> [gegner]: Videovorlage (ARK-97). Ein ganzer Durchgang wie bei Nico, mit echten Mausklicks: Starttafel, Mech aus dem Geld der Leiter kaufen, Gegner waehlen, Kampf bis zum
# Sieg (Probespieler, sehr guter Mensch, Lauf 1 aus platz1), Ergebnis, Bestenliste. Schreibt jedes zweite Bild (30 je Sekunde), in der Zeitlupe des Kampfs jedes; werkzeug/film.sh macht daraus mp4.
extends Node
const Daten = preload("res://arkade/arkade_mechs/daten.gd")
const Bot = preload("res://arkade/arkade_mechs/bot.gd")
var p: Node
var m: Node
var ordner := ""
const LUPE := [2.0, 11.0]      # Kampfzeit, von der jedes Bild gebraucht wird
var alles := false
var zeiger: Polygon2D
func _init(probe: Node) -> void: p = probe; m = probe.m
func _takt() -> void: RenderingServer.render_loop_enabled = alles or Engine.get_process_frames() % 2 == 0      # ungezeichnete Bilder laufen im Spiel normal weiter
func _bild() -> void: get_viewport().get_texture().get_image().save_jpg("%s/b%06d.jpg" % [ordner, Engine.get_process_frames()], 0.92)
func _zu(k: Node, b: Control) -> void:      # Zeiger hin, dann klicken
	var o: Vector2 = k._ort(b); var a := zeiger.position
	for i in 24: zeiger.position = a.lerp(o, smoothstep(0.0, 1.0, (i + 1) / 24.0)); await p._warte(1)
	zeiger.scale = Vector2.ONE * 0.8; await k.druecken(b); zeiger.scale = Vector2.ONE; await p._warte(36)
func drehen(a: PackedStringArray) -> void:
	ordner = a[1]; DirAccess.make_dir_recursive_absolute(ordner); var nr := int(a[2]) if a.size() > 2 else 1; var ziel: Dictionary = Daten.TYPBAU[nr]; var geld: Array = Daten.kasse(nr)
	var k = load("res://arkade/arkade_mechs/knopfprobe.gd").new(p); add_child(k); await k.beginnen()
	var c := CanvasLayer.new(); c.layer = 100; add_child(c); zeiger = Polygon2D.new(); zeiger.polygon = PackedVector2Array([Vector2.ZERO, Vector2(0, 40), Vector2(10, 31), Vector2(18, 48), Vector2(26, 44), Vector2(18, 28), Vector2(31, 28)]); zeiger.position = Vector2(960, 800); c.add_child(zeiger)
	m.stand.neu(); m.stand.d.name = "Nico"; m.stand.d.siege = nr; m.stand.d.kronen = geld[0]; m.stand.d.stahl = geld[1]; m.stand.d.kupfer = geld[2]; m.werkstatt(); m.start_tafel()
	await p._warte(20); get_tree().process_frame.connect(_takt); RenderingServer.frame_post_draw.connect(_bild); await p._warte(60); await _zu(k, k.finde("In die Werkstatt")); await _zu(k, k.finde("Pause")); await _zu(k, k.finde("Weiter"))
	var offen: Array = Daten.PLAETZE.filter(func(q): return m.stand.d.bau[q] != ziel[q]); print("KAUF ", offen)
	while not offen.is_empty():
		var ging := false
		for q in offen.duplicate():
			if m.stand.d.bau[q] == ziel[q]: offen.erase(q); ging = true; continue
			if m.stand.hindernis(q, ziel[q]) != "": continue
			await _zu(k, k.finde("Platz " + q)); await _zu(k, k.finde("Karte " + ziel[q])); await _zu(k, m.hangar.einbau); offen.erase(q); ging = true
		if not ging: print("FEHLER nicht zu kaufen: ", offen); break
	print("KAUF fertig, Rest ", [m.stand.d.kronen, m.stand.d.stahl, m.stand.d.kupfer], " gleich ", m.stand.d.bau == ziel)
	for i in 72: m.hangar.dreh += 5.0; await p._warte(1)      # einmal ringsum
	await _zu(k, k.finde("Zur Arena")); await _zu(k, k.finde("Bestenliste")); await _zu(k, k.finde("Gegner")); zeiger.visible = false
	seed(700); await k.druecken(k.finde("Kämpfen")); await p._warte(3)
	while m.kampf == null: await p._warte(1)
	var f: Node = m.kampf; var bot := Bot.new(f, p.MENSCH); f.eingabe = bot.eingabe; print("KAMPF ab Bild ", Engine.get_process_frames())
	while m.kampf_offen: alles = f.zeit > LUPE[0] and f.zeit < LUPE[1]; await p._warte(1)
	print("KAMPF bis Bild ", Engine.get_process_frames(), " Zeit ", snappedf(f.zeit, 0.1), " Sieg ", f.gegner.tot, " Platz ", m.wirt.Eigen(nr).platz); alles = false; zeiger.visible = true
	await p._warte(150); await _zu(k, k.finde("In die Werkstatt")); await _zu(k, k.finde("Zur Arena")); m.hangar.gegner_nr = nr; await _zu(k, k.finde("Bestenliste"))
	var l: Array = k.alle().filter(func(b): return b.get_parent() is VBoxContainer); await _zu(k, l[nr]); await p._warte(90); print("FILM fertig"); get_tree().quit()
