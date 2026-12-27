# Nicos zehn Mech-Arten, eigene Formen nach seinen zwei Bildern. Entwurfsstand fuer Bilder (MX-4b):
# Waffen gehoeren fest zur Form, Werte und Trefferkapseln fehlen noch. Nach Nicos Wahl wandert die Form ins Spiel.
extends "res://arkade/arkade_mechs/chassis.gd"
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Chassis = preload("res://arkade/arkade_mechs/chassis.gd")
const Daten = preload("res://arkade/arkade_mechs/daten.gd")
const ARTEN := ["scout", "bastion", "phantom", "titan", "spider", "viper", "crusher", "atlas", "specter", "aegis"]
const HELL := Color(0.72, 0.73, 0.74)
const GRAU := Color(0.23, 0.24, 0.27)
func _an(p: Vector3, b_ := Basis()) -> Transform3D: return Transform3D(b_, p)
func _vorn(p := O) -> Transform3D: return Transform3D(Basis(Vector3.RIGHT, -PI / 2), p)      # +Y zeigt nach vorn
func _quer(p: Vector3, x := 1.0) -> Transform3D: return Transform3D(Basis(Vector3.BACK, -x * PI / 2), p)      # +Y zeigt nach aussen
func _gr(g: float) -> Transform3D: return Transform3D(Basis().scaled(Vector3.ONE * g), O)

# ================================================================ Kleinteile. g schaut immer nach -Z
func _ring(g: Transform3D, r: float, h: float, dick: float, f: Color, typ := Bau.LACK, seg := 18, l := 0.0) -> void:      # Reif um Y
	b.dreh(g, [[r, h - dick], [r + dick * 0.8, h - dick * 0.7], [r + dick * 0.8, h + dick * 0.7], [r, h + dick]], f, typ, seg, l)
func _leuchte(g: Transform3D, br: float, h: float, f := Color(0, 0, 0, 0), l := 3.4) -> void:      # Leuchtfeld im dunklen Rahmen
	b.kasten(g, Vector3(br + 0.09, h + 0.09, 0.08), DK, Bau.METALL, 0.015); b.kasten(g * _an(Vector3(0, 0, -0.035)), Vector3(br, h, 0.05), licht if f.a == 0.0 else f, Bau.GLAS, 0.0, l)
func _gitter(g: Transform3D, br: float, h: float, n := 4) -> void:      # Luefter mit Lamellen
	b.kasten(g, Vector3(br, h, 0.08), GU, Bau.METALL, 0.015)
	for i in n: b.kasten(g * _an(Vector3(0, h * ((i + 0.5) / n - 0.5), -0.05), Basis(Vector3.RIGHT, 0.5)), Vector3(br * 0.90, h / n * 0.45, 0.07), ST, Bau.METALL, 0.0)
func _warn(g: Transform3D, br: float, h: float) -> void: b.kasten(g, Vector3(br, h, 0.04), Color(0.90, 0.56, 0.02), Bau.STREIFEN, 0.0)
func _schrauben(g: Transform3D, br: float, h: float, r := 0.035) -> void:
	var a := b.schatten; b.schatten = false
	for q in [[-1, -1], [1, -1], [-1, 1], [1, 1]]: b.dreh(g * _an(Vector3(q[0] * br * 0.5, q[1] * h * 0.5, 0)) * _vorn(), [[r, -0.02], [r, 0.02], [0.001, 0.03]], ST, Bau.METALL, 6)
	b.schatten = a
func _schlauch(P: Array, r := 0.05, f := KABEL) -> void: b.zug(t, P.map(func(p): return [p, r, r]), Vector3.UP, f, Bau.GUMMI, 6, 2.0)
func _buegel(g: Transform3D, br: float, h: float, r: float, f: Color) -> void:      # Rohrbuegel, steht auf y = 0
	var P := [Vector3(-br, 0, 0), Vector3(-br, h * 0.8, 0), Vector3(-br * 0.75, h, 0), Vector3(br * 0.75, h, 0), Vector3(br, h * 0.8, 0), Vector3(br, 0, 0)]
	for i in 5: b.stab(g * P[i], g * P[i + 1], r, f, Bau.LACK, 7)
func _schub(g: Transform3D, r: float) -> void:      # Duese, +Y ist die Richtung des Strahls
	b.dreh(g, [[r * 0.55, -r * 1.5], [r * 0.9, -r * 0.9], [r * 0.95, r * 0.1], [r * 0.72, r * 0.35], [r, r * 1.25], [r * 0.86, r * 1.25], [r * 0.7, r * 0.6]], ST, Bau.METALL, 16)
	_ring(g, r * 0.95, -r * 0.4, r * 0.16, f2); b.dreh(g, [[r * 0.80, r * 0.95], [0.01, r * 0.95]], Color(0.35, 0.72, 1.0), Bau.GLAS, 14, 3.5)
func _hinten(p := O) -> Transform3D: return Transform3D(Basis(Vector3.RIGHT, PI / 2), p)      # +Y zeigt nach hinten
const MESSING := Color(0.62, 0.38, 0.10)
func _stilleduese(g: Transform3D, r: float) -> void:      # abgestellte Duese, +Y ist die Richtung des Strahls: innen dunkel
	b.dreh(g, [[r * 0.50, -r * 1.6], [r * 0.80, -r * 1.1], [r * 0.80, -r * 0.3], [r * 0.66, 0.0], [r * 0.86, r * 0.9], [r, r * 1.9], [r * 0.90, r * 1.9], [r * 0.60, r * 0.4]], GRAU, Bau.METALL, 16); b.dreh(g, [[r * 0.72, r * 0.8], [0.01, r * 0.5]], GU, Bau.GUMMI, 12)
	for q in [0.5, 1.2]: _ring(g, r * (0.72 + q * 0.13), r * q, r * 0.08, ST, Bau.METALL, 16)
func _lauf(V: Transform3D, r: float, a: float, e: float, bremse := true) -> void:      # Geschuetzrohr entlang +Y von a bis e, mit Mantel und Muendungsbremse
	var l := e - a
	b.dreh(V, [[r * 1.55, a], [r * 1.65, a + 0.06], [r * 1.65, a + l * 0.24], [r * 1.35, a + l * 0.28], [r * 1.30, a + l * 0.52], [r, a + l * 0.55], [r * 0.9, e], [r * 0.6, e], [r * 0.55, e - r]], GRAU, Bau.METALL, 16)
	for q in [0.08, 0.17]: _ring(V, r * 1.62, a + l * q, r * 0.22, ST, Bau.METALL, 16)
	_ring(V, r * 1.32, a + l * 0.40, r * 0.18, ST, Bau.METALL, 16)
	if bremse:
		b.dreh(V, [[r * 0.95, e - r * 3.2], [r * 1.45, e - r * 3.0], [r * 1.45, e - r * 2.0], [r * 1.0, e - r * 1.9], [r * 1.0, e - r * 1.4], [r * 1.45, e - r * 1.3], [r * 1.45, e - r * 0.1], [r * 1.25, e + r * 0.1], [r * 0.7, e + r * 0.1], [r * 0.65, e - r]], DK, Bau.METALL, 16)
func _hand(H: Transform3D, x: float, zu := true, hell := false) -> void:      # Hand, -Z zeigt zu den Fingern, +Y zum Handruecken
	b.facett(H * _vorn(), [[-0.10, Bau.acht(0.20, 0.20, 0.06)], [0.10, Bau.acht(0.30, 0.22, 0.07)], [0.46, Bau.acht(0.34, 0.20, 0.07)]], DK, Bau.METALL); b.front(H * _an(Vector3(0, 0.23, -0.26), Basis(Vector3.RIGHT, -PI / 2)), [[-0.24, -0.18, 0.04, 0], [0.24, -0.18, 0.04, 0], [0.30, 0.16, 0.04, 0], [-0.30, 0.16, 0.04, 0]], f1)
	for q in 4:
		var g := H * _an(Vector3((q - 1.5) * 0.172, 0, 0))
		if zu: b.riss(g, [[-0.40, 0.22, 0.072], [-0.70, 0.22, 0.076], [-0.82, 0.10, 0.076], [-0.82, -0.20, 0.076], [-0.68, -0.32, 0.072], [-0.46, -0.32, 0.072], [-0.46, 0.02, 0.072]], GRAU if q % 2 else DK, Bau.METALL); b.kasten(g * _an(Vector3(0, -0.04, -0.84)), Vector3(0.12, 0.20, 0.05), f1 if hell else ST, Bau.LACK if hell else Bau.METALL, 0.0)
		else:
			var l := 1.0 - 0.14 * absf(q - 1.2); b.stab(g * Vector3(0, 0.06, -0.42), g * Vector3(0, 0.04, -0.42 - 0.34 * l), 0.075, DK, Bau.METALL, 7); b.stab(g * Vector3(0, 0.05, -0.42 - 0.36 * l), g * Vector3(0, -0.10, -0.42 - 0.70 * l), 0.062, GRAU, Bau.METALL, 7)
	var D := H * _an(Vector3(-x * 0.36, -0.04, -0.10), Basis(Vector3.UP, x * (0.22 if zu else 0.45))); b.stab(D * Vector3(0, 0, 0), D * Vector3(0, -0.06, -0.32), 0.085, DK, Bau.METALL, 7); b.stab(D * Vector3(0, -0.06, -0.32), D * Vector3(x * (0.10 if zu else 0.0), -0.14, -0.60), 0.070, GRAU, Bau.METALL, 7)
# ---- Griffe (MX-W12). GRIFF: oberes und unteres Ende des Griffstuecks im Raum der Waffe, Halbmesser. Die Hand richtet sich nach dem Griff.
const GRIFF := {"schwer": [Vector3(0, -0.28, 0.10), Vector3(0, -0.96, 0.26), 0.10], "emp": [Vector3(0, -0.20, 0.14), Vector3(0, -0.88, 0.30), 0.09], "sturm": [Vector3(0, -0.10, 0.12), Vector3(0, -0.64, 0.25), 0.07], "vorn": [Vector3(0, -0.06, -0.80), Vector3(0, -0.60, -0.80), 0.07], "praezision": [Vector3(0, -0.16, 0.12), Vector3(0, -0.80, 0.28), 0.085], "klinge": [Vector3(0, 0, -0.24), Vector3(0, 0, 0.48), 0.075]}
const HANDGROESSE := {"phantom": 0.72, "viper": 0.72, "specter": 0.72, "bastion": 1.0}
var _ua := []      # Beginn des Unterarms im Netz und sein Knochen (fuer die Pruefung Unterarm gegen Waffe)
static var griff_versatz := Vector3.ZERO      # nur fuer die Gegenprobe: so weit sitzt die Waffe neben der Hand
static func _greif(rb: float) -> Vector3: return Vector3(0, -0.10, -0.46 - rb)      # Mitte der geschlossenen Faust, Griff laeuft laengs X
func _griffstueck(G: Transform3D, wo: String) -> void:
	var q: Array = GRIFF[wo]; var g: float = G.basis.get_scale().x; b.stab(G * q[0], G * q[1], q[2] * g, MESSING.darkened(0.35), Bau.METALL, 9); b.stab(G * (q[1] as Vector3).lerp(q[0], 0.09), G * q[1], q[2] * g * 1.3, GRAU, Bau.METALL, 9)
	masse.get_or_add("griffe", []).append({p = G * ((q[0] + q[1]) * 0.5), a = (G.basis * (q[1] - q[0])).normalized(), kn = b.kn, wo = wo})
func _faust(H: Transform3D, x: float, rb: float) -> void:      # wie _hand, aber die Finger schliessen um einen Griff mit Halbmesser rb
	var hs: float = H.basis.get_scale().x; b.facett(H * _vorn(), [[-0.10, Bau.acht(0.20, 0.20, 0.06)], [0.10, Bau.acht(0.30, 0.22, 0.07)], [0.44, Bau.acht(0.34, 0.20, 0.07)]], DK, Bau.METALL); b.front(H * _an(Vector3(0, 0.23, -0.26), Basis(Vector3.RIGHT, -PI / 2)), [[-0.24, -0.18, 0.04, 0], [0.24, -0.18, 0.04, 0], [0.30, 0.16, 0.04, 0], [-0.30, 0.16, 0.04, 0]], f1)
	var c := _greif(rb); var w := rb + 0.075
	for q in 5:      # vier Finger und auf der anderen Seite der Daumen, der unter dem Griff nach vorn greift
		var d := Vector3((q - 1.5) * 0.172, 0, 0) if q < 4 else Vector3(-x * 0.43, 0, 0); var P := [Vector3(0, 0.10, -0.40), c + Vector3(0, w, -rb * 0.4), c + Vector3(0, 0.03, -w), c + Vector3(0, -w, -rb * 0.3), c + Vector3(0, -w * 0.9, rb * 0.8)]
		if q == 4: P = [Vector3(x * 0.16, -0.02, -0.08), Vector3(x * 0.05, -0.12 - w, -0.34), c + Vector3(0, -w, -rb * 0.4), c + Vector3(0, -w * 0.5, -w * 0.95)]
		for k in P.size() - 1: b.stab(H * (P[k] + d), H * (P[k + 1] + d), 0.080 * hs, GRAU if (q + k) % 2 else DK, Bau.METALL, 6)
	masse.get_or_add("faeuste", []).append({p = H * c, a = H.basis.x.normalized() * x, kn = b.kn, hs = hs})
# Lage der Hand: Griff laengs X, Daumen zur Waffe hin, sonst so gerade am Unterarm wie moeglich
func _handlage(ab: Vector3, fd: Vector3, hs: float, x: float) -> Basis:
	var vor := (fd - ab * fd.dot(ab)).normalized(); return Basis(ab * x, (-vor).cross(ab * x), -vor).scaled(Vector3.ONE * hs)
# Hand am Unterarm F greift die Waffe; W = Richtung der Waffe (Welt), g = Massstab. Der Griffpunkt bestimmt, wo die Waffe sitzt
func _fassen(F: Transform3D, l: float, x: float, hs: float, W: Basis, g: float, art: String, name := "") -> void:
	var q: Array = GRIFF[art]; var hd := F * Vector3(0, 0, -l); var rb: float = q[2] * g / hs
	var ua := b.v.size()      # bis hierher reicht der Unterarm; Handgelenk und Faust gehoeren nicht dazu
	var H := Transform3D(_handlage((W * (q[1] - q[0])).normalized(), -F.basis.z.normalized(), hs, x), hd); b.dreh(Transform3D(F.basis, hd), [[0.001, -0.20 * hs], [0.17 * hs, -0.12 * hs], [0.21 * hs, 0.0], [0.17 * hs, 0.12 * hs], [0.001, 0.20 * hs]], ST, Bau.METALL, 12)
	_faust(H, x, rb); var w0 := b.v.size(); var WG := Transform3D(W * Basis().scaled(Vector3.ONE * g), H * _greif(rb) - W * ((q[0] + q[1]) * 0.5 * g) + griff_versatz * g); waffe(WG, art, name)
	if not _ua.is_empty(): masse.get_or_add("unterarme", []).append({von = _ua[0], bis = ua, kn = _ua[1], wv = w0, wb = b.v.size(), art = art, G = WG}); _ua = []
# Rumpf aus Schnitten mit Aussparung fuer die Kanzel: zwischen y0 und y1 vorn offen, Breite nx, Rueckwand bei zb
func _mit_kerbe(R: Array, y0: float, y1: float, nx: float, zb: float, f: Color) -> void:
	var bei := func(y: float) -> Array:
		for i in R.size() - 1:
			if y <= R[i + 1][0]: var u: float = clampf((y - R[i][0]) / (R[i + 1][0] - R[i][0]), 0.0, 1.0); return range(R[i][1].size()).map(func(j): return [lerpf(R[i][1][j][0], R[i + 1][1][j][0], u), lerpf(R[i][1][j][1], R[i + 1][1][j][1], u)])
		return R[-1][1]
	b.facett(T(O), [R[0]] + R.filter(func(q): return q[0] > R[0][0] and q[0] < y0 - 0.02) + [[y0, bei.call(y0)]], f)
	b.facett(T(O), [[y1, bei.call(y1)]] + R.filter(func(q): return q[0] > y1 + 0.02), f)
	var M := []
	for y in [y0] + R.map(func(q): return q[0]).filter(func(y): return y > y0 + 0.02 and y < y1 - 0.02) + [y1]: var q: Array = bei.call(y); q[0][0] = maxf(q[0][0], nx + 0.03); q[1][0] = maxf(q[1][0], nx + 0.10); M.append([y, [[nx, zb], [nx, q[0][1]]] + q])
	b.facett(T(O), M, f)
# Kanzel mit Pilot: Rahmen r = [[x, y], ...] (rechte Haelfte von oben nach unten), offen hinter gedachtem Glas
func _kanzel(g: Transform3D, br: float, h: float, tief: float, f: Color) -> void:
	var e := 0.34 * minf(br, h); var P := [Vector2(br - e, h), Vector2(br, h - e), Vector2(br, -h + e), Vector2(br - e, -h), Vector2(-br + e, -h), Vector2(-br, -h + e), Vector2(-br, h - e), Vector2(-br + e, h)]
	b.front(g * _an(Vector3(0, 0, tief)), P.map(func(p): return [p.x, p.y, 0.04, 0.0]), Color(0.05, 0.08, 0.10), 1.0, Bau.METALL)
	for i in 8:      # Leibung und Rahmen
		var a: Vector2 = P[i]; var c: Vector2 = P[(i + 1) % 8]; var m := (a + c) * 0.5; var l := a.distance_to(c); var w := atan2(c.y - a.y, c.x - a.x); var L_ := g * Transform3D(Basis(Vector3.BACK, w), Vector3(m.x, m.y, 0)); b.kasten(L_ * _an(Vector3(0, 0, tief * 0.45)), Vector3(l, 0.05, tief * 1.1), DK, Bau.METALL, 0.0); b.kasten(L_ * _an(Vector3(0, 0.08, tief * 0.30)), Vector3(l * 1.06, 0.13, tief * 0.62), f, Bau.LACK, 0.02); b.kasten(L_ * _an(Vector3(0, -0.05, -0.02)), Vector3(l * 1.10, 0.20, 0.20), f, Bau.LACK, 0.03)
	for q in [-1.0, 1.0]:      # Anzeigen und Deckenlicht
		b.kasten(g * _an(Vector3(q * br * 0.62, -h * 0.05, tief - 0.09)), Vector3(br * 0.40, h * 0.34, 0.10), licht, Bau.GLAS, 0.0, 1.6); b.kasten(g * _an(Vector3(q * br * 0.62, h * 0.48, tief - 0.09)), Vector3(br * 0.40, h * 0.20, 0.10), Color(0.25, 0.75, 1.0), Bau.GLAS, 0.0, 1.2); b.kasten(g * _an(Vector3(q * br * 0.34, h * 0.94, tief * 0.5)), Vector3(br * 0.42, 0.07, 0.12), Color(1.0, 0.72, 0.36), Bau.GLAS, 0.0, 3.0)
	var S := g * _an(Vector3(0, -h * 0.98, tief * 0.52)) * _gr(minf(br * 1.05, h * 0.86)); var OV := Color(0.30, 0.31, 0.30); var GURT := Color(0.95, 0.62, 0.02)      # Pilot, sitzt auf y = 0, ist 1,75 hoch
	b.kasten(S * _an(Vector3(0, 0.85, 0.34)), Vector3(0.82, 1.4, 0.14), GU, Bau.GUMMI, 0.04); b.kasten(S * _an(Vector3(0, 0.20, 0.0)), Vector3(0.82, 0.24, 0.66), GU, Bau.GUMMI, 0.04)
	b.facett(S * _an(Vector3(0, 0, 0.10)), [[0.32, Bau.acht(0.24, 0.18, 0.06)], [0.92, Bau.acht(0.33, 0.20, 0.07)], [1.12, Bau.acht(0.20, 0.13, 0.05)]], OV, Bau.GUMMI)
	for q in [-1.0, 1.0]:
		b.stab(S * Vector3(q * 0.31, 0.98, 0.08), S * Vector3(q * 0.40, 0.58, -0.06), 0.085, OV, Bau.GUMMI, 7); b.stab(S * Vector3(q * 0.40, 0.58, -0.06), S * Vector3(q * 0.26, 0.52, -0.40), 0.07, OV, Bau.GUMMI, 7); b.stab(S * Vector3(q * 0.26, 0.40, -0.46), S * Vector3(q * 0.26, 0.64, -0.42), 0.035, DK, Bau.METALL, 6)
		b.stab(S * Vector3(q * 0.15, 0.36, 0.02), S * Vector3(q * 0.21, 0.42, -0.44), 0.11, OV, Bau.GUMMI, 7); b.stab(S * Vector3(q * 0.21, 0.42, -0.44), S * Vector3(q * 0.21, 0.0, -0.40), 0.09, OV, Bau.GUMMI, 7); b.kasten(S * _an(Vector3(q * 0.14, 0.74, -0.13), Basis(Vector3.BACK, q * 0.10)), Vector3(0.07, 0.66, 0.03), GURT, Bau.GUMMI, 0.0)
	b.dreh(S * _an(Vector3(0, 1.36, 0.06)), [[0.10, -0.24], [0.19, -0.13], [0.215, 0.02], [0.17, 0.15], [0.08, 0.21], [0.001, 0.22]], Color(0.62, 0.63, 0.62), Bau.LACK, 14); b.platte(S * _an(Vector3(0, 1.36, 0.06)), [[-0.08, 0.20, 0.20, 0, 0, 2.0, -150, -30], [0.07, 0.215, 0.215, 0, 0, 2.0, -150, -30]], Color(0.03, 0.04, 0.06), 0.03, 0.01, 8, Bau.METALL)

# ================================================================ Drehkranz unter dem Rumpf
func _taille(hy: float, r: float) -> void:
	var g := T(Vector3(0, hy, 0))
	match ra:
		"phantom", "viper": b.facett(g, [[-0.12, Bau.acht(0.34 * r, 0.30 * r, 0.08)], [0.06, Bau.acht(0.44 * r, 0.38 * r, 0.10)], [0.20, Bau.acht(0.32 * r, 0.28 * r, 0.08)], [0.40, Bau.acht(0.24 * r, 0.22 * r, 0.06)]], DK, Bau.METALL)
		"spider": b.dreh(g, [[0.66 * r, -0.10], [0.78 * r, 0.0], [0.78 * r, 0.16], [0.60 * r, 0.30]], ST, Bau.METALL, 24)
		"atlas":
			b.dreh(g, [[0.70 * r, -0.16], [0.84 * r, -0.10], [0.84 * r, 0.06], [0.62 * r, 0.12], [0.62 * r, 0.20], [0.72 * r, 0.24], [0.72 * r, 0.36], [0.50 * r, 0.44]], DK, Bau.METALL, 26); _ring(g, 0.83 * r, -0.02, 0.06, ST, Bau.METALL, 26)
			for i in 14: var w := TAU * i / 14.0; b.kasten(g * Transform3D(Basis(Vector3.UP, w), O) * _an(Vector3(0, 0.30, -0.73 * r)), Vector3(0.18, 0.07, 0.05), licht, Bau.GLAS, 0.0, 2.8)
		"specter": b.dreh(g, [[0.30 * r, -0.20], [0.52 * r, -0.10], [0.56 * r, 0.06], [0.40 * r, 0.18], [0.30 * r, 0.42]], DK, Bau.METALL, 18); _ring(g, 0.55 * r, -0.01, 0.05, ST, Bau.METALL)
		_: b.facett(g, [[-0.12, Bau.acht(0.46 * r, 0.42 * r, 0.12)], [0.04, Bau.acht(0.66 * r, 0.60 * r, 0.18)], [0.18, Bau.acht(0.60 * r, 0.54 * r, 0.16)], [0.42, Bau.acht(0.42 * r, 0.40 * r, 0.10)], [0.54, Bau.acht(0.32 * r, 0.30 * r, 0.08)]], DK, Bau.METALL)
func _bauch(br: float, h: float) -> void:      # sichtbares Gestaenge zwischen Huefte und Brust
	b.facett(T(O), [[0.0, Bau.acht(br, br * 0.88, br * 0.28)], [h * 0.5, Bau.acht(br * 0.80, br * 0.72, br * 0.22)], [h, Bau.acht(br * 1.15, br, br * 0.3)]], DK, Bau.METALL)
	for x in [-1.0, 1.0]:
		b.kolben(t * Vector3(x * br * 0.85, -0.04, -br * 0.55), t * Vector3(x * br * 1.15, h, -br * 0.62), 0.075); b.kolben(t * Vector3(x * br * 0.85, -0.04, br * 0.55), t * Vector3(x * br * 1.15, h, br * 0.62), 0.075)
		_schlauch([Vector3(x * br * 0.35, 0.0, -br * 0.80), Vector3(x * br * 0.62, h * 0.45, -br * 1.06), Vector3(x * br * 0.55, h * 1.02, -br * 0.95)], 0.045)
	for i in 3: b.front(T(Vector3(0, h * (0.16 + 0.30 * i), -br * 0.90)), [[-br * 0.34, -h * 0.11, 0.05, 0], [br * 0.34, -h * 0.11, 0.05, 0], [br * 0.40, h * 0.11, 0.05, -0.03], [-br * 0.40, h * 0.11, 0.05, -0.03]], GRAU, 1.0, Bau.METALL)

# ================================================================ Scout: kleiner Aufklaerer, tropfenfoermige Glaskanzel, zwei Leitfluegel
func _rumpf_scout(_o: Dictionary) -> void:
	b.facett(T(O), [[0.0, Bau.acht(0.24, 0.24, 0.07)], [0.24, Bau.acht(0.30, 0.34, 0.09)], [0.52, Bau.acht(0.22, 0.30, 0.07)]], DK, Bau.METALL)
	for x in [-1.0, 1.0]: b.kolben(t * Vector3(x * 0.20, 0.06, -0.22), t * Vector3(x * 0.26, 0.56, -0.62), 0.05); _schlauch([Vector3(x * 0.16, 0.06, 0.26), Vector3(x * 0.30, 0.30, 0.44), Vector3(x * 0.24, 0.60, 0.40)], 0.04)
	var g := T(Vector3(0, 0.92, -0.18), -16); var V := g * _vorn()      # Rumpf liegt nach vorn, die Nase zeigt etwas nach unten
	b.facett(V, [[-0.92, [[0.16, -0.16], [0.26, -0.06], [0.24, 0.20], [0.12, 0.28]]], [-0.50, [[0.32, -0.38], [0.60, -0.14], [0.54, 0.30], [0.26, 0.48]]], [0.16, [[0.30, -0.44], [0.62, -0.18], [0.56, 0.10], [0.36, 0.16]]], [0.92, [[0.20, -0.36], [0.42, -0.20], [0.38, -0.04], [0.22, 0.0]]], [1.34, [[0.10, -0.26], [0.20, -0.20], [0.18, -0.10], [0.08, -0.08]]]], f1)
	# Glaskanzel: dunkles Glas mit Streben, dahinter glimmen Anzeigen
	var K_ := [[-0.36, 0.30, 0.26, 0, 0.24, 2.0], [-0.10, 0.44, 0.44, 0, 0.14, 2.0], [0.30, 0.49, 0.50, 0, 0.06, 2.0], [0.70, 0.40, 0.40, 0, -0.02, 2.0], [1.02, 0.25, 0.25, 0, -0.08, 2.0], [1.20, 0.09, 0.09, 0, -0.12, 2.0]]
	b.loft(V, K_, Color(0.035, 0.06, 0.085), Bau.METALL, 24, 0.0)
	for w in [48.0, 90.0, 132.0]: b.zug(V, K_.map(func(k: Array): return [Vector3(cos(deg_to_rad(w)) * k[1] * 1.01, k[0], k[4] + sin(deg_to_rad(w)) * k[2] * 1.01), 0.030, 0.022]), Vector3(0, 0, 1), f1 if w != 90.0 else DK, Bau.LACK, 6, 2.6)
	for k in [K_[1], K_[3]]: b.zug(V, range(13).map(func(i: int): var w: float = PI * i / 12.0; return [Vector3(cos(w) * k[1] * 1.01, k[0], k[4] + sin(w) * k[2] * 1.01), 0.032, 0.026]), Vector3.UP, f1, Bau.LACK, 6, 2.6)
	for q in [[-0.20, 0.30, 0.20], [0.16, 0.36, 0.14], [0.22, 0.12, 0.34], [-0.10, 0.62, 0.24]]: b.kasten(V * _an(Vector3(q[0], q[1], q[2] + 0.18)), Vector3(0.10, 0.06, 0.05), licht if q[0] < 0 else Color(1.0, 0.55, 0.16), Bau.GLAS, 0.0, 2.2)
	b.facett(V * _an(Vector3(0, 0, -0.06)), [[1.06, [[0.12, -0.26], [0.24, -0.18], [0.22, -0.02]]], [1.42, [[0.06, -0.22], [0.13, -0.17], [0.11, -0.08]]]], DK, Bau.METALL); b.kasten(V * _an(Vector3(0, 1.44, -0.20)), Vector3(0.14, 0.04, 0.05), licht, Bau.GLAS, 0.0, 3.0)      # Sensornase
	for x in [-1.0, 1.0]:
		b.front(g * _an(Vector3(x * 0.60, -0.06, -0.20), Basis(Vector3.UP, x * PI / 2 - x * 0.16)), [[-0.42 * x, 0.12, 0.04, 0], [0.44 * x, 0.06, 0.04, 0], [0.30 * x, -0.16, 0.04, 0], [-0.34 * x, -0.14, 0.04, 0]], f2, x); _gitter(g * _an(Vector3(x * 0.60, 0.10, 0.30), Basis(Vector3.UP, -x * PI / 2)), 0.30, 0.20, 3)
		b.stab(g * Vector3(x * 0.40, 0.30, 0.40), g * Vector3(x * 0.56, 0.60, 0.34), 0.07, DK, Bau.METALL, 8); var L_ := g * _an(Vector3(x * 0.60, 0.64, 0.24)) * _vorn()      # Scheinwerfer
		b.facett(L_, [[-0.26, Bau.acht(0.10, 0.10, 0.03)], [-0.14, Bau.acht(0.17, 0.15, 0.05)], [0.16, Bau.acht(0.18, 0.16, 0.05)]], f1); b.dreh(L_, [[0.14, 0.14], [0.145, 0.24], [0.11, 0.24]], DK, Bau.METALL, 14); b.dreh(L_, [[0.115, 0.20], [0.05, 0.25], [0.001, 0.26]], licht, Bau.GLAS, 14, 5.0)
		b.riss(g * _an(Vector3(x * 0.38, -0.02, 0), Basis(Vector3.BACK, x * 0.55)), [[0.36, 0.0, 0.05], [0.74, 0.02, 0.05], [1.18, -0.40, 0.012], [1.06, -0.56, 0.012], [0.56, -0.30, 0.04]], f1)      # zwei Leitflossen nach unten
	_gitter(g * _an(Vector3(0, 0.08, 0.90), Basis(Vector3.UP, PI)), 0.40, 0.34, 5); b.riss(g, [[0.10, 0.44, 0.06], [0.58, 0.92, 0.03], [0.96, 1.00, 0.012], [0.92, 0.46, 0.04], [0.80, 0.28, 0.06]], f1); b.riss(g, [[0.46, 0.56, 0.055], [0.66, 0.80, 0.04], [0.84, 0.84, 0.03], [0.80, 0.54, 0.05]], f2)      # Kuehler und Rueckenflosse
	b.stab(g * Vector3(0.0, 0.40, 0.55), g * Vector3(0.04, 1.10, 0.72), 0.016, ST, Bau.METALL, 6)
	punkte["kopf"] = t * Vector3(0, 2.2, 0)
func _arm_scout(p: Vector3, x: float, s: float, i: int, art: String) -> void:      # kurzer Ausleger, darunter die Gatling
	b.knochen(nr["rumpf"]); var P := t * p; b.stab(P - Vector3(x * 0.62 * s, 0, 0), P, 0.17 * s, DK, Bau.METALL, 12); _gelenk(p - Vector3(x * 0.20 * s, 0, 0), 0.28 * s, 0.34 * s); var karm := K("arm%d" % i, Transform3D(Basis(), P)); _schulter(T(p + Vector3(x * 0.20 * s, 0, 0)), x, s)
	var e := p + Vector3(x * 0.42 * s, -0.66 * s, -0.10 * s); b.facett(t * Bau.zw(e, p + Vector3(x * 0.22 * s, 0, 0)), [[-0.36 * s, Bau.acht(0.13 * s, 0.15 * s, 0.04 * s)], [0.36 * s, Bau.acht(0.17 * s, 0.19 * s, 0.05 * s)]], DK, Bau.METALL)
	var kun := K("unterarm%d" % i, Transform3D(Basis(), t * e)); _ua = [b.v.size(), kun]; masse["ell%d" % i] = t * e; _gelenk(e, 0.21 * s, 0.50 * s); b.knochen(karm); b.kolben(P + Vector3(x * 0.30 * s, 0.05 * s, 0.24 * s), t * (e + Vector3(0, 0.10 * s, 0.42 * s)), 0.055 * s, kun); b.knochen(kun)
	if spiel: _armwaffe(T(e), x, s, 0.62 * s, art, i, false); return
	var F := T(e + Vector3(x * 0.10 * s, -0.16 * s, 0)) * Transform3D(Basis.looking_at(Vector3(x * 0.30, -0.08, -1.0).normalized(), Vector3.UP), O); _minigun(F, x, s * 1.06)
	b.riss(F * _an(Vector3(x * 0.34 * s, 0.10 * s, 0)), [[0.20 * s, 0.10 * s, 0.03 * s], [0.40 * s, 0.14 * s, 0.03 * s], [1.05 * s, 0.02 * s, 0.01 * s], [0.40 * s, -0.10 * s, 0.03 * s]], f1); punkte["arm%d" % i] = F * Vector3(0, 0, -2.4 * s)

# ================================================================ Titan: der grosse Ritter mit Helm, Schwertschultern und Schwergewehr
func _rumpf_titan(_o: Dictionary) -> void:
	_bauch(0.33, 0.72)
	b.facett(T(O), [[0.62, [[0.10, -0.50], [0.36, -0.36], [0.42, 0.24], [0.26, 0.42]]], [1.04, [[0.16, -0.82], [0.76, -0.52], [0.88, 0.30], [0.50, 0.60]]], [1.56, [[0.16, -0.88], [0.94, -0.50], [1.04, 0.30], [0.56, 0.66]]], [1.84, [[0.12, -0.46], [0.54, -0.30], [0.66, 0.28], [0.40, 0.50]]]], GRAU, Bau.METALL)
	b.front(T(Vector3(0, 1.10, -0.88), 6), [[-0.20, 0.26, 0.06, 0.02], [0.20, 0.26, 0.06, 0.02], [0.26, 0.0, 0.06, 0], [0.10, -0.44, 0.06, 0.10], [-0.10, -0.44, 0.06, 0.10], [-0.26, 0.0, 0.06, 0]], DK, 1.0, Bau.METALL); b.front(T(Vector3(0, 1.50, -0.90), -8), [[-0.20, 0.20, 0.07, 0.10], [0.20, 0.20, 0.07, 0.10], [0.24, -0.02, 0.07, 0], [0.0, -0.26, 0.07, 0.0], [-0.24, -0.02, 0.07, 0]], f1)
	for x in [-1.0, 1.0]:
		b.front(T(Vector3(x * 0.58, 1.46, -0.76), -6, -x * 24), [[-0.32, 0.32, 0.10, 0.08], [0.34, 0.30, 0.10, 0.08], [0.50, 0.04, 0.10, 0.02], [0.42, -0.26, 0.10, 0.04], [0.02, -0.40, 0.10, 0.04], [-0.32, -0.10, 0.10, 0]], f1, x); b.front(T(Vector3(x * 0.62, 1.34, -0.85), -6, -x * 24), [[-0.10, 0.06, 0.04, 0], [0.26, 0.10, 0.04, 0], [0.28, -0.04, 0.04, 0], [-0.06, -0.08, 0.04, 0]], DK, x, Bau.METALL); b.kasten(T(Vector3(x * 0.655, 1.355, -0.90), -6, -x * 24), Vector3(0.26, 0.06, 0.04), licht, Bau.GLAS, 0.0, 4.6)
		b.front(T(Vector3(x * 0.40, 0.90, -0.74), 26, -x * 26), [[-0.14, 0.20, 0.06, 0], [0.30, 0.22, 0.06, 0], [0.22, -0.12, 0.06, 0], [-0.04, -0.28, 0.06, 0]], GRAU, x, Bau.METALL)
		b.facett(T(Vector3(x * 0.52, 1.74, -0.22), 14, 0, -x * 8), [[0.0, Bau.acht(0.17, 0.26, 0.05)], [0.30, Bau.acht(0.17, 0.24, 0.05)], [0.44, Bau.acht(0.12, 0.16, 0.04)]], GRAU, Bau.METALL); _gitter(T(Vector3(x * 0.54, 1.92, -0.46), 14), 0.22, 0.22, 3)      # Luftschaechte neben dem Kopf
		b.front(T(Vector3(x * 0.92, 1.10, -0.10), 0, -x * 82), [[-0.30, 0.30, 0.05, 0], [0.30, 0.36, 0.05, 0], [0.26, -0.20, 0.05, 0], [0.0, -0.40, 0.05, 0.06], [-0.24, -0.16, 0.05, 0]], f1, x)
		b.kolben(t * Vector3(x * 0.40, 0.70, 0.46), t * Vector3(x * 0.72, 1.44, 0.58), 0.08); b.facett(T(Vector3(x * 0.34, 0, 0.98)), [[0.50, Bau.acht(0.22, 0.20, 0.06)], [0.78, Bau.acht(0.28, 0.26, 0.08)], [1.30, Bau.acht(0.24, 0.20, 0.06)]], f1); _stilleduese(T(Vector3(x * 0.34, 0.40, 1.08), 164), 0.20)
		b.riss(T(Vector3(x * 0.40, 1.40, 0.72), 0, x * 14, -x * 16), [[-0.10, 0.0, 0.06], [0.28, 0.0, 0.06], [0.46, 0.56, 0.04], [0.30, 1.16, 0.012], [0.02, 0.50, 0.05]], f1)      # Rueckenfinnen
	b.facett(T(Vector3(0, 0.80, 0.66)), [[0.0, Bau.acht(0.32, 0.22, 0.08)], [0.16, Bau.acht(0.52, 0.32, 0.12)], [0.86, Bau.acht(0.54, 0.30, 0.12)], [1.02, Bau.acht(0.38, 0.18, 0.08)]], GRAU, Bau.METALL)
	for q in 4: b.front(T(Vector3(0, 0.92 + q * 0.25, 1.10 - q * 0.03), -8, 180), [[-0.17, 0.15, 0.05, 0], [0.0, 0.04, 0.05, 0.06], [0.17, 0.15, 0.05, 0], [0.14, -0.06, 0.05, 0], [0.0, -0.18, 0.05, 0.08], [-0.14, -0.06, 0.05, 0]], f1 if q % 2 else GRAU)      # Rueckgrat aus Panzerschuppen
	# Helm: gelbes V-Visier, Wangenschutz, zwei schlanke Hoerner, Kamm
	b.facett(T(Vector3(0, 1.78, 0.0)), [[0.0, Bau.acht(0.18, 0.18, 0.05)], [0.26, Bau.acht(0.15, 0.15, 0.04)]], DK, Bau.METALL); var H := T(Vector3(0, 2.02, -0.08)) * _gr(1.02)
	b.facett(H, [[-0.10, [[0.04, -0.32], [0.13, -0.24], [0.16, 0.06], [0.08, 0.16]]], [0.10, [[0.05, -0.38], [0.22, -0.20], [0.25, 0.12], [0.12, 0.26]]], [0.22, [[0.05, -0.34], [0.23, -0.18], [0.26, 0.16], [0.13, 0.30]]]], DK, Bau.METALL)
	b.facett(H, [[0.26, [[0, -0.44], [0.25, -0.20], [0.28, 0.18], [0.14, 0.32]]], [0.42, [[0, -0.40], [0.24, -0.16], [0.27, 0.18], [0.13, 0.32]]], [0.60, [[0, -0.16], [0.12, -0.04], [0.14, 0.16], [0.07, 0.24]]]], f1)
	for x in [-1.0, 1.0]:
		b.front(H * _an(Vector3(x * 0.13, 0.20, -0.33), Basis(Vector3.UP, -x * 0.74)), [[-0.15, -0.07, 0.03, 0], [0.13, 0.03, 0.03, 0], [0.14, 0.10, 0.03, 0], [-0.15, 0.04, 0.03, 0]], licht, x, Bau.GLAS, 0.0, 6.0)
		b.riss(H * _an(Vector3(x * 0.25, 0.02, -0.04)), [[-0.24, -0.10, 0.03], [0.16, -0.12, 0.04], [0.20, 0.36, 0.05], [-0.10, 0.36, 0.04]], f1); b.dreh(H * _quer(Vector3(x * 0.27, 0.22, 0.06), x), [[0.09, -0.02], [0.09, 0.06], [0.001, 0.07]], ST, Bau.METALL, 10)
		b.zug(H, [[Vector3(x * 0.16, 0.44, -0.24), 0.045, 0.03], [Vector3(x * 0.40, 0.66, -0.18), 0.035, 0.022], [Vector3(x * 0.60, 1.00, -0.06), 0.006, 0.006]], Vector3.BACK, f1, Bau.LACK, 6, 2.4)
	b.riss(H, [[-0.42, 0.36, 0.05], [-0.24, 0.62, 0.05], [0.24, 0.74, 0.03], [0.34, 0.36, 0.05]], GRAU, Bau.METALL)
	b.riss(H, [[-0.38, 0.12, 0.06], [-0.44, -0.02, 0.05], [-0.34, -0.14, 0.05], [-0.26, 0.10, 0.07]], GRAU, Bau.METALL)
	punkte["kopf"] = t * Vector3(0, 3.0, 0)

# ================================================================ Phantom: schlanker Nahkaempfer mit Energieklinge und Klingenschwingen
func _rumpf_phantom(_o: Dictionary) -> void:
	_bauch(0.27, 0.62)
	b.facett(T(O), [[0.54, [[0, -0.50], [0.32, -0.32], [0.40, 0.20], [0.22, 0.36]]], [1.08, [[0, -0.98], [0.64, -0.50], [0.84, 0.18], [0.46, 0.52]]], [1.60, [[0, -0.70], [0.74, -0.36], [0.92, 0.20], [0.48, 0.50]]], [1.84, [[0, -0.32], [0.36, -0.20], [0.46, 0.18], [0.28, 0.36]]]], f1)
	b.front(T(Vector3(0, 1.12, -0.99), -8), [[0.0, 0.18, 0.03, 0.08], [0.08, 0.05, 0.04, 0], [0.0, -0.20, 0.03, 0.08], [-0.08, 0.05, 0.04, 0]], licht, 1.0, Bau.GLAS, 0.0, 3.0)
	for x in [-1.0, 1.0]:
		b.front(T(Vector3(x * 0.42, 1.22, -0.80), -6, -x * 38), [[-0.30, 0.30, 0.05, 0.03], [0.28, 0.40, 0.05, 0.06], [0.42, 0.10, 0.05, 0.02], [0.10, -0.34, 0.05, 0.05], [-0.26, -0.20, 0.05, 0]], f1, x); b.front(T(Vector3(x * 0.44, 1.20, -0.88), -6, -x * 38), [[-0.12, 0.16, 0.02, 0.03], [0.26, 0.24, 0.02, 0.05], [0.30, 0.17, 0.02, 0.05], [-0.10, 0.07, 0.02, 0.03]], DK, x, Bau.METALL)
		b.front(T(Vector3(x * 0.26, 0.76, -0.60), 38, -x * 42), [[-0.16, 0.18, 0.04, 0], [0.18, 0.22, 0.04, 0], [0.14, -0.10, 0.04, 0], [-0.10, -0.24, 0.04, 0]], f2, x)
		_gitter(T(Vector3(x * 0.72, 1.02, -0.20), 0, -x * 62), 0.30, 0.26, 3)
		b.riss(T(Vector3(x * 0.40, 1.70, 0), 0, 0, -x * 24), [[-0.42, 0.0, 0.05], [-0.62, 0.34, 0.025], [0.10, 0.52, 0.03], [0.40, 0.0, 0.05]], f1)      # Kragen
		b.riss(T(Vector3(x * 0.80, 1.30, 0.10), 0, 0, x * 8), [[-0.30, 0.20, 0.05], [0.30, 0.28, 0.05], [0.44, -0.30, 0.03], [0.06, -0.62, 0.02], [-0.20, -0.20, 0.05]], f1)
		# Schwingen: drei lange Blaetter je Seite, nach hinten gezogen, an einem Drehgelenk am Ruecken
		b.dreh(T(Vector3(x * 0.40, 1.46, 0.70)) * _vorn(), [[0.20, -0.20], [0.27, -0.12], [0.27, 0.12], [0.20, 0.20]], DK, Bau.METALL, 14); b.stab(t * Vector3(x * 0.12, 1.36, 0.60), t * Vector3(x * 0.42, 1.46, 0.74), 0.12, ST, Bau.METALL, 10)
		for q in [[8.0, 2.60, 0.0, 0.66], [38.0, 3.70, 0.12, 0.62], [56.0, 2.10, 0.26, 0.40]]:
			var W := T(Vector3(x * 0.40, 1.46, 0.74 + q[2]), 0, 0, -x * q[0]) * Transform3D(Basis(Vector3.RIGHT, 0.42), O); var l: float = q[1]; var w: float = q[3]
			# Hinterkante gerade, Vorderkante mit Knick, die Spitze zieht nach aussen
			b.front(W, [[-0.08, 0.0, 0.07, 0], [0.12, 0.0, 0.07, 0], [w * 0.80, l * 0.22, 0.06, 0], [w * 0.92, l * 0.52, 0.05, 0], [w * 0.62, l, 0.010, 0], [-w * 0.06, l * 0.56, 0.05, 0], [-w * 0.22, l * 0.20, 0.06, 0]], f1, x)
			b.front(W, [[0.03, l * 0.08, 0.085, 0], [w * 0.52, l * 0.23, 0.08, 0], [w * 0.60, l * 0.40, 0.07, 0], [w * 0.10, l * 0.30, 0.075, 0]], f2, x); b.front(W, [[w * 0.12, l * 0.36, 0.068, 0], [w * 0.64, l * 0.46, 0.068, 0], [w * 0.60, l * 0.78, 0.036, 0], [w * 0.24, l * 0.58, 0.056, 0]], GRAU, x, Bau.METALL)
			b.front(W, [[w * 0.74, l * 0.28, 0.066, 0], [w * 0.82, l * 0.50, 0.058, 0], [w * 0.72, l * 0.74, 0.036, 0], [w * 0.68, l * 0.72, 0.036, 0], [w * 0.75, l * 0.49, 0.058, 0]], licht, x, Bau.GLAS, 0.0, 1.5)
	# Rueckgrat: schmale Wirbel, nach unten spitz
	b.facett(T(Vector3(0, 0.70, 0.52)), [[0.0, Bau.acht(0.12, 0.14, 0.04)], [0.30, Bau.acht(0.20, 0.22, 0.06)], [0.90, Bau.acht(0.24, 0.20, 0.06)], [1.08, Bau.acht(0.14, 0.12, 0.04)]], DK, Bau.METALL)
	for q in 5: b.front(T(Vector3(0, 0.80 + q * 0.20, 0.78 - absf(q - 2) * 0.03), 12, 180), [[-0.05 - q * 0.022, 0.12, 0.04, 0], [0.05 + q * 0.022, 0.12, 0.04, 0], [0.08 + q * 0.02, 0.0, 0.04, 0], [0.0, -0.17, 0.02, 0.08], [-0.08 - q * 0.02, 0.0, 0.04, 0]], f1)
	# Kopf: schmales Visier, Kinnspitze, zwei hohe Ohrklingen
	b.facett(T(Vector3(0, 1.84, 0.02)), [[0.0, Bau.acht(0.15, 0.15, 0.05)], [0.20, Bau.acht(0.13, 0.13, 0.04)]], DK, Bau.METALL)
	var H := T(Vector3(0, 2.02, -0.06)); b.facett(H, [[-0.06, [[0, -0.36], [0.08, -0.24], [0.14, 0.10], [0.08, 0.18]]], [0.20, [[0, -0.36], [0.21, -0.18], [0.24, 0.16], [0.12, 0.28]]], [0.34, [[0, -0.42], [0.23, -0.18], [0.25, 0.20], [0.12, 0.34]]], [0.56, [[0, -0.20], [0.13, -0.08], [0.15, 0.20], [0.07, 0.32]]]], f1)
	for x in [-1.0, 1.0]:
		b.front(H * _an(Vector3(x * 0.12, 0.22, -0.30), Basis(Vector3.UP, -x * 0.72)), [[-0.13, -0.06, 0.03, 0], [0.15, 0.02, 0.03, 0], [0.15, 0.09, 0.03, 0], [-0.13, 0.02, 0.03, 0]], licht, x, Bau.GLAS, 0.0, 5.0)
		b.riss(H * _an(Vector3(x * 0.25, 0.24, 0), Basis(Vector3.BACK, -x * 0.20)), [[-0.16, -0.06, 0.04], [-0.04, 0.16, 0.04], [0.34, 0.62, 0.012], [0.26, 0.16, 0.035], [0.14, -0.08, 0.04]], f1); b.dreh(H * _quer(Vector3(x * 0.25, 0.18, 0.02), x), [[0.10, -0.02], [0.10, 0.05], [0.06, 0.08], [0.001, 0.08]], ST, Bau.METALL, 12)
	b.riss(H, [[-0.44, 0.36, 0.03], [-0.20, 0.60, 0.04], [0.40, 0.78, 0.012], [0.24, 0.48, 0.04]], f2)
	punkte["kopf"] = t * Vector3(0, 3.0, 0)

# ================================================================ Viper: Praezisionsschuetze, langes Gewehr auf der Schulter
func _rumpf_viper(_o: Dictionary) -> void:
	_bauch(0.27, 0.66)
	b.facett(T(O), [[0.58, [[0.20, -0.44], [0.38, -0.28], [0.42, 0.26], [0.24, 0.40]]], [1.04, [[0.30, -0.70], [0.68, -0.44], [0.74, 0.34], [0.44, 0.54]]], [1.62, [[0.26, -0.66], [0.74, -0.40], [0.84, 0.32], [0.48, 0.54]]], [1.82, [[0.18, -0.36], [0.46, -0.22], [0.54, 0.24], [0.34, 0.42]]]], f1)
	b.front(T(Vector3(0, 1.26, -0.72)), [[-0.15, 0.30, 0.05, 0.02], [0.15, 0.30, 0.05, 0.02], [0.18, -0.10, 0.05, 0], [0.0, -0.46, 0.05, 0.10], [-0.18, -0.10, 0.05, 0]], DK, 1.0, Bau.METALL); _leuchte(T(Vector3(0, 1.30, -0.78)), 0.10, 0.26)
	for x in [-1.0, 1.0]:
		b.front(T(Vector3(x * 0.46, 1.36, -0.66), 6, -x * 24), [[-0.24, 0.26, 0.06, 0.04], [0.28, 0.24, 0.06, 0.04], [0.32, -0.16, 0.06, 0], [0.12, -0.36, 0.06, 0], [-0.24, -0.26, 0.06, 0]], f1, x); _gitter(T(Vector3(x * 0.52, 1.36, -0.74), 6, -x * 24), 0.32, 0.18, 3); _schrauben(T(Vector3(x * 0.48, 1.34, -0.73), 6, -x * 24), 0.44, 0.44)
		b.front(T(Vector3(x * 0.30, 0.84, -0.60), 22, -x * 16), [[-0.18, 0.16, 0.04, 0], [0.22, 0.16, 0.04, 0], [0.18, -0.18, 0.04, 0], [-0.10, -0.18, 0.04, 0]], f2, x)
		b.kasten(T(Vector3(x * 0.76, 1.14, 0.0), 0, 0, x * 6), Vector3(0.10, 0.50, 0.44), f2); b.kasten(T(Vector3(x * 0.30, 1.86, 0.10), 0, 0, -x * 8), Vector3(0.36, 0.10, 0.46), f2)
	# Rucksack mit Munitionstrommel und Kuehlern
	b.facett(T(Vector3(0, 0.74, 0.72)), [[0.0, Bau.acht(0.36, 0.22, 0.08)], [0.12, Bau.acht(0.50, 0.32, 0.10)], [0.98, Bau.acht(0.50, 0.30, 0.10)], [1.10, Bau.acht(0.38, 0.18, 0.06)]], f1)
	b.dreh(T(Vector3(-0.26, 1.36, 1.08)) * _vorn(), [[0.01, -0.27], [0.34, -0.26], [0.38, -0.20], [0.38, 0.16], [0.34, 0.22], [0.01, 0.23]], DK, Bau.METALL, 20); _ring(T(Vector3(-0.26, 1.36, 1.08)) * _vorn(), 0.38, -0.02, 0.05, f2, Bau.LACK, 20)
	for q in 6: var w := TAU * q / 6.0; b.dreh(T(Vector3(-0.26 + cos(w) * 0.22, 1.36 + sin(w) * 0.22, 1.33)) * Transform3D(Basis(Vector3.RIGHT, PI / 2), O), [[0.07, 0.0], [0.07, 0.05], [0.001, 0.06]], Color(0.75, 0.45, 0.10), Bau.METALL, 8)
	_gitter(T(Vector3(0.28, 1.10, 1.05), 0, 180), 0.34, 0.56, 6)
	for q in 3: b.facett(T(Vector3(-0.30 + q * 0.30, 0.44, 0.92), -8), [[0.0, Bau.acht(0.11, 0.14, 0.03)], [0.34, Bau.acht(0.12, 0.16, 0.03)]], f2); b.kasten(T(Vector3(-0.30 + q * 0.30, 0.52, 1.06), -8), Vector3(0.14, 0.05, 0.06), MESSING, Bau.METALL)      # Magazintaschen
	# Kopf: runder Helm mit grossem Zielauge und zwei kleinen
	b.facett(T(Vector3(0.06, 1.80, -0.02)), [[0.0, Bau.acht(0.16, 0.16, 0.05)], [0.22, Bau.acht(0.14, 0.14, 0.04)]], DK, Bau.METALL)
	var H := T(Vector3(0.06, 2.02, -0.08), 0, 0, 0); b.loft(H, [[-0.04, 0.16, 0.20, 0, 0, 2.6], [0.14, 0.25, 0.32, 0, 0, 2.6], [0.36, 0.25, 0.32, 0, 0.02, 2.4], [0.52, 0.12, 0.18, 0, 0.06, 2.2]], f1, Bau.LACK, 16, 0.03)
	b.platte(H, [[0.10, 0.26, 0.33, 0, 0, 2.6, -160, -20], [0.30, 0.26, 0.33, 0, 0, 2.5, -160, -20]], DK, 0.05, 0.02, 12, Bau.METALL)
	b.dreh(H * _an(Vector3(-0.09, 0.20, -0.32)) * _vorn(), [[0.11, -0.05], [0.13, 0.06], [0.10, 0.08], [0.09, 0.02]], ST, Bau.METALL, 14); b.dreh(H * _an(Vector3(-0.09, 0.20, -0.32)) * _vorn(), [[0.10, 0.03], [0.05, 0.07], [0.001, 0.08]], licht, Bau.GLAS, 14, 5.0)
	for q in [0.14, 0.26]: b.dreh(H * _an(Vector3(0.13, q, -0.31)) * _vorn(), [[0.05, 0.0], [0.05, 0.05], [0.001, 0.06]], licht, Bau.GLAS, 10, 4.0)
	b.riss(H, [[-0.30, 0.42, 0.05], [0.0, 0.58, 0.06], [0.34, 0.50, 0.05], [0.30, 0.34, 0.06]], f2)
	b.stab(H * Vector3(0.26, 0.20, 0.10), H * Vector3(0.32, 0.95, 0.20), 0.018, ST, Bau.METALL, 6)
	# Gewehr auf der Schulter: im Spiel ein eigener Schulterplatz (MX-W16), sonst fest wie im Vorbild
	if not spiel: _viper_schulter(-1.0, -1)
	punkte["kopf"] = t * Vector3(0, 3.0, 0)

# ================================================================ Spider: flache Wanne auf vier Beinen, zwei lange Rohre
func _rumpf_spider(_o: Dictionary) -> void:
	b.facett(T(O), [[-0.10, Bau.acht(0.50, 0.50, 0.16)], [0.00, Bau.acht(0.66, 0.74, 0.20)], [0.24, Bau.acht(1.02, 1.10, 0.30)]], DK, Bau.METALL)
	b.facett(T(O), [[0.18, [[0.46, -1.26], [1.00, -0.74], [1.06, 0.74], [0.62, 1.14]]], [0.46, [[0.56, -1.66], [1.24, -0.92], [1.28, 0.86], [0.72, 1.36]]], [0.72, [[0.44, -1.36], [1.12, -0.76], [1.20, 0.80], [0.66, 1.26]]], [0.92, [[0.32, -0.80], [0.80, -0.50], [0.92, 0.66], [0.54, 1.02]]]], f1)
	b.facett(T(O), [[0.62, [[0.28, -1.34], [0.50, -1.10], [0.46, -0.40]]], [0.86, [[0.26, -1.02], [0.44, -0.86], [0.42, -0.40]]], [1.02, [[0.18, -0.72], [0.32, -0.60], [0.34, -0.30]]]], f2); b.front(T(Vector3(0, 0.84, -1.12), 40), [[-0.26, -0.13, 0.03, 0], [0.26, -0.13, 0.03, 0], [0.22, 0.13, 0.03, 0], [-0.22, 0.13, 0.03, 0]], licht, 1.0, Bau.GLAS, 0.0, 2.2)      # Kanzelhaube
	for i in 4: b.kasten(T(Vector3((i - 1.5) * 0.17, 0.46, -1.66), 0, 0), Vector3(0.13, 0.10, 0.08), licht, Bau.GLAS, 0.0, 3.6)
	b.front(T(Vector3(0, 0.28, -1.44), -22), [[-0.44, 0.10, 0.06, 0], [0.44, 0.10, 0.06, 0], [0.34, -0.14, 0.06, 0], [-0.34, -0.14, 0.06, 0]], f2)
	for x in [-1.0, 1.0]:
		b.dreh(T(Vector3(x * 0.76, 0.48, -1.46), 0, -x * 38) * _vorn(), [[0.13, -0.10], [0.16, 0.06], [0.13, 0.10]], DK, Bau.METALL, 14); b.dreh(T(Vector3(x * 0.76, 0.48, -1.46), 0, -x * 38) * _vorn(), [[0.135, 0.092], [0.10, 0.115], [0.001, 0.13]], licht, Bau.GLAS, 12, 4.0)
		b.front(T(Vector3(x * 1.02, 0.58, -1.02), 14, -x * 44), [[-0.22, 0.14, 0.05, 0], [0.24, 0.14, 0.05, 0], [0.28, -0.14, 0.05, 0], [-0.24, -0.14, 0.05, 0]], f2, x)
		_gitter(T(Vector3(x * 1.27, 0.50, 0.0), 0, -x * 90), 0.70, 0.20, 3); _warn(T(Vector3(x * 0.62, 0.42, 1.30), 0, 180 + x * 18), 0.36, 0.16)
		b.kasten(T(Vector3(x * 0.84, 0.88, 0.42)), Vector3(0.36, 0.22, 0.50), f2); b.stab(t * Vector3(x * 0.92, 0.55, 0.90), t * Vector3(x * 1.10, 1.70, 1.10), 0.02, ST, Bau.METALL, 6)
	b.facett(T(Vector3(0, 0.90, 0.36)), [[0.0, Bau.acht(0.50, 0.60, 0.16)], [0.26, Bau.acht(0.42, 0.50, 0.14)]], DK, Bau.METALL)
	b.dreh(T(Vector3(0, 1.24, 0.40)) * _quer(O), [[0.001, -0.92], [0.17, -0.92], [0.20, -0.84], [0.20, 0.84], [0.17, 0.92], [0.001, 0.92]], ST, Bau.METALL, 16)      # Hoehenrichtachse
	for i in 5: b.kasten(T(Vector3(0, 1.02 + 0.07 * i, 0.92 - 0.03 * i), -20), Vector3(0.56, 0.03, 0.32), DK, Bau.METALL, 0.0)
	for x in [-0.2, 0.2]: b.stab(t * Vector3(x, 0.98, 0.84), t * Vector3(x, 1.36, 0.78), 0.03, ST, Bau.METALL, 6)      # Stangen tragen die Kuehlrippen
	_ruecken_spider()
	punkte["kopf"] = t * Vector3(0, 2.8, 0)

func _ruecken_spider() -> void:      # fuenf Granaten im Magazin, darunter der Erdsporn gegen den Rueckstoss
	b.kasten(T(Vector3(0, 0.62, 1.30)), Vector3(1.34, 0.12, 0.40), GRAU, Bau.METALL); b.kasten(T(Vector3(0, 0.98, 1.44)), Vector3(1.34, 0.08, 0.07), GRAU, Bau.METALL)
	for q in 5: b.dreh(T(Vector3((q - 2) * 0.255, 0.66, 1.32)), [[0.095, 0.0], [0.10, 0.44], [0.075, 0.50], [0.075, 0.56]], MESSING, Bau.METALL, 12); b.dreh(T(Vector3((q - 2) * 0.255, 0.66, 1.32)), [[0.080, 0.55], [0.060, 0.70], [0.001, 0.86]], f1 if q % 2 else Color(0.34, 0.06, 0.03), Bau.LACK, 10)
	for x in [-1.0, 1.0]: b.stab(t * Vector3(x * 0.40, 0.30, 1.05), t * Vector3(x * 0.34, 0.12, 1.72), 0.06, DK, Bau.METALL, 8); b.kolben(t * Vector3(x * 0.50, 0.46, 1.10), t * Vector3(x * 0.36, 0.20, 1.70), 0.05)
	b.front(T(Vector3(0, 0.08, 1.78), -14, 180), [[-0.62, 0.20, 0.05, 0], [0.62, 0.20, 0.05, 0], [0.56, -0.18, 0.05, 0], [0.30, -0.30, 0.03, 0], [0.0, -0.18, 0.05, 0], [-0.30, -0.30, 0.03, 0], [-0.56, -0.18, 0.05, 0]], f2)
# ================================================================ Crusher: massiger Nahkaempfer, Kraft aus Hydraulik
func _rumpf_crusher(_o: Dictionary) -> void:
	_bauch(0.42, 0.62)
	b.facett(T(O), [[0.54, [[0.30, -0.66], [0.62, -0.42], [0.66, 0.42], [0.42, 0.66]]], [1.06, [[0.46, -0.98], [1.02, -0.60], [1.10, 0.52], [0.70, 0.92]]], [1.66, [[0.40, -0.94], [1.08, -0.56], [1.22, 0.52], [0.76, 1.00]]], [1.96, [[0.28, -0.58], [0.72, -0.36], [0.90, 0.44], [0.60, 0.80]]]], f1)
	b.front(T(Vector3(0, 1.10, -0.98), 4), [[-0.24, 0.40, 0.10, 0.02], [0.24, 0.40, 0.10, 0.02], [0.32, -0.10, 0.10, 0], [0.16, -0.46, 0.10, 0.12], [-0.16, -0.46, 0.10, 0.12], [-0.32, -0.10, 0.10, 0]], DK, 1.0, Bau.METALL)
	_gitter(T(Vector3(0, 1.22, -1.09), 4), 0.36, 0.34, 4); _leuchte(T(Vector3(0, 0.90, -1.05), -12), 0.26, 0.08)
	for x in [-1.0, 1.0]:
		b.front(T(Vector3(x * 0.62, 1.34, -0.86), 6, -x * 26), [[-0.28, 0.34, 0.08, 0.04], [0.36, 0.30, 0.08, 0.04], [0.42, -0.16, 0.08, 0], [0.18, -0.40, 0.08, 0.03], [-0.28, -0.34, 0.08, 0]], f1, x); _warn(T(Vector3(x * 0.68, 1.16, -0.955), 6, -x * 26), 0.50, 0.14); _leuchte(T(Vector3(x * 0.68, 1.44, -0.95), 6, -x * 26), 0.32, 0.10); _schrauben(T(Vector3(x * 0.66, 1.32, -0.94), 6, -x * 26), 0.56, 0.52, 0.045)
		b.front(T(Vector3(x * 0.36, 0.72, -0.78), 24, -x * 14), [[-0.24, 0.18, 0.06, 0], [0.26, 0.18, 0.06, 0], [0.20, -0.20, 0.06, 0], [-0.16, -0.20, 0.06, 0]], f2, x)
		b.stab(t * Vector3(x * 0.30, 1.90, -0.52), t * Vector3(x * 0.86, 1.70, -0.66), 0.09, ST, Bau.METALL, 9)      # Schluesselbein
		b.kolben(t * Vector3(x * 0.50, 0.84, 0.94), t * Vector3(x * 0.98, 1.66, 0.84), 0.11)
		b.dreh(T(Vector3(x * 0.44, 1.60, 1.12), 10, 0, -x * 6), [[0.16, -0.60], [0.19, -0.50], [0.19, 0.60], [0.24, 0.66], [0.24, 0.92], [0.18, 0.94]], ST, Bau.METALL, 14); b.dreh(T(Vector3(x * 0.44, 1.60, 1.12), 10, 0, -x * 6), [[0.235, 0.84], [0.001, 0.80]], GU, Bau.GUMMI, 12); _ring(T(Vector3(x * 0.44, 1.60, 1.12), 10, 0, -x * 6), 0.19, 0.10, 0.06, f1, Bau.LACK, 14)
	b.facett(T(Vector3(0, 0.70, 0.94)), [[0.0, Bau.acht(0.44, 0.24, 0.10)], [0.14, Bau.acht(0.56, 0.34, 0.12)], [0.84, Bau.acht(0.56, 0.30, 0.12)], [1.0, Bau.acht(0.40, 0.18, 0.08)]], GRAU, Bau.METALL); _gitter(T(Vector3(0, 1.12, 1.27), 0, 180), 0.62, 0.44, 5)
	# kleiner Kopf zwischen den Schultern, Schutzhelm mit Schirm
	var H := T(Vector3(0, 1.98, -0.38)); b.facett(H, [[-0.10, Bau.acht(0.20, 0.20, 0.06)], [0.06, Bau.acht(0.20, 0.20, 0.06)]], DK, Bau.METALL); b.facett(H, [[0.0, [[0.12, -0.32], [0.23, -0.18], [0.24, 0.20], [0.14, 0.28]]], [0.24, [[0.14, -0.38], [0.28, -0.20], [0.29, 0.22], [0.16, 0.32]]]], DK, Bau.METALL)
	b.loft(H, [[0.20, 0.32, 0.40, 0, 0, 2.3], [0.28, 0.32, 0.40, 0, 0, 2.3], [0.46, 0.24, 0.30, 0, 0.02, 2.2], [0.56, 0.08, 0.12, 0, 0.03, 2.0]], f1, Bau.LACK, 16, 0.02); b.platte(H, [[0.24, 0.34, 0.46, 0, 0, 2.3, -150, -30], [0.29, 0.33, 0.42, 0, 0, 2.3, -150, -30]], f2, 0.05, 0.03, 8)
	b.kasten(H * _an(Vector3(0, 0.13, -0.36)), Vector3(0.36, 0.08, 0.06), licht, Bau.GLAS, 0.0, 5.0); b.riss(H, [[-0.20, 0.44, 0.05], [0.0, 0.64, 0.05], [0.32, 0.50, 0.05], [0.20, 0.38, 0.05]], f2)
	punkte["kopf"] = t * Vector3(0, 2.8, 0)

# ================================================================ Atlas: Bergepanzer auf Ketten, Kabine mit Pilot
func _rumpf_atlas(_o: Dictionary) -> void:
	b.dreh(T(O), [[0.30, 0.02], [0.54, 0.10], [0.46, 0.30], [0.60, 0.44]], DK, Bau.METALL, 20)
	_mit_kerbe([[0.36, [[0.42, -0.60], [0.68, -0.34], [0.70, 0.54], [0.46, 0.80]]], [0.62, [[0.58, -0.86], [0.92, -0.52], [0.94, 0.66], [0.60, 0.98]]], [1.62, [[0.56, -0.80], [0.90, -0.48], [0.92, 0.66], [0.58, 0.96]]], [1.92, [[0.36, -0.50], [0.62, -0.28], [0.68, 0.56], [0.44, 0.78]]]], 0.56, 1.76, 0.60, -0.16, f2)
	_kanzel(T(Vector3(0, 1.16, -0.96)), 0.58, 0.60, 0.70, f2)
	b.kasten(T(Vector3(0, 1.86, -0.78), -24), Vector3(0.86, 0.10, 0.34), f1); _leuchte(T(Vector3(0, 0.46, -0.80), -24), 0.60, 0.07)
	for x in [-1.0, 1.0]:
		b.facett(T(Vector3(x * 0.98, 0, -0.10)), [[0.84, Bau.acht(0.14, 0.34, 0.06)], [0.94, Bau.acht(0.22, 0.42, 0.08)], [1.52, Bau.acht(0.22, 0.42, 0.08)], [1.62, Bau.acht(0.14, 0.34, 0.06)]], f2)
		for q in [1.06, 1.38]: _leuchte(T(Vector3(x * 0.98, q, -0.54)), 0.26, 0.14)
		_warn(T(Vector3(x * 0.72, 0.60, -0.76), -20, -x * 40), 0.34, 0.12); b.kasten(T(Vector3(x * 0.46, 2.00, 0.10)), Vector3(0.30, 0.18, 0.44), f1); b.dreh(T(Vector3(x * 0.52, 2.08, 0.10)), [[0.11, 0.0], [0.11, 0.06], [0.09, 0.08], [0.09, 0.22], [0.04, 0.28], [0.001, 0.28]], Color(1.0, 0.42, 0.04), Bau.GLAS, 12, 3.6)      # Rundumleuchten
		_gitter(T(Vector3(x * 0.95, 1.10, 0.52), 0, -x * 90), 0.40, 0.50, 5); _schlauch([Vector3(x * 0.60, 0.50, -0.50), Vector3(x * 1.10, 0.62, -0.62), Vector3(x * 1.24, 1.0, -0.36)], 0.06)
	b.stab(t * Vector3(0.40, 1.9, 0.5), t * Vector3(0.44, 3.05, 0.56), 0.022, ST, Bau.METALL, 6); b.kasten(T(Vector3(0, 1.98, -0.22)), Vector3(0.44, 0.20, 0.20), DK, Bau.METALL)
	for q in 3: b.kasten(T(Vector3((q - 1) * 0.14, 2.03, -0.33)), Vector3(0.10, 0.10, 0.04), Color(1.0, 0.92, 0.74), Bau.GLAS, 0.0, 3.6)
	# Bergungskran am Ruecken: Ausleger, Seilwinde, Haken
	var K_ := T(Vector3(0, 0.70, 1.06)); b.kasten(K_ * _an(Vector3(0, 0.40, 0.02)), Vector3(0.90, 0.90, 0.26), GRAU, Bau.METALL)
	for x in [-1.0, 1.0]: b.riss(K_ * _an(Vector3(x * 0.30, 0, 0)), [[0.0, 0.10, 0.05], [0.30, 0.10, 0.05], [0.62, 1.55, 0.04], [0.98, 2.35, 0.03], [0.84, 2.42, 0.03], [0.40, 1.66, 0.05]], f1); b.kolben(K_ * Vector3(x * 0.44, 0.30, 0.16), K_ * Vector3(x * 0.38, 1.40, 0.52), 0.07)
	b.dreh(K_ * _quer(Vector3(0, 0.46, 0.40)), [[0.24, -0.26], [0.24, -0.20], [0.15, -0.18], [0.15, 0.18], [0.24, 0.20], [0.24, 0.26]], ST, Bau.METALL, 16); b.dreh(K_ * _quer(Vector3(0, 2.34, 0.90)), [[0.12, -0.28], [0.12, 0.28]], ST, Bau.METALL, 12)
	b.stab(K_ * Vector3(0, 0.66, 0.42), K_ * Vector3(0, 2.38, 0.98), 0.022, DK, Bau.METALL, 6); b.stab(K_ * Vector3(0, 2.34, 1.02), K_ * Vector3(0, 1.72, 1.02), 0.022, DK, Bau.METALL, 6)
	b.zug(K_, [[Vector3(0, 1.74, 1.02), 0.05, 0.05], [Vector3(0, 1.52, 1.02), 0.06, 0.06], [Vector3(0, 1.36, 1.10), 0.06, 0.06], [Vector3(0, 1.38, 1.24), 0.05, 0.05], [Vector3(0, 1.52, 1.28), 0.02, 0.02]], Vector3.RIGHT, Color(0.90, 0.56, 0.02), Bau.LACK, 8, 2.0)
	punkte["kopf"] = t * Vector3(0, 3.0, 0)
func _ketten(hy: float, s0: float, r: float, _o: Dictionary) -> void:      # hohe breite Ketten mit Stollen, Aufbau hell mit Seitenklappen, dazwischen die Wanne
	var s := 1.42 * s0; b.knochen(nr["unten"]); masse.kx = 0.80 * r + 0.76 * s; masse.rad = 0.66 * s; masse.ks = s      # ks: Massstab der Kette, falls groesser als die Glieder
	b.facett(T(Vector3(0, hy, 0)), [[-1.55 * s, Bau.acht(0.52 * r, 1.00 * s, 0.16)], [-1.10 * s, Bau.acht(0.62 * r, 1.30 * s, 0.20)], [-0.34 * s, Bau.acht(0.60 * r, 1.05 * s, 0.20)], [-0.06, Bau.acht(0.46 * r, 0.60 * s, 0.16)]], f1)
	b.facett(T(Vector3(0, hy, -1.12 * s)), [[-1.40 * s, Bau.acht(0.26 * s, 0.14 * s, 0.06 * s)], [-0.86 * s, Bau.acht(0.40 * s, 0.34 * s, 0.10 * s)], [-0.30 * s, Bau.acht(0.30 * s, 0.20 * s, 0.08 * s)]], f1); b.front(T(Vector3(0, hy - 0.78 * s, -1.47 * s), -8), [[-0.12 * s, 0.30 * s, 0.03, 0.05], [0.12 * s, 0.30 * s, 0.03, 0.05], [0.10 * s, -0.34 * s, 0.03, 0], [-0.10 * s, -0.34 * s, 0.03, 0]], f2)
	for x in [-1.0, 1.0]:
		var c := Vector3(x * masse.kx, 0, 0); var br := 1.06 * s; var I := func(p: Vector3) -> Vector3: return c + p * s
		for i in GLIEDER:
			var w := TAU * i / GLIEDER; var w2 := TAU * (i + 1) / GLIEDER; var G := kettenglied(w, w2, s); G.origin += c; var l := kettenpunkt(w, s).distance_to(kettenpunkt(w2, s))
			K("kette%d_%d" % [0 if x < 0 else 1, i], G); var alt := b.schatten; b.schatten = false
			b.keil(G, Vector2(0.12 * s, br), Vector2(0.12 * s, br), l * 0.97, Color(0.26, 0.26, 0.275), Bau.METALL, Vector2.ZERO, 0.03); b.keil(G * _an(Vector3(0.0, 0.0, 0.0)), Vector2(0.27 * s, br * 0.94), Vector2(0.24 * s, br * 0.90), l * 0.30, Color(0.40, 0.40, 0.42), Bau.METALL, Vector2.ZERO, 0.02); b.schatten = alt
		b.knochen(nr["unten"])
		for z in [-0.80, 0.80]: b.stab(t * Vector3(x * 0.40 * r, maxf(hy - 1.15 * s, 0.70 * s), z * s), t * (c + Vector3(-x * 0.30 * s, 0.80 * s, z * s)), 0.17 * s, DK, Bau.METALL, 10)      # Achstraeger zwischen Wanne und Laufwerk (N3)
		b.facett(T(c + Vector3(0, 0.62 * s, 0)), [[-0.30 * s, Bau.acht(br * 0.42, 1.62 * s, 0.14 * s)], [0.40 * s, Bau.acht(br * 0.42, 1.70 * s, 0.14 * s)]], DK, Bau.METALL)
		for z in [-1.20, -0.60, 0.0, 0.60, 1.20]: _gelenk(I.call(Vector3(0, 0.44, z)), 0.28 * s, br * 0.98)
		for z in [-1.50, 1.50]: b.dreh(T(I.call(Vector3(0, 0.76 if z < 0 else 0.70, z))) * _quer(O, x), [[0.001, -0.50 * s], [0.31 * s, -0.50 * s], [0.31 * s, 0.50 * s], [0.24 * s, 0.53 * s], [0.12 * s, 0.50 * s], [0.12 * s, 0.56 * s], [0.001, 0.57 * s]], GRAU, Bau.METALL, 18)
		# Aufbau ueber der Kette
		b.facett(T(I.call(Vector3(0, 1.38, 0.24))), [[0.0, Bau.acht(0.46 * s, 1.40 * s, 0.14 * s)], [0.26 * s, Bau.acht(0.46 * s, 1.34 * s, 0.14 * s)], [0.52 * s, Bau.acht(0.32 * s, 0.94 * s, 0.10 * s)]], f2); b.facett(T(I.call(Vector3(0, 1.36, 1.20))), [[0.0, Bau.acht(0.49 * s, 0.42 * s, 0.12 * s)], [0.30 * s, Bau.acht(0.49 * s, 0.40 * s, 0.12 * s)], [0.44 * s, Bau.acht(0.36 * s, 0.30 * s, 0.10 * s)]], f1)
		_buegel(T(I.call(Vector3(0, 1.88, -0.36))), 0.24 * s, 0.24 * s, 0.03 * s, f1); _buegel(T(I.call(Vector3(0, 1.88, 0.40))), 0.24 * s, 0.24 * s, 0.03 * s, f1); _leuchte(T(I.call(Vector3(x * 0.16, 1.54, -1.13)), 6), 0.26 * s, 0.09 * s); _gitter(T(I.call(Vector3(x * 0.47, 1.52, 0.05)), 0, -x * 90), 0.60 * s, 0.20 * s, 3)
		# Seitenschuerze zwischen den Raedern: hell, rot, Warnstreifen
		b.front(T(I.call(Vector3(x * 0.54, 0.88, 0.0)), 0, -x * 90), [[-1.15 * s, 0.34 * s, 0.05 * s, 0], [1.15 * s, 0.34 * s, 0.05 * s, 0], [0.95 * s, -0.26 * s, 0.05 * s, 0], [-0.95 * s, -0.26 * s, 0.05 * s, 0]], f2); b.kasten(T(I.call(Vector3(x * 0.60, 0.96, 0.10)), 0, -x * 90), Vector3(0.50, 0.36, 0.05) * s, f1); _warn(T(I.call(Vector3(x * 0.60, 0.92, -0.56)), 0, -x * 90), 0.54 * s, 0.30 * s); b.kasten(T(I.call(Vector3(x * 0.60, 0.94, 0.70)), 0, -x * 90), Vector3(0.40, 0.30, 0.05) * s, GRAU, Bau.METALL)

# ================================================================ Specter: Stoerer mit drei Radbeinen, Antennen und Schuessel
func _rumpf_specter(_o: Dictionary) -> void:
	_bauch(0.27, 0.58)
	_mit_kerbe([[0.50, [[0.20, -0.50], [0.40, -0.32], [0.44, 0.24], [0.26, 0.40]]], [1.02, [[0.38, -0.80], [0.76, -0.50], [0.80, 0.30], [0.46, 0.54]]], [1.56, [[0.34, -0.72], [0.78, -0.42], [0.86, 0.30], [0.48, 0.54]]], [1.80, [[0.22, -0.40], [0.50, -0.26], [0.56, 0.26], [0.34, 0.44]]]], 0.82, 1.62, 0.39, -0.30, f1)
	_kanzel(T(Vector3(0, 1.22, -0.86)), 0.37, 0.40, 0.52, f1)
	for x in [-1.0, 1.0]:
		b.front(T(Vector3(x * 0.60, 1.26, -0.70), 0, -x * 34), [[-0.12, 0.36, 0.05, 0.03], [0.24, 0.28, 0.05, 0.03], [0.30, -0.14, 0.05, 0], [0.04, -0.42, 0.05, 0.04], [-0.12, -0.34, 0.05, 0]], f2, x); b.kasten(T(Vector3(x * 0.66, 1.28, -0.735), 0, -x * 34), Vector3(0.06, 0.34, 0.05), licht, Bau.GLAS, 0.0, 3.6)
		b.front(T(Vector3(x * 0.26, 0.72, -0.62), 18, -x * 18), [[-0.16, 0.14, 0.04, 0], [0.18, 0.14, 0.04, 0], [0.12, -0.18, 0.04, 0], [-0.10, -0.18, 0.04, 0]], f1, x); b.riss(T(Vector3(x * 0.36, 1.74, 0), 0, 0, -x * 18), [[-0.34, 0.0, 0.06], [-0.26, 0.20, 0.05], [0.24, 0.24, 0.05], [0.36, 0.0, 0.06]], f1)
		_schlauch([Vector3(x * 0.36, 1.0, 0.60), Vector3(x * 0.76, 1.16, 0.72), Vector3(x * 0.94, 1.40, 0.34)], 0.045, GU)
	b.facett(T(Vector3(0, 0.70, 0.66)), [[0.0, Bau.acht(0.40, 0.20, 0.08)], [0.12, Bau.acht(0.56, 0.30, 0.10)], [1.08, Bau.acht(0.56, 0.28, 0.10)], [1.20, Bau.acht(0.44, 0.18, 0.06)]], GRAU, Bau.METALL)
	for q in 5: b.kasten(T(Vector3(-0.22, 0.94 + q * 0.17, 0.97)), Vector3(0.40, 0.09, 0.06), DK, Bau.METALL); b.kasten(T(Vector3(-0.34 + 0.06 * (q % 3), 0.94 + q * 0.17, 1.005)), Vector3(0.05, 0.04, 0.03), licht, Bau.GLAS, 0.0, 3.4); b.kasten(T(Vector3(-0.12, 0.94 + q * 0.17, 1.005)), Vector3(0.10, 0.03, 0.03), Color(0.25, 0.75, 1.0), Bau.GLAS, 0.0, 2.4)
	_gitter(T(Vector3(0.28, 1.28, 0.96), 0, 180), 0.34, 0.66, 7)
	# Antennenblock links, Schuessel rechts
	b.kasten(T(Vector3(0.58, 1.94, 0.62)), Vector3(0.52, 0.40, 0.40), DK, Bau.METALL)
	for q in 3:
		var w := Vector3(0.74 - q * 0.17, 2.10, 0.62); var h: float = [1.35, 1.75, 1.10][q]; b.dreh(T(w), [[0.075, 0.0], [0.075, 0.34], [0.045, 0.38], [0.045, h * 0.62], [0.025, h * 0.64], [0.02, h]], GRAU, Bau.METALL, 10); b.dreh(T(w + Vector3(0, h, 0)), [[0.03, -0.02], [0.05, 0.03], [0.001, 0.12]], licht, Bau.GLAS, 10, 5.0); _ring(T(w), 0.055, 0.50, 0.03, ST, Bau.METALL, 10); _ring(T(w), 0.045, 0.72, 0.03, f1, Bau.LACK, 10)
	b.stab(t * Vector3(-0.52, 1.80, 0.66), t * Vector3(-0.62, 2.34, 0.56), 0.08, ST, Bau.METALL, 9)
	var S := T(Vector3(-0.72, 2.56, 0.40)) * Transform3D(Basis.looking_at(Vector3(-0.25, 0.42, -1.0), Vector3.UP), O); var V := S * _vorn()
	b.dreh(V, [[0.10, -0.26], [0.16, -0.18], [0.34, -0.09], [0.56, 0.10], [0.68, 0.30], [0.66, 0.31], [0.53, 0.14], [0.32, -0.03], [0.001, -0.10]], f1, Bau.LACK, 24); _ring(V, 0.665, 0.30, 0.035, DK, Bau.METALL, 24)
	for q in 3: var w := TAU * q / 3.0 + 0.5; b.stab(V * Vector3(cos(w) * 0.50, 0.12, sin(w) * 0.50), V * Vector3(0, 0.52, 0), 0.02, ST, Bau.METALL, 6)
	b.dreh(V, [[0.001, 0.42], [0.09, 0.48], [0.09, 0.56], [0.001, 0.62]], licht, Bau.GLAS, 12, 5.0)
	# Kopf: runder Helm mit einem Auge
	b.facett(T(Vector3(0, 1.78, 0.0)), [[0.0, Bau.acht(0.15, 0.15, 0.05)], [0.24, Bau.acht(0.13, 0.13, 0.04)]], DK, Bau.METALL)
	var H := T(Vector3(0, 2.02, -0.06)); b.facett(H, [[-0.04, [[0.09, -0.24], [0.18, -0.14], [0.18, 0.16], [0.10, 0.24]]], [0.16, [[0.13, -0.34], [0.27, -0.18], [0.27, 0.20], [0.14, 0.32]]], [0.42, [[0.12, -0.30], [0.24, -0.16], [0.25, 0.20], [0.13, 0.32]]], [0.56, [[0.07, -0.14], [0.13, -0.06], [0.14, 0.14], [0.08, 0.22]]]], f1)
	b.front(H * _an(Vector3(0, 0.26, -0.34)), [[-0.17, 0.12, 0.03, 0.04], [0.17, 0.12, 0.03, 0.04], [0.19, -0.10, 0.03, 0.04], [0.08, -0.18, 0.03, 0.0], [-0.08, -0.18, 0.03, 0.0], [-0.19, -0.10, 0.03, 0.04]], DK, 1.0, Bau.METALL); b.dreh(H * _an(Vector3(0, 0.27, -0.36)) * _vorn(), [[0.09, -0.02], [0.09, 0.02], [0.05, 0.05], [0.001, 0.06]], licht, Bau.GLAS, 14, 5.0)
	for x in [-1.0, 1.0]: b.dreh(H * _quer(Vector3(x * 0.27, 0.24, 0.02), x), [[0.12, -0.02], [0.14, 0.02], [0.12, 0.08], [0.06, 0.10], [0.001, 0.10]], DK, Bau.METALL, 14)
	if not spiel: _sturmgewehr(t * _gewehr())
	punkte["kopf"] = t * Vector3(0, 3.2, 0)
func _gewehr() -> Transform3D: return Transform3D(Basis.looking_at(Vector3(0.80, -0.30, -0.66), Vector3.UP), Vector3(-0.12, 0.62, -1.18)) * _gr(1.16)

# ================================================================ Aegis: schwebender Beschuetzer, grosse Kanzel, Zwillingstuerme, Energieschilde
func _rumpf_aegis(_o: Dictionary) -> void:
	_bauch(0.44, 0.50)
	_mit_kerbe([[0.40, [[0.40, -0.70], [0.72, -0.44], [0.74, 0.46], [0.48, 0.70]]], [0.84, [[0.72, -0.98], [1.10, -0.60], [1.14, 0.56], [0.72, 0.92]]], [1.70, [[0.70, -0.96], [1.08, -0.58], [1.14, 0.56], [0.72, 0.92]]], [2.06, [[0.44, -0.62], [0.74, -0.38], [0.82, 0.46], [0.54, 0.74]]]], 0.60, 1.92, 0.68, -0.22, f2)
	_kanzel(T(Vector3(0, 1.26, -1.10)), 0.66, 0.66, 0.80, f1)
	b.facett(T(Vector3(0, 0, -0.30)), [[1.98, Bau.acht(0.46, 0.44, 0.14)], [2.16, Bau.acht(0.46, 0.44, 0.14)], [2.28, Bau.acht(0.30, 0.28, 0.10)]], f1)
	for q in 3: b.kasten(T(Vector3((q - 1) * 0.24, 2.08, -0.75)), Vector3(0.18, 0.09, 0.05), licht, Bau.GLAS, 0.0, 3.4)
	_leuchte(T(Vector3(0, 0.44, -0.90), -14), 0.46, 0.08)
	for x in [-1.0, 1.0]:
		b.facett(T(Vector3(x * 0.80, 0, -0.30)), [[1.86, Bau.acht(0.20, 0.30, 0.08)], [2.02, Bau.acht(0.22, 0.32, 0.08)], [2.12, Bau.acht(0.14, 0.24, 0.05)]], f1); b.kasten(T(Vector3(x * 0.80, 1.98, -0.63)), Vector3(0.24, 0.07, 0.05), licht, Bau.GLAS, 0.0, 3.4)
		b.front(T(Vector3(x * 0.955, 1.20, -0.795), 0, -x * 40), [[-0.10, 0.44, 0.06, 0], [0.24, 0.32, 0.06, 0], [0.30, -0.20, 0.06, 0], [0.06, -0.46, 0.06, 0], [-0.10, -0.42, 0.06, 0]], f1, x); b.kasten(T(Vector3(x * 1.025, 1.18, -0.835), 0, -x * 40), Vector3(0.07, 0.36, 0.05), licht, Bau.GLAS, 0.0, 3.4)
		_gitter(T(Vector3(x * 1.16, 1.30, 0.12), 0, -x * 90), 0.60, 0.46, 5)
		b.dreh(T(Vector3(x * 0.80, 0.66, 0.92)), [[0.10, 0.0], [0.13, 0.06], [0.08, 0.12], [0.08, 0.96], [0.13, 1.02], [0.10, 1.10], [0.001, 1.14]], DK, Bau.METALL, 14)
		for q in 5: _ring(T(Vector3(x * 0.80, 0.66, 0.92)), 0.09, 0.22 + q * 0.16, 0.055, Color(0.70, 0.36, 0.12), Bau.METALL, 16)      # Spulensaeulen des Schildgenerators
		b.kolben(t * Vector3(x * 0.54, 0.02, -0.60), t * Vector3(x * 0.84, 0.70, -0.70), 0.09)
		if not spiel: _aegis_schulter(x, -1)      # Zwillingsturm: im Spiel ein eigener Schulterplatz (MX-W16)
	b.facett(T(Vector3(0, 0.62, 0.92)), [[0.0, Bau.acht(0.44, 0.22, 0.10)], [0.14, Bau.acht(0.62, 0.34, 0.12)], [1.06, Bau.acht(0.62, 0.32, 0.12)], [1.22, Bau.acht(0.44, 0.20, 0.08)]], GRAU, Bau.METALL)
	b.dreh(T(Vector3(0, 1.24, 1.22)) * Transform3D(Basis(Vector3.RIGHT, PI / 2), O), [[0.40, -0.06], [0.44, 0.02], [0.38, 0.10], [0.32, 0.04]], f1, Bau.LACK, 24); b.dreh(T(Vector3(0, 1.24, 1.22)) * Transform3D(Basis(Vector3.RIGHT, PI / 2), O), [[0.33, 0.04], [0.20, 0.08], [0.16, 0.16], [0.001, 0.18]], DK, Bau.METALL, 18); _ring(T(Vector3(0, 1.24, 1.22)) * _hinten(), 0.265, 0.075, 0.018, licht, Bau.GLAS, 24, 2.4)
	for q in 6: b.kasten(T(Vector3(0, 1.24, 1.30)) * _an(O, Basis(Vector3.BACK, TAU * q / 6.0)) * _an(Vector3(0, 0.29, 0)), Vector3(0.06, 0.20, 0.06), ST, Bau.METALL)      # Schildgenerator
	# Leiter fuer den Piloten
	for x in [-0.12, 0.12]: b.stab(t * Vector3(0.62 + x, 0.56, -1.10), t * Vector3(0.58 + x, -0.24, -0.98), 0.028, Color(0.90, 0.56, 0.02), Bau.LACK, 6)
	for q in 4: b.stab(t * Vector3(0.50 - 0.01 * q, 0.44 - q * 0.19, -1.08 + 0.03 * q), t * Vector3(0.74 - 0.01 * q, 0.44 - q * 0.19, -1.08 + 0.03 * q), 0.022, Color(0.90, 0.56, 0.02), Bau.LACK, 6)
	punkte["kopf"] = t * Vector3(0, 3.0, 0)
func _hover(hy: float, s: float, r: float, _o: Dictionary) -> void:      # vier Triebwerke an Auslegern
	var g := T(Vector3(0, hy, 0)); masse.kx = 1.0 * r + 0.55 * s; masse.rad = 0.6 * s; masse.pods = []; b.dreh(g, [[0.30 * s, -0.09], [0.72 * r, -0.07], [0.72 * r, 0.0], [0.30 * s, 0.02]], DK, Bau.METALL, 20)      # Drehteller traegt den Rumpf
	b.facett(g, [[-0.92 * s, Bau.acht(0.30 * s, 0.30 * s, 0.09 * s)], [-0.56 * s, Bau.acht(0.62 * s, 0.56 * s, 0.18 * s)], [-0.16 * s, Bau.acht(0.70 * s, 0.62 * s, 0.20 * s)], [-0.02, Bau.acht(0.52 * s, 0.46 * s, 0.16 * s)]], f2)
	b.front(T(Vector3(0, hy - 0.34 * s, -0.66 * s), -10), [[-0.30 * s, 0.26 * s, 0.07 * s, 0], [0.30 * s, 0.26 * s, 0.07 * s, 0], [0.44 * s, 0.02 * s, 0.07 * s, 0.04 * s], [0.18 * s, -0.40 * s, 0.07 * s, 0.05 * s], [-0.18 * s, -0.40 * s, 0.07 * s, 0.05 * s], [-0.44 * s, 0.02 * s, 0.07 * s, 0.04 * s]], f1); _leuchte(T(Vector3(0, hy - 0.40 * s, -0.75 * s), -10), 0.30 * s, 0.09 * s)
	for x in [-1.0, 1.0]:
		for z in [-1.0, 1.0]:
			var i := (0 if z < 0 else 2) + (0 if x < 0 else 1); var c := Vector3(x * (1.95 if z < 0 else 0.74) * s, hy - (0.90 if z < 0 else 0.86) * s, (-0.45 if z < 0 else 0.62) * s); var a := Vector3(x * 0.58 * s, hy - 0.28 * s, z * 0.34 * s); var ob := c + Vector3(0, 0.42 * s, 0)
			var A := t * Bau.zw(a, ob, Vector3.UP); var l := a.distance_to(ob); b.facett(A, [[-l * 0.5, Bau.acht(0.20 * s, 0.17 * s, 0.05 * s)], [l * 0.10, Bau.acht(0.24 * s, 0.20 * s, 0.06 * s)], [l * 0.52, Bau.acht(0.18 * s, 0.15 * s, 0.05 * s)]], DK, Bau.METALL)
			b.facett(A, [[-l * 0.34, Bau.acht(0.25 * s, 0.22 * s, 0.07 * s)], [l * 0.26, Bau.acht(0.29 * s, 0.25 * s, 0.08 * s)]], f1); b.kolben(t * (a + Vector3(0, 0.16 * s, 0)), t * (ob + Vector3(0, 0.12 * s, 0)), 0.07 * s)
			masse.pods.append(c); K("pod%d" % i, Transform3D(Basis(), t * c)); var P := T(c)
			b.dreh(P, [[0.36 * s, -0.42 * s], [0.50 * s, -0.36 * s], [0.60 * s, -0.10 * s], [0.60 * s, 0.10 * s], [0.48 * s, 0.32 * s], [0.30 * s, 0.44 * s], [0.12 * s, 0.50 * s], [0.001, 0.50 * s]], f2, Bau.LACK, 22)
			b.dreh(P, [[0.605 * s, -0.12 * s], [0.66 * s, -0.08 * s], [0.66 * s, 0.06 * s], [0.60 * s, 0.11 * s]], f1, Bau.LACK, 22); b.dreh(P, [[0.38 * s, -0.62 * s], [0.44 * s, -0.60 * s], [0.42 * s, -0.36 * s]], ST, Bau.METALL, 20)
			for q in 6: b.kasten(P * Transform3D(Basis(Vector3.UP, TAU * (q + 0.5) / 6.0), O) * _an(Vector3(0, 0.20 * s, -0.54 * s), Basis(Vector3.RIGHT, -0.5)), Vector3(0.20 * s, 0.07 * s, 0.05 * s), DK, Bau.METALL, 0.0)
			b.dreh(P, [[0.001, -0.50 * s], [0.43 * s, -0.50 * s]], GL, Bau.GLAS, 18, 5.0)
			var alt := b.schatten; b.schatten = false; b.dreh(P, [[0.02 * s, -1.75 * s], [0.12 * s, -1.30 * s], [0.20 * s, -0.86 * s], [0.25 * s, -0.48 * s]], Color(0.45, 0.88, 1.0), Bau.GLAS, 14, 3.4); b.schatten = alt
			b.knochen(nr["unten"])
# Energieschild: gewoelbtes Wabennetz, g schaut mit -Z nach aussen
func _wabenschild(g: Transform3D, br: float, h: float) -> void:
	var alt := b.schatten; b.schatten = false; var a := 0.21; var F := func(u: float, v: float) -> Vector3: return Vector3(u, v, 0.30 * (u * u + v * v * 0.62) - 0.02)
	var gesehen := {}
	for i in range(-9, 10):
		for j in range(-14, 15):
			var m := Vector2(i * 1.5 * a, (j + 0.5 * (i & 1)) * sqrt(3.0) * a); if pow(m.x / br, 2) + pow(m.y / h, 2) > 0.95: continue
			for q in 6:
				var p := m + Vector2(cos(PI / 3 * q), sin(PI / 3 * q)) * a; var w := m + Vector2(cos(PI / 3 * (q + 1)), sin(PI / 3 * (q + 1))) * a; var k := str(((p + w) * 50.0).round())
				if gesehen.has(k): continue
				gesehen[k] = 1; var d := (w - p).orthogonal().normalized() * 0.011; var E := [F.call(p.x - d.x, p.y - d.y), F.call(w.x - d.x, w.y - d.y), F.call(w.x + d.x, w.y + d.y), F.call(p.x + d.x, p.y + d.y)]
				b.vier(E.map(func(e): return g * e), g.basis * Vector3(0, 0, -1), Color(0.10, 0.70, 0.95), Bau.GLAS, 1.8); b.vier(E.map(func(e): return g * e), g.basis * Vector3(0, 0, 1), Color(0.10, 0.70, 0.95), Bau.GLAS, 1.8)
	var P := []
	for i in 33: var w := TAU * i / 32.0; P.append([F.call(cos(w) * br * 1.06, sin(w) * h * 1.04), 0.035, 0.035])
	b.zug(g, P, Vector3.BACK, Color(0.35, 0.90, 1.0), Bau.GLAS, 6, 2.0, 3.6); b.schatten = alt

# ================================================================ Bastion: wandelnde Raketenstellung
func _rumpf_bastion(_o: Dictionary) -> void:
	_bauch(0.46, 0.54)
	b.facett(T(O), [[0.46, [[0.44, -0.72], [0.78, -0.48], [0.80, 0.46], [0.54, 0.70]]], [0.92, [[0.62, -1.00], [1.06, -0.66], [1.10, 0.56], [0.70, 0.90]]], [1.58, [[0.58, -1.02], [1.04, -0.64], [1.12, 0.56], [0.70, 0.94]]], [1.90, [[0.40, -0.66], [0.72, -0.42], [0.82, 0.48], [0.54, 0.76]]]], f1)
	b.front(T(Vector3(0, 1.12, -1.02)), [[-0.44, 0.30, 0.07, 0.02], [0.44, 0.30, 0.07, 0.02], [0.50, -0.16, 0.07, 0], [0.34, -0.36, 0.07, 0.04], [-0.34, -0.36, 0.07, 0.04], [-0.50, -0.16, 0.07, 0]], f1); _gitter(T(Vector3(0, 1.20, -1.10)), 0.60, 0.22, 3)
	for i in 5: b.kasten(T(Vector3((i - 2) * 0.13, 0.92, -1.085)), Vector3(0.09, 0.08, 0.05), licht, Bau.GLAS, 0.0, 3.6)
	for x in [-1.0, 1.0]:
		b.front(T(Vector3(x * 0.74, 1.36, -0.92), 0, -x * 30), [[-0.18, 0.28, 0.07, 0.03], [0.26, 0.24, 0.07, 0.03], [0.30, -0.24, 0.07, 0], [-0.18, -0.30, 0.07, 0]], f2, x); _schrauben(T(Vector3(x * 0.78, 1.36, -0.975), 0, -x * 30), 0.30, 0.36, 0.04)
		b.front(T(Vector3(x * 0.42, 0.66, -0.82), 24, -x * 12), [[-0.28, 0.18, 0.07, 0], [0.26, 0.18, 0.07, 0], [0.20, -0.20, 0.07, 0], [-0.24, -0.20, 0.07, 0]], f2, x); b.dreh(T(Vector3(x * 1.0, 0.86, -0.70), 0, -x * 40) * _vorn(), [[0.10, -0.06], [0.13, 0.06], [0.10, 0.08]], DK, Bau.METALL, 12); b.dreh(T(Vector3(x * 1.0, 0.86, -0.70), 0, -x * 40) * _vorn(), [[0.10, 0.05], [0.001, 0.09]], Color(1.0, 0.92, 0.74), Bau.GLAS, 10, 3.4)
		for q in 3: b.zug(t, [[Vector3(x * 0.40, 1.40 - q * 0.17, 1.10), 0.062, 0.062], [Vector3(x * 0.78, 1.46 - q * 0.17, 1.24), 0.062, 0.062], [Vector3(x * (1.16 + q * 0.13), 1.60 - q * 0.04, 1.12), 0.062, 0.062], [Vector3(x * (1.30 + q * 0.15), 1.92, 0.66), 0.062, 0.062]], Vector3.UP, GU, Bau.GUMMI, 8, 2.0)      # Kuehlschlaeuche zum Raketenkasten
		# Raketenkasten: neun Rohre, Traeger, Klappe offen nach oben
		var Q := T(Vector3(x * 1.50, 2.36, -0.06), 4)
		if not _o.get("spiel", false): _raketenkasten(Q, x)      # im Spiel ein eigener Knochen, siehe _schulterwaffe
		b.kasten(T(Vector3(x * 1.20, 1.74, 0.06), 0, 0, x * 24), Vector3(0.60, 0.22, 0.50), DK, Bau.METALL); b.kolben(t * Vector3(x * 0.72, 1.72, 0.52), Q * Vector3(-x * 0.30, -0.56, 0.46), 0.09)
	b.facett(T(Vector3(0, 0.66, 0.92)), [[0.0, Bau.acht(0.42, 0.22, 0.10)], [0.14, Bau.acht(0.58, 0.32, 0.12)], [0.98, Bau.acht(0.58, 0.30, 0.12)], [1.12, Bau.acht(0.42, 0.18, 0.08)]], f1); b.kasten(T(Vector3(0, 1.20, 1.235)), Vector3(0.94, 0.66, 0.05), GU, Bau.METALL)
	for q in 6: var V := T(Vector3((q % 3 - 1) * 0.30, 1.04 + (q / 3) * 0.31, 1.24)) * _hinten(); b.dreh(V, [[0.125, 0.0], [0.135, 0.10], [0.105, 0.10], [0.10, 0.03]], ST, Bau.METALL, 12); b.dreh(V, [[0.10, 0.03], [0.09, 0.12], [0.045, 0.20], [0.001, 0.22]], Color(0.34, 0.06, 0.03), Bau.LACK, 10)      # sechs Ersatzraketen
	_warn(T(Vector3(0, 0.80, 1.235), 0, 180), 0.80, 0.10)
	# Kopf: Panzerkuppel mit Sehschlitz
	b.dreh(T(Vector3(0, 1.88, -0.20)), [[0.40, -0.04], [0.42, 0.06], [0.36, 0.10]], DK, Bau.METALL, 18); b.facett(T(Vector3(0, 1.92, -0.22)), [[0.0, [[0.20, -0.42], [0.36, -0.24], [0.36, 0.24], [0.20, 0.36]]], [0.26, [[0.19, -0.40], [0.34, -0.22], [0.34, 0.24], [0.19, 0.36]]], [0.44, [[0.12, -0.24], [0.22, -0.12], [0.22, 0.18], [0.12, 0.26]]]], f1)
	b.kasten(T(Vector3(0, 2.08, -0.62)), Vector3(0.42, 0.09, 0.06), licht, Bau.GLAS, 0.0, 5.0); b.kasten(T(Vector3(0, 2.18, -0.60), -14), Vector3(0.56, 0.06, 0.20), f2); b.stab(t * Vector3(0.24, 2.2, 0.0), t * Vector3(0.28, 2.95, 0.06), 0.02, ST, Bau.METALL, 6)
	punkte["kopf"] = t * Vector3(0, 3.0, 0)

# ================================================================ Arme. HAND = Ort der Handwurzel ab Schultergelenk [aussen, hoch, tief] im Massstab der Glieder
const HAND := {"titan": [[0.46, -1.94, -0.30], [0.52, -1.80, -0.62]], "phantom": [[0.50, -1.84, -0.12], [0.62, -1.42, -0.98]], "viper": [[0.36, -1.88, -0.20], [0.34, -1.80, -0.46]], "crusher": [[0.62, -1.56, -0.78], [0.62, -1.62, -0.62]], "atlas": [[0.62, -1.00, -1.42], [0.62, -0.92, -1.42]],
	"aegis": [[0.74, -1.66, -0.62], [0.74, -1.66, -0.62]], "bastion": [[0.42, -1.78, -0.46], [0.42, -1.80, -0.36]]}
# Gewehre mit Hand: der Unterarm steigt vom Ellbogen schraeg zum Griff an, das Gewehr liegt waagrecht darueber. So laufen Schaft und Gehaeuse ueber dem Unterarm statt durch ihn (MX-W14)
const GEWEHRE := ["schwer", "emp", "sturm", "praezision"]
# je Gewehr: Richtung Schulter -> Ellbogen (x nach aussen) und Steigung des Unterarms in Bogenmass. Gemessen mit den Pruefungen griff und koerper (MX-W14, MX-W15)
static var HALTUNG := {"schwer": [Vector3(0.34, -0.75, -0.65), 0.50], "emp": [Vector3(0.34, -0.75, -0.65), 0.50], "sturm": [Vector3(0.34, -0.75, -0.65), 0.50], "praezision": [Vector3(0.34, -0.30, -0.95), 0.80],
	"bastion/schwer": [Vector3(0.15, -0.62, -0.77), 0.30], "bastion/emp": [Vector3(0.15, -0.62, -0.77), 0.30],
	"viper/schwer": [Vector3(0.15, -0.62, -0.77), 0.30], "viper/emp": [Vector3(0.15, -0.62, -0.77), 0.30],
	"aegis/schwer": [Vector3(0.20, -0.50, -0.85), 0.30], "aegis/emp": [Vector3(0.20, -0.50, -0.85), 0.30],
	"atlas/klinge": [Vector3(0.50, -0.20, -0.85), 0.0], "titan/praezision": [Vector3(0.28, -0.20, -1.00), 0.50]}      # je Art eigene Haltung, wo Waffen auf der Schulter im Weg sind (MX-W16)
static var gewehr_tp1a := false      # nur fuer die Gegenproben: Schaft und Handschutz des Praezisionsgewehrs wie in Testprogramm 1a
static var haltung_alt := ""      # nur fuer Gegenproben: "tp1a" = Unterarm waagrecht wie Testprogramm 1a, "tp1b" = Haltung wie Testprogramm 1b
func _neig(art: String) -> float:
	if not spiel or art not in GEWEHRE or ra in ["scout", "spider"] or haltung_alt == "tp1a": return 0.0
	return 0.75 if haltung_alt == "tp1b" else _haltung(art)[1]
func _haltung(art: String) -> Array: return HALTUNG.get(ra + "/" + art, HALTUNG[art])      # eigene Haltung einer Art, sonst die des Gewehrs
func _ellbogen(art: String, x: float) -> Vector3:
	var v: Vector3 = _haltung(art)[0] if _neig(art) > 0.0 and haltung_alt == "" else Vector3(0.34, -0.99, 0.16)
	if art == "klinge" and HALTUNG.has(ra + "/klinge"): v = HALTUNG[ra + "/klinge"][0]
	return Vector3(x * v.x, v.y, v.z).normalized()
var spiel := false      # Kampfhaltung mit tauschbaren Waffen; sonst die Haltung der Vorbilder
func baue(o: Dictionary) -> void: spiel = o.get("spiel", false); super(o)
func _schulterwaffe(x: float, i: int, art: String, R: Dictionary) -> void:
	if (ra == "viper" and art == "vipergewehr") or (ra == "aegis" and art == "doppel"):      # Hauptwaffen von Viper und Aegis sitzen wie im Vorbild, aber auf einem eigenen Schulterplatz
		var alt := t; t = t * _skal(R.r); b.knochen(nr["rumpf"]); call("_%s_schulter" % ra, x, i); t = alt; return
	if art != "kasten9" or ra != "bastion": super(x, i, art, R); return
	var Q := T(Vector3(x * 1.50, 2.36, -0.06) * R.r, 4) * _gr(R.r); K("schulter%d" % i, Transform3D(Basis(), Q.origin)); _raketenkasten(Q, x); punkte["schulter%d" % i] = Q * Vector3(0, 0, -1.0)
# Jede Waffe an jedem Arm: F zeigt nach -Z, l = Laenge bis zur Handwurzel. hand = Art hat Haende und greift Gewehr und Schwert
func _armwaffe(F: Transform3D, x: float, s: float, l: float, art: String, i: int, hand: bool) -> void:
	var name := "arm%d" % i; var kun := b.kn; var hs: float = HANDGROESSE.get(ra, 0.92) * s; var H := F * _an(Vector3(0, 0, -l))
	if art in ["gatling", "mini", "rotation"]: K("dreh%d" % i, Transform3D(Basis(), F.origin)); b.knochen(kun)
	match art:
		"":
			punkte[name] = H.origin
			if hand: _hand(H * _gr(hs), x, false)
			elif halter_alt: b.dreh(F * _vorn(), [[0.20 * s, l - 0.14 * s], [0.24 * s, l], [0.18 * s, l + 0.10 * s], [0.01, l + 0.14 * s]], f2, Bau.LACK, 14)
			else: _leerer_halter(F, s)
		"zwilling": _zwillingsrohr(F, x, s); _hand(H * _gr(hs), x, true); punkte[name] = F * Vector3(x * 0.46 * s, 0, -1.62 * s)
		"mini": var M := F * _an(Vector3(0, 0, -l * 0.6)); _minigun(M, x, s * 1.06, "dreh%d" % i); punkte[name] = M * Vector3(0, 0, -2.4 * s)
		"schwer", "emp", "klinge", "sturm", "praezision":
			var W := F.basis.orthonormalized() * (Basis(Vector3.RIGHT, 0.85) if art == "klinge" else Basis(Vector3.RIGHT, -_neig(art)))      # Gewehre liegen waagrecht, der Unterarm steigt zum Griff an
			if hand: _fassen(F, l, x, hs, W, s * (1.06 if art != "sturm" else 1.16), art, name); return
			# ohne Hand: die Waffe steckt mit dem Griff in einer Halterung unter dem Arm
			var q: Array = GRIFF[art]; var g := s * 0.92; var G := Transform3D(W * _gr(g).basis, H * Vector3(0, 0, -0.10 * s) - W * ((q[0] as Vector3) * g)); waffe(G, art, name)
			b.dreh(F * _vorn(), [[0.18 * s, l - 0.34 * s], [0.24 * s, l - 0.26 * s], [0.24 * s, l + 0.06 * s], [0.18 * s, l + 0.16 * s]], GRAU, Bau.METALL, 14); b.stab(H * Vector3(0, 0, -0.10 * s), G * ((q[0] as Vector3).lerp(q[1], 0.75)), 0.17 * s, DK, Bau.METALL, 10)
		_: waffe(F * _an(Vector3(0, 0, -l * 0.94)) * _gr(s * 1.06), art, name)
	if not hand and art != "": b.dreh(F * _vorn(), [[0.13 * s, 0.05 * s], [0.13 * s, l + 0.12 * s]], DK, Bau.METALL, 12)      # Stutzen vom Gelenk in die Waffe (N3)
static var halter_alt := false      # nur Gegenprobe: Kappe aus Testprogramm 1d, 0,27 vor dem Gelenk ohne Verbindung (Fund N3)
# Leerer Waffenplatz ohne Hand: kurzer Stutzen aus dem Gelenk mit Flansch, Schrauben und Staubkappe
func _leerer_halter(F: Transform3D, s: float) -> void:
	var V := F * _vorn(); b.dreh(V, [[0.12 * s, 0.05 * s], [0.12 * s, 0.30 * s]], DK, Bau.METALL, 12)
	b.dreh(V, [[0.12 * s, 0.26 * s], [0.23 * s, 0.28 * s], [0.23 * s, 0.35 * s], [0.12 * s, 0.37 * s]], ST, Bau.METALL, 14)
	b.dreh(V, [[0.17 * s, 0.34 * s], [0.17 * s, 0.41 * s], [0.12 * s, 0.46 * s], [0.01, 0.47 * s]], f2, Bau.LACK, 14)
	for q in 6: var w := TAU * q / 6.0; b.dreh(V * _an(Vector3(cos(w) * 0.20 * s, 0, sin(w) * 0.20 * s)), [[0.022 * s, 0.34 * s], [0.022 * s, 0.37 * s], [0.001, 0.375 * s]], DK, Bau.METALL, 6)
func _zwillingsrohr(F: Transform3D, x: float, s: float) -> void:
	b.kasten(F * _an(Vector3(x * 0.33 * s, 0, -0.60 * s)), Vector3(0.42, 0.34, 0.70) * s, GRAU, Bau.METALL)
	for q in [-0.08, 0.08]: b.dreh(F * _vorn(Vector3(x * 0.46 * s, q * s, 0)), [[0.05 * s, 0.90 * s], [0.05 * s, 1.44 * s], [0.07 * s, 1.46 * s], [0.07 * s, 1.60 * s], [0.03 * s, 1.60 * s]], ST, Bau.METALL, 9)
func _arm(p: Vector3, x: float, s: float, art: String, i: int) -> void:
	if ra == "spider" and spiel: _arm_scout(p, x, s, i, art); return
	if ra == "spider": _geschuetz(p, x, s, i); return
	if ra == "scout": _arm_scout(p, x, s, i, art); return
	b.knochen(nr["rumpf"]); var P := t * p; var dick: float = {"phantom": 0.74, "viper": 0.74, "specter": 0.84, "crusher": 1.10, "atlas": 1.05}.get(ra, 1.0)
	var hd := p + Vector3(HAND[ra][i][0] * x, HAND[ra][i][1], HAND[ra][i][2]) * s if HAND.has(ra) else p + Vector3(0, -1.2, -0.8) * s
	var hG := Transform3D(); var l1 := 1.06 * s; var l2 := (1.10 if ra != "specter" else 1.16) * s; var e := knie(p, hd, l1, l2, Vector3(x * 0.55, -0.35, 0.75)); hd = e + (hd - e).normalized() * l2
	if spiel: e = p + _ellbogen(art, x) * l1; hd = e + Vector3(0, sin(_neig(art)), -cos(_neig(art))) * l2
	elif ra == "specter":      # beide Haende am Sturmgewehr: die Handwurzel folgt aus dem Griff
		var G := _skal(RAHMEN[ra].r) * _gewehr(); var q: Array = GRIFF["sturm" if i == 0 else "vorn"]; var g: float = G.basis.get_scale().x; var hs: float = HANDGROESSE[ra] * s; hd = G * ((q[0] + q[1]) * 0.5)
		for n in 12: e = knie(p, hd, l1, l2, Vector3(x * 0.55, -0.35, 0.75)); hG = Transform3D(_handlage((G.basis * (q[1] - q[0])).normalized(), (hd - e).normalized(), hs, x), hd); hd = G * ((q[0] + q[1]) * 0.5) - hG.basis * _greif(q[2] * g / hs)
		e = knie(p, hd, l1, l2, Vector3(x * 0.55, -0.35, 0.75)); hd = e + (hd - e).normalized() * l2; hG.origin = t * hd
	_gelenk(p - Vector3(x * 0.18 * s, 0, 0), 0.34 * s * dick, 0.70 * s); var karm := K("arm%d" % i, Transform3D(Basis(), P)); _schulter(T(p + Vector3(x * 0.16 * s, 0, 0)), x, s)
	var oa := t * Bau.zw(e, p); var h := e.distance_to(p) * 0.5; var d := dick * s
	b.facett(oa, [[-h, Bau.acht(0.17 * d, 0.18 * d, 0.05 * d)], [0.0, Bau.acht(0.22 * d, 0.24 * d, 0.07 * d)], [h, Bau.acht(0.20 * d, 0.22 * d, 0.06 * d)]], DK, Bau.METALL)
	match ra:
		"phantom":
			b.facett(oa, [[-h * 0.60, [[0, -0.18 * s], [0.14 * s, -0.10 * s], [0.14 * s, 0.10 * s], [0.06 * s, 0.17 * s]]], [h * 0.10, [[0, -0.26 * s], [0.20 * s, -0.13 * s], [0.20 * s, 0.13 * s], [0.08 * s, 0.22 * s]]]], f1)
			b.front(oa * _an(Vector3(x * 0.18 * s, 0, 0), Basis(Vector3.UP, x * PI / 2)), [[-0.16 * s, h * 0.5, 0.04 * s, 0], [0.16 * s, h * 0.5, 0.04 * s, 0], [0.12 * s, -h * 0.5, 0.04 * s, 0], [0.0, -h * 0.9, 0.02 * s, 0], [-0.12 * s, -h * 0.5, 0.04 * s, 0]], f1)
		"titan": b.facett(oa, [[-h * 0.62, Bau.acht(0.24 * s, 0.24 * s, 0.07 * s)], [-h * 0.10, Bau.acht(0.29 * s, 0.30 * s, 0.09 * s)], [h * 0.40, Bau.acht(0.27 * s, 0.28 * s, 0.08 * s)]], GRAU, Bau.METALL); b.kolben(oa * Vector3(x * 0.28 * s, h * 0.7, 0.14 * s), oa * Vector3(x * 0.24 * s, -h * 0.95, 0.10 * s), 0.06 * s)
		"viper", "specter": b.facett(oa, [[-h * 0.55, Bau.acht(0.20 * s, 0.20 * s, 0.06 * s)], [-h * 0.35, Bau.acht(0.25 * s, 0.26 * s, 0.08 * s)], [h * 0.40, Bau.acht(0.24 * s, 0.25 * s, 0.08 * s)]], f1)
		_:
			b.facett(oa, [[-h * 0.60, Bau.acht(0.27 * s, 0.27 * s, 0.08 * s)], [h * 0.30, Bau.acht(0.33 * s, 0.33 * s, 0.10 * s)], [h * 0.50, Bau.acht(0.27 * s, 0.27 * s, 0.08 * s)]], f2 if ra in ["crusher", "aegis", "bastion"] else f1)
			b.kolben(oa * Vector3(x * 0.30 * s, h * 0.7, 0.16 * s), oa * Vector3(x * 0.26 * s, -h * 0.95, 0.12 * s), 0.07 * s)
	var kun := K("unterarm%d" % i, Transform3D(Basis(), t * e)); _ua = [b.v.size(), kun]; masse["ell%d" % i] = t * e; _gelenk(e, 0.25 * d, 0.58 * d)
	var F := T(e) * Transform3D(Basis.looking_at((hd - e).normalized(), Vector3.UP), O); var u := F * _vorn()
	b.facett(u, [[-0.16 * d, Bau.acht(0.16 * d, 0.16 * d, 0.05 * d)], [l2, Bau.acht(0.15 * d, 0.15 * d, 0.04 * d)]], DK, Bau.METALL)
	b.knochen(karm); b.kolben(oa * Vector3(0, h * 0.15, -0.22 * d), F * Vector3(0, 0.20 * d, -0.46 * s), 0.06 * d, kun)
	b.zug(oa, [[Vector3(x * 0.14 * d, h * 0.7, 0.20 * d), 0.035 * s, 0.035 * s], [Vector3(x * 0.32 * d, 0.0, 0.34 * d), 0.035 * s, 0.035 * s], [Vector3(x * 0.20 * d, -h * 0.9, 0.24 * d), 0.035 * s, 0.035 * s]], Vector3.RIGHT, KABEL if ra not in ["phantom", "specter"] else GU, Bau.GUMMI, 6, 2.0)
	b.knochen(nr["rumpf"]); b.kolben(P + Vector3(-x * 0.42 * s, 0.24 * s, 0.28 * s), oa * Vector3(-x * 0.06 * s, h * 0.1, 0.20 * d), 0.055 * s, karm); b.knochen(kun)
	punkte["arm%d" % i] = t * hd; var H := F * _an(Vector3(0, 0, -l2))
	match ra:
		"phantom":
			b.facett(u, [[-0.06 * s, [[0.04 * s, -0.16 * s], [0.17 * s, -0.10 * s], [0.17 * s, 0.14 * s], [0.04 * s, 0.22 * s]]], [0.34 * s, [[0.05 * s, -0.19 * s], [0.23 * s, -0.12 * s], [0.23 * s, 0.17 * s], [0.05 * s, 0.30 * s]]], [0.98 * s, [[0.04 * s, -0.14 * s], [0.16 * s, -0.10 * s], [0.16 * s, 0.12 * s], [0.04 * s, 0.18 * s]]]], f1)
			b.riss(F * _an(Vector3(x * 0.24 * s, 0, 0), Basis(Vector3.BACK, x * -0.2)), [[0.62 * s, 0.26 * s, 0.012 * s], [0.0, 0.12 * s, 0.04 * s], [-0.80 * s, 0.06 * s, 0.03 * s], [-0.20 * s, -0.10 * s, 0.04 * s]], f2); b.kasten(F * _an(Vector3(0, 0.27 * s, -0.50 * s)), Vector3(0.05, 0.05, 0.40) * s, licht, Bau.GLAS, 0.0, 3.2)
			if spiel: _armwaffe(F, x, s, l2, art, i, true)
			elif i == 0: _hand(H * _gr(s * 0.72), x, false)
			else: _fassen(F, l2, x, 0.72 * s, Basis.looking_at(KLINGENZUG, Vector3.UP), s, "klinge")
		"viper":
			b.facett(u, [[0.02 * s, Bau.acht(0.22 * s, 0.22 * s, 0.07 * s)], [0.30 * s, Bau.acht(0.26 * s, 0.26 * s, 0.08 * s)], [0.62 * s, Bau.acht(0.24 * s, 0.24 * s, 0.07 * s)]], f1); b.facett(u, [[0.70 * s, Bau.acht(0.22 * s, 0.22 * s, 0.07 * s)], [0.98 * s, Bau.acht(0.20 * s, 0.20 * s, 0.06 * s)]], f2); _leuchte(F * _an(Vector3(0, 0.27 * s, -0.34 * s), Basis(Vector3.RIGHT, PI / 2)), 0.12 * s, 0.20 * s)
			if spiel: _armwaffe(F, x, s, l2, art, i, true)
			else: _hand(H * _gr(s * 0.72), x, false)
		"specter":
			b.facett(u, [[-0.02 * s, Bau.acht(0.20 * s, 0.20 * s, 0.06 * s)], [0.26 * s, Bau.acht(0.28 * s, 0.27 * s, 0.09 * s)], [0.94 * s, Bau.acht(0.21 * s, 0.20 * s, 0.06 * s)]], f1); b.riss(F * _an(Vector3(0, 0.22 * s, 0)), [[0.34 * s, 0.10 * s, 0.04 * s], [-0.10 * s, 0.10 * s, 0.14 * s], [-0.72 * s, 0.05 * s, 0.10 * s], [-0.72 * s, -0.04 * s, 0.10 * s], [0.10 * s, -0.02 * s, 0.14 * s]], f2); b.kasten(F * _an(Vector3(x * 0.27 * s, 0.02 * s, -0.42 * s)), Vector3(0.04, 0.07, 0.34) * s, licht, Bau.GLAS, 0.0, 3.4)
			if spiel: _armwaffe(F, x, s, l2, art, i, true)
			else: _faust(hG, x, GRIFF.sturm[2] * 1.16 * RAHMEN[ra].r / (HANDGROESSE[ra] * s))
		"titan":
			b.facett(u, [[0.06 * s, Bau.acht(0.25 * s, 0.25 * s, 0.07 * s)], [0.98 * s, Bau.acht(0.23 * s, 0.23 * s, 0.07 * s)]], GRAU, Bau.METALL); b.facett(F * _an(Vector3(x * 0.10 * s, 0.05 * s, 0)) * _vorn(), [[-0.24 * s, [[0.10 * s, -0.16 * s], [0.20 * s, -0.12 * s], [0.20 * s, 0.24 * s], [0.08 * s, 0.32 * s]]], [0.20 * s, [[0.20 * s, -0.20 * s], [0.34 * s, -0.14 * s], [0.34 * s, 0.28 * s], [0.16 * s, 0.40 * s]]], [0.84 * s, [[0.18 * s, -0.18 * s], [0.30 * s, -0.12 * s], [0.30 * s, 0.24 * s], [0.14 * s, 0.32 * s]]]], f1)
			b.front(F * _an(Vector3(x * 0.46 * s, 0.05 * s, -0.36 * s), Basis(Vector3.UP, -x * PI / 2)), [[-0.44 * s, 0.10 * s, 0.05 * s, 0], [0.36 * s, 0.22 * s, 0.05 * s, 0], [0.42 * s, -0.14 * s, 0.05 * s, 0], [-0.40 * s, -0.12 * s, 0.05 * s, 0]], f1, x)
			if spiel: _armwaffe(F, x, s, l2, art, i, true)
			elif i == 0: _hand(H * _gr(s * 0.92), x, false)
			else: _fassen(F, l2, x, 0.92 * s, Basis.looking_at(GEWEHRZUG, Vector3(0, 0.3, -1.0)), s * 1.06, "schwer")
		"crusher" when spiel and art != "faust": _armwaffe(F, x, s, l2, art, i, true)
		"atlas" when spiel and art not in ["rotation", "klaue"]: _armwaffe(F, x, s, l2, art, i, true)
		"crusher": _hydraulikfaust(F, x, s * 1.12, l2); punkte["arm%d" % i] = F * Vector3(0, 0, -l2 - 1.3 * s)
		"atlas":
			if (art == "rotation") if spiel else i == 1:
				if spiel: K("dreh%d" % i, Transform3D(Basis(), F.origin)); b.knochen(kun)
				_rotationskanone(F, x, s * 1.16, "dreh%d" % i if spiel else ""); punkte["arm%d" % i] = F * Vector3(0, 0, -3.4 * s)
			else: _bergezange(F, x, s * 1.24)
		"aegis":
			b.facett(u, [[0.0, Bau.acht(0.26 * s, 0.28 * s, 0.09 * s)], [0.26 * s, Bau.acht(0.36 * s, 0.37 * s, 0.12 * s)], [0.88 * s, Bau.acht(0.32 * s, 0.32 * s, 0.10 * s)], [1.02 * s, Bau.acht(0.24 * s, 0.24 * s, 0.08 * s)]], f2); b.facett(u, [[0.74 * s, Bau.acht(0.345 * s, 0.345 * s, 0.11 * s)], [0.90 * s, Bau.acht(0.335 * s, 0.335 * s, 0.11 * s)]], f1); b.front(F * _an(Vector3(0, 0.38 * s, -0.46 * s), Basis(Vector3.RIGHT, -PI / 2)), [[-0.20 * s, -0.30 * s, 0.05 * s, 0], [0.20 * s, -0.30 * s, 0.05 * s, 0], [0.26 * s, 0.20 * s, 0.05 * s, 0], [-0.26 * s, 0.20 * s, 0.05 * s, 0]], f1)
			if spiel: _armwaffe(F, x, s, l2, art, i, true); return
			var aus := Vector3(x * 0.94, 0.04, -0.34).normalized(); var M := T(e.lerp(hd, 0.45)) * Transform3D(Basis.looking_at(aus, Vector3.UP), O); var V := M * _vorn(); b.stab(M * O, M * Vector3(0, 0, -0.52 * s), 0.14 * s, DK, Bau.METALL, 10)
			b.dreh(V, [[0.26 * s, 0.34 * s], [0.38 * s, 0.38 * s], [0.38 * s, 0.50 * s], [0.30 * s, 0.56 * s], [0.24 * s, 0.50 * s]], f1, Bau.LACK, 22); b.dreh(V, [[0.25 * s, 0.50 * s], [0.12 * s, 0.56 * s], [0.001, 0.58 * s]], licht, Bau.GLAS, 18, 4.4)
			_wabenschild(M * _an(Vector3(0, 0.05 * s, -0.86 * s)) * _gr(s), 1.02, 1.62); _hand(H * _gr(s * 0.95), x, true)
		"bastion":
			b.facett(u, [[-0.02 * s, Bau.acht(0.28 * s, 0.30 * s, 0.09 * s)], [0.24 * s, Bau.acht(0.40 * s, 0.40 * s, 0.12 * s)], [0.96 * s, Bau.acht(0.37 * s, 0.37 * s, 0.12 * s)]], f1); b.front(F * _an(Vector3(0, 0.41 * s, -0.56 * s), Basis(Vector3.RIGHT, -PI / 2)), [[-0.26 * s, -0.32 * s, 0.05 * s, 0], [0.26 * s, -0.32 * s, 0.05 * s, 0], [0.30 * s, 0.28 * s, 0.05 * s, 0], [-0.30 * s, 0.28 * s, 0.05 * s, 0]], f2)
			if spiel: _armwaffe(F, x, s, l2, art, i, true)
			else: _zwillingsrohr(F, x, s); _hand(H * _gr(s), x, true)
const KLINGENZUG := Vector3(0.26, -0.30, -0.92); const GEWEHRZUG := Vector3(0.34, -0.86, -0.40)      # Bildhaltung: wohin Klinge und Gewehr zeigen
func _klinge(g: Transform3D) -> void:      # Energieklinge: Heft, Parierstange, leuchtendes Blatt
	var V := g * _vorn(); b.dreh(V, [[0.05, -0.62], [0.08, -0.58], [0.08, -0.50], [0.075, -0.46], [0.075, 0.24], [0.10, 0.28], [0.12, 0.40], [0.09, 0.50]], DK, Bau.METALL, 12)
	b.front(g * _an(Vector3(0, 0, -0.36), Basis(Vector3.RIGHT, -PI / 2)), [[-0.34, 0.16, 0.05, 0], [-0.08, -0.08, 0.06, 0], [0.08, -0.08, 0.06, 0], [0.34, 0.16, 0.05, 0], [0.09, 0.16, 0.06, 0], [-0.09, 0.16, 0.06, 0]], f1)
	_griffstueck(g, "klinge"); var alt := b.schatten; b.schatten = false; b.facett(V, [[0.48, [[0, -0.03], [0.10, 0.0], [0, 0.03]]], [3.10, [[0, -0.025], [0.085, 0.0], [0, 0.025]]], [3.62, [[0, -0.004], [0.006, 0.0], [0, 0.004]]]], Color(0.10, 0.85, 0.95), Bau.GLAS, 0.0, 5.0); b.schatten = alt
func _hydraulikfaust(F: Transform3D, x: float, s: float, l: float) -> void:
	var u := F * _vorn(); b.facett(u, [[0.0, Bau.acht(0.30 * s, 0.32 * s, 0.10 * s)], [0.22 * s, Bau.acht(0.50 * s, 0.50 * s, 0.16 * s)], [0.74 * s, Bau.acht(0.56 * s, 0.54 * s, 0.18 * s)], [0.86 * s, Bau.acht(0.48 * s, 0.46 * s, 0.15 * s)]], f1)
	b.front(F * _an(Vector3(0, 0.55 * s, -0.46 * s), Basis(Vector3.RIGHT, -PI / 2)), [[-0.32 * s, -0.24 * s, 0.05 * s, 0], [0.32 * s, -0.24 * s, 0.05 * s, 0], [0.38 * s, 0.26 * s, 0.05 * s, 0], [-0.38 * s, 0.26 * s, 0.05 * s, 0]], f2); _warn(F * _an(Vector3(0, 0.605 * s, -0.44 * s), Basis(Vector3.RIGHT, PI / 2)), 0.50 * s, 0.16 * s)
	for q in [[-0.40, 0.30], [0.40, 0.30], [-0.40, -0.30], [0.40, -0.30]]: b.kolben(F * Vector3(q[0] * s, q[1] * s, -0.72 * s), F * Vector3(q[0] * 0.92 * s, q[1] * 0.92 * s, -1.22 * s), 0.10 * s)      # vier Stempel treiben die Faust
	b.dreh(u, [[0.26 * s, 0.80 * s], [0.26 * s, 1.24 * s]], ST, Bau.METALL, 14); _leuchte(F * _an(Vector3(x * 0.57 * s, 0, -0.50 * s), Basis(Vector3.UP, -x * PI / 2)), 0.36 * s, 0.10 * s)
	var H := F * _an(Vector3(0, 0, -l - 0.10 * s)) * _gr(s); b.facett(H * _vorn(), [[-0.04, Bau.acht(0.44, 0.42, 0.13)], [0.10, Bau.acht(0.56, 0.52, 0.16)], [0.52, Bau.acht(0.58, 0.50, 0.16)]], GRAU, Bau.METALL); b.front(H * _an(Vector3(0, 0.54, -0.30), Basis(Vector3.RIGHT, -PI / 2)), [[-0.42, -0.20, 0.06, 0], [0.42, -0.20, 0.06, 0], [0.48, 0.20, 0.06, 0], [-0.48, 0.20, 0.06, 0]], f1)
	for q in 4:      # vier Finger mit Stahlkappen
		var g := H * _an(Vector3((q - 1.5) * 0.290, 0, 0)); b.riss(g, [[-0.48, 0.50, 0.130], [-0.88, 0.48, 0.135], [-1.06, 0.30, 0.135], [-1.06, -0.24, 0.135], [-0.88, -0.44, 0.130], [-0.50, -0.44, 0.130]], DK, Bau.METALL)
		b.front(g * _an(Vector3(0, 0.20, -1.07)), [[-0.10, -0.17, 0.06, 0], [0.10, -0.17, 0.06, 0], [0.10, 0.17, 0.06, 0.05], [-0.10, 0.17, 0.06, 0.05]], ST, 1.0, Bau.METALL); b.front(g * _an(Vector3(0, -0.20, -1.06)), [[-0.09, -0.12, 0.05, 0.05], [0.09, -0.12, 0.05, 0.05], [0.09, 0.12, 0.05, 0], [-0.09, 0.12, 0.05, 0]], GRAU, 1.0, Bau.METALL); b.kasten(g * _an(Vector3(0, 0.50, -0.72)), Vector3(0.20, 0.06, 0.24), f2)
	b.riss(H * _an(Vector3(-x * 0.62, -0.10, 0), Basis(Vector3.UP, x * 0.14)), [[-0.10, 0.18, 0.12], [-0.60, 0.16, 0.13], [-0.92, 0.0, 0.12], [-0.80, -0.20, 0.12], [-0.14, -0.20, 0.12]], DK, Bau.METALL)
func _rotationskanone(F: Transform3D, x: float, s: float, dreh := "") -> void:      # dreh: Knochen, um den sich das Laufbuendel dreht
	var u := F * _vorn(); b.dreh(u, [[0.01, -0.02 * s], [0.24 * s, 0.0], [0.26 * s, 0.10 * s], [0.46 * s, 0.20 * s], [0.50 * s, 0.50 * s], [0.50 * s, 1.14 * s], [0.42 * s, 1.28 * s], [0.30 * s, 1.30 * s], [0.01, 1.30 * s]], DK, Bau.METALL, 20)
	b.facett(u, [[0.26 * s, Bau.acht(0.50 * s, 0.50 * s, 0.18 * s)], [0.44 * s, Bau.acht(0.56 * s, 0.56 * s, 0.20 * s)], [0.98 * s, Bau.acht(0.56 * s, 0.56 * s, 0.20 * s)], [1.10 * s, Bau.acht(0.48 * s, 0.48 * s, 0.17 * s)]], f2)
	b.front(F * _an(Vector3(0, 0.58 * s, -0.70 * s), Basis(Vector3.RIGHT, -PI / 2)), [[-0.30 * s, -0.24 * s, 0.05 * s, 0], [0.30 * s, -0.24 * s, 0.05 * s, 0], [0.26 * s, 0.30 * s, 0.05 * s, 0], [-0.26 * s, 0.30 * s, 0.05 * s, 0]], f1); _gitter(F * _an(Vector3(x * 0.57 * s, 0, -0.70 * s), Basis(Vector3.UP, -x * PI / 2)), 0.36 * s, 0.30 * s, 4)
	_ring(u, 0.46 * s, 1.20 * s, 0.05 * s, Color(0.70, 0.42, 0.10), Bau.METALL, 22)
	var kv := b.kn
	if dreh != "": b.knochen(nr[dreh])
	for q in 6: var w := TAU * q / 6.0; b.dreh(u * _an(Vector3(cos(w) * 0.27 * s, 0, sin(w) * 0.27 * s)), [[0.095 * s, 1.24 * s], [0.095 * s, 2.72 * s], [0.12 * s, 2.74 * s], [0.12 * s, 2.92 * s], [0.055 * s, 2.92 * s], [0.05 * s, 2.80 * s]], GRAU, Bau.METALL, 10)
	for q in [1.62, 2.52]: b.dreh(u, [[0.16 * s, (q - 0.06) * s], [0.39 * s, (q - 0.05) * s], [0.40 * s, q * s], [0.39 * s, (q + 0.05) * s], [0.16 * s, (q + 0.06) * s]], DK, Bau.METALL, 20)
	b.dreh(u, [[0.08 * s, 1.24 * s], [0.08 * s, 2.66 * s], [0.001, 2.70 * s]], ST, Bau.METALL, 10); b.knochen(kv)
	b.zug(F, [[Vector3(-x * 0.40 * s, 0.30 * s, -0.40 * s), 0.10 * s, 0.05 * s], [Vector3(-x * 0.62 * s, 0.56 * s, 0.0), 0.10 * s, 0.05 * s], [Vector3(-x * 0.66 * s, 0.70 * s, 0.46 * s), 0.10 * s, 0.05 * s]], Vector3.UP, Color(0.70, 0.42, 0.10), Bau.METALL, 6, 3.0)      # Munitionsgurt
func _bergezange(F: Transform3D, x: float, s: float) -> void:      # hydraulischer Greifer mit drei Backen
	var u := F * _vorn(); b.facett(u, [[0.04 * s, Bau.acht(0.28 * s, 0.28 * s, 0.09 * s)], [0.24 * s, Bau.acht(0.42 * s, 0.42 * s, 0.14 * s)], [0.84 * s, Bau.acht(0.40 * s, 0.40 * s, 0.13 * s)]], f1); _warn(F * _an(Vector3(x * 0.425 * s, 0.0, -0.50 * s), Basis(Vector3.UP, -x * PI / 2)), 0.44 * s, 0.18 * s)
	b.dreh(u, [[0.30 * s, 0.82 * s], [0.44 * s, 0.88 * s], [0.44 * s, 1.08 * s], [0.34 * s, 1.16 * s]], DK, Bau.METALL, 18); _ring(u, 0.44 * s, 0.98 * s, 0.04 * s, licht, Bau.GLAS, 18, 2.8)
	for w in [30.0, 210.0]:
		var g := u * Transform3D(Basis(Vector3.UP, deg_to_rad(w)), O); b.dreh(g * _an(Vector3(0, 1.14 * s, 0.30 * s)) * _quer(O), [[0.10 * s, -0.16 * s], [0.13 * s, -0.12 * s], [0.13 * s, 0.12 * s], [0.10 * s, 0.16 * s]], ST, Bau.METALL, 12)
		b.riss(g, [[0.20 * s, 1.08 * s, 0.20 * s], [0.42 * s, 1.08 * s, 0.20 * s], [0.86 * s, 1.52 * s, 0.20 * s], [0.84 * s, 2.10 * s, 0.16 * s], [0.30 * s, 2.66 * s, 0.05 * s], [0.50 * s, 2.02 * s, 0.15 * s], [0.52 * s, 1.60 * s, 0.20 * s]], f2); b.riss(g, [[0.66 * s, 1.36 * s, 0.13 * s], [0.76 * s, 1.36 * s, 0.13 * s], [0.92 * s, 1.56 * s, 0.13 * s], [0.90 * s, 2.02 * s, 0.10 * s], [0.78 * s, 2.02 * s, 0.10 * s]], f1)
		b.kolben(g * Vector3(0, 0.62 * s, 0.46 * s), g * Vector3(0, 1.44 * s, 0.70 * s), 0.07 * s)
		for q in 3: b.kasten(g * _an(Vector3(0, (1.66 + 0.15 * q) * s, (0.48 - 0.01 * q) * s)), Vector3(0.24 * s, 0.05 * s, 0.07 * s), ST, Bau.METALL, 0.0)
func _geschuetz(p: Vector3, x: float, s: float, i: int) -> void:      # Spider: langes Rohr mit Ruecklaufbremse, Munitionskasten aussen
	b.knochen(nr["rumpf"]); var P := t * p; var W := Basis(Vector3.RIGHT, deg_to_rad(40.0)); K("arm%d" % i, Transform3D(Basis(), P)); b.facett(T(p), [[-0.44 * s, Bau.acht(0.26 * s, 0.44 * s, 0.10 * s)], [0.16 * s, Bau.acht(0.20 * s, 0.24 * s, 0.07 * s)]], DK, Bau.METALL)
	K("unterarm%d" % i, Transform3D(Basis(), P)); masse["ell%d" % i] = P; var F := T(p) * _an(O, W); var V := F * _vorn()
	_artillerie(F, x, s); punkte["arm%d" % i] = V * Vector3(0, 4.1 * s, 0)


# ================================================================ Waffen als eigene Teile (-Z ist vorn, Massstab 1), so passen sie an jeden Mech und auf die Waffentafel
func _waffe(w: Transform3D, art: String, name := "") -> void:
	var m := Vector3(0, 0, -2)
	match art:
		"mini": _minigun(w, 1.0, 1.0); m.z = -2.3
		"emp": _emp(w); m.z = -2.5
		"sturm": _sturmgewehr(w); m = Vector3(0, 0.04, -2.1)
		"schwer": _schwergewehr(w); m.z = -3.6
		"praezision": _praezision(w); m = Vector3(0, 0.02, -4.75)
		"klinge": _klinge(w); m.z = -3.6
		"faust": _hydraulikfaust(w, 1.0, 1.0, 1.1); m.z = -2.3
		"rotation": _rotationskanone(w, 1.0, 1.0, "dreh" + name.right(1) if name.begins_with("arm") and nr.has("dreh" + name.right(1)) else ""); m.z = -2.9
		"klaue": _bergezange(w, 1.0, 1.0); m.z = -2.6
		"doppel": b.dreh(w, [[0.17, -0.56], [0.17, -0.12]], DK, Bau.METALL, 14); _zwillingsturm(w * _an(Vector3(0, -0.18, 0)), 1.0); m.z = -1.6
		"kasten9": _raketenkasten(w, 1.0); m.z = -1.0
		"artillerie": _artillerie(w, 1.0, 1.0); m.z = -4.1
		"waben": b.stab(w * Vector3(0, 0, 0.35), w * Vector3(0, 0, -0.20), 0.14, DK, Bau.METALL, 10); b.dreh(w * _vorn(), [[0.12, 0.08], [0.40, 0.16], [0.40, 0.28], [0.24, 0.34]], f1, Bau.LACK, 22); for q in [-1.0, 1.0]: b.stab(w * Vector3(q * 0.34, 0, -0.22), w * Vector3(q * 1.08, 0, -0.30), 0.045, ST, Bau.METALL, 6); b.dreh(w * _vorn(), [[0.28, 0.325], [0.12, 0.36], [0.001, 0.38]], licht, Bau.GLAS, 18, 4.4); _wabenschild(w * _an(Vector3(0, 0, -0.62)), 1.02, 1.62)      # zwei Arme halten den Rahmen
		_: super(w, art, name); return
	if name != "": punkte[name] = w * m
func _minigun(F: Transform3D, x: float, s: float, dreh := "") -> void:      # Scout: schlanke Zwillings-Gatling
	var V := F * _vorn(); b.facett(V, [[-0.62 * s, Bau.acht(0.14 * s, 0.16 * s, 0.05 * s)], [-0.46 * s, Bau.acht(0.26 * s, 0.28 * s, 0.09 * s)], [0.34 * s, Bau.acht(0.28 * s, 0.30 * s, 0.10 * s)], [0.50 * s, Bau.acht(0.20 * s, 0.22 * s, 0.07 * s)]], GRAU, Bau.METALL)
	b.front(F * _an(Vector3(0, 0.31 * s, 0.06 * s), Basis(Vector3.RIGHT, -PI / 2)), [[-0.18 * s, -0.30 * s, 0.04 * s, 0], [0.18 * s, -0.30 * s, 0.04 * s, 0], [0.14 * s, 0.34 * s, 0.04 * s, 0], [-0.14 * s, 0.34 * s, 0.04 * s, 0]], f1)
	b.dreh(V * _an(Vector3(x * 0.30 * s, 0, -0.16 * s)) * _quer(O, x), [[0.001, -0.10 * s], [0.22 * s, -0.10 * s], [0.26 * s, -0.05 * s], [0.26 * s, 0.20 * s], [0.20 * s, 0.26 * s], [0.001, 0.26 * s]], DK, Bau.METALL, 14)
	var kv := b.kn
	if dreh != "": b.knochen(nr[dreh])
	for q in 5: var w := TAU * q / 5.0; b.dreh(V * _an(Vector3(cos(w) * 0.125 * s, 0, sin(w) * 0.125 * s)), [[0.052 * s, 0.46 * s], [0.052 * s, 2.02 * s], [0.03 * s, 2.03 * s]], ST, Bau.METALL, 7)
	for q in [0.66, 1.20, 1.92]: b.dreh(V, [[0.10 * s, (q - 0.05) * s], [0.21 * s, (q - 0.04) * s], [0.21 * s, (q + 0.06) * s], [0.10 * s, (q + 0.07) * s]], DK, Bau.METALL, 14)
	b.knochen(kv); b.dreh(V, [[0.17 * s, 2.0 * s], [0.225 * s, 2.02 * s], [0.225 * s, 2.24 * s], [0.18 * s, 2.24 * s], [0.17 * s, 2.06 * s]], GRAU, Bau.METALL, 14)
func _emp(w: Transform3D) -> void:      # Spulengewehr: drei Leuchtspulen, vorn zwei Pole mit Blitzkugel, hinten Kondensatoren
	var BL := Color(0.30, 0.55, 1.0); var V := w * _vorn(); b.riss(w, [[0.78, 0.16, 0.10], [0.40, 0.30, 0.20], [-0.50, 0.30, 0.20], [-0.72, 0.16, 0.16], [-0.72, -0.16, 0.16], [-0.30, -0.28, 0.20], [0.30, -0.24, 0.18], [0.78, -0.22, 0.10]], f1); b.riss(w, [[0.20, 0.36, 0.13], [-0.44, 0.36, 0.13], [-0.44, -0.10, 0.215], [0.20, -0.10, 0.215]], f2)
	b.dreh(V, [[0.10, 0.60], [0.10, 1.86]], DK, Bau.METALL, 12)
	for q in 3: b.dreh(V, [[0.16, 0.80 + q * 0.36], [0.27, 0.83 + q * 0.36], [0.27, 1.01 + q * 0.36], [0.16, 1.04 + q * 0.36]], Color(0.70, 0.36, 0.12), Bau.METALL, 18); _ring(V, 0.265, 0.92 + q * 0.36, 0.035, BL, Bau.GLAS, 18, 4.0)
	for y in [-1.0, 1.0]: b.riss(w, [[-0.60, y * 0.20, 0.09], [-0.70, y * 0.36, 0.09], [-1.95, y * 0.40, 0.08], [-2.42, y * 0.22, 0.04], [-2.36, y * 0.17, 0.05], [-1.90, y * 0.30, 0.08]], GRAU, Bau.METALL)
	b.dreh(w * _an(Vector3(0, 0, -2.14)), [[0.001, -0.15], [0.11, -0.10], [0.15, 0.0], [0.11, 0.10], [0.001, 0.15]], Color(0.62, 0.80, 1.0), Bau.GLAS, 14, 6.0)
	for y in [-1.0, 1.0]: b.stab(w * Vector3(0, y * 0.27, -2.12), w * Vector3(0, y * 0.12, -2.14), 0.03, ST, Bau.METALL, 6)      # Kontaktstifte halten die Kugel
	for q in 3: b.dreh(w * _an(Vector3((q - 1) * 0.13, 0.30, 0.34)), [[0.055, 0.0], [0.055, 0.24], [0.001, 0.27]], BL, Bau.GLAS, 10, 2.6); _ring(w * _an(Vector3((q - 1) * 0.13, 0.30, 0.34)), 0.05, 0.03, 0.03, DK, Bau.METALL, 10)
	_griffstueck(w, "emp")
func _schwergewehr(G: Transform3D) -> void:      # Titan: langes Schwergewehr mit kantigem Mantel, zwei Rohren uebereinander und Griffstueck
	b.riss(G, [[0.92, 0.10, 0.12], [0.80, 0.30, 0.16], [-0.20, 0.38, 0.24], [-1.30, 0.36, 0.24], [-1.42, 0.26, 0.22], [-1.42, -0.22, 0.22], [-0.90, -0.34, 0.24], [0.10, -0.34, 0.22], [0.92, -0.22, 0.12]], GRAU, Bau.METALL)
	b.riss(G, [[0.30, 0.46, 0.15], [-1.10, 0.46, 0.15], [-1.24, 0.34, 0.15], [0.44, 0.34, 0.15]], DK, Bau.METALL); b.riss(G, [[-1.34, 0.26, 0.19], [-2.55, 0.22, 0.17], [-2.70, 0.12, 0.15], [-2.70, -0.10, 0.15], [-2.30, -0.24, 0.17], [-1.34, -0.24, 0.19]], Color(0.33, 0.34, 0.37), Bau.METALL)
	for x in [-1.0, 1.0]: b.kasten(G * _an(Vector3(x * 0.235, 0.05, -0.50)), Vector3(0.05, 0.34, 0.90), DK, Bau.METALL); b.kasten(G * _an(Vector3(x * 0.185, 0.02, -2.0)), Vector3(0.03, 0.05, 0.70), licht, Bau.GLAS, 0.0, 3.0); _gitter(G * _an(Vector3(x * 0.24, 0.04, -1.16), Basis(Vector3.UP, -x * PI / 2)), 0.30, 0.30, 4)
	for q in 4: b.kasten(G * _an(Vector3(0, 0.245, -1.56 - q * 0.26)), Vector3(0.20, 0.08, 0.13), DK, Bau.METALL)
	for y in [0.09, -0.12]: b.dreh(G * _vorn(Vector3(0, y, 0)), [[0.085, 2.60], [0.085, 3.10], [0.125, 3.14], [0.125, 3.50], [0.08, 3.52], [0.07, 3.30]], DK, Bau.METALL, 12)
	b.riss(G, [[-0.46, -0.30, 0.13], [-0.86, -0.30, 0.13], [-0.96, -0.80, 0.13], [-0.60, -0.84, 0.13]], DK, Bau.METALL); _griffstueck(G, "schwer")
	for z in [0.02, -0.34]: b.kasten(G * _an(Vector3(0, 0.50, z)), Vector3(0.09, 0.16, 0.10), ST, Bau.METALL)      # Halter: das Zielrohr sitzt auf der Schiene
	b.dreh(G * _vorn(Vector3(0, 0.62, 0)), [[0.09, -0.20], [0.12, -0.12], [0.08, 0.10], [0.10, 0.46], [0.13, 0.56], [0.10, 0.56]], DK, Bau.METALL, 12); b.dreh(G * _vorn(Vector3(0, 0.62, 0)), [[0.105, 0.54], [0.001, 0.58]], licht, Bau.GLAS, 10, 4.0)
func _sturmgewehr(G: Transform3D) -> void:
	b.riss(G, [[0.62, 0.10, 0.07], [0.16, 0.13, 0.10], [-0.62, 0.13, 0.11], [-0.66, -0.10, 0.10], [-0.10, -0.14, 0.11], [0.20, -0.08, 0.09], [0.62, -0.20, 0.07]], GRAU, Bau.METALL)
	b.riss(G, [[-0.60, 0.18, 0.08], [-1.40, 0.14, 0.08], [-1.40, -0.06, 0.08], [-0.60, -0.10, 0.09]], f1); b.riss(G, [[0.44, 0.13, 0.085], [0.10, 0.17, 0.12], [-0.30, 0.17, 0.12], [-0.30, 0.02, 0.125], [0.10, 0.02, 0.12]], f1)
	for q in 5: b.kasten(G * _an(Vector3(0, 0.04, -0.74 - q * 0.13)), Vector3(0.19, 0.08, 0.05), DK, Bau.METALL, 0.0)
	b.dreh(G * _vorn(Vector3(0, 0.04, 0)), [[0.045, 1.30], [0.045, 1.86], [0.075, 1.88], [0.075, 2.10], [0.045, 2.12], [0.03, 2.0]], ST, Bau.METALL, 10)
	b.riss(G, [[-0.16, -0.12, 0.06], [-0.40, -0.12, 0.06], [-0.52, -0.58, 0.06], [-0.28, -0.64, 0.06]], DK, Bau.METALL); _griffstueck(G, "sturm"); _griffstueck(G, "vorn")
	b.kasten(G * _an(Vector3(0, 0.20, -0.02)), Vector3(0.07, 0.12, 0.24), DK, Bau.METALL); b.dreh(G * _vorn(Vector3(0, 0.29, 0)), [[0.06, -0.26], [0.075, -0.20], [0.055, 0.0], [0.07, 0.22], [0.09, 0.30], [0.07, 0.30]], DK, Bau.METALL, 12); b.dreh(G * _vorn(Vector3(0, 0.29, 0)), [[0.07, 0.28], [0.001, 0.31]], licht, Bau.GLAS, 10, 4.0); b.kasten(G * _an(Vector3(0.115, 0.06, -0.05)), Vector3(0.03, 0.05, 0.34), licht, Bau.GLAS, 0.0, 3.0)
func _praezision(G: Transform3D) -> void:      # Handwaffe: schlanker Schaft, EIN langer duenner Lauf, grosses Zielfernrohr auf der Schiene, Zweibein angeklappt
	if gewehr_tp1a: b.riss(G, [[1.42, 0.04, 0.085], [1.42, -0.42, 0.085], [1.24, -0.44, 0.09], [0.52, -0.16, 0.09], [0.40, 0.06, 0.10], [0.58, 0.14, 0.09], [1.30, 0.14, 0.085]], f1); b.riss(G, [[1.50, 0.12, 0.10], [1.50, -0.44, 0.10], [1.41, -0.44, 0.10], [1.41, 0.12, 0.10]], DK, Bau.METALL)
	else: b.riss(G, [[1.42, 0.08, 0.085], [1.42, -0.15, 0.085], [1.26, -0.17, 0.09], [0.56, -0.10, 0.09], [0.40, 0.06, 0.10], [0.58, 0.14, 0.09], [1.30, 0.14, 0.085]], f1); b.riss(G, [[1.50, 0.12, 0.10], [1.50, -0.17, 0.10], [1.41, -0.17, 0.10], [1.41, 0.12, 0.10]], DK, Bau.METALL)      # Schaft gerade: laeuft ueber dem Unterarm
	b.riss(G, [[0.92, 0.24, 0.07], [0.72, 0.14, 0.07], [1.22, 0.14, 0.07], [1.22, 0.24, 0.07]], DK, Bau.METALL)
	b.riss(G, [[0.56, 0.16, 0.12], [0.40, 0.22, 0.14], [-0.92, 0.22, 0.14], [-1.02, 0.14, 0.13], [-1.02, -0.14, 0.13], [-0.70, -0.20, 0.14], [0.36, -0.20, 0.14], [0.56, -0.08, 0.12]], GRAU, Bau.METALL)
	if gewehr_tp1a: b.riss(G, [[-1.00, 0.13, 0.11], [-2.20, 0.10, 0.09], [-2.30, 0.03, 0.08], [-2.20, -0.11, 0.09], [-1.00, -0.16, 0.12]], f1)
	else: b.riss(G, [[-1.00, 0.11, 0.10], [-2.16, 0.08, 0.075], [-2.26, 0.03, 0.07], [-2.16, -0.06, 0.075], [-1.00, -0.13, 0.10]], GRAU, Bau.METALL)      # Handschutz schlank und dunkel: am Mech liest sich das Gewehr wie auf der Tafel (MX-W14)
	b.riss(G, [[-0.26, -0.18, 0.09], [-0.66, -0.18, 0.09], [-0.70, -0.52, 0.09], [-0.32, -0.56, 0.09]], DK, Bau.METALL)
	for x in [-1.0, 1.0]:
		b.kasten(G * _an(Vector3(x * 0.145, 0.05, -0.42)), Vector3(0.03, 0.06, 0.62), licht, Bau.GLAS, 0.0, 2.6)
		b.stab(G * Vector3(x * 0.07, -0.07, -2.10), G * Vector3(x * 0.10, -0.12, -1.22), 0.032, ST, Bau.METALL, 6)
	b.dreh(G * _vorn(Vector3(0, 0.02, 0)), [[0.095, 2.20], [0.095, 2.46], [0.062, 2.52], [0.052, 4.30]], DK, Bau.METALL, 12)
	b.dreh(G * _vorn(Vector3(0, 0.02, 0)), [[0.05, 4.24], [0.10, 4.28], [0.10, 4.42], [0.07, 4.44], [0.07, 4.49], [0.10, 4.51], [0.10, 4.70], [0.045, 4.72], [0.04, 4.50]], ST, Bau.METALL, 12)
	b.kasten(G * _an(Vector3(0, 0.25, -0.28)), Vector3(0.12, 0.06, 1.16), DK, Bau.METALL)
	for z in [0.10, -0.62]: b.kasten(G * _an(Vector3(0, 0.34, z)), Vector3(0.10, 0.18, 0.12), ST, Bau.METALL)
	b.dreh(G * _vorn(Vector3(0, 0.52, 0)), [[0.01, -0.53], [0.09, -0.52], [0.135, -0.48], [0.135, -0.26], [0.085, -0.16], [0.085, 0.50], [0.175, 0.72], [0.175, 1.06], [0.145, 1.06]], DK, Bau.METALL, 16); b.dreh(G * _vorn(Vector3(0, 0.52, 0)), [[0.152, 1.052], [0.08, 1.066], [0.001, 1.07]], licht, Bau.GLAS, 16, 3.4)
	b.dreh(G * _an(Vector3(0, 0.58, -0.16)), [[0.07, 0.0], [0.07, 0.12], [0.001, 0.13]], ST, Bau.METALL, 10)
	b.stab(G * Vector3(0.12, 0.10, 0.22), G * Vector3(0.34, 0.02, 0.30), 0.03, ST, Bau.METALL, 6); b.dreh(G * _an(Vector3(0.35, 0.015, 0.30)), [[0.001, -0.06], [0.055, -0.03], [0.055, 0.03], [0.001, 0.06]], DK, Bau.METALL, 8)
	_griffstueck(G, "praezision")
# Schultergewehr der Viper; i < 0: fest im Rumpf (Bildhaltung), sonst Schulterplatz i mit eigenem Knochen
func _viper_schulter(x: float, i: int) -> void:
	var G := T(Vector3(x * 0.80, 2.50, -0.06), 15, -x * 26)
	b.dreh(T(Vector3(x * 0.70, 1.78, 0.12)), [[0.26, -0.06], [0.30, 0.04], [0.22, 0.12], [0.16, 0.30]], DK, Bau.METALL, 14); b.kolben(t * Vector3(x * 0.50, 1.55, 0.86), G * Vector3(0, -0.10, 0.80), 0.07)
	_schlauch([Vector3(x * 0.26, 1.60, 1.24), Vector3(x * 0.52, 1.96, 1.16), Vector3(x * 0.70, 2.04, 0.56)], 0.08, GU)
	if i >= 0: K("schulter%d" % i, Transform3D(Basis(), G.origin)); punkte["schulter%d" % i] = G * Vector3(0, 0, -2.0)
	b.kasten(G * _an(Vector3(0, -0.24, 0.10)), Vector3(0.24, 0.22, 0.44), ST, Bau.METALL); _vipergewehr(G)
	b.kasten(G * _an(Vector3(0, -0.52, 0.30), Basis(Vector3.RIGHT, 0.16)), Vector3(0.26, 0.36, 0.40), GRAU, Bau.METALL)
# Zwillingsturm der Aegis ueber der Schulter: vier Laeufe, je zwei uebereinander; i wie oben
func _aegis_schulter(x: float, i: int) -> void:
	var Q := T(Vector3(x * 1.52, 2.36, 0.02)); b.stab(t * Vector3(x * 1.02, 1.76, 0.10), Q * Vector3(0, -0.30, 0), 0.13, DK, Bau.METALL, 9)
	if i >= 0: K("schulter%d" % i, Transform3D(Basis(), Q.origin)); punkte["schulter%d" % i] = Q * Vector3(0, 0, -1.6)
	b.dreh(Q, [[0.30, -0.36], [0.34, -0.28], [0.24, -0.18], [0.24, -0.06]], DK, Bau.METALL, 16); _ring(Q, 0.33, -0.28, 0.04, ST, Bau.METALL)
	_zwillingsturm(Q, x)
func _vipergewehr(G: Transform3D) -> void:      # Viper: schweres Gewehr, zwei Rohre uebereinander, Leuchtstreifen im Gehaeuse und zwischen den Rohren
	var V := G * _vorn(); var OR := Color(1.0, 0.42, 0.06)
	b.facett(V, [[-1.30, Bau.acht(0.16, 0.22, 0.05)], [-1.16, Bau.acht(0.24, 0.32, 0.07)], [-0.62, Bau.acht(0.25, 0.30, 0.07)], [-0.50, Bau.acht(0.20, 0.24, 0.05)]], f2)
	b.facett(V, [[-0.56, Bau.acht(0.24, 0.30, 0.07)], [-0.40, Bau.acht(0.33, 0.40, 0.10)], [0.62, Bau.acht(0.33, 0.40, 0.10)], [0.86, Bau.acht(0.27, 0.35, 0.08)]], GRAU, Bau.METALL)
	b.facett(V, [[0.82, Bau.acht(0.24, 0.32, 0.07)], [1.34, Bau.acht(0.21, 0.30, 0.06)], [1.44, Bau.acht(0.16, 0.24, 0.05)]], DK, Bau.METALL); b.front(G * _an(Vector3(0, 0.42, -0.10), Basis(Vector3.RIGHT, -PI / 2)), [[-0.24, -0.40, 0.05, 0], [0.24, -0.40, 0.05, 0], [0.18, 0.56, 0.05, 0], [-0.18, 0.56, 0.05, 0]], f1)
	for x in [-1.0, 1.0]:
		b.front(G * _an(Vector3(x * 0.34, 0.10, -0.12), Basis(Vector3.UP, -x * PI / 2)), [[-0.50, 0.17, 0.04, 0], [0.36, 0.17, 0.04, 0], [0.46, 0.02, 0.04, 0], [0.30, -0.14, 0.04, 0], [-0.40, -0.14, 0.04, 0], [-0.50, -0.02, 0.04, 0]], f1, -x)
		b.kasten(G * _an(Vector3(x * 0.375, 0.12, -0.42)), Vector3(0.04, 0.12, 0.30), OR, Bau.GLAS, 0.0, 3.0); b.kasten(G * _an(Vector3(x * 0.375, 0.12, 0.02)), Vector3(0.04, 0.06, 0.34), OR, Bau.GLAS, 0.0, 3.0); _gitter(G * _an(Vector3(x * 0.335, -0.22, -0.30), Basis(Vector3.UP, -x * PI / 2)), 0.52, 0.16, 2)
		for q in 5: b.kasten(G * _an(Vector3(x * 0.075, 0.0, -1.62 - q * 0.36)), Vector3(0.05, 0.07, 0.20), OR, Bau.GLAS, 0.0, 2.4)
	for y in [-0.17, 0.17]: _lauf(V * _an(Vector3(0, 0, y)), 0.105, 1.20, 3.85)
	b.kasten(G * _an(Vector3(0, 0, -2.30)), Vector3(0.10, 0.16, 1.90), DK, Bau.METALL)
	for q in [1.62, 2.34, 3.04]: b.facett(V, [[q - 0.06, Bau.acht(0.17, 0.33, 0.07)], [q + 0.06, Bau.acht(0.17, 0.33, 0.07)]], GRAU, Bau.METALL)
	b.dreh(V * _an(Vector3(0, 0, 0.62)), [[0.10, -0.44], [0.13, -0.36], [0.10, -0.12], [0.10, 0.22], [0.15, 0.42], [0.15, 0.56], [0.12, 0.56]], DK, Bau.METALL, 14); b.dreh(V * _an(Vector3(0, 0, 0.62)), [[0.125, 0.50], [0.001, 0.54]], licht, Bau.GLAS, 12, 3.0)
	for q in [-0.18, 0.12]: b.kasten(G * _an(Vector3(0, 0.50, -q)), Vector3(0.10, 0.16, 0.10), ST, Bau.METALL)
func _zwillingsturm(Q: Transform3D, x: float) -> void:
	b.facett(Q * _vorn(Vector3(0, 0.18, 0)), [[-0.62, Bau.acht(0.22, 0.18, 0.07)], [-0.44, Bau.acht(0.34, 0.28, 0.10)], [0.30, Bau.acht(0.36, 0.29, 0.11)], [0.50, Bau.acht(0.26, 0.21, 0.08)]], f1); b.facett(Q * _vorn(Vector3(0, 0.18, 0)), [[-0.30, Bau.acht(0.375, 0.31, 0.12)], [0.06, Bau.acht(0.38, 0.31, 0.12)]], f2)
	b.kasten(Q * _an(Vector3(0, 0.52, 0.06)), Vector3(0.16, 0.12, 0.30), DK, Bau.METALL); b.kasten(Q * _an(Vector3(0, 0.52, -0.105)), Vector3(0.10, 0.07, 0.04), licht, Bau.GLAS, 0.0, 4.0); b.kasten(Q * _an(Vector3(x * 0.385, 0.20, 0.12)), Vector3(0.04, 0.10, 0.26), licht, Bau.GLAS, 0.0, 3.4)
	for q in [[-1, -1], [1, -1], [-1, 1], [1, 1]]: var L_ := Q * _vorn(Vector3(q[0] * 0.13, 0.18 + q[1] * 0.095, 0)); b.dreh(L_, [[0.085, 0.40], [0.085, 0.66], [0.055, 0.70], [0.055, 1.36], [0.08, 1.38], [0.08, 1.56], [0.05, 1.58], [0.04, 1.44]], GRAU, Bau.METALL, 9)
	b.dreh(Q * _vorn(Vector3(0, 0.18, 0)), [[0.10, 0.92], [0.235, 0.94], [0.235, 1.02], [0.10, 1.04]], ST, Bau.METALL, 14)
func _raketenkasten(Q: Transform3D, x: float) -> void:
	b.facett(Q * _vorn(), [[-0.86, Bau.acht(0.48, 0.48, 0.12)], [-0.70, Bau.acht(0.60, 0.60, 0.14)], [0.52, Bau.acht(0.62, 0.62, 0.14)], [0.62, Bau.acht(0.62, 0.62, 0.14)]], f1); b.facett(Q * _vorn(), [[0.60, Bau.acht(0.66, 0.66, 0.16)], [0.80, Bau.acht(0.64, 0.64, 0.16)]], f2); b.kasten(Q * _an(Vector3(0, 0, -0.80)), Vector3(1.10, 1.10, 0.05), GU, Bau.METALL, 0.0)
	for i in 9: var V := Q * _vorn(Vector3((i % 3 - 1) * 0.36, (i / 3 - 1) * 0.36, 0)); b.dreh(V, [[0.15, 0.76], [0.165, 0.90], [0.135, 0.90], [0.125, 0.80]], ST, Bau.METALL, 12); b.dreh(V, [[0.12, 0.80], [0.09, 0.86], [0.001, 0.98]], Color(0.90, 0.20, 0.05), Bau.GLAS, 10, 1.0)
	b.kasten(Q * _an(Vector3(0, 0.66, 0.08)), Vector3(0.70, 0.08, 0.80), f2); _warn(Q * _an(Vector3(x * 0.625, 0.30, -0.14), Basis(Vector3.UP, -x * PI / 2)), 0.80, 0.16); _gitter(Q * _an(Vector3(x * 0.62, -0.18, 0.16), Basis(Vector3.UP, -x * PI / 2)), 0.60, 0.34, 4); _gitter(Q * _an(Vector3(0, 0, 0.88), Basis(Vector3.UP, PI)), 0.60, 0.60, 5)
func _artillerie(F: Transform3D, x: float, s: float) -> void:
	var V := F * _vorn()
	b.facett(V, [[-0.96 * s, Bau.acht(0.20 * s, 0.22 * s, 0.07 * s)], [-0.80 * s, Bau.acht(0.32 * s, 0.36 * s, 0.11 * s)], [0.40 * s, Bau.acht(0.34 * s, 0.38 * s, 0.12 * s)], [0.62 * s, Bau.acht(0.24 * s, 0.26 * s, 0.08 * s)]], GRAU, Bau.METALL); b.facett(V, [[-0.52 * s, Bau.acht(0.36 * s, 0.40 * s, 0.13 * s)], [0.16 * s, Bau.acht(0.37 * s, 0.41 * s, 0.13 * s)]], f1); b.kasten(F * _an(Vector3(0, 0.42 * s, 0.18 * s)), Vector3(0.36, 0.06, 0.40) * s, f2)
	_lauf(V, 0.155 * s, 0.56 * s, 4.05 * s)
	for q in [-0.20, 0.20]: b.kolben(F * Vector3(q * s, 0.30 * s, -0.40 * s), F * Vector3(q * s, 0.24 * s, -1.42 * s), 0.075 * s)
	b.dreh(V * _an(Vector3(-x * 0.40 * s, 0, 0.30 * s)), [[0.07 * s, -0.10 * s], [0.09 * s, 0.0], [0.09 * s, 0.34 * s], [0.07 * s, 0.36 * s]], DK, Bau.METALL, 12); b.dreh(V * _an(Vector3(-x * 0.40 * s, 0, 0.30 * s)), [[0.075 * s, 0.35 * s], [0.001, 0.38 * s]], licht, Bau.GLAS, 10, 4.0)
	b.kasten(F * _an(Vector3(x * 0.62 * s, 0.02 * s, 0.10 * s)), Vector3(0.44, 0.66, 0.94) * s, f1); b.kasten(F * _an(Vector3(x * 0.62 * s, 0.36 * s, 0.10 * s)), Vector3(0.34, 0.05, 0.70) * s, f2); _gitter(F * _an(Vector3(x * 0.845 * s, 0.0, 0.14 * s), Basis(Vector3.UP, -x * PI / 2)), 0.62 * s, 0.30 * s, 3); _warn(F * _an(Vector3(x * 0.62 * s, -0.10 * s, -0.375 * s)), 0.34 * s, 0.14 * s)
	b.zug(F, [[Vector3(x * 0.44 * s, 0.20 * s, 0.40 * s), 0.09 * s, 0.05 * s], [Vector3(x * 0.40 * s, 0.50 * s, 0.50 * s), 0.09 * s, 0.05 * s], [Vector3(x * 0.16 * s, 0.44 * s, 0.56 * s), 0.09 * s, 0.05 * s]], Vector3.BACK, Color(0.70, 0.42, 0.10), Bau.METALL, 6, 3.0)

# ================================================================ Schultern
func _schulter(S: Transform3D, x: float, s: float) -> void:
	match ra:
		"scout":      # Gelenkkasten mit hohem Leitfluegel
			b.facett(S * _an(Vector3(x * 0.06 * s, 0.02 * s, 0)), [[-0.24 * s, Bau.acht(0.24 * s, 0.30 * s, 0.08 * s)], [0.10 * s, Bau.acht(0.30 * s, 0.40 * s, 0.10 * s)], [0.28 * s, Bau.acht(0.20 * s, 0.30 * s, 0.07 * s)]], f1); b.riss(S * _an(Vector3(x * 0.20 * s, 0.10 * s, 0), Basis(Vector3.BACK, -x * 0.12)), [[-0.26 * s, 0.06 * s, 0.07 * s], [0.30 * s, 0.06 * s, 0.08 * s], [0.46 * s, 0.70 * s, 0.06 * s], [0.58 * s, 1.62 * s, 0.03 * s], [0.34 * s, 1.60 * s, 0.03 * s], [0.02 * s, 0.70 * s, 0.05 * s]], f1)
			b.riss(S * _an(Vector3(x * 0.20 * s, 0.10 * s, 0), Basis(Vector3.BACK, -x * 0.12)), [[0.14 * s, 0.50 * s, 0.085 * s], [0.26 * s, 0.50 * s, 0.085 * s], [0.46 * s, 1.30 * s, 0.05 * s], [0.38 * s, 1.30 * s, 0.05 * s]], f2); b.kasten(S * _an(Vector3(x * 0.10 * s, 0.04 * s, -0.39 * s)), Vector3(0.24, 0.08, 0.05) * s, licht, Bau.GLAS, 0.0, 3.4)
		"titan":      # Schulterblock, davor gestaffelte Schwerter nach aussen oben und unten
			var A := S * _an(Vector3(x * 0.24 * s, 0.06 * s, 0), Basis(Vector3.BACK, -x * 0.14)) * _gr(1.22); b.facett(A, [[-0.46 * s, Bau.acht(0.28 * s, 0.34 * s, 0.10 * s)], [-0.10 * s, Bau.acht(0.46 * s, 0.54 * s, 0.15 * s)], [0.26 * s, Bau.acht(0.42 * s, 0.50 * s, 0.14 * s)], [0.44 * s, Bau.acht(0.24 * s, 0.30 * s, 0.08 * s)]], f1)
			b.front(A * _an(Vector3(0, 0.0, -0.52 * s)), [[-0.32 * s, 0.26 * s, 0.05 * s, 0.05 * s], [0.34 * s, 0.30 * s, 0.05 * s, 0.05 * s], [0.46 * s, -0.06 * s, 0.05 * s, 0], [0.16 * s, -0.40 * s, 0.05 * s, 0.03 * s], [-0.28 * s, -0.26 * s, 0.05 * s, 0]], f1, x)
			for q in [[0.30, 0.46, -0.20, 1.30, 0.70, 0.26], [0.34, 0.44, 0.18, 1.12, 0.98, 0.30]]: b.front(A * _an(Vector3(x * 0.30 * s, 0.10 * s, q[2] * s)), [[-0.10 * s, 0.10 * s, 0.10 * s, 0], [0.10 * s, 0.36 * s, 0.09 * s, 0], [0.44 * s, 0.46 * s, 0.07 * s, 0], [(q[3] - 0.30) * s, q[4] * s, 0.012 * s, 0.10 * s], [0.52 * s, 0.04 * s, 0.08 * s, 0]], f1, x)
			for q in [[-0.24, 1.0, -0.98], [0.14, 0.84, -1.30]]: b.front(A * _an(Vector3(x * 0.34 * s, 0.06 * s, q[0] * s)), [[-0.04 * s, 0.10 * s, 0.12 * s, 0], [0.40 * s, 0.24 * s, 0.10 * s, 0], [0.70 * s, -0.10 * s, 0.09 * s, 0], [0.78 * s, -0.50 * s, 0.07 * s, 0.02 * s], [(q[1] - 0.30) * s, q[2] * s, 0.012 * s, 0.04 * s], [0.26 * s, -0.40 * s, 0.08 * s, 0]], f1, x)
			b.front(A * _an(Vector3(x * 0.56 * s, 0.0, -0.36 * s)), [[-0.06 * s, 0.16 * s, 0.03 * s, 0], [0.12 * s, 0.14 * s, 0.03 * s, 0], [0.24 * s, -0.40 * s, 0.03 * s, 0], [0.10 * s, -0.34 * s, 0.03 * s, 0]], GRAU, x, Bau.METALL)
		"phantom":      # zwei uebereinander liegende Klingenblaetter
			b.front(S, [[-0.26 * s, 0.24 * s, 0.30 * s, 0], [0.16 * s, 0.36 * s, 0.34 * s, 0], [0.72 * s, 0.24 * s, 0.10 * s, 0.10 * s], [0.62 * s, -0.10 * s, 0.24 * s, 0.03 * s], [0.40 * s, -0.42 * s, 0.14 * s, 0], [0.26 * s, 0.02 * s, 0.30 * s, 0]], f1, x); b.front(S, [[0.10 * s, 0.33 * s, 0.10 * s, 0], [0.30 * s, 0.40 * s, 0.08 * s, 0.02 * s], [0.98 * s, 0.52 * s, 0.015 * s, 0.26 * s], [0.60 * s, 0.24 * s, 0.10 * s, 0.05 * s]], f2, x)
		"viper":      # breite Panzerschale, darunter eine zweite Lage
			var A := S * _an(Vector3(x * 0.24 * s, 0.06 * s, 0), Basis(Vector3.BACK, -x * 0.20)); b.facett(A, [[-0.36 * s, Bau.acht(0.36 * s, 0.42 * s, 0.12 * s)], [0.02 * s, Bau.acht(0.48 * s, 0.56 * s, 0.17 * s)], [0.28 * s, Bau.acht(0.42 * s, 0.50 * s, 0.16 * s)], [0.42 * s, Bau.acht(0.24 * s, 0.30 * s, 0.09 * s)]], f1)
			b.facett(A * _an(Vector3(x * 0.10 * s, 0, 0)), [[-0.74 * s, Bau.acht(0.26 * s, 0.30 * s, 0.10 * s)], [-0.40 * s, Bau.acht(0.35 * s, 0.40 * s, 0.12 * s)]], f2)
			b.front(A * _an(Vector3(x * 0.50 * s, -0.02 * s, 0), Basis(Vector3.UP, -x * PI / 2)), [[-0.34 * s, 0.18 * s, 0.05 * s, 0], [0.34 * s, 0.18 * s, 0.05 * s, 0], [0.38 * s, -0.14 * s, 0.05 * s, 0], [0.18 * s, -0.50 * s, 0.04 * s, 0], [-0.18 * s, -0.50 * s, 0.04 * s, 0], [-0.38 * s, -0.14 * s, 0.05 * s, 0]], f1); _schrauben(A * _an(Vector3(x * 0.56 * s, 0.0, 0), Basis(Vector3.UP, -x * PI / 2)), 0.46 * s, 0.20 * s, 0.04)
			b.front(A * _an(Vector3(0, -0.02 * s, -0.56 * s)), [[-0.24 * s, 0.18 * s, 0.04 * s, 0], [0.28 * s, 0.18 * s, 0.04 * s, 0], [0.24 * s, -0.24 * s, 0.04 * s, 0], [-0.16 * s, -0.24 * s, 0.04 * s, 0]], f2, x)
		"specter":
			for q in 2: b.facett(S * _an(Vector3(x * (0.14 + q * 0.08) * s, (0.04 - q * 0.36) * s, 0), Basis(Vector3.BACK, -x * (0.10 - q * 0.22))), [[-0.24 * s, [[0.24 * s, -0.40 * s], [0.38 * s, -0.20 * s], [0.38 * s, 0.22 * s], [0.24 * s, 0.38 * s]]], [0.14 * s, [[0.20 * s, -0.38 * s], [0.36 * s, -0.18 * s], [0.36 * s, 0.20 * s], [0.20 * s, 0.36 * s]]], [0.30 * s, [[0.08 * s, -0.22 * s], [0.20 * s, -0.10 * s], [0.20 * s, 0.12 * s], [0.08 * s, 0.22 * s]]]], f1 if q == 0 else f2)
			b.kasten(S * _an(Vector3(x * 0.50 * s, 0.02 * s, 0), Basis(Vector3.BACK, -x * 0.10)), Vector3(0.06, 0.08, 0.34) * s, licht, Bau.GLAS, 0.0, 3.6)
		"crusher", "atlas", "bastion":
			var w := 1.0 if ra != "bastion" else 0.84; var A := S * _an(Vector3(x * 0.20 * s, 0.04 * s, 0), Basis(Vector3.BACK, -x * 0.12))
			b.facett(A, [[-0.52 * s * w, Bau.acht(0.42 * s * w, 0.50 * s * w, 0.14 * s)], [-0.16 * s, Bau.acht(0.56 * s * w, 0.66 * s * w, 0.18 * s)], [0.32 * s * w, Bau.acht(0.52 * s * w, 0.62 * s * w, 0.18 * s)], [0.50 * s * w, Bau.acht(0.34 * s * w, 0.42 * s * w, 0.12 * s)]], f1)
			b.front(A * _an(Vector3(0, 0.02 * s, -0.65 * s * w)), [[-0.30 * s, 0.22 * s, 0.05 * s, 0], [0.30 * s, 0.22 * s, 0.05 * s, 0], [0.34 * s, -0.14 * s, 0.05 * s, 0], [0.20 * s, -0.32 * s, 0.05 * s, 0.04 * s], [-0.20 * s, -0.32 * s, 0.05 * s, 0.04 * s], [-0.34 * s, -0.14 * s, 0.05 * s, 0]], f2, 1.0); _schrauben(A * _an(Vector3(0, 0.04 * s, -0.71 * s * w)), 0.42 * s, 0.24 * s, 0.045)
			_warn(A * _an(Vector3(x * 0.555 * s * w, 0.06 * s, 0), Basis(Vector3.UP, -x * PI / 2)), 0.62 * s, 0.18 * s)
			if ra == "crusher": _buegel(A * _an(Vector3(0, 0.44 * s, -0.24 * s)), 0.30 * s, 0.34 * s, 0.045 * s, GRAU); _buegel(A * _an(Vector3(0, 0.44 * s, 0.24 * s)), 0.30 * s, 0.34 * s, 0.045 * s, GRAU); b.stab(A * Vector3(-0.22 * s, 0.78 * s, -0.24 * s), A * Vector3(-0.22 * s, 0.78 * s, 0.24 * s), 0.04 * s, GRAU, Bau.LACK, 7); b.stab(A * Vector3(0.22 * s, 0.78 * s, -0.24 * s), A * Vector3(0.22 * s, 0.78 * s, 0.24 * s), 0.04 * s, GRAU, Bau.LACK, 7)
		"aegis":
			var A := S * _an(Vector3(x * 0.20 * s, 0.0, 0), Basis(Vector3.BACK, -x * 0.20)); b.facett(A, [[-0.54 * s, Bau.acht(0.32 * s, 0.38 * s, 0.12 * s)], [-0.14 * s, Bau.acht(0.50 * s, 0.56 * s, 0.17 * s)], [0.20 * s, Bau.acht(0.48 * s, 0.52 * s, 0.17 * s)], [0.40 * s, Bau.acht(0.30 * s, 0.34 * s, 0.11 * s)]], f2)
			b.front(A * _an(Vector3(0, 0, -0.55 * s)), [[-0.26 * s, 0.24 * s, 0.06 * s, 0.03 * s], [0.26 * s, 0.24 * s, 0.06 * s, 0.03 * s], [0.36 * s, -0.06 * s, 0.06 * s, 0], [0.16 * s, -0.40 * s, 0.06 * s, 0.04 * s], [-0.16 * s, -0.40 * s, 0.06 * s, 0.04 * s], [-0.36 * s, -0.06 * s, 0.06 * s, 0]], f1); _leuchte(A * _an(Vector3(x * 0.50 * s, 0.02 * s, 0), Basis(Vector3.UP, -x * PI / 2)), 0.34 * s, 0.12 * s)

# ================================================================ Beine
const MASS := {"ritter": [0.60, 0.58, 0.56, 0.04, 0.535], "klingenlauf": [0.52, 0.52, 0.30, 0.16, 0.545], "stelze": [0.54, 0.46, 0.18, 0.04, 0.535], "stempel": [0.60, 0.56, 0.36, 0.06, 0.54], "bunker": [0.64, 0.52, 0.22, 0.0, 0.525]}      # Hueftweite, Knoechelhoehe, Spreizung, Versatz nach hinten, Gliedlaenge
func _zweibein(hy: float, s: float, r: float, o: Dictionary) -> void:
	stil = {"spinne": "stempel", "dreirad": "stelze"}.get(stil, stil)      # Spider und Specter auf zwei Beinen
	if not MASS.has(stil): super(hy, s, r, o); return
	var M: Array = MASS[stil]; b.facett(T(Vector3(0, hy, 0)), [[-0.58 * s, Bau.acht(0.24 * r, 0.24 * r, 0.06)], [-0.34 * s, Bau.acht(0.42 * r, 0.40 * r, 0.12)], [-0.02, Bau.acht(0.50 * r, 0.46 * r, 0.14)]], DK, Bau.METALL); var g := T(Vector3(0, hy, -0.46 * r))
	match stil:
		"ritter":      # Lendenschutz und lange Schuerzenplatten rundum
			b.front(g, [[-0.20 * s, 0.06, 0.07, 0], [0.20 * s, 0.06, 0.07, 0], [0.26 * s, -0.20 * s, 0.07, -0.06], [0.14 * s, -0.86 * s, 0.05, 0.04], [-0.14 * s, -0.86 * s, 0.05, 0.04], [-0.26 * s, -0.20 * s, 0.07, -0.06]], f1); _leuchte(g * _an(Vector3(0, -0.10 * s, -0.13)), 0.16 * s, 0.05 * s)
			for x in [-1.0, 1.0]:
				b.front(T(Vector3(x * 0.52 * r, hy - 0.02, -0.56 * r), 14, -x * 16, x * 7), [[-0.22 * s, 0.02 * s, 0.06, 0], [0.24 * s, 0.06 * s, 0.06, 0], [0.34 * s, -0.86 * s, 0.05, 0], [0.16 * s, -1.22 * s, 0.03, 0.02], [-0.18 * s, -0.92 * s, 0.05, 0]], f1, x)
				b.front(T(Vector3(x * 0.92 * r, hy, 0.04), 0, -x * 90) * _an(O, Basis(Vector3.RIGHT, 0.22)), [[-0.40 * s, 0.06 * s, 0.06, 0], [0.40 * s, 0.06 * s, 0.06, 0], [0.42 * s, -0.80 * s, 0.05, 0], [0.10 * s, -1.30 * s, 0.02, 0.02], [-0.32 * s, -0.84 * s, 0.05, 0]], f1, x); b.front(T(Vector3(x * 0.48 * r, hy - 0.02, 0.52 * r), -14, 180 + x * 14, -x * 6), [[-0.24 * s, 0.02 * s, 0.05, 0], [0.24 * s, 0.02 * s, 0.05, 0], [0.26 * s, -1.0 * s, 0.03, 0], [0.0, -1.30 * s, 0.02, 0], [-0.24 * s, -0.86 * s, 0.05, 0]], GRAU, 1.0, Bau.METALL)
				b.dreh(T(Vector3(x * 0.72 * r, hy + 0.02, -0.40 * r)) * _vorn(), [[0.10 * s, 0.0], [0.13 * s, 0.05 * s], [0.13 * s, 0.14 * s], [0.001, 0.18 * s]], GRAU, Bau.METALL, 12)
		"klingenlauf":
			b.front(g, [[-0.22 * s, 0.02, 0.05, 0], [0.22 * s, 0.02, 0.05, 0], [0.28 * s, -0.30 * s, 0.05, -0.05], [0.0, -1.00 * s, 0.02, 0.05], [-0.28 * s, -0.30 * s, 0.05, -0.05]], f1); b.front(g * _an(Vector3(0, 0, -0.09)), [[0.0, -0.14 * s, 0.03, 0], [0.08 * s, -0.26 * s, 0.03, 0], [0.0, -0.62 * s, 0.02, 0.06], [-0.08 * s, -0.26 * s, 0.03, 0]], f2)
			for x in [-1.0, 1.0]: b.riss(T(Vector3(x * 0.84 * r, hy + 0.04, 0.06), 0, 0, x * 20), [[-0.30 * s, 0.06 * s, 0.05], [0.30 * s, 0.10 * s, 0.05], [0.62 * s, -1.20 * s, 0.012], [0.08 * s, -0.70 * s, 0.035]], f1); b.riss(T(Vector3(x * 0.38 * r, hy, 0.40 * r), 0, x * 24, x * 6), [[-0.10 * s, 0.0, 0.05], [0.16 * s, 0.0, 0.05], [0.44 * s, -1.05 * s, 0.012], [0.10 * s, -0.72 * s, 0.03]], f1)
		"stelze":
			b.front(g, [[-0.26 * s, 0.02, 0.06, 0], [0.26 * s, 0.02, 0.06, 0], [0.22 * s, -0.42 * s, 0.06, -0.04], [0.10 * s, -0.66 * s, 0.05, 0.03], [-0.10 * s, -0.66 * s, 0.05, 0.03], [-0.22 * s, -0.42 * s, 0.06, -0.04]], f1); _leuchte(g * _an(Vector3(0, -0.24 * s, -0.09)), 0.16 * s, 0.06 * s)
			for x in [-1.0, 1.0]: b.kasten(T(Vector3(x * 0.90 * r, hy - 0.20 * s, 0.04)), Vector3(0.22 * s, 0.62 * s, 0.52 * s), f2); b.kasten(T(Vector3(x * 0.90 * r + x * 0.12 * s, hy - 0.10 * s, 0.04)), Vector3(0.05 * s, 0.24 * s, 0.42 * s), f1)
		_:
			b.front(g, [[-0.34 * s, 0.02, 0.09, 0], [0.34 * s, 0.02, 0.09, 0], [0.40 * s, -0.26 * s, 0.09, -0.06], [0.18 * s, -0.74 * s, 0.07, 0.04], [-0.18 * s, -0.74 * s, 0.07, 0.04], [-0.40 * s, -0.26 * s, 0.09, -0.06]], f1 if stil == "bunker" else f2); _leuchte(g * _an(Vector3(0, -0.22 * s, -0.15)), 0.26 * s, 0.08 * s)
			for x in [-1.0, 1.0]: b.front(T(Vector3(x * 0.98 * r + x * 0.12 * s, hy - 0.10 * s, 0), 0, x * 90, x * 0) * _an(O, Basis(Vector3.RIGHT, 0.16)), [[-0.42 * s, 0.10 * s, 0.05 * s, 0], [0.42 * s, 0.10 * s, 0.05 * s, 0], [0.46 * s, -0.44 * s, 0.05 * s, 0], [0.30 * s, -0.60 * s, 0.05 * s, 0], [-0.30 * s, -0.60 * s, 0.05 * s, 0], [-0.46 * s, -0.44 * s, 0.05 * s, 0]], f1)
	masse.fy = M[1] * s; masse.haft = []; masse.heim = []; masse.kipp = 1.0
	for i in 2:
		var x := -1.0 if i == 0 else 1.0; var h := Vector3(x * (M[0] * r + 0.10 * s), hy - 0.24 * s, 0.0); var a := Vector3(x * (M[0] * r + (0.10 + M[2]) * s), masse.fy, M[3] * s); var l: float = h.distance_to(a) * M[4]
		masse.l = l; masse.haft.append(h - Vector3(0, hy, 0)); masse.heim.append(a); _bein(i, h, knie(h, a, l, l, Vector3(0, 0, -1)), a, s, x); K("fuss%d" % i, Transform3D(Basis(), a)); _fuss(a, s, 0.0)
func _bein(i: int, h: Vector3, k: Vector3, a: Vector3, s: float, x: float) -> void:      # wie im Grundbau, aber die Hydraulik endet am Schenkel
	if not MASS.has(stil): super(i, h, k, a, s, x); return
	var o := t * Bau.zw(k, h); o.origin = t * h; var un := t * Bau.zw(a, k); un.origin = t * k; var lo := h.distance_to(k); var lu := a.distance_to(k); var d: float = {"klingenlauf": 0.80, "stelze": 0.92}.get(stil, 1.0) * s
	var ko := K("ober%d" % i, o); _ober(o, lo, s, x); _gelenk(h, 0.38 * d, 0.74 * d); var ku := K("unter%d" % i, un); _unter(un, lu, s, x); _gelenk(k, 0.28 * d, 0.70 * d); _gelenk(a, 0.20 * d, 0.52 * d, Vector3.RIGHT, false)
	b.knochen(ko)
	for q in [-0.14, 0.14]: b.kolben(o * Vector3(q * d, -lo * 0.50, 0.30 * d), un * Vector3(q * d, -lu * 0.28, 0.32 * d), 0.07 * d, ku)
	b.knochen(nr["unten"]); b.kolben(t * (h + Vector3(-x * 0.42 * d, 0.16 * s, -0.36 * d)), o * Vector3(-x * 0.10 * d, -lo * 0.38, -0.30 * d), 0.065 * d, ko); b.knochen(ko)
	b.zug(o, [[Vector3(-x * 0.26 * d, 0.06 * s, 0.22 * d), 0.035 * s, 0.035 * s], [Vector3(-x * 0.46 * d, -lo * 0.45, 0.30 * d), 0.035 * s, 0.035 * s], [Vector3(-x * 0.20 * d, -lo * 0.96, 0.26 * d), 0.035 * s, 0.035 * s]], Vector3.RIGHT, GU, Bau.GUMMI, 6, 2.0)
func _kern(G: Transform3D, l: float, w: float) -> void: b.facett(G, [[0.08 * w, _okt(0.90 * w, w)], [-l * 0.5, _okt(w, 1.15 * w)], [-l, _okt(0.80 * w, 0.90 * w)]], DK, Bau.METALL)
func _ober(G: Transform3D, l: float, s: float, x: float) -> void:
	match stil:
		"ritter":
			_kern(G, l, 0.23 * s); b.facett(G, [[-0.10 * s, Bau.acht(0.30 * s, 0.34 * s, 0.10 * s)], [-l * 0.40, Bau.acht(0.33 * s, 0.38 * s, 0.11 * s)], [-l * 0.62, Bau.acht(0.27 * s, 0.30 * s, 0.09 * s)]], GRAU, Bau.METALL)
			b.facett(G * _an(Vector3(0, 0, -0.04 * s)), [[-l * 0.36, [[0.12 * s, -0.44 * s], [0.30 * s, -0.34 * s], [0.38 * s, 0.06 * s]]], [-l * 0.60, [[0.16 * s, -0.52 * s], [0.38 * s, -0.36 * s], [0.42 * s, 0.10 * s]]], [-l * 0.92, [[0.08 * s, -0.42 * s], [0.28 * s, -0.30 * s], [0.32 * s, 0.06 * s]]]], f1); b.kolben(G * Vector3(x * 0.34 * s, -l * 0.10, 0.18 * s), G * Vector3(x * 0.30 * s, -l * 0.95, 0.12 * s), 0.07 * s)
		"klingenlauf":      # Oberschenkel: breite Schale, davor eine spitze Platte, aussen eine Klinge
			_kern(G, l, 0.19 * s); b.facett(G, [[0.02 * s, [[0, -0.30 * s], [0.25 * s, -0.18 * s], [0.28 * s, 0.20 * s], [0.14 * s, 0.30 * s]]], [-l * 0.26, [[0, -0.48 * s], [0.38 * s, -0.22 * s], [0.40 * s, 0.22 * s], [0.18 * s, 0.38 * s]]], [-l * 0.62, [[0, -0.40 * s], [0.30 * s, -0.18 * s], [0.32 * s, 0.18 * s], [0.15 * s, 0.30 * s]]], [-l * 0.80, [[0, -0.26 * s], [0.20 * s, -0.13 * s], [0.21 * s, 0.14 * s], [0.10 * s, 0.20 * s]]]], f1)
			for q in [-1.0, 1.0]: b.front(G * _an(Vector3(q * 0.17 * s, -l * 0.34, -0.40 * s), Basis(Vector3.UP, -q * 0.62)), [[-0.15 * s, 0.32 * s, 0.05 * s, 0], [0.18 * s, 0.38 * s, 0.05 * s, 0], [0.22 * s, 0.0, 0.05 * s, 0], [0.0, -0.52 * s, 0.03 * s, 0], [-0.16 * s, -0.40 * s, 0.05 * s, 0]], f1, q)
			b.front(G * _an(Vector3(0, -l * 0.10, -0.47 * s), Basis(Vector3.RIGHT, 0.10)), [[-0.10 * s, 0.14 * s, 0.04 * s, 0], [0.10 * s, 0.14 * s, 0.04 * s, 0], [0.06 * s, -0.16 * s, 0.04 * s, 0], [0.0, -0.30 * s, 0.02 * s, 0], [-0.06 * s, -0.16 * s, 0.04 * s, 0]], f2)
			b.riss(G * _an(Vector3(x * 0.42 * s, 0, 0)), [[-0.18 * s, 0.02 * s, 0.05 * s], [0.24 * s, 0.06 * s, 0.05 * s], [0.30 * s, -l * 0.34, 0.05 * s], [0.42 * s, -l * 0.80, 0.012 * s], [-0.04 * s, -l * 0.50, 0.05 * s]], f1); b.riss(G * _an(Vector3(x * 0.46 * s, 0, 0)), [[-0.02 * s, -l * 0.08, 0.03 * s], [0.10 * s, -l * 0.08, 0.03 * s], [0.18 * s, -l * 0.46, 0.03 * s], [0.06 * s, -l * 0.38, 0.03 * s]], f2)
		"stelze":      # gegliederter Oberschenkel: lange Vorderplatte, Seitenkasten, Ring ueber dem Knie
			_kern(G, l, 0.22 * s); b.facett(G, [[0.02 * s, _okt(0.28 * s, 0.32 * s)], [-l * 0.24, _okt(0.38 * s, 0.42 * s)], [-l * 0.54, _okt(0.34 * s, 0.38 * s)], [-l * 0.62, _okt(0.27 * s, 0.30 * s)]], f1); b.facett(G, [[-l * 0.67, _okt(0.27 * s, 0.31 * s)], [-l * 0.86, _okt(0.25 * s, 0.27 * s)]], f2)
			b.front(G * _an(Vector3(0, -l * 0.32, -0.44 * s)), [[-0.20 * s, 0.38 * s, 0.06 * s, -0.04 * s], [0.20 * s, 0.38 * s, 0.06 * s, -0.04 * s], [0.26 * s, 0.04 * s, 0.06 * s, 0], [0.16 * s, -0.44 * s, 0.05 * s, -0.04 * s], [-0.16 * s, -0.44 * s, 0.05 * s, -0.04 * s], [-0.26 * s, 0.04 * s, 0.06 * s, 0]], f1); b.kasten(G * _an(Vector3(0, -l * 0.30, -0.50 * s)), Vector3(0.10, 0.34, 0.05) * s, DK, Bau.METALL)
			b.kasten(G * _an(Vector3(x * 0.40 * s, -l * 0.30, 0.02 * s)), Vector3(0.12, 0.54, 0.46) * s, f1); _gitter(G * _an(Vector3(x * 0.47 * s, -l * 0.30, 0.02 * s), Basis(Vector3.UP, -x * PI / 2)), 0.28 * s, 0.34 * s, 4)
		"stempel":
			_kern(G, l, 0.26 * s); b.facett(G, [[-0.02 * s, Bau.acht(0.38 * s, 0.42 * s, 0.13 * s)], [-l * 0.30, Bau.acht(0.48 * s, 0.52 * s, 0.16 * s)], [-l * 0.66, Bau.acht(0.42 * s, 0.46 * s, 0.14 * s)]], f1); b.front(G * _an(Vector3(0, -l * 0.34, -0.53 * s)), [[-0.24 * s, 0.24 * s, 0.05 * s, 0.02 * s], [0.24 * s, 0.24 * s, 0.05 * s, 0.02 * s], [0.28 * s, -0.14 * s, 0.05 * s, 0], [0.14 * s, -0.30 * s, 0.05 * s, 0.05 * s], [-0.14 * s, -0.30 * s, 0.05 * s, 0.05 * s], [-0.28 * s, -0.14 * s, 0.05 * s, 0]], f1); _warn(G * _an(Vector3(0, -l * 0.30, -0.585 * s)), 0.34 * s, 0.12 * s)
			for q in [-1.0, 1.0]: b.kolben(G * Vector3(q * 0.44 * s, -l * 0.22, 0.14 * s), G * Vector3(q * 0.36 * s, -l * 0.98, 0.06 * s), 0.09 * s)
		"bunker":
			_kern(G, l, 0.28 * s); b.facett(G, [[0.0, Bau.acht(0.44 * s, 0.48 * s, 0.14 * s)], [-l * 0.60, Bau.acht(0.52 * s, 0.56 * s, 0.16 * s)], [-l * 0.76, Bau.acht(0.42 * s, 0.46 * s, 0.14 * s)]], f1); b.front(G * _an(Vector3(0, -l * 0.34, -0.55 * s)), [[-0.34 * s, 0.26 * s, 0.05 * s, 0.04 * s], [0.34 * s, 0.26 * s, 0.05 * s, 0.04 * s], [0.36 * s, -0.28 * s, 0.05 * s, 0], [-0.36 * s, -0.28 * s, 0.05 * s, 0]], f2); _schrauben(G * _an(Vector3(0, -l * 0.34, -0.60 * s)), 0.50 * s, 0.36 * s, 0.045)
		"spinne":
			b.dreh(G * _an(Vector3(0, 0, 0)), [[0.20 * s, -l], [0.24 * s, -l * 0.5], [0.22 * s, 0.0]], DK, Bau.METALL, 14)
			b.facett(G, [[-l * 0.04, Bau.acht(0.30 * s, 0.30 * s, 0.10 * s)], [-l * 0.30, Bau.acht(0.38 * s, 0.38 * s, 0.12 * s)], [-l * 0.70, Bau.acht(0.34 * s, 0.34 * s, 0.11 * s)]], f1); b.front(G * _an(Vector3(0, -l * 0.40, -0.38 * s)), [[-0.22 * s, 0.24 * s, 0.05 * s, 0], [0.22 * s, 0.24 * s, 0.05 * s, 0], [0.20 * s, -0.26 * s, 0.05 * s, 0], [-0.20 * s, -0.26 * s, 0.05 * s, 0]], f2)
			for q in [-1.0, 1.0]: b.kolben(G * Vector3(q * 0.34 * s, -l * 0.05, 0.12 * s), G * Vector3(q * 0.28 * s, -l * 0.92, 0.10 * s), 0.08 * s)
		_: super(G, l, s, x)
func _unter(G: Transform3D, l: float, s: float, x: float) -> void:
	match stil:
		"ritter":      # Kniespitze, breite Schienbeinglocke, hinten Wadenfluegel
			_kern(G, l, 0.21 * s); b.facett(G, [[-0.18 * s, [[0.08 * s, -0.36 * s], [0.30 * s, -0.24 * s], [0.34 * s, 0.24 * s], [0.18 * s, 0.38 * s]]], [-l * 0.34, [[0.12 * s, -0.56 * s], [0.46 * s, -0.32 * s], [0.52 * s, 0.32 * s], [0.24 * s, 0.56 * s]]], [-l * 0.72, [[0.12 * s, -0.48 * s], [0.38 * s, -0.28 * s], [0.42 * s, 0.24 * s], [0.20 * s, 0.42 * s]]], [-l * 0.96, [[0.12 * s, -0.46 * s], [0.36 * s, -0.28 * s], [0.38 * s, 0.22 * s], [0.18 * s, 0.36 * s]]]], f1)
			b.facett(G * _an(Vector3(0, 0, -0.10 * s)), [[-0.50 * s, [[0, -0.60 * s], [0.12 * s, -0.46 * s], [0.12 * s, -0.36 * s]]], [-0.02 * s, [[0.06 * s, -0.56 * s], [0.30 * s, -0.36 * s], [0.32 * s, -0.10 * s]]], [0.34 * s, [[0.04 * s, -0.42 * s], [0.20 * s, -0.30 * s], [0.22 * s, -0.12 * s]]]], f1); b.riss(G * _an(Vector3(0, -l * 0.52, -0.02 * s)), [[-0.54 * s, 0.26 * s, 0.05 * s], [-0.60 * s, 0.0, 0.05 * s], [-0.54 * s, -0.40 * s, 0.04 * s], [-0.40 * s, 0.0, 0.05 * s]], GRAU, Bau.METALL)
			for q in [-1.0, 1.0]: b.riss(G * _an(Vector3(q * 0.44 * s, 0, 0), Basis(Vector3.UP, q * 0.24)), [[0.10 * s, -l * 0.18, 0.04 * s], [0.46 * s, -l * 0.10, 0.03 * s], [0.74 * s, -l * 0.44, 0.02 * s], [0.58 * s, -l * 0.86, 0.012 * s], [0.20 * s, -l * 0.62, 0.04 * s]], f1)
			_gitter(G * _an(Vector3(0, -l * 0.40, 0.54 * s), Basis(Vector3.UP, PI)), 0.30 * s, 0.34 * s, 4)
		"klingenlauf":      # Schienbein: hoher Kniedorn, Grat vorn, breite Wade, Klingen an Wade und Knoechel
			_kern(G, l, 0.15 * s); b.facett(G, [[-0.16 * s, [[0, -0.32 * s], [0.20 * s, -0.16 * s], [0.22 * s, 0.14 * s], [0.10 * s, 0.24 * s]]], [-l * 0.30, [[0, -0.46 * s], [0.34 * s, -0.16 * s], [0.38 * s, 0.24 * s], [0.16 * s, 0.50 * s]]], [-l * 0.58, [[0, -0.38 * s], [0.26 * s, -0.14 * s], [0.28 * s, 0.18 * s], [0.13 * s, 0.36 * s]]], [-l * 0.86, [[0, -0.28 * s], [0.18 * s, -0.12 * s], [0.19 * s, 0.13 * s], [0.09 * s, 0.22 * s]]]], f1)
			b.riss(G, [[-0.22 * s, 0.62 * s, 0.012 * s], [-0.32 * s, 0.14 * s, 0.17 * s], [-0.52 * s, -0.10 * s, 0.17 * s], [-0.52 * s, -l * 0.34, 0.09 * s], [-0.38 * s, -l * 0.68, 0.02 * s], [-0.30 * s, -0.12 * s, 0.17 * s]], f1); b.riss(G * _an(Vector3(0, 0.02 * s, -0.045 * s)), [[-0.36 * s, 0.10 * s, 0.05 * s], [-0.50 * s, -0.10 * s, 0.05 * s], [-0.50 * s, -l * 0.26, 0.04 * s], [-0.40 * s, -0.08 * s, 0.05 * s]], f2)
			for q in [-1.0, 1.0]:
				b.front(G * _an(Vector3(q * 0.33 * s, -l * 0.34, -0.02 * s), Basis(Vector3.UP, -q * 1.25)), [[-0.20 * s, 0.30 * s, 0.04 * s, 0], [0.20 * s, 0.40 * s, 0.04 * s, 0], [0.26 * s, 0.0, 0.04 * s, 0], [0.02 * s, -0.58 * s, 0.015 * s, 0], [-0.18 * s, -0.20 * s, 0.04 * s, 0]], f1, q)
				b.riss(G * _an(Vector3(q * 0.17 * s, 0, 0), Basis(Vector3.UP, q * 0.30)), [[-0.24 * s, -l * 0.98, 0.04 * s], [-0.26 * s, -l * 0.78, 0.05 * s], [0.10 * s, -l * 0.74, 0.05 * s], [0.52 * s, -l * 0.46, 0.012 * s], [0.30 * s, -l * 0.90, 0.04 * s]], f1)
			b.riss(G, [[0.38 * s, -l * 0.16, 0.05 * s], [0.50 * s, -l * 0.28, 0.05 * s], [0.96 * s, 0.14 * s, 0.01 * s], [0.62 * s, -l * 0.46, 0.04 * s], [0.34 * s, -l * 0.60, 0.04 * s]], f2)
		"stelze":      # Knieblock, breites Schienbein in zwei Lagen, Knoechelplatten
			_kern(G, l, 0.19 * s); b.facett(G, [[-0.18 * s, _okt(0.27 * s, 0.32 * s)], [-l * 0.30, _okt(0.38 * s, 0.46 * s, 0.04 * s)], [-l * 0.56, _okt(0.32 * s, 0.38 * s, 0.03 * s)], [-l * 0.64, _okt(0.25 * s, 0.30 * s, 0.02 * s)]], f1); b.facett(G, [[-l * 0.68, _okt(0.24 * s, 0.28 * s)], [-l * 0.92, _okt(0.21 * s, 0.24 * s)]], f2)
			b.facett(G * _an(Vector3(0, 0, -0.06 * s)), [[-0.42 * s, [[0.07 * s, -0.50 * s], [0.20 * s, -0.36 * s], [0.22 * s, -0.16 * s]]], [-0.02 * s, [[0.12 * s, -0.54 * s], [0.31 * s, -0.36 * s], [0.32 * s, -0.08 * s]]], [0.30 * s, [[0.08 * s, -0.46 * s], [0.22 * s, -0.32 * s], [0.24 * s, -0.12 * s]]]], f1); b.kasten(G * _an(Vector3(0, 0.02 * s, -0.60 * s)), Vector3(0.14, 0.22, 0.05) * s, f2)
			b.front(G * _an(Vector3(0, -l * 0.46, -0.42 * s), Basis(Vector3.RIGHT, -0.10)), [[-0.18 * s, 0.30 * s, 0.05 * s, 0], [0.18 * s, 0.30 * s, 0.05 * s, 0], [0.24 * s, 0.0, 0.05 * s, 0], [0.12 * s, -0.50 * s, 0.04 * s, 0], [-0.12 * s, -0.50 * s, 0.04 * s, 0], [-0.24 * s, 0.0, 0.05 * s, 0]], f1); b.kasten(G * _an(Vector3(0, -l * 0.44, -0.48 * s), Basis(Vector3.RIGHT, -0.10)), Vector3(0.07, 0.20, 0.05) * s, licht, Bau.GLAS, 0.0, 2.6)
			b.front(G * _an(Vector3(x * 0.38 * s, -l * 0.40, 0.04 * s), Basis(Vector3.UP, -x * PI / 2)), [[-0.24 * s, 0.26 * s, 0.05 * s, 0], [0.24 * s, 0.26 * s, 0.05 * s, 0], [0.20 * s, -0.34 * s, 0.05 * s, 0], [-0.20 * s, -0.34 * s, 0.05 * s, 0]], f2)
			for q in [-1.0, 1.0]: b.front(G * _an(Vector3(q * 0.24 * s, -l * 0.90, -0.04 * s), Basis(Vector3.UP, -q * PI / 2)), [[-0.18 * s, 0.22 * s, 0.04 * s, 0], [0.18 * s, 0.22 * s, 0.04 * s, 0], [0.24 * s, -0.16 * s, 0.04 * s, 0], [-0.24 * s, -0.16 * s, 0.04 * s, 0]], f1)
		"stempel":
			_kern(G, l, 0.24 * s); b.facett(G, [[-0.16 * s, Bau.acht(0.36 * s, 0.40 * s, 0.12 * s)], [-l * 0.42, Bau.acht(0.54 * s, 0.58 * s, 0.18 * s)], [-l * 0.92, Bau.acht(0.56 * s, 0.60 * s, 0.18 * s)]], f1)
			b.facett(G * _an(Vector3(0, 0, -0.06 * s)), [[-0.36 * s, [[0.14 * s, -0.54 * s], [0.34 * s, -0.36 * s], [0.36 * s, -0.10 * s]]], [0.04 * s, [[0.16 * s, -0.56 * s], [0.40 * s, -0.36 * s], [0.42 * s, -0.06 * s]]], [0.26 * s, [[0.12 * s, -0.44 * s], [0.28 * s, -0.30 * s], [0.30 * s, -0.10 * s]]]], f2); _leuchte(G * _an(Vector3(0, -0.10 * s, -0.63 * s)), 0.24 * s, 0.08 * s)
			b.front(G * _an(Vector3(0, -l * 0.62, -0.60 * s)), [[-0.26 * s, 0.20 * s, 0.05 * s, 0.03 * s], [0.26 * s, 0.20 * s, 0.05 * s, 0.03 * s], [0.34 * s, -0.24 * s, 0.05 * s, 0], [-0.34 * s, -0.24 * s, 0.05 * s, 0]], GRAU, 1.0, Bau.METALL); _warn(G * _an(Vector3(0, -l * 0.84, -0.61 * s)), 0.60 * s, 0.12 * s); b.kolben(G * Vector3(x * 0.60 * s, -l * 0.20, 0.10 * s), G * Vector3(x * 0.62 * s, -l * 0.92, 0.10 * s), 0.09 * s)
		"bunker":
			_kern(G, l, 0.26 * s); b.facett(G, [[-0.12 * s, Bau.acht(0.42 * s, 0.46 * s, 0.14 * s)], [-l * 0.30, Bau.acht(0.62 * s, 0.68 * s, 0.20 * s)], [-l * 0.74, Bau.acht(0.68 * s, 0.74 * s, 0.22 * s)], [-l * 1.0, Bau.acht(0.56 * s, 0.62 * s, 0.18 * s)]], f1)
			for q in [-1.0, 1.0]: b.front(G * _an(Vector3(q * 0.36 * s, -l * 0.54, -0.68 * s), Basis(Vector3.UP, -q * 0.30)), [[-0.24 * s, 0.30 * s, 0.05 * s, 0.03 * s], [0.24 * s, 0.30 * s, 0.05 * s, 0.03 * s], [0.26 * s, -0.36 * s, 0.05 * s, 0], [-0.26 * s, -0.36 * s, 0.05 * s, 0]], f2 if q == x else f1)
			b.front(G * _an(Vector3(0, 0.02 * s, -0.48 * s)), [[-0.32 * s, 0.20 * s, 0.08 * s, 0.04 * s], [0.32 * s, 0.20 * s, 0.08 * s, 0.04 * s], [0.36 * s, -0.22 * s, 0.08 * s, 0], [-0.36 * s, -0.22 * s, 0.08 * s, 0]], f2); _gitter(G * _an(Vector3(x * 0.68 * s, -l * 0.52, 0.04 * s), Basis(Vector3.UP, -x * PI / 2)), 0.50 * s, 0.40 * s, 4)
		"spinne":      # breiter Panzer aussen, darunter blanker Stempel
			b.dreh(G, [[0.14 * s, -l], [0.16 * s, -l * 0.6], [0.24 * s, -l * 0.5], [0.24 * s, 0.0]], DK, Bau.METALL, 14)
			b.facett(G, [[0.20 * s, [[0.16 * s, -0.36 * s], [0.30 * s, -0.20 * s], [0.30 * s, 0.10 * s], [0.18 * s, 0.24 * s]]], [-l * 0.16, [[0.20 * s, -0.52 * s], [0.42 * s, -0.24 * s], [0.42 * s, 0.14 * s], [0.22 * s, 0.32 * s]]], [-l * 0.66, [[0.18 * s, -0.48 * s], [0.36 * s, -0.22 * s], [0.36 * s, 0.12 * s], [0.20 * s, 0.28 * s]]], [-l * 0.80, [[0.12 * s, -0.36 * s], [0.26 * s, -0.18 * s], [0.26 * s, 0.10 * s], [0.14 * s, 0.22 * s]]]], f1)
			b.front(G * _an(Vector3(0, -l * 0.34, -0.51 * s)), [[-0.16 * s, 0.34 * s, 0.05 * s, 0], [0.16 * s, 0.34 * s, 0.05 * s, 0], [0.18 * s, -0.24 * s, 0.05 * s, 0], [0.0, -0.42 * s, 0.05 * s, 0], [-0.18 * s, -0.24 * s, 0.05 * s, 0]], f2); _leuchte(G * _an(Vector3(0, -l * 0.30, -0.57 * s)), 0.10 * s, 0.26 * s); _warn(G * _an(Vector3(0, -l * 0.64, -0.50 * s)), 0.30 * s, 0.10 * s)
		_: super(G, l, s, x)
func _fuss(a: Vector3, s: float, hebt := 0.0) -> void:
	var g := T(a); var u: float = -a.y
	match stil:
		"ritter":      # Panzerstiefel: rote Spitze, seitlich Stahlkloetze
			b.facett(g * _an(Vector3(0, u, 0.0)), [[0.0, Bau.acht(0.42 * s, 0.62 * s, 0.14 * s)], [0.22 * s, Bau.acht(0.40 * s, 0.58 * s, 0.13 * s)], [0.44 * s, Bau.acht(0.28 * s, 0.32 * s, 0.10 * s)]], DK, Bau.METALL)
			b.riss(g, [[0.12 * s, 0.14 * s, 0.22 * s], [-0.26 * s, 0.18 * s, 0.26 * s], [-0.60 * s, u + 0.44 * s, 0.30 * s], [-1.22 * s, u + 0.16 * s, 0.22 * s], [-1.26 * s, u, 0.22 * s], [-0.40 * s, u + 0.02 * s, 0.32 * s], [-0.10 * s, u + 0.30 * s, 0.28 * s]], f1); b.riss(g, [[0.30 * s, u + 0.44 * s, 0.22 * s], [0.70 * s, u + 0.20 * s, 0.20 * s], [0.74 * s, u, 0.20 * s], [0.20 * s, u, 0.24 * s]], f1)
			for q in [-1.0, 1.0]: b.kasten(g * _an(Vector3(q * 0.42 * s, u + 0.17 * s, -0.42 * s), Basis(Vector3.UP, -q * 0.14)), Vector3(0.24, 0.34, 0.62) * s, GRAU, Bau.METALL); b.kasten(g * _an(Vector3(q * 0.42 * s, u + 0.15 * s, 0.30 * s)), Vector3(0.22, 0.30, 0.44) * s, GRAU, Bau.METALL)
		"klingenlauf":      # Klauenfuss auf der Spitze, Sporn an der Ferse
			b.riss(g, [[0.16 * s, 0.12 * s, 0.11 * s], [-0.16 * s, 0.14 * s, 0.11 * s], [-0.46 * s, u + 0.30 * s, 0.17 * s], [-1.04 * s, u + 0.05 * s, 0.03 * s], [-1.00 * s, u, 0.03 * s], [-0.30 * s, u, 0.16 * s], [0.10 * s, -0.12 * s, 0.10 * s]], f1); b.riss(g, [[0.12 * s, 0.04 * s, 0.05 * s], [0.44 * s, u + 0.05 * s, 0.015 * s], [0.40 * s, u, 0.02 * s], [0.02 * s, -0.16 * s, 0.05 * s]], f2)
			for q in [-1.0, 1.0]: b.riss(g * Transform3D(Basis(Vector3.UP, -q * 0.34), O), [[-0.14 * s, -0.06 * s, 0.05 * s], [-0.44 * s, u + 0.20 * s, 0.07 * s], [-0.84 * s, u, 0.015 * s], [-0.30 * s, u, 0.07 * s]], f2)
		"stelze":
			for q in [-1.0, 1.0]: b.riss(g * Transform3D(Basis(Vector3.UP, -q * 0.12), Vector3(q * 0.16 * s, 0, 0)), [[0.10 * s, u + 0.24 * s, 0.13 * s], [-0.30 * s, u + 0.30 * s, 0.13 * s], [-0.86 * s, u + 0.12 * s, 0.12 * s], [-0.90 * s, u, 0.12 * s], [0.10 * s, u, 0.13 * s]], f1); b.kasten(g * Transform3D(Basis(Vector3.UP, -q * 0.12), Vector3(q * 0.16 * s, 0, 0)) * _an(Vector3(0, u + 0.05 * s, -0.40 * s)), Vector3(0.28, 0.10, 0.96) * s, GU, Bau.GUMMI)
			b.riss(g, [[0.22 * s, 0.06 * s, 0.13 * s], [-0.20 * s, 0.08 * s, 0.14 * s], [-0.36 * s, u + 0.28 * s, 0.20 * s], [0.50 * s, u, 0.10 * s], [0.54 * s, u + 0.12 * s, 0.10 * s]], f2)
		"stempel":
			b.facett(g * _an(Vector3(0, u, -0.08 * s)), [[0.0, Bau.acht(0.62 * s, 0.70 * s, 0.20 * s)], [0.16 * s, Bau.acht(0.62 * s, 0.70 * s, 0.20 * s)], [0.40 * s, Bau.acht(0.44 * s, 0.48 * s, 0.14 * s)], [0.62 * s, Bau.acht(0.30 * s, 0.32 * s, 0.10 * s)]], GRAU, Bau.METALL)
			for w in [-0.46, 0.0, 0.46, PI]: b.riss(g * Transform3D(Basis(Vector3.UP, w), Vector3(0, 0, -0.08 * s)), [[-0.40 * s, u + 0.46 * s, 0.17 * s], [-0.84 * s, u + 0.38 * s, 0.18 * s], [-1.12 * s, u + 0.14 * s, 0.17 * s], [-1.12 * s, u, 0.17 * s], [-0.40 * s, u, 0.17 * s]], f1 if absf(w) < 1.0 else f2)
		"bunker":
			b.facett(g * _an(Vector3(0, u, -0.08 * s)), [[0.0, Bau.acht(0.74 * s, 0.92 * s, 0.24 * s)], [0.18 * s, Bau.acht(0.74 * s, 0.92 * s, 0.24 * s)]], GU, Bau.GUMMI); b.facett(g * _an(Vector3(0, u, -0.08 * s)), [[0.16 * s, Bau.acht(0.68 * s, 0.84 * s, 0.22 * s)], [0.40 * s, Bau.acht(0.58 * s, 0.70 * s, 0.20 * s)], [0.56 * s, Bau.acht(0.40 * s, 0.44 * s, 0.14 * s)]], GRAU, Bau.METALL)
			for q in 3: b.kasten(g * _an(Vector3((q - 1) * 0.44 * s, u + 0.22 * s, -0.94 * s)), Vector3(0.38, 0.40, 0.30) * s, GRAU if q != 1 else f1, Bau.METALL if q != 1 else Bau.LACK)
		_: super(a, s, hebt)
func _vierbein(hy: float, s: float, r: float, o: Dictionary) -> void:      # Spider: Huefte tief am Rumpf, Knie weit draussen und hoch
	if stil != "spinne": super(hy, s, r, o); return
	b.facett(T(Vector3(0, hy, 0)), [[-0.46 * s, Bau.acht(0.40 * r, 0.44 * r, 0.12 * r)], [-0.20 * s, Bau.acht(0.86 * r, 0.90 * r, 0.26 * r)], [0.02, Bau.acht(0.80 * r, 0.84 * r, 0.24 * r)]], DK, Bau.METALL)
	masse.fy = 0.34 * s; masse.haft = []; masse.heim = []; masse.ri = []
	for i in 4:
		var x := -1.0 if i % 2 == 0 else 1.0; var z := -1.0 if i < 2 else 1.0; var ri := Vector3(x, 0, z * 0.72).normalized()
		var h := Vector3(x * 0.88 * r, hy - 0.10 * s, z * 0.74 * r); var a := h + ri * 1.95 * s; a.y = masse.fy; var k := h + ri * 1.30 * s + Vector3(0, 0.36 * s, 0); var qu := ri.cross(Vector3.UP)
		var G := t * Bau.zw(k, h, Vector3(0, 1, 0)); G.origin = t * h; var U := t * Bau.zw(a, k, ri); U.origin = t * k
		masse.haft.append(h - Vector3(0, hy, 0)); masse.heim.append(a); masse.ri.append(ri); masse.l = h.distance_to(k); masse.l2 = a.distance_to(k)
		K("ober%d" % i, G); _ober(G, masse.l, s, x); _gelenk(h, 0.42 * s, 0.70 * s, Vector3.UP); K("unter%d" % i, U); _unter(U, masse.l2, s, x); _gelenk(k, 0.38 * s, 0.86 * s, qu); K("fuss%d" % i, Transform3D(Basis(), a))
		var g := T(a) * Transform3D(Basis.looking_at(ri, Vector3.UP), O); var u: float = -a.y; b.dreh(g, [[0.001, -0.20 * s], [0.20 * s, -0.10 * s], [0.24 * s, 0.04 * s], [0.14 * s, 0.18 * s]], ST, Bau.METALL, 14)
		b.facett(g * _an(Vector3(0, u, 0)), [[0.0, Bau.acht(0.40 * s, 0.40 * s, 0.13 * s)], [0.14 * s, Bau.acht(0.40 * s, 0.40 * s, 0.13 * s)], [0.32 * s, Bau.acht(0.26 * s, 0.26 * s, 0.08 * s)]], GRAU, Bau.METALL)
		for w in [-0.6, 0.6, PI]: b.riss(g * Transform3D(Basis(Vector3.UP, w), O), [[-0.24 * s, u + 0.26 * s, 0.14 * s], [-0.56 * s, u + 0.22 * s, 0.15 * s], [-0.78 * s, u, 0.12 * s], [-0.24 * s, u, 0.14 * s]], DK, Bau.METALL)
func _raeder(hy: float, s: float, r: float, o: Dictionary) -> void:      # Specter: drei Beine, an jedem ein Rad in einer Gabel
	if stil != "dreirad": super(hy, s, r, o); return
	b.facett(T(Vector3(0, hy, 0)), [[-0.62 * s, Bau.acht(0.24 * s, 0.24 * s, 0.07 * s)], [-0.36 * s, Bau.acht(0.46 * s, 0.46 * s, 0.14 * s)], [-0.06, Bau.acht(0.40 * s, 0.40 * s, 0.12 * s)]], DK, Bau.METALL); var R_ := 0.90 * s; masse.rad = R_; masse.beinform = []      # beinform: Kapseln [a, b, Radius] fuer Treffer, die Beine stehen fest
	for q in [[-1.0, Vector3(-2.75, 0, -0.80)], [1.0, Vector3(2.75, 0, -0.80)], [0.0, Vector3(0.0, 0, 2.30)]]:
		var x: float = q[0]; var aus: Vector3 = (q[1] as Vector3).normalized(); var c: Vector3 = (q[1] as Vector3) * s + Vector3(0, R_, 0); var h := aus * 0.40 * s + Vector3(0, hy - 0.30 * s, 0); var k := h + aus * 0.98 * s + Vector3(0, -0.34 * s, 0); var a := c + Vector3(0, 0.92 * s, 0) - aus * 0.10 * s; var qu := aus.cross(Vector3.UP)
		b.knochen(nr["unten"]); masse.beinform.append_array([[h, k, 0.34 * s], [k, a, 0.34 * s], [c + Vector3(0, 0, -0.35 * R_), c + Vector3(0, 0, 0.35 * R_), 0.72 * R_]]); _gelenk(h, 0.34 * s, 0.62 * s, qu)
		var G := t * Bau.zw(k, h, Vector3.UP); G.origin = t * h; var l := h.distance_to(k); b.facett(G, [[0.06 * s, Bau.acht(0.16 * s, 0.17 * s, 0.05 * s)], [-l, Bau.acht(0.14 * s, 0.15 * s, 0.04 * s)]], DK, Bau.METALL); b.facett(G, [[-l * 0.16, Bau.acht(0.24 * s, 0.24 * s, 0.08 * s)], [-l * 0.42, Bau.acht(0.31 * s, 0.31 * s, 0.10 * s)], [-l * 0.80, Bau.acht(0.22 * s, 0.22 * s, 0.07 * s)]], f1); b.front(G * _an(Vector3(0, -l * 0.46, -0.31 * s)), [[-0.15 * s, 0.22 * s, 0.04 * s, 0], [0.15 * s, 0.22 * s, 0.04 * s, 0], [0.11 * s, -0.26 * s, 0.04 * s, 0.04 * s], [-0.11 * s, -0.26 * s, 0.04 * s, 0.04 * s]], f2)
		_gelenk(k, 0.27 * s, 0.60 * s, qu); var U := t * Bau.zw(a, k, aus); U.origin = t * k; var lu := k.distance_to(a); b.facett(U, [[0.0, Bau.acht(0.14 * s, 0.15 * s, 0.04 * s)], [-lu, Bau.acht(0.13 * s, 0.13 * s, 0.04 * s)]], DK, Bau.METALL)
		b.facett(U, [[-lu * 0.14, Bau.acht(0.20 * s, 0.22 * s, 0.07 * s)], [-lu * 0.40, Bau.acht(0.27 * s, 0.29 * s, 0.09 * s)], [-lu * 0.86, Bau.acht(0.20 * s, 0.21 * s, 0.06 * s)]], f1); b.kasten(U * _an(Vector3(0, -lu * 0.50, -0.28 * s)), Vector3(0.09, 0.34, 0.06) * s, licht, Bau.GLAS, 0.0, 3.6)
		b.kolben(G * Vector3(0, -l * 0.30, 0.30 * s), U * Vector3(0, -lu * 0.42, 0.28 * s), 0.07 * s); b.dreh(T(a), [[0.14 * s, -0.10 * s], [0.20 * s, 0.0], [0.20 * s, 0.10 * s], [0.12 * s, 0.18 * s]], ST, Bau.METALL, 14)
		# Gabel und Rad, das Rad rollt immer nach vorn
		b.kasten(T(a + Vector3(0, -0.06 * s, 0)), Vector3(0.74, 0.14, 0.26) * s, DK, Bau.METALL)
		for w in [-1.0, 1.0]: b.kolben(t * (a + Vector3(w * 0.34 * s, 0, 0)), t * (c + Vector3(w * 0.34 * s, 0, 0)), 0.085 * s); b.riss(T(a + Vector3(w * 0.42 * s, 0, 0)), [[-0.10 * s, 0.06 * s, 0.03 * s], [0.12 * s, 0.06 * s, 0.03 * s], [0.08 * s, -0.50 * s, 0.03 * s], [-0.06 * s, -0.50 * s, 0.03 * s]], f2)
		var A := T(c, 0, 0, -90); var nm: String = {-1.0: "rad0", 1.0: "rad1", 0.0: "rad2"}[x]; K(nm, Transform3D(Basis(), t * c))
		b.dreh(A, [[R_ * 0.60, -0.24 * s], [R_ * 0.90, -0.25 * s], [R_, -0.13 * s], [R_, 0.13 * s], [R_ * 0.90, 0.25 * s], [R_ * 0.60, 0.24 * s]], GU, Bau.GUMMI, 26); var alt := b.schatten; b.schatten = false
		for i in 18: b.keil(A * Transform3D(Basis(Vector3.UP, TAU * i / 18.0), O) * _an(Vector3(R_ * 0.99, 0, 0)), Vector2(0.09 * s, 0.13 * s), Vector2(0.09 * s, 0.13 * s), 0.40 * s, GU, Bau.GUMMI, Vector2.ZERO, 0.03)
		for w in [-1.0, 1.0]:
			var V := T(c) * _quer(O, w); b.dreh(V, [[R_ * 0.62, 0.14 * s], [R_ * 0.60, 0.25 * s], [R_ * 0.52, 0.25 * s], [R_ * 0.50, 0.14 * s]], licht, Bau.GLAS, 22, 2.4); b.dreh(V, [[R_ * 0.50, 0.10 * s], [R_ * 0.30, 0.16 * s], [R_ * 0.22, 0.26 * s], [0.001, 0.28 * s]], DK, Bau.METALL, 16)
			for i in 5: b.kasten(V * Transform3D(Basis(Vector3.UP, TAU * i / 5.0), O) * _an(Vector3(R_ * 0.36, 0.17 * s, 0)), Vector3(R_ * 0.34, 0.06 * s, 0.10 * s), ST, Bau.METALL, 0.0)
		b.schatten = alt; b.knochen(nr["unten"])
