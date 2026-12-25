extends Node3D
var mat: ShaderMaterial
var klang: Klang
var kampf: Kampf
var hangar: Hangar
var stand: Stand
var menue: Menue
var maus := Vector2.ZERO
var rad := false
func _ready() -> void:
	mat = ShaderMaterial.new(); mat.shader = load("res://s/stahl.gdshader")
	for k in [["maske", "platte_m.png"], ["norm", "platte_n.png"], ["bilder", "bilder.png"]]: mat.set_shader_parameter(k[0], load("res://tex/" + k[1]))
	klang = Klang.new(); add_child(klang)
	get_tree().auto_accept_quit = false; aktionen(); process_mode = Node.PROCESS_MODE_ALWAYS
	var a := OS.get_cmdline_user_args(); var pfad := "user://stand.json" if a.is_empty() else "user://pruefung.json"
	stand = Stand.new(pfad)
	if a.size() > 0:
		if FileAccess.file_exists(pfad): DirAccess.remove_absolute(ProjectSettings.globalize_path(pfad))
		var p = load("res://probe.gd").new(); p.m = self; add_child(p); p.start(a); return
	stand.laden(); klang.lautstaerke(stand.d.optionen.laut); _fenster(); werkstatt(); start_tafel()

# =============================================================== Tasten und Controller
static func aktionen() -> void:
	var T := func(k: int) -> InputEvent: var e := InputEventKey.new(); e.physical_keycode = k as Key; return e
	var M := func(k: int) -> InputEvent: var e := InputEventMouseButton.new(); e.button_index = k as MouseButton; return e
	var J := func(k: int) -> InputEvent: var e := InputEventJoypadButton.new(); e.button_index = k as JoyButton; return e
	var A := func(k: int, r: float) -> InputEvent: var e := InputEventJoypadMotion.new(); e.axis = k as JoyAxis; e.axis_value = r; return e
	var L := {vor = [T.call(KEY_W), T.call(KEY_UP), A.call(JOY_AXIS_LEFT_Y, -1.0)], zurueck = [T.call(KEY_S), T.call(KEY_DOWN), A.call(JOY_AXIS_LEFT_Y, 1.0)], links = [T.call(KEY_A), T.call(KEY_LEFT), A.call(JOY_AXIS_LEFT_X, -1.0)], rechts = [T.call(KEY_D), T.call(KEY_RIGHT), A.call(JOY_AXIS_LEFT_X, 1.0)],
		blick_links = [A.call(JOY_AXIS_RIGHT_X, -1.0)], blick_rechts = [A.call(JOY_AXIS_RIGHT_X, 1.0)], blick_hoch = [A.call(JOY_AXIS_RIGHT_Y, -1.0)], blick_runter = [A.call(JOY_AXIS_RIGHT_Y, 1.0)],
		feuer = [M.call(MOUSE_BUTTON_LEFT), A.call(JOY_AXIS_TRIGGER_RIGHT, 1.0)], feuer2 = [M.call(MOUSE_BUTTON_RIGHT), A.call(JOY_AXIS_TRIGGER_LEFT, 1.0)], wechsel = [M.call(MOUSE_BUTTON_WHEEL_UP), M.call(MOUSE_BUTTON_WHEEL_DOWN), J.call(JOY_BUTTON_RIGHT_SHOULDER)],
		stoss = [T.call(KEY_SPACE), J.call(JOY_BUTTON_A)], schild = [T.call(KEY_SHIFT), J.call(JOY_BUTTON_LEFT_SHOULDER)], einheit = [T.call(KEY_F), J.call(JOY_BUTTON_X)], sicht = [T.call(KEY_V), J.call(JOY_BUTTON_Y)], pause = [T.call(KEY_ESCAPE), J.call(JOY_BUTTON_START)]}
	for n in L:
		if InputMap.has_action(n): continue
		InputMap.add_action(n, 0.2 if not (n in ["feuer", "feuer2"]) else 0.4)
		for e in L[n]: InputMap.action_add_event(n, e)
func _input(e: InputEvent) -> void:
	if kampf == null or menue: return
	if e is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED: maus += e.relative
	elif e.is_action_pressed("wechsel"): rad = true
func eingabe(dt: float) -> Dictionary:
	var o: Dictionary = stand.d.optionen; var ho := -1.0 if not o.umkehr else 1.0; var e := {}
	var st := Vector2(Input.get_axis("blick_links", "blick_rechts"), Input.get_axis("blick_hoch", "blick_runter")); st *= st.length() * (0.55 if kampf.ziel_gegner else 1.0)      # Stick wird auf dem Gegner ruhiger
	e.gier = (-maus.x * 0.0021 - st.x * 3.4 * dt) * o.maus; e.nick = (maus.y * 0.0019 + st.y * 2.0 * dt) * o.maus * ho; maus = Vector2.ZERO
	var l := Input.get_vector("links", "rechts", "vor", "zurueck"); e.lauf = Basis(Vector3.UP, kampf.gier) * Vector3(l.x, 0, l.y)
	e.feuer = Input.is_action_pressed("feuer"); e.feuer2 = Input.is_action_pressed("feuer2"); e.schild = Input.is_action_pressed("schild")
	for n in ["stoss", "einheit", "sicht"]: e[n] = Input.is_action_just_pressed(n) and not _schon.has(n)
	for n in ["stoss", "einheit", "sicht"]: if e[n]: _schon[n] = true      # geteilte Bilder: ein Druck zaehlt einmal
	e.wechsel = rad; rad = false; return e
var _schon := {}

# =============================================================== Ablauf
func _process(_dt: float) -> void: _schon.clear()
func _notification(w: int) -> void:
	if w == NOTIFICATION_APPLICATION_FOCUS_OUT and kampf and not menue and kampf.phase != "ende" and stand and OS.get_cmdline_user_args().is_empty(): pausieren()
	elif w == NOTIFICATION_WM_CLOSE_REQUEST and klang: beenden()
# Erst sichern, dann die Klaenge anhalten und freigeben lassen, dann zu: sonst bleiben sie beim Beenden liegen
var _endet := false
func beenden() -> void:
	if _endet: return
	_endet = true
	if stand and OS.get_cmdline_user_args().is_empty(): stand.sichern()
	klang.aus(); await get_tree().create_timer(0.25, true, false, true).timeout
	get_tree().quit()
func _unhandled_input(e: InputEvent) -> void:
	if e.is_action_pressed("pause") and not e.is_echo():
		if menue and menue.name == "Pause": weiter()
		elif kampf and not menue and kampf.phase != "ende": pausieren()
		else: return
		get_viewport().set_input_as_handled()
func _zu() -> void:
	if menue: menue.queue_free(); menue = null
func _maus(fest: bool) -> void: Input.mouse_mode = Input.MOUSE_MODE_CAPTURED if fest else Input.MOUSE_MODE_VISIBLE; maus = Vector2.ZERO; rad = false
func start_tafel() -> void:
	_zu(); menue = Menue.new(klang, stand, 860); menue.name = "Start"; add_child(menue); menue.start(_zu)
func werkstatt() -> void:
	_zu(); _maus(false); get_tree().paused = false
	if kampf: kampf.queue_free(); kampf = null
	if ebene: ebene.queue_free(); ebene = null
	if hangar == null: hangar = Hangar.new(); hangar.process_mode = Node.PROCESS_MODE_PAUSABLE; add_child(hangar); hangar.bauen(mat, klang, stand); hangar.kampf.connect(kaempfen); hangar.pause.connect(pausieren)
	grafik(); klang.musik_an("musik_werkstatt")
func kaempfen(nr: int) -> void:
	_zu(); get_tree().paused = false
	if hangar: hangar.queue_free(); hangar = null
	if kampf: kampf.queue_free(); kampf = null
	if ebene: ebene.queue_free()
	ebene = CanvasLayer.new(); var c := ColorRect.new(); c.color = Color(0.02, 0.024, 0.03); c.set_anchors_preset(Control.PRESET_FULL_RECT); ebene.add_child(c); var n := Menue.label("%s betritt die Arena" % Daten.GEGNER[nr].name, 44, Stil.C, 3); n.set_anchors_preset(Control.PRESET_FULL_RECT); n.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER; n.vertical_alignment = VERTICAL_ALIGNMENT_CENTER; c.add_child(n); add_child(ebene)
	for i in 2: await get_tree().process_frame      # Tafel zeigen, dann bauen
	var k := Kampf.new(); k.process_mode = Node.PROCESS_MODE_PAUSABLE; add_child(k); k.bauen(mat, klang, stand.d.bau, nr); kampf = k; anzeige(k); k.vorbei.connect(fertig); k.eingabe = eingabe; grafik(); _maus(true); klang.musik_an("musik_kampf", -15.0)
func fertig(e: Dictionary) -> void:
	var r := stand.eintragen(e); _maus(false); _zu(); menue = Menue.new(klang, stand, 780, 0.45); menue.name = "Ergebnis"; add_child(menue); menue.ergebnis(e, r, {nochmal = kaempfen.bind(e.nummer), werkstatt = werkstatt})
func pausieren() -> void:
	if menue: return
	_maus(false); get_tree().paused = true; menue = Menue.new(klang, stand, 820); menue.name = "Pause"; add_child(menue)
	menue.pause(kampf != null, {weiter = weiter, neu = _neu, werkstatt = werkstatt, ende = beenden})
func weiter() -> void: _zu(); stand.sichern(); get_tree().paused = false; _maus(kampf != null)
func _neu() -> void:
	_fenster(); grafik()
func _fenster() -> void:
	var z := DisplayServer.WINDOW_MODE_FULLSCREEN if stand.d.optionen.voll else DisplayServer.WINDOW_MODE_WINDOWED
	if DisplayServer.window_get_mode() != z: DisplayServer.window_set_mode(z)
# 0 sparsam, 1 mittel, 2 schoen
func grafik() -> void:
	var g: int = int(stand.d.optionen.grafik); var v := get_viewport(); v.msaa_3d = [Viewport.MSAA_DISABLED, Viewport.MSAA_2X, Viewport.MSAA_4X][g]; v.scaling_3d_scale = [0.7, 1.0, 1.0][g]; v.scaling_3d_mode = Viewport.SCALING_3D_MODE_FSR if g == 0 else Viewport.SCALING_3D_MODE_BILINEAR
	var en: Environment = kampf.arena.en if kampf else (hangar.env if hangar else null)
	if en: en.volumetric_fog_enabled = g == 2; en.ssao_enabled = g > 0; en.ssr_enabled = g == 2 and hangar != null

var ebene: CanvasLayer
func anzeige(k: Kampf) -> void:
	var c := Cockpit.new(); c.bauen(mat); k.cam.add_child(c); k.cockpit = c; c.visible = false
	if ebene: ebene.queue_free()
	ebene = CanvasLayer.new(); add_child(ebene); k.hud = Hud.new(k); ebene.add_child(k.hud)
