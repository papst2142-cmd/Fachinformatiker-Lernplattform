# Flaeche: sammelt alle Formen einer gezeichneten Anzeige (Tafeln, Balken, Boegen, Linien, Kreise) in EINEM Dreiecksnetz
# und gibt danach Bilder und Schrift in fester Reihenfolge aus. Grund (ARK-107, gemessen in Godot 4.8 Mobile): jede
# abgerundete Tafel (StyleBoxFlat), jeder Kreis und jeder Bogen ist in Godot ein eigener Zeichenaufruf (Bogen sogar 3),
# und jeder Wechsel zwischen Form und Schrift bricht die Zusammenfassung. So braucht die Kampfanzeige 3 bis 6 statt 124.
# Reihenfolge der Ausgabe: alle Formen (in Aufrufreihenfolge, also Balken ueber Tafeln) -> Bilder -> Schriftumrisse -> Schrift.
extends RefCounted
const FEDER := 1.0        # Breite der weichen Kante in Bildpunkten (wie anti_aliasing_size von StyleBoxFlat)
const ECKE := 8           # Stuecke je abgerundeter Ecke (wie corner_detail von StyleBoxFlat)
var ci: CanvasItem
var tr := Transform2D()   # aktuelle Lage (wie draw_set_transform)
var farbe := Color.WHITE  # wird mit jeder Farbe malgenommen (modulate der Knoepfe und Tafeln)
var p := PackedVector2Array()
var c := PackedColorArray()
var bilder := []          # [Bild, Ziel, Quelle, Farbe, Lage]
var texte := []           # [Schrift, Ort, Text, Ausrichtung, Breite, Groesse, Farbe, Umriss, Lage]

func _init(item: CanvasItem) -> void: ci = item
func anfang() -> void: p.clear(); c.clear(); bilder.clear(); texte.clear(); tr = Transform2D(); farbe = Color.WHITE
func lage(t: Transform2D) -> void: tr = t

# --- Grundformen (Punkte in Anzeige-Massen, Lage wird angewandt)
func _dreieck(a: Vector2, b: Vector2, d: Vector2, fa: Color, fb: Color, fd: Color) -> void:
	p.append(tr * a); p.append(tr * b); p.append(tr * d); c.append(fa * farbe); c.append(fb * farbe); c.append(fd * farbe)
func _viereck(a: Vector2, b: Vector2, d: Vector2, e: Vector2, fa: Color, fb: Color, fd: Color, fe: Color) -> void:
	_dreieck(a, b, d, fa, fb, fd); _dreieck(a, d, e, fa, fd, fe)
static func _klar(f: Color) -> Color: return Color(f.r, f.g, f.b, 0.0)
# Band zwischen zwei gleich langen Punktreihen (offen oder geschlossen)
func _band(innen: PackedVector2Array, aussen: PackedVector2Array, fi: Color, fa: Color, zu: bool) -> void:
	var n := innen.size(); var m := n if zu else n - 1
	for i in m:
		var j := (i + 1) % n
		_viereck(innen[i], innen[j], aussen[j], aussen[i], fi, fi, fa, fa)
func _faecher(rand: PackedVector2Array, mitte: Vector2, f: Color) -> void:
	for i in rand.size(): _dreieck(mitte, rand[i], rand[(i + 1) % rand.size()], f, f, f)

# Umriss eines abgerundeten Rechtecks, um d nach aussen (d < 0 nach innen) verschoben, im Uhrzeigersinn, immer 4 * (ECKE + 1) Punkte
static func rund(r: Rect2, rad: float, d := 0.0) -> PackedVector2Array:
	var o := PackedVector2Array(); var q := clampf(rad, 0.0, minf(r.size.x, r.size.y) * 0.5); var rr := r.grow(d); var qq := maxf(q + d, 0.0)
	var ecken := [[rr.position + Vector2(qq, qq), PI], [Vector2(rr.end.x - qq, rr.position.y + qq), PI * 1.5], [rr.end - Vector2(qq, qq), 0.0], [Vector2(rr.position.x + qq, rr.end.y - qq), PI * 0.5]]
	for e in ecken:
		for i in ECKE + 1:
			var w: float = e[1] + PI * 0.5 * i / ECKE; o.append(e[0] + Vector2(cos(w), sin(w)) * qq)
	return o

# Abgerundete Flaeche mit weicher Kante (wie StyleBoxFlat mit anti_aliasing)
func flaeche(r: Rect2, rad: float, f: Color, weich := true) -> void:
	if f.a <= 0.0: return
	var h := FEDER * 0.5 if weich else 0.0
	var innen := rund(r, rad, -h); _faecher(innen, r.get_center(), f)
	if weich: _band(innen, rund(r, rad, h), f, _klar(f), true)
# StyleBoxFlat nachgebaut: Grund, Rand, weiche Aussenkante
func tafel(st: StyleBox, r: Rect2) -> void:
	var s: StyleBoxFlat = st.echt if st.get("echt") != null else st      # Kasten (kasten.gd) oder StyleBoxFlat
	var rad := float(s.corner_radius_top_left); var bw := float(s.border_width_top); var h := FEDER * 0.5 if s.anti_aliasing else 0.0
	var aussen := rund(r, rad, -h)
	if bw > 0.0 and s.border_color.a > 0.0:
		var inn := rund(r, rad, -bw)
		if s.bg_color.a > 0.0: _faecher(inn, r.get_center(), s.bg_color)
		_band(inn, aussen, s.border_color, s.border_color, true)
		if h > 0.0: _band(aussen, rund(r, rad, h), s.border_color, _klar(s.border_color), true)
	else:
		if s.bg_color.a > 0.0: _faecher(aussen, r.get_center(), s.bg_color)
		if h > 0.0 and s.bg_color.a > 0.0: _band(aussen, rund(r, rad, h), s.bg_color, _klar(s.bg_color), true)
func rechteck(r: Rect2, f: Color) -> void: _viereck(r.position, Vector2(r.end.x, r.position.y), r.end, Vector2(r.position.x, r.end.y), f, f, f, f)
func vieleck(pk: PackedVector2Array, f: PackedColorArray) -> void:      # nur gewoelbte Vielecke (Pfeil, Randleuchten), Farbe je Ecke
	for i in range(1, pk.size() - 1): _dreieck(pk[0], pk[i], pk[i + 1], f[0], f[i], f[i + 1])
func kreis(o: Vector2, r: float, f: Color) -> void:
	var k := PackedVector2Array(); var n := clampi(int(r * 1.2), 12, 48)
	for i in n: k.append(o + Vector2(cos(TAU * i / n), sin(TAU * i / n)) * r)
	_faecher(k, o, f)
# Bogen mit Breite b und n Punkten (wie draw_arc mit antialiased = true)
func bogen(o: Vector2, r: float, a0: float, a1: float, n: int, f: Color, b: float, weich := true) -> void:
	var i0 := PackedVector2Array(); var i1 := PackedVector2Array(); var w0 := PackedVector2Array(); var w1 := PackedVector2Array()
	var h := b * 0.5
	for i in n:
		var w := lerpf(a0, a1, float(i) / (n - 1)); var v := Vector2(cos(w), sin(w))
		i0.append(o + v * (r - h)); i1.append(o + v * (r + h)); w0.append(o + v * (r - h - FEDER)); w1.append(o + v * (r + h + FEDER))
	_band(i0, i1, f, f, false)
	if weich: _band(i0, w0, f, _klar(f), false); _band(i1, w1, f, _klar(f), false)
# Linie (wie draw_line mit antialiased = true); ueber = Verlaengerung an den Enden (Ecken von Linienzuegen)
func linie(a: Vector2, b: Vector2, f: Color, breite: float, weich := true, ueber := 0.0) -> void:
	var d := (b - a).normalized(); var n := Vector2(-d.y, d.x) * breite * 0.5; var nf := Vector2(-d.y, d.x) * (breite * 0.5 + FEDER)
	a -= d * ueber; b += d * ueber
	_viereck(a - n, b - n, b + n, a + n, f, f, f, f)
	if weich: _viereck(a + n, b + n, b + nf, a + nf, f, f, _klar(f), _klar(f)); _viereck(a - n, b - n, b - nf, a - nf, f, f, _klar(f), _klar(f))
func linienzug(pk: PackedVector2Array, f: Color, breite: float, weich := true) -> void:
	for i in pk.size() - 1: linie(pk[i], pk[i + 1], f, breite, weich, breite * 0.25)

# --- Bilder und Schrift werden gesammelt und nach den Formen ausgegeben
func bild(t: Texture2D, ziel: Rect2, f := Color.WHITE, quelle := Rect2()) -> void: bilder.append([t, ziel, quelle, f * farbe, tr])
func text(fo: Font, o: Vector2, s: String, ausr: int, br: float, g: int, f: Color, umriss: int, uf: Color) -> void: texte.append([fo, o, s, ausr, br, g, f * farbe, umriss, uf * farbe, tr])
# mehrzeilige Schrift (wie draw_multiline_string)
var mehr := []
func mehrzeilig(fo: Font, o: Vector2, s: String, br: float, g: int, n: int, f: Color) -> void: mehr.append([fo, o, s, br, g, n, f * farbe, tr])

func ende() -> void:
	if p.size() > 0:
		var idx := PackedInt32Array(); idx.resize(p.size())
		for i in p.size(): idx[i] = i
		RenderingServer.canvas_item_add_triangle_array(ci.get_canvas_item(), idx, p, c)
	for b in bilder:
		ci.draw_set_transform_matrix(b[4])
		if b[2].size == Vector2.ZERO: ci.draw_texture_rect(b[0], b[1], false, b[3])
		else: ci.draw_texture_rect_region(b[0], b[1], b[2], b[3])
	# erst alle Umrisse, dann alle Schriften, je Schrift zusammen: jeder Wechsel des Schriftbildes waere ein eigener Aufruf
	var fonts := []
	for t in texte: if t[0] not in fonts: fonts.append(t[0])
	for fo in fonts:
		for t in texte: if t[0] == fo and t[7] > 0: ci.draw_set_transform_matrix(t[9]); ci.draw_string_outline(t[0], t[1], t[2], t[3], t[4], t[5], t[7], t[8])
	for t in mehr: if t[0] not in fonts: fonts.append(t[0])
	for fo in fonts:
		for t in texte: if t[0] == fo: ci.draw_set_transform_matrix(t[9]); ci.draw_string(t[0], t[1], t[2], t[3], t[4], t[5], t[6])
		for t in mehr: if t[0] == fo: ci.draw_set_transform_matrix(t[7]); ci.draw_multiline_string(t[0], t[1], t[2], HORIZONTAL_ALIGNMENT_LEFT, t[3], t[4], t[5], t[6])
	ci.draw_set_transform_matrix(Transform2D()); mehr.clear(); anfang()
