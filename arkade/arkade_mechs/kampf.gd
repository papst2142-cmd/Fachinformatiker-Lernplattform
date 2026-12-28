# Ein Kampf: Arena, zwei Mechs, Geschosse, Angriffsbahnen, Kamera.
extends Node3D
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Arena = preload("res://arkade/arkade_mechs/arena.gd")
const Daten = preload("res://arkade/arkade_mechs/daten.gd")
const Eff = preload("res://arkade/arkade_mechs/eff.gd")
const Ki = preload("res://arkade/arkade_mechs/ki.gd")
const Mech = preload("res://arkade/arkade_mechs/mech.gd")
const Schilde = preload("res://arkade/arkade_mechs/schilde.gd")
signal vorbei(ergebnis: Dictionary)
const ROT := Color(0.46, 0.055, 0.04); const CREME := Color(0.66, 0.63, 0.55); const GLUT := Color(1.0, 0.55, 0.16)
var mat: Material
var klang: Node
var arena: Arena
var spieler: Mech
var gegner: Mech
var ki: Ki
var nummer := 0
var d: Dictionary
var eff: Eff
var cam: Camera3D
var hud: Control
var cockpit: Node3D
var geschosse := []
var bahnen := []
var bahnnetz: MeshInstance3D
var schilde := []                 # [Mech, Netz, Werkstoff]
var truemmer := []
var phase := "tor"
var uhr := 0.0
var zeit := 0.0                   # Kampfzeit
var gier := 0.0; var nick := -0.05   # Blickrichtung
var innen := false                # Sicht: false = von hinten, true = Cockpit
var wackel := 0.0
var ziel := Vector3.ZERO
var ziel_gegner := false
var eingabe: Callable             # liefert je Takt die Eingabe des Spielers
var notaus_zahl := 0
var schwere := 0                  # eingesteckte Bahnen (Pruefung)
var knapp := 0
var getrennt := 0
var tempo := 1.0
var treffer_zeichen := 0.0
var meldung := ""; var meldung_t := 0.0
var schaden_ri := 0.0; var schaden_t := 0.0
var staubt := 0.0
var fein_s := 0.8; var fein_g := 0.6
const GRENZE_S := 14000; const GRENZE_G := 10500      # Dreiecke je Mech, damit das ganze Bild mit Schatten unter 40 000 bleibt
var bilanz := {aus = 0.0, ein = 0.0}

func bauen(material: Material, ton: Node, bau: Dictionary, nr: int, mit_bild := true) -> void:
	mat = material; klang = ton; nummer = nr; d = Daten.GEGNER[nr]
	arena = Arena.new(); add_child(arena)
	if mit_bild: arena.bauen(mat, d.get("halle", 0))
	if d.has("saeulen"): arena.saeulen_setzen(d.saeulen)
	cam = Camera3D.new(); add_child(cam); cam.far = 400; cam.near = 0.05; cam.fov = 60; cam.current = true
	eff = Eff.new(); eff.cam = cam; add_child(eff)
	bahnnetz = MeshInstance3D.new(); bahnnetz.mesh = ArrayMesh.new(); var sm := ShaderMaterial.new(); sm.shader = load("res://arkade/arkade_mechs/s/linie.gdshader"); bahnnetz.material_override = sm; bahnnetz.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; add_child(bahnnetz)
	spieler = Mech.new(); add_child(spieler); spieler.kampf = self; spieler.spieler = true; spieler.position = Vector3(0, 0, 21); spieler.aufbauen(bau.merged({det = 1}), ROT, CREME, GLUT, mat, 1.0, fein_s, GRENZE_S)
	gegner = Mech.new(); add_child(gegner); gegner.kampf = self; gegner.position = Vector3(0, 0, -21); gegner.kurs = PI; gegner.rumpf = PI; gegner.panzerart = d.panzer; gegner.aufbauen(d.bau.merged({det = 1}), d.farbe[0], d.farbe[1], d.licht, mat, d.gr, fein_g, GRENZE_G)
	for z in gegner.zonen: gegner.zonen[z][0] *= d.hp; gegner.zonen[z][1] *= d.hp
	gegner.huelle_voll *= d.schirm; gegner.huelle = gegner.huelle_voll; gegner.w.schild_voll *= d.schirm; gegner.schild = gegner.w.schild_voll
	ki = Ki.new(self, gegner, d)
	for m in [spieler, gegner]:
		m.schritt.connect(_schritt.bind(m)); m.gefallen.connect(_gefallen.bind(m))
		if m.hat_schild() >= 0: _schildnetz(m)
	ziel = gegner.global_position + Vector3(0, 4, 0)

func _schildnetz(m: Mech) -> void:
	var r := 3.9 * m.gr; var win := 50.0; var V := PackedVector3Array(); var U := PackedVector2Array(); var C := PackedColorArray(); var W := PackedVector2Array(); var f := Color(0.10, 0.45, 1.0) if m == spieler else Color(1.0, 0.30, 0.08)
	var P := func(i: int, j: int) -> Array:
		var ra := i / 6.0; var w := TAU * j / 24.0; var th := deg_to_rad(win) * ra
		return [Vector3(sin(th) * cos(w), sin(th) * sin(w), -cos(th)) * r, Vector2(cos(w), sin(w)) * th * r * 1.5, Vector2(ra, 0)]
	for i in 6:
		for j in 24:
			for q in [[i, j], [i + 1, j], [i + 1, j + 1], [i, j], [i + 1, j + 1], [i, j + 1]]:
				var e = P.call(q[0], q[1]); V.append(e[0]); U.append(e[1]); W.append(e[2]); C.append(f)
	var a := []; a.resize(Mesh.ARRAY_MAX); a[Mesh.ARRAY_VERTEX] = V; a[Mesh.ARRAY_TEX_UV] = U; a[Mesh.ARRAY_COLOR] = C; a[Mesh.ARRAY_TEX_UV2] = W
	var me := ArrayMesh.new(); me.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a); var n := MeshInstance3D.new(); n.mesh = me; n.visible = false; n.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var s := ShaderMaterial.new(); s.shader = load("res://arkade/arkade_mechs/s/wabe.gdshader"); n.material_override = s; add_child(n); schilde.append([m, n, s])

# =============================================================== Takt
# Laeuft mit dem Bild, damit die Maus ohne Verzug fuehrt; lange Bilder werden geteilt
func _process(dt: float) -> void:
	if spieler == null or not eff.is_inside_tree(): return
	if not eingabe.is_null():
		var rest := minf(dt, 0.1)
		while rest > 0.0001: var q := minf(rest, 1.0 / 40.0); takt(q); rest -= q; if rest > 0.0001: eff.l.clear()
	bild()
func takt(dt: float) -> void:
	uhr += dt
	if phase == "ende":
		tempo = move_toward(tempo, 1.0, dt * 0.35)
	dt *= tempo
	var ein: Dictionary = eingabe.call(dt)
	if ein.has("gier"): gier = wrapf(gier + ein.gier, -PI, PI); nick = clampf(nick + ein.nick, -0.62 if innen else -kam.tief, 0.55)
	if ein.get("sicht", false): innen = not innen; klang.spiel("klick", -4.0)
	if ein.get("wechsel", false): spieler.schulter_wechseln(); klang.spiel("klick", -8.0)
	_zielen(); ein.ziel = ein.get("zielpunkt", ziel)
	if phase == "tor":
		ein.feuer = false; ein.feuer2 = false; ein.stoss = false; ein.einheit = false
		if uhr > 2.4: phase = "kampf"; klang.spiel("gong", -2.0); melden("KAMPF!", 1.0)
	if phase == "ende" and not spieler.tot: ein.feuer = false; ein.feuer2 = false
	var dg := dt * (0.35 if spieler.einheit_an > 0.0 else 1.0)
	if phase == "kampf": zeit += dt
	spieler.tick(dt, ein)
	var eg: Dictionary = {lauf = Vector3.ZERO, ziel = spieler.global_position + Vector3(0, 4, 0), dreh = 100.0}
	if phase == "kampf": eg = ki.tick(dg)
	gegner.tick(dg, eg)
	_trennen()
	if phase != "tor": _geschosse(dt, dg)
	_bahnen(dg)
	_truemmer(dt)
	_schaeden(dt); _saeure(spieler, dt); _saeure(gegner, dg)
	eff.tick(dt)
	treffer_zeichen = maxf(0.0, treffer_zeichen - dt * 4.0); meldung_t = maxf(0.0, meldung_t - dt); wackel = maxf(0.0, wackel - dt * 2.2); schaden_t = maxf(0.0, schaden_t - dt)

func bild() -> void:
	if schweif: (schweif.mesh as ArrayMesh).clear_surfaces()
	_kamera(); _schildbild(); _bahnbild(); _strahlbild(spieler); _strahlbild(gegner); spieler.huellbild(Schilde.EIGEN); gegner.huellbild(Schilde.FEIND)
	for k in arena.kegel: eff.strahl(k[0], k[1], k[2], k[3], 1.0, 5)
	for g in geschosse: _geschossbild(g)
	eff.zeichnen()
	if hud: hud.queue_redraw()

func melden(t: String, dauer := 1.2) -> void: meldung = t; meldung_t = dauer

# =============================================================== Zielen und Kamera
# Masse der Aussenkamera. seite/breit: Abstand zur Schulter (breit mal halbe Breite des Mechs), hoch: ueber der Rumpfhoehe, *_nah: Zuschlag bei nahem Gegner (ab nah_ab Metern),
# neben: Zuschlag, wenn der Gegner links vom Fadenkreuz steht, steig: wie stark sie steigt, wenn sie heranruecken muss, tief: groesster Blick nach unten
const KAM_ALT := {seite = 3.1, breit = 0.0, seite_nah = 0.0, hoch = 1.5, hoch_nah = 0.0, weit = 11.5, steig = 0.28, tief = 0.62, nah_ab = 26.0, neben = 0.0, eng = 9.0, weit_nah = 0.0, weit_breit = 0.0, hoch_eng = 0.0, gross = 1.0, weit_eng = 0.0, eng_breit = 0.0, fov_nah = 0.0}      # Testprogramm 1, nur noch Gegenprobe
const KAM := {seite = 1.5, breit = 0.9, seite_nah = 0.0, hoch = 2.6, hoch_nah = 0.55, weit = 12.0, steig = 0.8, tief = 1.2, nah_ab = 26.0, neben = 3.5, eng = 0.82, weit_nah = 0.0, weit_breit = 0.0, hoch_eng = 4.0, gross = 1.0, weit_eng = 0.0, eng_breit = 0.6, fov_nah = 12.0}      # ausgemessen mit der Probe sichttest gegen alle zehn Gegner (MX-7): naeher und tiefer als vorher, weil breite Mechs nicht mehr ineinander stehen (abstand_nah)
const KAM_1C := {seite = 1.5, breit = 0.9, seite_nah = 0.0, hoch = 2.6, hoch_nah = 0.55, weit = 12.0, steig = 0.8, tief = 1.2, nah_ab = 26.0, neben = 3.5, eng = 0.6, weit_nah = 2.0, weit_breit = 2.0, hoch_eng = 3.0, gross = 0.7, weit_eng = 0.0, eng_breit = 0.0, fov_nah = 0.0}      # Testprogramm 1c, nur fuer Bilder vorher
static var kam: Dictionary = KAM.duplicate()
func blickri() -> Vector3: return Basis.from_euler(Vector3(nick, gier, 0)) * Vector3(0, 0, -1)
static var wand_alt := false      # nur fuer die Gegenprobe kamwand: Kamera ohne Halt vor der Bande
static var hart := false      # nur fuer die Gegenprobe kamweich: Uebergang mit Sprung statt weich
static func _eng(d: float) -> float: return (1.0 if d < 5.25 else 0.0) if hart else smoothstep(6.5, 4.0, d)      # 0 ab 6,5 m, 1 ab 4 m Abstand
var eng_an := 0.0      # 0 bis 1: Gegner ganz nah oder Wand im Ruecken
# Bildwinkel: dann weiter, damit der eigene Mech im Bild bleibt (Fund F2)
func bildwinkel() -> float: return 70.0 if innen else 60.0 + kam.fov_nah * eng_an
# Weg von a in Richtung r, bis die Kamera an der Bande steht (Kreis Arena.KAMERA)
static func _bis_bande(a: Vector3, r: Vector3) -> float:
	var A := r.x * r.x + r.z * r.z; var B := a.x * r.x + a.z * r.z; var C := a.x * a.x + a.z * a.z - Arena.kamera * Arena.kamera
	return INF if A < 0.0001 else (-B + sqrt(maxf(0.0, B * B - A * C))) / A
func _kamlage() -> Transform3D:
	var B := Basis.from_euler(Vector3(nick, gier, 0)); var p := spieler.global_position
	if innen:
		var R: Transform3D = spieler.global_transform * spieler.L[spieler.nr.rumpf]
		return Transform3D(B, R * Vector3(0, spieler.masse.sy * 0.95, -0.7 * spieler.masse.r))
	var h := spieler.rumpfhoehe(); var q := gegner.global_position - p; q.y = 0.0
	var nah := 0.0 if gegner.tot else smoothstep(kam.nah_ab, 6.0, q.length())      # je naeher der Gegner, desto breiter steht er im Bild: Kamera weiter zur Seite und hoeher
	var eng_ab: float = q.length() - kam.eng_breit * maxf(0.0, gegner.halbbreit - 2.0)      # ein breiter Gegner ist schon frueher ganz nah
	var vh := h / gegner.rumpfhoehe(); var gross := clampf(vh, kam.gross, 1.0); var klein := smoothstep(1.0, 1.6, vh) if kam.gross < 1.0 else 1.0      # einen groesseren Gegner sieht man ohnehin ueber dem eigenen Mech: Kamera bleibt flacher
	var links := angle_difference(gier, atan2(-q.x, -q.z)); var neben := 0.0 if gegner.tot else smoothstep(0.0, 0.25, links) * (1.0 - smoothstep(0.55, 0.9, links))      # Gegner links vom Fadenkreuz stuende hinter dem eigenen Mech: Kamera weiter nach rechts
	var kopf := p + Vector3(0, h + kam.hoch + kam.hoch_nah * h * nah * gross + kam.hoch_eng * klein * _eng(eng_ab), 0); var br: float = kam.seite + kam.breit * spieler.halbbreit + kam.seite_nah * nah + kam.neben * neben; br = minf(br, maxf(q.length() * kam.eng, 1.5)); var seite := Basis(Vector3.UP, gier) * Vector3(br, 0, 0); seite *= clampf(arena.saeule_auf(kopf, kopf + seite, 0.6) / br, 0.0, 1.0); var dreh := kopf + seite; var weit: float = kam.weit + kam.weit_breit * maxf(0.0, spieler.halbbreit - 2.5) - kam.weit_nah * nah + kam.weit_eng * klein * _eng(eng_ab); var zur := -(B * Vector3(0, 0, -1))
	var l := Vector2(dreh.x, dreh.z).length()
	var rand := Arena.kamera if not wand_alt else Arena.AUSSEN - 0.8
	if l > rand: dreh.x *= rand / l; dreh.z *= rand / l
	var frei := minf(weit, Arena.ende(Vector3(dreh.x, maxf(dreh.y, 0.5), dreh.z), zur) - 0.5); frei = minf(frei, arena.saeule_auf(dreh, dreh + zur * weit, 0.3))      # nur die Blicklinie: rueckte die Kamera auch fuer verdeckte Beine heran, war vor einer Saeule der ganze eigene Mech aus dem Bild (MX-W23)
	if not wand_alt: frei = minf(frei, _bis_bande(dreh, zur))
	frei = maxf(frei, 1.2)
	var o := dreh + zur * frei + Vector3(0, (weit - frei) * kam.steig, 0); var a := Vector2(o.x, o.z).length(); eng_an = maxf(0.0 if gegner.tot else smoothstep(12.0, 6.0, q.length()), clampf(1.0 - frei / weit, 0.0, 1.0))
	if a > Arena.kamera and not wand_alt: o.x *= Arena.kamera / a; o.z *= Arena.kamera / a      # mindestens 1,2 m Abstand schoeben die Kamera sonst in die Bande (Fund F1)
	if not wand_alt: o.y = maxf(o.y, (Arena.HOCH + 0.8) * smoothstep(Arena.R - 5.0, Arena.R - 1.0, a))      # ueber der Bande bleibt sie ueber deren Kante
	return Transform3D(B, o)
func _zielen() -> void:
	var K := _kamlage(); var o := K.origin; var ri := -K.basis.z; var lang := Arena.ende(o, ri)
	var s := arena.saeule_auf(o, o + ri * lang)
	if s < lang and s > o.distance_to(spieler.global_position + Vector3(0, 4, 0)) + 2.0: lang = s
	ziel_gegner = false
	if not gegner.tot:
		var t := gegner.strahl(o, o + ri * lang)
		if not t.is_empty(): lang = t[2] + 0.35; ziel_gegner = true
	ziel = o + ri * maxf(lang, 4.0)
	# nie hinter der eigenen Muendung zielen
	var vor := (ziel - spieler.global_position); vor.y = 0.0
	if vor.length() < 4.5: ziel += ri * (4.5 - vor.length())
func _kamera() -> void:
	var K := _kamlage(); var w := wackel * wackel * 0.35 * (0.35 if innen else 1.0); var t := uhr * 31.0
	K.origin += K.basis * Vector3(sin(t) * w, cos(t * 1.27) * w, 0); K.basis = K.basis * Basis(Vector3.BACK, sin(t * 0.83) * w * 0.05)
	cam.global_transform = K; cam.fov = lerpf(cam.fov, bildwinkel() + (7.0 if spieler.stoss > 0.0 else 0.0), 0.2)
	(spieler.sk.get_node("Netz") as MeshInstance3D).visible = not innen; arena.saeulen_zeigen(K.origin, spieler.global_position, spieler.halbbreit, innen, uhr)
	if cockpit:
		cockpit.visible = innen and not spieler.tot
		cockpit.transform = Transform3D(Basis.from_euler(Vector3(spieler.nick.x * 0.10, 0, -spieler.nick.y * 0.25)), Vector3(0, 0.010 * sin(spieler.ph * TAU * 2.0) * minf(spieler.v.length() / 6.0, 1.0), 0))

# =============================================================== Raum
func begrenzen(m: Mech) -> void:
	var p := m.global_position; var r := 1.5 * m.gr; var l := Vector2(p.x, p.z)
	if l.length() > Arena.INNEN - r: l = l.normalized() * (Arena.INNEN - r); p.x = l.x; p.z = l.y
	var i := arena.saeulen.size() - 1
	while i >= 0:
		var s: Array = arena.saeulen[i]; var q := Vector2(p.x - s[0].x, p.z - s[0].z); var weg: float = s[1] + r
		if q.length() < weg:
			if m.bau.unten == "ketten" and m.v.length() > 3.0: _saeule_weg(i)
			else: q = q.normalized() * weg if q.length() > 0.01 else Vector2(weg, 0); p.x = s[0].x + q.x; p.z = s[0].z + q.y
		i -= 1
	m.global_position = p
func _saeule_weg(i: int) -> void:
	var s: Array = arena.saeulen[i]; arena.saeulen.remove_at(i); (s[3] as Node3D).queue_free(); wackel = minf(1.2, wackel + 0.6); klang.spiel("bruch", 0.0)
	for q in 5: eff.staub(s[0] + Vector3(0, q * 1.1, 0), 4, 2.6, Color(0.40, 0.38, 0.36), 0.35)
	eff.funken(s[0] + Vector3(0, 2, 0), Vector3.UP, 14)
static func von_hinten(m: Mech, o: Vector3) -> bool:
	var q := o - m.global_position; q.y = 0.0; return q.normalized().dot(m.vorn()) < -0.35
# Ramme: Trifft der Ausweichstoss den Gegner, kracht es einmal je Stoss
const RAMMSCHADEN := 45.0
var gerammt := false
func _rammen() -> void:
	if spieler.stoss <= 0.0: gerammt = false; return
	if gerammt or Daten.kniff(spieler.bau) != "ramme" or gegner.tot or phase != "kampf": return
	var q := gegner.global_position - spieler.global_position; q.y = 0.0
	if q.length() > abstand_nah() + 0.3 or q.normalized().dot(spieler.stoss_ri) < 0.5: return
	gerammt = true; var o := spieler.global_position + q * 0.5 + Vector3(0, 3.0, 0); eff.knall(o, 2.4, Color(1.0, 0.7, 0.4)); wackel = minf(1.2, wackel + 0.7); klang.spiel("bruch", 0.0); gegner.v += q.normalized() * 6.0
	_wirkt(gegner, "rumpf", RAMMSCHADEN, "wucht", o, q.normalized(), spieler, "kanone", o, gegner.schild_deckt(spieler.global_position))
# So nah kommen sich die beiden Mechs hoechstens: breite Mechs stehen nicht ineinander (halbbreit = halbe Breite mit Armen, die Arme duerfen sich streifen)
const TRENN := 0.8
static var ineinander := false      # nur fuer die Gegenprobe sichtalt: Abstand wie im Testprogramm 1d
func abstand_nah() -> float: return maxf(1.9 * (1.0 + gegner.gr), (0.0 if ineinander else TRENN) * (spieler.halbbreit + gegner.halbbreit))
func _trennen() -> void:
	_rammen()
	if ki.zustand == "rennt": return
	var q := spieler.global_position - gegner.global_position; q.y = 0.0; var weg := abstand_nah()
	if q.length() < weg:
		var s := q.normalized() if q.length() > 0.01 else Vector3.RIGHT; spieler.global_position += s * (weg - q.length()); begrenzen(spieler)

# =============================================================== Angriffsbahnen
func bahn(a: Vector3, ri: Vector3, br: float, dauer: float, schaden: float, von: Mech, teil: String, lang := 0.0) -> Dictionary:
	a.y = 0.0; var o := a + Vector3(0, 1.5, 0); var l := Arena.ende(o, ri)
	if lang > 0.0: l = minf(l, lang)
	if schaden > 0.0 and lang <= 0.0: l = minf(l, arena.saeule_auf(o, o + ri * l))
	var b := {a = a, ri = ri, br = br, l = l, t = 0.0, dauer = dauer, schaden = schaden, von = von, teil = teil, nach = 0.0}
	bahnen.append(b); return b
# Trifft die Bahn einen Ort? Genau die rote Flaeche, nicht mehr
static func auf_bahn(b: Dictionary, p: Vector3) -> bool:
	var q := p - (b.a as Vector3); q.y = 0.0; var x := q.dot(b.ri); return x >= 0.0 and x <= b.l and absf(q.dot((b.ri as Vector3).cross(Vector3.UP))) <= b.br * 0.5
static func neben_bahn(b: Dictionary, p: Vector3) -> float:
	var q := p - (b.a as Vector3); q.y = 0.0; var x := q.dot(b.ri)
	return absf(q.dot((b.ri as Vector3).cross(Vector3.UP))) - b.br * 0.5 if x > -2.0 and x < b.l + 2.0 else INF
func _bahnen(dt: float) -> void:
	var alle := bahnen.duplicate(); alle.reverse()      # Kopie: ein Einschlag kann den Kampf beenden und die Liste leeren
	for b: Dictionary in alle:
		if bahnen.is_empty(): return
		if b.nach > 0.0:
			b.nach -= dt
			if b.nach <= 0.0: _weg(b)
			continue
		b.t += dt
		if b.schaden > 0.0 and b.von.tot or (b.teil != "" and not b.von.hat(b.teil)): _weg(b)     # Teil abgeschossen: Angriff faellt aus
		elif b.t >= b.dauer: _einschlag(b); b.nach = 0.22
func _weg(b: Dictionary) -> void:
	for i in bahnen.size():
		if is_same(bahnen[i], b): bahnen.remove_at(i); return
func _einschlag(b: Dictionary) -> void:
	if b.schaden <= 0.0: return
	var m: Mech = b.von; var end: Vector3 = b.a + b.ri * b.l
	var mu: Vector3 = m.muendung(b.teil) if b.teil != "" and m.punkte.has(b.teil) else b.a + Vector3(0, 2, 0)
	b.strahl = [mu, end + Vector3(0, 0.6, 0)]
	for q in 5: eff.knall(b.a + b.ri * b.l * (0.12 + q * 0.2) + Vector3(0, 0.6, 0), 1.7 if q % 2 else 2.2, Color(1.0, 0.42, 0.12))
	wackel = minf(1.1, wackel + 0.55); klang.spiel("einschlag", 0.0)
	if auf_bahn(b, spieler.global_position):
		if phase == "kampf": schwer_treffen(spieler, b.schaden, m.global_position, b.ri)
	else:
		var n := neben_bahn(b, spieler.global_position)
		if n < 3.5 and phase == "kampf" and not b.get("gezaehlt", false):
			b.gezaehlt = true; knapp += 1
			if spieler.einheit_an <= 0.0: spieler.einheit = minf(100.0, spieler.einheit + 14.0)
			klang.spiel("knapp", -6.0); melden("Knapp ausgewichen", 0.7)

func schwer_treffen(m: Mech, schaden: float, von: Vector3, ri: Vector3) -> void:
	if m.schild_deckt(von):
		m.schild -= schaden * 1.1; m.schildblitz = 1.0; m.treffer_schild = m.global_position + Vector3(0, m.rumpfhoehe(), 0) + (von - m.global_position).normalized() * 3.9; schaden *= 0.2; klang.spiel("schild", 0.0)
	else: schwere += 1
	if m.huelle > 0.0:
		var q := minf(m.huelle, schaden * 0.5); _huellt(m, q, von); schaden -= q
	var arm := "arm%d" % (randi() % 2)
	m.treffer("rumpf", schaden * 0.5, ri, true); m.treffer("unten", schaden * 0.25, ri); m.treffer(arm, schaden * 0.25, ri)
	eff.knall(m.global_position + Vector3(0, m.rumpfhoehe() * 0.8, 0), 2.6); wackel = minf(1.4, wackel + 0.8); klang.spiel("treffer_schwer", 0.0)
	if m == spieler: _von(von); bilanz.ein += schaden
func _von(o: Vector3) -> void:
	var q := o - spieler.global_position; schaden_ri = angle_difference(gier, atan2(-q.x, -q.z)); schaden_t = 0.9
func prall(m: Mech, o: Vector3) -> void:
	eff.knall(o + Vector3(0, 2.5, 0), 3.2, Color(1.0, 0.7, 0.4)); eff.staub(m.global_position, 14, 3.0); wackel = 1.2; klang.spiel("bruch", 2.0); melden("Gegner offen!", 1.4)

func _bahnbild() -> void:
	var me := bahnnetz.mesh as ArrayMesh; me.clear_surfaces()
	if bahnen.is_empty(): return
	var V := PackedVector3Array(); var U := PackedVector2Array(); var C := PackedColorArray(); var W := PackedVector2Array(); var y := 0.05
	for b in bahnen:
		var hell := 1.0
		if b.nach > 0.0:
			hell = b.nach / 0.22
			if b.has("strahl"): eff.strahl(b.strahl[0], b.strahl[1], 0.75 * hell, Color(1.0, 0.45, 0.15), 5.0); eff.strahl(b.strahl[0], b.strahl[1], 0.25 * hell, Color(1.0, 0.9, 0.7), 9.0)
		else:
			var u: float = b.t / b.dauer
			if b.teil != "" and b.schaden > 0.0 and b.von.punkte.has(b.teil):     # Muendung laedt sichtbar
				var mu: Vector3 = b.von.muendung(b.teil); eff.bb(mu, 0.6 + 1.3 * u, Color(1.0, 0.16, 0.05), 1.5 + 2.5 * u, 0); eff.bb(mu, (0.3 + 0.9 * u) * (0.9 + 0.2 * sin(uhr * 40.0)), Color(1.0, 0.5, 0.3), 4.0, 2, uhr * 3.0)
		var q: Vector3 = (b.ri as Vector3).cross(Vector3.UP) * b.br * 0.5; var e: Vector3 = b.a + b.ri * b.l; y += 0.012
		var P := [b.a - q, b.a + q, e + q, e - q]; var T := [Vector2(0, 0), Vector2(1, 0), Vector2(1, b.l), Vector2(0, b.l)]
		for i in [0, 1, 2, 0, 2, 3]: V.append(P[i] + Vector3(0, y, 0)); U.append(T[i]); C.append(Color(1.0, 0.10, 0.04, hell)); W.append(Vector2(minf(b.t / b.dauer, 1.0), b.l))
	var a := []; a.resize(Mesh.ARRAY_MAX); a[Mesh.ARRAY_VERTEX] = V; a[Mesh.ARRAY_TEX_UV] = U; a[Mesh.ARRAY_COLOR] = C; a[Mesh.ARRAY_TEX_UV2] = W; me.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a)
func _schildbild() -> void:
	for s in schilde:
		var m: Mech = s[0]; s[1].visible = m.schild_an and not (innen and m == spieler and m.schildblitz <= 0.0)
		if m.schild_an: s[1].global_transform = m.schildlage(); s[2].set_shader_parameter("treffer", m.treffer_schild if m.schildblitz > 0.0 else Vector3(0, -99, 0))

# =============================================================== Waffen
func laedt(m: Mech, _p: String) -> void: klang.spiel("laden", -2.0 if m == spieler else -8.0)
func notaus(m: Mech) -> void:
	if m == spieler: notaus_zahl += 1; klang.spiel("notaus", 0.0); melden("Zu heiß! Notabschaltung", 1.8)
	eff.rauch(m.global_position + Vector3(0, m.rumpfhoehe(), 0), 2.0, 1.6, Color(0.7, 0.7, 0.7), 0.5, Vector3(0, 3, 0))
func einheit_beginnt(_m: Mech) -> void: klang.spiel("einheit", 0.0); melden("EINHEIT", 1.4)
func stoss_beginnt(m: Mech) -> void:
	klang.spiel("stoss", -2.0 if m == spieler else -8.0); eff.staub(m.global_position, 7, 1.8 * m.gr)
func schuss(m: Mech, p: String, art: String, q: Dictionary, mu: Vector3, z: Vector3) -> void:
	var ton: String = {"mini": "gatling", "zwilling": "kanone", "kasten9": "raketen", "sturm": "gatling", "rotation": "gatling", "praezision": "schiene", "vipergewehr": "schwer", "doppel": "kanone", "artillerie": "moerser", "faust": "stoss", "klaue": "stoss"}.get(art, art); var leise := -6.0 if art == "zwilling" else 0.0; art = q.get("wie", art)
	var eigen := m == spieler; var ri := (z - mu).normalized(); var gross: float = {"kanone": 1.5, "gatling": 0.85, "schiene": 1.8, "raketen": 1.1, "moerser": 1.4, "laser": 0.4, "plasma": 1.3, "spritze": 0.35, "emp": 1.3, "klinge": 0.0, "praezision": 1.6}[art] * m.gr * (0.45 if innen and eigen else 1.0)
	var f: Color = Color(1.0, 0.7, 0.3) if q.sa in ["projektil", "wucht"] and art not in ["schiene", "praezision"] else (Color(0.4, 0.75, 1.0) if art in ["schiene", "praezision"] else Daten.ARTEN[q.sa].f)
	if gross > 0.0: eff.teilchen(mu + ri * 0.4, Vector3.ZERO, gross, gross * 1.15, f, 5.0, 2, 0.055); eff.teilchen(mu, Vector3.ZERO, gross * 0.6, gross * 0.7, f.lightened(0.3), 3.0, 0, 0.06); eff.blitz(mu + ri * 0.6, f, 4.0, 9.0, 0.07)
	if art != "laser" or m.waffe[p].strahl <= 0.0: klang.spiel(ton, leise + (0.0 if eigen else -7.0))
	match art:
		"klinge":      # Satz nach vorn, wenn der Gegner knapp zu weit weg ist; der Hieb trifft in der Mitte des Schwungs
			m.waffe[p].hieb = 1.0; var hin := (gegner if eigen else spieler).global_position - m.global_position; hin.y = 0.0
			if hin.length() > 5.0 * m.gr and hin.length() < satz(m) and hin.normalized().dot(m.vorn()) > 0.7: m.v += hin.normalized() * (17.0 if satz(m) < 16.0 else 28.0)
		"laser":
			var feind := gegner if eigen else spieler; var w: Dictionary = m.waffe[p]; var tr := _strahltreffer(mu, ri, feind); w.strahl = 0.16; w.ende = tr.ort
			if tr.was == "": w.warm = maxf(0.0, w.warm - 0.25)
			else: _wirkt(feind, tr.zone, q.schaden * (0.6 + 0.9 * w.warm) * (1.0 if eigen else 0.30), "energie", tr.ort, ri, m, art, mu, tr.was == "schild"); w.warm = minf(1.0, w.warm + 0.07)
			if randf() < 0.5: eff.funken(tr.ort, -ri, 2, f.lightened(0.4), 6.0)
		"plasma", "emp": geschosse.append({art = art, sa = q.sa, o = mu, v = ri * q.v * (1.0 if eigen else 0.45), von = m, s = q.schaden * (1.0 if eigen else 0.30), t = 0.0, d = 3.0, her = mu})
		"spritze":
			var T: float = minf(mu.distance_to(z) / q.v, 0.66); var ziel_: Vector3 = mu + ri * q.v * T; var st: float = deg_to_rad(q.streu)
			geschosse.append({art = art, sa = q.sa, o = mu, v = (ziel_ - mu) / T + Vector3(0, 9.0 * T, 0) + Eff.zuf(st * q.v * 0.5), von = m, s = q.schaden * (1.0 if eigen else 0.30), t = 0.0, d = 1.6, her = mu, zz = randf()})
		"kanone", "gatling":
			var st: float = deg_to_rad(q.streu * m.fw.ruhig * [1.0, 0.6, 0.35][m.w.ziel - 1] * (0.5 if Daten.kniff(m.bau) == "ruhig" else 1.0) * (1.0 if eigen else 2.5))
			if fest(m): st = 0.0
			ri = (ri + Basis.looking_at(ri) * Vector3(randf_range(-st, st), randf_range(-st, st), 0)).normalized()
			geschosse.append({art = art, sa = q.sa, her = mu, o = mu, v = ri * q.v * (1.0 if eigen else 0.36), von = m, s = q.schaden * (1.0 if eigen else 0.30), t = 0.0, d = 2.5})
			if art == "kanone": eff.rauch(mu + ri, 0.6, 0.7); if eigen: wackel = minf(1.0, wackel + 0.22)
		"schiene":
			var ende := mu + ri * Arena.ende(mu, ri); var feind := gegner if eigen else spieler; var schon := {}
			eff.teilchen(ende, Vector3.ZERO, 1.2, 1.4, f, 4.0, 2, 0.1); wackel = minf(1.0, wackel + 0.45); geschosse.append({art = "strahl", o = mu, z = ende, von = m, t = 0.0, d = 0.22, v = Vector3.ZERO, s = 0.0})
			var tr := _strahltreffer(mu, ri, feind); var rest := 1.0
			if tr.was == "schild": _wirkt(feind, "", q.schaden, "projektil", tr.ort, ri, m, "schiene", mu, true); rest = Daten.GEGEN_SCHILD.front.projektil[1]
			for form in feind.formen():
				if schon.has(form[0]): continue
				var k := Geometry3D.get_closest_points_between_segments(mu, ende, form[1], form[2])
				if k[0].distance_to(k[1]) < form[3]: schon[form[0]] = true; _wirkt(feind, form[0], q.schaden * rest * (1.0 if schon.size() == 1 else 0.6), "projektil", k[0], ri, m, "schiene", mu, false)
		"praezision":      # Ladeschuss ohne Flugzeit; bleibt im ersten Teil stecken
			var feind := gegner if eigen else spieler; var tr := _strahltreffer(mu, ri, feind); eff.teilchen(tr.ort, Vector3.ZERO, 1.0, 1.2, f, 4.0, 2, 0.1); wackel = minf(1.0, wackel + 0.3)
			geschosse.append({art = "strahl", o = mu, z = tr.ort, von = m, t = 0.0, d = 0.16, v = Vector3.ZERO, s = 0.0, duenn = 0.6})
			if tr.was != "": _wirkt(feind, tr.zone, q.schaden * (1.0 if eigen else 0.30), q.sa, tr.ort, ri, m, "schiene", mu, tr.was == "schild")
		"raketen":
			for i in q.salve:
				var quer: Vector3 = Basis(Vector3.UP, m.rumpf).x * (i - 1) * 3.0
				geschosse.append({art = art, sa = q.sa, her = mu, o = mu + quer * 0.1, v = m.vorn() * 12.0 + Vector3(0, 13.0 + i * 2.0, 0) + quer, von = m, s = q.schaden * (1.0 if eigen else 0.45), t = -0.07 * i, d = 5.0, ziel = _raketenziel(z) if eigen else null, z = z, wende = [3.0, 3.8, 6.0][m.w.ziel - 1] if eigen else 2.0, tempo = q.v * (1.0 if eigen else 0.62), spur = 0.0})
		"moerser":
			var zi := Vector3(z.x, maxf(z.y, 0.0), z.z)
			if q.has("wurf") and not fest(m): var w := randf() * TAU; var l: float = q.wurf * sqrt(randf()) * [1.0, 0.7, 0.45][m.w.ziel - 1]; zi += Vector3(cos(w) * l, 0, sin(w) * l)
			var T: float = q.get("bogen", 0.75) + mu.distance_to(zi) / q.v; geschosse.append({art = art, sa = q.sa, her = mu, o = mu, v = (zi - mu - Vector3(0, -9.0 * T * T, 0)) / T, von = m, s = q.schaden, t = 0.0, d = T, z = zi, r = q.umkreis, ring = q.has("wurf")})
# Hoechster Abstand fuer den Satz nach vorn beim Hieb (Phantom springt weiter)
static func satz(m: Mech) -> float: return 24.0 if Daten.kniff(m.bau) == "satz" else 15.0
# Spider: steht sie still, trifft jeder Schuss genau
static func fest(m: Mech) -> bool: return Daten.kniff(m.bau) == "stand" and m.v.length() < 0.5
# Laserschwert, Hydraulikfaust, Bergeklaue: trifft, was vor dem Mech in Reichweite steht
func hieb(m: Mech, _p: String, q: Dictionary, z: Vector3) -> void:
	var feind := gegner if m == spieler else spieler; var von := m.global_position + Vector3(0, m.rumpfhoehe(), 0); var best := {}
	for ort in [z, _zonenmitte(feind, "rumpf")]:      # erst genau der Mauspunkt, sonst der Rumpf
		var ri: Vector3 = (ort - von).normalized(); var tr := _strahltreffer(von, ri, feind)
		if tr.was != "" and von.distance_to(tr.ort) <= q.reich * m.gr and ri.dot(m.vorn()) > 0.3: best = tr; best.ri = ri; break
	if best.is_empty(): return
	_wirkt(feind, best.zone, q.schaden * (1.0 if m == spieler else 0.30), q.sa, best.ort, best.ri, m, _p_art(m, _p), von, best.was == "schild"); wackel = minf(1.0, wackel + 0.3)
	if best.was == "schild" or feind.tot: return
	if q.has("wirft"): var weg: Vector3 = feind.global_position - m.global_position; weg.y = 0.0; feind.v = weg.normalized() * q.wirft * (sqrt(2.0) if Daten.kniff(m.bau) == "wurf" else 1.0); klang.spiel("bruch", -4.0)      # doppelter Weg = Wurzel 2 mal Schwung
	if q.has("packt") and feind.packen(q.packt): klang.spiel("einbau", 0.0); if m == spieler: melden("Gepackt!", 0.9)
static func _p_art(m: Mech, p: String) -> String: return "klinge" if m.bau[p] == "klinge" else "kanone"      # Farbe und Klang des Treffers
# EMP sitzt im Panzer: Gegner lahm, seine angefangenen Angriffe fallen aus
func _emp(m: Mech, o: Vector3) -> void:
	if not m.laehmen(): klang.spiel("prallt", -4.0); return
	klang.spiel("gelaehmt", 0.0); eff.knall(o, 1.8, Color(0.45, 0.65, 1.0))
	for b in bahnen.duplicate(): if is_same(b.von, m) and b.nach <= 0.0: _weg(b)
func feindraketen(m: Mech, plan: Dictionary) -> void: schuss(m, plan.von, "raketen", Daten.teil("schulter1", "raketen"), m.muendung(plan.von), spieler.global_position + Vector3(0, 3, 0))
# Angriff "einschlaege": ein Artillerieschuss auf den Ort, wo der Spieler gleich steht; der rote Kreis zeigt den Einschlag
func feindartillerie(m: Mech, plan: Dictionary, wo: Vector3) -> void:
	if not m.hat(plan.von): return
	var l := Vector2(wo.x, wo.z).limit_length(Arena.INNEN); var q: Dictionary = Daten.teil("schulter0", "artillerie").duplicate(); q.schaden = plan.schaden; q.wurf = 0.01; q.bogen = plan.dauer; schuss(m, plan.von, "artillerie", q, m.muendung(plan.von), Vector3(l.x, 0.0, l.y))
# Rakete merkt sich die Zone, die dem Mauspunkt am naechsten liegt
func _raketenziel(z: Vector3) -> Variant:
	if gegner.tot or z.distance_to(gegner.global_position + Vector3(0, 4, 0)) > 9.0 * gegner.gr: return null
	var best := "rumpf"; var bd := INF
	for f in gegner.formen():
		var q: float = Geometry3D.get_closest_point_to_segment(z, f[1], f[2]).distance_to(z) - f[3]
		if q < bd: bd = q; best = f[0]
	return best
func _zonenmitte(m: Mech, zone: String) -> Vector3:
	for f in m.formen():
		if f[0] == zone: return (f[1] + f[2]) * 0.5
	return m.global_position + Vector3(0, m.rumpfhoehe() * 0.9, 0)

func _geschosse(dt: float, dg: float) -> void:
	var i := geschosse.size() - 1
	while i >= 0:
		var g: Dictionary = geschosse[i]; var eigen: bool = g.von == spieler; var q: float = dt if eigen else dg; g.t += q
		if g.t < 0.0: i -= 1; continue
		if g.t > g.d and g.art != "moerser": geschosse.remove_at(i); i -= 1; continue
		if g.art == "strahl": i -= 1; continue
		var a: Vector3 = g.o; var feind := gegner if eigen else spieler
		var wurf: bool = g.art in ["moerser", "spritze"]
		if wurf: g.v.y -= 18.0 * q
		elif g.art == "raketen":
			var z: Vector3 = g.z
			if eigen and g.ziel != null and not gegner.tot: z = _zonenmitte(gegner, g.ziel)
			elif not eigen: z = spieler.global_position + Vector3(0, 2.8, 0)
			var hin := (z - a).normalized()
			if g.t > 0.28 and (eigen or g.t < 1.6): var r: Vector3 = g.v.normalized(); var w := r.angle_to(hin); g.v = r.slerp(hin, minf(1.0, g.wende * (1.0 + g.t) * q / maxf(w, 0.001))) * move_toward(g.v.length(), g.tempo, 40.0 * q)
			g.spur -= q
			if g.spur <= 0.0: g.spur = 0.035; eff.teilchen(a, Vector3(0, 0.5, 0), 0.22, 0.75, Color(0.62, 0.60, 0.60), 0.42, 1, 0.9)
		var b: Vector3 = a + g.v * q - (Vector3(0, -9.0, 0) * q * q if wurf else Vector3.ZERO)
		if g.art == "moerser" and g.t >= g.d: b = g.z
		g.o = b; var weg := false
		# Schild davor?
		if feind.schild_an and g.art != "moerser" and not g.get("durch", false) and feind.schild_deckt(a):
			var c := feind.schildlage().origin; var r := 3.9 * feind.gr
			if b.distance_to(c) < r + 0.1 and a.distance_to(c) >= r - 1.5:
				var teil: float = Daten.GEGEN_SCHILD.front[g.sa][1]; _wirkt(feind, "", g.s, g.sa, b, g.v.normalized(), g.von, g.art, g.her, true)
				g.s *= teil; g.durch = true; weg = teil <= 0.0      # ein Teil fliegt weiter
		if not weg and g.art != "moerser" and not feind.tot:
			var t := feind.strahl(a, b, 0.05)
			if not t.is_empty(): _wirkt(feind, t[0], g.s, g.sa, t[1], g.v.normalized(), g.von, g.art, g.her, false); weg = true
		if not weg and (b.y <= 0.02 or Arena.an_wand(a, b) or arena.saeule_auf(a, b) < a.distance_to(b) or (g.art == "moerser" and g.t >= g.d)):
			weg = true
			if g.art == "moerser": _spreng(g, b)
			elif g.art == "raketen": eff.knall(b, 1.2)
			elif g.art in ["plasma", "emp"]: eff.knall(b, 1.0, Daten.ARTEN.energie.f)
			elif g.art == "spritze": eff.teilchen(b + Vector3(0, 0.1, 0), Vector3.ZERO, 0.4, 0.8, Color(0.20, 0.52, 0.04), 0.5, 1, 0.8)
			else: eff.funken(b, -g.v.normalized(), 3 if g.art == "gatling" else 8); eff.staub(b, 1 if g.art == "gatling" else 3, 0.7 if g.art == "gatling" else 1.3)
		if weg: geschosse.remove_at(i)
		i -= 1
func _spreng(g: Dictionary, o: Vector3) -> void:
	eff.knall(o + Vector3(0, 0.5, 0), 3.0); eff.staub(o, 8, 2.4); wackel = minf(1.1, wackel + 0.4); klang.spiel("einschlag", -3.0); var feind := gegner if g.von == spieler else spieler; var schon := {}
	if feind.tot: return
	for f in feind.formen():
		var ab: float = Geometry3D.get_closest_point_to_segment(o, f[1], f[2]).distance_to(o) - f[3]
		if ab < g.r: schon[f[0]] = maxf(schon.get(f[0], 0.0), 1.0 - 0.6 * maxf(ab, 0.0) / g.r)
	for z in schon: _wirkt(feind, z, g.s * schon[z] * (0.45 if schon.size() > 1 else 1.0), g.sa, o + Vector3(0, 1, 0), (feind.global_position - o).normalized(), g.von, "moerser", g.her, false)
# Strahl aus der Muendung: Schildwand oder Mech, was zuerst kommt. {was: "", "schild" oder "zone", zone, ort}
func _strahltreffer(mu: Vector3, ri: Vector3, feind: Mech) -> Dictionary:
	var lang := minf(Arena.ende(mu, ri), arena.saeule_auf(mu, mu + ri * 90.0)); var o := {was = "", zone = "", ort = mu + ri * lang}
	if feind.tot: return o
	if feind.schild_deckt(mu):
		var c := feind.schildlage().origin; var q := mu - c; var b := q.dot(ri); var r := 3.9 * feind.gr; var D := b * b - q.length_squared() + r * r
		if D > 0.0 and -b - sqrt(D) > 0.0 and -b - sqrt(D) < lang: return {was = "schild", zone = "", ort = mu + ri * (-b - sqrt(D))}
	var t := feind.strahl(mu, mu + ri * lang)
	if not t.is_empty(): o = {was = "zone", zone = t[0], ort = t[1]}
	return o
# Jeder Treffer laeuft hier durch: Frontschild, Huellschild, Panzerung, jeweils nach Schadensart
func _wirkt(m: Mech, zone: String, s: float, sa: String, o: Vector3, ri: Vector3, von: Mech, art: String, _her: Vector3, wand: bool) -> void:
	if phase == "ende" and m == spieler: return
	var klein: bool = art in ["gatling", "laser", "spritze"]
	if wand:
		var w: Array = Daten.GEGEN_SCHILD.front[sa]
		if w[0] <= 0.0: return
		m.schild -= s * (1.0 - w[1]) * w[0]; m.schildblitz = 1.0; m.treffer_schild = o; eff.funken(o, -ri, 3); klang.spiel("schild", -9.0); _zeichen(von, o, w[0], sa)
		if von == spieler: treffer_zeichen = 1.0
		if m.schild <= 0.0 and m.schild_kaputt <= 0.0: _bricht(m, o)
		return
	if m.huelle > 0.0:
		var w: Array = Daten.GEGEN_SCHILD.huelle[sa]
		if w[0] > 0.0: _huellt(m, s * (1.0 - w[1]) * w[0], o); _zeichen(von, o, w[0], sa)
		s *= w[1]
		if von == spieler: treffer_zeichen = 1.0
		if s <= 0.0:
			if not klein: eff.knall(o, 0.9, Schilde.FEIND if m == gegner else Schilde.EIGEN)
			return
	elif sa != "korrosion": _zeichen(von, o, Daten.GEGEN_PANZER[m.panzerart][sa], sa)
	s *= Daten.GEGEN_PANZER[m.panzerart][sa]
	if Daten.kniff(von.bau) == "distanz" and _her.distance_to(o) > 22.0: s *= 1.25
	if Daten.kniff(von.bau) == "ruecken" and von_hinten(m, von.global_position): s *= 1.25
	if sa == "korrosion":      # frisst sich langsam hinein
		if not m.hat(zone): zone = "rumpf"
		m.saeure[zone] = m.saeure.get(zone, 0.0) + s; _zeichen(von, o, Daten.GEGEN_PANZER[m.panzerart][sa], sa); eff.teilchen(o, Vector3(0, 0.4, 0), 0.25, 0.6, Color(0.20, 0.52, 0.04), 0.5, 1, 0.6)
		if von == spieler: treffer_zeichen = 1.0
		else: _von(von.global_position)
		return
	_trifft(m, zone, s, o, ri, von, art)
func _huellt(m: Mech, s: float, o: Vector3) -> void:
	m.huelle -= s; m.huelle_ruhe = 0.0; m.huelltreffer = Vector4(o.x, o.y, o.z, 1.0); klang.spiel("schild", -10.0)
	if m.huelle <= 0.0: m.huelle = 0.0; m.huelle_kaputt = 12.0; _bricht(m, o)
func _bricht(m: Mech, o: Vector3) -> void:
	klang.spiel("schild_bricht", 0.0); eff.knall(o, 2.0, Color(0.5, 0.7, 1.0)); melden("Schild gebrochen" if m == gegner else "Dein Schild ist gebrochen", 1.0)
func _saeure(m: Mech, dt: float) -> void:
	if m.tot or phase == "ende": return
	for z in m.saeure.keys():
		var a: float = m.saeure[z]
		if a <= 0.01 or not m.hat(z): m.saeure.erase(z); continue
		var q := minf(a, (3.0 + a * 0.45) * dt); m.saeure[z] = a - q; var echt := m.treffer(z, q, Vector3.ZERO); m.getroffen = 0.0
		if m == gegner: bilanz.aus += echt; if spieler.einheit_an <= 0.0: spieler.einheit = minf(100.0, spieler.einheit + echt * 0.075)
		else: bilanz.ein += echt
		if randf() < dt * 9.0: eff.teilchen(_zonenmitte(m, z) + Eff.zuf(0.6), Vector3(0, 0.9, 0), 0.3, 0.8, Color(0.22, 0.55, 0.05), 0.4, 1, 0.8)
		if m.tot: return
# Wirkung am Treffer: nur Farbe und Klang (Nico, MX-W6), keine Zahlen. Nur fuer eigene Schuesse und nur, wenn es deutlich abweicht
func _zeichen(von: Mech, o: Vector3, w: float, sa: String) -> void:
	if von != spieler or (w > 0.6 and w < 1.45): return
	klang.spiel("wirkt" if w > 1.0 else "prallt", -8.0)
	if w < 1.0 and randf() < 0.4: eff.funken(o, Vector3.UP, 2, Color(0.6, 0.6, 0.62), 5.0)
	elif w > 1.0: eff.teilchen(o, Vector3.ZERO, 0.7, 1.0, Daten.ARTEN[sa].f, 3.0, 2, 0.08)
# Schweif der Klinge als ein Band; das Netz gibt es erst ab dem ersten Hieb
var schweif: MeshInstance3D
func _schweif(spur: Array) -> void:
	if spur.size() < 2: return
	if schweif == null:
		schweif = MeshInstance3D.new(); schweif.mesh = ArrayMesh.new(); var sm := ShaderMaterial.new(); sm.shader = load("res://arkade/arkade_mechs/s/schweif.gdshader"); schweif.material_override = sm; schweif.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; add_child(schweif)
	var V := PackedVector3Array(); var U := PackedVector2Array(); var C := PackedColorArray(); var n := float(spur.size() - 1)
	for i in range(1, spur.size()):
		for q in [[i - 1, 0], [i - 1, 1], [i, 1], [i - 1, 0], [i, 1], [i, 0]]: V.append(spur[q[0]][q[1]]); U.append(Vector2(q[1], q[0] / n)); C.append(Color(0.10, 0.62, 0.85))
	var a := []; a.resize(Mesh.ARRAY_MAX); a[Mesh.ARRAY_VERTEX] = V; a[Mesh.ARRAY_TEX_UV] = U; a[Mesh.ARRAY_COLOR] = C; (schweif.mesh as ArrayMesh).add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a)
func _strahlbild(m: Mech) -> void:
	if m.gelaehmt > 0.0:      # Blitze zucken ueber den Mech
		for i in 5:
			var f = m.formen().pick_random(); var a: Vector3 = (f[1] as Vector3).lerp(f[2], randf()) + Eff.zuf(f[3]); var b := a + Eff.zuf(1.5); var c := (a + b) * 0.5 + Eff.zuf(0.5)
			eff.strahl(a, c, 0.10, Color(0.45, 0.65, 1.0), 7.0); eff.strahl(c, b, 0.08, Color(0.7, 0.85, 1.0), 7.0)
	for p in m.waffe:
		var w: Dictionary = m.waffe[p]
		_schweif(w.spur)
		if m.bau[p] != "laser" or w.strahl <= 0.0 or not m.hat(p) or m.tot: continue
		var a := m.muendung(p); var st: float = 0.5 + 0.8 * w.warm; var f: Color = Daten.ARTEN.energie.f
		eff.strahl(a, w.ende, 0.34 * st, f, 1.6, 3); eff.strahl(a, w.ende, 0.09 * st, f.lightened(0.6), 8.0, 3); eff.bb(w.ende, 0.5 * st, f, 3.0, 0); eff.bb(a, 0.4 * st, f, 3.0, 0)
func _trifft(m: Mech, zone: String, s: float, o: Vector3, ri: Vector3, von: Mech, art: String) -> void:
	var echt := m.treffer(zone, s, ri)
	if art == "emp": _emp(m, o)
	if art == "gatling": eff.funken(o, -ri, 3); eff.teilchen(o, Vector3.ZERO, 0.4, 0.5, Color(1.0, 0.7, 0.35), 3.0, 2, 0.05)
	elif art == "laser": pass
	elif art != "moerser": eff.knall(o, 1.0 if art != "schiene" else 1.6, Color(1.0, 0.6, 0.25) if art in ["kanone", "raketen"] else Color(0.45, 0.75, 1.0))
	if art != "laser" or randf() < 0.3: klang.spiel("treffer", -10.0 if art in ["gatling", "laser"] else -4.0)
	if von == spieler:
		treffer_zeichen = 1.0; bilanz.aus += echt
		if spieler.einheit_an <= 0.0: spieler.einheit = minf(100.0, spieler.einheit + echt * 0.075)
	else: _von(von.global_position); bilanz.ein += echt; wackel = minf(1.0, wackel + echt * 0.012)

# Kreis am Boden, wo das Artilleriegeschoss einschlaegt: aussen die Reichweite, innen die Zeit bis zum Einschlag
func _kreis(g: Dictionary) -> void:
	var f := Color(1.0, 0.10, 0.04) if g.von == gegner else Color(1.0, 0.62, 0.20); var u: float = clampf(g.t / g.d, 0.0, 1.0); var c := Vector3(g.z.x, 0.12, g.z.z)
	for ring in [[g.r, 0.22], [g.r * (1.0 - u), 0.12]]:
		for i in 28: var a := TAU * i / 28.0; var b := TAU * (i + 1) / 28.0; eff.strahl(c + Vector3(cos(a), 0, sin(a)) * ring[0], c + Vector3(cos(b), 0, sin(b)) * ring[0], ring[1], f, 2.4)
func _geschossbild(g: Dictionary) -> void:
	if g.t < 0.0: return
	match g.art:
		"kanone": var r: Vector3 = g.v.normalized(); eff.strahl(g.o - r * 3.2, g.o, 0.17, Color(1.0, 0.65, 0.25), 6.0); eff.bb(g.o, 0.45, Color(1.0, 0.75, 0.4), 4.0, 0)
		"gatling": var r: Vector3 = g.v.normalized(); eff.strahl(g.o - r * 2.6, g.o, 0.065, Color(1.0, 0.72, 0.3), 7.0)
		"raketen": var r: Vector3 = g.v.normalized(); eff.strahl(g.o - r * 1.1, g.o + r * 0.1, 0.16, Color(0.9, 0.88, 0.85), 1.2); eff.bb(g.o - r * 0.9, 0.75, Color(1.0, 0.45, 0.12), 3.0, 0); eff.bb(g.o - r * 0.8, 0.25, Color(1.0, 0.85, 0.6), 7.0, 0)
		"moerser":
			if g.ring: _kreis(g)
			eff.bb(g.o, 0.55, Color(1.0, 0.5, 0.15), 4.0, 0); eff.bb(g.o, 0.22, Color(1.0, 0.9, 0.7), 8.0, 0)
		"plasma": eff.bb(g.o, 1.1, Daten.ARTEN.energie.f, 2.2, 0); eff.bb(g.o, 0.42, Color(0.8, 0.92, 1.0), 6.0, 0); eff.strahl(g.o - g.v.normalized() * 2.2, g.o, 0.35, Daten.ARTEN.energie.f, 1.6)
		"emp": var r := 0.55 + 0.12 * sin(g.t * 60.0); eff.bb(g.o, r * 2.4, Color(0.25, 0.4, 1.0), 1.6, 0); eff.bb(g.o, r, Color(0.7, 0.85, 1.0), 6.0, 2, g.t * 9.0); for i in 3: eff.strahl(g.o, g.o + Eff.zuf(1.3), 0.06, Color(0.6, 0.8, 1.0), 6.0)
		"spritze": var q: float = 0.16 + 0.5 * g.t; eff.bb(g.o, q, Daten.ARTEN.korrosion.f, 1.2, 0); eff.bb(g.o, q * 1.3, Color(0.14, 0.42, 0.03, g.zz), 0.5, 1, g.zz * 6.0)
		"strahl": var h: float = (1.0 - g.t / g.d) * g.get("duenn", 1.0); eff.strahl(g.o, g.z, 0.55 * h, Color(0.25, 0.6, 1.0), 4.0); eff.strahl(g.o, g.z, 0.16 * h, Color(0.8, 0.92, 1.0), 10.0)

# =============================================================== Teile, Schritte, Ende
func teil_faellt(m: Mech, zone: String, netz: ArrayMesh, lage: Transform3D, schatten: ArrayMesh) -> void:
	var n := MeshInstance3D.new(); n.mesh = netz; n.material_override = mat; n.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; add_child(n); n.global_transform = lage
	if schatten: var q := MeshInstance3D.new(); q.mesh = schatten; q.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY; n.add_child(q)
	var weg := (lage.origin - m.global_position); weg.y = 0.0; truemmer.append({n = n, v = weg.normalized() * 5.0 + Vector3(0, 7, 0), w = Vector3(randf_range(-3, 3), randf_range(-2, 2), randf_range(-3, 3)), ruht = false, r = 0.55 * m.masse.s * m.gr, rauch = 6.0})
	if truemmer.size() > 3: (truemmer[0].n as Node3D).queue_free(); truemmer.remove_at(0)
	eff.knall(lage.origin, 2.4); klang.spiel("abriss", 0.0); wackel = minf(1.2, wackel + 0.5)
	if m == gegner: getrennt += 1; melden("%s ab!" % ("Arm" if zone.begins_with("arm") else "Schulterwaffe"), 1.2)
	else: melden("%s verloren" % Daten.PLATZNAME[zone], 1.4)
func _truemmer(dt: float) -> void:
	for t in truemmer:
		var n: Node3D = t.n; t.rauch -= dt
		if t.rauch > 0.0 and randf() < dt * 6.0: eff.rauch(n.global_position, 0.6)
		if t.ruht: continue
		t.v.y -= 20.0 * dt; n.global_position += t.v * dt; n.global_basis = Basis.from_euler(t.w * dt) * n.global_basis
		if n.global_position.y < t.r:
			n.global_position.y = t.r; t.v = Vector3(t.v.x * 0.5, -t.v.y * 0.32, t.v.z * 0.5); t.w *= 0.45; eff.staub(n.global_position, 4, 1.4); klang.spiel("schritt", -3.0)
			if absf(t.v.y) < 1.2: t.ruht = true
func _schritt(o: Vector3, wucht: float, m: Mech) -> void:
	if phase == "tor" and uhr < 0.3: return
	eff.staub(o, 2, 0.9 * wucht); klang.spiel("schritt", (-9.0 if m == spieler else -13.0) + 3.0 * (wucht - 1.0)); if m == spieler: wackel = minf(1.0, wackel + 0.05)
func _schaeden(dt: float) -> void:      # beschaedigte Zonen rauchen, fast zerstoerte spruehen Funken
	staubt -= dt
	if staubt > 0.0: return
	staubt = 0.09
	for m in [spieler, gegner]:
		if m == spieler and innen: continue
		for z in m.zonen:
			if not m.hat(z): continue
			var q: float = m.anteil(z)
			if q < 0.5 and randf() < 0.30 * (1.0 - q): eff.rauch(_zonenmitte(m, z), 0.7 * m.gr, 1.0, Color(0.16, 0.15, 0.15), 0.4, Vector3(0, 1.8, 0))
			if q < 0.25 and randf() < 0.35: eff.funken(_zonenmitte(m, z) + m.vorn() * 0.8, Vector3.UP, 4, Color(1.0, 0.75, 0.4), 4.0)
		if m.offen > 0.0 and randf() < 0.6: eff.funken(m.global_position + Vector3(0, m.rumpfhoehe(), 0), Vector3.UP, 5, Color(0.5, 0.8, 1.0), 6.0)
		if m.stoss > 0.0:
			var a: Vector3 = m.global_position + Vector3(0, m.masse.hy * m.gr, 0) - m.stoss_ri * 1.0
			for q in 3: eff.teilchen(a + Eff.zuf(0.5), -m.stoss_ri * 12.0, 0.75, 0.3, Color(0.25, 0.6, 1.0), 2.4, 0, 0.18)
		if m.aus > 0.0: eff.rauch(m.global_position + Vector3(0, m.rumpfhoehe(), 0) - m.vorn(), 0.9, 1.1, Color(0.75, 0.75, 0.75), 0.4, Vector3(0, 3, 0))
func _gefallen(zone: String, m: Mech) -> void:
	if zone != "rumpf":
		if zone == "unten": melden("Fahrwerk des Gegners beschädigt" if m == gegner else "Fahrwerk beschädigt", 1.4); eff.knall(m.global_position + Vector3(0, 1.5, 0), 2.2); klang.spiel("abriss", -2.0)
		return
	if phase != "kampf": return
	phase = "ende"; tempo = 0.25; uhr = 0.0; bahnen.clear(); klang.spiel("ende", 2.0); wackel = 1.4
	for i in 4: eff.knall(m.global_position + Vector3(0, 2.0 + i * 1.3, 0) + Eff.zuf(0.8), 3.4 - i * 0.4)
	melden("SIEG" if m == gegner else "NIEDERLAGE", 3.0)
	get_tree().create_timer(3.4).timeout.connect(func(): vorbei.emit(ergebnis()))
func ergebnis() -> Dictionary:
	var sieg := gegner.tot; var e := {sieg = sieg, zeit = zeit, nummer = nummer, getrennt = getrennt, rumpf = spieler.anteil("rumpf"), notaus = notaus_zahl, schwere = schwere, knapp = knapp, zeilen = [], kronen = 0, stahl = 0, kupfer = 0}
	if sieg:
		e.zeilen = [["Preisgeld", int(d.preis)], ["Abgetrennte Teile: %d" % getrennt, getrennt * 100], ["Heiler Rumpf: %d %%" % roundi(e.rumpf * 100), roundi(d.preis * 0.3 * e.rumpf / 10.0) * 10]]
		if notaus_zahl == 0: e.zeilen.append(["Kühler Kopf, keine Abschaltung", roundi(d.preis * 0.1 / 10.0) * 10])
		e.stahl = d.stahl; e.kupfer = d.kupfer
	else: e.zeilen = [["Antrittsgeld", 150]]; e.stahl = 15
	for z in e.zeilen: e.kronen += z[1]
	return e
