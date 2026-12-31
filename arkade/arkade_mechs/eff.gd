# Alle Funken, Rauch, Blitze, Spuren in EINEM Zeichenaufruf (MultiMesh). Jedes Bild neu gefuellt und nach Tiefe sortiert.
extends MultiMeshInstance3D
const MAX := 520
var cam: Camera3D
var l := []                       # nur dieses Bild: [Tiefe, x-Achse, y-Achse, Ort, Farbe, Staerke, Art, zufall]
var p := []                       # Teilchen: {o, v, g0, g1, f, st, art, t, d, schwer, dr, bremse, streif}
var licht := []                   # Lichtblitze: [OmniLight3D, Rest, Dauer, Staerke]
var puffer := PackedFloat32Array()
var zz := 0.0
func _init() -> void:
	var q := QuadMesh.new(); q.size = Vector2(1, 1)
	multimesh = MultiMesh.new(); multimesh.transform_format = MultiMesh.TRANSFORM_3D; multimesh.use_colors = true; multimesh.use_custom_data = true; multimesh.mesh = q; multimesh.instance_count = MAX
	var sm := ShaderMaterial.new(); sm.shader = load("res://arkade/arkade_mechs/s/effekt.gdshader"); material_override = sm; cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	custom_aabb = AABB(Vector3(-90, -5, -90), Vector3(180, 90, 180)); puffer.resize(MAX * 20)
	for i in 4:
		var o := OmniLight3D.new(); o.visible = false; o.omni_range = 12; add_child(o); licht.append([o, 0.0, 1.0, 0.0])
func bb(o: Vector3, g: float, f: Color, st: float, art: int, dr := 0.0) -> void:
	var B := cam.global_basis; var c := cos(dr) * g * 2.0; var s := sin(dr) * g * 2.0
	l.append([cam.global_position.distance_squared_to(o), B.x * c + B.y * s, B.y * c - B.x * s, o, f, st, art])
func strahl(a: Vector3, b: Vector3, br: float, f: Color, st: float, art := 3) -> void:   # leuchtende Spur a->b
	var q := (b - a).cross(cam.global_position - a).normalized() * br * 2.0; var m := (a + b) * 0.5
	l.append([cam.global_position.distance_squared_to(m), q, a - b, m, f, st, art])
func teilchen(o: Vector3, v: Vector3, g0: float, g1: float, f: Color, st: float, art: int, d: float, schwer := 0.0, bremse := 0.0, streif := 0.0) -> void:
	if p.size() > 420: p.pop_front()
	zz = fmod(zz + 0.618, 1.0); p.append({o = o, v = v, g0 = g0, g1 = g1, f = Color(f.r, f.g, f.b, zz), st = st, art = art, t = 0.0, d = d, schwer = schwer, dr = zz * TAU, bremse = bremse, streif = streif})
func blitz(o: Vector3, f: Color, e: float, r: float, d: float) -> void:
	var b: Array = licht[0]
	for q in licht:
		if q[1] < b[1]: b = q
	b[0].position = o; b[0].light_color = f; b[0].omni_range = r; b[0].visible = true; b[1] = d; b[2] = d; b[3] = e; b[0].light_energy = e
static func zuf(a: float) -> Vector3: return Vector3(randf_range(-a, a), randf_range(-a, a), randf_range(-a, a))
func funken(o: Vector3, ri: Vector3, n: int, f := Color(1.0, 0.62, 0.22), wucht := 9.0) -> void:
	for i in n: teilchen(o, ri * wucht * randf_range(0.3, 1.0) + zuf(wucht * 0.55), 0.045, 0.02, f, 8.0, 3, randf_range(0.18, 0.5), 16.0, 1.0, 0.05)
func staub(o: Vector3, n: int, g: float, f := Color(0.42, 0.33, 0.25), dichte := 0.24) -> void:
	for i in n: var a := randf() * TAU; teilchen(o + Vector3(cos(a), 0.25, sin(a)) * g * 0.5, Vector3(cos(a) * 2.4, randf_range(0.4, 1.2), sin(a) * 2.4) * g * 0.7, g * 0.6, g * 1.5, f, dichte, 1, randf_range(0.6, 1.1), 0.0, 2.4)
func rauch(o: Vector3, g: float, d := 1.2, f := Color(0.30, 0.29, 0.29), dichte := 0.45, v := Vector3(0, 1.0, 0)) -> void: teilchen(o + zuf(g * 0.2), v + zuf(0.3), g * 0.6, g * 1.7, f, dichte, 1, d, 0.0, 0.6)
func knall(o: Vector3, g: float, f := Color(1.0, 0.55, 0.18)) -> void:
	teilchen(o, Vector3.ZERO, g * 0.7, g * 1.3, f, 5.0, 2, 0.13); teilchen(o, Vector3.ZERO, g * 0.8, g * 1.1, f, 1.8, 0, 0.22); teilchen(o, Vector3.ZERO, g * 0.3, g * 1.15, f, 0.7, 4, 0.20)
	for i in int(4 + g * 1.5): teilchen(o + zuf(g * 0.35), zuf(g * 1.1) + Vector3(0, g * 0.5, 0), g * 0.35, g * 0.95, Color(0.24, 0.20, 0.18), 0.55, 1, randf_range(0.7, 1.4), -0.6, 1.8)
	funken(o, Vector3(0, 0.5, 0), int(6 + g * 3.0), f.lightened(0.2), 7.0 + g * 2.0); blitz(o, f, 5.0 + g * 2.0, 7.0 + g * 4.0, 0.28)
func tick(dt: float) -> void:
	var i := p.size() - 1
	while i >= 0:
		var q: Dictionary = p[i]; q.t += dt
		if q.t >= q.d: p.remove_at(i)
		else: q.v = q.v * exp(-q.bremse * dt) + Vector3(0, -q.schwer * dt, 0); q.o += q.v * dt; if q.o.y < 0.05 and q.v.y < 0.0: q.o.y = 0.05; q.v *= Vector3(0.6, -0.35, 0.6)
		i -= 1
	for e in licht:
		if e[1] > 0.0:
			e[1] -= dt; e[0].light_energy = e[3] * maxf(0.0, e[1] / e[2])
			if e[1] <= 0.0: e[0].visible = false
func zeichnen() -> void:
	for q in p:
		var u: float = q.t / q.d
		if q.streif > 0.0: strahl(q.o, q.o + q.v * q.streif, q.g0, q.f, q.st * (1.0 - u * u)); continue
		var st: float = q.st * ((1.0 - u) if q.art != 1 else minf(u * 6.0, 1.0) * (1.0 - u))
		bb(q.o, lerpf(q.g0, q.g1, sqrt(u)), q.f, st, q.art, q.dr + (u * 0.5 if q.art == 1 else 0.0))
	l.sort_custom(func(x, y): return x[0] > y[0])
	if l.size() > MAX: l = l.slice(l.size() - MAX)
	var n := l.size(); var j := 0
	for e in l:
		var x: Vector3 = e[1]; var y: Vector3 = e[2]; var o: Vector3 = e[3]; var f: Color = e[4]
		puffer[j] = x.x; puffer[j + 1] = y.x; puffer[j + 2] = 0.0; puffer[j + 3] = o.x; puffer[j + 4] = x.y; puffer[j + 5] = y.y; puffer[j + 6] = 0.0; puffer[j + 7] = o.y; puffer[j + 8] = x.z; puffer[j + 9] = y.z; puffer[j + 10] = 0.0; puffer[j + 11] = o.z
		puffer[j + 12] = f.r; puffer[j + 13] = f.g; puffer[j + 14] = f.b; puffer[j + 15] = f.a; puffer[j + 16] = e[5]; puffer[j + 17] = e[6]; puffer[j + 18] = 0.0; puffer[j + 19] = 0.0; j += 20
	multimesh.buffer = puffer; multimesh.visible_instance_count = n; l.clear()
