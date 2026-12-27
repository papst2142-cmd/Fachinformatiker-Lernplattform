extends SceneTree
## Stellt die acht Anfangs- und Schlussbilder des Automatenspiels "Neustart" her: eigene Formen, dazu Dr. Nachtweih aus dem Paket.
## Aufruf ueber werkzeuge/arkade/neustart_bilder.sh <Zielordner> [name,name]
##
## Alle Bilder sind 1600 x 900. Der Satz steht im Spiel unten ueber dem Bild, darum bleibt das untere Viertel ruhig.

const TUERKIS := Color("35e0cf")
const ROT := Color("ff3a1e")
const WARM := Color("ffcf7a")
const HELL := Color("d9dde6")
const DUNKEL := Color("1b2030")
const KUGEL := 60.0

var wurzel: Node3D
var umgebung: Environment
var kamera: Camera3D
var zufall := RandomNumberGenerator.new()


func _initialize() -> void:
	var a := OS.get_cmdline_user_args()
	var ziel: String = a[0]
	var grafik: String = a[1]
	var namen: PackedStringArray = a[2].split(",") if a.size() > 2 else PackedStringArray(["anfang1", "anfang2", "anfang3", "anfang4", "schluss1", "schluss2", "schluss3", "schluss4"])
	root.size = Vector2i(1600, 900)
	root.msaa_3d = Viewport.MSAA_4X
	root.scaling_3d_scale = 1.5
	root.positional_shadow_atlas_size = 4096
	for n in namen:
		neu()
		match n:
			"anfang1": stadt(1.0, TUERKIS, Vector3(0, 76, 68), Vector3(0, 71.5, 0), false)
			"anfang2": stadt(0.55, TUERKIS, Vector3(-9, 72, 44), Vector3(2, 68.6, 0), false, true)
			"anfang3": stadt(0.0, ROT, Vector3(-9, 72, 44), Vector3(2, 68.6, 0), false)
			"anfang4": schreibtisch("Station antwortet nicht.\nBitte neu starten.", false)
			"schluss1": freund()
			"schluss2": stadt(0.62, TUERKIS, Vector3(-9, 72, 44), Vector3(2, 68.6, 0), true)
			"schluss3": heimkehr(grafik)
			"schluss4": schreibtisch("EINSATZBERICHT\n\nUrsache: Der Fehler saß\nvor dem Bildschirm.\n\nLösung: aus- und wieder\neingeschaltet.", true)
		for i in 6:
			await process_frame
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_jpg("%s/%s.jpg" % [ziel, n], 0.88)
		print("BILD ", n)
		wurzel.free()
	quit()


func neu() -> void:
	zufall.seed = 5
	wurzel = Node3D.new()
	root.add_child(wurzel)
	umgebung = Environment.new()
	umgebung.background_mode = Environment.BG_COLOR
	umgebung.background_color = Color("05070f")
	umgebung.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	umgebung.ambient_light_color = Color("5a6a9a")
	umgebung.ambient_light_energy = 0.35
	umgebung.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	umgebung.glow_enabled = true
	umgebung.glow_intensity = 0.7
	umgebung.glow_bloom = 0.05
	umgebung.ssao_enabled = true
	var w := WorldEnvironment.new()
	w.environment = umgebung
	wurzel.add_child(w)
	kamera = Camera3D.new()
	kamera.fov = 42
	kamera.far = 600
	wurzel.add_child(kamera)
	kamera.current = true


# ---------- Bausteine ----------

func stoff(farbe: Color, leuchtet := 0.0, rau := 0.55, metall := 0.0) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = farbe
	m.roughness = rau
	m.metallic = metall
	if leuchtet > 0:
		m.emission_enabled = true
		m.emission = farbe
		m.emission_energy_multiplier = leuchtet
	return m


func ding(netz: Mesh, ort: Vector3, m: Material, dreh := Vector3.ZERO, an: Node3D = null) -> MeshInstance3D:
	var d := MeshInstance3D.new()
	d.mesh = netz
	d.material_override = m
	d.position = ort
	d.rotation_degrees = dreh
	(an if an else wurzel).add_child(d)
	return d


func kasten(groesse: Vector3, ort: Vector3, m: Material, dreh := Vector3.ZERO, an: Node3D = null) -> MeshInstance3D:
	var b := BoxMesh.new()
	b.size = groesse
	return ding(b, ort, m, dreh, an)


func rolle(oben: float, unten: float, hoch: float, ort: Vector3, m: Material, dreh := Vector3.ZERO, an: Node3D = null) -> MeshInstance3D:
	var c := CylinderMesh.new()
	c.top_radius = oben
	c.bottom_radius = unten
	c.height = hoch
	c.radial_segments = 48
	return ding(c, ort, m, dreh, an)


func ball(radius: float, ort: Vector3, m: Material, an: Node3D = null) -> MeshInstance3D:
	var s := SphereMesh.new()
	s.radius = radius
	s.height = radius * 2
	s.radial_segments = 64
	s.rings = 32
	return ding(s, ort, m, Vector3.ZERO, an)


func reifen(innen: float, aussen: float, ort: Vector3, m: Material, dreh := Vector3.ZERO, an: Node3D = null) -> MeshInstance3D:
	var t := TorusMesh.new()
	t.inner_radius = innen
	t.outer_radius = aussen
	t.rings = 72
	t.ring_segments = 16
	return ding(t, ort, m, dreh, an)


func sonne(richtung: Vector3, farbe: Color, wie: float) -> void:
	var l := DirectionalLight3D.new()
	l.light_color = farbe
	l.light_energy = wie
	l.shadow_enabled = true
	l.directional_shadow_max_distance = 160
	wurzel.add_child(l)
	l.look_at_from_position(-richtung, Vector3.ZERO, Vector3.UP if absf(richtung.normalized().y) < 0.99 else Vector3.RIGHT)


func lampe(ort: Vector3, farbe: Color, wie: float, weit: float, schatten := true) -> void:
	var l := OmniLight3D.new()
	l.position = ort
	l.light_color = farbe
	l.light_energy = wie
	l.omni_range = weit
	l.shadow_enabled = schatten
	wurzel.add_child(l)


func strahler(ort: Vector3, nach: Vector3, farbe: Color, wie: float, weit: float, winkel: float) -> void:
	var l := SpotLight3D.new()
	l.light_color = farbe
	l.light_energy = wie
	l.spot_range = weit
	l.spot_angle = winkel
	l.shadow_enabled = true
	wurzel.add_child(l)
	l.look_at_from_position(ort, nach)


func sterne(tief: float) -> void:
	var m := stoff(Color("cfe0ff"), 1.6)
	for i in 520:
		var g := zufall.randf_range(0.1, 0.34)
		ball(g, Vector3(zufall.randf_range(-190, 190), zufall.randf_range(-60, 190), tief + zufall.randf_range(-20, 20)), m).mesh.radial_segments = 6


func schein(ort: Vector3, groesse: float, ton: Color, wie: float) -> void:
	var farbe := ton.srgb_to_linear()
	var g := Gradient.new()
	g.set_color(0, Color(farbe, wie))
	g.set_color(1, Color(farbe, 0))
	for i in range(1, 30):
		g.add_point(i / 30.0, Color(farbe, wie * pow(1 - i / 30.0, 3.2)))
	var t := GradientTexture2D.new()
	t.gradient = g
	t.fill = GradientTexture2D.FILL_RADIAL
	t.fill_from = Vector2(0.5, 0.5)
	t.fill_to = Vector2(0.5, 0)
	t.use_hdr = true
	t.width = 512
	t.height = 512
	var q := QuadMesh.new()
	q.size = Vector2(groesse, groesse)
	var m := StandardMaterial3D.new()
	m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	m.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	m.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	m.albedo_texture = t
	m.cull_mode = BaseMaterial3D.CULL_DISABLED
	ding(q, ort, m)


# ---------- Station und Stadt ----------

func station(ort: Vector3, farbe: Color, gross := 1.0) -> void:
	var s := Node3D.new()
	wurzel.add_child(s)
	s.position = ort
	s.scale = Vector3.ONE * gross
	s.rotation_degrees = Vector3(12, 24, 0)
	var weiss := stoff(HELL, 0, 0.4, 0.2)
	var grau := stoff(Color("7d88a0"), 0, 0.45, 0.4)
	var licht := stoff(farbe, 3.0)
	rolle(1.1, 1.4, 6.4, Vector3.ZERO, weiss, Vector3.ZERO, s)
	rolle(1.9, 1.9, 0.9, Vector3(0, 1.4, 0), grau, Vector3.ZERO, s)
	rolle(1.95, 1.95, 0.16, Vector3(0, 1.4, 0), licht, Vector3.ZERO, s)
	rolle(0.3, 1.1, 1.2, Vector3(0, 3.8, 0), grau, Vector3.ZERO, s)
	rolle(0.07, 0.07, 2.2, Vector3(0, 5.2, 0), grau, Vector3.ZERO, s)
	ball(0.2, Vector3(0, 6.3, 0), licht, s)
	rolle(1.5, 0.5, 1.2, Vector3(0, -3.7, 0), grau, Vector3.ZERO, s)
	rolle(0.42, 0.42, 0.2, Vector3(0, -4.35, 0), licht, Vector3.ZERO, s)
	reifen(4.3, 5.3, Vector3(0, -0.6, 0), weiss, Vector3.ZERO, s)
	reifen(5.22, 5.36, Vector3(0, -0.6, 0), licht, Vector3.ZERO, s)
	for i in 4:
		var w := i * PI / 2
		rolle(0.24, 0.24, 4.4, Vector3(cos(w) * 2.4, -0.6, sin(w) * 2.4), grau, Vector3(0, -rad_to_deg(w), 90), s)
	# Sonnenfluegel mit Feldern
	var zelle := stoff(Color("2a56b8"), 0.25, 0.25, 0.5)
	for seite: float in [-1.0, 1.0]:
		kasten(Vector3(9.5, 0.24, 0.24), Vector3(seite * 9.4, 2.4, 0), grau, Vector3.ZERO, s)
		kasten(Vector3(3.2, 0.24, 0.24), Vector3(seite * 3, 2.4, 0), grau, Vector3.ZERO, s)
		for x in 4:
			for z: float in [-1.0, 1.0]:
				kasten(Vector3(2.15, 0.12, 3.5), Vector3(seite * (5.8 + x * 2.35), 2.4, z * 2.1), stoff(WARM.darkened(0.25), 0, 0.4, 0.5), Vector3.ZERO, s)
				for f in 3:
					kasten(Vector3(1.95, 0.16, 1.02), Vector3(seite * (5.8 + x * 2.35), 2.4, z * 2.1 + (f - 1) * 1.14), zelle, Vector3.ZERO, s)


## flackern: der Strahl ist an einigen Stellen unterbrochen und schwaecher, ein Teil der Fenster dunkel (Anfangsbild 2, Geschichte JR-15).
func stadt(hell: float, farbe: Color, von: Vector3, nach: Vector3, wellen: bool, flackern := false) -> void:
	kamera.look_at_from_position(von, nach)
	sterne(-130)
	sonne(Vector3(-0.75, -0.35, -0.6), Color("ffe2b8"), 1.5 if hell > 0.9 else 0.55)
	umgebung.ambient_light_energy = 0.4 if hell > 0 else 0.22
	ball(KUGEL, Vector3.ZERO, stoff(Color("26406a"), 0, 0.9))
	# Dunst am Rand der Welt
	schein(Vector3(0, 52, -40), 150, Color("3f7dff"), 0.35 if hell > 0 else 0.16)
	var gebaeude := [stoff(Color("4a5b80"), 0, 0.8), stoff(Color("5a5478"), 0, 0.8), stoff(Color("3d5470"), 0, 0.8), stoff(Color("6a6480"), 0, 0.8)]
	var fenster_an := [stoff(Color("ffd890"), 2.2), stoff(Color("ffeec4"), 2.0), stoff(Color("9fe8ff"), 1.6)]
	var fenster_aus := stoff(Color("141a2a"), 0, 0.3)
	for i in 330:
		var weg := sqrt(zufall.randf()) * 30.0
		var w := zufall.randf() * TAU
		var x := cos(w) * weg * 1.25
		var z := sin(w) * weg * 0.8
		if absf(x) < 2.6 and absf(z) < 2.6:
			continue
		var mitte := 1.0 - weg / 30.0
		var h := zufall.randf_range(1.2, 2.6) + mitte * mitte * zufall.randf_range(1.0, 7.5)
		var b := zufall.randf_range(1.1, 2.0)
		var hoch := Vector3(x, sqrt(KUGEL * KUGEL - x * x - z * z), z).normalized()
		var haus := Node3D.new()
		wurzel.add_child(haus)
		haus.basis = Basis(Quaternion(Vector3.UP, hoch))
		haus.position = hoch * KUGEL
		kasten(Vector3(b, h, b), Vector3(0, h / 2, 0), gebaeude[i % 4], Vector3.ZERO, haus)
		if i % 5 == 0:
			kasten(Vector3(b * 0.45, 0.5, b * 0.45), Vector3(0, h + 0.25, 0), gebaeude[(i + 1) % 4], Vector3.ZERO, haus)
		for stock in int(h / 0.62):
			for spalte in 3:
				# beim Neustart gehen die Fenster von der Mitte nach aussen an
				var an := zufall.randf() < (hell * 0.72 if not wellen else clampf(1.25 - weg / 17.0, 0.02, 0.85))
				kasten(Vector3(b * 0.2, 0.3, 0.04), Vector3((spalte - 1) * b * 0.3, 0.42 + stock * 0.62, b / 2 + 0.01), fenster_an[zufall.randi() % 3] if an else fenster_aus, Vector3.ZERO, haus)
	# Empfangsschuessel in der Stadtmitte
	rolle(1.9, 2.3, 1.2, Vector3(0, KUGEL + 0.5, 0), stoff(HELL, 0, 0.5))
	rolle(2.2, 0.5, 1.0, Vector3(0, KUGEL + 1.7, 0), stoff(Color("8e9ab4"), 0, 0.4, 0.3))
	reifen(1.95, 2.25, Vector3(0, KUGEL + 2.2, 0), stoff(farbe if hell > 0 else Color("2a2f3e"), 3.0 if hell > 0 else 0.0))
	var oben := 90.0 if hell > 0.9 else 80.5
	station(Vector3(0, oben, 0), farbe, 1.0 if hell > 0.9 else 0.8)
	if hell > 0:
		var lang := oben - 4.0 - KUGEL - 2.0
		if flackern:
			# Stuecke mit Luecken dazwischen, unterschiedlich hell: so sieht ein flackernder Strahl im Standbild aus
			var unten := KUGEL + 2.0
			var stuecke := [[0.0, 0.16, 4.0], [0.22, 0.38, 1.2], [0.47, 0.55, 3.0], [0.66, 0.9, 0.7], [0.94, 1.0, 2.5]]
			for s in stuecke:
				var a: float = s[0] * lang
				var e: float = s[1] * lang
				rolle(0.16, 0.16, e - a, Vector3(0, unten + (a + e) / 2, 0), stoff(Color("d8fffa"), s[2]))
		else:
			rolle(0.16, 0.16, lang, Vector3(0, KUGEL + 2.0 + lang / 2, 0), stoff(Color("d8fffa"), 4))
		var huelle := stoff(TUERKIS, 1.2)
		huelle.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		huelle.albedo_color.a = 0.22
		if flackern:
			for s in [[0.0, 0.16], [0.47, 0.55], [0.94, 1.0]]:
				rolle(0.55, 0.55, (s[1] - s[0]) * lang, Vector3(0, KUGEL + 2.0 + (s[0] + s[1]) / 2 * lang, 0), huelle)
		else:
			rolle(0.55, 0.55, lang, Vector3(0, KUGEL + 2.0 + lang / 2, 0), huelle)
		schein(Vector3(0, KUGEL + 2.6, 1), 16, TUERKIS, 0.55)
		lampe(Vector3(0, KUGEL + 7, 3), TUERKIS, 4, 16, false)
	else:
		schein(Vector3(0, oben, 3), 34, ROT, 0.5)
		lampe(Vector3(0, oben - 6, 8), ROT, 9, 40, false)
		lampe(Vector3(0, KUGEL + 14, 10), ROT, 3, 30, false)
	if hell > 0.9:
		schein(Vector3(46, 118, -60), 90, Color("fff0c8"), 1.0)
		ball(4.5, Vector3(46, 118, -60), stoff(Color("fff6dc"), 5))


# ---------- NULL ----------

func auge(ort: Vector3, gross: float, farbe: Color) -> void:
	var a := Node3D.new()
	wurzel.add_child(a)
	a.position = ort
	a.scale = Vector3.ONE * gross
	var glied := stoff(Color("5d5870"), 0, 0.45, 0.5)
	var licht := stoff(farbe, 2.6)
	for i in 16:
		var w := i * TAU / 16
		var d := rad_to_deg(w)
		kasten(Vector3(1.15, 0.8, 0.9), Vector3(cos(w) * 3.2, sin(w) * 3.2, 0), glied, Vector3(0, 0, d - 90), a)
		kasten(Vector3(0.7, 0.09, 0.1), Vector3(cos(w) * 3.35, sin(w) * 3.35, 0.46), licht, Vector3(0, 0, d - 90), a)
		if i % 2 == 0:
			rolle(0.08, 0.08, 1.6, Vector3(cos(w) * 2.1, sin(w) * 2.1, -0.1), stoff(Color("1c1a24"), 0, 0.3), Vector3(0, 0, d - 90), a)
	ball(1.45, Vector3.ZERO, stoff(Color("14121b"), 0, 0.18, 0.3), a)
	reifen(0.86, 1.04, Vector3(0, 0, 1.4), stoff(farbe.lightened(0.6), 2.0), Vector3(90, 0, 0), a)
	rolle(0.88, 0.88, 0.5, Vector3(0, 0, 1.2), stoff(Color("050409"), 0, 0.2), Vector3(90, 0, 0), a)
	var k := CapsuleMesh.new()
	k.radius = 0.19
	k.height = 1.2
	ding(k, Vector3(0, 0, 1.36), stoff(farbe, 5), Vector3.ZERO, a)


func halle(farbe: Color) -> void:
	var wand := stoff(Color("3a3f55"), 0, 0.6, 0.3)
	var rippe := stoff(Color("2a2e42"), 0, 0.5, 0.4)
	for i in 15:
		for j in 7:
			kasten(Vector3(2.9, 1.9, 0.3), Vector3((i - 7) * 3, 1 + j * 2, -7), wand if (i + j) % 3 else stoff(Color("454b63"), 0, 0.6, 0.3))
	for i in 8:
		kasten(Vector3(0.7, 16, 0.9), Vector3((i - 3.5) * 6, 7, -6.5), rippe)
		kasten(Vector3(0.1, 13, 0.1), Vector3((i - 3.5) * 6, 7, -6.0), stoff(farbe, 1.5))
	kasten(Vector3(60, 0.4, 40), Vector3(0, -0.2, 4), stoff(Color("23273a"), 0, 0.22, 0.5))
	for i in 12:
		var w := (i - 5.5) * 0.22
		rolle(0.16, 0.16, 12, Vector3(sin(w) * 9, 10, -4.6), rippe, Vector3(0, 0, rad_to_deg(-w)))


func nachtweih(grafik: String, ort: Vector3, dreh: float, m: Material) -> Node3D:
	var d := GLTFDocument.new()
	var s := GLTFState.new()
	assert(d.append_from_file(grafik + "/nachtweih.glb", s) == OK)
	var n: Node3D = d.generate_scene(s)
	wurzel.add_child(n)
	n.position = ort
	n.rotation_degrees.y = dreh
	for k in n.find_children("*", "MeshInstance3D", true, false):
		k.material_override = m
	return n


func geburt(grafik: String) -> void:
	kamera.fov = 36
	kamera.look_at_from_position(Vector3(2.8, 1.7, 9.0), Vector3(0.7, 1.95, 0))
	umgebung.ambient_light_energy = 0.25
	halle(ROT)
	auge(Vector3(-0.9, 4.7, -3.2), 1.0, ROT)
	rolle(1.6, 2.6, 0.8, Vector3(-0.9, 0.4, -3.2), stoff(Color("34384c"), 0, 0.4, 0.4))
	schein(Vector3(-0.9, 4.7, -3.6), 15, ROT, 0.6)
	lampe(Vector3(-0.9, 4.4, 0.6), ROT, 7, 16)
	strahler(Vector3(5, 7, 7), Vector3(2.2, 1.2, 3), Color("9fc4ff"), 7, 20, 24)
	nachtweih(grafik, Vector3(2.45, 0, 4.4), -28, graubild(grafik, Color("dfe6f5")))


## Nachtweihs Bild enthaelt nur Helligkeit: Kittel hell, Hose und Haar dunkel. Mit einem Farbton wird daraus ein Bild wie bei Nacht.
func graubild(grafik: String, ton: Color) -> StandardMaterial3D:
	var m := stoff(ton, 0, 0.7)
	m.albedo_texture = ImageTexture.create_from_image(Image.load_from_file(grafik + "/nachtweih.png"))
	m.cull_mode = BaseMaterial3D.CULL_DISABLED
	return m


func ping(ort: Vector3, gross: float, dreh: float) -> void:
	var p := Node3D.new()
	wurzel.add_child(p)
	p.position = ort
	p.scale = Vector3.ONE * gross
	p.rotation_degrees.y = dreh
	var weiss := stoff(Color("f2f4f8"), 0, 0.3)
	ball(0.5, Vector3.ZERO, weiss, p)
	for s: float in [-1.0, 1.0]:
		rolle(0.17, 0.17, 0.12, Vector3(s * 0.19, 0.03, 0.47), stoff(Color("101828"), 0, 0.2), Vector3(90, 0, 0), p)
		ball(0.09, Vector3(s * 0.19, 0.04, 0.52), stoff(TUERKIS, 1.8), p)
		rolle(0.16, 0.16, 0.12, Vector3(s * 0.52, 0, 0), stoff(Color("8b97b0"), 0, 0.4), Vector3(0, 0, 90), p)
		rolle(0.02, 0.06, 0.3, Vector3(s * 0.26, 0.52, 0), weiss, Vector3(0, 0, -s * 25), p)
	rolle(0.02, 0.02, 0.4, Vector3(0, 0.66, 0), stoff(Color("8b97b0")), Vector3.ZERO, p)
	ball(0.05, Vector3(0, 0.87, 0), stoff(WARM, 3), p)
	rolle(0.16, 0.04, 0.26, Vector3(0, -0.56, 0), stoff(TUERKIS, 2.5), Vector3.ZERO, p)


func freund() -> void:
	kamera.fov = 36
	kamera.look_at_from_position(Vector3(1.8, 2.6, 11.4), Vector3(0.3, 2.9, 0))
	umgebung.background_color = Color("20304a")
	umgebung.ambient_light_color = Color("bfe4ff")
	umgebung.ambient_light_energy = 0.75
	halle(TUERKIS)
	auge(Vector3(-0.9, 4.7, -3.2), 1.0, TUERKIS)
	rolle(1.6, 2.6, 0.8, Vector3(-0.9, 0.4, -3.2), stoff(Color("aeb8cc"), 0, 0.4, 0.2))
	schein(Vector3(-0.9, 4.7, -3.6), 13, TUERKIS, 0.4)
	sonne(Vector3(-0.5, -0.8, -0.7), Color("fff2dc"), 1.1)
	lampe(Vector3(-0.9, 4.4, 0.6), TUERKIS, 3, 14, false)
	ping(Vector3(2.9, 3.3, 3.2), 1.0, -32)


func heimkehr(grafik: String) -> void:
	kamera.fov = 40
	kamera.look_at_from_position(Vector3(0, 1.6, 9), Vector3(0, 1.6, 0))
	sterne(-150)
	umgebung.ambient_light_energy = 0.4
	sonne(Vector3(-0.6, -0.5, -0.7), Color("ffe8c8"), 1.3)
	ball(58, Vector3(34, -66, -70), stoff(Color("2c4c80"), 0, 0.9))
	schein(Vector3(30, -8, -95), 150, Color("3f7dff"), 0.4)
	station(Vector3(8, 14.5, -42), TUERKIS, 0.95)
	for i in 3:
		faehre(Vector3(2.7 + i * 4.4, 0.7 + i * 1.9, -5.0 - i * 6.5), 1.0)
	# Aussenwand mit rundem Fenster, dahinter Dr. Nachtweih
	var wand := stoff(Color("9aa5bb"), 0, 0.5, 0.3)
	var m := ArrayMesh.new()
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var mitte := Vector2(-3.0, 1.9)
	for i in 96:
		var a := i * TAU / 96
		var b := (i + 1) * TAU / 96
		var r := [Vector2(cos(a), sin(a)), Vector2(cos(b), sin(b))]
		var punkte := [mitte + r[0] * 1.42, mitte + r[1] * 1.42, mitte + r[1] * 2.45, mitte + r[0] * 2.45]
		for k in [0, 2, 1, 0, 3, 2]:
			st.set_normal(Vector3.BACK)
			st.add_vertex(Vector3(punkte[k].x, punkte[k].y, 2.0))
	st.commit(m)
	wand.cull_mode = BaseMaterial3D.CULL_DISABLED
	ding(m, Vector3.ZERO, wand)
	reifen(1.36, 1.62, Vector3(mitte.x, mitte.y, 2.02), stoff(Color("e8b13c"), 0, 0.4, 0.3), Vector3(90, 0, 0))
	reifen(2.36, 2.52, Vector3(mitte.x, mitte.y, 2.0), stoff(TUERKIS, 1.6), Vector3(90, 0, 0))
	for i in 12:
		var w := i * TAU / 12 + 0.13
		rolle(0.07, 0.07, 0.08, Vector3(mitte.x + cos(w) * 2.0, mitte.y + sin(w) * 2.0, 2.04), stoff(Color("5b657c"), 0, 0.3, 0.6), Vector3(90, 0, 0))
	rolle(2.3, 2.3, 0.1, Vector3(mitte.x, mitte.y, 0.3), stoff(Color("6b5a4a"), 0, 0.9), Vector3(90, 0, 0))
	kasten(Vector3(2.2, 0.12, 0.6), Vector3(mitte.x - 0.9, 1.3, 0.6), stoff(Color("4a3c30"), 0, 0.8))
	lampe(Vector3(mitte.x + 0.3, 3.0, 1.6), WARM, 1.6, 6, false)
	nachtweih(grafik, Vector3(mitte.x + 0.1, 0.62, 1.35), 14, graubild(grafik, Color("fff0dc")))


func faehre(ort: Vector3, gross: float) -> void:
	var f := Node3D.new()
	wurzel.add_child(f)
	f.position = ort
	f.scale = Vector3.ONE * gross
	f.rotation_degrees = Vector3(16, -142, 0)
	var weiss := stoff(Color("eef1f6"), 0, 0.35, 0.1)
	var rumpf := CapsuleMesh.new()
	rumpf.radius = 0.55
	rumpf.height = 3.2
	ding(rumpf, Vector3.ZERO, weiss, Vector3(90, 0, 0), f)
	kasten(Vector3(3.2, 0.12, 1.0), Vector3(0, -0.15, -0.5), stoff(Color("e8b13c"), 0, 0.4), Vector3.ZERO, f)
	kasten(Vector3(0.12, 0.9, 0.7), Vector3(0, 0.7, -1.0), stoff(Color("e8b13c"), 0, 0.4), Vector3.ZERO, f)
	for i in 4:
		for s: float in [-1.0, 1.0]:
			ball(0.1, Vector3(s * 0.52, 0.12, 0.8 - i * 0.4), stoff(WARM, 3), f)
	for s: float in [-1.0, 1.0]:
		rolle(0.2, 0.28, 0.5, Vector3(s * 0.7, -0.15, -1.2), stoff(Color("6c7690")), Vector3(-90, 0, 0), f)
		rolle(0.2, 0.02, 1.0, Vector3(s * 0.7, -0.15, -1.9), stoff(Color("7fe8ff"), 4), Vector3(90, 0, 0), f)


# ---------- Schreibtisch ----------

func schreibtisch(text: String, fertig: bool) -> void:
	kamera.fov = 34
	kamera.look_at_from_position(Vector3(0.2, 5.6, 5.2), Vector3(0.1, 0, 0.55))
	umgebung.ambient_light_energy = 0.55 if fertig else 0.3
	umgebung.background_color = Color("0b0f1c")
	var holz := [stoff(Color("6e4a30"), 0, 0.6), stoff(Color("7a5236"), 0, 0.6), stoff(Color("64432b"), 0, 0.6)]
	for i in 9:
		kasten(Vector3(14, 0.3, 0.86), Vector3(0, -0.15, -3.4 + i * 0.88), holz[i % 3])
	# Zettel
	var z := Node3D.new()
	wurzel.add_child(z)
	z.position = Vector3(-0.1, 0.02, -0.15 if fertig else -0.1)
	z.rotation_degrees.y = 4 if fertig else -6
	var breit := 2.9 if fertig else 2.7
	var tief := 2.75 if fertig else 1.75
	kasten(Vector3(breit, 0.02, tief), Vector3.ZERO, stoff(Color("fffdf2") if fertig else Color("ffe873"), 0, 0.9), Vector3.ZERO, z)
	if fertig:
		for s: float in [-1.0, 1.0]:
			kasten(Vector3(0.05, 0.02, tief + 0.2), Vector3(s * (breit / 2 + 0.08), -0.015, 0), stoff(Color("3a4258")), Vector3.ZERO, z)
		kasten(Vector3(breit + 0.21, 0.02, tief + 0.2), Vector3(0, -0.02, 0), stoff(Color("3a4258")), Vector3.ZERO, z)
		kasten(Vector3(0.9, 0.1, 0.2), Vector3(0, 0.05, -tief / 2), stoff(Color("b8c0d0"), 0, 0.3, 0.8), Vector3.ZERO, z)
	else:
		kasten(Vector3(0.9, 0.012, 0.26), Vector3(0, 0.02, -tief / 2 + 0.02), stoff(Color("c8d8ee"), 0, 0.5), Vector3(0, 3, 0), z)
	var l := Label3D.new()
	l.text = text
	l.font_size = 60 if fertig else 72
	l.pixel_size = 0.0031
	l.modulate = Color("1f2a55")
	l.outline_size = 0
	l.line_spacing = 2
	l.position = Vector3(0, 0.03, 0.05)
	l.rotation_degrees.x = -90
	l.shaded = true
	z.add_child(l)
	# Becher
	var becher := stoff(Color("2fae9f"), 0, 0.35)
	rolle(0.42, 0.36, 0.8, Vector3(2.35, 0.4, -0.9), becher)
	rolle(0.36, 0.36, 0.02, Vector3(2.35, 0.805, -0.9), stoff(Color("2b1a10"), 0, 0.15))
	reifen(0.36, 0.44, Vector3(2.35, 0.8, -0.9), becher)
	reifen(0.17, 0.27, Vector3(2.85, 0.42, -0.9), becher, Vector3(90, 0, 0))
	# Bleistift und Schraubenschluessel
	rolle(0.045, 0.045, 1.5, Vector3(1.95, 0.05, 0.75), stoff(Color("e8a93c")), Vector3(90, 24, 0))
	rolle(0.0, 0.045, 0.16, Vector3(1.95 - sin(deg_to_rad(24)) * 0.83, 0.05, 0.75 - cos(deg_to_rad(24)) * 0.83), stoff(Color("3a2a20")), Vector3(-90, 24, 0))
	if not fertig:
		schluessel()
	# Telefon mit blinkendem Licht
	var tel := Node3D.new()
	wurzel.add_child(tel)
	tel.position = Vector3(-2.35, 0, -1.9)
	tel.rotation_degrees.y = 14
	kasten(Vector3(1.5, 0.3, 1.1), Vector3(0, 0.15, 0), stoff(Color("2b3046"), 0, 0.4), Vector3.ZERO, tel)
	kasten(Vector3(0.36, 0.24, 1.2), Vector3(-0.5, 0.42, 0), stoff(Color("1c2032"), 0, 0.35), Vector3.ZERO, tel)
	for i in 9:
		kasten(Vector3(0.17, 0.05, 0.15), Vector3(0.02 + (i % 3) * 0.24, 0.32, -0.2 + (i / 3) * 0.22), stoff(Color("d5dbe8")), Vector3.ZERO, tel)
	ball(0.06, Vector3(0.55, 0.32, -0.42), stoff(TUERKIS if fertig else ROT, 6), tel)
	if fertig:
		ping(Vector3(-2.55, 0.62, 0.35), 0.95, 22)
	lampe(Vector3(-0.6, 4.2, -2.4), WARM if not fertig else Color("fff0d4"), 5 if fertig else 4.2, 11)


func schluessel() -> void:
	var stahl := stoff(Color("a9b4c8"), 0, 0.25, 0.9)
	kasten(Vector3(0.24, 0.09, 1.7), Vector3(-2.5, 0.06, 0.2), stahl, Vector3(0, 18, 0))
	# offenes Maul: Kopf mit zwei Backen
	var kopf := Vector3(-2.5 - sin(deg_to_rad(18)) * 0.95, 0.06, 0.2 - cos(deg_to_rad(18)) * 0.95)
	kasten(Vector3(0.62, 0.09, 0.26), kopf, stahl, Vector3(0, 18, 0))
	for seite: float in [-1.0, 1.0]:
		var weg := Vector3(seite * 0.23, 0, -0.26).rotated(Vector3.UP, deg_to_rad(18))
		kasten(Vector3(0.17, 0.09, 0.34), kopf + weg, stahl, Vector3(0, 18, 0))
