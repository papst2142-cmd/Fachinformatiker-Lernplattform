# Gemeinsames Aussehen: Schriften, Farben, Tafeln.
extends RefCounted
const R := Color("ff6a4d"); const G := Color("7fd88a"); const B := Color("58c1ff"); const O := Color("ffb347"); const C := Color("f6f3ec"); const M := Color("aeb6c2")
static var f1: Font = load("res://arkade/arkade_mechs/schrift/normal.ttf")
static var f2: Font = load("res://arkade/arkade_mechs/schrift/halbfett.ttf")
static var f3: Font = load("res://arkade/arkade_mechs/schrift/fett.ttf")
const Kasten = preload("res://arkade/arkade_mechs/kasten.gd")
# Tafel als Kasten: zeichnet sich nicht selbst, der Maler der Ebene (maler.gd) oder die Kampfanzeige (flaeche.gd) zeichnet sie (ARK-107)
static func tafel(rad := 22, f := Color(0.065, 0.085, 0.115, 0.88), rand := Color(1, 1, 1, 0.16), dick := 2) -> StyleBox:
	var s := StyleBoxFlat.new(); s.bg_color = f; s.set_corner_radius_all(rad); s.set_border_width_all(dick); s.border_color = rand; s.anti_aliasing = true; s.set_content_margin_all(18); return Kasten.new(s)
static func thema() -> Theme:
	var t := Theme.new(); t.default_font = f2; t.default_font_size = 24
	t.set_color("font_color", "Label", C)
	t.set_stylebox("normal", "Button", tafel(16, Color(0.10, 0.13, 0.17, 0.92))); t.set_stylebox("hover", "Button", tafel(16, Color(0.17, 0.21, 0.27, 0.96), Color(1, 1, 1, 0.4))); t.set_stylebox("pressed", "Button", tafel(16, Color(0.22, 0.17, 0.10, 0.96), O)); t.set_stylebox("hover_pressed", "Button", t.get_stylebox("pressed", "Button"))
	t.set_stylebox("focus", "Button", tafel(16, Color(0, 0, 0, 0), O, 3)); t.set_stylebox("disabled", "Button", tafel(16, Color(0.08, 0.09, 0.11, 0.8), Color(1, 1, 1, 0.07)))
	for k in ["font_color", "font_hover_color", "font_focus_color", "font_pressed_color"]: t.set_color(k, "Button", C)
	t.set_color("font_disabled_color", "Button", Color(1, 1, 1, 0.35)); t.set_stylebox("panel", "PanelContainer", tafel()); return t
static func text(ci: Object, p: Vector2, s: String, g: int, f := C, dick := 2, br := -1.0, ausr := HORIZONTAL_ALIGNMENT_LEFT, umriss := 0) -> void:
	var fo: Font = [f1, f1, f2, f3][dick]; var fl = ci if ci.has_method("tafel") else ci.get("fl")      # ci: CanvasItem oder Flaeche
	if fl != null: fl.text(fo, p, s, ausr, br, g, f, umriss, Color(0, 0, 0, 0.75 * f.a)); return      # Anzeige mit Flaeche: Schrift kommt gesammelt ueber alle Formen
	if umriss > 0: ci.draw_string_outline(fo, p, s, ausr, br, g, umriss, Color(0, 0, 0, 0.75 * f.a))
	ci.draw_string(fo, p, s, ausr, br, g, f)
static func breite(s: String, g: int, dick := 2) -> float: return ([f1, f1, f2, f3][dick] as Font).get_string_size(s, HORIZONTAL_ALIGNMENT_LEFT, -1, g).x
static func balken(ci: Object, r: Rect2, u: float, f: Color) -> void:
	var fl = ci if ci.has_method("tafel") else ci.get("fl")
	if fl != null:
		fl.flaeche(r, int(r.size.y * 0.5), Color(1, 1, 1, 0.14))
		if u > 0.005: fl.flaeche(Rect2(r.position, Vector2(maxf(r.size.x * minf(u, 1.0), r.size.y), r.size.y)), int(r.size.y * 0.5), f)
		return
	var s := StyleBoxFlat.new(); s.set_corner_radius_all(int(r.size.y * 0.5)); s.bg_color = Color(1, 1, 1, 0.14); ci.draw_style_box(s, r)
	if u > 0.005: var q := StyleBoxFlat.new(); q.set_corner_radius_all(int(r.size.y * 0.5)); q.bg_color = f; ci.draw_style_box(q, Rect2(r.position, Vector2(maxf(r.size.x * minf(u, 1.0), r.size.y), r.size.y)))
static func zeit(t: float) -> String: return "%d:%04.1f" % [int(t) / 60, fmod(t, 60.0)]
static func geld(n: int) -> String:
	var s := str(n); var o := ""
	for i in s.length(): o += s[i] + (" " if (s.length() - 1 - i) % 3 == 0 and i < s.length() - 1 else "")
	return o
