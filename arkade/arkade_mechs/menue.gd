# Tafeln ueber Hangar und Kampf: Start, Pause, Ergebnis.
extends CanvasLayer
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Daten = preload("res://arkade/arkade_mechs/daten.gd")
const Kampf = preload("res://arkade/arkade_mechs/kampf.gd")
const Klang = preload("res://arkade/arkade_mechs/klang.gd")
const Stand = preload("res://arkade/arkade_mechs/stand.gd")
const Stil = preload("res://arkade/arkade_mechs/stil.gd")
const Maler = preload("res://arkade/arkade_mechs/maler.gd")
var klang: Klang
var stand: Stand
var grund: ColorRect
var v: VBoxContainer
func _init(k: Klang, s: Stand, breit := 760.0, dunkel := 0.62) -> void:
	klang = k; stand = s; layer = 20; process_mode = Node.PROCESS_MODE_ALWAYS
	grund = ColorRect.new(); grund.color = Color(0.01, 0.015, 0.02, dunkel); grund.set_anchors_preset(Control.PRESET_FULL_RECT); grund.theme = Stil.thema(); add_child(grund); Maler.new(grund, 0)      # Tafel und Knoepfe in einem Netz (ARK-107)
	var m := CenterContainer.new(); m.set_anchors_preset(Control.PRESET_FULL_RECT); grund.add_child(m)
	var p := PanelContainer.new(); var t := Stil.tafel(26, Color(0.065, 0.085, 0.115, 0.96)); t.set_content_margin_all(34); p.add_theme_stylebox_override("panel", t); p.custom_minimum_size = Vector2(breit, 0); m.add_child(p)
	v = VBoxContainer.new(); v.add_theme_constant_override("separation", 14); p.add_child(v)
static func label(t: String, g: int, f := Stil.C, dick := 2) -> Label:
	var l := Label.new(); l.text = t; l.add_theme_font_override("font", [Stil.f1, Stil.f1, Stil.f2, Stil.f3][dick]); l.add_theme_font_size_override("font_size", g); l.add_theme_color_override("font_color", f); return l
func knopf(t: String, tut: Callable, gold := false, g := 30) -> Button:
	var b := Button.new(); b.text = t; b.custom_minimum_size = Vector2(0, 68); b.size_flags_horizontal = Control.SIZE_EXPAND_FILL; b.add_theme_font_size_override("font_size", g); b.add_theme_font_override("font", Stil.f3 if gold else Stil.f2)
	if gold:
		b.add_theme_stylebox_override("normal", Stil.tafel(16, Stil.O, Stil.O)); b.add_theme_stylebox_override("hover", Stil.tafel(16, Color("ffc878"), Color.WHITE)); b.add_theme_stylebox_override("pressed", Stil.tafel(16, Color("e0912a"), Color.WHITE)); b.add_theme_stylebox_override("focus", Stil.tafel(16, Color(0, 0, 0, 0), Color.WHITE, 4))
		for q in ["font_color", "font_hover_color", "font_focus_color", "font_pressed_color"]: b.add_theme_color_override(q, Color(0.08, 0.06, 0.03))
	b.pressed.connect(func(): klang.spiel("klick", -6.0); tut.call()); return b
func zeile(a: String, b: String, f := Stil.C, g := 26) -> void:
	var h := HBoxContainer.new(); v.add_child(h); var x := label(a, g, Stil.C if f == Stil.C else f); x.size_flags_horizontal = Control.SIZE_EXPAND_FILL; h.add_child(x); h.add_child(label(b, g, f, 3))

# ---- Start: Name und eine kleine Tafel mit den Tasten, danach keine Hinweise mehr
const TASTEN := [["", "Maus und Tasten", "Controller", "Finger"], ["Zielen", "Maus", "rechter Stick", "rechter Stick oder Feuer ziehen"], ["Laufen", "W A S D", "linker Stick", "linker Stick"], ["Armwaffen", "linke Maustaste", "RT", "Feuer"], ["Schulterwaffe", "rechte Maustaste", "LT", "Schulter"], ["Schulter wechseln", "Mausrad", "RB", "Wechsel"], ["Ausweichen", "Leertaste", "A", "Ausweichen"], ["Frontschild halten", "Umschalt", "LB", "Schild"], ["Einheit auslösen", "F", "X", "Einheit"], ["Sicht wechseln", "V", "Y", "Sicht"], ["Pause", "Esc", "Start", "Knopf oben rechts"]]
var finger := false      # am Tablet: Finger statt Maus und Tasten
func start(los: Callable) -> void:
	v.add_child(label("Schweiß, Stahl und Mechs", 54, Stil.C, 3))
	var h := HBoxContainer.new(); h.add_theme_constant_override("separation", 18); v.add_child(h); var nl := label("Dein Name", 28, Stil.M); h.add_child(nl); var e := LineEdit.new(); e.text = stand.d.name; e.max_length = 16; e.custom_minimum_size = Vector2(420, 58); e.add_theme_font_size_override("font_size", 30); e.select_all_on_focus = true
	e.add_theme_stylebox_override("normal", Stil.tafel(14, Color(0.10, 0.13, 0.17, 1), Color(1, 1, 1, 0.3))); e.add_theme_stylebox_override("focus", Stil.tafel(14, Color(0, 0, 0, 0), Stil.O, 3)); h.add_child(e); e.name = "Name"
	e.gui_input.connect(func(x: InputEvent):      # A oeffnet das Feld (am Tablet mit Tastatur) und schliesst es wieder; Godot tut das nur bei Enter und Maus
		if x is InputEventJoypadButton and x.is_action_pressed("ui_accept"):
			if e.is_editing(): e.unedit()
			else: e.edit()
			e.accept_event())
	var g := GridContainer.new(); g.columns = 3; g.add_theme_constant_override("h_separation", 46); g.add_theme_constant_override("v_separation", 5); v.add_child(g)
	for z in TASTEN:
		for i in ([0, 1, 2] if not finger else [0, 3, 2]): g.add_child(label(z[i], 24, Stil.O if z[0] == "" else (Stil.C if i == 0 else Stil.M), 3 if z[0] == "" else 2))
	var fertig := func():
		var n := e.text.strip_edges(); stand.d.name = n if n != "" else "Hagen Voss"; stand.sichern(); los.call()
	e.text_submitted.connect(func(_t): fertig.call()); var b := knopf("In die Werkstatt", fertig, true, 34); v.add_child(b); b.grab_focus.call_deferred()

# ---- Pause mit Optionen
func regler(n: String, von: float, bis: float, wert: float, tut: Callable) -> void:
	var h := HBoxContainer.new(); h.add_theme_constant_override("separation", 18); v.add_child(h); var l := label(n, 25); l.custom_minimum_size = Vector2(260, 0); h.add_child(l)
	var s := HSlider.new(); s.min_value = von; s.max_value = bis; s.step = 0.05; s.value = wert; s.size_flags_horizontal = Control.SIZE_EXPAND_FILL; s.size_flags_vertical = Control.SIZE_SHRINK_CENTER; s.custom_minimum_size = Vector2(300, 30); h.add_child(s); var a := label("%d %%" % roundi(wert * 100), 25, Stil.O, 3); a.custom_minimum_size = Vector2(80, 0); a.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT; h.add_child(a)
	s.value_changed.connect(func(x): a.text = "%d %%" % roundi(x * 100); tut.call(x))
func wahl(n: String, texte: Array, jetzt: int, tut: Callable) -> void:
	var h := HBoxContainer.new(); h.add_theme_constant_override("separation", 12); v.add_child(h); var l := label(n, 25); l.custom_minimum_size = Vector2(260, 0); h.add_child(l); var kn := []
	for i in texte.size():
		var b := knopf(texte[i], func(): pass, false, 23); b.custom_minimum_size = Vector2(0, 50); h.add_child(b); kn.append(b)
	var malen := func(x: int):
		for i in kn.size(): kn[i].add_theme_stylebox_override("normal", Stil.tafel(14, Color(0.30, 0.20, 0.08, 0.92), Stil.O) if i == x else Stil.tafel(14, Color(0.10, 0.13, 0.17, 0.92)))
	for i in kn.size(): kn[i].pressed.connect(func(): malen.call(i); tut.call(i))
	malen.call(jetzt)
func pause(im_kampf: bool, tut: Dictionary) -> void:
	v.add_child(label("Pause", 46, Stil.C, 3)); var o: Dictionary = stand.d.optionen
	var w := knopf("Weiter", tut.weiter, true); v.add_child(w); w.grab_focus.call_deferred()
	regler("Lautstärke", 0.0, 1.0, o.laut, func(x): o.laut = x; klang.lautstaerke(x))
	regler("Maus und Stick", 0.3, 2.5, o.maus, func(x): o.maus = x)
	wahl("Hoch und runter", ["normal", "umgekehrt"], int(o.umkehr), func(i): o.umkehr = i == 1)
	if im_kampf: v.add_child(knopf("Kampf abbrechen, zurück in die Werkstatt", tut.werkstatt, false, 25))
	v.add_child(knopf("Spiel beenden", tut.ende, false, 25))

# ---- Ergebnis nach dem Kampf
static func platz(p: int, n: String) -> String: return "%d. %s" % [p, n] if p > 0 else "nicht unter den ersten zehn"      # 0 = Zeit zu lang fuer die Liste
func ergebnis(e: Dictionary, r: Dictionary, tut: Dictionary) -> void:
	var n: String = stand.d.name
	v.add_child(label("Sieg gegen %s" % Daten.GEGNER[e.nummer].name if e.sieg else "%s war stärker" % Daten.GEGNER[e.nummer].name, 46, Stil.C, 3))
	if e.sieg:
		zeile("Deine Zeit", Stil.zeit(e.zeit), Stil.O, 30); zeile("Bestzeit" + (", gerade aufgestellt" if r.neu else ""), Stil.zeit(r.best)); zeile("Platz in der Bestenliste", platz(r.platz, n))
		if r.has("leiter"): zeile("Ganze Leiter geschafft in", "%s, %s" % [Stil.zeit(r.leiter), "Platz %d" % r.leiterplatz if r.leiterplatz > 0 else "nicht unter den ersten zehn"], Stil.G)
	else:
		var tipp := []
		for q in Daten.schwaeche(Daten.GEGEN_SCHILD.get(Daten.schildart(Daten.GEGNER[e.nummer].bau), {}), 1.9): tipp.append("%s reißt den Schild auf" % Daten.ARTEN[q[0]].n)
		for q in Daten.schwaeche(Daten.GEGEN_PANZER[Daten.GEGNER[e.nummer].panzer], 1.25).slice(0, 1): tipp.append("%s frisst sich am besten durch die Panzerung" % Daten.ARTEN[q[0]].n if q[0] == "korrosion" else "%s bricht die Panzerung am besten" % Daten.ARTEN[q[0]].n)
		var t := label(". ".join(tipp) + ".", 25, Stil.M, 1); t.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART; v.add_child(t)
	v.add_child(HSeparator.new())
	for z in e.zeilen: zeile(z[0], "%s Kronen" % Stil.geld(z[1]))
	var m := []
	if e.stahl: m.append("%d Stahl" % e.stahl)
	if e.kupfer: m.append("%d Kupfer" % e.kupfer)
	if not m.is_empty(): zeile("Material", ", ".join(m))
	zeile("Zusammen", "%s Kronen" % Stil.geld(e.kronen), Stil.O, 30)
	var h := HBoxContainer.new(); h.add_theme_constant_override("separation", 14); v.add_child(h); h.add_child(knopf("Noch einmal", tut.nochmal)); var w := knopf("In die Werkstatt", tut.werkstatt, true); h.add_child(w)
	for b in h.get_children(): b.disabled = true      # wer noch schiesst, soll nichts versehentlich druecken
	await get_tree().create_timer(0.8).timeout
	for b in h.get_children(): b.disabled = false
	w.grab_focus()
