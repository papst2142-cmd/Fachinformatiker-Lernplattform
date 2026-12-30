extends Node3D
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Arena = preload("res://arkade/arkade_mechs/arena.gd")
const Cockpit = preload("res://arkade/arkade_mechs/cockpit.gd")
const Daten = preload("res://arkade/arkade_mechs/daten.gd")
const Hangar = preload("res://arkade/arkade_mechs/hangar.gd")
const Hud = preload("res://arkade/arkade_mechs/hud.gd")
const Kampf = preload("res://arkade/arkade_mechs/kampf.gd")
const Klang = preload("res://arkade/arkade_mechs/klang.gd")
const Menue = preload("res://arkade/arkade_mechs/menue.gd")
const Stand = preload("res://arkade/arkade_mechs/stand.gd")
const Stil = preload("res://arkade/arkade_mechs/stil.gd")
var mat: ShaderMaterial
var klang: Klang
var kampf: Kampf
var hangar: Hangar
var stand: Stand
var menue: Menue
var maus := Vector2.ZERO
var rad := false
var wirt: Node                    # MechSpiel (C#) der Arkade-Grundlage: Eingabe, Ton, Bestenliste, Speicherort, Ende
func _ready() -> void:
	mat = ShaderMaterial.new(); mat.shader = load("res://arkade/arkade_mechs/s/stahl.gdshader")
	for k in [["maske", "platte_m.png"], ["norm", "platte_n.png"], ["bilder", "bilder.png"], ["kulisse", "kulisse.png"]]: if ResourceLoader.exists("res://arkade/arkade_mechs/tex/" + k[1]): mat.set_shader_parameter(k[0], load("res://arkade/arkade_mechs/tex/" + k[1]))      # kulisse.png fehlt nur vor dem ersten Backen
	klang = Klang.new(); klang.ton_app = wirt.TonLaut(); klang.musik_app = wirt.MusikLaut(); add_child(klang)
	process_mode = Node.PROCESS_MODE_ALWAYS
	var a: PackedStringArray = wirt.Angaben; var pfad: String = wirt.Speicherort() + ("stand.json" if a.is_empty() else "pruefung.json")
	stand = Stand.new(pfad); Daten.bestwerte(wirt)
	if a.size() > 0:
		if FileAccess.file_exists(pfad): DirAccess.remove_absolute(ProjectSettings.globalize_path(pfad))
		var p = load("res://arkade/arkade_mechs/probe.gd").new(); p.m = self; add_child(p); p.start(a); return
	stand.laden(); klang.lautstaerke(stand.d.optionen.laut); werkstatt(); start_tafel()
func probe() -> bool: return not wirt.Angaben.is_empty()

# =============================================================== Tasten und Controller
# Belegung kommt aus der Arkade-Grundlage (ArkadeEingabe, MechSpiel.Aufgaben); hier nur der Name der Aktion zur Aufgabe des Mech-Spiels
func aktion(n: String) -> String: return wirt.Aktion(n)
func _input(e: InputEvent) -> void:
	if kampf == null or menue: return
	if e is InputEventScreenTouch or e is InputEventScreenDrag: _finger(e)
	elif e is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED: maus += e.relative
	elif e.is_action_pressed(aktion("wechsel")): rad = true
# Finger auf einem Feuerknopf: halten schiesst, ziehen zielt dabei (sonst muesste derselbe Daumen Stick und Knopf bedienen, ARK-86a)
var _zieht := -1
func _finger(e: InputEvent) -> void:
	if e is InputEventScreenDrag:
		if e.index == _zieht: maus += e.relative * 1.3
	elif not e.pressed:
		if e.index == _zieht: _zieht = -1
	elif wirt.FingerJetzt():
		for q in kampf.hud.tasten(): if q[0] in ["feuer", "feuer2"] and (q[2] as Vector2).distance_to(e.position) < q[3] * 1.25: _zieht = e.index
func _bildschirm() -> void:
	var an := kampf != null and menue == null and kampf.phase != "ende" and kampf.hud != null
	if not an: _zieht = -1; wirt.Bildschirm(false, [], [], 0.0); return
	kampf.hud.finger = wirt.FingerJetzt(); var g := (kampf.hud as Control).size
	wirt.Bildschirm(true, kampf.hud.tasten(), [Rect2(0, g.y * 0.38, g.x * 0.40, g.y * 0.62), Vector2(240, g.y - 230), Rect2(g.x * 0.52, g.y * 0.38, g.x * 0.48, g.y * 0.62), Vector2(g.x - 520, g.y - 230)], 280.0)
func eingabe(dt: float) -> Dictionary:
	var o: Dictionary = stand.d.optionen; var ho := -1.0 if not o.umkehr else 1.0; var e := {}
	var bl: Vector2 = wirt.Blick(); var st := Vector2(bl.x, -bl.y); st *= st.length() * (0.55 if kampf.ziel_gegner else 1.0)      # Stick wird auf dem Gegner ruhiger
	e.gier = (-maus.x * 0.0021 - st.x * 3.4 * dt) * o.maus; e.nick = (maus.y * 0.0019 + st.y * 2.0 * dt) * o.maus * ho; maus = Vector2.ZERO
	var r: Vector2 = wirt.Richtung(); var l := Vector2(r.x, -r.y).limit_length(1.0); e.lauf = Basis(Vector3.UP, kampf.gier) * Vector3(l.x, 0, l.y)
	e.feuer = Input.is_action_pressed(aktion("feuer")); e.feuer2 = Input.is_action_pressed(aktion("feuer2")); e.schild = Input.is_action_pressed(aktion("schild"))
	for n in ["stoss", "einheit", "sicht"]: e[n] = Input.is_action_just_pressed(aktion(n)) and not _schon.has(n)
	for n in ["stoss", "einheit", "sicht"]: if e[n]: _schon[n] = true      # geteilte Bilder: ein Druck zaehlt einmal
	e.wechsel = rad; rad = false; return e
var _schon := {}

# =============================================================== Ablauf
func _process(_dt: float) -> void: _schon.clear(); _bildschirm()
func _notification(w: int) -> void:
	if w == NOTIFICATION_APPLICATION_FOCUS_OUT and kampf and not menue and kampf.phase != "ende" and stand and not probe(): pausieren()
	elif w == NOTIFICATION_WM_GO_BACK_REQUEST and not menue and hangar: hangar.zurueck()      # Zurueck-Geste am Tablet: wie Esc
	elif w == NOTIFICATION_WM_GO_BACK_REQUEST and menue and menue.name == "Pause": weiter()
	elif w == NOTIFICATION_WM_GO_BACK_REQUEST and not menue and kampf and kampf.phase != "ende": pausieren()
	elif w == NOTIFICATION_WM_CLOSE_REQUEST and stand and not probe(): stand.sichern()      # schliessen macht die Grundlage (GodotEnde)
# Spiel verlassen (Pause): sichern, Klaenge aus, dann meldet die Grundlage das Ende (die App nimmt das Spiel heraus, GodotEnde beendet sauber)
var _endet := false
func beenden() -> void:
	if _endet: return
	_endet = true; _abbruch()
	if stand and not probe(): stand.sichern()
	klang.aus(); get_tree().paused = false; _maus(false); wirt.Ende(0)
func _unhandled_input(e: InputEvent) -> void:
	if e.is_action_pressed("ui_cancel") and menue and menue.name == "Pause" and not e.is_echo(): weiter(); get_viewport().set_input_as_handled()      # B geht auch hier einen Schritt zurueck
	elif e.is_action_pressed(aktion("pause")) and not e.is_echo():
		if menue and menue.name == "Pause": weiter()
		elif kampf and not menue and kampf.phase != "ende": pausieren()
		else: return
		get_viewport().set_input_as_handled()
func _zu() -> void:
	if menue: menue.queue_free(); menue = null
	if hangar: hangar.auswahl(true)
# Eine Tafel oben auf: die Auswahl (Controller, Pfeiltasten) bleibt auf ihr und wandert nicht in die Werkstatt dahinter
func _tafel(n: String, breit: float, dunkel := 0.62) -> void:
	menue = Menue.new(klang, stand, breit, dunkel); menue.name = n; add_child(menue)
	if hangar: hangar.auswahl(false)
func _maus(fest: bool) -> void: Input.mouse_mode = Input.MOUSE_MODE_CAPTURED if fest and not wirt.Finger() else Input.MOUSE_MODE_VISIBLE; maus = Vector2.ZERO; rad = false
func start_tafel() -> void:
	_zu(); _tafel("Start", 860); menue.finger = wirt.Finger(); menue.start(func(): _zu(); wirt.Sanft())
# Ein abgebrochener Kampf zaehlt als Fehlversuch (Zeit bis zum Abbruch); ist er schon entschieden, zaehlt das Ergebnis
var kampf_offen := false
func _abbruch() -> void:
	if not kampf_offen or kampf == null: return
	kampf_offen = false
	if kampf.phase == "ende": stand.eintragen(kampf.ergebnis(), wirt)
	else: wirt.Ergebnis(kampf.nummer, kampf.zeit, false, "")
func werkstatt() -> void:
	_abbruch(); _zu(); _maus(false); get_tree().paused = false
	if kampf: kampf.set_process(false); kampf.queue_free(); kampf = null      # rechnet bis zum Abraeumen nicht weiter
	if ebene: ebene.queue_free(); ebene = null
	if hangar == null: hangar = Hangar.new(); hangar.process_mode = Node.PROCESS_MODE_PAUSABLE; add_child(hangar); hangar.bauen(mat, klang, stand); hangar.kampf.connect(kaempfen); hangar.pause.connect(pausieren)
	grafik(); klang.musik_an("musik_werkstatt")
func kaempfen(nr: int) -> void:
	_abbruch(); _zu(); get_tree().paused = false
	if hangar: hangar.queue_free(); hangar = null
	if kampf: kampf.set_process(false); kampf.queue_free(); kampf = null      # rechnet bis zum Abraeumen nicht weiter
	if ebene: ebene.queue_free()
	ebene = CanvasLayer.new(); var c := ColorRect.new(); c.color = Color(0.02, 0.024, 0.03); c.set_anchors_preset(Control.PRESET_FULL_RECT); ebene.add_child(c); var n := Menue.label("%s betritt die Arena" % Daten.GEGNER[nr].name, 44, Stil.C, 3); n.set_anchors_preset(Control.PRESET_FULL_RECT); n.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER; n.vertical_alignment = VERTICAL_ALIGNMENT_CENTER; c.add_child(n); add_child(ebene)
	for i in 2: await get_tree().process_frame      # Tafel zeigen, dann bauen
	wirt.Anfangen(nr); var k := Kampf.new(); k.process_mode = Node.PROCESS_MODE_PAUSABLE; add_child(k); k.bauen(mat, klang, stand.d.bau, nr); kampf = k; kampf_offen = true; anzeige(k); k.vorbei.connect(fertig); k.eingabe = eingabe; grafik(); _maus(true); klang.musik_an("musik_kampf", -9.0)
func fertig(e: Dictionary) -> void:
	kampf_offen = false; var r := stand.eintragen(e, wirt); _maus(false); _zu(); _tafel("Ergebnis", 780, 0.45); menue.ergebnis(e, r, {nochmal = kaempfen.bind(e.nummer), werkstatt = werkstatt})
func pausieren() -> void:
	if menue: return
	_maus(false); get_tree().paused = true; _tafel("Pause", 820)
	menue.pause(kampf != null, {weiter = weiter, neu = _neu, werkstatt = werkstatt, ende = beenden})
func weiter() -> void: _zu(); stand.sichern(); get_tree().paused = false; _maus(kampf != null)
func _neu() -> void: grafik()
# Fenster und Grafikstufe gibt die App vor (Kontext der Grundlage): 0 niedrig (Lenovo), 1 mittel, 2 hoch
func grafik() -> void:
	var g: int = clampi(wirt.Grafik(), 0, 2); var v := get_viewport(); v.msaa_3d = [Viewport.MSAA_DISABLED, Viewport.MSAA_2X, Viewport.MSAA_4X][g]; v.scaling_3d_scale = [0.7, 1.0, 1.0][g]; v.scaling_3d_mode = Viewport.SCALING_3D_MODE_FSR if g == 0 else Viewport.SCALING_3D_MODE_BILINEAR

var ebene: CanvasLayer
func anzeige(k: Kampf) -> void:
	var c := Cockpit.new(); c.bauen(mat); k.cam.add_child(c); k.cockpit = c; c.visible = false
	if ebene: ebene.queue_free()
	ebene = CanvasLayer.new(); add_child(ebene); k.hud = Hud.new(k); ebene.add_child(k.hud)
