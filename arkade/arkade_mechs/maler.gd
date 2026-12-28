# Maler einer Ebene (ARK-107): zeichnet alle Kaesten (kasten.gd) der Knoepfe, Tafeln und Eingabefelder darunter in einem Netz,
# dazu eigene Zeichnungen (malen()), und ordnet die Schrift nach Schriftart, damit gleiche Schrift hintereinander kommt.
# Grund: in Godot kostet jede abgerundete Tafel einen Zeichenaufruf und jeder Wechsel zwischen Tafel und Schrift einen weiteren.
# Der Maler zeichnet in die Wurzel seiner Ebene (nach deren eigenem Inhalt, vor allen Kindern); eine Unterebene mit eigenem
# Maler zeichnet ihr eigener Maler.
extends RefCounted
const Flaeche = preload("res://arkade/arkade_mechs/flaeche.gd")
const Kasten = preload("res://arkade/arkade_mechs/kasten.gd")
var fl: Flaeche
var wurzel: Control
var basis := 0        # Schicht der Ebene; Schrift liegt darueber, je Schriftart eine Schicht
var schriften := []   # Reihenfolge der Schriftarten
var zuletzt := 0      # Fingerabdruck des letzten Bildes
func _init(w: Control, schicht := 0) -> void:
	wurzel = w; basis = schicht; fl = Flaeche.new(w); w.set_meta("maler", self); w.z_as_relative = false; w.z_index = basis
	w.draw.connect(_zeichnen); (Engine.get_main_loop() as SceneTree).process_frame.connect(_pruefen)
# Eigene Zeichnung eines Controls: tut(fl, c) zeichnet in c-Massen; c.queue_redraw() zeichnet sie neu
func malen(c: Control, tut: Callable) -> void:
	c.set_meta("malen", tut); c.draw.connect(wurzel.queue_redraw)
func _pruefen() -> void:
	if not is_instance_valid(wurzel) or wurzel.is_queued_for_deletion(): (Engine.get_main_loop() as SceneTree).process_frame.disconnect(_pruefen); return
	if not wurzel.is_visible_in_tree(): return
	var a := []; _sammeln(wurzel, Color.WHITE, a, false)
	var h := hash(a)
	if h != zuletzt: zuletzt = h; wurzel.queue_redraw()
func _zeichnen() -> void:
	fl.anfang(); _sammeln(wurzel, Color.WHITE, [], true); fl.ende()
func _sammeln(c: Control, mod: Color, a: Array, zeichnen: bool) -> void:
	if c != wurzel:
		if not c.visible or c.has_meta("maler"): return
		mod *= c.modulate
		if mod.a < 0.004: return
		_schicht(c)
		var t := wurzel.get_global_transform().affine_inverse() * c.get_global_transform(); var r := Rect2(Vector2.ZERO, c.size); var m := mod * c.self_modulate
		for s in _kaesten(c):
			if zeichnen: fl.lage(t); fl.farbe = m; fl.tafel(s.echt, r)
			else: a.append([s.get_instance_id(), t, r.size, m])
		if c.has_meta("malen"):
			if zeichnen: fl.lage(t); fl.farbe = m; (c.get_meta("malen") as Callable).call(fl, c)
			else: a.append([c.get_instance_id(), t, m])
	for k in c.get_children(): if k is Control: _sammeln(k, mod, a, zeichnen)
# Kaesten wie Godot sie fuer den Zustand waehlen wuerde
func _kaesten(c: Control) -> Array:
	var o := []; var n := ""
	if c is Button:
		match (c as Button).get_draw_mode():
			BaseButton.DRAW_NORMAL: n = "normal"
			BaseButton.DRAW_PRESSED: n = "pressed"
			BaseButton.DRAW_HOVER: n = "hover"
			BaseButton.DRAW_DISABLED: n = "disabled"
			BaseButton.DRAW_HOVER_PRESSED: n = "hover_pressed" if c.has_theme_stylebox("hover_pressed") else "pressed"
	elif c is PanelContainer or c is Panel: n = "panel"
	elif c is LineEdit: n = "read_only" if not (c as LineEdit).editable else "normal"
	if n == "": return o
	var s := c.get_theme_stylebox(n); if s is Kasten: o.append(s)
	if (c is Button or c is LineEdit) and c.has_focus(true): var f := c.get_theme_stylebox("focus"); if f is Kasten: o.append(f)
	return o
# Schrift nach Schriftart in Schichten: gleiche Schrift kommt hintereinander und kostet nur einen Aufruf
func _schicht(c: Control) -> void:
	if not (c is Label or c is Button or c is LineEdit): return
	var f := c.get_theme_font("font"); var i := schriften.find(f)
	if i < 0: schriften.append(f); i = schriften.size() - 1
	c.z_as_relative = false; c.z_index = basis + 1 + i
