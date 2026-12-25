# Ein Kampf: Arena, zwei Mechs, Geschosse, Angriffsbahnen, Kamera.
class_name Kampf
extends Node3D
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
var fein_s := 0.8; var fein_g := 0.66
var bilanz := {aus = 0.0, ein = 0.0}

func bauen(material: Material, ton: Node, bau: Dictionary, nr: int, mit_bild := true) -> void:
	mat = material; klang = ton; nummer = nr; d = Daten.GEGNER[nr]
	arena = Arena.new(); add_child(arena)
	if mit_bild: arena.bauen(mat, 1 if nr == 2 else 0)
	if nr == 1: arena.saeulen_setzen([Vector3(-12, 0, -4), Vector3(12, 0, 4)])
	elif nr == 2: arena.saeulen_setzen([Vector3(-14, 0, 10), Vector3(14, 0, 10), Vector3(0, 0, -16)])
	cam = Camera3D.new(); add_child(cam); cam.far = 400; cam.near = 0.05; cam.fov = 60; cam.current = true
	eff = Eff.new(); eff.cam = cam; add_child(eff)
	bahnnetz = MeshInstance3D.new(); bahnnetz.mesh = ArrayMesh.new(); var sm := ShaderMaterial.new(); sm.shader = load("res://s/linie.gdshader"); bahnnetz.material_override = sm; bahnnetz.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; add_child(bahnnetz)
	spieler = Mech.new(); add_child(spieler); spieler.kampf = self; spieler.spieler = true; spieler.position = Vector3(0, 0, 21); spieler.aufbauen(bau, ROT, CREME, GLUT, mat, 1.0, fein_s)
	gegner = Mech.new(); add_child(gegner); gegner.kampf = self; gegner.position = Vector3(0, 0, -21); gegner.kurs = PI; gegner.rumpf = PI; gegner.aufbauen(d.bau, d.farbe[0], d.farbe[1], d.licht, mat, d.gr, fein_g)
	for z in gegner.zonen: gegner.zonen[z][0] *= d.hp; gegner.zonen[z][1] *= d.hp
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
	var s := ShaderMaterial.new(); s.shader = load("res://s/wabe.gdshader"); n.material_override = s; add_child(n); schilde.append([m, n, s])

# =============================================================== Takt
func _physics_process(dt: float) -> void:
	if eingabe.is_null(): return
	takt(dt)
func takt(dt: float) -> void:
	uhr += dt
	if phase == "ende":
		tempo = move_toward(tempo, 1.0, dt * 0.35)
	dt *= tempo
	var ein: Dictionary = eingabe.call(dt)
	if ein.has("gier"): gier = wrapf(gier + ein.gier, -PI, PI); nick = clampf(nick + ein.nick, -0.62, 0.55)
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
	_schaeden(dt)
	eff.tick(dt)
	treffer_zeichen = maxf(0.0, treffer_zeichen - dt * 4.0); meldung_t = maxf(0.0, meldung_t - dt); wackel = maxf(0.0, wackel - dt * 2.2); schaden_t = maxf(0.0, schaden_t - dt)

func _process(_dt: float) -> void:
	if spieler == null or not eff.is_inside_tree(): return
	bild()
func bild() -> void:
	_kamera(); _schildbild(); _bahnbild()
	for k in arena.kegel: eff.strahl(k[0], k[1], k[2], k[3], 1.0, 5)
	for g in geschosse: _geschossbild(g)
	eff.zeichnen()
	if hud: hud.queue_redraw()

func melden(t: String, dauer := 1.2) -> void: meldung = t; meldung_t = dauer

# =============================================================== Zielen und Kamera
func blickri() -> Vector3: return Basis.from_euler(Vector3(nick, gier, 0)) * Vector3(0, 0, -1)
func _kamlage() -> Transform3D:
	var B := Basis.from_euler(Vector3(nick, gier, 0)); var p := spieler.global_position
	if innen:
		var R: Transform3D = spieler.global_transform * spieler.L[spieler.nr.rumpf]
		return Transform3D(B, R * Vector3(0, spieler.masse.sy * 0.95, -0.7 * spieler.masse.r))
	var h := spieler.rumpfhoehe(); var dreh := p + Vector3(0, h + 1.5, 0) + Basis(Vector3.UP, gier) * Vector3(3.1, 0, 0); var weit := 11.5; var zur := -(B * Vector3(0, 0, -1))
	var l := Vector2(dreh.x, dreh.z).length()
	if l > Arena.R - 0.8: dreh.x *= (Arena.R - 0.8) / l; dreh.z *= (Arena.R - 0.8) / l
	var frei := minf(weit, Arena.ende(Vector3(dreh.x, maxf(dreh.y, 0.5), dreh.z), zur) - 0.5); frei = minf(frei, arena.saeule_auf(dreh, dreh + zur * weit, 0.3)); frei = maxf(frei, 1.2)
	return Transform3D(B, dreh + zur * frei + Vector3(0, (weit - frei) * 0.28, 0))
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
	cam.global_transform = K; cam.fov = lerpf(cam.fov, (70.0 if innen else 60.0) + (7.0 if spieler.stoss > 0.0 else 0.0), 0.2)
	(spieler.sk.get_node("Netz") as MeshInstance3D).visible = not innen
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
func _trennen() -> void:
	if ki.zustand == "rennt": return
	var q := spieler.global_position - gegner.global_position; q.y = 0.0; var weg := 1.9 * (1.0 + gegner.gr)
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
	var i := bahnen.size() - 1
	while i >= 0:
		var b: Dictionary = bahnen[i]
		if b.nach > 0.0:
			b.nach -= dt
			if b.nach <= 0.0: bahnen.remove_at(i)
		else:
			b.t += dt
			if b.schaden > 0.0 and b.von.tot or (b.teil != "" and not b.von.hat(b.teil)): bahnen.remove_at(i)     # Teil abgeschossen: Angriff faellt aus
			elif b.t >= b.dauer: _einschlag(b); b.nach = 0.22
		i -= 1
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
		m.schild -= schaden * 0.42; m.schildblitz = 1.0; m.treffer_schild = m.global_position + Vector3(0, m.rumpfhoehe(), 0) + (von - m.global_position).normalized() * 3.9; schaden *= 0.2; klang.spiel("schild", 0.0)
	else: schwere += 1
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
	var eigen := m == spieler; var ri := (z - mu).normalized(); var gross: float = {"kanone": 1.5, "gatling": 0.85, "schiene": 1.8, "raketen": 1.1, "moerser": 1.4}[art] * m.gr * (0.45 if innen and eigen else 1.0)
	var f := Color(1.0, 0.7, 0.3) if art != "schiene" else Color(0.4, 0.75, 1.0)
	eff.teilchen(mu + ri * 0.4, Vector3.ZERO, gross, gross * 1.15, f, 5.0, 2, 0.055); eff.teilchen(mu, Vector3.ZERO, gross * 0.6, gross * 0.7, f.lightened(0.3), 3.0, 0, 0.06); eff.blitz(mu + ri * 0.6, f, 4.0, 9.0, 0.07)
	klang.spiel(art, 0.0 if eigen else -7.0)
	match art:
		"kanone", "gatling":
			var st: float = deg_to_rad(q.streu * m.fw.ruhig * [1.0, 0.6, 0.35][m.w.ziel - 1] * (1.0 if eigen else 2.5))
			ri = (ri + Basis.looking_at(ri) * Vector3(randf_range(-st, st), randf_range(-st, st), 0)).normalized()
			geschosse.append({art = art, o = mu, v = ri * q.v * (1.0 if eigen else 0.36), von = m, s = q.schaden * (1.0 if eigen else 0.42), t = 0.0, d = 2.5})
			if art == "kanone": eff.rauch(mu + ri, 0.6, 0.7); if eigen: wackel = minf(1.0, wackel + 0.22)
		"schiene":
			var ende := mu + ri * Arena.ende(mu, ri); var feind := gegner if eigen else spieler; var schon := {}
			eff.teilchen(ende, Vector3.ZERO, 1.2, 1.4, f, 4.0, 2, 0.1); wackel = minf(1.0, wackel + 0.45); geschosse.append({art = "strahl", o = mu, z = ende, von = m, t = 0.0, d = 0.22, v = Vector3.ZERO, s = 0.0})
			var schirm: bool = feind.schild_deckt(mu)
			for form in feind.formen():
				if schon.has(form[0]): continue
				var k := Geometry3D.get_closest_points_between_segments(mu, ende, form[1], form[2])
				if k[0].distance_to(k[1]) < form[3]: schon[form[0]] = true; _trifft(feind, form[0], q.schaden * (0.5 if schirm else 1.0) * (1.0 if schon.size() == 1 else 0.6), k[0], ri, m, "schiene")
			if schirm and not schon.is_empty(): feind.schild -= 30.0; feind.schildblitz = 1.0; feind.treffer_schild = feind.schildlage() * Vector3(0, 0, -3.9 * feind.gr)
		"raketen":
			for i in q.salve:
				var quer: Vector3 = Basis(Vector3.UP, m.rumpf).x * (i - 1) * 3.0
				geschosse.append({art = art, o = mu + quer * 0.1, v = m.vorn() * 12.0 + Vector3(0, 13.0 + i * 2.0, 0) + quer, von = m, s = q.schaden * (1.0 if eigen else 0.7), t = -0.07 * i, d = 5.0, ziel = _raketenziel(z) if eigen else null, z = z, wende = [3.0, 3.8, 6.0][m.w.ziel - 1] if eigen else 2.0, tempo = q.v * (1.0 if eigen else 0.62), spur = 0.0})
		"moerser":
			var zi := Vector3(z.x, maxf(z.y, 0.0), z.z); var T: float = 0.75 + mu.distance_to(zi) / q.v; geschosse.append({art = art, o = mu, v = (zi - mu - Vector3(0, -9.0 * T * T, 0)) / T, von = m, s = q.schaden, t = 0.0, d = T, z = zi, r = q.umkreis})
func feindraketen(m: Mech, plan: Dictionary) -> void: schuss(m, plan.von, "raketen", Daten.teil("schulter1", "raketen"), m.muendung(plan.von), spieler.global_position + Vector3(0, 3, 0))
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
		if g.art == "moerser": g.v.y -= 18.0 * q
		elif g.art == "raketen":
			var z: Vector3 = g.z
			if eigen and g.ziel != null and not gegner.tot: z = _zonenmitte(gegner, g.ziel)
			elif not eigen: z = spieler.global_position + Vector3(0, 2.8, 0)
			var hin := (z - a).normalized()
			if g.t > 0.28 and (eigen or g.t < 1.6): var r: Vector3 = g.v.normalized(); var w := r.angle_to(hin); g.v = r.slerp(hin, minf(1.0, g.wende * (1.0 + g.t) * q / maxf(w, 0.001))) * move_toward(g.v.length(), g.tempo, 40.0 * q)
			g.spur -= q
			if g.spur <= 0.0: g.spur = 0.035; eff.teilchen(a, Vector3(0, 0.5, 0), 0.22, 0.75, Color(0.62, 0.60, 0.60), 0.42, 1, 0.9)
		var b: Vector3 = a + g.v * q - (Vector3(0, -9.0, 0) * q * q if g.art == "moerser" else Vector3.ZERO)
		if g.art == "moerser" and g.t >= g.d: b = g.z
		g.o = b; var weg := false
		# Schild davor?
		if feind.schild_an and g.art != "moerser" and feind.schild_deckt(a):
			var c := feind.schildlage().origin; var r := 3.9 * feind.gr
			if b.distance_to(c) < r + 0.1 and a.distance_to(c) >= r - 1.5:
				feind.schild -= g.s * (0.95 if g.art == "gatling" else 0.55); feind.schildblitz = 1.0; feind.treffer_schild = b; eff.funken(b, (a - b).normalized(), 3); klang.spiel("schild", -9.0); weg = true
				if feind.schild <= 0.0: klang.spiel("schild_bricht", 0.0); eff.knall(b, 2.0, Color(0.5, 0.7, 1.0)); if eigen: melden("Schild gebrochen", 1.0)
		if not weg and g.art != "moerser" and not feind.tot:
			var t := feind.strahl(a, b, 0.05)
			if not t.is_empty(): _trifft(feind, t[0], g.s, t[1], g.v.normalized(), g.von, g.art); weg = true
		if not weg and (b.y <= 0.02 or Vector2(b.x, b.z).length() > Arena.R - 0.4 or arena.saeule_auf(a, b) < a.distance_to(b) or (g.art == "moerser" and g.t >= g.d)):
			weg = true
			if g.art == "moerser": _spreng(g, b)
			elif g.art == "raketen": eff.knall(b, 1.2)
			else: eff.funken(b, -g.v.normalized(), 3 if g.art == "gatling" else 8); eff.staub(b, 1 if g.art == "gatling" else 3, 0.7 if g.art == "gatling" else 1.3)
		if weg: geschosse.remove_at(i)
		i -= 1
func _spreng(g: Dictionary, o: Vector3) -> void:
	eff.knall(o + Vector3(0, 0.5, 0), 3.0); eff.staub(o, 8, 2.4); wackel = minf(1.1, wackel + 0.4); klang.spiel("einschlag", -3.0); var feind := gegner if g.von == spieler else spieler; var schon := {}
	if feind.tot: return
	for f in feind.formen():
		var ab: float = Geometry3D.get_closest_point_to_segment(o, f[1], f[2]).distance_to(o) - f[3]
		if ab < g.r: schon[f[0]] = maxf(schon.get(f[0], 0.0), 1.0 - 0.6 * maxf(ab, 0.0) / g.r)
	for z in schon: _trifft(feind, z, g.s * schon[z] * (0.62 if schon.size() > 1 else 1.0), o + Vector3(0, 1, 0), (feind.global_position - o).normalized(), g.von, "moerser")
func _trifft(m: Mech, zone: String, s: float, o: Vector3, ri: Vector3, von: Mech, art: String) -> void:
	if phase == "ende" and m == spieler: return
	var echt := m.treffer(zone, s, ri)
	if art == "gatling": eff.funken(o, -ri, 3); eff.teilchen(o, Vector3.ZERO, 0.4, 0.5, Color(1.0, 0.7, 0.35), 3.0, 2, 0.05)
	elif art != "moerser": eff.knall(o, 1.3 if art != "schiene" else 2.0, Color(1.0, 0.6, 0.25) if art != "schiene" else Color(0.45, 0.75, 1.0))
	klang.spiel("treffer", -10.0 if art == "gatling" else -4.0)
	if von == spieler:
		treffer_zeichen = 1.0; bilanz.aus += echt
		if spieler.einheit_an <= 0.0: spieler.einheit = minf(100.0, spieler.einheit + echt * 0.075)
	else: _von(von.global_position); bilanz.ein += echt; wackel = minf(1.0, wackel + echt * 0.012)

func _geschossbild(g: Dictionary) -> void:
	if g.t < 0.0: return
	match g.art:
		"kanone": var r: Vector3 = g.v.normalized(); eff.strahl(g.o - r * 3.2, g.o, 0.17, Color(1.0, 0.65, 0.25), 6.0); eff.bb(g.o, 0.45, Color(1.0, 0.75, 0.4), 4.0, 0)
		"gatling": var r: Vector3 = g.v.normalized(); eff.strahl(g.o - r * 2.6, g.o, 0.065, Color(1.0, 0.72, 0.3), 7.0)
		"raketen": var r: Vector3 = g.v.normalized(); eff.strahl(g.o - r * 1.1, g.o + r * 0.1, 0.16, Color(0.9, 0.88, 0.85), 1.2); eff.bb(g.o - r * 0.9, 0.75, Color(1.0, 0.45, 0.12), 3.0, 0); eff.bb(g.o - r * 0.8, 0.25, Color(1.0, 0.85, 0.6), 7.0, 0)
		"moerser": eff.bb(g.o, 0.55, Color(1.0, 0.5, 0.15), 4.0, 0); eff.bb(g.o, 0.22, Color(1.0, 0.9, 0.7), 8.0, 0)
		"strahl": var h: float = 1.0 - g.t / g.d; eff.strahl(g.o, g.z, 0.55 * h, Color(0.25, 0.6, 1.0), 4.0); eff.strahl(g.o, g.z, 0.16 * h, Color(0.8, 0.92, 1.0), 10.0)

# =============================================================== Teile, Schritte, Ende
func teil_faellt(m: Mech, zone: String, netz: ArrayMesh, lage: Transform3D) -> void:
	var n := MeshInstance3D.new(); n.mesh = netz; n.material_override = mat; n.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON; add_child(n); n.global_transform = lage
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
