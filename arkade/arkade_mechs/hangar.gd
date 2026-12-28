# Hangar: links die Bauplaetze, unten die Teile, rechts Werte und Energie, in der Mitte der Mech.
extends Node3D
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Arena = preload("res://arkade/arkade_mechs/arena.gd")
const Bau = preload("res://arkade/arkade_mechs/bau.gd")
const Chassis = preload("res://arkade/arkade_mechs/chassis.gd")
const Daten = preload("res://arkade/arkade_mechs/daten.gd")
const Eff = preload("res://arkade/arkade_mechs/eff.gd")
const Kampf = preload("res://arkade/arkade_mechs/kampf.gd")
const Klang = preload("res://arkade/arkade_mechs/klang.gd")
const Mech = preload("res://arkade/arkade_mechs/mech.gd")
const Stand = preload("res://arkade/arkade_mechs/stand.gd")
const Stil = preload("res://arkade/arkade_mechs/stil.gd")
const Maler = preload("res://arkade/arkade_mechs/maler.gd")
const Teilbild = preload("res://arkade/arkade_mechs/teilbild.gd")
signal kampf(nr: int)
signal pause
const ROT := Kampf.ROT; const CREME := Kampf.CREME; const SENF := Color(0.62, 0.36, 0.04)
var mat: Material
var klang: Klang
var stand: Stand
var cam: Camera3D
var eff: Eff
var env: Environment
var mech: Mech
var platz := "rahmen"
var wahl := ""
var dreh := 28.0      # schraeg von vorn, damit Gesicht und Armwaffen zu sehen sind
var ziehen := false
var blitz := 0.0
var oben: Control
var maler: Maler      # zeichnet Tafeln, Knoepfe und Karten der Werkstatt in einem Netz (ARK-107)
var knoepfe := {}
var karten: GridContainer
var rechts: Control
var einbau: Button
var wissen: Label
var wissentafel: PanelContainer
var arena_tafel: Control
var gezeigt := ""
func bauen(m: Material, k: Klang, s: Stand, mit_bild := true) -> void:
	mat = m; klang = k; stand = s; cam = Camera3D.new(); add_child(cam); cam.fov = 47; cam.current = true; cam.far = 200; _kamera(0.0)
	eff = Eff.new(); eff.cam = cam; add_child(eff)
	if mit_bild: _halle()
	_flaeche(); _platz("rahmen")
# weit 0: ganzer Platz fuer den Mech; 1: weiter weg, hoeher und weiter rechts, damit er neben der Wissenstafel und ueber zwei Kartenreihen ganz zu sehen ist.
# Haengt nur am gewaehlten Platz, damit das Bild beim Blaettern durch die Karten ruhig bleibt
var weit := 0.0
static func mit_wissen(g: String) -> bool: return Daten.WISSEN.keys().any(func(k): return k == g or k.begins_with(g + ":"))
func _kamera(w: float) -> void:
	weit = w; var u := smoothstep(0.0, 1.0, w)
	cam.look_at_from_position(Vector3(-6.4, 2.9, -13.8).lerp(Vector3(-9.0, 1.7, -20.6), u), Vector3(-0.35, 4.1, 0).lerp(Vector3(-0.35, 2.35, 0), u)); cam.h_offset = -4.6 * u
func dr(p: Vector3, g: float) -> Transform3D: return Transform3D(Basis(Vector3.UP, deg_to_rad(g)), p)
func spot(p: Vector3, z: Vector3, f: Color, e: float, r := 40.0, w := 40.0, sch := true) -> void: Arena.spot(self, p, z, f, e, r, w, sch)
func mensch(b: Bau, t: Transform3D, f: Color, art := 0) -> void:   # Technik-Team 1,8 m, schaut nach -Z
	var h := Color(0.70, 0.48, 0.36); var st := Color(0.09, 0.09, 0.10); var he := Color(0.88, 0.88, 0.86); var X := Vector3(1, 0, 0); var alt := b.fein; b.fein = 1.0
	for x in [-1.0, 1.0]:
		b.zug(t, [[Vector3(x * 0.085, 0.92, 0), 0.095, 0.105], [Vector3(x * 0.10, 0.70, -0.01), 0.088, 0.095], [Vector3(x * 0.105, 0.48, -0.02), 0.064, 0.070], [Vector3(x * 0.11, 0.30, 0.0), 0.066, 0.072], [Vector3(x * 0.11, 0.10, 0.01), 0.052, 0.056]], X, f.darkened(0.3), Bau.GUMMI, 9, 2.2)
		b.zug(t, [[Vector3(x * 0.11, 0.055, 0.075), 0.045, 0.05], [Vector3(x * 0.11, 0.06, -0.02), 0.055, 0.058], [Vector3(x * 0.115, 0.04, -0.14), 0.052, 0.038], [Vector3(x * 0.115, 0.03, -0.185), 0.03, 0.02]], X, st, Bau.GUMMI, 8, 2.4)
	b.loft(t, [[0.86, 0.15, 0.105, 0, 0, 2.4], [0.98, 0.145, 0.10, 0, 0, 2.4], [1.18, 0.175, 0.12, 0, 0, 2.4], [1.36, 0.195, 0.115, 0, 0.005, 2.4], [1.46, 0.12, 0.075, 0, 0.01, 2.2]], f, Bau.GUMMI, 14, 0.02)
	b.loft(t, [[1.12, 0.176, 0.125, 0, 0, 2.4], [1.17, 0.184, 0.129, 0, 0, 2.4]], Color(0.95, 0.80, 0.25), Bau.GUMMI, 14)
	b.loft(t, [[0.93, 0.152, 0.108, 0, 0, 2.4], [0.98, 0.152, 0.106, 0, 0, 2.4]], st, Bau.GUMMI, 12)
	var ho: Array = [[-12, 10, 10, 20], [58, 78, 18, 25], [-10, 20, 105, 150]][art]
	for i in 2:
		var x := -1.0 if i == 0 else 1.0; var a := deg_to_rad(ho[i * 2]); var c := deg_to_rad(ho[i * 2 + 1])
		var S := Vector3(x * 0.205, 1.38, 0.0); var E := S + Vector3(x * 0.05, -cos(a), -sin(a)) * 0.29; var Hd := E + Vector3(-x * 0.03, -cos(c), -sin(c)) * 0.27
		b.zug(t, [[S + Vector3(-x * 0.05, 0.02, 0), 0.055, 0.055], [S, 0.062, 0.064], [S.lerp(E, 0.6), 0.050, 0.052], [E, 0.042, 0.044], [E.lerp(Hd, 0.3), 0.045, 0.045], [Hd, 0.032, 0.032]], X, f, Bau.GUMMI, 9, 2.0)
		b.zug(t, [[Hd, 0.028, 0.026], [Hd.lerp(Hd * 2.0 - E, 0.18), 0.040, 0.026], [Hd.lerp(Hd * 2.0 - E, 0.40), 0.026, 0.018]], X, st, Bau.GUMMI, 8, 2.2)
	b.zug(t, [[Vector3(0, 1.44, 0.01), 0.05, 0.05], [Vector3(0, 1.56, 0.0), 0.046, 0.05]], X, h, Bau.GUMMI, 8, 2.0)
	b.loft(t, [[1.53, 0.045, 0.055, 0, -0.02, 2.1], [1.58, 0.066, 0.082, 0, -0.012, 2.1], [1.66, 0.074, 0.094, 0, 0, 2.1], [1.72, 0.072, 0.092, 0, 0, 2.1]], h, Bau.GUMMI, 12)
	b.loft(t, [[1.690, 0.090, 0.125, 0, -0.018, 2.1], [1.702, 0.086, 0.108, 0, 0, 2.1], [1.76, 0.080, 0.100, 0, 0.004, 2.1], [1.81, 0.052, 0.066, 0, 0.006, 2.1], [1.825, 0.018, 0.024, 0, 0.006, 2.0]], he, Bau.LACK, 14)
	b.fein = alt

func waffenstaender(b: Bau, p: Vector3, g: float, l: Array) -> void:
	var t := dr(p, g); var me := Chassis.new(b, t, ROT, CREME, Kampf.GLUT); me.det = 1
	b.kasten(t * Transform3D(Basis(), Vector3(0, 0.2, 0)), Vector3(8.4, 0.4, 2.0), Color(0.62, 0.36, 0.04), Bau.STREIFEN)
	for x in [-4.0, 4.0]: b.kasten(t * Transform3D(Basis(), Vector3(x, 2.4, 0.6)), Vector3(0.35, 4.6, 0.35), Color(0.32, 0.16, 0.05))
	for y in [2.0, 4.4]: b.kasten(t * Transform3D(Basis(), Vector3(0, y, 0.6)), Vector3(8.2, 0.25, 0.3), Color(0.32, 0.16, 0.05))
	for i in l.size():
		me.waffe(t * Transform3D(Basis(Vector3.UP, deg_to_rad(90)).scaled(Vector3.ONE * 0.95), Vector3(-1.4 + (i % 2) * 4.0, 2.50 if i < 2 else 4.90, 0.2)), l[i])
		if l[i] != "": b.kasten(t * Transform3D(Basis(), Vector3(-1.4 + (i % 2) * 4.0, 2.12 if i < 2 else 4.52, 0.2)), Vector3(0.5, 0.2, 0.9), Color(0.1, 0.1, 0.11), Bau.GUMMI)
# =============================================================== Kulisse (ARK-104)
# Rueckwand, Dachbinder und Waffenstaender stehen weit hinten und bewegen sich nie: sie kommen als Bilder aus einem gemeinsamen
# Atlas (tex/kulisse.png, eine Textur im Material, kein eigener Aufruf) statt als Dreiecke. Das Bild backt
# `--mx kulisse` aus genau diesen echten Teilen (backen = true). Mechs, Menschen, Buehnen und Lichter bleiben echte Koerper.
static var backen := false
const WAND_Z := 18.68      # Bildebene der Rueckwand: vor der Wand (18.7), hinter Lichtbaendern (18.55) und Pfeilern
const STAENDER := [[Vector3(9.5, 0, 12.5), 4.0, ["schiene", "", "gatling", "kanone"]], [Vector3(-5.6, 0, 13.0), -4.0, ["gatling", "kanone", "raketen", "schiene"]]]
# je Bild: Ausschnitt im Atlas (Bildpunkte), Ausschnitt in der Welt (x links, y unten, Breite, Hoehe; Meter, vom Ort aus), Tiefe der Bildebene
const KULISSE := {wand = [Rect2i(0, 0, 240, 1280), Rect2(-3.95, 0, 7.0, 40), 0.0], fahne = [Rect2i(256, 0, 240, 1280), Rect2(-3.95, 0, 7.0, 40), 0.0],
	binder = [Rect2i(512, 0, 512, 180), Rect2(0, 15.0, 8, 2.8125), 0.0],
	staender0 = [Rect2i(512, 192, 448, 288), Rect2(-4.45, 0, 8.9, 5.72), -0.3], staender1 = [Rect2i(512, 496, 448, 288), Rect2(-4.45, 0, 8.9, 5.72), -0.3]}
const KULISSE_GROESSE := Vector2i(1024, 1280)
func _karte(b: Bau, t: Transform3D, k: Array) -> void: var r: Rect2i = k[0]; b.kulisse(t, k[1], Rect2(Vector2(r.position) / Vector2(KULISSE_GROESSE), Vector2(r.size) / Vector2(KULISSE_GROESSE)), k[2])
# Was Tiefe zeigt, bleibt echt: Pfeiler der Rueckwand und Gurte der Dachbinder sieht man von der Seite und von unten
func _kulisse_tief(b: Bau) -> void:
	var tr := Color(0.17, 0.18, 0.21)
	for x in range(-9, 16): b.kasten(Transform3D(Basis(), Vector3(x * 7.0 - 3.5, 20, 18.4)), Vector3(0.9, 40, 0.9), tr, Bau.GUMMI)
	for z in range(0, 4): var zz := 16.0 - z * 8.0; b.kasten(Transform3D(Basis(), Vector3(0, 17.4, zz)), Vector3(120, 0.5, 0.5), tr, Bau.GUMMI); b.kasten(Transform3D(Basis(), Vector3(0, 15.4, zz)), Vector3(120, 0.35, 0.35), tr, Bau.GUMMI)
# Die flachen Teile, aus denen das Bild gebacken wird (Ursprung wie in KULISSE)
func _kulisse_echt(b: Bau, teil := "") -> void:
	var wa := Color(0.30, 0.32, 0.36); var tr := Color(0.17, 0.18, 0.21)
	for x in (range(-9, 16) if teil in ["", "wand"] else []):   # Rueckwand
		b.kasten(Transform3D(Basis(), Vector3(x * 7.0, 20, 19)), Vector3(6.9, 40, 0.6), wa, Bau.GUMMI); b.kasten(Transform3D(Basis(), Vector3(x * 7.0, 1.0, 18.55)), Vector3(6.4, 1.9, 0.3), Color(0.15, 0.16, 0.18), Bau.GUMMI)
	for x in ([-1, 0, 1] if teil in ["", "wand"] else []):  # Fahnen
		b.kasten(Transform3D(Basis(), Vector3(x * 14.0, 10.4, 18.2)), Vector3(4.4, 9.0, 0.1), Color(0.38, 0.04, 0.035), Bau.GUMMI); b.bild(Transform3D(Basis(), Vector3(x * 14.0, 11.4, 18.1)), Vector2(3.4, 3.4), 4); b.kasten(Transform3D(Basis(), Vector3(x * 14.0, 6.6, 18.12)), Vector3(4.4, 0.5, 0.06), Color(0.66, 0.60, 0.45), Bau.GUMMI)
	for z in (range(0, 4) if teil in ["", "binder"] else []):    # Dachbinder
		var zz: float = 16.0 - z * 8.0
		for x in range(-14, 15): b.stab(Vector3(x * 4.0, 15.4, zz), Vector3(x * 4.0 + (2.0 if x % 2 == 0 else -2.0), 17.4, zz), 0.10, tr, Bau.GUMMI, 6)
func _halle() -> void:
	env = Arena.umwelt("empty_warehouse_01.hdr", 1.6, Color(1.0, 0.97, 0.93)); Arena.dunst(env, 0.004, Color(0.25, 0.24, 0.23)); var we := WorldEnvironment.new(); we.environment = env; add_child(we)
	Arena.ebene(self, 120, Arena.boden_mat("hangar_concrete_floor", 0.10, Color(1.08, 1.16, 1.28), 2, 0.4))
	var b := Bau.new()
	b.grob = 0.6; b.schatten = false
	_kulisse_tief(b)
	if backen: _kulisse_echt(b)
	else:      # Kulisse als Bilder aus tex/kulisse.png (ARK-104): Rueckwand, Dachbinder; Lichter bleiben echt, weil sie leuchten
		for x in range(-9, 16): _karte(b, Transform3D(Basis(), Vector3(x * 7.0, 0, WAND_Z)), KULISSE.fahne if x in [-2, 0, 2] else KULISSE.wand)
		for z in range(0, 4):
			for i in 15: _karte(b, Transform3D(Basis(), Vector3(-56.0 + i * 8.0, 0, 16.0 - z * 8.0)), KULISSE.binder)
	for x in range(-9, 16): b.kasten(Transform3D(Basis(), Vector3(x * 7.0, 2.15, 18.6)), Vector3(6.2, 0.10, 0.1), Color(0.35, 0.75, 1.0), Bau.GLAS, 0.01, 1.4)      # Lichtbaender der Rueckwand
	for z in range(0, 4):
		for x in [-1, 0, 1]: b.kasten(Transform3D(Basis(), Vector3(x * 12.0, 14.9, 16.0 - z * 8.0)), Vector3(5.0, 0.18, 0.6), Color(1.0, 0.86, 0.66), Bau.GLAS, 0.01, 6.0)      # Lampen unter den Bindern
	b.grob = 0.0; b.schatten = true
	# Hebebuehne
	b.rohr(Transform3D(Basis(), Vector3(0, 0.22, 0)), 5.6, 5.3, 0.45, Color(0.24, 0.25, 0.27), Bau.LACK, 28); b.rohr(Transform3D(Basis(), Vector3(0, 0.47, 0)), 4.9, 4.9, 0.06, Color(0.34, 0.345, 0.36), Bau.LACK, 28)
	for i in 14: var w := TAU * i / 14.0; b.kasten(Transform3D(Basis(Vector3.UP, -w), Vector3(cos(w), 0, sin(w)) * 5.45 + Vector3(0, 0.30, 0)), Vector3(0.12, 0.12, 0.9), Color(1.0, 0.55, 0.15), Bau.GLAS, 0.01, 4.0)
	# Wartungsbuehnen
	b.grob = 0.25
	for x in [-1, 1]:
		var bx: float = x * 8.6
		b.kasten(Transform3D(Basis(), Vector3(bx, 5.0, 3.0)), Vector3(4.6, 0.26, 3.0), Color(0.24, 0.25, 0.28), Bau.GUMMI); b.kasten(Transform3D(Basis(), Vector3(bx, 5.14, 3.0)), Vector3(4.4, 0.06, 2.8), Color(0.2, 0.2, 0.22), Bau.METALL)
		for q in [[-2.0, 1.7], [2.0, 1.7], [-2.0, 4.3], [2.0, 4.3]]: b.kasten(Transform3D(Basis(), Vector3(bx + q[0], 2.5, q[1])), Vector3(0.28, 5.0, 0.28), Color(0.30, 0.31, 0.33), Bau.GUMMI)
		for y in [0.55, 1.05]: b.kasten(Transform3D(Basis(), Vector3(bx, 5.1 + y, 4.4)), Vector3(4.6, 0.07, 0.07), Color(0.75, 0.45, 0.06)); b.kasten(Transform3D(Basis(), Vector3(bx + x * 2.25, 5.1 + y, 3.0)), Vector3(0.07, 0.07, 2.8), Color(0.75, 0.45, 0.06))
		for q in [-2.25, 0, 2.25]: b.kasten(Transform3D(Basis(), Vector3(bx + q, 5.6, 4.4)), Vector3(0.08, 1.1, 0.08), Color(0.75, 0.45, 0.06))
	b.grob = 0.04
	mensch(b, dr(Vector3(6.9, 5.17, 2.4), 95), Color(0.12, 0.20, 0.34), 1); mensch(b, dr(Vector3(5.6, 0, -5.4), 60), Color(0.12, 0.20, 0.34), 1); mensch(b, dr(Vector3(-7.4, 5.17, 2.6), -70), Color(0.40, 0.22, 0.06), 0)
	if backen: b.grob = 0.2; b.fein = 0.5; for q in STAENDER: waffenstaender(b, q[0], q[1], q[2])
	else:
		for i in 2: var q: Array = STAENDER[i]; _karte(b, dr(q[0], q[1]), KULISSE["staender%d" % i])
	b.fein = 1.0; b.grob = 0.0
	for q in [[-7.6, -2.4, 20.0, ROT], [7.0, -4.2, -25.0, Color(0.10, 0.22, 0.38)]]:   # Werkzeugwagen
		var t := dr(Vector3(q[0], 0, q[1]), q[2]); b.kasten(t * Transform3D(Basis(), Vector3(0, 0.75, 0)), Vector3(1.7, 1.1, 0.9), q[3]); b.kasten(t * Transform3D(Basis(), Vector3(0, 1.34, 0)), Vector3(1.8, 0.08, 1.0), Color(0.4, 0.4, 0.42), Bau.METALL)
		for x in [-0.65, 0.65]:
			for z in [-0.3, 0.3]: b.rohr(t * Transform3D(Basis(Vector3.BACK, PI / 2), Vector3(x, 0.13, z)), 0.13, 0.13, 0.1, Color(0.06, 0.06, 0.06), Bau.GUMMI, 10)
		for y in 3: b.kasten(t * Transform3D(Basis(), Vector3(0, 0.45 + y * 0.32, -0.46)), Vector3(1.5, 0.26, 0.04), q[3].lightened(0.1))
	spot(Vector3(-6, 14.6, -9), Vector3(0, 3.4, 0), Color(1.0, 0.86, 0.70), 40, 34, 32); spot(Vector3(9, 13, 9), Vector3(0, 5, 0), Color(0.55, 0.72, 1.0), 30, 30, 36, false); spot(Vector3(0, 9, 2), Vector3(0, 10, 19), Color(1.0, 0.8, 0.6), 9, 40, 60, false); spot(Vector3(-13, 6, -10), Vector3(0, 4, 0), Color(1.0, 0.6, 0.35), 9, 30, 40, false)
	b.rein(self, mat)

# =============================================================== Mech auf der Buehne
func zeigen(b: Dictionary, funkt := false) -> void:
	var n := str(b)
	if n == gezeigt: return
	gezeigt = n
	if mech: mech.queue_free()
	mech = Mech.new(); add_child(mech); mech.position = Vector3(0, 0.5, 0); mech.kurs = deg_to_rad(dreh); mech.rumpf = mech.kurs; mech.aufbauen(b.merged({det = 1}), ROT, CREME, Kampf.GLUT, mat, 1.0, 0.8, 18000)
	_haltung(0.0)
	if funkt: blitz = 1.0
func _haltung(dt: float) -> void:
	if mech == null: return
	mech.kurs = deg_to_rad(dreh); mech.rumpf = mech.kurs + 0.12 * sin(mech.zeit * 0.4); mech.zeit += dt; mech.basis = Basis(Vector3.UP, mech.kurs)
	for i in mech.fuss.size(): mech.fuss[i].p = mech._heim(i) ; mech.fuss[i].p.y = 0.5; mech.fuss[i].yaw = mech.kurs; mech.fuss[i].steht = true
	mech.bewegen(maxf(dt, 0.0001), mech.global_position + Basis(Vector3.UP, mech.rumpf) * Vector3(0, 3.2, -14))
func _process(dt: float) -> void:
	if mech == null: return
	var soll := 1.0 if spalten(karten.get_child_count()) < karten.get_child_count() or mit_wissen(Daten.GRUPPE[platz]) else 0.0
	if weit != soll: _kamera(move_toward(weit, soll, dt * 4.0))
	if not ziehen: dreh += (get_parent().wirt.Blick() as Vector2).x * dt * 120.0
	_haltung(dt); eff.tick(dt)
	if blitz > 0.0:
		blitz -= dt * 1.8; var o := _bauort()
		if randf() < 0.7: eff.funken(o + Eff.zuf(0.4), Vector3(0, 0.4, -0.3), 5, Color(1.0, 0.62, 0.22), 5.0); eff.teilchen(o, Vector3.ZERO, 1.0, 1.1, Color(0.65, 0.82, 1.0), 4.0, 2, 0.05); eff.blitz(o + Vector3(0, 0.4, -1.0), Color(0.6, 0.8, 1.0), 6.0, 7.0, 0.1)
	for q in [[Vector3(-6, 14.6, 0), Vector3(-1.5, 0.5, 0.5), 4.6], [Vector3(12, 14.6, 8), Vector3(11, 0, 9), 4.0]]: eff.strahl(q[0], q[1], q[2], Color(0.05, 0.043, 0.033), 1.0, 5)
	eff.zeichnen()
func _bauort() -> Vector3:
	var p := platz
	if p.begins_with("arm"): return mech.muendung(p) if mech.punkte.has(p) else mech.global_position + Vector3(0, 4, 0)
	if p.begins_with("schulter") and mech.nr.has(p): return mech.global_transform * mech.L[mech.nr[p]].origin
	if p == "unten": return mech.global_position + Vector3(0, 1.6, 0) + mech.vorn()
	return mech.global_position + Vector3(0, mech.rumpfhoehe(), 0) + mech.vorn() * 1.3

# =============================================================== Oberflaeche
func _label(t: String, g: int, f := Stil.C, dick := 2) -> Label:
	var l := Label.new(); l.text = t; l.add_theme_font_override("font", [Stil.f1, Stil.f1, Stil.f2, Stil.f3][dick]); l.add_theme_font_size_override("font_size", g); l.add_theme_color_override("font_color", f); l.mouse_filter = Control.MOUSE_FILTER_IGNORE; return l
func _knopf(t: String, g := 24, gold := false) -> Button:
	var b := Button.new(); b.text = t; b.add_theme_font_size_override("font_size", g); b.add_theme_font_override("font", Stil.f3 if gold else Stil.f2)
	if gold:
		b.add_theme_stylebox_override("normal", Stil.tafel(16, Stil.O, Stil.O)); b.add_theme_stylebox_override("hover", Stil.tafel(16, Color("ffc878"), Color.WHITE)); b.add_theme_stylebox_override("pressed", Stil.tafel(16, Color("e0912a"), Color.WHITE)); b.add_theme_stylebox_override("focus", Stil.tafel(16, Color(0, 0, 0, 0), Color.WHITE, 4))
		for q in ["font_color", "font_hover_color", "font_focus_color", "font_pressed_color"]: b.add_theme_color_override(q, Color(0.08, 0.06, 0.03))
	b.mouse_entered.connect(func(): if not b.disabled: klang.spiel("klick", -20.0)); return b
func _flaeche() -> void:
	var cl := CanvasLayer.new(); add_child(cl); oben = Control.new(); oben.theme = Stil.thema(); oben.set_anchors_preset(Control.PRESET_FULL_RECT); cl.add_child(oben); maler = Maler.new(oben, 0); oben.gui_input.connect(_maus)
	var l := PanelContainer.new(); l.position = Vector2(28, 24); l.custom_minimum_size = Vector2(326, 0); oben.add_child(l); var v := VBoxContainer.new(); v.add_theme_constant_override("separation", 7); l.add_child(v); var kopf := HBoxContainer.new(); v.add_child(kopf); var titel := _label("Werkstatt", 36, Stil.C, 3); titel.size_flags_horizontal = Control.SIZE_EXPAND_FILL; kopf.add_child(titel)
	var ps := _knopf("Pause", 21); ps.name = "Pause"; ps.custom_minimum_size = Vector2(92, 50); ps.pressed.connect(func(): klang.spiel("klick", -8.0); pause.emit()); kopf.add_child(ps)      # sonst kaeme man mit dem Finger nicht an Lautstaerke und Beenden
	for p in Daten.PLAETZE:
		var b := _knopf("", 24); b.custom_minimum_size = Vector2(290, 66); b.pressed.connect(func(): klang.spiel("klick", -8.0); _platz(p)); v.add_child(b); knoepfe[p] = b
		var a := _label(Daten.PLATZNAME[p], 19, Stil.M); a.position = Vector2(18, 7); b.add_child(a); var n := _label("", 25, Stil.C, 3); n.position = Vector2(18, 28); n.name = "Teil"; b.add_child(n)
	rechts = Control.new(); rechts.set_anchors_preset(Control.PRESET_TOP_RIGHT); rechts.position = Vector2(-420, 112); rechts.custom_minimum_size = Vector2(392, 720); rechts.size = Vector2(392, 720); rechts.mouse_filter = Control.MOUSE_FILTER_STOP; maler.malen(rechts, _rechts_malen); oben.add_child(rechts)
	einbau = _knopf("Einbauen", 29, true); einbau.position = Vector2(24, 628); einbau.size = Vector2(344, 66); einbau.pressed.connect(_einbauen); rechts.add_child(einbau)
	var geld := Control.new(); geld.set_anchors_preset(Control.PRESET_TOP_RIGHT); geld.position = Vector2(-640, 24); geld.size = Vector2(612, 70); geld.name = "Geld"; maler.malen(geld, _geld_malen); geld.mouse_filter = Control.MOUSE_FILTER_IGNORE; oben.add_child(geld)
	karten = GridContainer.new(); karten.set_anchors_preset(Control.PRESET_CENTER_BOTTOM); karten.add_theme_constant_override("h_separation", 12); karten.add_theme_constant_override("v_separation", 10); karten.grow_horizontal = Control.GROW_DIRECTION_BOTH; karten.grow_vertical = Control.GROW_DIRECTION_BEGIN; karten.position = Vector2(-32, -24); karten.mouse_filter = Control.MOUSE_FILTER_IGNORE; oben.add_child(karten)
	var z := _knopf("Zur Arena", 36, true); z.name = "Arena"; z.set_anchors_preset(Control.PRESET_BOTTOM_RIGHT); z.position = Vector2(-420, -124); z.size = Vector2(392, 96); z.pressed.connect(func(): klang.spiel("klick", -4.0); _arena_auf()); oben.add_child(z)
	wissentafel = PanelContainer.new(); wissentafel.position = Vector2(382, 24); wissentafel.custom_minimum_size = Vector2(560, 0); wissentafel.mouse_filter = Control.MOUSE_FILTER_IGNORE; oben.add_child(wissentafel); var w := VBoxContainer.new(); w.mouse_filter = Control.MOUSE_FILTER_IGNORE; wissentafel.add_child(w); w.add_child(_label("Hast du schon gewusst?", 24, Stil.O, 3)); wissen = _label("", 22, Stil.C, 1); wissen.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART; wissen.custom_minimum_size = Vector2(524, wissenshoehe()); w.add_child(wissen)
	oben.get_node("Arena").set_meta("fokus", true); auffrischen()
# Tafeln haben feste Groesse nach dem laengsten Text (ARK-59)
static func wissenshoehe() -> float:
	var h := 0.0
	for t in Daten.WISSEN.values(): h = maxf(h, Stil.f1.get_multiline_string_size(t, HORIZONTAL_ALIGNMENT_LEFT, 524, 22).y)
	return ceilf(h + 3.0 * h / Stil.f1.get_height(22))      # Label setzt 3 Punkte zwischen die Zeilen
func _maus(e: InputEvent) -> void:
	if e is InputEventMouseButton and e.button_index == MOUSE_BUTTON_LEFT: ziehen = e.pressed
	elif e is InputEventMouseMotion and ziehen: dreh += e.relative.x * 0.35
# Steuerkreuz oder Pfeiltasten ohne gewaehlten Knopf (Starttafel oder Pause gerade zu): der gewaehlte Platz bekommt die Auswahl, sonst kaeme man ohne Maus nicht weiter
func _unhandled_input(e: InputEvent) -> void:
	if get_viewport().gui_get_focus_owner() == null:
		for r in ["ui_up", "ui_down", "ui_left", "ui_right"]:
			if e.is_action_pressed(r): (arena_tafel.find_next_valid_focus() if arena_tafel else knoepfe[platz]).grab_focus(); get_viewport().set_input_as_handled(); return
	if e.is_action_pressed(get_parent().aktion("pause")) or e.is_action_pressed("ui_cancel"):
		zurueck(); get_viewport().set_input_as_handled()
func zurueck() -> void:
	if arena_tafel: _arena_zu()
	else: pause.emit()
func auffrischen() -> void:
	for p in knoepfe:
		(knoepfe[p].get_node("Teil") as Label).text = Daten.teil(p, stand.d.bau[p]).n
		knoepfe[p].add_theme_stylebox_override("normal", Stil.tafel(16, Color(0.30, 0.20, 0.08, 0.92), Stil.O) if p == platz else Stil.tafel(16, Color(0.10, 0.13, 0.17, 0.92)))
	rechts.queue_redraw(); (oben.get_node("Geld") as Control).queue_redraw()
# Bilder festhalten: ein nur kurz geladenes Bild ist beim Zeichnen schon wieder weg
var bilder := {}
func bildvon(f: String) -> Texture2D:
	if not bilder.has(f): bilder[f] = Teilbild.bild(f)      # Teilbilder aus dem gemeinsamen Atlas
	return bilder[f]
func bildname(p: String, k: String) -> String:
	if k == "": return ""
	if p in ["motor", "steuerung", "zielhilfe", "panzer"]: return "res://arkade/arkade_mechs/tex/teil_%s.png" % p
	return "res://arkade/arkade_mechs/tex/teil_%s.png" % k
# Ab acht Teilen zwei Reihen, sonst werden die Karten zu schmal fuer ihre Namen
static func spalten(n: int) -> int: return n if n < 8 else (n + 1) / 2
static func kartenname(t: Dictionary, g: int, br: float) -> String: return t.n if Stil.breite(t.n, g, 3) <= br - 8.0 else t.get("kurz", t.n)      # schmale Karte: Kurzname, der ganze Name steht rechts in der Tafel
static func kartenbreite(n: int) -> float: return minf(268.0, (1112.0 - 12.0 * (spalten(n) - 1)) / spalten(n))
func _platz(p: String, fokus := true) -> void:
	platz = p; wahl = stand.d.bau[p]
	for c in karten.get_children(): karten.remove_child(c); c.queue_free()
	var alle: Dictionary = Daten.waehlbar(Daten.GRUPPE[p], stand.d.bau.rahmen, p); var br := kartenbreite(alle.size()); karten.columns = spalten(alle.size())
	for k in alle:
		var b := _knopf(""); b.custom_minimum_size = Vector2(br, 178); b.name = "k_" + (k if k != "" else "leer"); b.pressed.connect(func(): klang.spiel("klick", -8.0); _waehlen(k)); maler.malen(b, _karte_malen.bind(k)); karten.add_child(b)
	_waehlen(wahl); auffrischen()
	if fokus and knoepfe[p].is_inside_tree() and Input.get_connected_joypads().size() > 0: knoepfe[p].grab_focus()
func _karte_malen(fl: Object, b: Button, k: String) -> void:
	var t := Daten.teil(platz, k); var W := b.size.x; var f := bildname(platz, k); var g1 := 25 if W > 170 else 19; var g2 := 21 if W > 170 else 18; var hat := Daten.frei(stand.d.lager, stand.d.bau, platz, k); var ist: bool = stand.d.bau[platz] == k
	if k == wahl: fl.tafel(Stil.tafel(16, Color(0.30, 0.20, 0.08, 0.55), Stil.O, 3), Rect2(Vector2.ZERO, b.size))
	if f != "":
		var x := bildvon(f); var h := 74.0; var w := h * x.get_width() / x.get_height()
		fl.bild(x, Rect2(W * 0.5 - w * 0.5, 8, w, h), Color.WHITE if hat or ist else Color(0.75, 0.75, 0.75))
	Stil.text(fl, Vector2(4, 106), kartenname(t, g1, W), g1, Stil.C, 3, W - 8, HORIZONTAL_ALIGNMENT_CENTER)
	if t.has("werte"):
		for i in 3:
			Stil.text(fl, Vector2(18, 128 + i * 19), ["Tempo", "Panzer", "Verbrauch"][i], 18, Stil.M)
			for q in 5: fl.rechteck(Rect2(110 + q * 28, 119 + i * 19, 24, 7), ([Stil.G, Stil.C, Stil.B][i] if q < t.werte[i] else Color(1, 1, 1, 0.15)))
	else:
		var u := ""
		if t.has("e"): u = "Energie %d" % t.e if t.e > 0 else ""
		elif t.has("liefert"): u = "liefert %d" % t.liefert
		elif t.has("raum"): u = "Motor bis Stufe %d" % t.raum
		elif t.has("stufe"): u = "+%d %% Panzer" % (t.stufe * 8) if t.stufe > 0 else ""
		Stil.text(fl, Vector2(4, 133), u, g2, Stil.B, 2, W - 8, HORIZONTAL_ALIGNMENT_CENTER)
		var pr := "eingebaut" if ist else ("im Lager" if hat else "%s Kronen" % Stil.geld(t.k)); Stil.text(fl, Vector2(4, 161), pr, g2, Stil.G if ist else (Stil.C if hat else Stil.O), 2, W - 8, HORIZONTAL_ALIGNMENT_CENTER)
		if t.has("sa"): fl.kreis(Vector2(W - 14, 14), 6, Daten.ARTEN[t.sa].f)
func _probebau() -> Dictionary: return stand.plan(platz, wahl)
func _waehlen(k: String) -> void:
	wahl = k; zeigen(_probebau())
	for c in karten.get_children(): c.queue_redraw()
	var ist: bool = stand.d.bau[platz] == k; var h := stand.hindernis(platz, k); var hat := Daten.frei(stand.d.lager, stand.d.bau, platz, k)
	einbau.disabled = ist or h != ""; einbau.text = "Eingebaut" if ist else ("Einbauen" if hat else "Kaufen und einbauen")
	var g: String = Daten.GRUPPE[platz]; wissen.text = Daten.WISSEN.get(g + ":" + k, Daten.WISSEN.get(g, "")); wissentafel.visible = wissen.text != ""
	rechts.queue_redraw()
func _einbauen() -> void:
	if stand.einbauen(platz, wahl): klang.spiel("einbau", 0.0); blitz = 1.0; auffrischen(); _waehlen(wahl)
func _geld_malen(fl: Object, c: Control) -> void:
	fl.tafel(Stil.tafel(20), Rect2(Vector2.ZERO, c.size)); var x := 26.0
	for q in [["Kronen", stand.d.kronen], ["Stahl", stand.d.stahl], ["Kupfer", stand.d.kupfer]]:
		Stil.text(fl, Vector2(x, 45), q[0], 27); Stil.text(fl, Vector2(x + Stil.breite(q[0], 27) + 10, 45), Stil.geld(int(q[1])), 28, Stil.O, 3); x += 212
func _rechts_malen(fl: Object, c: Control) -> void:
	fl.tafel(Stil.tafel(), Rect2(Vector2.ZERO, c.size)); var t := Daten.teil(platz, wahl); var alt := Daten.werte(stand.d.bau); var neu := Daten.werte(_probebau()); var f := bildname(platz, wahl)
	if f != "": var x := bildvon(f); var h := 104.0; var w := h * x.get_width() / x.get_height(); fl.bild(x, Rect2(196 - w * 0.5, 14, w, h))
	if t.has("sa"): fl.kreis(Vector2(34, 36), 8, Daten.ARTEN[t.sa].f); Stil.text(fl, Vector2(50, 43), Daten.ARTEN[t.sa].n, 21, Daten.ARTEN[t.sa].f)
	Stil.text(fl, Vector2(24, 150), (Daten.PLATZNAME[platz] + " " if t.n.begins_with("Stufe") else "") + (t.n if t.n != "leer" else "Platz frei lassen"), 32, Stil.C, 3)
	fl.mehrzeilig(Stil.f1, Vector2(24, 178), t.t, 346, 21, 2, Stil.M)
	# Energie: was der Motor liefert, was die Teile brauchen
	var y := 222.0; var zu: bool = neu.rest < 0; fl.tafel(Stil.tafel(14, Color(0.10, 0.20, 0.30, 0.75) if not zu else Color(0.35, 0.08, 0.05, 0.8), Color(0.35, 0.65, 0.9, 0.5) if not zu else Stil.R), Rect2(24, y, 344, 118))
	Stil.text(fl, Vector2(40, y + 32), "Energie", 25, Stil.C, 3); Stil.text(fl, Vector2(170, y + 32), "%d von %d" % [neu.verbrauch, neu.liefert], 25, Stil.C if not zu else Stil.R, 3, 182, HORIZONTAL_ALIGNMENT_RIGHT)
	var br := 312.0 / maxf(neu.liefert, neu.verbrauch); var x := 40.0; fl.rechteck(Rect2(40, y + 46, 312, 16), Color(1, 1, 1, 0.13)); var i := 0
	for q in [neu.e_unten, neu.e_waffen, neu.e_module]: fl.rechteck(Rect2(x, y + 46, maxf(q * br - 2.0, 0.0), 16), [Color("4b9fe0"), Color("58c1ff"), Color("a5dcff")][i]); x += q * br; i += 1
	if zu: fl.rechteck(Rect2(40 + neu.liefert * br, y + 46, (neu.verbrauch - neu.liefert) * br, 16), Stil.R)
	Stil.text(fl, Vector2(40, y + 96), "Unterteil %d" % neu.e_unten, 19, Stil.M); Stil.text(fl, Vector2(146, y + 96), "Waffen %d" % neu.e_waffen, 19, Stil.M); Stil.text(fl, Vector2(236, y + 96), "Module %d" % neu.e_module, 19, Stil.M)
	y = 372.0
	for q in [["Feuerkraft", "feuerkraft", 150.0, "%d", 1.0, false], ["Panzerung", "panzerung", 2100.0, "%d", 1.0, false], ["Tempo", "tempo", 16.0, "%d km/h", 3.6, false], ["Hitze", "hitze", 100.0, "%d %%", 1.0, true]]:
		var a: float = alt[q[1]]; var n: float = neu[q[1]]; Stil.text(fl, Vector2(24, y), q[0], 23); Stil.text(fl, Vector2(200, y), q[3] % roundi(n * q[4]), 23, Stil.C, 3, 168, HORIZONTAL_ALIGNMENT_RIGHT)
		Stil.balken(fl, Rect2(24, y + 10, 344, 11), minf(a, n) / q[2], Stil.C)
		if absf(a - n) > 0.01: var besser: bool = (n > a) != q[5]; fl.rechteck(Rect2(24 + 344 * minf(minf(a, n) / q[2], 1.0), y + 10, 344 * absf(clampf(a / q[2], 0, 1) - clampf(n / q[2], 0, 1)), 11), Stil.G if besser else Stil.R)
		y += 50.0
	var hin := stand.hindernis(platz, wahl)
	if hin != "": fl.mehrzeilig(Stil.f2, Vector2(24, 586), hin, 346, 22, 2, Stil.R)
	elif not Daten.frei(stand.d.lager, stand.d.bau, platz, wahl):
		Stil.text(fl, Vector2(24, 594), "%s Kronen" % Stil.geld(t.k), 25, Stil.O, 3); var r := []
		if t.s > 0: r.append("%d Stahl" % t.s)
		if t.get("c", 0) > 0: r.append("%d Kupfer" % t.c)
		Stil.text(fl, Vector2(180, 594), "   ".join(r), 25, Stil.O, 3, 188, HORIZONTAL_ALIGNMENT_RIGHT)

# =============================================================== Arena-Auswahl und Bestenliste
const TAFELHOEHE := 852.0      # Gegnerwahl und Bestenliste gleich gross; 852 = hoechste Bestenliste mit MSDF-Schrift (ARK-107), vorher 844
# Die Werkstatt-Tafeln treten zurueck, solange Gegnerwahl oder Bestenliste offen ist (sonst liegt Schrift auf Schrift)
func _werkstatt_sichtbar(an: bool) -> void:
	for c in oben.get_children():      # ausgeblendet statt durchsichtig: Durchsichtiges kostet trotzdem Zeichenaufrufe (ARK-107)
		if c == arena_tafel: continue
		if not an and not c.has_meta("war_sichtbar"): c.set_meta("war_sichtbar", c.visible); c.visible = false
		elif an and c.has_meta("war_sichtbar"): c.visible = c.get_meta("war_sichtbar"); c.remove_meta("war_sichtbar")
		c.focus_behavior_recursive = Control.FOCUS_BEHAVIOR_INHERITED if an else Control.FOCUS_BEHAVIOR_DISABLED
func auswahl(an: bool) -> void: oben.focus_behavior_recursive = Control.FOCUS_BEHAVIOR_INHERITED if an else Control.FOCUS_BEHAVIOR_DISABLED
func _arena_zu() -> void:
	if arena_tafel: arena_tafel.queue_free(); arena_tafel = null
	_werkstatt_sichtbar(true)
	for n in ["Arena"]: oben.get_node(n).grab_focus.call_deferred()
func _arena_auf(bestenliste := false) -> void:
	if arena_tafel: arena_tafel.queue_free()
	zeigen(stand.d.bau); wahl = stand.d.bau[platz]; _waehlen(wahl)
	arena_tafel = ColorRect.new(); (arena_tafel as ColorRect).color = Color(0.01, 0.015, 0.02, 0.72); arena_tafel.set_anchors_preset(Control.PRESET_FULL_RECT); _werkstatt_sichtbar(false); oben.add_child(arena_tafel); Maler.new(arena_tafel, 10)
	var mi := CenterContainer.new(); mi.set_anchors_preset(Control.PRESET_FULL_RECT); arena_tafel.add_child(mi); var v := VBoxContainer.new(); v.add_theme_constant_override("separation", 20); mi.add_child(v)
	var kopf := HBoxContainer.new(); v.add_child(kopf); var u := _label("Bestenliste" if bestenliste else "Wähle deinen Gegner", 46, Stil.C, 3); u.size_flags_horizontal = Control.SIZE_EXPAND_FILL; kopf.add_child(u)
	var um := _knopf("Gegner" if bestenliste else "Bestenliste", 26); um.custom_minimum_size = Vector2(210, 60); um.pressed.connect(func(): klang.spiel("klick", -8.0); _arena_auf(not bestenliste)); kopf.add_child(um); var zu := _knopf("Zurück", 26); zu.custom_minimum_size = Vector2(160, 60); zu.pressed.connect(func(): klang.spiel("klick", -8.0); _arena_zu()); kopf.add_child(zu)
	var h := HBoxContainer.new(); h.add_theme_constant_override("separation", 20); v.add_child(h)
	if bestenliste:
		_liste(h, liste_nr)
		um.grab_focus(); return
	_gegnerwahl(h, clampi(gegner_nr if gegner_nr >= 0 else int(stand.d.siege), 0, Daten.GEGNER.size() - 1))
var gegner_nr := -1      # zuletzt angesehener Gegner, -1 = der naechste der Leiter
func _gegner_waehlen(h: Control, i: int) -> void:
	klang.spiel("klick", -8.0); gegner_nr = i
	for c in h.get_children(): h.remove_child(c); c.queue_free()
	_gegnerwahl(h, i)
# Links die Leiter von unten nach oben, rechts der gewaehlte Gegner mit Bild, Bauplan und Schwaechen
func _gegnerwahl(h: Control, n: int) -> void:
	var siege := int(stand.d.siege); var l := VBoxContainer.new(); l.add_theme_constant_override("separation", 6); h.add_child(l)
	for i in Daten.GEGNER.size():
		var g: Dictionary = Daten.GEGNER[i]; var k := _knopf("%d  %s" % [g.rang, g.name], 22); k.alignment = HORIZONTAL_ALIGNMENT_LEFT; k.name = "gegner%d" % i; k.custom_minimum_size = Vector2(300, 54); k.toggle_mode = true; k.button_pressed = i == n
		if i > siege: k.modulate = Color(1, 1, 1, 0.45)
		k.pressed.connect(_gegner_waehlen.bind(h, i)); l.add_child(k)
	var d: Dictionary = Daten.GEGNER[n]; var offen: bool = n <= siege; var p := PanelContainer.new(); p.custom_minimum_size = Vector2(1244, TAFELHOEHE); h.add_child(p); var w := VBoxContainer.new(); w.add_theme_constant_override("separation", 10); p.add_child(w)
	w.add_child(_label("Rang %d · %s" % [d.rang, d.ort], 25, Stil.O)); w.add_child(_label(d.name, 48, Stil.C, 3))
	var bi := TextureRect.new(); bi.texture = bildvon("res://arkade/arkade_mechs/tex/gegner%d.png" % n); bi.custom_minimum_size = Vector2(1180, 318); bi.expand_mode = TextureRect.EXPAND_IGNORE_SIZE; bi.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED; w.add_child(bi)
	if not offen: bi.modulate = Color(0.12, 0.12, 0.14)
	var tx := _label(d.text if offen else "Besiege zuerst %s." % Daten.GEGNER[n - 1].name, 24, Stil.C, 1); tx.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART; tx.custom_minimum_size = Vector2(1180, 64); w.add_child(tx)
	if offen:
		var te := []
		for q in ["arm0", "arm1", "schulter0", "schulter1"]:
			if d.bau[q] != "" and not te.has(Daten.teil(q, d.bau[q]).n): te.append(Daten.teil(q, d.bau[q]).n)
		var sp := GridContainer.new(); sp.columns = 2; sp.add_theme_constant_override("h_separation", 24); sp.add_theme_constant_override("v_separation", 6); w.add_child(sp)
		for z in [["Bauplan", "%s, %s" % [Daten.teil("rahmen", d.bau.rahmen).n, Daten.teil("unten", d.bau.unten).n]], ["Teile", ", ".join(te)], ["Schild", "", Daten.GEGEN_SCHILD.get(Daten.schildart(d.bau), {}), Daten.SCHILDNAME[Daten.schildart(d.bau)]], ["Panzerung", "", Daten.GEGEN_PANZER[d.panzer], Daten.PANZERNAME[d.panzer]], ["Angriffe", d.mustertext], ["Preis", "%s Kronen, %d Stahl, %d Kupfer" % [Stil.geld(d.preis), d.stahl, d.kupfer]], ["Bestzeit", _best(n)]]:
			var r := HBoxContainer.new(); r.custom_minimum_size = Vector2(578, 0); sp.add_child(r); var a := _label(z[0], 22, Stil.M); a.custom_minimum_size = Vector2(118, 0); r.add_child(a)
			if z.size() > 2:      # Schwaeche in der Farbe der Schadensart
				r.add_child(_label(z[3] + ("," if not z[2].is_empty() else ""), 22))
				for q in Daten.schwaeche(z[2], 1.25).slice(0, 2): r.add_child(_label("%s %s" % [Daten.ARTEN[q[0]].n, Daten.mal(q[1])], 22, Daten.ARTEN[q[0]].f, 3))
				continue
			var b := _label(z[1], 22); b.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART; b.custom_minimum_size = Vector2(450, 0); r.add_child(b)
	var f := Control.new(); f.size_flags_vertical = Control.SIZE_EXPAND_FILL; w.add_child(f)
	var k := _knopf("Kämpfen" if offen else "Gesperrt", 30, offen); k.name = "kampf%d" % n; k.disabled = not offen; k.custom_minimum_size = Vector2(0, 70); k.pressed.connect(func(): klang.spiel("klick", 0.0); gegner_nr = -1; kampf.emit(n)); w.add_child(k)
	(k if offen else l.get_child(n)).grab_focus.call_deferred()
func _best(n: int) -> String:
	var e: Dictionary = get_parent().wirt.Eigen(n)
	return "%s, Platz %d" % [Stil.zeit(e.best), e.platz] if e.best > 0 and e.platz > 0 else (Stil.zeit(e.best) if e.best > 0 else "noch keine")
var liste_nr := 0
func _liste_waehlen(h: Control, i: int) -> void:
	klang.spiel("klick", -8.0)
	for c in h.get_children(): h.remove_child(c); c.queue_free()
	_liste(h, i)
# Bestenliste der Grundlage (ARK-39): links die Kaempfe und die ganze Leiter, rechts die Tabelle des gewaehlten
func _liste(h: Control, n: int) -> void:
	liste_nr = n; var w: Node = get_parent().wirt
	var l := VBoxContainer.new(); l.add_theme_constant_override("separation", 6); h.add_child(l)
	for i in Daten.GEGNER.size() + 1:
		var k := _knopf(Daten.GEGNER[i].name if i < Daten.GEGNER.size() else "Ganze Leiter", 22); k.custom_minimum_size = Vector2(300, 54); k.toggle_mode = true; k.button_pressed = i == n
		k.pressed.connect(_liste_waehlen.bind(h, i)); l.add_child(k)
	var p := PanelContainer.new(); p.custom_minimum_size = Vector2(1244, TAFELHOEHE); h.add_child(p); var v := VBoxContainer.new(); v.add_theme_constant_override("separation", 10); p.add_child(v)
	v.add_child(_label(Daten.GEGNER[n].name if n < Daten.GEGNER.size() else "Ganze Leiter", 34, Stil.C, 3)); v.add_child(_label("Zeit je Kampf, Fehlversuche zählen mit" if n < Daten.GEGNER.size() else "alle Kämpfe hintereinander, Fehlversuche zählen mit", 20, Stil.M))
	v.add_child(w.Tafel(n, 28, 0))
