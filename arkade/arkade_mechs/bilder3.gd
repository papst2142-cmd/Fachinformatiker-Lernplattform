# Spielbilder zu MX-3. Aufruf: godot --path . -- mx3 <szene> <datei.png> [Angaben]   (nur Werkzeug, gehoert nicht ins Spiel)
extends Node3D
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Arena = preload("res://arkade/arkade_mechs/arena.gd")
const Bau = preload("res://arkade/arkade_mechs/bau.gd")
const Daten = preload("res://arkade/arkade_mechs/daten.gd")
const Eff = preload("res://arkade/arkade_mechs/eff.gd")
const Entwurf = preload("res://arkade/arkade_mechs/entwurf.gd")
const Kampf = preload("res://arkade/arkade_mechs/kampf.gd")
const Mech = preload("res://arkade/arkade_mechs/mech.gd")
const MechBau = preload("res://arkade/arkade_mechs/mechbau.gd")
const Schilde = preload("res://arkade/arkade_mechs/schilde.gd")
var m: Node
var cam: Camera3D
var eff: Eff
var marken := {}
var b := Bau.new()
const ROT := Kampf.ROT; const CREME := Kampf.CREME; const GLUT := Kampf.GLUT
const HELD := {rahmen = "zange", unten = "zweibein", arm0 = "schild", arm1 = "gatling", schulter0 = "moerser", schulter1 = "raketen", motor = "3", steuerung = "2", zielhilfe = "2", modul = "kuehler", panzer = "0", spiel = false}
func start(a: PackedStringArray) -> void:
	cam = Camera3D.new(); add_child(cam); cam.far = 400; cam.near = 0.05; cam.current = true
	eff = Eff.new(); eff.cam = cam; add_child(eff); seed(11)
	await call(a[1], a)
	b.rein(self, m.mat)
	var smax := [0, 0]; var v := get_viewport(); var halt := eff.l.duplicate(true)
	for i in 8:
		eff.l = halt.duplicate(); eff.zeichnen(); await get_tree().process_frame
		var q := [v.get_render_info(1, 1), v.get_render_info(1, 2)]
		if q[0] > smax[0]: smax = q
	eff.l = halt.duplicate(); eff.zeichnen()
	await RenderingServer.frame_post_draw
	v.get_texture().get_image().save_png(a[2]); print("ZAHL %s sichtbar %d/%d schatten %d/%d" % [a[2].get_file(), v.get_render_info(0, 1), v.get_render_info(0, 2), smax[0], smax[1]])
	for k in marken: var p := cam.unproject_position(marken[k]); print("PUNKT %s %d %d" % [k, p.x, p.y])
	get_tree().quit()
func sicht(p: Vector3, z: Vector3, fov: float) -> void: cam.fov = fov; cam.look_at_from_position(p, z)
func mech(o: Dictionary, p: Vector3, kurs: float, ziel: Vector3, f1 := ROT, f2 := CREME, li := GLUT, gr := 1.0, fein := 0.8, tut := {}) -> Mech:
	var h := Mech.new(); add_child(h); h.position = p; h.kurs = deg_to_rad(kurs); h.rumpf = h.kurs; h.aufbauen(HELD.merged(o, true), f1, f2, li, m.mat, gr, fein)
	h.v = tut.get("v", Vector3.ZERO); h.schild_an = tut.get("schild", false); h.stoss = tut.get("stoss", 0.0); h.stoss_ri = tut.get("ri", Vector3.RIGHT); h.ph = tut.get("ph", 0.0)
	var d := ziel - p; h.rumpf = atan2(-d.x, -d.z) if tut.get("zielt", true) else h.kurs
	for i in 90: h.v = tut.get("v", Vector3.ZERO); h.zeit += 1.0 / 60.0; h.bewegen(1.0 / 60.0, ziel)
	print("MECH ", h.bau.rahmen, "/", h.bau.unten, " det ", h.bau.get("det", 0), " Dreiecke ", Mech.vorrat.values()[-1].dreiecke); return h
func setz(h: Mech, d: Dictionary) -> void:
	for k in d: (h.sk.get_node("Netz") as MeshInstance3D).set_instance_shader_parameter(k, d[k])
func himmel(hdr: String, e: float) -> Environment: var en := Arena.umwelt(hdr, e); var w := WorldEnvironment.new(); w.environment = en; add_child(w); return en
const STUFE := [{}, {technik = 1.0, abnutzung = 0.45}, {technik = 1.0, abnutzung = 0.8}]

# Derselbe Mech, Stufe 0 bis 2, immer dieselbe Kamera (Drittelbild 640 breit)
func look(a: PackedStringArray) -> void:
	var i := int(a[3]); var en := himmel("empty_warehouse_01.hdr", 0.55);
	Arena.ebene(self, 120, Arena.boden_mat("hangar_concrete_floor", 0.10, Color(0.62, 0.62, 0.64), 0, 0.6)); b.grob = 0.6; b.schatten = false
	for x in range(-4, 5): b.kasten(Transform3D(Basis(), Vector3(x * 7.0, 10, 9)), Vector3(6.9, 20, 0.6), Color(0.30, 0.32, 0.36), Bau.GUMMI); b.kasten(Transform3D(Basis(), Vector3(x * 7.0 - 3.5, 10, 8.5)), Vector3(0.8, 20, 0.8), Color(0.17, 0.18, 0.21), Bau.GUMMI)
	b.schatten = true; b.grob = 0.0; b.rohr(Transform3D(Basis(), Vector3(0, 0.12, 0)), 3.0, 2.9, 0.25, Color(0.24, 0.25, 0.27), Bau.LACK, 28)
	var h := mech({det = i}, Vector3(0, 0.25, 0), 30, Vector3(-16, 2.0, -26)); setz(h, STUFE[i]); licht(); sicht(Vector3(-1.0, 4.4, -20.5), Vector3(-0.1, 3.95, 0), 29.0)
func licht() -> void:
	Arena.spot(self, Vector3(-5, 12, -10), Vector3(0, 3.4, 0), Color(1.0, 0.88, 0.74), 42, 30, 26); Arena.spot(self, Vector3(5, 10, 7), Vector3(0, 5, 0), Color(0.55, 0.72, 1.0), 26, 26, 30, false)
# Nahaufnahme einer Stufe (halbes Bild)
func nah(a: PackedStringArray) -> void:
	var i := int(a[3]); var en := himmel("empty_warehouse_01.hdr", 0.6); en.background_color = Color(0.03, 0.035, 0.045)
	Arena.ebene(self, 120, Arena.boden_mat("hangar_concrete_floor", 0.10, Color(0.62, 0.62, 0.64), 0, 0.6)); b.schatten = false
	for x in range(-6, 7): b.kasten(Transform3D(Basis(), Vector3(x * 3.5, 6, 9)), Vector3(3.4, 24, 0.6), Color(0.30, 0.32, 0.36), Bau.GUMMI)
	b.schatten = true
	var h := mech({det = i}, Vector3.ZERO, 30, Vector3(-16, 2.0, -26)); setz(h, STUFE[i])
	licht()
	sicht(Vector3(-5.0, 4.4, -10.5), Vector3(0.0, 3.35, 0), 29) if a.size() < 5 else sicht(Vector3(-7.5, 4.2, 9.0), Vector3(0.1, 3.3, 0), 30)

# =============================================================== Kampfszenen
const LILA := Color(0.20, 0.10, 0.34); const SENF := Color(0.62, 0.40, 0.06); const BLAU := Color(0.10, 0.22, 0.40); const TARN := Color(0.20, 0.30, 0.18)
const EN := Color(0.35, 0.75, 1.0); const KO := Color(0.42, 1.0, 0.10); const PR := Color(1.0, 0.72, 0.30); const WU := Color(1.0, 0.45, 0.12)
func arena(ort := 1) -> Arena: var x := Arena.new(); add_child(x); x.bauen(m.mat, ort); return x
func muendung(o: Vector3, f: Color, g: float) -> void: eff.bb(o, g, f, 5.0, 2, g); eff.bb(o, g * 0.55, f.lightened(0.4), 4.0, 0); lampe(o, f, 3.0, 8.0)
func lampe(o: Vector3, f: Color, e: float, r: float) -> void: var l := OmniLight3D.new(); l.light_color = f; l.light_energy = e; l.omni_range = r; add_child(l); l.position = o
func treffer(o: Vector3, f: Color, g: float) -> void:
	eff.bb(o, g, f, 4.0, 2, 1.0); eff.bb(o, g * 1.3, f, 1.2, 0)
	for i in 14: var d := Eff.zuf(1.0).normalized(); eff.strahl(o + d * g * 0.3, o + d * g * randf_range(0.7, 1.5), 0.035, f.lightened(0.3), 7.0)
func leuchtspur(a: Vector3, z: Vector3, n: int, f := PR, dick := 0.075) -> void:
	for i in n: var u := (i + 0.35) / n; eff.strahl(a.lerp(z, u), a.lerp(z, u + 0.30 / n), dick, f, 7.0)
func laser(a: Vector3, z: Vector3) -> void: eff.strahl(a, z, 0.42, Color(0.10, 0.45, 1.0), 2.4); eff.strahl(a, z, 0.12, Color(0.8, 0.94, 1.0), 9.0); muendung(a, EN, 0.9)
func plasma(o: Vector3, v: Vector3, g := 0.6) -> void:
	eff.bb(o, g * 2.2, Color(0.15, 0.45, 1.0), 1.5, 0); eff.bb(o, g, Color(0.55, 0.85, 1.0), 5.0, 0); eff.strahl(o - v * 3.2, o, g * 0.55, Color(0.15, 0.5, 1.0), 3.0); eff.bb(o, g * 0.9, Color(0.4, 0.7, 1.0), 2.0, 2, g)
func rakete(a: Vector3, k: Vector3, z: Vector3, u: float, g := 1.0, rauch := 14) -> void:      # Rakete auf einem Bogen, Rauch dahinter
	var P := func(w: float) -> Vector3: return a.lerp(k, w).lerp(k.lerp(z, w), w)
	for i in rauch: var w: float = u * i / rauch; eff.bb(P.call(w) + Eff.zuf(0.10), lerpf(0.62, 0.20, float(i) / rauch) * g, Color(0.60, 0.59, 0.60, fmod(i * 0.37 + u, 1.0)), 0.16 + 0.26 * i / rauch, 1, i * 1.3)
	var o: Vector3 = P.call(u); var r: Vector3 = (o - P.call(u - 0.02)).normalized(); eff.strahl(o - r * 0.8 * g, o + r * 0.2 * g, 0.13 * g, Color(0.9, 0.88, 0.85), 1.2); eff.bb(o - r * 0.7 * g, 0.55 * g, WU, 3.0, 0); eff.bb(o - r * 0.6 * g, 0.2 * g, Color(1.0, 0.85, 0.6), 7.0, 0)
func bahn(li: Array, y := 0.05) -> void:      # [von, bis, Breite, gefuellt]
	var V := PackedVector3Array(); var U := PackedVector2Array(); var C := PackedColorArray(); var W := PackedVector2Array()
	for e in li:
		var ri: Vector3 = (e[1] - e[0]).normalized(); var l: float = e[0].distance_to(e[1]); var q: Vector3 = ri.cross(Vector3.UP) * e[2] * 0.5; var P := [e[0] - q, e[0] + q, e[1] + q, e[1] - q]; var T := [Vector2(0, 0), Vector2(1, 0), Vector2(1, l), Vector2(0, l)]
		for i in [0, 1, 2, 0, 2, 3]: V.append(P[i] + Vector3(0, y, 0)); U.append(T[i]); C.append(Color(1.0, 0.10, 0.04)); W.append(Vector2(e[3], l))
	var x := []; x.resize(Mesh.ARRAY_MAX); x[Mesh.ARRAY_VERTEX] = V; x[Mesh.ARRAY_TEX_UV] = U; x[Mesh.ARRAY_COLOR] = C; x[Mesh.ARRAY_TEX_UV2] = W; var me := ArrayMesh.new(); me.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, x)
	var n := MeshInstance3D.new(); n.mesh = me; var s := ShaderMaterial.new(); s.shader = load("res://arkade/arkade_mechs/s/linie.gdshader"); n.material_override = s; add_child(n)

# Spielsicht: spiel <datei> <Stufe eigener Mech> <Stufe Gegner>
func spiel(a: PackedStringArray) -> void:
	arena(); var i := int(a[3]); var j := int(a[4]); sicht(Vector3(-0.6, 7.2, 22.6), Vector3(0.6, 3.9, 0), 54)
	var h := mech({det = i}, Vector3(-3.2, 0, 11.5), -12, Vector3(3.4, 4.2, -7), ROT, CREME, GLUT, 1.0, 0.8, {ph = 0.2, v = Vector3(2.5, 0, -3)}); setz(h, STUFE[i])
	var g := mech({rahmen = "ramme", arm0 = "schiene", arm1 = "schild", schulter0 = "raketen", schulter1 = "", det = j}, Vector3(3.4, 0, -7), 165, h.position + Vector3(0, 4, 0), LILA, SENF, Color(1.0, 0.4, 0.1), 1.15, 0.8 if a.size() < 6 else 0.6); setz(g, STUFE[maxi(j, 1) if i > 0 else 0])
	muendung(h.muendung("arm1"), PR, 1.0); leuchtspur(h.muendung("arm1"), Vector3(3.0, 5.4, -5.6), 4); treffer(Vector3(3.0, 5.4, -5.6), PR, 0.6)

# Schweber in einer Arena mit drei Ebenen
func _hoehe(x: float, z: float) -> float:
	var r := Vector2(x * 1.15, z).length(); var h := smoothstep(30.0, 58.0, r + 3.0 * sin(atan2(z, x) * 5.0)) * (34.0 + 7.0 * sin(x * 0.11 + z * 0.07) + 4.0 * sin(z * 0.23)); return -16.0 + lerpf(h, floor(h / 6.0) * 6.0 + 6.0 * smoothstep(0.55, 1.0, fposmod(h / 6.0, 1.0)), 0.85) + 0.6 * sin(x * 0.5) * cos(z * 0.4)
func deck(p: Vector3, bx: float, bz: float, ge := 0.0) -> void:      # runde Plattform auf dickem Pfeiler
	var t := Transform3D(Basis(Vector3.UP, deg_to_rad(ge)), p); var tief := p.y + 17.0
	b.loft(t, [[-1.5, bx - 1.0, bz - 1.0, 0, 0, 4.0], [-0.9, bx, bz, 0, 0, 4.4], [0.0, bx, bz, 0, 0, 4.4]], Color(0.34, 0.35, 0.37), Bau.LACK, 40, 0.16)
	b.loft(t, [[-0.72, bx + 0.05, bz + 0.05, 0, 0, 4.4], [-0.36, bx + 0.05, bz + 0.05, 0, 0, 4.4]], Color(0.85, 0.50, 0.05), Bau.STREIFEN, 40)
	b.loft(t, [[-tief, minf(bx, bz) * 0.62, minf(bx, bz) * 0.62, 0, 0, 2.6], [-tief * 0.45, minf(bx, bz) * 0.36, minf(bx, bz) * 0.36, 0, 0, 2.6], [-1.4, minf(bx, bz) * 0.70, minf(bx, bz) * 0.70, 0, 0, 3.0]], Color(0.22, 0.23, 0.25), Bau.LACK, 20)
	for w in 8: var A := Bau._rp([0.0, bx - 0.6, bz - 0.6, 0, 0, 4.4], TAU * (w + 0.5) / 8.0); b.kasten(t * Transform3D(Basis(), A + Vector3(0, 0.03, 0)), Vector3(0.5, 0.08, 0.5), Color(0.4, 0.8, 1.0), Bau.GLAS, 0.02, 3.0)
func steg(a: Vector3, z: Vector3) -> void:      # Rampe, Oberseite bleibt waagrecht zur Seite
	var y := (z - a).normalized(); var x := y.cross(Vector3.UP).normalized(); b.keil(Transform3D(Basis(x, y, x.cross(y)), (a + z) * 0.5), Vector2(4.6, 0.5), Vector2(4.6, 0.5), a.distance_to(z), Color(0.30, 0.31, 0.34))
func hover(a: PackedStringArray) -> void:
	var en := himmel("../tex3/industrial_sunset_02_puresky.hdr", 1.0); en.background_mode = Environment.BG_SKY; en.sky_rotation = Vector3(0, deg_to_rad(float(a[3]) if a.size() > 3 else 0.0), 0); en.fog_enabled = true; en.fog_density = 0.0045; en.fog_light_color = Color(0.62, 0.48, 0.44); en.fog_sky_affect = 0.0; en.glow_intensity = 0.5
	var su := DirectionalLight3D.new(); add_child(su); su.look_at_from_position(Vector3(-30, 24, 16), Vector3.ZERO); su.light_color = Color(1.0, 0.76, 0.52); su.light_energy = 2.3; su.shadow_enabled = true; su.directional_shadow_mode = DirectionalLight3D.SHADOW_ORTHOGONAL; su.directional_shadow_max_distance = 70
	var st := SurfaceTool.new(); st.begin(Mesh.PRIMITIVE_TRIANGLES); st.set_smooth_group(0); var N := 34
	for i in N:
		for j in N:
			var P := []
			for q in [[0, 0], [1, 0], [1, 1], [0, 1]]: var x: float = -85.0 + 170.0 * (i + q[0]) / N; var z: float = -110.0 + 150.0 * (j + q[1]) / N; P.append(Vector3(x, _hoehe(x, z), z))
			for k in [0, 1, 2, 0, 2, 3]: st.add_vertex(P[k])
	st.generate_normals(); var gm := MeshInstance3D.new(); gm.mesh = st.commit(); var bm := Arena.boden_mat("../tex3/sandstone_cracks", 0.07, Color(0.66, 0.54, 0.50)); bm.set_shader_parameter("wand", true); gm.material_override = bm; gm.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; add_child(gm)
	b.grob = 0.25; b.fein = 0.8
	deck(Vector3(8, 0, -9), 11, 8.5, 10); deck(Vector3(-15, 5.5, -22), 9, 8, -12); deck(Vector3(14, 11, -34), 11, 8, 4); deck(Vector3(-13, -4.5, 6), 7, 6, 0)
	# Bruecke und Rampe
	steg(Vector3(-8.0, 5.2, -25.0), Vector3(4.5, 10.7, -33.0)); steg(Vector3(-1.2, -0.3, -11.5), Vector3(-8.6, 5.2, -18.5))
	b.fein = 1.0; b.grob = 0.0
	for p in [Vector3(15.6, 0, -12.0), Vector3(-19, 5.5, -25)]: b.dreh(Transform3D(Basis(), p), [[1.55, 0.0], [1.6, 0.1], [1.6, 0.5], [1.3, 0.8], [1.3, 3.0], [1.5, 3.2], [1.5, 3.6], [1.2, 3.8], [0.01, 3.85]], Color(0.45, 0.17, 0.05), Bau.LACK, 18)
	# Aufwind-Ringe: hier laedt der Schub nach
	for p in [Vector3(-2.5, -13.0, -8.0), Vector3(21, -13, -21)]:
		b.dreh(Transform3D(Basis(), p), [[3.4, -2.0], [3.6, 0.0], [3.3, 0.5], [2.7, 0.5], [2.5, 0.0]], Color(0.28, 0.29, 0.31), Bau.METALL, 26); b.dreh(Transform3D(Basis(), p), [[2.5, 0.1], [0.01, 0.1]], Color(0.35, 0.8, 1.0), Bau.GLAS, 22, 2.5)
		for i in 26: var w := i * 2.4; var r := 2.4 * sqrt(fmod(i * 0.618, 1.0)); var y := fmod(i * 1.7, 17.0); eff.strahl(p + Vector3(cos(w) * r, y, sin(w) * r), p + Vector3(cos(w) * r, y + 2.8, sin(w) * r), 0.05, Color(0.5, 0.85, 1.0), 1.1 * (1.0 - y / 22.0))
	var ho := Vector3(-7.4, 5.2, 5.5); var g1 := Vector3(9.0, 0, -7.5); var g2 := Vector3(9.5, 11, -30.5)
	var h := mech({unten = "hover", arm0 = "plasma", arm1 = "gatling", schulter0 = "", schulter1 = "raketen", det = 1}, ho, -38, g1 + Vector3(0, 4, 0), ROT, CREME, GLUT, 1.0, 0.6, {v = Vector3(5.0, 0, -7.0)}); setz(h, STUFE[1])
	h.rotation.z = -0.10; h.rotation.x = -0.10
	for i in 4:
		var L: Transform3D = h.global_transform * h.L[h.nr["pod%d" % i]]; var o := L * Vector3(0, -0.85, 0); var d := -L.basis.y
		eff.strahl(o + d * 2.6, o, 0.62, Color(0.08, 0.35, 1.0), 1.8); eff.strahl(o + d * 1.5, o, 0.28, Color(0.5, 0.82, 1.0), 4.0); eff.bb(o, 0.7, Color(0.3, 0.65, 1.0), 1.6, 0)
	lampe(ho + Vector3(0, -0.5, 0), Color(0.35, 0.65, 1.0), 2.5, 7)
	var e1 := mech({rahmen = "zange", unten = "vierbein", arm0 = "schiene", arm1 = "schild", schulter0 = "", schulter1 = "", det = 0}, g1, 150, ho + Vector3(0, 2, 0), TARN, CREME.darkened(0.2), Color(1.0, 0.75, 0.2), 1.0, 0.3); setz(e1, STUFE[1])
	var e2 := mech({rahmen = "niete", unten = "zweibein", arm0 = "kanone", arm1 = "kanone", schulter0 = "", schulter1 = "", det = 0}, g2, 170, ho, BLAU, CREME, Color(0.4, 0.8, 1.0), 1.0, 0.2); setz(e2, STUFE[1])
	var mu := h.muendung("arm1"); var z := e1.global_position + Vector3(-0.3, 4.4, 0.6); muendung(mu, PR, 0.9); leuchtspur(mu, z, 5); treffer(z, PR, 0.7)
	var mp := h.muendung("arm0"); var zp := e1.global_position + Vector3(1.0, 5.0, 0); plasma(mp.lerp(zp, 0.38), (zp - mp).normalized()); plasma(mp.lerp(zp, 0.74), (zp - mp).normalized(), 0.5); muendung(mp, EN, 0.7)
	var ma := e2.muendung("arm0"); eff.bb(ma, 1.2, WU, 4.0, 2); eff.strahl(ma.lerp(ho, 0.45), ma.lerp(ho, 0.52), 0.16, WU, 6.0); eff.bb(ma.lerp(ho, 0.52), 0.5, WU, 3.0, 0)
	bahn([[g1 + Vector3(-1.6, 0, 1.2), g1 + Vector3(-6.6, 0, 4.4), 3.0, 0.7]], 0.06)
	marken["g1"] = g1 + Vector3(0, 3.6, 0); marken["g2"] = g2 + Vector3(0, 3.2, 0); marken["h"] = ho; marken["z"] = z
	sicht(Vector3(-6.4, 11.8, 20.5), Vector3(2.2, 4.4, -4), 58)

func waffen(_a: PackedStringArray) -> void:
	arena(); var ho := Vector3(-6.2, 0, 9.5); var pa := Vector3(-0.6, 0, -8.0); var pb := Vector3(9.0, 0, -4.0); sicht(Vector3(-1.0, 7.8, 22.6), Vector3(0.9, 4.0, 0), 56)
	var h := mech({arm0 = "plasma", arm1 = "laser", schulter0 = "schwarm", schulter1 = "", det = 1}, ho, -30, pb + Vector3(0, 4, 0), ROT, CREME, GLUT, 1.0, 0.6, {ph = 0.15, v = Vector3(2.0, 0, -3)}); setz(h, STUFE[1])
	var g := mech({rahmen = "ramme", arm0 = "granat", arm1 = "gatling", schulter0 = "", schulter1 = "raketen"}, pb, 125, ho + Vector3(0, 4, 0), LILA, SENF, Color(1.0, 0.45, 0.1), 1.1, 0.3); setz(g, STUFE[1])
	var f := mech({rahmen = "zange", unten = "raeder", arm0 = "spritze", arm1 = "kanone", schulter0 = "", schulter1 = ""}, pa, 165, ho + Vector3(0, 3, 0), TARN, CREME, KO, 1.3, 0.2); setz(f, STUFE[1])
	# Laser auf den Huellschild
	var ml := h.muendung("arm1"); var zl := pb + Vector3(-1.5, 5.0, 1.0); laser(ml, zl); treffer(zl, EN, 1.1); lampe(zl + Vector3(0, 0, 1), EN, 3, 7); setz(g, {huelle = Color(1.0, 0.34, 0.08, 0.45), huelltreffer = Vector4(zl.x, zl.y, zl.z, 1.0)})
	# Plasma auf die Frontwand
	var t := Transform3D(Basis(Vector3.UP, f.rumpf), pa); var zp := t * Vector3(1.0, 5.4, -4.9); Schilde.zeige(self, Schilde.front(1.15, Schilde.FEIND), t, zp, 0.0, 0.38); lampe(pa + Vector3(1.0, 6.0, 7.5), Color(1.0, 0.9, 0.75), 9.0, 15); var mp := h.muendung("arm0"); plasma(mp.lerp(zp, 0.30), (zp - mp).normalized()); plasma(mp.lerp(zp, 0.66), (zp - mp).normalized(), 0.55); treffer(zp, EN, 0.9); muendung(mp, EN, 0.7)
	# Schwarm
	var ms := h.muendung("schulter0")
	for i in 11: var w := i * 2.4; var r := 1.6 + 0.35 * (i % 5); rakete(ms, ms + Vector3(6.0 + cos(w) * r * 1.5, 5.4 + sin(w) * r * 0.9, -5.0), pb + Vector3(cos(w) * 1.3, 4.0 + sin(w) * 1.8, 0), 0.40 + 0.045 * i, 0.62, 9)
	# Saeure vom Gegner
	var mk := f.muendung("arm0"); var zk := ho + Vector3(3.6, 0.35, -1.6)
	for i in 26: var u := i / 25.0; var p := mk.lerp(zk, u) + Vector3(0, 6.5 * u * (1.0 - u), 0) + Eff.zuf(0.10 + 0.22 * u); eff.bb(p, 0.20 + 0.36 * u, KO, 1.3, 0); eff.bb(p, 0.26 + 0.5 * u, Color(0.14, 0.42, 0.03, fmod(i * 0.37, 1.0)), 0.5, 1, i)
	for i in 12: eff.bb(zk + Vector3(cos(i * 2.4), 0.05, sin(i * 2.4)) * (0.4 + 0.12 * i), 0.7, Color(0.20, 0.52, 0.04, fmod(i * 0.31, 1.0)), 0.55, 1, i)
	lampe(zk + Vector3(0, 0.8, 0), KO, 1.6, 5)
	for i in 5: var q := g.muendung("arm1"); eff.strahl(q.lerp(ho + Vector3(3, 2.5, 0), 0.12 + i * 0.17), q.lerp(ho + Vector3(3, 2.5, 0), 0.17 + i * 0.17), 0.07, PR, 6.0)
	muendung(g.muendung("arm1"), PR, 1.0); marken["a"] = pa + Vector3(0, 3, 0); marken["b"] = pb + Vector3(0, 4, 0); marken["zl"] = zl; marken["zp"] = zp

func schilde(_a: PackedStringArray) -> void:
	arena(); var ho := Vector3(6.6, 0, 1.5); var pg := Vector3(-10.5, 0, -6.0); sicht(Vector3(3.6, 7.0, 21.5), Vector3(-1.3, 3.6, 0), 55)
	var h := mech({arm0 = "granat", arm1 = "schiene", schulter0 = "kuppel", schulter1 = "", det = 1}, ho, 62, pg + Vector3(0, 4, 0)); setz(h, STUFE[1])
	var zk := ho + Vector3(-3.6, 5.2, -1.2).normalized() * 7.7; Schilde.zeige(self, Schilde.kuppel(7.7, Schilde.EIGEN), Transform3D(Basis(), ho), zk, 1.1, 0.75)
	eff.knall(zk, 0.8); eff.tick(0.12)
	# Aufstellschild davor
	var pw := Vector3(-3.0, 0, 0.2); var ri := (pg - pw).normalized(); var T := Transform3D(Basis(Vector3.UP, atan2(-ri.x, -ri.z)), pw); MechBau.aufsteller(b, T, ROT, CREME); var za := T * Vector3(0.8, 3.2, -0.45); Schilde.zeige(self, Schilde.aufstell(3.1, Schilde.EIGEN), T, za, 0.0, 1.25)
	# Gegner mit Frontschild und Drehkanone
	var g := mech({rahmen = "ramme", unten = "ketten", arm0 = "gatling", arm1 = "schild", schulter0 = "moerser", schulter1 = ""}, pg, 250, pw + Vector3(0, 3, 0), LILA, SENF, Color(1.0, 0.45, 0.1), 1.1, 0.55); setz(g, STUFE[1])
	var tg := Transform3D(Basis(Vector3.UP, g.rumpf), pg); var zf := tg * Vector3(1.6, 4.6, -4.4); Schilde.zeige(self, Schilde.front(1.1, Schilde.FEIND), tg, zf, 0.0, 0.5); lampe(pg + Vector3(3, 7, 6), Color(1.0, 0.9, 0.75), 6.0, 13)
	var mg := g.muendung("arm0"); muendung(mg, PR, 1.1); leuchtspur(mg, za, 5); treffer(za, PR, 0.6)
	var mr := h.muendung("arm0"); var w := (zf - mr).normalized(); muendung(mr, WU, 0.9); treffer(zf, WU, 1.1); eff.bb(zf, 1.0, WU, 1.5, 0)
	for i in 2: var u := 0.35 + 0.3 * i; var o := mr.lerp(zf, u) + Vector3(0, 8.0 * u * (1.0 - u), 0); eff.bb(o, 0.5, WU, 3.5, 0); eff.bb(o, 0.2, Color(1, 0.9, 0.7), 8.0, 0); eff.strahl(o - w * 1.4, o, 0.12, WU, 3.0)
	marken["h"] = ho + Vector3(0, 3, 0); marken["g"] = pg + Vector3(0, 4, 0)

# Lackiererei
func lack(_a: PackedStringArray) -> void:
	var en := himmel("empty_warehouse_01.hdr", 0.75); Arena.ebene(self, 120, Arena.boden_mat("hangar_concrete_floor", 0.10, Color(0.72, 0.74, 0.78), 0, 0.85))
	b.grob = 0.6; b.schatten = false
	for x in range(-8, 9):
		b.kasten(Transform3D(Basis(), Vector3(x * 5.0, 13, 9.5)), Vector3(4.9, 26, 0.5), Color(0.20, 0.22, 0.25), Bau.GUMMI); b.kasten(Transform3D(Basis(), Vector3(x * 5.0 - 2.5, 13, 9.0)), Vector3(0.14, 26, 0.3), Color(0.5, 0.8, 1.0), Bau.GLAS, 0.01, 0.9)
	for z in 3: b.kasten(Transform3D(Basis(), Vector3(0, 14.0, 6.0 - z * 6.0)), Vector3(18, 0.2, 0.8), Color(0.85, 0.93, 1.0), Bau.GLAS, 0.01, 2.0)
	b.schatten = true; b.grob = 0.0; b.rohr(Transform3D(Basis(), Vector3(0, 0.22, 0)), 4.6, 4.4, 0.45, Color(0.12, 0.125, 0.14), Bau.GUMMI, 32); b.dreh(Transform3D(Basis(), Vector3(0, 0.46, 0)), [[4.3, 0.0], [4.1, 0.02]], Color(0.2, 0.9, 0.9), Bau.GLAS, 32, 3.0)
	var h := mech({arm0 = "schild", arm1 = "laser", schulter0 = "moerser", schulter1 = "raketen", det = 1, mit_ort = true, waffenfarbe = Color(0.78, 0.50, 0.10)}, Vector3(0, 0.46, 0), 24, Vector3(-14, 3.0, -26), Color(0.03, 0.10, 0.26), Color(0.80, 0.82, 0.84), Color(0.15, 0.95, 0.90)); setz(h, {technik = 1.0, muster = 2, musterfarbe = Color(0.03, 0.55, 0.60)})
	# Zwei Spritzarme
	for x in [-1.0, 1.0]:
		var W := Vector3(x * 6.2, 0, 1.5); var S := W + Vector3(0, 3.6, 0); var E := S + Vector3(-x * 0.2, 2.6, -1.6); var H := Vector3(x * 3.5, 4.4 if x < 0 else 2.4, -1.5); var f := Color(0.85, 0.52, 0.06)
		b.dreh(Transform3D(Basis(), W), [[1.0, 0.0], [1.0, 0.35], [0.7, 0.5], [0.55, 0.9], [0.55, 3.2]], Color(0.22, 0.23, 0.26), Bau.METALL, 20)
		for q in [[S, E, 0.42], [E, H, 0.30]]: b.loft(Bau.zw(q[0], q[1]), [[-(q[0] as Vector3).distance_to(q[1]) * 0.5, q[2], q[2], 0, 0, 2.8], [(q[0] as Vector3).distance_to(q[1]) * 0.5, q[2] * 0.75, q[2] * 0.75, 0, 0, 2.8]], f, Bau.LACK, 14, 0.10)
		for q in [[S, 0.62], [E, 0.48], [H, 0.32]]: var g := Transform3D(Basis(Vector3.BACK, PI / 2), q[0]); b.dreh(g, [[0.01, -q[1]], [q[1] * 0.8, -q[1]], [q[1], -q[1] * 0.7], [q[1], q[1] * 0.7], [q[1] * 0.8, q[1]], [0.01, q[1]]], Color(0.16, 0.17, 0.19), Bau.METALL, 18)
		var zi := Vector3(x * 1.3, H.y + 0.1, -0.3); var d := (zi - H).normalized(); b.rohr(Bau.zw(H, H + d * 0.9), 0.16, 0.09, 0.9, Color(0.7, 0.72, 0.75), Bau.METALL, 12); var o := H + d * 0.95
		for i in 16: var u := i / 15.0; eff.bb(o.lerp(zi, u) + Eff.zuf(0.30 * u), 0.10 + 0.55 * u, Color(0.04, 0.62, 0.66, fmod(i * 0.37, 1.0)), 0.34 * (1.0 - 0.6 * u), 1, i)
	Arena.spot(self, Vector3(-6, 13, -11), Vector3(0, 3.6, 0), Color(1.0, 0.96, 0.90), 22, 32, 28); Arena.spot(self, Vector3(7, 10, 6), Vector3(0, 5, 0), Color(0.6, 0.85, 1.0), 30, 26, 34, false)
	sicht(Vector3(-4.6, 3.6, -14.2), Vector3(0.0, 4.1, 0), 46)

# Gegner-Ansicht vor dem Kampf: Darksider
func darksider(a: PackedStringArray) -> void:
	var en := himmel("empty_warehouse_01.hdr", 0.30); Arena.ebene(self, 120, Arena.boden_mat("hangar_concrete_floor", 0.10, Color(0.40, 0.41, 0.46), 0, 0.95)); b.grob = 0.6; b.schatten = false
	for x in range(-5, 6): b.kasten(Transform3D(Basis(), Vector3(x * 6.0, 14, 14)), Vector3(5.8, 28, 0.6), Color(0.13, 0.135, 0.16), Bau.GUMMI); b.kasten(Transform3D(Basis(), Vector3(x * 6.0 - 3.0, 14, 13.2)), Vector3(1.1, 28, 1.1), Color(0.08, 0.085, 0.10), Bau.GUMMI)
	for x in [-9.0, 9.0]: b.kasten(Transform3D(Basis(), Vector3(x, 11, 12.3)), Vector3(4.4, 14, 0.1), Color(0.10, 0.10, 0.14), Bau.GUMMI)
	b.schatten = true; b.grob = 0.0
	for x in [-9.0, 9.0]:      # Fahnen mit der Mondsichel
		var S := []
		for i in 21: var w := lerpf(-135.0, 135.0, i / 20.0); var d := sin(i / 20.0 * PI); S.append([Vector3(x + sin(deg_to_rad(w)) * 1.4, 12.0 - cos(deg_to_rad(w)) * 1.4, 12.15), 0.03, 0.04 + 0.34 * d])
		b.zug(Transform3D(), S, Vector3(0, 0, 1), Color(0.75, 0.78, 0.88), Bau.METALL, 6, 3.0)
	b.rohr(Transform3D(Basis(), Vector3(0, 0.25, 0)), 5.4, 5.0, 0.5, Color(0.10, 0.105, 0.12), Bau.GUMMI, 36)
	var h := mech({rahmen = "darksider", arm0 = "schild", arm1 = "schiene", schulter0 = "schwarm", schulter1 = "", det = 1, panzer = "1", mit_ort = true}, Vector3(0, 0.5, 0), 20 if a.size() < 4 else 200, Vector3(-10, 4.0, -26), Color(0.035, 0.035, 0.05), Color(0.42, 0.43, 0.50), Color(0.92, 0.22, 0.30), 1.0, 1.0); setz(h, {technik = 1.0, abnutzung = 0.12, muster = 5, musterfarbe = Color(0.50, 0.52, 0.60)})
	Arena.spot(self, Vector3(-9, 16, -13), Vector3(0, 5, 0), Color(0.86, 0.90, 1.0), 30, 40, 26); Arena.spot(self, Vector3(8, 12, 10), Vector3(0, 7, 0), Color(1.0, 0.25, 0.30), 45, 36, 34, false); Arena.spot(self, Vector3(-10, 9, 9), Vector3(0, 7, 0), Color(0.45, 0.6, 1.0), 40, 36, 34, false); Arena.spot(self, Vector3(0, 12, 3), Vector3(0, 11, 13), Color(0.6, 0.68, 1.0), 10, 40, 66, false)
	sicht(Vector3(-3.2, 3.2, -19.5), Vector3(0.0, 5.0, 0), 42)

# =============================================================== MX-4: die verschiedenen Rahmen
const RAHMENBILD := {
	niete = [{rahmen = "niete", arm0 = "", arm1 = "kanone", schulter0 = "", schulter1 = ""}, ROT, CREME, GLUT],
	feile = [{rahmen = "feile", arm0 = "laser", arm1 = "laser", schulter0 = "", schulter1 = ""}, Color(0.80, 0.42, 0.02), Color(0.10, 0.11, 0.13), Color(0.35, 0.80, 1.0)],
	meissel = [{rahmen = "meissel", arm0 = "schiene", arm1 = "schild", schulter0 = "", schulter1 = "turm"}, Color(0.02, 0.17, 0.19), Color(0.60, 0.40, 0.13), Color(0.45, 1.0, 0.78)],
	ramme = [{rahmen = "ramme", arm0 = "saege", arm1 = "hammer", schulter0 = "", schulter1 = ""}, Color(0.26, 0.07, 0.04), Color(0.60, 0.42, 0.16), Color(1.0, 0.25, 0.08)],
	amboss = [{rahmen = "amboss", arm0 = "gatling", arm1 = "gatling", schulter0 = "moerser", schulter1 = ""}, Color(0.17, 0.23, 0.12), Color(0.56, 0.47, 0.30), Color(1.0, 0.80, 0.35)],
	hochofen = [{rahmen = "hochofen", arm0 = "kanone", arm1 = "plasma", schulter0 = "", schulter1 = ""}, Color(0.10, 0.115, 0.135), Color(0.42, 0.20, 0.09), GLUT],
	# MX-4b, Farben nach Nicos Vorbildern
	scout = [{rahmen = "scout", arm0 = "", arm1 = "", schulter0 = "", schulter1 = ""}, Color(0.62, 0.41, 0.012), Color(0.15, 0.16, 0.18), Color(0.25, 0.75, 1.0)],
	titan = [{rahmen = "titan", arm0 = "", arm1 = "", schulter0 = "", schulter1 = ""}, Color(0.27, 0.022, 0.02), Color(0.20, 0.21, 0.23), Color(1.0, 0.62, 0.10)],
	phantom = [{rahmen = "phantom", arm0 = "", arm1 = "", schulter0 = "", schulter1 = ""}, Color(0.33, 0.335, 0.35), Color(0.075, 0.085, 0.11), Color(0.10, 0.85, 0.95)],
	spider = [{rahmen = "spider", unten = "vierbein", arm0 = "", arm1 = "", schulter0 = "", schulter1 = ""}, Color(0.055, 0.095, 0.2), Color(0.18, 0.2, 0.25), Color(1.0, 0.62, 0.18)],
	viper = [{rahmen = "viper", arm0 = "", arm1 = "", schulter0 = "", schulter1 = ""}, Color(0.42, 0.33, 0.2), Color(0.21, 0.175, 0.125), Color(0.20, 0.80, 1.0)],
	crusher = [{rahmen = "crusher", arm0 = "", arm1 = "", schulter0 = "", schulter1 = ""}, Color(0.56, 0.26, 0.01), Color(0.19, 0.2, 0.215), Color(1.0, 0.72, 0.25)],
	atlas = [{rahmen = "atlas", unten = "ketten", arm0 = "", arm1 = "", schulter0 = "", schulter1 = ""}, Color(0.3, 0.028, 0.02), Color(0.4, 0.35, 0.26), Color(1.0, 0.62, 0.18)],
	specter = [{rahmen = "specter", unten = "raeder", arm0 = "", arm1 = "", schulter0 = "", schulter1 = ""}, Color(0.13, 0.05, 0.27), Color(0.22, 0.2, 0.27), Color(0.72, 0.36, 1.0)],
	aegis = [{rahmen = "aegis", unten = "hover", arm0 = "", arm1 = "", schulter0 = "", schulter1 = ""}, Color(0.44, 0.37, 0.25), Color(0.015, 0.15, 0.19), Color(0.15, 0.85, 1.0)],
	bastion = [{rahmen = "bastion", arm0 = "", arm1 = "", schulter0 = "", schulter1 = ""}, Color(0.105, 0.125, 0.055), Color(0.17, 0.19, 0.11), Color(1.0, 0.62, 0.18)]}
func _halle(h := 26.0) -> void:
	var en := himmel("empty_warehouse_01.hdr", 0.65);
	Arena.ebene(self, 160, Arena.boden_mat("hangar_concrete_floor", 0.10, Color(0.62, 0.62, 0.64), 0, 0.6)); b.grob = 0.6; b.schatten = false
	for x in range(-6, 7): b.kasten(Transform3D(Basis(), Vector3(x * 7.0, h * 0.5, 11)), Vector3(6.9, h, 0.6), Color(0.26, 0.28, 0.32), Bau.GUMMI); b.kasten(Transform3D(Basis(), Vector3(x * 7.0 - 3.5, h * 0.5, 10.5)), Vector3(0.8, h, 0.8), Color(0.15, 0.16, 0.19), Bau.GUMMI)
	b.schatten = true; b.grob = 0.0
# einer <datei> <rahmen> [winkel] [fein] [det]: ein Mech allein, zum Pruefen
func einer(a: PackedStringArray) -> void:
	_halle(); var q: Array = RAHMENBILD[a[3]]; var w := float(a[4]) if a.size() > 4 else 28.0; var i := int(a[6]) if a.size() > 6 else 1
	var h := mech(q[0].merged({det = i}), O_, w, Vector3(sin(deg_to_rad(-w)) * 30, 4, -cos(deg_to_rad(w)) * 30), q[1], q[2], q[3], 1.0, float(a[5]) if a.size() > 5 else 0.8); setz(h, STUFE[i]); licht(); var ho: float = 1.0 if a[3] in ["niete", "amboss"] else (1.45 if a[3] == "hochofen" else 1.2)
	sicht(Vector3(0, 3.6 * ho, -15.5 * ho), Vector3(0, 3.1 * ho, 0), 34)
const O_ := Vector3.ZERO

# reihe <datei> <fein> <det> <namen,...> <abstaende,...> <kamera: y,z,blick y,fov>: Chassis nebeneinander
func reihe(a: PackedStringArray) -> void:
	_halle(); var N := a[5].split(","); var X := a[6].split_floats(","); var C := a[7].split_floats(","); var i := int(a[4])
	for j in N.size():
		var q: Array = RAHMENBILD[N[j]]; var x: float = X[j]; var ku := x * 0.9 + (18.0 if a.size() < 9 else float(a[8])); var ri := Vector3(sin(deg_to_rad(-ku - 180.0)), 0, cos(deg_to_rad(ku)) * -1.0)
		var zi: Vector2 = q[4] if q.size() > 4 else Vector2(30, 1.5); var p := Vector3(x, 0, 0); var h := mech(q[0].merged({det = i}), p, ku, p + Vector3(-sin(deg_to_rad(ku)) * zi.x, zi.y, -cos(deg_to_rad(ku)) * zi.x), q[1], q[2], q[3], 1.0, float(a[3])); setz(h, STUFE[1]); marken[N[j]] = p
	Arena.spot(self, Vector3(-9, 24, -24), Vector3(0, 3.0, 0), Color(1.0, 0.92, 0.82), 110, 56, 27, true); Arena.spot(self, Vector3(9, 12, -20), Vector3(0, 4, 0), Color(0.80, 0.88, 1.0), 14, 40, 36, false)
	for x in [-7.0, 7.0]: Arena.spot(self, Vector3(x + 5, 13, 8), Vector3(x, 5, 0), Color(0.55, 0.72, 1.0), 26, 30, 38, false)
	sicht(Vector3(0, C[0], -C[1]), Vector3(0, C[2], 0), C[3])
# umbau <datei> <rahmen> <winkel> <y,z,blick y,fov> <abstand> <platz=teil:platz=teil> ...: dieselbe Art mehrmals mit verschiedenen Waffen und Unterteilen, Farben und Haltung wie im Spiel
func umbau(a: PackedStringArray) -> void:
	_halle(); var C := a[5].split_floats(","); var ab := float(a[6]); var N := a.slice(7)
	for j in N.size():
		var o := Daten.umbau({rahmen = a[3], unten = "zweibein", arm0 = "", arm1 = "", schulter0 = "", schulter1 = "", panzer = "0", modul = ""}, a[3]); o.det = 1; o.spiel = true
		for q in N[j].split(":", false): o[q.split("=")[0]] = q.split("=")[1]
		var x := ab * ((N.size() - 1) * 0.5 - j); var ku := float(a[4]); var p := Vector3(x, 0, 0); var h := mech(o, p, ku, p + Vector3(-sin(deg_to_rad(ku)) * 30.0, 3.5, -cos(deg_to_rad(ku)) * 30.0)); setz(h, STUFE[1]); marken["m%d" % j] = p
	Arena.spot(self, Vector3(-9, 24, -24), Vector3(0, 3.0, 0), Color(1.0, 0.92, 0.82), 110, 56, 27, true); Arena.spot(self, Vector3(9, 12, -20), Vector3(0, 4, 0), Color(0.80, 0.88, 1.0), 14, 40, 36, false)
	for x in [-7.0, 7.0]: Arena.spot(self, Vector3(x + 5, 13, 8), Vector3(x, 5, 0), Color(0.55, 0.72, 1.0), 26, 30, 38, false)
	sicht(Vector3(0, C[0], -C[1]), Vector3(0, C[2], 0), C[3])
# nahbild <datei> <rahmen> <winkel> <blickhoehe> <abstand> <fov> [seite] [lichtseite, -1 = Lampen links und rechts vertauscht]: ein Chassis gross
func nahbild(a: PackedStringArray) -> void:
	_halle(); var q: Array = RAHMENBILD[a[3]]; var w := float(a[4]); var zi: Vector2 = q[4] if q.size() > 4 else Vector2(30, 2.5); var h := mech(q[0].merged({det = 1}), O_, w, Vector3(sin(deg_to_rad(-w)) * zi.x, zi.y, -cos(deg_to_rad(w)) * zi.x), q[1], q[2], q[3], 1.0, 1.0); setz(h, STUFE[1])
	var ls := float(a[9]) if a.size() > 9 else 1.0; Arena.spot(self, Vector3(-8 * ls, 15, -16), Vector3(0, 3.5, 0), Color(1.0, 0.92, 0.80), 36, 40, 36, true); Arena.spot(self, Vector3(8 * ls, 8, -14), Vector3(0, 4, 0), Color(0.75, 0.86, 1.0), 12, 34, 36, false); Arena.spot(self, Vector3(6 * ls, 13, 8), Vector3(0, 5, 0), Color(0.55, 0.72, 1.0), 40, 30, 36, false)
	var y := float(a[5]); var sx := float(a[8]) if a.size() > 8 else 0.0; sicht(Vector3(sx, y + 1.0, -float(a[6])), Vector3(sx, y, 0), float(a[7]))
# griff <datei> <rahmen> <arm 0/1> <kamera: seitlich,hoch,vor> <abstand> [waffe] [Blickpunkt vor]: Nahbild einer Hand; mit Waffe in der Kampfhaltung
func griff(a: PackedStringArray) -> void:
	_halle(); var q: Array = RAHMENBILD[a[3]]; var w := 0.0; var tut := {}; var o: Dictionary = q[0].merged({det = 1})
	if a.size() > 7: o = o.merged({spiel = true, arm0 = a[7], arm1 = a[7]}, true)
	if a.size() > 7: for p in ["schulter0", "schulter1"]: if Daten.fest(o.rahmen, p) != "": o[p] = Daten.fest(o.rahmen, p)      # Hauptwaffen auf der Schulter wie im Spiel (MX-W16)
	var h := mech(o, O_, w, Vector3(0, 4, -30), q[1], q[2], q[3], 1.0, 1.0, tut); setz(h, STUFE[1]); licht(); var k := a[5].split_floats(",")
	var u: Transform3D = h.L[h.nr["unterarm" + a[4]]]; var o_ := h.global_transform * (u * Vector3(0, 0, -1.1 * h.masse.s)); if a.size() <= 7: o_ = h.global_transform * (h.L[h.nr["unterarm" + a[4]]] * (h.umk[h.nr["unterarm" + a[4]]] * (h.punkte["arm" + a[4]] as Vector3)))
	if a.size() > 8: o_ += h.global_transform.basis * Vector3(0, 0, -float(a[8]))      # Blickpunkt so weit nach vorn, dass Faust und Muendung ins Bild passen
	Arena.spot(self, o_ + Vector3(-3, 5, -9), o_, Color(1.0, 0.95, 0.88), 30, 30, 30, false); sicht(o_ + Vector3(k[0], k[1], k[2]).normalized() * float(a[6]), o_, 30)
# alle neuen Waffenformen an einer Wand, Seitenansicht, gleicher Massstab
const TAFEL := [["kanone", 1.45], ["gatling", 1.0], ["schiene", 1.6], ["laser", 1.0], ["plasma", 0.7], ["spritze", 0.7], ["granat", 0.7], ["schwarm", 0.0], ["raketen", 0.0], ["moerser", 0.0], ["turm", 0.6], ["saege", 1.1], ["hammer", 0.9], ["schild", 0.0], ["kuppel", 0.0],
	["mini", 0.8], ["sturm", 0.7], ["schwer", 1.3], ["praezision", 1.4], ["emp", 0.8], ["klinge", 1.5], ["faust", 0.6], ["klaue", 1.2], ["rotation", 1.3], ["doppel", 0.4], ["kasten9", 0.0], ["artillerie", 1.6], ["waben", 0.0]]
# Waffentafel: Ziel, fein, dann die Namen; Reihen zu drei (sieben Waffen: 2, 3, 2), alles im gleichen Massstab. Kaesten mit Rohren stehen schraeg von vorn
const TAFELWINKEL := {"kasten9": -34.0, "raketen": -40.0, "schwarm": -40.0, "kuppel": -40.0}
func waffenwand(a: PackedStringArray) -> void:
	var en := himmel("empty_warehouse_01.hdr", 0.75); en.fog_enabled = false      # der Nebel faerbte die Wand mit den Lampen des Himmelsbildes: Lichtfleck links
	var wa := MeshInstance3D.new(); wa.mesh = BoxMesh.new(); wa.mesh.size = Vector3(60, 40, 0.6); wa.position = Vector3(0, 6, 1.4); var wm := StandardMaterial3D.new(); wm.albedo_color = Color(0.24, 0.26, 0.30); wm.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED; wa.material_override = wm; add_child(wa)      # Wand ohne Licht und Schatten: ueberall gleich hell
	var FARBE := {"mini": "scout", "schwer": "titan", "klinge": "phantom", "praezision": "viper", "faust": "crusher", "klaue": "atlas", "rotation": "atlas", "sturm": "specter", "doppel": "aegis", "waben": "aegis", "kasten9": "bastion", "artillerie": "spider"}; var ALT := [[ROT, CREME, GLUT], [Color(0.17, 0.23, 0.12), Color(0.56, 0.47, 0.30), GLUT], [Color(0.10, 0.115, 0.135), Color(0.42, 0.20, 0.09), Color(0.35, 0.80, 1.0)], [TARN, CREME, GLUT]]
	var L := a[4].split(","); b.fein = float(a[3])
	for i in L.size():
		var d := 0.0
		for q in TAFEL:
			if q[0] == L[i]: d = q[1]
		var q: Array = RAHMENBILD[FARBE[L[i]]].slice(1) if FARBE.has(L[i]) else ALT[i % 4]; var me := Entwurf.new(b, Transform3D(), q[0], q[1], q[2]); me.det = 1; var re := i / 3; var p := Vector2(-6.3 + 6.3 * (i % 3), 8.3 - 3.5 * re)
		if L.size() == 7: re = 0 if i < 2 else (1 if i < 5 else 2); p = Vector2([-3.2, 3.2, -6.3, 0.0, 6.3, -3.2, 3.2][i], 8.3 - 3.5 * re)
		p.x += {"schwer": 0.55, "praezision": 0.5, "artillerie": -0.35}.get(L[i], 0.0) if L.size() == 7 else (1.1 if L[i] == "schwer" else 0.0)      # drei lange Gewehre in einer Reihe: gleiche Luecken
		me.waffe(Transform3D(Basis(Vector3.UP, deg_to_rad(TAFELWINKEL.get(L[i], -64.0))), Vector3(-p.x - d * 0.9, p.y, -1.4)), L[i]); marken[L[i]] = Vector3(-p.x, p.y - 1.65, -1.4)
	Arena.spot(self, Vector3(-5, 20, -24), Vector3(0, 4.5, 0), Color(1.0, 0.94, 0.86), 60, 60, 50, true); Arena.spot(self, Vector3(6, 3, -26), Vector3(0, 4.5, 0), Color(0.80, 0.89, 1.0), 22, 60, 50, false)
	sicht(Vector3(0, 4.55, -26), Vector3(0, 4.55, 0), 23.6)
# Kampf mit drei verschiedenen Chassis
func kampf6(a: PackedStringArray) -> void:
	arena(); sicht(Vector3(-1.2, 7.4, 23.0), Vector3(1.0, 4.4, 0), 54); var q: Array
	var f := func(n: String, o: Dictionary, p: Vector3, ku: float, z: Vector3, fein: float, gr := 1.0, tut := {}) -> Mech: q = RAHMENBILD[n]; var h := mech(q[0].merged(o, true).merged({det = 1}), p, ku, z, q[1], q[2], q[3], gr, fein, tut); setz(h, STUFE[1]); return h
	var ho := Vector3(-5.6, 0, 9.0); var pr := Vector3(3.0, 0, -2.5); var pk := Vector3(12.6, 0, -7.0)
	var h: Mech = f.call("meissel", {arm0 = "schild", arm1 = "schiene", schulter0 = "", schulter1 = "turm"}, ho, -30, pr + Vector3(0.8, 4.6, 0), float(a[3]), 1.0, {ph = 0.1, v = Vector3(0.6, 0, -1.2)})
	var r: Mech = f.call("ramme", {arm0 = "hammer", arm1 = "saege"}, pr, 145, ho + Vector3(0, 4, 0), float(a[4]), 1.0, {ph = 0.15, v = Vector3(-2.4, 0, 3.6)})
	var k: Mech = f.call("hochofen", {}, pk, 135, ho + Vector3(0, 5, 0), float(a[4]), 1.0)
	var mu := h.muendung("arm1"); var z := pr + Vector3(-1.7, 5.0, 0.6); eff.strahl(mu, z, 0.16, Color(0.10, 0.45, 1.0), 2.4); eff.strahl(mu, z, 0.05, Color(0.8, 0.94, 1.0), 9.0); muendung(mu, EN, 0.6); treffer(z, EN, 0.55); lampe(ho + Vector3(3.0, 7.5, 8.0), Color(1.0, 0.90, 0.78), 5.0, 14)
	for i in 2: 
		for j in 9: var o: Vector3 = k.global_transform * (k.L[k.nr.rumpf] * Vector3((0.62 if i else -0.62) * 1.75, 5.4 + j * 0.45, 1.5 + j * 0.25)); eff.bb(o + Eff.zuf(0.12), 0.45 + 0.17 * j, Color(0.24, 0.23, 0.23, fmod(j * 0.37, 1.0)), 0.30, 1, j * 1.7 + i)
	bahn([[pr + Vector3(-1.2, 0, 1.7), ho + Vector3(2.0, 0, -2.4), 4.2, 0.55]]); marken["r"] = pr + Vector3(0, 6.6, 0); marken["k"] = pk + Vector3(0, 10, 0)
