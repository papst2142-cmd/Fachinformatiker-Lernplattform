# Entwuerfe zu MX-4b: sieben Chassis, drei davon in zwei Fassungen. Noch ohne Werte im Spiel, nur fuer Bilder.
# Waehlt Nico einen Entwurf, wandert seine Form nach chassis.gd und bekommt Werte und Trefferkapseln.
class_name Entwurf
extends Chassis
const ARTEN := ["ramme_a", "ramme_b", "amboss_a", "amboss_b", "hochofen_a", "hochofen_b", "funke", "zange_a", "esse", "walze"]
const EIGEN := ["stiefel", "saeule", "lamelle", "gestell", "sprung", "krebs"]      # Beinstile, die es nur hier gibt
const HELL := Color(0.72, 0.73, 0.74)
func _an(p: Vector3, b_ := Basis()) -> Transform3D: return Transform3D(b_, p)
func _vorn(p := O) -> Transform3D: return Transform3D(Basis(Vector3.RIGHT, -PI / 2), p)      # +Y zeigt nach vorn
func _quer(p: Vector3, x := 1.0) -> Transform3D: return Transform3D(Basis(Vector3.BACK, -x * PI / 2), p)      # +Y zeigt nach aussen
func _ring(g: Transform3D, r: float, h: float, dick: float, f: Color, typ := Bau.LACK, seg := 18, l := 0.0) -> void:      # Reif um Y
	b.dreh(g, [[r, h - dick], [r + dick * 0.8, h - dick * 0.7], [r + dick * 0.8, h + dick * 0.7], [r, h + dick]], f, typ, seg, l)

func _taille(hy: float, r: float) -> void:
	var g := T(Vector3(0, hy, 0))
	match ra:
		"ramme_b", "amboss_b", "hochofen_b", "walze", "zange_a": b.dreh(g, [[0.50 * r, -0.12], [0.62 * r, -0.02], [0.62 * r, 0.14], [0.52 * r, 0.24], [0.46 * r, 0.42]], DK, Bau.METALL, 18); _ring(g, 0.62 * r, 0.06, 0.06, ST, Bau.METALL)
		"funke": b.dreh(g, [[0.30 * r, -0.10], [0.46 * r, 0.02], [0.40 * r, 0.18], [0.26 * r, 0.40]], DK, Bau.METALL, 14)
		"esse": b.dreh(g, [[0.36 * r, -0.12], [0.50 * r, 0.0], [0.50 * r, 0.10], [0.24 * r, 0.20], [0.20 * r, 0.44]], DK, Bau.METALL, 16)
		"amboss_a":      # Schuerze aus Platten, haengt an der Huefte
			b.facett(g, [[-0.12, Bau.acht(0.44 * r, 0.40 * r, 0.12)], [0.06, Bau.acht(0.62 * r, 0.54 * r, 0.16)], [0.34, Bau.acht(0.40 * r, 0.36 * r, 0.10)]], DK, Bau.METALL)
			for w in [0.0, 62.0, -62.0, 118.0, -118.0, 180.0]:
				var S := g * Transform3D(Basis(Vector3.UP, deg_to_rad(w)) * Basis(Vector3.RIGHT, 0.24 if w == 0.0 or w == 180.0 else 0.42), O) * _an(Vector3(0, 0.02, -0.60 * r))
				for q in 3: b.front(S * _an(Vector3(0, -q * 0.30 * r, -0.03 * q)), [[-(0.25 + 0.035 * q) * r, 0.0, 0.045, 0], [(0.25 + 0.035 * q) * r, 0.0, 0.045, 0], [(0.285 + 0.035 * q) * r, -0.27 * r, 0.045, 0], [-(0.285 + 0.035 * q) * r, -0.27 * r, 0.045, 0]], f2 if q == 2 else f1)
		_: b.facett(g, [[-0.12, Bau.acht(0.40 * r, 0.38 * r, 0.10)], [0.04, Bau.acht(0.60 * r, 0.56 * r, 0.16)], [0.18, Bau.acht(0.54 * r, 0.50 * r, 0.14)], [0.36, Bau.acht(0.34 * r, 0.32 * r, 0.08)]], DK, Bau.METALL)

func _schlauch(P: Array, r := 0.05, f := KABEL) -> void:
	b.zug(t, P.map(func(p): return [p, r, r]), Vector3.UP, f, Bau.GUMMI, 6, 2.0)
func _schub(p: Vector3, r: float, rx: float, ry := 0.0) -> void:      # grosse Duese, +Y ist die Richtung des Strahls
	var g := T(p, rx, ry); b.dreh(g, [[r * 0.55, -r * 1.5], [r * 0.9, -r * 0.9], [r * 0.95, r * 0.1], [r * 0.72, r * 0.35], [r, r * 1.25], [r * 0.86, r * 1.25], [r * 0.7, r * 0.6]], ST, Bau.METALL, 16)
	_ring(g, r * 0.95, -r * 0.4, r * 0.16, f2); b.dreh(g, [[r * 0.80, r * 0.95], [0.01, r * 0.95]], Color(0.35, 0.72, 1.0), Bau.GLAS, 14, 3.5)

# ================================================================ Ramme A: Sturmlaeufer mit Raeumschild
func _rumpf_ramme_a(_o: Dictionary) -> void:
	b.facett(T(O), [[0.0, Bau.acht(0.36, 0.32, 0.10)], [0.36, Bau.acht(0.42, 0.38, 0.12)], [0.62, Bau.acht(0.60, 0.50, 0.16)]], DK, Bau.METALL)
	# Brustkorb, nach vorn geneigt
	b.facett(T(O), [[0.50, [[0.30, -0.62], [0.60, -0.36], [0.66, 0.30], [0.40, 0.56]]], [1.05, [[0.55, -1.00], [1.02, -0.62], [1.14, 0.30], [0.72, 0.76]]], [1.70, [[0.52, -1.10], [1.00, -0.76], [1.22, 0.24], [0.80, 0.80]]], [2.02, [[0.34, -0.80], [0.66, -0.58], [0.86, 0.24], [0.56, 0.68]]]], f1)
	b.facett(T(O), [[1.42, [[0.42, -1.20], [0.98, -0.88], [1.02, -0.70], [0.40, -0.90]]], [1.74, [[0.42, -1.20], [0.96, -0.90], [1.00, -0.70], [0.40, -0.90]]], [1.98, [[0.32, -0.92], [0.66, -0.72], [0.70, -0.56], [0.30, -0.70]]]], f2)
	for x in [-1.0, 1.0]:
		# Raeumschild: zwei gewoelbte Flanken, die sich vorn treffen
		var S := T(Vector3(x * 0.66, 0.60, -1.62), 0, -x * 33, 0)
		b.riss(S, [[-0.14, 0.86, 0.80], [0.06, 0.52, 0.80], [0.12, 0.10, 0.80], [0.02, -0.34, 0.80], [-0.26, -0.66, 0.80], [-0.12, -0.66, 0.80], [0.16, -0.36, 0.80], [0.27, 0.10, 0.80], [0.20, 0.56, 0.80], [0.0, 0.90, 0.80]], f2)
		b.riss(S, [[-0.32, -0.60, 0.82], [-0.38, -0.80, 0.82], [-0.20, -0.80, 0.82], [-0.08, -0.60, 0.82]], ST, Bau.METALL)
		b.front(S * _an(Vector3(0, 0, -0.17)), [[-0.80, 0.70, 0.06, 0], [0.80, 0.70, 0.06, 0], [0.80, 0.90, 0.06, -0.03], [-0.80, 0.90, 0.06, -0.03]], Color(0.90, 0.56, 0.02), x, Bau.STREIFEN)
		for q in 4: b.riss(S * _an(Vector3((q - 1.5) * 0.40, -0.72, -0.30)), [[0.06, 0.12, 0.10], [-0.10, 0.10, 0.10], [-0.30, -0.14, 0.03], [-0.02, -0.12, 0.08]], ST, Bau.METALL)
		for q in [-0.40, 0.40]: b.front(S * _an(Vector3(q, 0, 0)), [[-0.05, 0.62, 0.10, 0.06], [0.05, 0.62, 0.10, 0.06], [0.05, -0.42, 0.10, 0.0], [-0.05, -0.42, 0.10, 0.0]], DK, 1.0, Bau.METALL)
		b.kolben(t * Vector3(x * 0.46, 1.12, -0.86), t * Vector3(x * 0.60, 1.02, -1.46), 0.10); b.kolben(t * Vector3(x * 0.40, 0.46, -0.32), t * Vector3(x * 0.62, 0.34, -1.40), 0.10)
		b.riss(T(Vector3(x * 0.58, 1.86, -0.94), 0, x * 10), [[0.20, -0.04, 0.10], [0.0, 0.10, 0.12], [-0.12, 0.02, 0.12], [-0.12, -0.10, 0.12]], DK, Bau.METALL); b.kasten(T(Vector3(x * 0.58, 1.84, -1.08), 0, x * 10), Vector3(0.18, 0.09, 0.05), licht, Bau.GLAS, 0.0, 4.0)
		_schub(Vector3(x * 0.50, 1.30, 1.02), 0.34, 118); b.riss(T(Vector3(x * 0.50, 1.55, 0.86)), [[-0.40, 0.12, 0.30], [0.36, 0.30, 0.26], [0.62, 0.02, 0.24], [0.42, -0.30, 0.26], [-0.34, -0.40, 0.30]], f1)
		b.riss(T(Vector3(x * 0.84, 1.90, 0.60), 0, 0, -x * 16), [[-0.10, 0.0, 0.05], [0.28, 0.0, 0.05], [0.95, 0.66, 0.02], [0.62, 0.72, 0.02]], f2)
		if det > 0: _schlauch([Vector3(x * 0.30, 0.05, 0.28), Vector3(x * 0.62, 0.36, 0.44), Vector3(x * 0.58, 0.82, 0.62)])
	b.riss(T(O), [[-2.34, 1.30, 0.08], [-2.02, 1.56, 0.08], [-1.90, 1.40, 0.08], [-1.90, 0.02, 0.08], [-2.34, -0.24, 0.05], [-2.42, -0.10, 0.05], [-2.20, 0.40, 0.08]], f1)      # Kiel, an dem sich die Flanken treffen
	b.facett(T(Vector3(0, 0.95, 0.80)), [[-0.42, Bau.acht(0.16, 0.16, 0.05)], [0.0, Bau.acht(0.20, 0.30, 0.06)], [0.60, Bau.acht(0.18, 0.24, 0.06)]], DK, Bau.METALL)
	for i in 3: b.kasten(T(Vector3(0, 0.86 + i * 0.17, 1.09)), Vector3(0.24, 0.07, 0.05), licht, Bau.GLAS, 0.0, 2.6)
	# Helm: tief sitzend, breites Sichtband, zwei kurze Flossen
	b.facett(T(Vector3(0, 1.98, -0.34)), [[0.0, [[0.12, -0.40], [0.28, -0.22], [0.30, 0.26], [0.16, 0.36]]], [0.24, [[0.16, -0.50], [0.34, -0.24], [0.36, 0.28], [0.20, 0.42]]], [0.48, [[0.12, -0.34], [0.26, -0.16], [0.28, 0.26], [0.14, 0.38]]]], f1)
	b.facett(T(Vector3(0, 2.14, -0.36)), [[0.0, [[0.15, -0.53], [0.355, -0.24], [0.36, -0.06]]], [0.12, [[0.15, -0.53], [0.355, -0.24], [0.36, -0.06]]]], licht, Bau.GLAS, 0.0, 3.6)
	b.riss(T(O), [[-0.86, 2.32, 0.05], [-0.40, 2.62, 0.05], [0.14, 2.60, 0.03], [0.02, 2.40, 0.05]], f2)
	punkte["kopf"] = t * Vector3(0, 3.0, 0)

# ================================================================ Ramme B: Eisbrecher, ein Schiffsbug auf Beinen
func _rumpf_ramme_b(_o: Dictionary) -> void:
	var ROST := Color(0.46, 0.05, 0.035)
	# Rumpf aus Schnitten: unten schmal und rot, oben breit, vorn eine scharfe Kante
	b.facett(T(O), [[0.10, [[0, -0.95], [0.36, -0.30], [0.46, 0.70], [0.30, 0.95]]], [0.42, [[0, -1.62], [0.62, -0.50], [0.76, 0.90], [0.50, 1.20]]], [0.82, [[0, -2.05], [0.86, -0.62], [0.98, 0.98], [0.66, 1.34]]]], ROST)
	b.facett(T(O), [[0.82, [[0, -2.10], [0.90, -0.64], [1.02, 1.00], [0.69, 1.37]]], [0.94, [[0, -2.18], [0.93, -0.66], [1.05, 1.01], [0.71, 1.39]]]], f2)
	b.facett(T(O), [[0.94, [[0, -2.14], [0.90, -0.65], [1.02, 1.00], [0.69, 1.36]]], [1.50, [[0, -2.50], [1.04, -0.80], [1.10, 1.02], [0.74, 1.38]]], [1.78, [[0, -2.78], [1.12, -0.88], [1.12, 1.02], [0.76, 1.38]]]], f1)
	b.facett(T(O), [[1.68, [[0.30, -1.70], [0.96, -0.80], [0.98, 0.92], [0.66, 1.24]]], [1.80, [[0.30, -1.70], [0.96, -0.80], [0.98, 0.92], [0.66, 1.24]]]], Color(0.30, 0.20, 0.12))      # Deck
	b.riss(T(O), [[-2.86, 1.86, 0.05], [-2.62, 1.86, 0.06], [-2.02, 0.80, 0.06], [-1.58, 0.36, 0.06], [-0.92, 0.04, 0.06], [-1.06, -0.02, 0.05], [-1.76, 0.28, 0.05], [-2.20, 0.74, 0.05]], ST, Bau.METALL)      # Eiskante
	# Bruecke mit Fensterband
	b.facett(T(Vector3(0, 0, 0.30)), [[1.78, [[0.50, -0.62], [0.72, -0.40], [0.72, 0.50], [0.50, 0.66]]], [2.16, [[0.48, -0.60], [0.70, -0.38], [0.70, 0.48], [0.48, 0.64]]]], HELL)
	b.facett(T(Vector3(0, 0, 0.30)), [[2.16, [[0.50, -0.70], [0.76, -0.44], [0.74, 0.30], [0.50, 0.44]]], [2.40, [[0.54, -0.78], [0.82, -0.50], [0.74, 0.30], [0.50, 0.44]]]], licht, Bau.GLAS, 0.0, 2.8)
	for q in [-0.52, -0.18, 0.18, 0.52]: b.kasten(T(Vector3(q, 2.28, -0.45), 14), Vector3(0.05, 0.28, 0.06), DK, Bau.METALL, 0.0)
	b.facett(T(Vector3(0, 0, 0.30)), [[2.40, [[0.58, -0.88], [0.90, -0.58], [0.80, 0.40], [0.54, 0.56]]], [2.52, [[0.56, -0.84], [0.86, -0.56], [0.76, 0.38], [0.52, 0.54]]]], HELL)
	b.stab(t * Vector3(0.0, 2.5, 0.45), t * Vector3(0.0, 3.35, 0.50), 0.05, HELL, Bau.LACK, 8); b.kasten(T(Vector3(0, 3.05, 0.40), 0, 24), Vector3(0.72, 0.10, 0.08), ST, Bau.METALL); b.dreh(T(Vector3(0, 3.36, 0.5)), [[0.07, 0.0], [0.07, 0.10], [0.01, 0.14]], Color(1.0, 0.12, 0.06), Bau.GLAS, 10, 4.0)
	# Schornstein
	b.riss(T(O), [[0.92, 1.76, 0.24], [0.98, 2.62, 0.20], [1.36, 2.50, 0.20], [1.36, 1.76, 0.24]], f1); b.riss(T(O), [[0.95, 2.24, 0.24], [0.965, 2.44, 0.235], [1.37, 2.34, 0.235], [1.37, 2.12, 0.24]], f2)
	for x in [-1.0, 1.0]:
		b.dreh(T(Vector3(x * 0.66, 1.30, -1.26), 0, 0, 0) * Transform3D(Basis(Vector3(cos(0.55), 0, x * sin(0.55)).normalized().cross(Vector3.UP).normalized(), x * 0.0), O) * Transform3D(Basis(Vector3.UP, -x * 0.58) * Basis(Vector3.BACK, -x * PI / 2), O), [[0.17, -0.08], [0.21, 0.02], [0.17, 0.08], [0.12, 0.02]], ST, Bau.METALL, 12)      # Ankerklüse
		b.riss(T(O) * _an(Vector3(x * 1.0, 0, 0), Basis(Vector3.UP, x * 0.02)), [[-0.62, 1.84, 0.05], [-0.62, 1.96, 0.04], [1.05, 1.96, 0.04], [1.05, 1.84, 0.05]], HELL)      # Reling
		for q in 3: b.dreh(T(Vector3(x * 1.03, 1.28, -0.40 + q * 0.42)) * _quer(O, x), [[0.13, -0.05], [0.13, 0.07], [0.09, 0.075]], ST, Bau.METALL, 12); b.dreh(T(Vector3(x * 1.03, 1.28, -0.40 + q * 0.42)) * _quer(O, x), [[0.095, 0.06], [0.01, 0.065]], licht, Bau.GLAS, 10, 1.6)      # Bullaugen
		_schub(Vector3(x * 0.42, 0.72, 1.40), 0.26, 96)
		if det > 0: b.kolben(t * Vector3(x * 0.40, -0.06, -0.34), t * Vector3(x * 0.52, 0.36, -0.80), 0.08); b.kolben(t * Vector3(x * 0.40, -0.06, 0.34), t * Vector3(x * 0.52, 0.32, 0.72), 0.08)
	punkte["kopf"] = t * Vector3(0, 3.4, 0)

# ================================================================ Amboss A: Waechter in Lamellenpanzer
func _rumpf_amboss_a(_o: Dictionary) -> void:
	b.facett(T(O), [[0.0, Bau.acht(0.36, 0.32, 0.10)], [0.34, Bau.acht(0.46, 0.40, 0.12)], [1.90, Bau.acht(0.80, 0.50, 0.20)]], DK, Bau.METALL)
	for i in 5:      # Bauch und Brust aus fuenf Reihen Lamellen, nach oben breiter
		var u := i / 4.0; var w := lerpf(0.54, 1.06, u); var d := lerpf(0.50, 0.92, sin(u * 2.2)); var y := 0.16 + i * 0.27
		b.facett(T(O), [[y, [[w * 0.55, -d - 0.06], [w, -d * 0.52], [w * 1.02, d * 0.44], [w * 0.6, d * 0.84]]], [y + 0.25, [[w * 0.55, -d + 0.01], [w * 0.97, -d * 0.48], [w * 0.99, d * 0.42], [w * 0.58, d * 0.80]]]], f1 if i % 2 == 0 else PZ, Bau.LACK if i % 2 == 0 else Bau.METALL)
	b.facett(T(O), [[1.50, [[0.34, -0.98], [0.98, -0.62], [1.14, 0.30], [0.64, 0.80]]], [1.86, [[0.30, -0.86], [0.94, -0.56], [1.10, 0.28], [0.60, 0.76]]], [2.04, [[0.24, -0.52], [0.60, -0.36], [0.70, 0.26], [0.40, 0.56]]]], f1)
	b.front(T(Vector3(0, 1.36, -1.04)), [[0.0, 0.30, 0.05, 0.06], [0.26, 0.06, 0.05, 0], [0.0, -0.30, 0.05, 0.03], [-0.26, 0.06, 0.05, 0]], f2); b.front(T(Vector3(0, 1.36, -1.11)), [[0.0, 0.18, 0.02, 0.05], [0.14, 0.04, 0.02, 0], [0.0, -0.17, 0.02, 0.02], [-0.14, 0.04, 0.02, 0]], licht, 1.0, Bau.GLAS, 0.0, 4.0)
	for x in [-1.0, 1.0]:
		b.riss(T(Vector3(x * 0.72, 1.86, 0.0), 0, 0, -x * 26), [[-0.52, 0.0, 0.05], [-0.42, 0.34, 0.04], [0.46, 0.42, 0.04], [0.60, 0.0, 0.05]], f2)
		# zwei Standarten am Ruecken
		b.stab(t * Vector3(x * 0.44, 0.9, 0.86), t * Vector3(x * 0.80, 3.75, 1.10), 0.045, ST, Bau.METALL, 8)
		var F := t * Bau.zw(Vector3(x * 0.60, 2.2, 1.0), Vector3(x * 0.80, 3.7, 1.10)); b.front(F, [[0.05, 0.74, 0.02, 0], [0.62, 0.66, 0.02, 0.03], [0.56, -0.40, 0.02, 0.06], [0.05, -0.62, 0.02, 0]], f2, x)
		_duese(Vector3(x * 0.32, 0.86, 0.82), 0.17, -60)
		if det > 0: _schlauch([Vector3(x * 0.26, 0.05, 0.26), Vector3(x * 0.50, 0.34, 0.50), Vector3(x * 0.44, 0.80, 0.70)])
	b.facett(T(Vector3(0, 0.72, 0.80)), [[0.0, Bau.acht(0.36, 0.16, 0.06)], [0.14, Bau.acht(0.46, 0.24, 0.08)], [0.96, Bau.acht(0.46, 0.22, 0.08)], [1.08, Bau.acht(0.34, 0.14, 0.05)]], DK, Bau.METALL)
	for i in 4: b.kasten(T(Vector3(0, 0.98 + i * 0.17, 1.03)), Vector3(0.56, 0.06, 0.05), licht, Bau.GLAS, 0.0, 2.4)
	# Kopf: Maske, weit ausladender Helm in drei Stufen
	var H := T(Vector3(0, 2.08, -0.10)); b.facett(H, [[-0.08, Bau.acht(0.20, 0.20, 0.06)], [0.10, Bau.acht(0.20, 0.20, 0.06)]], DK, Bau.METALL)
	b.facett(H, [[0.02, [[0, -0.40], [0.18, -0.24], [0.22, 0.18], [0.12, 0.24]]], [0.36, [[0, -0.42], [0.28, -0.26], [0.30, 0.20], [0.14, 0.28]]]], DK, Bau.METALL)
	for x in [-1.0, 1.0]: b.front(H * _an(Vector3(x * 0.15, 0.28, -0.37), Basis(Vector3.UP, -x * 0.55)), [[-0.11, -0.05, 0.03, 0], [0.13, 0.0, 0.03, 0], [0.13, 0.06, 0.03, 0], [-0.11, 0.01, 0.03, 0]], licht, x, Bau.GLAS, 0.0, 5.0)
	for q in 3: b.platte(H, [[0.34 - q * 0.14, 0.58 + q * 0.09, 0.62 + q * 0.09, 0, 0.04, 2.2, -36, 216], [0.50 - q * 0.10, 0.36 + q * 0.08, 0.40 + q * 0.08, 0, 0.04, 2.2, -36, 216]], f1 if q != 1 else f2, 0.05, 0.0, 14, Bau.LACK, 0.0, true)
	b.facett(H, [[0.36, [[0.20, -0.52], [0.42, -0.26], [0.42, 0.26], [0.20, 0.44]]], [0.62, [[0.16, -0.36], [0.32, -0.18], [0.32, 0.22], [0.16, 0.36]]], [0.80, [[0.05, -0.12], [0.10, -0.06], [0.10, 0.10], [0.05, 0.14]]]], f1)
	b.front(H * _an(Vector3(0, 0.42, -0.52)), [[-0.40, -0.05, 0.05, 0.10], [0.40, -0.05, 0.05, 0.10], [0.24, 0.08, 0.04, 0.06], [-0.24, 0.08, 0.04, 0.06]], f2)
	b.front(H * _an(Vector3(0, 0.56, -0.44)), [[0.0, -0.10, 0.03, 0], [0.11, 0.06, 0.03, 0], [0.0, 0.62, 0.015, 0.06], [-0.11, 0.06, 0.03, 0]], f2)
	punkte["kopf"] = t * Vector3(0, 3.6, 0)

# ================================================================ Amboss B: Silberruecken, ein Gorilla aus Stahl
func _rumpf_amboss_b(_o: Dictionary) -> void:
	b.facett(T(O), [[0.0, Bau.acht(0.46, 0.42, 0.14)], [0.60, Bau.acht(0.58, 0.52, 0.16, 0.04)]], DK, Bau.METALL)
	b.facett(T(O), [[0.44, [[0.30, -0.62], [0.62, -0.34], [0.70, 0.44], [0.40, 0.72]]], [1.10, [[0.56, -1.06], [1.10, -0.62], [1.22, 0.50], [0.76, 1.02]]], [1.80, [[0.46, -1.10], [1.16, -0.72], [1.34, 0.46], [0.86, 1.14]]], [2.22, [[0.30, -0.70], [0.86, -0.46], [1.10, 0.42], [0.74, 1.00]]], [2.46, [[0.16, -0.20], [0.46, -0.08], [0.66, 0.44], [0.44, 0.82]]]], f1)
	for x in [-1.0, 1.0]:
		b.front(T(Vector3(x * 0.50, 1.40, -1.08), 8, -x * 20, 0), [[-0.40, -0.40, 0.07, 0.10], [0.36, -0.30, 0.07, 0.10], [0.52, 0.24, 0.07, 0.04], [0.16, 0.42, 0.07, 0.05], [-0.40, 0.30, 0.07, 0.0]], DK, x, Bau.METALL)      # Brustplatten
		b.front(T(Vector3(x * 0.50, 1.40, -1.17), 8, -x * 20, 0), [[-0.30, -0.10, 0.02, 0.05], [0.34, -0.02, 0.02, 0.05], [0.36, 0.05, 0.02, 0.05], [-0.30, -0.02, 0.02, 0.05]], licht, x, Bau.GLAS, 0.0, 3.4)
		b.front(T(Vector3(x * 0.27, 0.80, -0.86), 24, -x * 12, 0), [[-0.22, -0.26, 0.05, 0], [0.20, -0.22, 0.05, 0], [0.26, 0.20, 0.05, 0], [-0.22, 0.20, 0.05, 0]], f2, x)      # Bauch
		_schub(Vector3(x * 0.46, 0.72, 1.02), 0.22, 118)
		if det > 0: b.kolben(t * Vector3(x * 0.42, 0.0, -0.32), t * Vector3(x * 0.66, 0.74, -0.50), 0.08); _schlauch([Vector3(x * 0.34, 0.05, 0.36), Vector3(x * 0.72, 0.36, 0.56), Vector3(x * 0.68, 0.86, 0.70)])
	# Silberruecken: Platten wie Dachziegel vom Nacken bis zur Huefte
	for q in 4:
		var L := T(Vector3(0, 2.40 - q * 0.42, [0.78, 1.10, 1.20, 1.04][q]), [44, 14, -4, -20][q]); var w: float = [0.66, 0.96, 1.00, 0.78][q]
		b.front(L, [[-w, 0.24, 0.07, -0.16], [-w * 0.4, 0.28, 0.07, 0.02], [w * 0.4, 0.28, 0.07, 0.02], [w, 0.24, 0.07, -0.16], [w * 0.90, -0.24, 0.07, -0.12], [w * 0.36, -0.30, 0.07, 0.07], [-w * 0.36, -0.30, 0.07, 0.07], [-w * 0.90, -0.24, 0.07, -0.12]], f2)
	# Kopf: tief vor der Brust, Wulst ueber den Augen, breiter Kiefer, Kamm
	var H := T(Vector3(0, 2.06, -0.98), 6)
	b.facett(H, [[-0.42, [[0.18, -0.46], [0.30, -0.30], [0.28, 0.30], [0.14, 0.42]]], [-0.12, [[0.24, -0.60], [0.40, -0.34], [0.38, 0.36], [0.18, 0.46]]], [0.14, [[0.18, -0.40], [0.38, -0.24], [0.40, 0.36], [0.18, 0.48]]], [0.44, [[0.08, -0.14], [0.22, -0.04], [0.26, 0.34], [0.10, 0.46]]]], f1)
	b.facett(H, [[0.06, [[0.16, -0.56], [0.42, -0.34], [0.44, -0.04]]], [0.24, [[0.14, -0.50], [0.38, -0.30], [0.40, -0.04]]]], f2)
	for x in [-1.0, 1.0]: b.kasten(H * _an(Vector3(x * 0.20, 0.0, -0.50), Basis(Vector3.UP, -x * 0.42)), Vector3(0.17, 0.08, 0.10), licht, Bau.GLAS, 0.0, 5.0)
	b.riss(H, [[-0.28, 0.30, 0.05], [0.04, 0.68, 0.07], [0.52, 0.72, 0.06], [0.62, 0.30, 0.08], [0.10, 0.36, 0.08]], f2)
	b.facett(H, [[-0.46, [[0.14, -0.64], [0.28, -0.50], [0.30, -0.10]]], [-0.18, [[0.16, -0.70], [0.32, -0.52], [0.34, -0.10]]]], DK, Bau.METALL)
	for q in 3: b.kasten(H * _an(Vector3((q - 1) * 0.12, -0.31, -0.69)), Vector3(0.05, 0.18, 0.04), ST, Bau.METALL, 0.0)
	punkte["kopf"] = t * Vector3(0, 3.0, 0)

# ================================================================ Hochofen A: Vulkan
func _riss_glut(g: Transform3D, P: Array, br := 0.035) -> void:      # leuchtender Spalt im Gestein: P = [[x, y, z], ...]
	b.zug(g, P.map(func(p): return [Vector3(p[0], p[1], p[2]), br if p != P[0] and p != P[-1] else br * 0.3, 0.05]), Vector3.RIGHT, licht, Bau.GLAS, 5, 2.0, 3.6)
func _rumpf_hochofen_a(_o: Dictionary) -> void:
	b.facett(T(O), [[0.0, Bau.acht(0.34, 0.32, 0.10)], [0.52, Bau.acht(0.44, 0.40, 0.14)]], DK, Bau.METALL)
	b.dreh(T(O), [[0.40, 0.18], [0.46, 0.22], [0.46, 0.28], [0.40, 0.32]], licht, Bau.GLAS, 14, 3.0)
	# Gesteinsblock: unten schmal, oben breit, Schnitte absichtlich unregelmaessig
	b.facett(T(O), [[0.40, [[0.0, -0.66], [0.40, -0.44], [0.56, 0.10], [0.36, 0.56]]], [0.86, [[0.0, -0.98], [0.66, -0.66], [0.92, 0.16], [0.56, 0.80]]], [1.40, [[0.0, -1.06], [0.88, -0.86], [1.26, 0.10], [0.80, 0.96]]], [1.78, [[0.0, -0.98], [0.74, -0.80], [1.22, 0.20], [0.72, 0.94]]]], f1)
	b.facett(T(Vector3(0, 0, 0.10)), [[1.72, [[0.36, -0.96], [0.86, -0.62], [1.06, 0.20], [0.62, 0.84]]], [2.20, [[0.30, -0.62], [0.62, -0.44], [0.72, 0.18], [0.44, 0.60]]], [2.52, [[0.24, -0.48], [0.50, -0.32], [0.54, 0.20], [0.34, 0.50]]]], f1)      # Kraterkegel
	b.facett(T(Vector3(0, 0, 0.10)), [[2.46, [[0.28, -0.54], [0.56, -0.37], [0.60, 0.22], [0.38, 0.56]]], [2.60, [[0.25, -0.49], [0.51, -0.33], [0.55, 0.20], [0.35, 0.51]]]], f2, Bau.METALL)
	b.facett(T(Vector3(0, 0, 0.10)), [[2.60, [[0.20, -0.42], [0.43, -0.27], [0.46, 0.16], [0.28, 0.43]]], [2.625, [[0.20, -0.42], [0.43, -0.27], [0.46, 0.16], [0.28, 0.43]]]], licht, Bau.GLAS, 0.0, 4.5)
	for q in 5: b.facett(T(Vector3([-0.20, 0.16, 0.02, -0.06, 0.24][q], 2.62, [0.0, -0.10, 0.26, -0.18, 0.18][q])), [[0.0, Bau.acht(0.13, 0.12, 0.04)], [0.10 + 0.05 * (q % 3), Bau.acht(0.08, 0.07, 0.03)]], f1)      # Schollen auf der Glut
	# Glutkern in der Brust und Spalten
	b.front(T(Vector3(0, 1.20, -1.04)), [[0.0, 0.34, 0.10, 0.06], [0.40, 0.18, 0.10, 0.10], [0.30, -0.20, 0.10, 0.08], [0.0, -0.44, 0.10, 0.08], [-0.30, -0.20, 0.10, 0.08], [-0.40, 0.18, 0.10, 0.10]], f2, 1.0, Bau.METALL)
	b.front(T(Vector3(0, 1.19, -1.13)), [[0.0, 0.22, 0.03, 0.04], [0.27, 0.12, 0.03, 0.07], [0.20, -0.14, 0.03, 0.05], [0.0, -0.30, 0.03, 0.05], [-0.20, -0.14, 0.03, 0.05], [-0.27, 0.12, 0.03, 0.07]], licht, 1.0, Bau.GLAS, 0.0, 4.6)
	for x in [-1.0, 1.0]:
		_riss_glut(T(O), [[x * 0.34, 1.32, -1.02], [x * 0.58, 1.46, -0.96], [x * 0.70, 1.38, -0.94], [x * 0.90, 1.58, -0.72]]); _riss_glut(T(O), [[x * 0.26, 1.02, -1.02], [x * 0.46, 0.86, -0.86], [x * 0.52, 0.66, -0.66]])
		_riss_glut(T(O), [[x * 0.30, 2.40, -0.44], [x * 0.40, 2.16, -0.52], [x * 0.34, 1.98, -0.66], [x * 0.52, 1.80, -0.80]]); _riss_glut(T(O), [[x * 0.70, 1.70, 0.94], [x * 0.60, 1.42, 1.02], [x * 0.70, 1.16, 0.94], [x * 0.50, 0.90, 0.86]])
		for q in 3:      # Orgelpfeifen im Ruecken
			var c := Vector3(x * (0.24 + q * 0.34), 1.30 - q * 0.10, 1.10 - q * 0.10); var g := T(c, 14, 0, -x * (6 + q * 11)); var h := 1.95 - q * 0.42
			b.dreh(g, [[0.10, -0.50], [0.17, -0.36], [0.17, h - 0.32], [0.22, h - 0.20], [0.22, h], [0.16, h]], DK, Bau.METALL, 12); b.dreh(g, [[0.165, h - 0.05], [0.01, h - 0.05]], licht, Bau.GLAS, 10, 3.0); _ring(g, 0.17, h * 0.45, 0.06, f2, Bau.METALL, 12)
		if det > 0: b.kolben(t * Vector3(x * 0.36, 0.0, -0.24), t * Vector3(x * 0.60, 0.66, -0.42), 0.075); _schlauch([Vector3(x * 0.30, 0.04, 0.26), Vector3(x * 0.62, 0.34, 0.50), Vector3(x * 0.52, 0.80, 0.78)], 0.05, GU)
	# Kopf vor dem Krater: kantige Maske mit zwei Augen
	var H := T(Vector3(0, 1.92, -0.86), 6)
	b.facett(H, [[-0.18, [[0, -0.30], [0.14, -0.18], [0.17, 0.26]]], [0.16, [[0, -0.42], [0.27, -0.20], [0.30, 0.34]]], [0.42, [[0, -0.22], [0.18, -0.08], [0.22, 0.36]]]], f2, Bau.METALL)
	for x in [-1.0, 1.0]: b.front(H * _an(Vector3(x * 0.14, 0.12, -0.34), Basis(Vector3.UP, -x * 0.68)), [[-0.10, -0.04, 0.03, 0], [0.12, 0.02, 0.03, 0], [0.12, 0.09, 0.03, 0], [-0.10, 0.03, 0.03, 0]], licht, x, Bau.GLAS, 0.0, 5.0)
	punkte["kopf"] = t * Vector3(0, 3.6, 0)

# ================================================================ Hochofen B: Reaktorring
func _rumpf_hochofen_b(_o: Dictionary) -> void:
	var c := Vector3(0, 1.42, 0); b.dreh(T(O), [[0.44, 0.0], [0.52, 0.16], [0.34, 0.34]], DK, Bau.METALL, 16)
	var g := T(c) * _vorn()      # +Y nach vorn: Ring steht aufrecht
	b.dreh(g, [[0.86, -0.38], [1.12, -0.44], [1.26, -0.30], [1.30, 0.0], [1.26, 0.30], [1.12, 0.44], [0.86, 0.38], [0.80, 0.0], [0.86, -0.38]], f1, Bau.LACK, 30)
	b.dreh(g, [[0.83, 0.36], [0.775, 0.0], [0.83, -0.36]], licht, Bau.GLAS, 26, 1.6)
	for s_ in [-1.0, 1.0]: b.dreh(g, [[0.92, 0.42 * s_], [0.99, 0.455 * s_], [1.06, 0.45 * s_]] if s_ > 0 else [[1.06, -0.45], [0.99, -0.455], [0.92, -0.42]], licht, Bau.GLAS, 30, 2.4)
	for i in 8:      # Klammern
		var w := TAU * (i + 0.5) / 8.0; b.kasten(g * Transform3D(Basis(Vector3.UP, w), O) * _an(Vector3(1.10, 0, 0)), Vector3(0.50, 1.00, 0.24), f2, Bau.LACK, 0.05)
	b.dreh(T(c), [[0.01, -0.46], [0.24, -0.40], [0.40, -0.24], [0.46, 0.0], [0.40, 0.24], [0.24, 0.40], [0.01, 0.46]], licht, Bau.GLAS, 20, 2.6)      # Kern
	for q in [[0.0, 0.0], [PI / 2, 0.0], [PI / 2, PI / 2]]: b.dreh(T(c) * Transform3D(Basis(Vector3.UP, q[1]) * Basis(Vector3.RIGHT, q[0]), O), [[0.49, -0.05], [0.56, -0.05], [0.56, 0.05], [0.49, 0.05], [0.49, -0.05]], DK, Bau.METALL, 20)
	for w in [45.0, 135.0, 225.0, 315.0]: var d := Vector3(cos(deg_to_rad(w)), sin(deg_to_rad(w)), 0); b.stab(t * (c + d * 0.52), t * (c + d * 0.90), 0.075, ST, Bau.METALL, 8)
	for x in [-1.0, 1.0]:
		b.loft(T(Vector3(x * 1.30, 1.44, 0)) * _quer(O, x), [[-0.12, 0.44, 0.46, 0, 0, 3.0], [0.16, 0.30, 0.32, 0, 0, 3.0]], DK, Bau.METALL, 12)
		b.zug(t, [[Vector3(x * 0.62, 0.18, 0.42), 0.11, 0.11], [Vector3(x * 1.02, 0.42, 0.62), 0.11, 0.11], [Vector3(x * 1.22, 0.90, 0.62), 0.11, 0.11], [Vector3(x * 1.16, 1.30, 0.44), 0.11, 0.11]], Vector3.UP, ST, Bau.METALL, 9, 2.0)
		if det > 0: b.kolben(t * Vector3(x * 0.44, -0.04, -0.30), t * Vector3(x * 0.72, 0.44, -0.34), 0.08); _schlauch([Vector3(x * 0.40, 0.05, -0.40), Vector3(x * 0.80, 0.24, -0.56), Vector3(x * 0.92, 0.62, -0.46)])
	# Kuehlflossen strahlenfoermig hinter dem Ring
	for i in 7:
		var w := deg_to_rad(-60.0 + i * 20.0); var F := T(c + Vector3(0, 0, 0.44)) * Transform3D(Basis(Vector3.BACK, -w), O)
		b.riss(F, [[-0.10, 0.95, 0.05], [0.42, 0.90, 0.05], [0.62, 1.34, 0.035], [0.46, 1.86 - 0.05 * absf(i - 3.0), 0.02], [0.10, 1.52, 0.035]], f2 if i % 2 == 0 else f1)
	# Kopf: flache Kuppel mit Sichtschlitz
	b.dreh(T(Vector3(0, 2.66, -0.06)), [[0.34, -0.08], [0.34, 0.06]], DK, Bau.METALL, 14)
	b.loft(T(Vector3(0, 2.70, -0.08)), [[0.0, 0.38, 0.40, 0, 0, 2.3], [0.14, 0.42, 0.46, 0, 0, 2.3], [0.34, 0.34, 0.38, 0, 0.02, 2.2], [0.46, 0.14, 0.16, 0, 0.04, 2.0]], f1, Bau.LACK, 16, 0.04)
	b.platte(T(Vector3(0, 2.70, -0.08)), [[0.10, 0.42, 0.47, 0, 0, 2.3, -150, -30], [0.21, 0.41, 0.46, 0, 0, 2.3, -150, -30]], licht, 0.04, 0.01, 10, Bau.GLAS, 4.0)
	punkte["kopf"] = t * Vector3(0, 3.6, 0)

# ================================================================ Funke: kleines Insekt
func _rumpf_funke(_o: Dictionary) -> void:
	b.loft(T(O), [[0.0, 0.34, 0.34, 0, 0, 2.2], [0.36, 0.44, 0.44, 0, 0, 2.2]], DK, Bau.METALL, 12)
	b.loft(T(O), [[0.24, 0.40, 0.44, 0, 0, 2.2], [0.62, 0.72, 0.74, 0, 0.04, 2.2], [1.16, 0.80, 0.80, 0, 0.10, 2.2], [1.62, 0.60, 0.62, 0, 0.16, 2.2], [1.80, 0.24, 0.26, 0, 0.18, 2.0]], f1, Bau.LACK, 18, 0.06)
	# Glaskanzel, fast so gross wie der Rumpf
	var K_ := T(Vector3(0, 1.12, -0.62)) * _vorn(); b.dreh(K_, [[0.80, -0.16], [0.86, -0.06], [0.84, 0.10], [0.76, 0.16]], f2, Bau.LACK, 22)
	b.dreh(K_, [[0.77, 0.08], [0.72, 0.32], [0.56, 0.54], [0.32, 0.69], [0.01, 0.74]], Color(0.20, 0.55, 0.62), Bau.GLAS, 22, 0.55)
	for w in [0.0, PI / 2]:      # Streben auf der Kanzel
		var P := []
		for i in 9: var a := lerpf(-1.45, 1.45, i / 8.0); P.append([Vector3(sin(a) * 0.79, 0.07 + cos(a) * 0.70, 0), 0.035, 0.03])
		b.zug(K_ * Transform3D(Basis(Vector3.UP, w), O), P, Vector3.BACK, f1, Bau.LACK, 5, 3.0)
	for x in [-1.0, 1.0]:
		b.dreh(T(Vector3(x * 0.52, 0.52, -0.92)) * _vorn() , [[0.13, -0.16], [0.17, 0.0], [0.15, 0.08]], DK, Bau.METALL, 12); b.dreh(T(Vector3(x * 0.52, 0.52, -0.92)) * _vorn(), [[0.135, 0.06], [0.08, 0.13], [0.01, 0.15]], licht, Bau.GLAS, 12, 5.0)
		b.zug(t, [[Vector3(x * 0.26, 1.72, -0.20), 0.045, 0.045], [Vector3(x * 0.42, 2.30, -0.42), 0.035, 0.035], [Vector3(x * 0.62, 2.66, -0.90), 0.028, 0.028], [Vector3(x * 0.74, 2.62, -1.42), 0.02, 0.02]], Vector3.RIGHT, DK, Bau.METALL, 6, 2.0); b.dreh(T(Vector3(x * 0.745, 2.61, -1.44)), [[0.01, -0.09], [0.08, 0.0], [0.01, 0.09]], licht, Bau.GLAS, 10, 5.0)      # Fuehler
		# Fluegeldecken, leicht geoeffnet, darunter ein Schubrohr
		b.zug(t, [[Vector3(x * 0.30, 1.72, 0.30), 0.05, 0.10], [Vector3(x * 0.52, 1.96, 0.72), 0.05, 0.32], [Vector3(x * 0.72, 1.92, 1.30), 0.045, 0.38], [Vector3(x * 0.84, 1.62, 1.92), 0.03, 0.24], [Vector3(x * 0.86, 1.36, 2.26), 0.01, 0.03]], Vector3(-x * 0.55, 1, 0).normalized(), Color(0.42, 0.62, 0.30), Bau.GLAS, 8, 2.6, 0.35)
		_schub(Vector3(x * 0.40, 1.16, 0.98), 0.17, 100)
		if det > 0: _schlauch([Vector3(x * 0.24, 0.04, 0.22), Vector3(x * 0.52, 0.22, 0.40), Vector3(x * 0.50, 0.58, 0.54)], 0.045)
	for i in 4: var q := 1.0 - i * 0.20; b.loft(T(Vector3(0, 0.98 + i * 0.02, 0.86 + i * 0.34), 96 + i * 5), [[-0.20, 0.50 * q, 0.44 * q, 0, 0, 2.1], [0.16, 0.44 * q, 0.38 * q, 0, 0, 2.1]], f1 if i % 2 else DK, Bau.LACK if i % 2 else Bau.METALL, 14, 0.05)      # Hinterleib
	b.dreh(T(Vector3(0, 1.02, 2.10), 100), [[0.13, -0.10], [0.10, 0.10], [0.01, 0.16]], licht, Bau.GLAS, 10, 4.0)
	punkte["kopf"] = t * Vector3(0, 2.6, 0)

# ================================================================ Zange: breite Krabbe
func _rumpf_zange_a(_o: Dictionary) -> void:
	b.loft(T(O), [[0.0, 0.62, 0.56, 0, 0, 2.3], [0.30, 1.10, 0.92, 0, 0, 2.3], [0.52, 1.46, 1.12, 0, 0, 2.4]], DK, Bau.METALL, 20)
	b.loft(T(O), [[0.44, 1.50, 1.18, 0, 0, 2.3], [0.62, 1.64, 1.28, 0, 0, 2.3], [0.84, 1.46, 1.16, 0, 0.02, 2.2], [1.10, 0.98, 0.82, 0, 0.10, 2.1], [1.22, 0.46, 0.42, 0, 0.14, 2.0]], f1, Bau.LACK, 28, 0.04)
	_ring_e([0.56, 1.62, 1.26, 0, 0, 2.3], 0.10, 0.09, f2)
	for i in 9:      # Dornen am Rand, hinten und seitlich
		var w := deg_to_rad(-14.0 + i * 26.0); var p := Bau._rp([0.62, 1.60, 1.24, 0, 0, 2.3], w); var d := Vector3(cos(w) * 1.0, 0.16, sin(w)).normalized(); b.dreh(t * Bau.zw(p, p + d * 0.36), [[0.13, -0.20], [0.10, 0.0], [0.01, 0.22]], f2, Bau.LACK, 8)
	for q in [[0.0, 0.42, 1.04], [0.62, 0.30, 0.94], [-0.62, 0.30, 0.94]]: b.loft(T(Vector3(q[0], q[2], 0.16), 0, 0, -q[0] * 30), [[0.0, q[1], 0.52, 0, 0, 2.2], [0.16, q[1] * 0.62, 0.32, 0, 0, 2.0]], f2 if q[0] == 0.0 else f1, Bau.LACK, 14, 0.05)      # Buckel
	# Gesicht: Mundplatten, Lichtband, Stielaugen
	b.platte(T(O), [[0.36, 1.18, 1.10, 0, 0, 2.3, -128, -52], [0.48, 1.40, 1.20, 0, 0, 2.3, -124, -56]], licht, 0.05, 0.03, 12, Bau.GLAS, 2.6)
	for x in [-1.0, 1.0]:
		b.riss(T(Vector3(x * 0.20, 0.0, 0), 0, -x * 10), [[-1.02, 0.36, 0.16], [-1.26, 0.30, 0.14], [-1.20, 0.02, 0.10], [-0.92, 0.06, 0.14]], f2)
		b.zug(t, [[Vector3(x * 0.40, 0.92, -0.78), 0.10, 0.10], [Vector3(x * 0.46, 1.24, -0.92), 0.075, 0.075], [Vector3(x * 0.50, 1.50, -0.98), 0.08, 0.08]], Vector3.RIGHT, DK, Bau.METALL, 8, 2.0)
		b.dreh(T(Vector3(x * 0.50, 1.60, -1.0)) * _vorn(), [[0.01, -0.20], [0.16, -0.14], [0.20, 0.0], [0.18, 0.08]], f1, Bau.LACK, 14); b.dreh(T(Vector3(x * 0.50, 1.60, -1.0)) * _vorn(), [[0.165, 0.07], [0.10, 0.16], [0.01, 0.19]], licht, Bau.GLAS, 14, 4.6)
		_schub(Vector3(x * 0.54, 0.56, 1.24), 0.20, 92)
	for i in 4: b.kasten(T(Vector3(0, 0.98 - i * 0.11, 0.98 + i * 0.09), -38), Vector3(0.62, 0.05, 0.12), DK, Bau.METALL, 0.0)
	punkte["kopf"] = t * Vector3(0, 2.0, 0)
func _ring_e(R: Array, h: float, dick: float, f: Color) -> void:      # Reif in Form des Panzers
	var P := []
	for i in 33: P.append([Bau._rp(R, TAU * i / 32.0), h, dick])
	b.zug(t, P, Vector3.UP, f, Bau.LACK, 6, 3.0)

# ================================================================ Esse: schlanker Schmied mit offenem Rippenkaefig
func _rumpf_esse(_o: Dictionary) -> void:
	for i in 7: b.dreh(T(Vector3(0, 0.10 + i * 0.27, 0.36 + 0.10 * sin(i * 0.5)), 90), [[0.17, -0.10], [0.21, 0.0], [0.17, 0.14]], ST if i % 2 else DK, Bau.METALL, 10); b.kasten(T(Vector3(0, 0.10 + i * 0.27, 0.62 + 0.10 * sin(i * 0.5)), 24), Vector3(0.09, 0.12, 0.26), f1)      # Wirbelsaeule
	b.dreh(T(Vector3(0, 0.20, 0.0)), [[0.20, -0.10], [0.34, 0.10], [0.26, 0.24]], DK, Bau.METALL, 14)
	b.dreh(T(Vector3(0, 0.96, -0.10)), [[0.10, -0.52], [0.30, -0.36], [0.40, 0.0], [0.34, 0.30], [0.18, 0.50], [0.01, 0.54]], licht, Bau.GLAS, 16, 2.4)      # Glut
	for w in 6: b.stab(T(Vector3(0, 0.96, -0.10)) * (Basis(Vector3.UP, TAU * w / 6.0) * Vector3(0.40, -0.50, 0)), T(Vector3(0, 0.96, -0.10)) * (Basis(Vector3.UP, TAU * w / 6.0) * Vector3(0.40, 0.50, 0)), 0.025, DK, Bau.METALL, 5)
	for i in 4:      # Rippen: vom Rueckgrat nach vorn, dort offen
		var y := 0.48 + i * 0.32; var br: float = [0.62, 0.78, 0.88, 0.90][i]; var ti: float = [0.62, 0.74, 0.80, 0.74][i]
		for x in [-1.0, 1.0]:
			var P := []
			for q in 8: var a := deg_to_rad(lerpf(78.0, -66.0, q / 7.0)); P.append([Vector3(x * cos(a) * br, y + 0.10 * sin(a) - 0.05, sin(a) * ti), lerpf(0.10, 0.075, q / 7.0), 0.055])
			b.zug(t, P, Vector3.UP, f1, Bau.LACK, 6, 3.4); b.dreh(T(P[-1][0] as Vector3), [[0.01, -0.12], [0.11, -0.06], [0.11, 0.06], [0.01, 0.12]], f2, Bau.METALL, 10)
	b.facett(T(O), [[1.66, [[0.20, -0.62], [0.82, -0.40], [0.98, 0.18], [0.46, 0.60]]], [1.86, [[0.18, -0.60], [0.80, -0.38], [0.96, 0.18], [0.44, 0.60]]], [2.00, [[0.14, -0.36], [0.46, -0.24], [0.56, 0.16], [0.30, 0.46]]]], f1)      # Schultergurt
	for x in [-1.0, 1.0]:      # Kuehltuerme
		var g := T(Vector3(x * 0.52, 1.30, 1.04), 8, 0, -x * 10)
		b.dreh(g, [[0.50, -0.70], [0.42, -0.20], [0.33, 0.40], [0.29, 1.00], [0.31, 1.50], [0.41, 1.96], [0.36, 1.96], [0.27, 1.55]], f2, Bau.LACK, 20); b.dreh(g, [[0.33, 1.78], [0.01, 1.78]], licht, Bau.GLAS, 14, 2.6); b.dreh(g, [[0.50, -0.80], [0.54, -0.76], [0.54, -0.66], [0.49, -0.62]], DK, Bau.METALL, 18)
		_ring(g, 0.30, 0.86, 0.06, f1); _ring(g, 0.355, 0.24, 0.06, f1); b.stab(t * Vector3(x * 0.16, 1.10, 0.50), t * Vector3(x * 0.46, 1.10, 0.84), 0.08, DK, Bau.METALL, 8); b.stab(t * Vector3(x * 0.16, 1.70, 0.50), t * Vector3(x * 0.50, 1.76, 0.86), 0.07, DK, Bau.METALL, 8)
		if det > 0: _schlauch([Vector3(x * 0.20, 0.22, 0.10), Vector3(x * 0.60, 0.34, 0.50), Vector3(x * 0.52, 0.80, 0.86)]); b.kolben(t * Vector3(x * 0.26, 0.08, -0.12), t * Vector3(x * 0.52, 0.46, -0.30), 0.05)
	# Kopf: hohe Schweissmaske mit kleinem Fenster
	b.dreh(T(Vector3(0, 1.98, -0.08)), [[0.15, -0.06], [0.13, 0.20]], DK, Bau.METALL, 10)
	b.facett(T(Vector3(0, 2.10, -0.14)), [[-0.06, [[0.08, -0.40], [0.20, -0.22], [0.18, 0.10], [0.10, 0.16]]], [0.20, [[0.12, -0.44], [0.27, -0.22], [0.27, 0.18], [0.14, 0.26]]], [0.54, [[0.12, -0.36], [0.26, -0.16], [0.26, 0.20], [0.14, 0.28]]], [0.70, [[0.06, -0.18], [0.14, -0.06], [0.14, 0.14], [0.08, 0.20]]]], f1)
	b.kasten(T(Vector3(0, 2.42, -0.55), -10), Vector3(0.34, 0.17, 0.07), DK, Bau.METALL); b.kasten(T(Vector3(0, 2.42, -0.59), -10), Vector3(0.26, 0.09, 0.03), licht, Bau.GLAS, 0.0, 5.0)
	punkte["kopf"] = t * Vector3(0, 3.0, 0)

# ================================================================ Walze: liegende Tonne
func _rumpf_walze(_o: Dictionary) -> void:
	var c := Vector3(0, 1.26, 0); var W := T(c) * _quer(O)
	b.loft(T(O), [[0.0, 0.54, 0.50, 0, 0, 2.6], [0.46, 0.66, 0.62, 0, 0, 2.6]], DK, Bau.METALL, 14)
	for x in [-1.0, 1.0]:      # zwei Trommelhaelften, dazwischen das Fensterband
		b.dreh(T(c) * _quer(O, x), [[0.92, 0.24], [1.04, 0.28], [1.04, 0.98], [0.94, 1.08], [0.62, 1.12], [0.56, 1.22], [0.01, 1.22]], f1, Bau.LACK, 28)
		_ring(T(c) * _quer(O, x), 1.03, 0.34, 0.07, f2, Bau.METALL, 28); _ring(T(c) * _quer(O, x), 1.03, 0.92, 0.07, f2, Bau.METALL, 28)
		for i in 14:      # Noppen wie bei einer Bauwalze
			var w := TAU * (i + 0.5) / 14.0; b.keil(T(c + Vector3(x * 0.63, 0, 0)) * Transform3D(Basis(Vector3.RIGHT, w), O) * _an(Vector3(0, 1.09, 0)), Vector2(0.26, 0.22), Vector2(0.17, 0.13), 0.14, ST, Bau.METALL)
		_schub(Vector3(x * 0.40, 0.60, 1.02), 0.20, 112)
		b.zug(t, [[Vector3(x * 0.44, 0.10, -0.46), 0.08, 0.08], [Vector3(x * 0.92, 0.10, -0.74), 0.08, 0.08], [Vector3(x * 1.12, 0.50, -0.84), 0.08, 0.08], [Vector3(x * 1.14, 0.96, -0.62), 0.08, 0.08]], Vector3.UP, KABEL, Bau.GUMMI, 7, 2.0)
		b.riss(T(Vector3(x * 0.24, 0, 0)), [[-0.50, 0.02, 0.07], [-1.02, 0.54, 0.07], [-0.86, 0.66, 0.07], [-0.30, 0.20, 0.07]], DK, Bau.METALL)      # Lagerbock
	b.dreh(W, [[0.96, -0.25], [0.96, 0.25]], DK, Bau.METALL, 28)
	var P := []
	for i in 9: var a := deg_to_rad(lerpf(-28.0, 42.0, i / 8.0)); P.append([c + Vector3(0, sin(a), -cos(a)) * 0.97, 0.17, 0.05])
	b.zug(t, P, Vector3.RIGHT, licht, Bau.GLAS, 6, 3.4, 3.4)
	for q in [-12.0, 8.0, 28.0]: var a := deg_to_rad(q); b.kasten(T(c + Vector3(0, sin(a), -cos(a)) * 1.02, q), Vector3(0.44, 0.05, 0.05), DK, Bau.METALL, 0.0)
	# Aufbau: Dach mit Warnleuchte, Auspuff
	b.facett(T(Vector3(0, 2.22, 0.14)), [[0.0, Bau.acht(0.66, 0.46, 0.14)], [0.20, Bau.acht(0.62, 0.42, 0.14)], [0.36, Bau.acht(0.40, 0.24, 0.10)]], f1)
	b.dreh(T(Vector3(0, 2.56, 0.14)), [[0.17, 0.0], [0.17, 0.06], [0.13, 0.08], [0.13, 0.24], [0.06, 0.30], [0.01, 0.31]], licht, Bau.GLAS, 12, 3.0)
	for x in [-1.0, 1.0]: b.zug(t, [[Vector3(x * 0.50, 1.80, 0.86), 0.10, 0.10], [Vector3(x * 0.56, 2.30, 1.06), 0.10, 0.10], [Vector3(x * 0.58, 2.86, 1.10), 0.10, 0.10], [Vector3(x * 0.60, 3.02, 1.24), 0.10, 0.10]], Vector3.RIGHT, ST, Bau.METALL, 9, 2.0); b.kasten(T(Vector3(x * 0.46, 2.36, -0.30), 0, x * 6), Vector3(0.26, 0.18, 0.14), DK, Bau.METALL); b.kasten(T(Vector3(x * 0.46, 2.36, -0.38), 0, x * 6), Vector3(0.20, 0.12, 0.04), Color(1.0, 0.92, 0.74), Bau.GLAS, 0.0, 3.4)
	b.facett(T(Vector3(0, 0.90, 1.02)), [[0.0, Bau.acht(0.20, 0.14, 0.05)], [0.86, Bau.acht(0.20, 0.16, 0.05)]], DK, Bau.METALL)
	punkte["kopf"] = t * Vector3(0, 3.1, 0)

# ================================================================ Schultern
func _schulter(S: Transform3D, x: float, s: float) -> void:
	match ra:
		"ramme_a":      # nach vorn gezogene Keile, wie ein Schulterpolster beim Football
			b.riss(S * _an(Vector3(x * 0.34 * s, 0.06 * s, 0), Basis(Vector3.BACK, -x * 0.20)), [[-1.22 * s, 0.02 * s, 0.24 * s], [-0.70 * s, 0.50 * s, 0.42 * s], [0.40 * s, 0.66 * s, 0.44 * s], [0.92 * s, 0.42 * s, 0.36 * s], [0.74 * s, -0.24 * s, 0.38 * s], [-0.50 * s, -0.34 * s, 0.42 * s]], f1)
			b.riss(S * _an(Vector3(x * 0.40 * s, 0.10 * s, 0), Basis(Vector3.BACK, -x * 0.20)), [[-1.36 * s, 0.02 * s, 0.16 * s], [-1.08 * s, 0.24 * s, 0.30 * s], [-0.78 * s, 0.50 * s, 0.42 * s], [-0.62 * s, 0.42 * s, 0.44 * s], [-0.92 * s, -0.20 * s, 0.34 * s], [-1.16 * s, -0.14 * s, 0.26 * s]], f2)
			b.riss(S * _an(Vector3(x * 0.80 * s, 0.0, 0), Basis(Vector3.BACK, -x * 0.20)), [[-0.42 * s, 0.10 * s, 0.03 * s], [0.52 * s, 0.24 * s, 0.03 * s], [0.52 * s, 0.14 * s, 0.03 * s], [-0.42 * s, 0.0, 0.03 * s]], licht, Bau.GLAS, 0.0, 2.6)
		"ramme_b":      # Ankerwinde mit Kette
			var Z := S * _quer(Vector3(x * 0.24 * s, 0.06 * s, 0), x); b.dreh(Z, [[0.66 * s, -0.34 * s], [0.70 * s, -0.28 * s], [0.70 * s, -0.20 * s], [0.42 * s, -0.16 * s], [0.42 * s, 0.20 * s], [0.70 * s, 0.24 * s], [0.70 * s, 0.32 * s], [0.60 * s, 0.40 * s], [0.22 * s, 0.42 * s], [0.18 * s, 0.52 * s], [0.01, 0.54 * s]], f1, Bau.LACK, 22)
			for q in 14: b.dreh(Z * Transform3D(Basis(Vector3.UP, TAU * q / 14.0), O) * Transform3D(Basis(Vector3.RIGHT, PI / 2 if q % 2 else 0.0) * Basis(Vector3.BACK, 0.0), Vector3(0.49 * s, 0.02 * s, 0)), [[0.07 * s, -0.045 * s], [0.13 * s, -0.045 * s], [0.13 * s, 0.045 * s], [0.07 * s, 0.045 * s]], ST, Bau.METALL, 8)
			for q in 6: b.kasten(Z * Transform3D(Basis(Vector3.UP, TAU * q / 6.0), O) * _an(Vector3(0.44 * s, 0.42 * s, 0)), Vector3(0.28 * s, 0.06 * s, 0.09 * s), f2, Bau.LACK, 0.0)
		"amboss_a":      # vier haengende Platten, jede ein Stueck weiter aussen
			b.facett(S, [[-0.30 * s, Bau.acht(0.40 * s, 0.46 * s, 0.12 * s)], [0.34 * s, Bau.acht(0.34 * s, 0.40 * s, 0.12 * s)]], DK, Bau.METALL)
			for q in 4: b.front(S * Transform3D(Basis(Vector3.BACK, x * (0.62 - q * 0.17)), Vector3(x * (0.30 + q * 0.135) * s, (0.42 - q * 0.36) * s, 0)), [[-0.10 * s, 0.24 * s, (0.62 + q * 0.05) * s, 0], [0.02 * s, 0.26 * s, (0.62 + q * 0.05) * s, 0], [0.08 * s, -0.24 * s, (0.70 + q * 0.05) * s, 0], [-0.03 * s, -0.24 * s, (0.70 + q * 0.05) * s, 0]], f1 if q < 3 else f2, x)
		"amboss_b":      # Kugelgelenk unter einem Muskelpaket aus drei Platten
			b.facett(S, [[-0.56 * s, Bau.acht(0.44 * s, 0.46 * s, 0.14 * s)], [-0.10 * s, Bau.acht(0.62 * s, 0.68 * s, 0.22 * s)], [0.36 * s, Bau.acht(0.54 * s, 0.58 * s, 0.20 * s)], [0.62 * s, Bau.acht(0.28 * s, 0.32 * s, 0.12 * s)]], f1)
			b.facett(S * _an(Vector3(x * 0.10 * s, 0.06 * s, 0), Basis(Vector3.BACK, -x * 0.42)), [[0.10 * s, Bau.acht(0.62 * s, 0.70 * s, 0.24 * s)], [0.46 * s, Bau.acht(0.54 * s, 0.60 * s, 0.22 * s)], [0.66 * s, Bau.acht(0.34 * s, 0.40 * s, 0.14 * s)]], f2)
		"hochofen_a":      # Gesteinsbrocken mit Glutspalt
			var B := S * _an(Vector3(x * 0.22 * s, 0.0, 0), Basis(Vector3.BACK, -x * 0.16)); b.facett(B, [[-0.52 * s, [[0.20 * s, -0.42 * s], [0.42 * s, -0.10 * s], [0.30 * s, 0.44 * s]]], [-0.12 * s, [[0.34 * s, -0.72 * s], [0.66 * s, -0.16 * s], [0.46 * s, 0.66 * s]]], [0.34 * s, [[0.26 * s, -0.56 * s], [0.60 * s, -0.04 * s], [0.40 * s, 0.60 * s]]]], f1)
			for q in [[0.10, -0.24, 0.90, 0.26], [-0.18, 0.24, 0.66, 0.24], [0.34, 0.20, 0.56, 0.20]]: b.facett(B * _an(Vector3(x * q[0] * s, 0.28 * s, q[1] * s), Basis(Vector3.BACK, -x * (0.20 + q[0]))), [[0.0, Bau.acht(q[3] * s, q[3] * s, 0.09 * s)], [q[2] * 0.6 * s, Bau.acht(q[3] * 0.62 * s, q[3] * 0.62 * s, 0.06 * s)], [q[2] * s, Bau.acht(0.05 * s, 0.05 * s, 0.015 * s)]], f1 if q[0] < 0.3 else f2)
			b.facett(B, [[-0.17 * s, [[0.355 * s, -0.74 * s], [0.685 * s, -0.16 * s], [0.48 * s, 0.68 * s]]], [-0.08 * s, [[0.355 * s, -0.74 * s], [0.685 * s, -0.16 * s], [0.48 * s, 0.68 * s]]]], licht, Bau.GLAS, 0.0, 2.6)
		"hochofen_b":      # kleiner Ring, aussen um den Arm
			var Z := S * _quer(Vector3(x * 0.20 * s, 0.0, 0), x); b.dreh(Z, [[0.50 * s, -0.24 * s], [0.70 * s, -0.24 * s], [0.78 * s, -0.10 * s], [0.78 * s, 0.10 * s], [0.70 * s, 0.24 * s], [0.50 * s, 0.24 * s], [0.46 * s, 0.0], [0.50 * s, -0.24 * s]], f1, Bau.LACK, 24); b.dreh(Z, [[0.40 * s, 0.0], [0.34 * s, 0.24 * s], [0.18 * s, 0.34 * s], [0.01, 0.36 * s]], licht, Bau.GLAS, 14, 2.4)
			for q in 4: b.kasten(Z * Transform3D(Basis(Vector3.UP, TAU * (q + 0.5) / 4.0), O) * _an(Vector3(0.62 * s, 0, 0)), Vector3(0.40 * s, 0.58 * s, 0.18 * s), f2, Bau.LACK, 0.04)
		"funke":      # kleine Blattschuppen
			for q in 2: b.zug(S, [[Vector3(-x * 0.10 * s, (0.42 - q * 0.20) * s, -0.30 * s), 0.05 * s, 0.10 * s], [Vector3(x * (0.36 + q * 0.12) * s, (0.44 - q * 0.26) * s, 0), 0.07 * s, 0.44 * s], [Vector3(x * (0.86 + q * 0.06) * s, (0.02 - q * 0.30) * s, 0.24 * s), 0.02 * s, 0.05 * s]], Vector3.UP, f1 if q == 0 else f2, Bau.LACK, 8, 2.6)
		"zange_a": _schere(S, x, s)
		"esse":      # Blasebalg
			var Z := S * _quer(Vector3(x * 0.10 * s, 0.02 * s, 0), x); var P := [[0.20 * s, -0.22 * s]]
			for q in 4: P.append([0.38 * s, (-0.15 + q * 0.16) * s]); P.append([0.54 * s, (-0.07 + q * 0.16) * s])
			P.append([0.36 * s, 0.49 * s]); b.dreh(Z, P, Color(0.26, 0.11, 0.05), Bau.GUMMI, 16)
			b.dreh(Z, [[0.36 * s, 0.46 * s], [0.57 * s, 0.48 * s], [0.57 * s, 0.56 * s], [0.44 * s, 0.62 * s], [0.18 * s, 0.64 * s], [0.14 * s, 0.74 * s], [0.01, 0.75 * s]], f1, Bau.LACK, 16); b.dreh(Z, [[0.36 * s, -0.26 * s], [0.57 * s, -0.24 * s], [0.57 * s, -0.17 * s], [0.36 * s, -0.15 * s]], f1, Bau.LACK, 16)
		"walze":      # Zahnrad
			var Z := S * _quer(Vector3(x * 0.16 * s, 0, 0), x); b.dreh(Z, [[0.74 * s, -0.20 * s], [0.78 * s, -0.16 * s], [0.78 * s, 0.16 * s], [0.74 * s, 0.20 * s], [0.56 * s, 0.20 * s], [0.52 * s, 0.10 * s], [0.30 * s, 0.10 * s], [0.28 * s, 0.28 * s], [0.16 * s, 0.34 * s], [0.01, 0.34 * s]], f2, Bau.METALL, 24)
			for q in 12: b.keil(Z * Transform3D(Basis(Vector3.UP, TAU * q / 12.0), O) * Transform3D(Basis(Vector3.BACK, -PI / 2), Vector3(0.87 * s, 0, 0)), Vector2(0.38 * s, 0.26 * s), Vector2(0.32 * s, 0.14 * s), 0.24 * s, f2, Bau.METALL)
			for q in 6: b.dreh(Z * Transform3D(Basis(Vector3.UP, TAU * q / 6.0), O) * _an(Vector3(0.41 * s, 0.09 * s, 0)), [[0.075 * s, 0.0], [0.075 * s, 0.05 * s], [0.01, 0.06 * s]], f1, Bau.LACK, 8)
		_: super(S, x, s)
func _schere(S: Transform3D, x: float, s: float) -> void:      # Krabbenschere: Oberarm nach vorn oben, dicker Ballen, zwei Finger
	b.dreh(S * _quer(Vector3(x * 0.02 * s, 0.04 * s, 0), x), [[0.30 * s, -0.20 * s], [0.52 * s, -0.12 * s], [0.52 * s, 0.24 * s], [0.34 * s, 0.38 * s], [0.01, 0.42 * s]], f1, Bau.LACK, 16)
	var a := Vector3(x * 0.16 * s, 0.20 * s, -0.10 * s); var e := Vector3(x * 0.72 * s, 0.98 * s, -0.86 * s); b.zug(S, [[a, 0.24 * s, 0.24 * s], [a.lerp(e, 0.5) + Vector3(0, 0.10 * s, 0), 0.31 * s, 0.31 * s], [e, 0.22 * s, 0.22 * s]], Vector3.RIGHT, f1, Bau.LACK, 12, 2.2)
	var G := S * Transform3D(Basis(Vector3.UP, x * 0.16) * Basis(Vector3.RIGHT, 0.10), e); b.dreh(G * _quer(O), [[0.20 * s, -0.36 * s], [0.30 * s, -0.28 * s], [0.30 * s, 0.28 * s], [0.20 * s, 0.36 * s]], DK, Bau.METALL, 14)
	b.loft(G * _vorn(), [[-0.10 * s, 0.24 * s, 0.24 * s, 0, 0, 2.2], [0.36 * s, 0.46 * s, 0.60 * s, 0, 0.04 * s, 2.2], [0.92 * s, 0.44 * s, 0.68 * s, 0, 0.04 * s, 2.2], [1.24 * s, 0.32 * s, 0.50 * s, 0, 0.02 * s, 2.2]], f1, Bau.LACK, 18, 0.06 * s)
	b.zug(G, [[Vector3(0, 0.44 * s, -0.98 * s), 0.30 * s, 0.26 * s], [Vector3(0, 0.76 * s, -1.46 * s), 0.27 * s, 0.25 * s], [Vector3(0, 0.74 * s, -2.02 * s), 0.18 * s, 0.17 * s], [Vector3(0, 0.36 * s, -2.46 * s), 0.03 * s, 0.03 * s]], Vector3.RIGHT, f1, Bau.LACK, 12, 2.4)      # fester Finger, oben
	b.zug(G, [[Vector3(0, -0.24 * s, -1.04 * s), 0.24 * s, 0.20 * s], [Vector3(0, -0.52 * s, -1.42 * s), 0.21 * s, 0.19 * s], [Vector3(0, -0.46 * s, -1.92 * s), 0.14 * s, 0.13 * s], [Vector3(0, -0.10 * s, -2.32 * s), 0.02 * s, 0.02 * s]], Vector3.RIGHT, f2, Bau.LACK, 12, 2.4)      # beweglicher Finger
	b.dreh(G * _quer(Vector3(0, -0.20 * s, -1.06 * s)), [[0.20 * s, -0.42 * s], [0.24 * s, -0.36 * s], [0.24 * s, 0.36 * s], [0.20 * s, 0.42 * s]], ST, Bau.METALL, 12)
	for q in 4: b.dreh(G * Transform3D(Basis(Vector3.RIGHT, PI), Vector3(0, (0.50 - 0.01 * q) * s, -(1.36 + q * 0.20) * s)), [[0.09 * s, -0.12 * s], [0.07 * s, 0.02 * s], [0.01, 0.13 * s]], ST, Bau.METALL, 6)
	b.kolben(G * Vector3(0, -0.52 * s, -0.36 * s), G * Vector3(0, -0.60 * s, -1.34 * s), 0.08 * s)

# ================================================================ Unterarme
func _unterarm(F: Transform3D, x: float, s: float) -> void:
	var u := F * _vorn()
	match ra:
		"ramme_a": b.riss(F, [[0.56 * s, 0.30 * s, 0.10 * s], [0.10 * s, 0.36 * s, 0.30 * s], [-1.0 * s, 0.32 * s, 0.32 * s], [-1.0 * s, -0.30 * s, 0.30 * s], [0.16 * s, -0.30 * s, 0.28 * s]], f1); b.riss(F * _an(Vector3(x * 0.31 * s, 0, 0)), [[0.40 * s, 0.20 * s, 0.05 * s], [-0.92 * s, 0.22 * s, 0.06 * s], [-0.76 * s, -0.16 * s, 0.06 * s], [0.10 * s, -0.12 * s, 0.05 * s]], f2)
		"ramme_b":
			b.facett(u, [[-0.30 * s, Bau.acht(0.24 * s, 0.24 * s, 0.08 * s)], [0.10 * s, Bau.acht(0.36 * s, 0.36 * s, 0.12 * s)], [0.98 * s, Bau.acht(0.34 * s, 0.34 * s, 0.12 * s)]], f1)
			for q in 2: b.facett(u, [[(0.24 + q * 0.36) * s, Bau.acht(0.40 * s, 0.40 * s, 0.13 * s)], [(0.40 + q * 0.36) * s, Bau.acht(0.40 * s, 0.40 * s, 0.13 * s)]], HELL if q == 0 else f2)
		"amboss_a":
			b.facett(u, [[-0.24 * s, Bau.acht(0.20 * s, 0.22 * s, 0.06 * s)], [0.98 * s, Bau.acht(0.26 * s, 0.26 * s, 0.08 * s)]], DK, Bau.METALL)
			for q in 3: b.facett(u, [[(-0.10 + q * 0.34) * s, Bau.acht((0.36 - q * 0.02) * s, (0.38 - q * 0.02) * s, 0.11 * s)], [(0.20 + q * 0.34) * s, Bau.acht((0.31 - q * 0.02) * s, (0.33 - q * 0.02) * s, 0.10 * s)]], PZ if q == 1 else f1, Bau.METALL if q == 1 else Bau.LACK)
		"amboss_b":
			b.facett(u, [[-0.40 * s, Bau.acht(0.28 * s, 0.28 * s, 0.09 * s)], [0.06 * s, Bau.acht(0.50 * s, 0.50 * s, 0.17 * s)], [0.72 * s, Bau.acht(0.58 * s, 0.56 * s, 0.19 * s)], [0.98 * s, Bau.acht(0.48 * s, 0.46 * s, 0.16 * s)]], f1); b.front(F * _an(Vector3(0, 0.56 * s, -0.36 * s), Basis(Vector3.RIGHT, -PI / 2)), [[-0.30 * s, -0.44 * s, 0.05 * s, 0], [0.30 * s, -0.44 * s, 0.05 * s, 0], [0.42 * s, 0.36 * s, 0.05 * s, 0], [-0.42 * s, 0.36 * s, 0.05 * s, 0]], f2)
			b.riss(F * _an(Vector3(x * 0.57 * s, 0, 0)), [[0.0, 0.08 * s, 0.03 * s], [-0.80 * s, 0.08 * s, 0.05 * s], [-0.80 * s, -0.06 * s, 0.05 * s], [0.0, -0.06 * s, 0.03 * s]], licht, Bau.GLAS, 0.0, 2.8)
		"hochofen_a":
			b.facett(u, [[-0.42 * s, [[0.12 * s, -0.26 * s], [0.28 * s, 0.02 * s], [0.14 * s, 0.26 * s]]], [0.14 * s, [[0.24 * s, -0.40 * s], [0.46 * s, 0.04 * s], [0.22 * s, 0.46 * s]]], [0.98 * s, [[0.22 * s, -0.34 * s], [0.38 * s, 0.0], [0.20 * s, 0.36 * s]]]], f1); b.facett(u, [[0.50 * s, [[0.25 * s, -0.40 * s], [0.455 * s, 0.03 * s], [0.225 * s, 0.445 * s]]], [0.58 * s, [[0.25 * s, -0.40 * s], [0.45 * s, 0.03 * s], [0.225 * s, 0.44 * s]]]], licht, Bau.GLAS, 0.0, 2.6)
		"hochofen_b":
			b.dreh(u, [[0.20 * s, -0.34 * s], [0.34 * s, -0.24 * s], [0.38 * s, 0.20 * s], [0.38 * s, 0.70 * s], [0.30 * s, 0.98 * s]], f1, Bau.LACK, 18); _ring(u, 0.37 * s, 0.10 * s, 0.09 * s, f2); _ring(u, 0.37 * s, 0.66 * s, 0.09 * s, f2); b.dreh(u, [[0.385 * s, 0.30 * s], [0.40 * s, 0.34 * s], [0.40 * s, 0.42 * s], [0.385 * s, 0.46 * s]], licht, Bau.GLAS, 18, 2.4)
		"funke": b.loft(u, [[-0.30 * s, 0.14 * s, 0.14 * s, 0, 0, 2.2], [0.20 * s, 0.32 * s, 0.34 * s, 0, 0, 2.2], [0.98 * s, 0.22 * s, 0.22 * s, 0, 0, 2.2]], f1, Bau.LACK, 14, 0.04 * s); _ring(u, 0.25 * s, 0.72 * s, 0.09 * s, f2, Bau.LACK, 14)
		"zange_a": b.loft(u, [[-0.30 * s, 0.20 * s, 0.20 * s, 0, 0, 2.2], [0.24 * s, 0.38 * s, 0.36 * s, 0, 0, 2.2], [0.98 * s, 0.28 * s, 0.28 * s, 0, 0, 2.2]], f1, Bau.LACK, 16, 0.05 * s); _ring(u, 0.33 * s, 0.46 * s, 0.09 * s, f2, Bau.LACK, 16)
		"esse":
			for q in [-1.0, 1.0]: b.stab(F * Vector3(q * 0.17 * s, 0.12 * s, 0.20 * s), F * Vector3(q * 0.17 * s, 0.12 * s, -0.95 * s), 0.07 * s, ST, Bau.METALL, 8)
			b.stab(F * Vector3(0, -0.17 * s, 0.10 * s), F * Vector3(0, -0.17 * s, -0.95 * s), 0.08 * s, DK, Bau.METALL, 8); b.facett(u, [[0.40 * s, Bau.acht(0.32 * s, 0.32 * s, 0.10 * s)], [0.96 * s, Bau.acht(0.36 * s, 0.36 * s, 0.11 * s)]], f1); b.riss(F * _an(Vector3(0, 0.30 * s, 0)), [[0.42 * s, 0.10 * s, 0.05 * s], [0.0, 0.08 * s, 0.20 * s], [-0.40 * s, 0.04 * s, 0.24 * s], [-0.40 * s, -0.04 * s, 0.24 * s], [0.0, 0.0, 0.20 * s]], f2)
		"walze":
			b.dreh(u, [[0.22 * s, -0.36 * s], [0.36 * s, -0.28 * s], [0.40 * s, 0.30 * s], [0.40 * s, 0.98 * s]], f1, Bau.LACK, 18)
			for q in 3: _ring(u, 0.395 * s, (0.10 + q * 0.32) * s, 0.07 * s, f2, Bau.METALL)
# Leerer Armplatz: eine Faust statt eines Stummels
func _arm(p: Vector3, x: float, s: float, art: String, i: int) -> void:
	super(p, x, s, art, i)
	if art != "": return
	var g: float = s * (1.35 if ra == "amboss_b" else 1.0); var F := Transform3D(Basis().scaled(Vector3.ONE * g), (masse["ell%d" % i] as Vector3) + Vector3(0, 0, -1.02 * s))
	b.facett(F * _vorn(), [[-0.06, Bau.acht(0.24, 0.26, 0.07)], [0.16, Bau.acht(0.33, 0.30, 0.08)], [0.50, Bau.acht(0.34, 0.29, 0.08)]], DK, Bau.METALL)
	for q in 4: b.riss(F * _an(Vector3((q - 1.5) * 0.172, 0, 0)), [[-0.34, 0.30, 0.075], [-0.68, 0.30, 0.078], [-0.80, 0.18, 0.078], [-0.80, -0.14, 0.078], [-0.66, -0.26, 0.075], [-0.46, -0.26, 0.075], [-0.46, 0.10, 0.075]], f2 if q % 2 == 0 else f1)
	b.riss(F * _an(Vector3(-x * 0.36, -0.04, 0), Basis(Vector3.UP, x * 0.22)), [[-0.14, 0.10, 0.07], [-0.56, 0.08, 0.07], [-0.70, -0.04, 0.06], [-0.56, -0.14, 0.07], [-0.14, -0.12, 0.07]], f1)

# ================================================================ Beine
const MASS := {"stiefel": [0.60, 0.62, 0.30, 0.10, 0.535], "lamelle": [0.58, 0.50, 0.26, 0.12, 0.535], "gestell": [0.50, 0.46, 0.20, 0.16, 0.545], "saeule": [0.66, 0.56, 0.18, 0.02, 0.53], "sprung": [0.62, 0.42, 0.55, -0.55, 0.80]}      # Hueftweite, Knoechelhoehe, Spreizung, Versatz nach hinten, Gliedlaenge
func _zweibein(hy: float, s: float, r: float, o: Dictionary) -> void:
	if not MASS.has(stil): super(hy, s, r, o); return
	var M: Array = MASS[stil]; var g := T(Vector3(0, hy, 0))
	if stil in ["saeule", "sprung", "gestell"]: b.loft(g, [[-0.56 * s, 0.26 * r, 0.26 * r, 0, 0, 2.3], [-0.30 * s, 0.50 * r, 0.44 * r, 0, 0, 2.4], [-0.02, 0.52 * r, 0.46 * r, 0, 0, 2.4]], DK, Bau.METALL, 14)
	else: b.facett(g, [[-0.58 * s, Bau.acht(0.26 * r, 0.26 * r, 0.06)], [-0.34 * s, Bau.acht(0.46 * r, 0.42 * r, 0.12)], [-0.02, Bau.acht(0.58 * r, 0.50 * r, 0.14)]], DK, Bau.METALL)
	match stil:
		"stiefel": b.front(T(Vector3(0, hy, -0.50 * r)), [[-0.30 * s, 0.02, 0.09, 0], [0.30 * s, 0.02, 0.09, 0], [0.36 * s, -0.34 * s, 0.09, -0.06], [0.12 * s, -0.80 * s, 0.07, 0.04], [-0.12 * s, -0.80 * s, 0.07, 0.04], [-0.36 * s, -0.34 * s, 0.09, -0.06]], f2)
		"gestell": b.front(T(Vector3(0, hy, -0.44 * r)), [[-0.26 * s, 0.0, 0.05, 0], [0.26 * s, 0.0, 0.05, 0], [0.20 * s, -0.86 * s, 0.03, -0.02], [-0.20 * s, -0.86 * s, 0.03, -0.02]], Color(0.20, 0.10, 0.05), 1.0, Bau.GUMMI)      # Lederschurz
		"saeule": b.platte(g, [[0.0, 0.58 * r, 0.54 * r, 0, 0, 2.3, -128, -52], [-0.26 * s, 0.56 * r, 0.57 * r, 0, 0, 2.3, -126, -54], [-0.52 * s, 0.50 * r, 0.56 * r, 0, 0, 2.3, -122, -58]], f2, 0.08 * s, 0.03, 8)
	masse.fy = M[1] * s; masse.haft = []; masse.heim = []; masse.kipp = 0.35 if stil == "sprung" else 1.0
	var vor := Vector3(0, 0, 1) if stil == "sprung" else Vector3(0, 0, -1)
	if stil == "sprung": masse.knie = vor
	for i in 2:
		var x := -1.0 if i == 0 else 1.0; var h := Vector3(x * (M[0] * r + 0.10 * s), hy - 0.24 * s, 0.0); var a := Vector3(x * (M[0] * r + (0.10 + M[2]) * s), masse.fy, M[3] * s)
		var l: float = h.distance_to(a) * M[4]; masse.l = l; masse.haft.append(h - Vector3(0, hy, 0)); masse.heim.append(a)
		_bein(i, h, knie(h, a, l, l, vor), a, s, x); K("fuss%d" % i, Transform3D(Basis(), a)); _fuss(a, s, 0.0)
func _bein(i: int, h: Vector3, k: Vector3, a: Vector3, s: float, x: float) -> void:      # wie im Grundbau, aber die Hydraulik endet wirklich am Schenkel
	if not MASS.has(stil): super(i, h, k, a, s, x); return
	var o := t * Bau.zw(k, h); o.origin = t * h; var un := t * Bau.zw(a, k); un.origin = t * k; var lo := h.distance_to(k); var lu := a.distance_to(k); var duenn := stil in ["sprung", "gestell"]
	var ko := K("ober%d" % i, o); _ober(o, lo, s, x); _gelenk(h, (0.34 if duenn else 0.40) * s, 0.78 * s)
	var ku := K("unter%d" % i, un); _unter(un, lu, s, x); _gelenk(k, (0.23 if duenn else 0.29) * s, (0.50 if duenn else 0.72) * s); _gelenk(a, (0.16 if duenn else 0.22) * s, (0.38 if duenn else 0.56) * s, Vector3.RIGHT, false)
	b.knochen(ko)
	if stil == "sprung": return
	if not duenn:
		for q in [-0.15, 0.15]: b.kolben(o * Vector3(q * s, -lo * 0.55, 0.34 * s), un * Vector3(q * s, -lu * 0.30, 0.34 * s), 0.075 * s, ku)
	if det > 0: var vt: float = {"stiefel": 0.40, "lamelle": 0.38, "saeule": 0.36, "gestell": 0.24}[stil]; b.knochen(nr["unten"]); b.kolben(t * (h + Vector3(-x * 0.42 * s, 0.16 * s, -0.36 * s)), o * Vector3(-x * 0.10 * s, -lo * 0.40, -vt * s), 0.07 * s, ko); b.knochen(ko)
func _ober(G: Transform3D, l: float, s: float, x: float) -> void:
	match stil:
		"stiefel":
			b.facett(G, [[0.10 * s, _okt(0.24 * s, 0.28 * s)], [-l, _okt(0.20 * s, 0.24 * s)]], DK, Bau.METALL)
			b.facett(G, [[-0.06 * s, [[0.22 * s, -0.40 * s], [0.40 * s, -0.20 * s], [0.42 * s, 0.26 * s], [0.20 * s, 0.38 * s]]], [-l * 0.34, [[0.20 * s, -0.50 * s], [0.44 * s, -0.26 * s], [0.46 * s, 0.28 * s], [0.22 * s, 0.42 * s]]], [-l * 0.78, [[0.16 * s, -0.34 * s], [0.28 * s, -0.18 * s], [0.30 * s, 0.20 * s], [0.16 * s, 0.30 * s]]]], f1)
			b.riss(G * _an(Vector3(x * 0.46 * s, 0, 0)), [[-0.18 * s, -0.10 * s, 0.04 * s], [0.20 * s, -0.10 * s, 0.04 * s], [0.26 * s, -l * 0.36, 0.06 * s], [0.0, -l * 0.62, 0.03 * s], [-0.24 * s, -l * 0.36, 0.06 * s]], f2)
		"lamelle":
			b.facett(G, [[0.10 * s, _okt(0.22 * s, 0.26 * s)], [-l, _okt(0.20 * s, 0.22 * s)]], DK, Bau.METALL)
			for q in 3: var w: float = 0.36 + q * 0.03; b.facett(G, [[-l * (0.06 + q * 0.25), [[0.16 * s, -(w + 0.02) * s], [w * 0.86 * s, -0.18 * s], [w * 0.86 * s, 0.22 * s], [0.16 * s, w * s]]], [-l * (0.30 + q * 0.25), [[0.18 * s, -(w + 0.10) * s], [w * s, -0.20 * s], [w * s, 0.24 * s], [0.18 * s, (w + 0.06) * s]]]], PZ if q == 1 else f1, Bau.METALL if q == 1 else Bau.LACK)
		"gestell":
			for q in [-1.0, 1.0]: b.stab(G * Vector3(q * 0.16 * s, 0.05 * s, 0), G * Vector3(q * 0.13 * s, -l, 0), 0.075 * s, ST, Bau.METALL, 8)
			b.facett(G, [[-l * 0.16, _okt(0.32 * s, 0.30 * s)], [-l * 0.46, _okt(0.28 * s, 0.26 * s)]], f1); b.riss(G * _an(Vector3(0, 0, -0.24 * s)), [[0.0, 0.10 * s, 0.14 * s], [-0.16 * s, -0.10 * s, 0.20 * s], [-0.12 * s, -l * 0.66, 0.10 * s], [0.0, -l * 0.66, 0.10 * s]], f2)
			b.kolben(G * Vector3(x * 0.30 * s, -l * 0.30, 0.10 * s), G * Vector3(x * 0.24 * s, -l * 0.94, 0.06 * s), 0.06 * s)
		"saeule":
			b.dreh(G, [[0.20 * s, -l], [0.26 * s, -l * 0.84], [0.40 * s, -l * 0.74], [0.44 * s, -l * 0.30], [0.36 * s, -l * 0.04], [0.24 * s, 0.10 * s]], f1, Bau.LACK, 18)
			for q in [0.30, 0.64]: _ring(G, 0.425 * s, -l * q, 0.075 * s, f2, Bau.METALL)
		"sprung":
			b.loft(G, [[0.14 * s, 0.14 * s, 0.18 * s, 0, 0, 2.2], [-l * 0.22, 0.32 * s, 0.46 * s, 0, 0.05 * s, 2.2], [-l * 0.52, 0.23 * s, 0.32 * s, 0, 0.02 * s, 2.2], [-l, 0.10 * s, 0.13 * s, 0, 0, 2.2]], f1, Bau.LACK, 14)
			for q in 4: b.riss(G * _an(Vector3(x * (0.27 - q * 0.035) * s, 0, 0.04 * s)), [[-(0.34 - q * 0.05) * s, -l * (0.08 + q * 0.13), 0.05 * s], [0.0, -l * (0.17 + q * 0.13), 0.06 * s], [(0.34 - q * 0.05) * s, -l * (0.08 + q * 0.13), 0.05 * s], [(0.34 - q * 0.05) * s, -l * (0.13 + q * 0.13), 0.05 * s], [0.0, -l * (0.22 + q * 0.13), 0.06 * s], [-(0.34 - q * 0.05) * s, -l * (0.13 + q * 0.13), 0.05 * s]], f2)
		"krebs":
			b.loft(G, [[0.05 * s, 0.22 * s, 0.24 * s, 0, 0, 2.2], [-l * 0.40, 0.36 * s, 0.40 * s, 0, 0, 2.2], [-l, 0.22 * s, 0.24 * s, 0, 0, 2.2]], f1, Bau.LACK, 14, 0.04 * s); b.loft(G, [[-l * 0.30, 0.37 * s, 0.41 * s, 0, 0, 2.2], [-l * 0.48, 0.38 * s, 0.42 * s, 0, 0, 2.2]], f2, Bau.LACK, 14)
		_: super(G, l, s, x)
func _unter(G: Transform3D, l: float, s: float, x: float) -> void:
	match stil:
		"stiefel":      # Schienbein wird nach unten breiter wie ein Stiefelschaft
			b.facett(G, [[0.0, _okt(0.20 * s, 0.22 * s)], [-l, _okt(0.18 * s, 0.20 * s)]], DK, Bau.METALL)
			b.facett(G, [[-0.16 * s, [[0.16 * s, -0.36 * s], [0.30 * s, -0.18 * s], [0.32 * s, 0.24 * s], [0.18 * s, 0.34 * s]]], [-l * 0.46, [[0.24 * s, -0.54 * s], [0.46 * s, -0.24 * s], [0.48 * s, 0.34 * s], [0.26 * s, 0.56 * s]]], [-l * 1.02, [[0.30 * s, -0.66 * s], [0.58 * s, -0.30 * s], [0.60 * s, 0.40 * s], [0.34 * s, 0.70 * s]]]], f1)
			b.facett(G * _an(Vector3(0, 0, -0.08 * s)), [[-0.44 * s, [[0.08 * s, -0.50 * s], [0.18 * s, -0.36 * s], [0.18 * s, -0.24 * s]]], [-0.02 * s, [[0.14 * s, -0.48 * s], [0.30 * s, -0.24 * s], [0.30 * s, -0.08 * s]]], [0.34 * s, [[0.10 * s, -0.44 * s], [0.20 * s, -0.26 * s], [0.20 * s, -0.14 * s]]]], f2)
			b.riss(G * _an(Vector3(x * 0.53 * s, 0, 0), Basis(Vector3.BACK, x * 0.10)), [[-0.10 * s, -l * 0.42, 0.04 * s], [0.30 * s, -l * 0.42, 0.04 * s], [0.40 * s, -l * 0.92, 0.05 * s], [-0.16 * s, -l * 0.92, 0.05 * s]], f2)
			b.riss(G, [[-0.56 * s, -l * 0.56, 0.06 * s], [-0.63 * s, -l * 0.56, 0.06 * s], [-0.70 * s, -l * 0.90, 0.09 * s], [-0.62 * s, -l * 0.90, 0.09 * s]], licht, Bau.GLAS, 0.0, 2.6)
			for q in [-1.0, 1.0]: b.dreh(G * _an(Vector3(q * 0.20 * s, -l * 0.62, 0.62 * s), Basis(Vector3.RIGHT, PI - 0.24)), [[0.12 * s, -0.22 * s], [0.15 * s, 0.10 * s], [0.18 * s, 0.30 * s], [0.13 * s, 0.30 * s]], ST, Bau.METALL, 10)
		"lamelle":
			b.facett(G, [[0.0, _okt(0.20 * s, 0.22 * s)], [-l, _okt(0.18 * s, 0.20 * s)]], DK, Bau.METALL)
			b.facett(G, [[-0.10 * s, [[0.14 * s, -0.38 * s], [0.30 * s, -0.16 * s], [0.32 * s, 0.22 * s], [0.16 * s, 0.32 * s]]], [-l * 0.40, [[0.16 * s, -0.44 * s], [0.38 * s, -0.18 * s], [0.40 * s, 0.28 * s], [0.18 * s, 0.46 * s]]], [-l * 0.94, [[0.13 * s, -0.36 * s], [0.27 * s, -0.16 * s], [0.28 * s, 0.20 * s], [0.14 * s, 0.32 * s]]]], f1)
			for q in [-1.0, 0.0, 1.0]: b.riss(G * Transform3D(Basis(Vector3.UP, -q * 0.62), O), [[-0.36 * s, 0.10 * s, 0.06 * s], [-0.47 * s, -0.08 * s, 0.07 * s], [-0.53 * s, -l * 0.40, 0.06 * s], [-0.42 * s, -l * 0.90, 0.05 * s], [-0.30 * s, -l * 0.86, 0.05 * s], [-0.36 * s, -l * 0.20, 0.06 * s]], f2)
		"gestell":
			for q in [-1.0, 1.0]: b.stab(G * Vector3(q * 0.13 * s, 0, 0.02 * s), G * Vector3(q * 0.10 * s, -l, 0), 0.065 * s, ST, Bau.METALL, 8)
			b.riss(G, [[-0.20 * s, 0.24 * s, 0.10 * s], [-0.40 * s, 0.02 * s, 0.22 * s], [-0.34 * s, -l * 0.40, 0.26 * s], [-0.24 * s, -l * 0.86, 0.18 * s], [-0.12 * s, -l * 0.84, 0.18 * s], [-0.14 * s, -l * 0.10, 0.22 * s]], f1); b.riss(G, [[-0.41 * s, -0.08 * s, 0.07 * s], [-0.46 * s, -0.12 * s, 0.07 * s], [-0.38 * s, -l * 0.66, 0.05 * s], [-0.32 * s, -l * 0.66, 0.05 * s]], f2)
			b.kolben(G * Vector3(0, -l * 0.12, 0.24 * s), G * Vector3(0, -l * 0.94, 0.16 * s), 0.09 * s)
		"saeule":
			b.dreh(G, [[0.24 * s, -l], [0.44 * s, -l * 0.96], [0.52 * s, -l * 0.82], [0.50 * s, -l * 0.34], [0.36 * s, -l * 0.10], [0.24 * s, 0.0]], f1, Bau.LACK, 20)
			for q in [0.40, 0.80]: _ring(G, 0.505 * s, -l * q, 0.08 * s, f2, Bau.METALL, 20)
			b.platte(G, [[0.24 * s, 0.22 * s, 0.34 * s, 0, 0, 2.2, -148, -32], [0.0, 0.36 * s, 0.44 * s, 0, 0, 2.2, -152, -28], [-0.34 * s, 0.30 * s, 0.46 * s, 0, 0, 2.2, -132, -48]], f2, 0.08 * s, 0.03 * s, 8); b.kasten(G * _an(Vector3(0, -l * 0.60, -0.52 * s)), Vector3(0.10 * s, 0.24 * s, 0.06 * s), licht, Bau.GLAS, 0.0, 2.8)
		"sprung":
			b.zug(G, [[Vector3(0, 0.10 * s, 0), 0.10 * s, 0.13 * s], [Vector3(0, -l * 0.30, -0.06 * s), 0.13 * s, 0.17 * s], [Vector3(0, -l, 0), 0.07 * s, 0.08 * s]], Vector3.RIGHT, f1, Bau.LACK, 8, 2.6)
			for q in 4: b.riss(G, [[0.06 * s, -l * (0.24 + q * 0.17), 0.03 * s], [0.30 * s, -l * (0.28 + q * 0.17), 0.01 * s], [0.05 * s, -l * (0.33 + q * 0.17), 0.03 * s]], f2)
		"krebs":      # laeuft spitz zu und endet als Dorn
			b.zug(G, [[Vector3(0, 0.10 * s, 0), 0.20 * s, 0.22 * s], [Vector3(0, -l * 0.30, -0.10 * s), 0.27 * s, 0.30 * s], [Vector3(0, -l * 0.72, -0.05 * s), 0.17 * s, 0.19 * s], [Vector3(0, -l - 0.24 * s, 0), 0.04 * s, 0.05 * s]], Vector3.RIGHT, f1, Bau.LACK, 12, 2.3)
			b.zug(G, [[Vector3(0, -l * 0.62, -0.075 * s), 0.21 * s, 0.23 * s], [Vector3(0, -l * 0.76, -0.045 * s), 0.17 * s, 0.19 * s]], Vector3.RIGHT, f2, Bau.LACK, 12, 2.3)
		_: super(G, l, s, x)
func _fuss(a: Vector3, s: float, hebt := 0.0) -> void:
	var g := T(a); var u: float = -a.y
	match stil:
		"stiefel":
			b.riss(g, [[0.66 * s, u, 0.44 * s], [0.66 * s, u + 0.18 * s, 0.44 * s], [-1.0 * s, u + 0.18 * s, 0.40 * s], [-1.10 * s, u, 0.40 * s]], GU, Bau.GUMMI); b.riss(g, [[0.60 * s, u + 0.16 * s, 0.42 * s], [0.46 * s, u + 0.52 * s, 0.34 * s], [-0.30 * s, u + 0.60 * s, 0.34 * s], [-0.94 * s, u + 0.36 * s, 0.36 * s], [-1.02 * s, u + 0.16 * s, 0.37 * s]], f1); b.riss(g, [[-0.62 * s, u + 0.52 * s, 0.24 * s], [-1.02 * s, u + 0.36 * s, 0.26 * s], [-1.14 * s, u + 0.14 * s, 0.26 * s], [-0.80 * s, u + 0.30 * s, 0.26 * s]], f2)
		"lamelle":
			b.riss(g, [[0.40 * s, u, 0.24 * s], [0.40 * s, u + 0.26 * s, 0.22 * s], [0.14 * s, 0.10 * s, 0.18 * s], [-0.18 * s, 0.10 * s, 0.18 * s], [-0.42 * s, u + 0.32 * s, 0.26 * s], [-0.52 * s, u, 0.28 * s]], f1)
			for q in [-1.0, 1.0]: b.riss(g * _an(Vector3(q * 0.17 * s, 0, 0), Basis(Vector3.UP, -q * 0.08)), [[-0.44 * s, u, 0.13 * s], [-0.40 * s, u + 0.32 * s, 0.13 * s], [-0.86 * s, u + 0.20 * s, 0.12 * s], [-1.06 * s, u, 0.09 * s]], f2)
		"gestell":
			b.dreh(g, [[0.24 * s, u + 0.08 * s], [0.26 * s, u + 0.24 * s], [0.13 * s, 0.02 * s]], DK, Bau.METALL, 12)
			for w in [-0.42, 0.42, PI]: b.riss(g * Transform3D(Basis(Vector3.UP, w), O), [[0.0, u, 0.12 * s], [0.0, u + 0.30 * s, 0.12 * s], [-0.52 * s, u + 0.18 * s, 0.14 * s], [-0.84 * s if w != PI else -0.60 * s, u, 0.10 * s]], f1 if w != PI else f2)
		"saeule":
			b.dreh(g * _an(Vector3(0, 0, -0.10 * s)), [[0.74 * s, u], [0.78 * s, u + 0.05 * s], [0.78 * s, u + 0.16 * s], [0.72 * s, u + 0.20 * s]], GU, Bau.GUMMI, 20); b.dreh(g * _an(Vector3(0, 0, -0.10 * s)), [[0.72 * s, u + 0.18 * s], [0.70 * s, u + 0.30 * s], [0.46 * s, u + 0.44 * s], [0.30 * s, -0.02 * s]], f1, Bau.LACK, 20)
			for w in [-0.5, 0.0, 0.5]: b.kasten(g * Transform3D(Basis(Vector3.UP, w), Vector3(0, u + 0.24 * s, -0.10 * s)) * _an(Vector3(0, 0, -0.68 * s)), Vector3(0.24 * s, 0.18 * s, 0.22 * s), f2)
		"sprung":
			b.dreh(g, [[0.01, -0.12 * s], [0.12 * s, 0.0], [0.01, 0.12 * s]], DK, Bau.METALL, 10)
			for w in [-0.36, 0.36]: b.riss(g * Transform3D(Basis(Vector3.UP, w), O), [[0.10 * s, 0.06 * s, 0.07 * s], [-0.36 * s, u + 0.22 * s, 0.09 * s], [-0.86 * s, u, 0.02 * s], [-0.30 * s, u, 0.09 * s], [0.06 * s, -0.10 * s, 0.07 * s]], f2)
			b.riss(g, [[-0.04 * s, 0.04 * s, 0.07 * s], [0.30 * s, u + 0.16 * s, 0.07 * s], [0.56 * s, u, 0.02 * s], [0.18 * s, u, 0.07 * s], [-0.06 * s, -0.12 * s, 0.07 * s]], f1)
		_: super(a, s, hebt)
func _vierbein(hy: float, s: float, r: float, o: Dictionary) -> void:
	if stil != "krebs": super(hy, s, r, o); return
	b.loft(T(Vector3(0, hy, 0)), [[-0.50 * s, 0.56 * r, 0.56 * r, 0, 0, 2.4], [-0.24 * s, 0.98 * r, 0.92 * r, 0, 0, 2.4], [-0.03, 0.76 * r, 0.72 * r, 0, 0, 2.4]], DK, Bau.METALL, 18, 0.06)
	masse.fy = 0.30 * s; masse.haft = []; masse.heim = []; masse.ri = []
	for i in 4:
		var x := -1.0 if i % 2 == 0 else 1.0; var z := -1.0 if i < 2 else 1.0; var ri := Vector3(x, 0, z * 0.58).normalized()
		var h := Vector3(x * 0.90 * r, hy - 0.22 * s, z * 0.62 * r); var a := h + ri * 2.45 * s; a.y = masse.fy; var k := h + ri * 1.35 * s + Vector3(0, 0.80 * s, 0); var qu := ri.cross(Vector3.UP)
		var G := t * Bau.zw(k, h, Vector3(0, 1, 0)); G.origin = t * h; var U := t * Bau.zw(a, k, ri); U.origin = t * k
		masse.haft.append(h - Vector3(0, hy, 0)); masse.heim.append(a); masse.ri.append(ri); masse.l = h.distance_to(k); masse.l2 = a.distance_to(k)
		K("ober%d" % i, G); _ober(G, masse.l, s * 0.92, x); _gelenk(h, 0.36 * s, 0.6 * s, Vector3.UP); K("unter%d" % i, U); _unter(U, masse.l2, s * 0.92, x); _gelenk(k, 0.27 * s, 0.62 * s, qu); K("fuss%d" % i, Transform3D(Basis(), a))
