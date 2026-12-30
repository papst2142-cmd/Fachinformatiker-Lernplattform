# Bodennetz aus einer Hoehe je Ort: grosse Dreiecke, wo es eben ist, kleine an Kanten. Jedes Dreieck wird halbiert, solange die wahre Hoehe in
# der Mitte seiner laengsten Seite um mehr als fehler abweicht. Der Fehler zaehlt auch fuer die groesseren Dreiecke darueber, darum passen
# Nachbarn ohne Ritze aneinander.
class_name Feinnetz
extends RefCounted

const FEIN := 128   # Teilung im feinsten Fall (Zweierpotenz)
const HAELFTEN := [[Vector2i(0, 0), Vector2i(FEIN, FEIN), Vector2i(FEIN, 0)], [Vector2i(FEIN, FEIN), Vector2i(0, 0), Vector2i(0, FEIN)]]

var unter := -INF   # Dreiecke ganz unter dieser Hoehe fallen weg
var _bereich: Rect2
var _hoehe: Callable
var _gewicht: Callable
var _abw := PackedFloat32Array()
var _hoch := PackedFloat32Array()
var _ecke := {}
var _st := SurfaceTool.new()
var _fehler := 0.0
var _neu := false

# hoehe(x, z), gewicht(Ort) = wie viel ein Fehler dort zaehlt
func _init(bereich: Rect2, hoehe: Callable, gewicht: Callable) -> void:
	_bereich = bereich
	_hoehe = hoehe
	_gewicht = gewicht
	for j in FEIN + 1:
		for i in FEIN + 1:
			var o := _ort(Vector2i(i, j))
			_hoch.append(hoehe.call(o.x, o.y))
	_abw.resize(_hoch.size())
	# bis sich nichts mehr aendert: Nachbarn teilen sich die Seitenmitten, ein zu kleiner Wert liesse dort eine Ritze
	_neu = true
	while _neu:
		_neu = false
		for d in HAELFTEN:
			_messen(d[0], d[1], d[2])

func netz(fehler: float) -> ArrayMesh:
	_fehler = fehler
	_st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for d in HAELFTEN:
		_teilen(d[0], d[1], d[2])
	return _st.commit()

func _ort(p: Vector2i) -> Vector2:
	return _bereich.position + _bereich.size * Vector2(p) / FEIN

func _y(p: Vector2i) -> float:
	return _hoch[p.y * (FEIN + 1) + p.x]

# Kleinstes Dreieck: Schenkel von einem Rasterschritt
func _klein(a: Vector2i, c: Vector2i) -> bool:
	return absi(a.x - c.x) + absi(a.y - c.y) <= 1

# a, b = laengste Seite, c = Ecke gegenueber
func _messen(a: Vector2i, b: Vector2i, c: Vector2i) -> float:
	if _klein(a, c):
		return 0.0
	var m := (a + b) / 2
	var i := m.y * (FEIN + 1) + m.x
	var e: float = absf((_y(a) + _y(b)) / 2.0 - _y(m)) * _gewicht.call(_ort(m))
	e = maxf(e, maxf(_messen(c, a, m), _messen(b, c, m)))
	if e > _abw[i] + 1e-5:   # mehr als die Rundung der Ablage
		_abw[i] = e
		_neu = true
	return _abw[i]

func _teilen(a: Vector2i, b: Vector2i, c: Vector2i) -> void:
	var m := (a + b) / 2
	if not _klein(a, c) and _abw[m.y * (FEIN + 1) + m.x] > _fehler:
		_teilen(c, a, m)
		_teilen(b, c, m)
		return
	if maxf(_y(a), maxf(_y(b), _y(c))) < unter:
		return
	for p in [a, c, b]:
		if not _ecke.has(p):
			_ecke[p] = _ecke.size()
			var o := _ort(p)
			var e := 0.25
			_st.set_normal(Vector3(_hoehe.call(o.x - e, o.y) - _hoehe.call(o.x + e, o.y), 2.0 * e, _hoehe.call(o.x, o.y - e) - _hoehe.call(o.x, o.y + e)).normalized())
			_st.add_vertex(Vector3(o.x, _y(p), o.y))
		_st.add_index(_ecke[p])
