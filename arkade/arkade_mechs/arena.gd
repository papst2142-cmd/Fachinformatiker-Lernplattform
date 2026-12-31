# Arena: Ring aus Bande, Toren, Raengen, Lichtmasten. In Viertel geteilt, damit nur das Sichtbare gezeichnet wird.
extends Node3D
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Bau = preload("res://arkade/arkade_mechs/bau.gd")
const R := 34.0                  # Bande: niedrig, Kamera und hohe Schuesse gehen darueber
const HOCH := 1.9                # Hoehe der Bande
const AUSSEN := 44.0             # Aussenwand mit Toren und Raengen, dahinter der Umgang als Platz fuer die Kamera (Nico 28.12., MX-W23)
const INNEN := 32.6              # so weit kommt ein Mech
const KAMERA := AUSSEN - 1.1     # so weit kommt die Kamera: vor den Torpfeilern (innere Kante 0,8 m vor der Aussenwand)
static var kamera := KAMERA      # nur die Gegenprobe setzt den alten Wert 32,9 (Testprogramm 2)
const N := 12
var mat: Material
var en: Environment
var saeulen := []                # [Ort, Radius, Hoehe, Knoten, Netz, blasses Material, gezeigte Deckkraft]
const BLASS := 0.4               # so viel bleibt von einer Saeule stehen, die vor dem eigenen Mech oder direkt vor der Kamera steht
const NAH := 6                 # bis zu diesem Abstand der Kamera von der Saeule ganz blass, 2 m weiter wieder voll (ausgemessen mit der Pruefung saeulen)
static var blass := true         # false nur fuer die Gegenprobe (saeulen) und Bilder vorher: Saeulen immer undurchsichtig (Testprogramm 2b)
var _warm := 3                   # die ersten Bilder zeichnen das blasse Material mit voller Deckkraft: Godot uebersetzt es dann beim Laden und nicht mitten im Kampf
var kegel := []
# Umgebungslicht als feste Farbe: aus dem Himmelsbild kommt es im Mobile-Renderer bei einfarbigem Hintergrund nicht an (gemessen: Wert 6 statt 0,85 = gleiches Bild)
static func umwelt(hdr: String, e := 1.0, f := Color(0.86, 0.90, 1.0)) -> Environment:
	var en := Environment.new(); var sk := Sky.new(); var pm := PanoramaSkyMaterial.new(); pm.panorama = load("res://arkade/arkade_mechs/tex/" + hdr); sk.sky_material = pm; sk.radiance_size = Sky.RADIANCE_SIZE_256
	en.sky = sk; en.background_mode = Environment.BG_COLOR; en.background_color = Color(0.01, 0.012, 0.016)
	en.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR; en.ambient_light_color = f; en.reflected_light_source = Environment.REFLECTION_SOURCE_SKY; en.ambient_light_energy = e
	en.tonemap_mode = Environment.TONE_MAPPER_ACES; en.tonemap_white = 6.0;
	en.glow_enabled = true; en.glow_intensity = 1.6; en.glow_bloom = 0.05; en.glow_hdr_threshold = 0.7; en.glow_hdr_scale = 2.5; en.adjustment_enabled = true; en.adjustment_saturation = 1.12; en.adjustment_contrast = 1.08; return en
# Dunst mit Godots Tiefennebel (der Raumnebel aus TP1d geht nur mit Forward+, die App zeichnet mit dem Mobile-Renderer)
static func dunst(en: Environment, dichte: float, f: Color) -> void:
	en.fog_enabled = true; en.fog_mode = Environment.FOG_MODE_EXPONENTIAL; en.fog_light_color = f; en.fog_light_energy = 1.0; en.fog_density = dichte; en.fog_sun_scatter = 0.0; en.background_color = f
static func boden_mat(a: String, gr: float, ton: Color, art := 0, nass := 0.0) -> ShaderMaterial:
	var s := ShaderMaterial.new(); s.shader = load("res://arkade/arkade_mechs/s/boden.gdshader")
	for k in [["d", "_d.jpg"], ["nn", "_n.jpg"], ["r", "_r.jpg"]]: s.set_shader_parameter(k[0], load("res://arkade/arkade_mechs/tex/" + a + k[1]))
	s.set_shader_parameter("maske", load("res://arkade/arkade_mechs/tex/platte_m.png")); s.set_shader_parameter("gr", gr); s.set_shader_parameter("ton", ton); s.set_shader_parameter("art", art); s.set_shader_parameter("nass", nass); return s
static func ebene(m: Node3D, g: float, mt: Material) -> void:
	var p := PlaneMesh.new(); p.size = Vector2(g, g); var i := MeshInstance3D.new(); i.mesh = p; i.material_override = mt; i.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; m.add_child(i)
static func spot(m: Node3D, p: Vector3, z: Vector3, f: Color, e: float, r := 40.0, w := 40.0, sch := true) -> SpotLight3D:
	var l := SpotLight3D.new(); m.add_child(l); l.look_at_from_position(p, z, Vector3(0, 1, 0.01)); l.light_color = f; l.light_energy = e; l.spot_range = r; l.spot_angle = w; l.shadow_enabled = sch; l.shadow_blur = 1.5; return l

func bauen(m: Material, ort: int) -> void:
	mat = m; en = umwelt("rogland_clear_night.hdr", 0.8); dunst(en, 0.0085, Color(0.30, 0.225, 0.18) if ort == 0 else Color(0.19, 0.215, 0.29))
	var w := WorldEnvironment.new(); w.environment = en; add_child(w)
	var schrott := ort == 0
	ebene(self, 140, boden_mat("sand_03", 0.11, Color(0.95, 0.80, 0.66) if not schrott else Color(0.84, 0.72, 0.60), 1))
	var pv := PackedVector3Array(); var pu := PackedVector2Array(); var pn := PackedVector3Array()
	for v in 4:
		var b := Bau.new(); b.grob = 0.6; b.schatten = false
		for i in range(v * 3, v * 3 + 3): _feld(b, i, schrott, pv, pu, pn)
		b.rein(self, mat)
	var a := []; a.resize(Mesh.ARRAY_MAX); a[Mesh.ARRAY_VERTEX] = pv; a[Mesh.ARRAY_TEX_UV] = pu; a[Mesh.ARRAY_NORMAL] = pn
	var me := ArrayMesh.new(); me.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a)
	var ps := ShaderMaterial.new(); ps.shader = load("res://arkade/arkade_mechs/s/publikum.gdshader"); ps.set_shader_parameter("b", load("res://arkade/arkade_mechs/tex/publikum.png"))
	var mi := MeshInstance3D.new(); mi.mesh = me; mi.material_override = ps; mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; add_child(mi)
	spot(self, Vector3(-22, 34, 8), Vector3(0, 0, -2), Color(1.0, 0.82, 0.62), 190, 75, 46)
	spot(self, Vector3(26, 28, -26), Vector3(0, 2, 2), Color(0.45, 0.62, 1.0) if not schrott else Color(0.70, 0.72, 0.95), 30, 75, 46, false)
	spot(self, Vector3(8, 30, 34), Vector3(0, 0, -12), Color(0.75, 0.84, 1.0), 14, 80, 50, false)
	for z in [-1.0, 1.0]: spot(self, Vector3(0, 22, 0), Vector3(0, 7, 45 * z), Color(1.0, 0.75, 0.55), 16, 70, 66, false)
	for i in N:
		if i % 3 == 1:
			var w2 := TAU * i / N; var B := Basis(Vector3.UP, w2); kegel.append([B * Vector3(0, 28, -AUSSEN - 15), B * Vector3(0, 0, -R * 0.45), 9.0, Color(0.055, 0.065, 0.09)])

func _feld(b: Bau, i: int, schrott: bool, pv: PackedVector3Array, pu: PackedVector2Array, pn: PackedVector3Array) -> void:
	var w := TAU * i / N; var t := Transform3D(Basis(Vector3.UP, w), Vector3.ZERO); var br := 2 * AUSSEN * tan(PI / N); var um := Transform3D(Basis(Vector3.UP, PI), Vector3.ZERO)
	var I := func(x: float, y: float, z: float, rx := 0.0) -> Transform3D: return t * Transform3D(Basis(Vector3.RIGHT, deg_to_rad(rx)), Vector3(x, y, z))
	# Bande: niedrig, davor laeuft der Kampf, dahinter der Umgang; vor den Toren ein rotes Schiebestueck
	var bb := 2 * R * tan(PI / N); var tor := i % 6 == 0
	b.kasten(I.call(0, 0.9, -R - 0.35), Vector3(bb, 1.8, 0.7), Color(0.30, 0.05, 0.04) if tor else (Color(0.16, 0.17, 0.19) if not schrott else Color(0.24, 0.16, 0.12)))
	b.kasten(I.call(0, 0.6, -R + 0.1), Vector3(bb * 0.98, 1.1, 0.4), Color.WHITE, Bau.STREIFEN); b.kasten(I.call(0, 1.84, -R - 0.35), Vector3(bb * 1.02, 0.12, 0.9), Color(0.35, 0.36, 0.38), Bau.METALL)
	if i % 6 != 0:
		b.kasten(I.call(0, 2.4, -AUSSEN - 0.6), Vector3(br, 4.8, 1.2), Color(0.16, 0.17, 0.19) if not schrott else Color(0.24, 0.16, 0.12))
		b.kasten(I.call(0, 3.2, -AUSSEN + 0.05), Vector3(br * 0.62, 1.5, 0.12), Color(0.9, 0.22, 0.06) if i % 2 == 0 else Color(0.95, 0.62, 0.14), Bau.GLAS, 0.01, 0.55)
		b.bild(I.call(0, 3.2, -AUSSEN + 0.13) * um, Vector2(1.5, 1.5), 4 if i % 2 == 0 else 5); b.bild(I.call(3.0, 3.2, -AUSSEN + 0.13) * um, Vector2(1.4, 1.4), 7); b.bild(I.call(-3.0, 3.2, -AUSSEN + 0.13) * um, Vector2(1.4, 1.4), 7)
	else:   # Tor
		b.kasten(I.call(0, 5.5, -AUSSEN - 1.5), Vector3(br, 11, 0.6), Color(0.05, 0.05, 0.06), Bau.METALL)
		for x in [-1, 1]: b.kasten(I.call(x * (br * 0.5 - 1.4), 6.2, -AUSSEN - 0.4), Vector3(2.8, 12.4, 2.4), Color(0.22, 0.23, 0.25)); b.kasten(I.call(x * (br * 0.5 - 2.9), 5.4, -AUSSEN + 0.6), Vector3(0.25, 9.6, 0.25), Color(1.0, 0.35, 0.10), Bau.GLAS, 0.01, 4.0)
		b.kasten(I.call(0, 11.6, -AUSSEN - 0.3), Vector3(br, 2.4, 2.8), Color(0.30, 0.05, 0.04)); b.bild(I.call(0, 11.6, -AUSSEN + 1.14) * um, Vector2(2.2, 2.2), 4)
		for q in 5: b.kasten(I.call(0, 1.0 + q * 2.0, -AUSSEN - 1.1), Vector3(br - 5.6, 1.7, 0.3), Color(0.24, 0.21, 0.19))
	b.kasten(I.call(0, 5.0, -AUSSEN - 0.6), Vector3(br * 1.04, 0.35, 1.7), Color(0.35, 0.36, 0.38), Bau.METALL)
	for q in 6:  # Raenge
		var z := -AUSSEN - 2.6 - q * 2.3; var y := 5.4 + q * 1.75; var brq := -2 * z * tan(PI / N)
		if i % 6 == 0 and q < 4: continue
		b.kasten(I.call(0, y - 0.62, z + 0.35), Vector3(brq, 1.9, 1.9), Color(0.12, 0.12, 0.14), Bau.GUMMI)
		var A := I.call(0, y - 0.05, z + 0.3) as Transform3D; var hb := brq * 0.5; var u0 := fmod(i * 0.37 + q * 0.23, 1.0); var uv := brq / 12.5; var zo := 0.5 * (q % 2)
		var P := [A * Vector3(-hb, 1.75, 0), A * Vector3(hb, 1.75, 0), A * Vector3(hb, 0, 0), A * Vector3(-hb, 0, 0)]; var U := [Vector2(u0, zo), Vector2(u0 + uv, zo), Vector2(u0 + uv, zo + 0.5), Vector2(u0, zo + 0.5)]
		for k in [0, 1, 2, 0, 2, 3]: pv.append(P[k]); pu.append(U[k]); pn.append(t.basis * Vector3(0, 0.3, 1).normalized())
	if i % 3 == 1:   # Lichtmast
		b.kasten(I.call(0, 14, -AUSSEN - 17), Vector3(1.0, 28, 1.0), Color(0.2, 0.21, 0.23)); b.kasten(I.call(0, 27, -AUSSEN - 16.2, 20), Vector3(7.5, 3.4, 0.6), Color(0.1, 0.1, 0.11), Bau.METALL)
		for q in 8: b.rohr(I.call((q % 4 - 1.5) * 1.7, 27 + (0.8 if q > 3 else -0.8), -AUSSEN - 15.8, 110), 0.6, 0.6, 0.2, Color(0.85, 0.93, 1.0), Bau.GLAS, 8, 9.0)

# Deckung: dicke Saeulen, halten Schuesse und Bahnen auf
func saeulen_setzen(orte: Array) -> void:
	for o in orte:
		var k := Node3D.new(); add_child(k); k.position = o; var b := Bau.new(); b.fein = 0.8
		b.dreh(Transform3D(), [[2.05, 0.0], [2.1, 0.12], [2.1, 0.8], [1.85, 1.0], [1.7, 1.15], [1.7, 4.6], [1.95, 4.8], [2.0, 5.3], [1.8, 5.5], [0.01, 5.55]], Color(0.30, 0.31, 0.34), Bau.LACK, 22)
		b.dreh(Transform3D(), [[1.73, 2.6], [1.78, 2.65], [1.78, 3.15], [1.73, 3.2]], Color(0.75, 0.42, 0.04), Bau.LACK, 22)
		b.rein(k, mat); saeulen.append([o, 2.0, 5.4, k, k.get_child(0), _blassmat(), 1.0])
func _blassmat() -> ShaderMaterial:
	if mat == null: return null      # Pruefungen ohne Bild
	var s := (mat as ShaderMaterial).duplicate() as ShaderMaterial; var c := Shader.new(); c.code = "#define BLASS\n" + (mat as ShaderMaterial).shader.code; s.shader = c; return s
# Deckkraft einer Saeule (Fund MX-W24): blass, wenn sie von der Kamera aus vor dem eigenen Mech steht oder die Kamera direkt an ihr ist.
# Das Ziel haengt nur von der Lage ab; saeulen_zeigen blendet in 0,12 s dorthin, damit im Schub nichts aufblitzt. Schuesse und Bahnen haelt sie unveraendert auf, der Schatten bleibt.
static func deckkraft(s: Array, kam: Vector3, mech: Vector3, breit: float) -> float:
	if not blass: return 1.0
	var a := Vector2(kam.x, kam.z); var m := Vector2(mech.x, mech.z); var c := Vector2(s[0].x, s[0].z); var l := a.distance_to(m); var vor := 0.0
	if l > 0.1:
		var ri := (m - a) / l; var x := (c - a).dot(ri); var quer := absf((c - a).cross(ri)); var rand: float = s[1] + breit * clampf(x / l, 0.0, 1.0)
		var fuss := kam.y * (1.0 - clampf((x + s[1]) / l, 0.0, 1.0))      # so hoch laeuft der Blick zu den Fuessen ueber den hinteren Rand der Saeule
		vor = (1.0 - smoothstep(rand, rand + 1.5, quer)) * smoothstep(-s[1], 0.0, x) * smoothstep(0.0, 1.5, l - x) * (1.0 - smoothstep(s[2], s[2] + 1.0, fuss))
	var nah := 1.0 - smoothstep(NAH, NAH + 2, Vector2(maxf(0.0, a.distance_to(c) - s[1]), maxf(0.0, kam.y - s[2])).length())
	return 1.0 - (1.0 - BLASS) * maxf(vor, nah)
var _uhr := 0.0
func saeulen_zeigen(kam: Vector3, mech: Vector3, breit: float, innen: bool, uhr: float) -> void:
	_warm = maxi(0, _warm - 1); var dt := maxf(0.0, uhr - _uhr); _uhr = uhr
	for s in saeulen:
		s[6] = move_toward(s[6], 1.0 if innen else deckkraft(s, kam, mech, breit), dt * 5.0); var d: float = s[6]; var n: MeshInstance3D = s[4]; var mm: Material = mat if d > 0.995 and _warm == 0 else s[5]
		if n.material_override != mm: n.material_override = mm
		if mm != mat and mm: (mm as ShaderMaterial).set_shader_parameter("deckkraft", d)
# Erste Saeule auf der Strecke: Abstand vom Anfang, sonst INF
func saeule_auf(a: Vector3, b: Vector3, dick := 0.0) -> float:
	var best := INF; var A := Vector2(a.x, a.z); var B := Vector2(b.x, b.z); var l2 := A.distance_to(B); var l3 := a.distance_to(b)
	if l2 < 0.01: return best
	for s in saeulen:
		var q := Geometry2D.segment_intersects_circle(A, B, Vector2(s[0].x, s[0].z), s[1] + dick)
		if q >= 0.0 and A.distance_to(Vector2(s[0].x, s[0].z)) > s[1] + dick:
			if a.y + (b.y - a.y) * q < s[2]: best = minf(best, q * l3)
	return best
# Strecke bis zur Bande, zur Aussenwand oder zum Boden
static func ende(a: Vector3, d: Vector3) -> float:
	var t := 400.0
	if d.y < -0.0001: t = minf(t, -a.y / d.y)
	var A := d.x * d.x + d.z * d.z; var B := 2.0 * (a.x * d.x + a.z * d.z); var l2 := a.x * a.x + a.z * a.z
	if A < 1e-6: return t
	for w in [[R - 0.4, HOCH], [AUSSEN - 0.4, 12.0]]:      # erst die niedrige Bande, dann die Aussenwand
		var D: float = B * B - 4.0 * A * (l2 - w[0] * w[0]); if D <= 0.0: continue
		var q := (-B + sqrt(D)) / (2.0 * A)
		if q > 0.0 and a.y + d.y * q < w[1]: t = minf(t, q)
	return t
# Geschoss auf dem Weg von a nach b an Bande oder Aussenwand?
static func an_wand(a: Vector3, b: Vector3) -> bool:
	var l := Vector2(b.x, b.z).length(); return l > AUSSEN - 0.4 or (l > R - 0.4 and Vector2(a.x, a.z).length() <= R - 0.4 and b.y < HOCH)
