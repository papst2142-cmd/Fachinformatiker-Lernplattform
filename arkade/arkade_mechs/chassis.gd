# Die verschiedenen Rahmen: eigener Rumpf, eigene Schultern, Arme und Beine. Knochen und Gelenke wie in MechBau.
extends "res://arkade/arkade_mechs/mechbau.gd"
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Entwurf = preload("res://arkade/arkade_mechs/entwurf.gd")
const MechBau = preload("res://arkade/arkade_mechs/mechbau.gd")
var ra := ""
var stil := ""
const O := Vector3.ZERO

func baue(o: Dictionary) -> void:
	ra = o.rahmen; stil = RAHMEN[ra].get("bein", ""); super(o)

func _taille(hy: float, r: float) -> void:      # Drehkranz passt zur Form des Rahmens
	var g := T(Vector3(0, hy, 0))
	match ra:
		"feile": b.facett(g, [[-0.10, Bau.acht(0.30 * r, 0.46 * r, 0.10)], [0.06, Bau.acht(0.40 * r, 0.62 * r, 0.14)], [0.20, Bau.acht(0.36 * r, 0.56 * r, 0.14)], [0.34, Bau.acht(0.22 * r, 0.34 * r, 0.08)]], DK, Bau.METALL)
		"meissel": b.facett(g, [[-0.12, [[0, -0.40 * r], [0.40 * r, -0.26 * r], [0.44 * r, 0.34 * r]]], [0.04, [[0, -0.66 * r], [0.60 * r, -0.36 * r], [0.62 * r, 0.44 * r]]], [0.18, [[0, -0.56 * r], [0.52 * r, -0.32 * r], [0.54 * r, 0.40 * r]]], [0.34, [[0, -0.30 * r], [0.30 * r, -0.24 * r], [0.32 * r, 0.30 * r]]]], DK, Bau.METALL)
		"amboss": b.facett(g, [[-0.14, Bau.acht(0.62 * r, 0.56 * r, 0.2)], [0.0, Bau.acht(0.78 * r, 0.72 * r, 0.24)], [0.22, Bau.acht(0.78 * r, 0.72 * r, 0.24)], [0.32, Bau.acht(0.62 * r, 0.56 * r, 0.2)]], ST, Bau.METALL)
		_: super(hy, r)

# ================================================================ Rumpf
func _bol(orte: Array, r: float, ri := Vector3(-90, 0, 0)) -> void:
	if det < 1: return
	var a := b.schatten; b.schatten = false; var fa := b.fein; b.fein = 0.375
	for p in orte: b.dreh(T(p, ri.x, ri.y, ri.z), [[r, -r * 0.3], [r * 0.9, r * 0.45], [0.001, r * 0.6]], ST, Bau.METALL, 16)
	b.schatten = a; b.fein = fa
func _duese(p: Vector3, r: float, rx := -65.0) -> void:
	b.dreh(T(p, 180.0 + rx), [[r * 0.6, -r * 0.8], [r * 0.85, 0.0], [r * 0.7, r * 0.6], [r, r * 1.5], [r * 0.86, r * 1.5]], ST, Bau.METALL, 12); b.dreh(T(p, 180.0 + rx), [[r * 0.8, r * 1.2], [0.01, r * 1.2]], Color(0.35, 0.72, 1.0), Bau.GLAS, 10, 3.5)

# Feile: schlanker Laeufer. Spitze Nase, Kanzel aus Glas, Schwanz als Gegengewicht, hohe Leitflossen
func _rumpf_feile(_o: Dictionary) -> void:
	b.riss(T(O), [[-0.55, 0.0, 0.26], [0.45, 0.0, 0.30], [0.62, 0.62, 0.38], [-0.80, 0.62, 0.30]], DK, Bau.METALL)
	b.riss(T(O), [[-2.55, 0.86, 0.06], [-1.45, 1.26, 0.27], [-0.30, 1.72, 0.44], [0.62, 1.80, 0.42], [1.12, 1.42, 0.34], [0.72, 0.60, 0.44], [-0.30, 0.42, 0.48], [-1.55, 0.62, 0.30]], f1)
	b.riss(T(O), [[-1.72, 1.13, 0.13], [-1.12, 1.52, 0.17], [-0.42, 1.80, 0.20], [-0.10, 1.76, 0.24], [-0.40, 1.60, 0.36], [-1.40, 1.20, 0.25]], licht, Bau.GLAS, 0.02, 0.35)
	b.riss(T(O), [[-2.40, 0.72, 0.05], [-1.5, 0.66, 0.33], [-0.45, 0.46, 0.50], [-0.60, 0.26, 0.36], [-1.60, 0.40, 0.16]], f2)
	for x in [-1.0, 1.0]:
		b.riss(T(Vector3(x * 0.50, 0, 0)), [[-1.55, 0.92, 0.03], [-0.55, 1.34, 0.12], [0.50, 1.42, 0.16], [0.80, 1.10, 0.12], [0.30, 0.78, 0.12], [-0.60, 0.78, 0.10]], f2)
		b.riss(T(Vector3(x * 0.30, 1.55, 0), 0, 0, -x * 28), [[0.05, 0.0, 0.05], [0.95, 1.20, 0.03], [1.42, 1.30, 0.02], [1.20, 0.55, 0.03], [0.95, 0.0, 0.05]], f1); b.riss(T(Vector3(x * 0.30, 1.55, 0), 0, 0, -x * 28), [[0.98, 0.94, 0.045], [1.05, 1.24, 0.045], [1.45, 1.34, 0.035], [1.36, 1.00, 0.04]], f2)
		_duese(Vector3(x * 0.27, 1.06, 1.02), 0.20, -70)
		if det > 0:
			b.zug(t, [[Vector3(x * 0.34, 0.10, 0.30), 0.045, 0.045], [Vector3(x * 0.56, 0.34, 0.62), 0.045, 0.045], [Vector3(x * 0.46, 0.80, 0.86), 0.045, 0.045]], Vector3.UP, KABEL, Bau.GUMMI, 6, 2.0); b.kolben(t * Vector3(x * 0.24, 0.05, -0.36), t * Vector3(x * 0.30, 0.60, -0.92), 0.055)
	b.riss(T(O), [[0.85, 1.42, 0.13], [1.90, 1.26, 0.07], [2.45, 1.44, 0.03], [2.30, 1.10, 0.05], [0.85, 0.88, 0.15]], DK, Bau.METALL); b.riss(T(O), [[1.35, 1.38, 0.13], [1.80, 1.31, 0.11], [1.80, 1.02, 0.11], [1.35, 1.0, 0.13]], f1)
	if det > 0: b.bild(T(Vector3(0.0, 0.0, 0.0)) * _seite(1.0, Vector3(0.625, 1.10, 0.1)), Vector2(0.55, 0.28), 0, Color(0.85, 0.83, 0.76)); b.bild(T(O) * _seite(-1.0, Vector3(-0.625, 1.10, 0.1)), Vector2(0.55, 0.28), 0, Color(0.85, 0.83, 0.76))
	punkte["kopf"] = t * Vector3(0, 2.6, 0)
func _seite(x: float, p: Vector3) -> Transform3D: return Transform3D(Basis(Vector3.UP, -x * PI / 2), p)

# Meissel: hoher Ritter aus scharfen Flaechen, Kiel in der Brust, Helm mit Kamm, Klingen im Ruecken
func _rumpf_meissel(_o: Dictionary) -> void:
	b.facett(T(O), [[0.0, Bau.acht(0.40, 0.34, 0.12)], [0.30, Bau.acht(0.34, 0.30, 0.10)], [0.70, Bau.acht(0.52, 0.44, 0.14)]], DK, Bau.METALL)
	for i in 3: b.facett(T(Vector3(0, 0.02 + i * 0.17, 0)), [[0.0, [[0, -0.52 - 0.05 * i], [0.34 + 0.05 * i, -0.30], [0.36 + 0.05 * i, 0.10]]], [0.13, [[0, -0.58 - 0.06 * i], [0.38 + 0.05 * i, -0.33], [0.40 + 0.05 * i, 0.10]]]], f2)
	b.facett(T(O), [[0.52, [[0, -0.72], [0.50, -0.40], [0.58, 0.30], [0.30, 0.56]]], [1.16, [[0, -1.30], [0.96, -0.62], [1.22, 0.22], [0.70, 0.74]]], [1.72, [[0, -0.98], [0.98, -0.46], [1.20, 0.26], [0.66, 0.70]]], [1.96, [[0, -0.42], [0.48, -0.26], [0.60, 0.24], [0.34, 0.50]]]], f1)
	for x in [-1.0, 1.0]:
		b.front(T(Vector3(x * 0.56, 1.30, -0.98), 0, -x * 34, 0) , [[-0.34, -0.42, 0.05, 0], [0.30, -0.26, 0.05, 0.02], [0.44, 0.22, 0.05, 0.02], [-0.30, 0.34, 0.05, 0.05]], f2, x)      # Brustschilde
		b.riss(T(Vector3(x * 0.62, 1.70, 0.12), 0, 0, -x * 20), [[-0.62, 0.0, 0.10], [-0.38, 0.62, 0.05], [0.30, 0.86, 0.04], [0.52, 0.0, 0.12]], f2)      # Kragen
		b.riss(T(Vector3(x * 0.48, 1.74, 0.76), 0, 0, x * 13), [[-0.10, 0.10, 0.24], [0.16, 0.06, 0.26], [0.62, -1.55, 0.10], [0.50, -1.80, 0.05], [0.18, -1.05, 0.20]], f1)      # Rueckenklingen
		b.riss(T(Vector3(x * 0.20, 1.0, 0)), [[-1.25, 0.12, 0.022], [-1.02, 0.64, 0.022], [-0.90, 0.60, 0.022], [-1.10, 0.10, 0.022]], licht, Bau.GLAS, 0.0, 3.2)
		_duese(Vector3(x * 0.30, 0.95, 0.72), 0.17, -60)
		if det > 0: b.kolben(t * Vector3(x * 0.36, 0.0, 0.20), t * Vector3(x * 0.56, 0.72, 0.30), 0.06); b.zug(t, [[Vector3(x * 0.30, 0.04, -0.20), 0.045, 0.045], [Vector3(x * 0.60, 0.30, -0.12), 0.045, 0.045], [Vector3(x * 0.62, 0.66, 0.0), 0.045, 0.045]], Vector3.UP, KABEL, Bau.GUMMI, 6, 2.0)
	_bol([Vector3(0.50, 1.62, -0.82), Vector3(-0.50, 1.62, -0.82)], 0.045)
	b.facett(T(O), [[1.94, Bau.acht(0.20, 0.20, 0.06)], [2.14, Bau.acht(0.17, 0.17, 0.05)]], DK, Bau.METALL)
	b.facett(T(Vector3(0, 2.08, -0.08)), [[0.0, [[0, -0.34], [0.15, -0.22], [0.18, 0.18], [0.10, 0.26]]], [0.30, [[0, -0.50], [0.25, -0.24], [0.27, 0.20], [0.14, 0.32]]], [0.62, [[0, -0.28], [0.17, -0.12], [0.18, 0.18], [0.08, 0.28]]]], f1)
	for x in [-1.0, 1.0]: b.front(T(Vector3(x * 0.13, 2.36, -0.44), 0, -x * 46, x * 10), [[-0.10, -0.035, 0.02, 0], [0.17, -0.01, 0.02, 0], [0.17, 0.05, 0.02, 0], [-0.10, 0.035, 0.02, 0]], licht, x, Bau.GLAS, 0.0, 5.0)
	b.riss(T(O), [[-0.52, 2.44, 0.035], [-0.20, 2.92, 0.03], [0.52, 3.16, 0.015], [0.30, 2.60, 0.04]], f2)
	b.riss(T(O), [[-0.62, 2.10, 0.03], [-0.60, 2.34, 0.05], [-0.40, 2.36, 0.12], [-0.38, 2.10, 0.10]], f2)
	punkte["kopf"] = t * Vector3(0, 3.3, 0)

# Amboss: flacher, breiter Klotz ohne Kopf. Sehschlitz unter einer dicken Deckplatte, Horn nach vorn
func _rumpf_amboss(_o: Dictionary) -> void:
	b.facett(T(O), [[0.0, Bau.acht(0.62, 0.56, 0.16)], [0.34, Bau.acht(0.86, 0.80, 0.2)]], DK, Bau.METALL)
	b.facett(T(O), [[0.20, [[0.78, -1.00], [1.12, -0.70], [1.16, 0.80], [0.85, 1.05]]], [0.72, [[1.02, -1.56], [1.42, -1.05], [1.46, 0.95], [1.05, 1.24]]], [1.14, [[0.92, -1.12], [1.32, -0.76], [1.40, 0.92], [1.0, 1.18]]], [1.30, [[0.80, -0.96], [1.16, -0.66], [1.24, 0.86], [0.9, 1.10]]]], f1)
	b.facett(T(O), [[1.30, Bau.acht(0.98, 0.76, 0.2, 0.05)], [1.42, Bau.acht(1.44, 1.06, 0.30, 0.05)], [1.66, Bau.acht(1.44, 1.06, 0.30, 0.05)], [1.76, Bau.acht(1.30, 0.92, 0.26, 0.05)]], f2)
	b.riss(T(O), [[-1.98, 1.60, 0.10], [-0.95, 1.70, 0.44], [-0.95, 1.38, 0.44], [-1.80, 1.44, 0.10]], f2)      # Horn des Ambosses
	b.riss(T(O), [[-1.18, 1.17, 0.86], [-1.13, 1.27, 0.84], [-0.90, 1.28, 0.84], [-0.90, 1.15, 0.86]], licht, Bau.GLAS, 0.0, 3.6)
	for i in 5: b.kasten(T(Vector3((i - 2) * 0.36, 0.95, -1.37), -36), Vector3(0.28, 0.36, 0.09), GU, Bau.GUMMI, 0.03)      # Kettenglieder als Zusatzschutz
	for x in [-1.0, 1.0]:
		b.kasten(T(Vector3(x * 1.06, 0.62, -1.42), 0, -x * 30), Vector3(0.30, 0.22, 0.20), DK, Bau.METALL); b.kasten(T(Vector3(x * 1.08, 0.62, -1.50), 0, -x * 30), Vector3(0.22, 0.14, 0.09), Color(1.0, 0.92, 0.74), Bau.GLAS, 0.01, 3.0)
		b.riss(T(Vector3(x * 1.40, 0.74, 0)), [[-0.66, -0.30, 0.08], [-0.66, 0.22, 0.10], [0.72, 0.26, 0.10], [0.72, -0.30, 0.08]], f1)
		b.rohr(T(Vector3(x * 0.92, 1.40, 1.12), 14), 0.13, 0.13, 1.3, ST, Bau.METALL, 10); b.rohr(T(Vector3(x * 0.92, 2.04, 1.29), 14), 0.17, 0.17, 0.26, DK, Bau.METALL, 10)
	b.facett(T(Vector3(0, 0.30, 1.16)), [[0.0, Bau.acht(0.56, 0.20, 0.08)], [0.12, Bau.acht(0.70, 0.32, 0.1)], [0.84, Bau.acht(0.70, 0.30, 0.1)], [0.96, Bau.acht(0.56, 0.20, 0.08)]], DK, Bau.METALL)
	for i in 4: b.kasten(T(Vector3(0, 0.50 + i * 0.16, 1.49)), Vector3(0.98, 0.06, 0.05), licht, Bau.GLAS, 0.0, 2.6)
	b.dreh(T(Vector3(0.42, 1.76, 0.25)), [[0.36, 0.0], [0.36, 0.10], [0.28, 0.16], [0.01, 0.18]], f1, Bau.LACK, 14); b.stab(t * Vector3(-0.72, 1.7, 0.6), t * Vector3(-0.80, 3.0, 0.75), 0.02, ST, Bau.METALL, 6)
	_bol([Vector3(-0.9, 1.54, -1.02), Vector3(0.9, 1.54, -1.02), Vector3(-0.6, 1.54, -1.02), Vector3(0.6, 1.54, -1.02)], 0.055)
	punkte["kopf"] = t * Vector3(0, 2.0, 0)

# Ramme: Stier. Buckel wie ein Nacken aus Muskeln, tief getragener Schaedel, Hoerner nach vorn
func _rumpf_ramme(_o: Dictionary) -> void:
	b.loft(T(O), [[0.0, 0.55, 0.50, 0, 0, 2.4], [0.34, 0.66, 0.60, 0, 0, 2.4]], DK, Bau.METALL, 14)
	b.loft(T(O), [[0.22, 0.70, 0.64, 0, 0, 2.3], [0.72, 1.10, 0.96, 0, 0.0, 2.3], [1.36, 1.38, 1.18, 0, 0.12, 2.2], [1.98, 1.22, 1.10, 0, 0.34, 2.2], [2.44, 0.76, 0.76, 0, 0.52, 2.1], [2.62, 0.30, 0.34, 0, 0.60, 2.0]], DK, Bau.METALL, 18, 0.0)
	var N := [[1.10, 1.42, 1.24, 0, 0.08, 2.2], [1.60, 1.42, 1.24, 0, 0.20, 2.2], [2.02, 1.24, 1.14, 0, 0.36, 2.2], [2.42, 0.86, 0.86, 0, 0.50, 2.1], [2.66, 0.36, 0.42, 0, 0.60, 2.0]]
	for i in 3:      # Panzerringe ueber dem Buckel, wie Guertel eines Guerteltiers
		var RR := []
		for u in [0.0, 0.10, 0.88, 1.0]:
			var r := []
			for q in 6: r.append(lerpf(N[i][q], N[i + 1][q], u))
			r.append_array([-72 - i * 6, 252 + i * 6]); RR.append(r)
		b.platte(T(O), RR, f1, 0.08, 0.13 - 0.035 * i, 16)
	b.loft(T(O), [[2.36, 0.62, 0.70, 0, 0.50, 2.1], [2.66, 0.34, 0.42, 0, 0.58, 2.0]], f2, Bau.LACK, 14, 0.06)
	b.platte(T(O), [[0.40, 0.84, 0.80, 0, 0, 2.3, -150, -30], [0.78, 1.14, 1.04, 0, 0, 2.3, -158, -22], [1.12, 1.32, 1.18, 0, 0.04, 2.3, -154, -26]], f1, 0.09, 0.03, 12)
	# Schaedel
	var S := T(Vector3(0, 1.26, -1.12), 12)
	b.riss(S, [[0.30, 0.42, 0.40], [-0.42, 0.36, 0.42], [-0.98, -0.12, 0.27], [-1.06, -0.46, 0.24], [-0.88, -0.62, 0.22], [-0.10, -0.44, 0.34], [0.30, -0.36, 0.38]], f1)
	b.riss(S, [[-0.10, 0.44, 0.20], [-0.46, 0.42, 0.24], [-1.04, -0.10, 0.15], [-1.00, -0.18, 0.15], [-0.40, 0.26, 0.24]], f2)
	b.riss(S, [[-0.82, -0.30, 0.30], [-1.16, -0.34, 0.24], [-1.14, -0.58, 0.22], [-0.80, -0.56, 0.28]], DK, Bau.METALL)
	b.dreh(S * Transform3D(Basis(Vector3.RIGHT, 0.35), Vector3(0, -0.70, -1.10)), [[0.17, -0.03], [0.21, 0.0], [0.17, 0.03], [0.13, 0.0], [0.17, -0.03]], ST, Bau.METALL, 12)
	for x in [-1.0, 1.0]:
		b.front(S * Transform3D(Basis(Vector3.UP, -x * 1.02), Vector3(x * 0.385, 0.06, -0.55)), [[-0.15, -0.06, 0.03, 0], [0.15, -0.02, 0.03, 0], [0.13, 0.07, 0.03, 0], [-0.13, 0.03, 0.03, 0]], licht, x, Bau.GLAS, 0.0, 5.0)
		b.zug(S, [[Vector3(x * 0.30, 0.30, -0.10), 0.19, 0.19], [Vector3(x * 0.74, 0.40, -0.16), 0.17, 0.17], [Vector3(x * 1.08, 0.52, -0.46), 0.135, 0.135], [Vector3(x * 1.18, 0.72, -0.92), 0.09, 0.09], [Vector3(x * 1.08, 1.02, -1.30), 0.012, 0.012]], Vector3.UP, ST, Bau.METALL, 9, 2.0)
		b.dreh(S * Bau.zw(Vector3(x * 0.36, 0.31, -0.11), Vector3(x * 0.62, 0.37, -0.14)), [[0.20, -0.12], [0.245, -0.08], [0.23, 0.10], [0.19, 0.13]], f2, Bau.LACK, 12)
		b.dreh(T(Vector3(x * 0.62, 1.50, 1.36), -52, 0, 0), [[0.16, -0.30], [0.20, 0.10], [0.24, 0.50], [0.27, 0.86], [0.22, 0.86], [0.20, 0.50]], ST, Bau.METALL, 12)      # Auspuff
		if det > 0:
			b.zug(t, [[Vector3(x * 0.34, 0.96, -0.86), 0.05, 0.05], [Vector3(x * 0.60, 0.80, -1.20), 0.05, 0.05], [Vector3(x * 0.44, 0.86, -1.42), 0.05, 0.05]], Vector3.UP, KABEL, Bau.GUMMI, 6, 2.0)
			for q in [-0.36, 0.36]: b.kolben(t * Vector3(x * 0.50, -0.08, q), t * Vector3(x * 0.86, 0.66, q * 1.3), 0.07)
	if det > 0: b.bolzen(t, N, [[0.45, -40], [0.45, -140], [1.45, -46], [1.45, -134], [0.45, 60], [0.45, 120]], 0.12, 0.055)
	b.facett(T(Vector3(0, 0.40, 1.02)), [[0.0, Bau.acht(0.44, 0.24, 0.1)], [0.70, Bau.acht(0.56, 0.34, 0.12)]], DK, Bau.METALL)
	punkte["kopf"] = t * Vector3(0, 3.0, 0)

# Hochofen: Koloss. Genieteter Kessel mit Ofentuer, dicke Rohre, zwei Schornsteine
func _rumpf_hochofen(_o: Dictionary) -> void:
	b.dreh(T(O), [[0.55, -0.02], [0.74, 0.10], [0.98, 0.34], [1.14, 0.62]], DK, Bau.METALL, 20)
	b.dreh(T(O), [[1.10, 0.58], [1.20, 0.66], [1.26, 1.10], [1.22, 1.52], [1.04, 1.86], [0.78, 2.06], [0.44, 2.16], [0.01, 2.18]], f1, Bau.LACK, 22)
	for y in [[0.70, 1.23], [1.50, 1.24]]: b.dreh(T(Vector3(0, y[0], 0)), [[y[1], -0.10], [y[1] + 0.07, -0.08], [y[1] + 0.07, 0.08], [y[1], 0.10]], f2, Bau.METALL, 22)
	if det > 0:
		for y in [[0.70, 1.30], [1.50, 1.31]]:
			for i in 9: var w := deg_to_rad(-90 + (i - 4) * 30 + 15 * (1 if i >= 4 else -1)); b.kasten(T(Vector3(cos(w) * y[1], y[0], sin(w) * y[1]), 0, -rad_to_deg(w)), Vector3(0.06, 0.09, 0.09), ST, Bau.METALL, 0.0)
	# Ofentuer
	b.front(T(Vector3(0, 1.08, -1.24)), [[-0.62, -0.34, 0.16, 0], [0.62, -0.34, 0.16, 0], [0.62, 0.20, 0.16, 0], [0.36, 0.42, 0.16, 0.03], [-0.36, 0.42, 0.16, 0.03], [-0.62, 0.20, 0.16, 0]], DK, 1.0, Bau.METALL)
	b.front(T(Vector3(0, 1.08, -1.41)), [[-0.48, -0.24, 0.02, 0], [0.48, -0.24, 0.02, 0], [0.48, 0.16, 0.02, 0], [0.28, 0.33, 0.02, 0], [-0.28, 0.33, 0.02, 0], [-0.48, 0.16, 0.02, 0]], Color(1.0, 0.36, 0.06), 1.0, Bau.GLAS, 0.0, 4.2)
	for i in 5: b.kasten(T(Vector3((i - 2) * 0.19, 1.10, -1.46)), Vector3(0.055, 0.60 if absf(i - 2.0) < 1.5 else 0.44, 0.07), DK, Bau.METALL, 0.012)
	b.kasten(T(Vector3(0, 1.08, -1.49)), Vector3(1.0, 0.06, 0.06), DK, Bau.METALL, 0.012)
	for x in [-1.0, 1.0]:
		var c := Vector3(x * 0.62, 1.55, 0.78)
		b.dreh(T(c, 4, 0, -x * 5), [[0.34, -0.60], [0.34, 0.0], [0.27, 0.14], [0.25, 1.42]], DK, Bau.METALL, 14); b.dreh(T(c, 4, 0, -x * 5), [[0.255, 1.30], [0.36, 1.40], [0.36, 1.64], [0.26, 1.66], [0.24, 1.30]], f2, Bau.METALL, 14); b.dreh(T(c, 4, 0, -x * 5), [[0.26, 1.50], [0.01, 1.50]], Color(1.0, 0.36, 0.06), Bau.GLAS, 10, 2.5)
		b.dreh(T(c, 4, 0, -x * 5), [[0.255, 0.52], [0.285, 0.55], [0.285, 0.66], [0.255, 0.69]], f1, Bau.LACK, 14)
		b.zug(t, [[Vector3(x * 0.80, 0.42, -0.55), 0.13, 0.13], [Vector3(x * 1.30, 0.50, -0.55), 0.13, 0.13], [Vector3(x * 1.46, 0.86, -0.36), 0.13, 0.13], [Vector3(x * 1.42, 1.24, 0.20), 0.13, 0.13], [Vector3(x * 1.05, 1.36, 0.80), 0.13, 0.13]], Vector3.UP, ST, Bau.METALL, 9, 2.0)
	# kleiner Kopf: Schweisshelm, tief im Kessel
	b.facett(T(Vector3(0, 1.98, -0.52)), [[0.0, [[0.26, -0.30], [0.36, -0.10], [0.34, 0.34]]], [0.26, [[0.28, -0.40], [0.38, -0.14], [0.36, 0.34]]], [0.46, [[0.18, -0.24], [0.26, -0.08], [0.24, 0.28]]]], f2, Bau.METALL); b.kasten(T(Vector3(0, 2.18, -0.90), -4), Vector3(0.44, 0.08, 0.06), licht, Bau.GLAS, 0.0, 5.0)
	b.facett(T(Vector3(0, 0.62, 1.12)), [[0.0, Bau.acht(0.62, 0.26, 0.1)], [0.78, Bau.acht(0.68, 0.30, 0.1)]], DK, Bau.METALL)
	punkte["kopf"] = t * Vector3(0, 3.2, 0)

func _technik_rumpf(r: String) -> void:
	if stil == "" and r not in Entwurf.ARTEN: super(r)      # Nicos zehn Arten: keine Technik der alten Rahmen (Atlas faehrt ohne Beine, vorher Skriptfehler ohne Bild)

# ================================================================ Beine
func _zweibein(hy: float, s: float, r: float, o: Dictionary) -> void:
	if stil == "": super(hy, s, r, o); return
	var br: float = {"vogel": 0.50, "klinge": 0.60, "block": 0.72, "huf": 0.70}[stil] * r; var fy: float = {"vogel": 1.55, "klinge": 0.60, "block": 0.50, "huf": 0.52}[stil] * s; var weit: float = ({"vogel": 0.10, "klinge": 0.26, "block": 0.16, "huf": 0.22}[stil] + RAHMEN[ra].get("spreiz", 0.0)) * s
	var hint: float = {"vogel": 0.62, "klinge": 0.18, "block": 0.0, "huf": 0.12}[stil] * s
	b.facett(T(Vector3(0, hy, 0)), [[-0.58 * s, Bau.acht(0.26 * r, 0.26 * r, 0.06)], [-0.34 * s, Bau.acht(0.46 * r, 0.42 * r, 0.12)], [-0.02, Bau.acht(0.58 * r, 0.50 * r, 0.14)]], DK, Bau.METALL)
	match stil:
		"klinge":
			b.front(T(Vector3(0, hy, -0.52 * r)), [[-0.34 * s, 0.0, 0.05, 0], [0.34 * s, 0.0, 0.05, 0], [0.24 * s, -0.62 * s, 0.05, -0.06], [0.0, -1.25 * s, 0.03, 0.02], [-0.24 * s, -0.62 * s, 0.05, -0.06]], f2)
			for x in [-1.0, 1.0]: b.riss(T(Vector3(x * 0.86 * r, hy + 0.06, 0), 0, 0, x * 16), [[-0.36 * s, 0.0, 0.05], [0.44 * s, 0.0, 0.05], [0.62 * s, -0.98 * s, 0.03], [0.10 * s, -0.66 * s, 0.04]], f1)
		"block": b.front(T(Vector3(0, hy, -0.54 * r)), [[-0.44 * s, 0.02, 0.09, 0], [0.44 * s, 0.02, 0.09, 0], [0.36 * s, -0.62 * s, 0.09, 0.05], [-0.36 * s, -0.62 * s, 0.09, 0.05]], f2)
		"huf": b.platte(T(Vector3(0, hy, 0)), [[-0.02, 0.60 * r, 0.56 * r, 0, 0, 2.4, -140, -40], [-0.40 * s, 0.52 * r, 0.62 * r, 0, 0, 2.4, -130, -50], [-0.80 * s, 0.30 * r, 0.50 * r, 0, 0, 2.4, -120, -60]], f2, 0.08 * s, 0.03, 8)
		"vogel": b.riss(T(Vector3(0, hy, 0)), [[-0.70 * s, -0.10, 0.16 * s], [0.60 * s, -0.04, 0.22 * s], [0.95 * s, -0.42 * s, 0.10 * s], [-0.20 * s, -0.66 * s, 0.14 * s]], f1)
	masse.fy = fy; masse.haft = []; masse.heim = []; masse.kipp = 0.35 if stil == "vogel" else 1.0
	for i in 2:
		var x := -1.0 if i == 0 else 1.0; var h := Vector3(x * (br + 0.10 * s), hy - 0.24 * s, 0.0); var a := Vector3(x * (br + 0.10 * s + weit), fy, hint)
		var g: float = h.distance_to(a) * (0.62 if stil == "vogel" else 0.535); masse.l = g
		masse.haft.append(h - Vector3(0, hy, 0)); masse.heim.append(a)
		_bein(i, h, knie(h, a, g, g, Vector3(0, 0, -1)), a, s, x); K("fuss%d" % i, Transform3D(Basis(), a)); _fuss(a, s, 0.0)
func _okt(w: float, d: float, dz := 0.0) -> Array: return [[w * 0.55, dz - d], [w, dz - d * 0.45], [w, dz + d * 0.5], [w * 0.55, dz + d]]
func _ober(G: Transform3D, l: float, s: float, x: float) -> void:
	if stil == "" or not masse.has("kipp"): super(G, l, s, x); return
	match stil:
		"vogel":
			b.facett(G, [[0.12 * s, _okt(0.20 * s, 0.28 * s)], [-l * 0.40, _okt(0.26 * s, 0.42 * s, 0.05 * s)], [-l, _okt(0.13 * s, 0.17 * s)]], DK, Bau.METALL)
			b.riss(G * Transform3D(Basis(), Vector3(x * 0.20 * s, 0, 0)), [[-0.42 * s, 0.14 * s, 0.09 * s], [0.40 * s, 0.22 * s, 0.09 * s], [0.52 * s, -l * 0.34, 0.12 * s], [0.12 * s, -l * 0.86, 0.06 * s], [-0.20 * s, -l * 0.80, 0.06 * s], [-0.50 * s, -l * 0.30, 0.12 * s]], f1)
			b.riss(G * Transform3D(Basis(), Vector3(x * 0.31 * s, 0, 0)), [[-0.24 * s, -0.02 * s, 0.04 * s], [0.28 * s, 0.02 * s, 0.04 * s], [0.14 * s, -l * 0.50, 0.03 * s], [-0.16 * s, -l * 0.46, 0.03 * s]], f2)
		"klinge":
			b.facett(G, [[0.10 * s, _okt(0.22 * s, 0.26 * s)], [-l, _okt(0.19 * s, 0.22 * s)]], DK, Bau.METALL)
			b.facett(G, [[-0.04 * s, [[0, -0.42 * s], [0.34 * s, -0.22 * s], [0.38 * s, 0.24 * s], [0.18 * s, 0.38 * s]]], [-l * 0.36, [[0, -0.60 * s], [0.42 * s, -0.24 * s], [0.44 * s, 0.26 * s], [0.20 * s, 0.44 * s]]], [-l * 0.84, [[0, -0.36 * s], [0.26 * s, -0.18 * s], [0.28 * s, 0.20 * s], [0.14 * s, 0.30 * s]]]], f1)
			b.riss(G * Transform3D(Basis(), Vector3(x * 0.45 * s, 0, 0)), [[-0.22 * s, -0.06 * s, 0.03 * s], [0.30 * s, 0.06 * s, 0.03 * s], [0.26 * s, -l * 0.40, 0.05 * s], [0.0, -l * 0.74, 0.02 * s]], f2)
		"block":
			b.facett(G, [[0.10 * s, Bau.acht(0.34 * s, 0.38 * s, 0.10 * s)], [-l, Bau.acht(0.30 * s, 0.32 * s, 0.08 * s)]], DK, Bau.METALL)
			b.facett(G, [[-0.02 * s, Bau.acht(0.46 * s, 0.50 * s, 0.14 * s)], [-l * 0.62, Bau.acht(0.50 * s, 0.54 * s, 0.14 * s)], [-l * 0.74, Bau.acht(0.42 * s, 0.46 * s, 0.12 * s)]], f1)
			b.riss(G * Transform3D(Basis(), Vector3(x * 0.52 * s, 0, 0)), [[-0.34 * s, -0.10 * s, 0.06 * s], [0.34 * s, -0.10 * s, 0.06 * s], [0.34 * s, -l * 0.60, 0.07 * s], [-0.34 * s, -l * 0.60, 0.07 * s]], f2)
		"huf":
			b.loft(G, [[0.10 * s, 0.32 * s, 0.38 * s, 0, 0, 2.3], [-l, 0.24 * s, 0.28 * s, 0, 0, 2.3]], DK, Bau.METALL, 12)
			b.loft(G, [[0.12 * s, 0.34 * s, 0.42 * s, 0, 0, 2.2], [-l * 0.26, 0.54 * s, 0.66 * s, x * 0.03 * s, 0.04 * s, 2.2], [-l * 0.58, 0.47 * s, 0.54 * s, 0, 0.0, 2.2], [-l * 0.86, 0.32 * s, 0.36 * s, 0, 0, 2.2]], f1, Bau.LACK, 16)
	if det > 0 and stil != "huf": b.kolben(G * Vector3(-x * 0.10 * s, 0.05 * s, 0.40 * s), G * Vector3(-x * 0.06 * s, -l * 0.9, 0.30 * s), 0.06 * s)
	if det > 0 and stil in ["block", "klinge"]: b.zug(G, [[Vector3(-x * 0.34 * s, 0.05 * s, 0.30 * s), 0.04 * s, 0.04 * s], [Vector3(-x * 0.56 * s, -l * 0.40, 0.34 * s), 0.04 * s, 0.04 * s], [Vector3(-x * 0.26 * s, -l * 0.95, 0.28 * s), 0.04 * s, 0.04 * s]], Vector3.RIGHT, KABEL, Bau.GUMMI, 6, 2.0)
func _unter(G: Transform3D, l: float, s: float, x: float) -> void:
	if stil == "" or not masse.has("kipp"): super(G, l, s, x); return
	match stil:
		"vogel":
			b.facett(G, [[0.08 * s, _okt(0.14 * s, 0.20 * s)], [-l * 0.35, _okt(0.17 * s, 0.26 * s, 0.05 * s)], [-l, _okt(0.10 * s, 0.13 * s)]], DK, Bau.METALL)
			b.riss(G, [[-0.34 * s, 0.30 * s, 0.10 * s], [-0.14 * s, 0.26 * s, 0.16 * s], [-0.10 * s, -l * 0.62, 0.13 * s], [-0.22 * s, -l * 0.72, 0.08 * s], [-0.46 * s, -l * 0.12, 0.15 * s]], f2)
			b.riss(G, [[0.12 * s, -0.04 * s, 0.16 * s], [0.42 * s, -l * 0.18, 0.17 * s], [0.34 * s, -l * 0.52, 0.13 * s], [0.12 * s, -l * 0.80, 0.09 * s]], f1)
		"klinge":
			b.facett(G, [[0.0, _okt(0.18 * s, 0.22 * s)], [-l, _okt(0.15 * s, 0.17 * s)]], DK, Bau.METALL)
			b.facett(G, [[-0.12 * s, [[0, -0.42 * s], [0.26 * s, -0.20 * s], [0.30 * s, 0.20 * s], [0.16 * s, 0.32 * s]]], [-l * 0.34, [[0, -0.60 * s], [0.40 * s, -0.20 * s], [0.42 * s, 0.30 * s], [0.18 * s, 0.56 * s]]], [-l * 0.92, [[0, -0.40 * s], [0.27 * s, -0.18 * s], [0.28 * s, 0.20 * s], [0.14 * s, 0.32 * s]]]], f1)
			b.facett(G * Transform3D(Basis(Vector3.RIGHT, 0.10), Vector3(0, 0, -0.10 * s)), [[-0.42 * s, [[0, -0.52 * s], [0.13 * s, -0.38 * s], [0.13 * s, -0.30 * s]]], [0.02 * s, [[0, -0.54 * s], [0.27 * s, -0.26 * s], [0.27 * s, -0.10 * s]]], [0.30 * s, [[0, -0.50 * s], [0.20 * s, -0.24 * s], [0.20 * s, -0.12 * s]]], [0.74 * s, [[0, -0.44 * s], [0.02 * s, -0.36 * s], [0.02 * s, -0.32 * s]]]], f2)
			b.riss(G * Transform3D(Basis(), Vector3(x * 0.40 * s, 0, 0)), [[-0.02 * s, -l * 0.26, 0.02 * s], [0.04 * s, -l * 0.26, 0.02 * s], [0.12 * s, -l * 0.62, 0.02 * s], [0.05 * s, -l * 0.62, 0.02 * s]], licht, Bau.GLAS, 0.0, 3.0)
		"block":
			b.facett(G, [[-0.16 * s, Bau.acht(0.40 * s, 0.44 * s, 0.12 * s)], [-l * 0.34, Bau.acht(0.58 * s, 0.62 * s, 0.16 * s)], [-l * 0.80, Bau.acht(0.62 * s, 0.66 * s, 0.16 * s)], [-l * 0.98, Bau.acht(0.46 * s, 0.50 * s, 0.12 * s)]], f1)
			b.front(G * Transform3D(Basis(), Vector3(0, 0, -0.50 * s)), [[-0.36 * s, 0.26 * s, 0.09 * s, 0.03 * s], [0.36 * s, 0.26 * s, 0.09 * s, 0.03 * s], [0.42 * s, -0.24 * s, 0.10 * s, -0.10 * s], [-0.42 * s, -0.24 * s, 0.10 * s, -0.10 * s]], f2)
			for q in 3: b.kasten(G * Transform3D(Basis(), Vector3(0, -l * (0.46 + 0.13 * q), -0.665 * s)), Vector3(0.56 * s, 0.07 * s, 0.05 * s), DK, Bau.METALL, 0.0)
			if det > 0: b.kolben(G * Vector3(x * 0.64 * s, -l * 0.24, 0.1 * s), G * Vector3(x * 0.68 * s, -l * 0.86, 0.1 * s), 0.075 * s)
		"huf":
			b.loft(G, [[-0.02 * s, 0.26 * s, 0.30 * s, 0, 0, 2.3], [-l, 0.22 * s, 0.24 * s, 0, 0, 2.3]], DK, Bau.METALL, 12)
			b.loft(G, [[-0.14 * s, 0.30 * s, 0.38 * s, 0, 0, 2.2], [-l * 0.34, 0.42 * s, 0.54 * s, 0, 0.10 * s, 2.2], [-l * 0.88, 0.26 * s, 0.30 * s, 0, 0.02 * s, 2.2]], f1, Bau.LACK, 16)
			b.platte(G, [[0.28 * s, 0.26 * s, 0.34 * s, 0, 0, 2.2, -150, -30], [0.0, 0.36 * s, 0.50 * s, 0, 0, 2.2, -160, -20], [-0.46 * s, 0.24 * s, 0.52 * s, 0, 0, 2.2, -130, -50]], f2, 0.08 * s, 0.05 * s, 8)
	if det > 0 and stil != "block":
		for q in [-1.0, 1.0]: b.kolben(G * Vector3(q * 0.12 * s, -l * 0.40, 0.36 * s), G * Vector3(q * 0.10 * s, -l * 1.0, 0.18 * s), 0.05 * s)
func _fuss(a: Vector3, s: float, hebt := 0.0) -> void:
	if stil == "": super(a, s, hebt); return
	var g := T(a); var u: float = -a.y
	match stil:
		"vogel":      # langer Mittelfuss, drei Krallen nach vorn, eine nach hinten
			b.riss(g, [[-0.16 * s, 0.14 * s, 0.11 * s], [0.20 * s, 0.10 * s, 0.13 * s], [-0.34 * s, u + 0.34 * s, 0.13 * s], [-0.66 * s, u + 0.40 * s, 0.11 * s]], DK, Bau.METALL); b.riss(g, [[-0.24 * s, 0.04 * s, 0.13 * s], [-0.10 * s, 0.05 * s, 0.15 * s], [-0.46 * s, u + 0.62 * s, 0.15 * s], [-0.68 * s, u + 0.58 * s, 0.12 * s]], f1)
			for q in [-1.0, 0.0, 1.0]: b.riss(g * Transform3D(Basis(Vector3.UP, -q * 0.42), Vector3(0, 0, -0.50 * s)), [[0.16 * s, u + 0.40 * s, 0.10 * s], [-0.36 * s, u + 0.30 * s, 0.11 * s], [-0.92 * s, u + 0.02 * s, 0.03 * s], [-0.30 * s, u, 0.11 * s], [0.14 * s, u + 0.04 * s, 0.10 * s]], f2 if q == 0.0 else f1)
			b.riss(g, [[-0.30 * s, u + 0.34 * s, 0.09 * s], [0.34 * s, u + 0.02 * s, 0.03 * s], [-0.28 * s, u + 0.02 * s, 0.09 * s]], f2)
		"klinge":
			b.riss(g, [[0.22 * s, 0.10 * s, 0.17 * s], [-0.20 * s, 0.10 * s, 0.17 * s], [-0.52 * s, u + 0.34 * s, 0.26 * s], [-1.16 * s, u + 0.10 * s, 0.09 * s], [-1.16 * s, u, 0.09 * s], [0.56 * s, u, 0.22 * s], [0.56 * s, u + 0.16 * s, 0.20 * s]], f1); b.riss(g, [[-0.36 * s, u + 0.50 * s, 0.10 * s], [-0.62 * s, u + 0.36 * s, 0.13 * s], [-1.24 * s, u + 0.12 * s, 0.05 * s], [-1.10 * s, u + 0.06 * s, 0.07 * s], [-0.40 * s, u + 0.24 * s, 0.12 * s]], f2)
		"block":
			b.facett(g * Transform3D(Basis(), Vector3(0, u, -0.10 * s)), [[0.0, Bau.acht(0.70 * s, 0.98 * s, 0.22 * s)], [0.14 * s, Bau.acht(0.70 * s, 0.98 * s, 0.22 * s)], [0.20 * s, Bau.acht(0.66 * s, 0.92 * s, 0.20 * s)]], GU, Bau.GUMMI); b.facett(g * Transform3D(Basis(), Vector3(0, u, -0.10 * s)), [[0.18 * s, Bau.acht(0.64 * s, 0.90 * s, 0.18 * s)], [0.36 * s, Bau.acht(0.60 * s, 0.80 * s, 0.18 * s, 0.03 * s)], [0.66 * s, Bau.acht(0.40 * s, 0.42 * s, 0.12 * s, 0.14 * s)]], f1)
			for q in [-1.0, 1.0]: b.kasten(g * Transform3D(Basis(), Vector3(q * 0.30 * s, u + 0.27 * s, -0.96 * s)), Vector3(0.40 * s, 0.24 * s, 0.20 * s), f2)
		"huf":
			for q in [-1.0, 1.0]: b.loft(g * Transform3D(Basis(Vector3.UP, -q * 0.10), Vector3(q * 0.24 * s, u, -0.20 * s)), [[0.0, 0.25 * s, 0.58 * s, 0, -0.06 * s, 2.5], [0.22 * s, 0.23 * s, 0.48 * s, 0, 0.0, 2.4], [0.50 * s, 0.16 * s, 0.30 * s, -q * 0.04 * s, 0.12 * s, 2.3]], DK, Bau.METALL, 12, 0.04 * s)
			b.loft(g, [[u + 0.36 * s, 0.42 * s, 0.44 * s, 0, 0, 2.3], [0.08 * s, 0.28 * s, 0.32 * s, 0, 0, 2.3]], f2, Bau.LACK, 14, 0.05 * s)

# ================================================================ Schultern
func _schulter(S: Transform3D, x: float, s: float) -> void:
	match ra:
		"niete":      # kleine Kugelkappe mit Ring
			b.dreh(S * Transform3D(Basis(Vector3.BACK, -x * 1.15), Vector3(x * 0.02 * s, -0.04 * s, 0)), [[0.52 * s, -0.12 * s], [0.56 * s, 0.0], [0.52 * s, 0.20 * s], [0.38 * s, 0.38 * s], [0.18 * s, 0.47 * s], [0.01, 0.49 * s]], f1, Bau.LACK, 20); b.dreh(S * Transform3D(Basis(Vector3.BACK, -x * 1.15), Vector3(x * 0.02 * s, -0.04 * s, 0)), [[0.54 * s, -0.16 * s], [0.61 * s, -0.12 * s], [0.61 * s, -0.02 * s], [0.55 * s, 0.03 * s]], f2, Bau.LACK, 20)
		"feile":      # nach hinten gezogene Klinge
			b.riss(S * Transform3D(Basis(Vector3.BACK, x * 0.12), Vector3(x * 0.26 * s, 0, 0)), [[-0.78 * s, 0.02 * s, 0.05 * s], [-0.20 * s, 0.44 * s, 0.14 * s], [0.66 * s, 0.62 * s, 0.10 * s], [1.34 * s, 0.92 * s, 0.02 * s], [0.78 * s, 0.12 * s, 0.10 * s], [0.30 * s, -0.40 * s, 0.10 * s], [-0.40 * s, -0.32 * s, 0.08 * s]], f1)
			b.riss(S * Transform3D(Basis(Vector3.BACK, x * 0.12), Vector3(x * 0.40 * s, 0, 0)), [[-0.44 * s, 0.02 * s, 0.03 * s], [0.40 * s, 0.34 * s, 0.05 * s], [0.62 * s, 0.14 * s, 0.05 * s], [-0.10 * s, -0.20 * s, 0.04 * s]], f2)
		"meissel":      # drei gestaffelte Klingen, spitz nach aussen und oben
			for q in 3: b.front(S * Transform3D(Basis(Vector3.BACK, x * (0.05 - q * 0.30)), Vector3(x * (0.02 + q * 0.03) * s, (0.12 - q * 0.26) * s, 0)), [[-0.36 * s, 0.10 * s, (0.60 - q * 0.08) * s, 0], [0.30 * s, 0.34 * s, (0.62 - q * 0.08) * s, 0], [(1.30 - q * 0.16) * s, (0.62 - q * 0.05) * s, 0.06 * s, 0.24 * s], [(0.86 - q * 0.06) * s, 0.04 * s, (0.40 - q * 0.06) * s, 0.04 * s], [0.40 * s, -0.12 * s, (0.50 - q * 0.08) * s, 0]], f1 if q != 1 else f2, x)
		"amboss":      # stehende Panzerplatten wie Tuerme aus Stahl
			b.kasten(S * Transform3D(Basis(), Vector3(x * 0.18 * s, 0.02 * s, 0)), Vector3(0.74 * s, 0.70 * s, 0.86 * s), DK, Bau.METALL)
			var A := S * Transform3D(Basis(Vector3.BACK, -x * 0.05), Vector3(x * 0.64 * s, -0.10 * s, 0))
			b.riss(A, [[-0.72 * s, 0.86 * s, 0.11 * s], [0.72 * s, 0.86 * s, 0.11 * s], [1.02 * s, 0.54 * s, 0.12 * s], [1.02 * s, -0.58 * s, 0.12 * s], [0.66 * s, -0.92 * s, 0.10 * s], [-0.66 * s, -0.92 * s, 0.10 * s], [-1.02 * s, -0.58 * s, 0.12 * s], [-1.02 * s, 0.54 * s, 0.12 * s]], f1, Bau.LACK, 0.06)
			b.riss(A * Transform3D(Basis(), Vector3(x * 0.13 * s, 0, 0)), [[-0.70 * s, 0.62 * s, 0.05 * s], [0.70 * s, 0.62 * s, 0.05 * s], [0.70 * s, 0.30 * s, 0.05 * s], [-0.70 * s, 0.30 * s, 0.05 * s]], f2)
			b.riss(A * Transform3D(Basis(), Vector3(x * 0.13 * s, 0, 0)), [[-0.70 * s, -0.30 * s, 0.04 * s], [0.70 * s, -0.30 * s, 0.04 * s], [0.52 * s, -0.66 * s, 0.04 * s], [-0.52 * s, -0.66 * s, 0.04 * s]], DK, Bau.METALL)
			if det > 0:
				for q in [[-0.86, 0.46], [0.86, 0.46], [-0.86, -0.50], [0.86, -0.50]]: b.kasten(A * Transform3D(Basis(), Vector3(x * 0.14 * s, q[1] * s, q[0] * s)), Vector3(0.07 * s, 0.12 * s, 0.12 * s), ST, Bau.METALL, 0.0)
				b.bild(A * _seite(x, Vector3(x * 0.124 * s, 0.0, 0)), Vector2(0.50 * s, 0.50 * s), 6)
		"ramme":      # drei Panzerringe uebereinander, rund wie bei einem Guerteltier
			b.loft(S, [[-0.10 * s, 0.56 * s, 0.72 * s, x * 0.04 * s, 0, 2.2], [0.30 * s, 0.50 * s, 0.66 * s, x * 0.02 * s, 0, 2.2], [0.56 * s, 0.32 * s, 0.44 * s, -x * 0.04 * s, 0, 2.1], [0.70 * s, 0.06 * s, 0.10 * s, -x * 0.08 * s, 0, 2.0]], f1, Bau.LACK, 16)
			for q in 3: b.platte(S * Transform3D(Basis(Vector3.BACK, -x * (0.10 + q * 0.42)), Vector3(x * 0.04 * s, 0.02 * s, 0)), sp([[-0.12 * s, (0.62 + q * 0.03) * s, (0.80 - q * 0.05) * s, 0, 0, 2.2, -104, 104], [0.24 * s, (0.56 + q * 0.03) * s, (0.74 - q * 0.05) * s, 0, 0, 2.2, -112, 112], [0.52 * s, 0.34 * s, 0.46 * s, 0, 0, 2.1, -130, 130]], x), f1 if q != 1 else f2, 0.08 * s, 0.05 * s * (2 - q), 14)
		"hochofen":      # liegende Trommeln mit Deckel
			var Z := S * Transform3D(Basis(Vector3.BACK, -x * PI / 2), Vector3(x * 0.12 * s, 0.02 * s, 0))
			b.dreh(Z, [[0.44 * s, -0.42 * s], [0.62 * s, -0.36 * s], [0.62 * s, 0.34 * s], [0.52 * s, 0.44 * s], [0.30 * s, 0.46 * s], [0.26 * s, 0.56 * s], [0.01, 0.58 * s]], f1, Bau.LACK, 20)
			for q in [-0.26, 0.24]: b.dreh(Z, [[0.62 * s, (q - 0.07) * s], [0.68 * s, (q - 0.05) * s], [0.68 * s, (q + 0.05) * s], [0.62 * s, (q + 0.07) * s]], f2, Bau.METALL, 20)
			if det > 0:
				for q in 6: b.kasten(Z * Transform3D(Basis(Vector3.UP, TAU * q / 6.0), O) * Transform3D(Basis(), Vector3(0.42 * s, 0.47 * s, 0)), Vector3(0.10 * s, 0.07 * s, 0.10 * s), ST, Bau.METALL, 0.0)

# ================================================================ Arme
func _arm(p: Vector3, x: float, s: float, art: String, i: int) -> void:
	if stil == "" and ra != "niete": super(p, x, s, art, i); return
	var al: float = RAHMEN[ra].get("al", 1.02); b.knochen(nr["rumpf"]); var P := t * p; var kant: bool = ra in ["feile", "meissel", "amboss"] or RAHMEN[ra].get("kant", false)
	_gelenk(p - Vector3(x * 0.18 * s, 0, 0), 0.34 * s, 0.70 * s); var karm := K("arm%d" % i, Transform3D(Basis(), P)); _schulter(T(p + Vector3(x * 0.16 * s, 0, 0)), x, s)
	var e := p + Vector3(x * 0.24 * s, -al * s, 0.16 * s); var oa := t * Bau.zw(e, p); var h := e.distance_to(p) * 0.5
	if kant: b.facett(oa, [[-h, Bau.acht(0.17 * s, 0.18 * s, 0.05 * s)], [0.0, Bau.acht(0.23 * s, 0.25 * s, 0.07 * s)], [h, Bau.acht(0.20 * s, 0.22 * s, 0.06 * s)]], DK, Bau.METALL)
	else: b.loft(oa, [[-h, 0.17 * s, 0.19 * s, 0, 0, 2.4], [0.0, 0.24 * s, 0.27 * s, 0, 0, 2.4], [h, 0.20 * s, 0.22 * s, 0, 0, 2.4]], DK, Bau.METALL, 12)
	if ra == "meissel": b.facett(oa, [[-h * 0.9, [[0, -0.30 * s], [0.24 * s, -0.14 * s], [0.25 * s, 0.18 * s]]], [h * 0.35, [[0, -0.40 * s], [0.31 * s, -0.18 * s], [0.32 * s, 0.22 * s]]]], f1)
	var kun := K("unterarm%d" % i, Transform3D(Basis(), t * e)); masse["ell%d" % i] = t * e; _gelenk(e, 0.25 * s, 0.60 * s)
	var F := T(e)
	match ra:
		"feile": b.riss(F, [[0.40 * s, 0.06 * s, 0.10 * s], [0.10 * s, 0.24 * s, 0.17 * s], [-0.98 * s, 0.20 * s, 0.17 * s], [-0.98 * s, -0.16 * s, 0.16 * s], [0.10 * s, -0.24 * s, 0.17 * s]], f1); b.riss(F * Transform3D(Basis(), Vector3(x * 0.20 * s, 0, 0)), [[0.95 * s, 0.34 * s, 0.015 * s], [0.0, 0.16 * s, 0.05 * s], [-0.70 * s, 0.10 * s, 0.04 * s], [0.05 * s, -0.10 * s, 0.05 * s]], f2)
		"meissel": b.riss(F, [[0.62 * s, 0.44 * s, 0.03 * s], [0.10 * s, 0.36 * s, 0.24 * s], [-1.0 * s, 0.24 * s, 0.24 * s], [-1.0 * s, -0.22 * s, 0.22 * s], [-0.10 * s, -0.34 * s, 0.24 * s], [0.26 * s, -0.10 * s, 0.18 * s]], f1); b.riss(F * Transform3D(Basis(), Vector3(x * 0.27 * s, 0, 0)), [[0.10 * s, 0.22 * s, 0.04 * s], [-0.90 * s, 0.12 * s, 0.05 * s], [-0.60 * s, -0.18 * s, 0.05 * s], [0.0, -0.20 * s, 0.04 * s]], f2)
		"amboss": b.riss(F, [[0.40 * s, 0.34 * s, 0.34 * s], [-0.98 * s, 0.40 * s, 0.36 * s], [-0.98 * s, -0.36 * s, 0.36 * s], [0.24 * s, -0.36 * s, 0.34 * s], [0.40 * s, -0.16 * s, 0.34 * s]], f1); b.kasten(F * Transform3D(Basis(), Vector3(0, 0.42 * s, -0.34 * s)), Vector3(0.44 * s, 0.10 * s, 0.86 * s), f2)
		"niete": b.dreh(F * Transform3D(Basis(Vector3.RIGHT, -PI / 2), O), [[0.16 * s, -0.30 * s], [0.30 * s, -0.16 * s], [0.35 * s, 0.24 * s], [0.31 * s, 0.70 * s], [0.24 * s, 0.98 * s]], f1, Bau.LACK, 18); b.dreh(F * Transform3D(Basis(Vector3.RIGHT, -PI / 2), O), [[0.32 * s, 0.56 * s], [0.375 * s, 0.60 * s], [0.355 * s, 0.76 * s], [0.29 * s, 0.80 * s]], f2, Bau.LACK, 18)
		"ramme":
			var u := F * Transform3D(Basis(Vector3.RIGHT, -PI / 2), O); b.loft(u, [[-0.34 * s, 0.24 * s, 0.24 * s, 0, 0, 2.2], [0.06 * s, 0.42 * s, 0.44 * s, 0, 0.02 * s, 2.2], [0.62 * s, 0.50 * s, 0.50 * s, 0, 0.02 * s, 2.2], [0.98 * s, 0.38 * s, 0.38 * s, 0, 0, 2.2]], f1, Bau.LACK, 18, 0.05 * s)
			for q in 2: b.dreh(u, [[0.49 * s, (0.30 + q * 0.34) * s], [0.55 * s, (0.33 + q * 0.34) * s], [0.55 * s, (0.43 + q * 0.34) * s], [0.49 * s, (0.46 + q * 0.34) * s]], f2, Bau.METALL, 18)
		"hochofen":
			var u := F * Transform3D(Basis(Vector3.RIGHT, -PI / 2), O); b.dreh(u, [[0.20 * s, -0.36 * s], [0.34 * s, -0.30 * s], [0.34 * s, 0.10 * s], [0.44 * s, 0.16 * s], [0.44 * s, 0.82 * s], [0.34 * s, 0.98 * s]], f1, Bau.LACK, 18)
			b.dreh(u, [[0.44 * s, 0.30 * s], [0.50 * s, 0.33 * s], [0.50 * s, 0.45 * s], [0.44 * s, 0.48 * s]], f2, Bau.METALL, 18); b.zug(t, [[e + Vector3(x * 0.30 * s, 0.10 * s, 0.28 * s), 0.09 * s, 0.09 * s], [e + Vector3(x * 0.56 * s, 0.30 * s, 0.0), 0.09 * s, 0.09 * s], [e + Vector3(x * 0.46 * s, 0.24 * s, -0.60 * s), 0.09 * s, 0.09 * s]], Vector3.UP, ST, Bau.METALL, 8, 2.0)
		_: _unterarm(F, x, s)
	if det > 0:
		b.knochen(karm); b.kolben(oa * Vector3(0, h * 0.2, -0.24 * s), F * Vector3(0, 0.22 * s, -0.40 * s), 0.065 * s, kun)
		b.zug(oa, [[Vector3(x * 0.14 * s, h * 0.7, 0.22 * s), 0.035 * s, 0.035 * s], [Vector3(x * 0.32 * s, 0.0, 0.34 * s), 0.035 * s, 0.035 * s], [Vector3(x * 0.20 * s, -h * 0.9, 0.24 * s), 0.035 * s, 0.035 * s]], Vector3.RIGHT, KABEL, Bau.GUMMI, 6, 2.0)
		b.knochen(nr["rumpf"]); b.kolben(P + Vector3(-x * 0.42 * s, 0.26 * s, 0.30 * s), oa * Vector3(-x * 0.06 * s, 0.05 * s, 0.22 * s), 0.06 * s, karm)
	b.knochen(kun); var name := "arm%d" % i
	if art == "": b.dreh(F * Transform3D(Basis(Vector3.RIGHT, -PI / 2), O), [[0.20 * s, 0.94 * s], [0.24 * s, 1.04 * s], [0.18 * s, 1.14 * s], [0.01, 1.18 * s]], f2, Bau.LACK, 14); punkte[name] = t * e + Vector3(0, 0, -1.1 * s); return
	if art == "gatling": K("dreh%d" % i, Transform3D(Basis(), t * e)); b.knochen(kun)
	waffe(F * Transform3D(Basis().scaled(Vector3.ONE * s * 1.12), Vector3(0, 0, -1.02 * s)), art, name)

func _unterarm(_F: Transform3D, _x: float, _s: float) -> void: pass      # Entwuerfe bauen hier ihre eigene Form

# ================================================================ Waffen: jede mit eigenem Umriss
func _waffe(w: Transform3D, art: String, name := "") -> void:
	var V := w * Transform3D(Basis(Vector3.RIGHT, -PI / 2), O)      # +Y = nach vorn, +Z = oben
	var A := func(x: float, y: float) -> Transform3D: return V * Transform3D(Basis(), Vector3(x, 0, y))
	var m := Vector3(0, 0, -2)
	match art:
		"kanone":      # Feldgeschuetz: eckiger Verschluss, langes dickes Rohr, breite Muendungsbremse, Ruecklaufzylinder
			b.riss(w, [[0.42, 0.30, 0.26], [0.16, 0.46, 0.32], [-0.72, 0.46, 0.32], [-0.98, 0.28, 0.28], [-0.98, -0.24, 0.28], [-0.66, -0.40, 0.32], [0.42, -0.40, 0.30]], DK, Bau.METALL)
			b.riss(w, [[0.08, 0.54, 0.24], [-0.62, 0.54, 0.24], [-0.74, 0.42, 0.24], [0.16, 0.42, 0.24]], f1)
			b.dreh(V, [[0.26, 0.92], [0.24, 1.30], [0.185, 1.40], [0.16, 2.72]], ST, Bau.METALL, 16); b.dreh(V, [[0.17, 1.72], [0.21, 1.75], [0.21, 1.92], [0.17, 1.95]], f2, Bau.LACK, 16)
			for y in [0.31, -0.31]: b.dreh(A.call(0, y), [[0.09, 0.80], [0.09, 1.55], [0.05, 1.58], [0.05, 1.85], [0.01, 1.86]], ST, Bau.METALL, 9)
			b.kasten(w * Transform3D(Basis(), Vector3(0, 0, -2.74)), Vector3(0.62, 0.34, 0.16), DK, Bau.METALL); b.kasten(w * Transform3D(Basis(), Vector3(0, 0, -2.98)), Vector3(0.56, 0.32, 0.14), DK, Bau.METALL); b.kasten(w * Transform3D(Basis(), Vector3(0, 0, -2.86)), Vector3(0.24, 0.26, 0.34), DK, Bau.METALL)
			b.dreh(V, [[0.12, 3.051], [0.01, 3.051]], GU, Bau.GUMMI, 12)
			m = Vector3(0, 0, -3.05)
		"gatling":      # sechs freie Laeufe, seitlich eine grosse Munitionstrommel
			b.facett(V, [[-0.40, _okt(0.26, 0.28)], [-0.20, _okt(0.36, 0.38)], [0.36, _okt(0.36, 0.38)], [0.50, _okt(0.26, 0.28)]], DK, Bau.METALL)
			b.dreh(w * Transform3D(Basis(Vector3.BACK, PI / 2), Vector3(0, -0.62, 0.05)), [[0.01, -0.37], [0.30, -0.36], [0.50, -0.33], [0.54, -0.26], [0.54, 0.26], [0.50, 0.33], [0.30, 0.36], [0.01, 0.37]], f1, Bau.LACK, 18); b.dreh(w * Transform3D(Basis(Vector3.BACK, PI / 2), Vector3(0, -0.62, 0.05)), [[0.54, -0.07], [0.58, -0.05], [0.58, 0.05], [0.54, 0.07]], f2, Bau.LACK, 18)
			var kv := b.kn
			if name != "" and nr.has(name.replace("arm", "dreh")): b.knochen(nr[name.replace("arm", "dreh")])
			for i in 6: b.dreh(A.call(cos(TAU * i / 6.0) * 0.20, sin(TAU * i / 6.0) * 0.20), [[0.072, 0.45], [0.072, 2.40], [0.045, 2.42]], ST, Bau.METALL, 7)
			for q in [0.62, 1.40, 2.16]: b.dreh(V, [[0.18, q - 0.05], [0.31, q - 0.05], [0.31, q + 0.05], [0.18, q + 0.05]], DK, Bau.METALL, 14)
			b.knochen(kv); m = Vector3(0, 0, -2.5)
		"schiene":      # zwei blanke Schienen mit offenem Spalt, riesig lang
			b.riss(w, [[0.62, 0.20, 0.18], [0.20, 0.42, 0.26], [-0.70, 0.36, 0.26], [-0.90, 0.10, 0.24], [-0.90, -0.10, 0.24], [-0.70, -0.36, 0.26], [0.40, -0.30, 0.24]], f1)
			for y in [-1.0, 1.0]: b.riss(w, [[-0.60, y * 0.12, 0.13], [-0.70, y * 0.36, 0.13], [-2.60, y * 0.32, 0.11], [-3.75, y * 0.16, 0.05], [-3.70, y * 0.10, 0.07]], ST, Bau.METALL)
			b.kasten(w * Transform3D(Basis(), Vector3(0, 0, -2.1)), Vector3(0.05, 0.09, 2.9), GL, Bau.GLAS, 0.0, 4.0)
			for q in [1.30, 1.95, 2.60]: b.kasten(w * Transform3D(Basis(), Vector3(0, 0, -q)), Vector3(0.36, 0.80 - q * 0.08, 0.13), f2 if q < 1.4 else DK, Bau.LACK if q < 1.4 else Bau.METALL)
			m = Vector3(0, 0, -3.8)
		"laser":      # flache Klinge mit Linse und Kuehlrippen
			b.riss(w, [[0.50, 0.04, 0.12], [0.10, 0.34, 0.20], [-0.86, 0.28, 0.18], [-2.35, 0.09, 0.09], [-2.35, -0.09, 0.09], [-1.10, -0.20, 0.16], [-0.70, -0.52, 0.09], [-0.30, -0.52, 0.09], [-0.10, -0.22, 0.18]], f1)
			for i in 5: b.riss(w, [[-0.10 - i * 0.20, 0.24, 0.25], [-0.02 - i * 0.20, 0.52 - i * 0.03, 0.20], [-0.09 - i * 0.20, 0.52 - i * 0.03, 0.20], [-0.17 - i * 0.20, 0.24, 0.25]], ST, Bau.METALL, 0.0)
			b.riss(w, [[-1.05, 0.05, 0.19], [-1.05, -0.04, 0.19], [-2.20, -0.03, 0.105], [-2.20, 0.03, 0.105]], GL, Bau.GLAS, 0.0, 3.0)
			b.dreh(V, [[0.05, 2.18], [0.12, 2.28], [0.22, 2.36], [0.22, 2.58], [0.15, 2.60]], DK, Bau.METALL, 12); b.dreh(V, [[0.17, 2.575], [0.13, 2.62], [0.01, 2.64]], GL, Bau.GLAS, 12, 5.0); m = Vector3(0, 0, -2.66)
		"saege":      # senkrechtes Saegeblatt mit Schutzhaube
			b.riss(w, [[0.30, 0.22, 0.22], [-0.40, 0.26, 0.22], [-1.30, 0.12, 0.10], [-1.30, -0.12, 0.10], [-0.40, -0.26, 0.22], [0.30, -0.22, 0.22]], f1)
			var B := w * Transform3D(Basis(Vector3.BACK, PI / 2), Vector3(0, 0, -1.55)); b.dreh(B, [[0.90, -0.03], [0.94, 0.0], [0.90, 0.03], [0.01, 0.04]], ST, Bau.METALL, 24); b.dreh(B, [[0.01, -0.04], [0.90, -0.03]], ST, Bau.METALL, 24)
			for i in 16: b.front(w * Transform3D(Basis(Vector3.RIGHT, TAU * i / 16.0) * Basis(Vector3.UP, PI / 2), Vector3(0, 0, -1.55)), [[-0.16, 0.88, 0.028, 0], [0.12, 0.88, 0.028, 0], [0.14, 1.10, 0.028, 0]], ST, 1.0, Bau.METALL, 0.0)
			b.dreh(B, [[0.01, -0.17], [0.26, -0.15], [0.28, 0.0], [0.26, 0.15], [0.01, 0.17]], DK, Bau.METALL, 14)
			var H := []
			for i in 7: var q := deg_to_rad(-10 + i * 25.0); H.append([Vector3(0, sin(q) * 1.22, -1.55 + cos(q) * 1.22), 0.16, 0.05])
			b.zug(w, H, Vector3.RIGHT, f2, Bau.LACK, 8, 3.4); m = Vector3(0, 0, -2.6)
		"hammer":      # Rammfaust: dicker Kolben, riesiger Kopf quer
			b.dreh(V, [[0.01, -0.31], [0.24, -0.30], [0.36, -0.20], [0.36, 0.42], [0.28, 0.50]], f1, Bau.LACK, 16); b.dreh(V, [[0.19, 0.46], [0.19, 1.20]], ST, Bau.METALL, 14)
			b.riss(w, [[-1.06, 0.40, 0.42], [-1.30, 0.62, 0.52], [-1.86, 0.62, 0.52], [-2.02, 0.44, 0.44], [-2.02, -0.44, 0.44], [-1.86, -0.62, 0.52], [-1.30, -0.62, 0.52], [-1.06, -0.40, 0.42]], DK, Bau.METALL, 0.05); b.riss(w, [[-1.42, 0.66, 0.56], [-1.68, 0.66, 0.56], [-1.68, -0.66, 0.56], [-1.42, -0.66, 0.56]], f2)
			for q in [[-1, -1], [1, -1], [-1, 1], [1, 1]]: b.riss(w * Transform3D(Basis(), Vector3(q[0] * 0.22, q[1] * 0.22, 0)), [[-2.0, 0.16, 0.16], [-2.28, 0.02, 0.02], [-2.28, -0.02, 0.02], [-2.0, -0.16, 0.16]], ST, Bau.METALL); 
			for q in [-0.30, 0.30]: b.kolben(w * Vector3(q, 0.26, 0.10), w * Vector3(q, 0.26, -1.15), 0.09)
			m = Vector3(0, 0, -2.3)
		"raketen":      # eckiger Kasten mit aufgeklappten Tueren
			b.riss(w, [[0.70, -0.30, 0.40], [0.60, 0.46, 0.48], [-0.55, 0.60, 0.54], [-0.74, 0.54, 0.52], [-0.74, -0.38, 0.52], [-0.55, -0.44, 0.54]], f1); b.riss(w, [[0.40, 0.55, 0.30], [-0.45, 0.65, 0.34], [-0.45, 0.58, 0.34], [0.40, 0.48, 0.30]], f2)
			for x in [-1.0, 1.0]: b.riss(w * Transform3D(Basis(Vector3.UP, -x * 0.62), Vector3(x * 0.55, 0.08, -0.72)), [[0.0, 0.46, 0.03], [-0.52, 0.40, 0.03], [-0.52, -0.40, 0.03], [0.0, -0.46, 0.03]], f2)
			for i in 9:
				var x := (i % 3 - 1) * 0.31; var y := (i / 3 - 1) * 0.28 + 0.08
				b.dreh(A.call(x, y), [[0.13, 0.72], [0.13, 0.80], [0.10, 0.80], [0.10, 0.74]], DK, Bau.METALL, 8); b.dreh(A.call(x, y), [[0.09, 0.74], [0.06, 0.86], [0.005, 0.94]], Color(1.0, 0.36, 0.12), Bau.LACK, 8)
			m = Vector3(0, 0.08, -0.95)
		"schwarm":      # zwei schraege Rohrbuendel wie Orgelpfeifen
			for x in [-1.0, 1.0]:
				var W := w * Transform3D(Basis(Vector3.BACK, -x * 0.35), Vector3(x * 0.42, 0.10, 0)); b.riss(W, [[0.50, -0.20, 0.30], [0.36, 0.26, 0.34], [-0.30, 0.32, 0.36], [-0.30, -0.28, 0.36]], f1 if x > 0 else f1)
				for i in 10: b.dreh(W * Transform3D(Basis(Vector3.RIGHT, -PI / 2), Vector3((i % 5 - 2) * 0.145, (0.13 if i < 5 else -0.12), -0.20)), [[0.066, 0.0], [0.066, 0.62 + 0.08 * (2 - absi(i % 5 - 2))], [0.045, 0.62 + 0.08 * (2 - absi(i % 5 - 2))], [0.002, 0.74 + 0.08 * (2 - absi(i % 5 - 2))]], ST if i % 2 else Color(1.0, 0.45, 0.10), Bau.METALL, 6)
			b.dreh(w, [[0.20, -0.56], [0.20, -0.10]], DK, Bau.METALL, 14); b.kasten(w * Transform3D(Basis(), Vector3(0, -0.08, 0.10)), Vector3(0.5, 0.34, 0.6), DK, Bau.METALL); m = Vector3(0, 0.06, -0.95)
		"moerser":      # kurzes, sehr dickes Steilrohr auf einer Wiege
			b.riss(w, [[0.44, -0.40, 0.42], [0.36, 0.02, 0.44], [-0.36, 0.02, 0.44], [-0.50, -0.40, 0.42]], DK, Bau.METALL)
			for x in [-1.0, 1.0]: b.riss(w * Transform3D(Basis(), Vector3(x * 0.46, 0, 0)), [[0.36, -0.20, 0.06], [0.16, 0.56, 0.05], [-0.16, 0.56, 0.05], [-0.40, -0.20, 0.06]], f1)
			var M := w * Transform3D(Basis(Vector3.RIGHT, deg_to_rad(-40)), Vector3(0, 0.34, 0.0))
			b.dreh(M, [[0.10, -0.50], [0.32, -0.42], [0.39, -0.20], [0.39, 0.52], [0.44, 0.56], [0.44, 0.78], [0.33, 0.80], [0.31, 0.40]], f1, Bau.LACK, 18); b.dreh(M, [[0.32, 0.46], [0.01, 0.46]], GU, Bau.GUMMI, 14); b.dreh(M, [[0.39, 0.06], [0.42, 0.09], [0.42, 0.22], [0.39, 0.25]], f2, Bau.LACK, 18)
			m = Vector3(0, 0.95, -0.60)
		"turm":      # kleiner Drehturm mit Zwillingsrohr
			b.dreh(w, [[0.40, -0.52], [0.44, -0.30], [0.36, -0.12]], DK, Bau.METALL, 14); b.facett(w, [[-0.14, Bau.acht(0.40, 0.46, 0.14)], [0.12, Bau.acht(0.44, 0.54, 0.16)], [0.40, Bau.acht(0.26, 0.34, 0.10, 0.06)]], f1)
			for x in [-0.15, 0.15]: b.dreh(A.call(x, 0.08), [[0.10, 0.40], [0.10, 0.72], [0.055, 0.76], [0.055, 1.62], [0.085, 1.64], [0.085, 1.84], [0.04, 1.85]], ST, Bau.METALL, 8)
			b.kasten(w * Transform3D(Basis(), Vector3(0.53, 0.06, 0.05)), Vector3(0.26, 0.40, 0.56), f2); b.kasten(w * Transform3D(Basis(), Vector3(-0.20, 0.44, -0.10)), Vector3(0.18, 0.16, 0.30), DK, Bau.METALL); b.kasten(w * Transform3D(Basis(), Vector3(-0.20, 0.44, -0.26)), Vector3(0.12, 0.10, 0.03), licht, Bau.GLAS, 0.0, 4.0); m = Vector3(0, 0.08, -1.9)
		"plasma":      # Brennkammer aus Glas zwischen drei Krallen
			b.facett(V, [[-0.45, _okt(0.26, 0.28)], [-0.10, _okt(0.42, 0.44)], [0.40, _okt(0.36, 0.38)]], f1); b.dreh(V, [[0.36, 0.36], [0.47, 0.40], [0.47, 0.52], [0.36, 0.56], [0.28, 0.63]], ST, Bau.METALL, 16)
			b.kugel(V * Transform3D(Basis(), Vector3(0, 0.90, 0)), 0.43, Color(0.16, 0.42, 1.0), Bau.GLAS, 1.1)
			for i in 3: b.zug(V * Transform3D(Basis(Vector3.UP, TAU * i / 3.0 + 0.52), O), [[Vector3(0.34, 0.30, 0), 0.10, 0.15], [Vector3(0.54, 0.75, 0), 0.08, 0.14], [Vector3(0.50, 1.25, 0), 0.07, 0.11], [Vector3(0.24, 1.85, 0), 0.02, 0.04]], Vector3.RIGHT, f2, Bau.LACK, 6, 3.4)
			m = Vector3(0, 0, -1.8)
		"schild":      # kantiger Turmschild mit Leuchtstreifen
			b.kasten(w * Transform3D(Basis(), Vector3(0, 0, -0.25)), Vector3(0.42, 0.42, 0.9), DK, Bau.METALL)
			b.facett(V, [[0.62, [[0.40, -1.50], [0.82, -1.0], [0.86, 0.86], [0.55, 1.22]]], [0.80, [[0.30, -1.36], [0.62, -0.90], [0.66, 0.78], [0.40, 1.08]]]], f1, Bau.LACK, 0.06)
			for x in [-1.0, 1.0]: b.kasten(w * Transform3D(Basis(Vector3.UP, x * 0.62), Vector3(x * 0.70, 0.08, -0.72)), Vector3(0.10, 1.5, 0.12), f2)
			b.kasten(w * Transform3D(Basis(), Vector3(0, -0.05, -0.83)), Vector3(0.16, 1.5, 0.06), GL, Bau.GLAS, 0.0, 2.2); m = Vector3(0, 0.05, -1.05)
		_: super(w, art, name); return
	if name != "": punkte[name] = w * m
