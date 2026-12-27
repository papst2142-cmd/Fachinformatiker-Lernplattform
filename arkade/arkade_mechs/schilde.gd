# Schildflaechen: Front (Wand vor dem Mech), Aufstell (zwischen zwei Masten), Kuppel. Der Huellschild braucht kein Netz, er steckt in stahl.gdshader.
extends RefCounted
const EIGEN := Color(0.10, 0.45, 1.0)
const FEIND := Color(1.0, 0.30, 0.08)
# Gitter aus P(u, v) mit u, v in -1..1. UV = Meter fuer die Waben, UV2.x = Naehe zum Rand
static func _gitter(nx: int, ny: int, f: Color, ort: Callable, rand: Callable, meter: Vector2) -> ArrayMesh:
	var V := PackedVector3Array(); var N := PackedVector3Array(); var U := PackedVector2Array(); var W := PackedVector2Array(); var C := PackedColorArray()
	for j in ny:
		for i in nx:
			for q in [[0, 0], [1, 0], [1, 1], [0, 0], [1, 1], [0, 1]]:
				var u: float = 2.0 * (i + q[0]) / nx - 1.0; var v: float = 2.0 * (j + q[1]) / ny - 1.0; var p: Vector3 = ort.call(u, v)
				var a: Vector3 = ort.call(u + 0.01, v) - ort.call(u - 0.01, v); var b: Vector3 = ort.call(u, v + 0.01) - ort.call(u, v - 0.01); var n := a.cross(b)
				V.append(p); N.append(n.normalized() if n.length() > 1e-9 else Vector3.UP); U.append(Vector2(u * meter.x, v * meter.y)); W.append(Vector2(rand.call(u, v), 0)); C.append(f)
	var x := []; x.resize(Mesh.ARRAY_MAX); x[Mesh.ARRAY_VERTEX] = V; x[Mesh.ARRAY_NORMAL] = N; x[Mesh.ARRAY_TEX_UV] = U; x[Mesh.ARRAY_TEX_UV2] = W; x[Mesh.ARRAY_COLOR] = C
	var m := ArrayMesh.new(); m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, x); return m
static func _ecke(u: float, v: float) -> float: return pow(pow(absf(u), 6.0) + pow(absf(v), 6.0), 1.0 / 6.0)
static func front(gr: float, f: Color) -> ArrayMesh:
	var r := 4.3 * gr; return _gitter(16, 10, f, func(u, v): return Vector3(sin(u * 0.92) * r, (3.5 + v * 3.3) * gr, -cos(u * 0.92) * r - v * v * 0.25), _ecke, Vector2(r * 0.92, 3.3 * gr) * 1.5)
static func aufstell(br: float, f: Color) -> ArrayMesh:
	return _gitter(12, 8, f, func(u, v): return Vector3(u * br, 2.42 + v * 2.1, -0.5 * (1.0 - u * u)), _ecke, Vector2(br, 2.1) * 1.5)
static func kuppel(r: float, f: Color) -> ArrayMesh:
	return _gitter(32, 9, f, func(u, v): var h: float = (v + 1.0) * PI / 4.0; return Vector3(sin(u * PI) * cos(h), sin(h), cos(u * PI) * cos(h)) * r, func(_u, v): return 0.90 if v < -0.99 else 0.0, Vector2(r * PI * 0.8, r * PI * 0.25) * 1.2)
static func zeige(eltern: Node3D, me: ArrayMesh, t: Transform3D, treffer := Vector3(0, -99, 0), rund := 0.0, hell := 1.0) -> MeshInstance3D:
	var n := MeshInstance3D.new(); n.mesh = me; n.transform = t; n.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var s := ShaderMaterial.new(); s.shader = load("res://arkade/arkade_mechs/s/wabe.gdshader"); s.set_shader_parameter("treffer", treffer); s.set_shader_parameter("rund", rund); s.set_shader_parameter("hell", hell); n.material_override = s; eltern.add_child(n); return n
