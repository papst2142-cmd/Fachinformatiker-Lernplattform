# Mech mit runden Schalen. Front = -Z, Boden y = 0, Meter. Jedes Glied wird in seinem Gelenk gebaut,
# damit das Spiel dieselben Formen spaeter an ein Skelett haengen kann.
extends RefCounted
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Bau = preload("res://arkade/arkade_mechs/bau.gd")
var b: Bau
var t: Transform3D
var f1: Color; var f2: Color; var licht: Color
const DK := Color(0.17, 0.18, 0.20)
const ST := Color(0.62, 0.64, 0.67)
const PZ := Color(0.30, 0.31, 0.34)      # Zusatzplatten
const GU := Color(0.10, 0.10, 0.115)
const KABEL := Color(0.62, 0.22, 0.03)
var punkte := {}
# Knochen: Name -> Nummer, dazu die Ruhelage im Raum des Mechs. Alle Knochen haengen direkt am Mech (kein Elternknochen).
var nr := {}
var ruhe: Array[Transform3D] = []
var masse := {}        # Masse fuer die Bewegung (Huefthoehe, Laengen, Radius ...)
var panzer := 0        # sichtbare Panzerstufe 0 bis 5
var det := 0           # sichtbare Technik: 0 glatt, 1 Hydraulik, Kabel, Bolzen und Aufkleber, 2 noch viel mehr davon
var fw := Color(0, 0, 0, 0)   # eigene Farbe der Waffen, sonst Hauptfarbe
func K(name: String, r: Transform3D) -> int:
	if not nr.has(name): nr[name] = ruhe.size(); ruhe.append(r)
	b.knochen(nr[name]); return nr[name]
# Rumpf-Massstab, Hoehe der Huefte, Beinstaerke, Schulterbreite (halb), Schulterhoehe, Waffenplatz [x, y, z], Halshoehe
const RAHMEN := {
	"niete": {r = 0.78, hy = 2.75, s = 0.74, sx = 1.22, sy = 1.12, wp = [0.60, 1.72, 0.25]},
	"zange": {r = 1.0, hy = 3.65, s = 1.0, sx = 1.52, sy = 1.56, wp = [0.84, 2.14, 0.35]},
	"darksider": {r = 1.36, hy = 4.7, s = 1.34, sx = 2.20, sy = 2.02, wp = [1.22, 2.78, 0.55]},
	"ramme": {r = 1.30, hy = 3.35, s = 1.22, sx = 2.05, sy = 1.95, wp = [0.98, 3.05, 0.95], bein = "huf"},
	"feile": {r = 0.98, hy = 3.75, s = 0.80, sx = 0.98, sy = 1.18, wp = [0.50, 1.78, 0.42], bein = "vogel", al = 0.86},
	"meissel": {r = 1.06, hy = 4.55, s = 0.96, sx = 1.62, sy = 1.72, wp = [0.86, 2.10, 0.50], bein = "klinge"},
	"amboss": {r = 1.34, hy = 2.35, s = 1.16, sx = 2.30, sy = 1.18, wp = [1.10, 2.16, 0.45], bein = "block", al = 0.72},
	"hochofen": {r = 1.62, hy = 3.95, s = 1.50, sx = 2.52, sy = 2.55, wp = [1.30, 3.35, -0.10], bein = "block"},
	# Nicos zehn Arten zu MX-4b (Formen in entwurf.gd). hu = feste Huefthoehe auch ohne Beine
	"scout": {r = 1.10, hy = 2.80, s = 0.78, sx = 1.16, sy = 1.14, wp = [0.80, 1.62, 0.30], wt = 0.25, bein = "vogel", kant = true, spreiz = 1.05},
	"titan": {r = 1.26, hy = 5.45, s = 1.16, sx = 1.78, sy = 2.00, wp = [1.48, 2.30, 0.30], bein = "ritter", kant = true},
	"phantom": {r = 0.92, hy = 4.55, s = 0.90, sx = 1.20, sy = 1.50, wp = [0.5, 2.0, 0.5], bein = "klingenlauf", kant = true},
	"spider": {r = 1.30, hy = 2.85, s = 1.10, sx = 0.80, sy = 1.72, wp = [0.5, 1.6, 0.5], wt = 0.45, bein = "spinne", kant = true},
	"viper": {r = 0.92, hy = 4.60, s = 0.90, sx = 1.06, sy = 1.50, wp = [0.5, 2.0, 0.5], bein = "stelze", kant = true},
	"crusher": {r = 1.30, hy = 3.10, s = 1.18, sx = 2.00, sy = 2.10, wp = [0.9, 2.4, 0.5], bein = "stempel", kant = true},
	"atlas": {r = 1.34, hy = 3.05, hu = 3.05, s = 1.14, sx = 2.02, sy = 1.72, wp = [0.9, 2.4, 0.5], kant = true},
	"specter": {r = 1.02, hy = 3.70, hu = 3.70, s = 0.96, sx = 1.22, sy = 1.50, wp = [0.5, 2.0, 0.5], bein = "dreirad", kant = true},
	"aegis": {r = 1.32, hy = 3.60, hu = 3.60, s = 1.12, sx = 1.98, sy = 2.05, wp = [0.9, 2.4, 0.5], kant = true},
	"bastion": {r = 1.28, hy = 3.60, s = 1.16, sx = 1.96, sy = 1.94, wp = [0.9, 2.4, 0.5], bein = "bunker", kant = true}}

func _init(bau: Bau, tt: Transform3D, lack: Color, lack2: Color, li := Color(1.0, 0.55, 0.16)) -> void:
	b = bau; t = tt; f1 = lack; f2 = lack2; licht = li
func T(p: Vector3, rx := 0.0, ry := 0.0, rz := 0.0) -> Transform3D:
	return t * Transform3D(Basis.from_euler(Vector3(deg_to_rad(rx), deg_to_rad(ry), deg_to_rad(rz))), p)
func _skal(s: float) -> Transform3D: return Transform3D(Basis().scaled(Vector3.ONE * s), Vector3.ZERO)
# Ringe entlang X spiegeln
static func sp(R: Array, x: float) -> Array:
	if x > 0: return R
	var o := []
	for r in R:
		var q: Array = r.duplicate(); q[3] = -q[3]
		if q.size() > 6: q[6] = 180.0 - r[7]; q[7] = 180.0 - r[6]
		o.append(q)
	return o

func baue(o: Dictionary) -> void:
	var R: Dictionary = RAHMEN[o.rahmen]; var s: float = R.s; var u: String = o.get("unten", "zweibein"); var hy: float = R.hy
	panzer = o.get("panzer", 0); det = o.get("det", 0); fw = o.get("waffenfarbe", fw); b.haupt = Color(f1.r, f1.g, f1.b, 1.0)
	match u:
		"vierbein": hy *= 0.92
		"ketten": hy = 2.2 * s
		"raeder": hy = 2.0 * s
		"hover": hy = 1.85 * s
	hy = R.get("hu", hy)
	masse = {hy = hy, s = s, r = R.r, unten = u, sy = R.sy, sx = R.sx}
	K("unten", Transform3D(Basis(), Vector3(0, hy, 0)))
	call("_" + u, hy, s, R.r, o)
	b.knochen(nr["unten"])
	_taille(hy, R.r)
	if panzer >= 2:      # Schuerzen an der Huefte
		for x in [-1.0, 1.0]: b.platte(T(Vector3(0, hy, 0)), sp([[0.10 * s, 0.86 * R.r, 0.62 * R.r, 0, 0, 2.6, -36, 36], [-0.30 * s, 1.02 * R.r + 0.24 * s, 0.70 * R.r, 0, 0, 2.6, -38, 38], [-0.62 * s, 1.0 * R.r + 0.26 * s, 0.60 * R.r, 0, 0, 2.6, -28, 28]], x), PZ, 0.08 * s, 0.0, 8, Bau.METALL, 0.0, true); b.stab(t * Vector3(x * 0.40 * R.r, hy - 0.04, 0), t * Vector3(x * (0.96 * R.r + 0.12 * s), hy - 0.10 * s, 0), 0.10 * s, DK, Bau.METALL, 10)      # Traeger der Schuerze
	t = Transform3D(Basis(), Vector3(0, hy + 0.28, 0)); var tr := t
	K("rumpf", tr)
	t = tr * _skal(R.r); call("_rumpf_" + o.rahmen, o)
	if det > 0: _technik_rumpf(o.rahmen)
	if panzer >= 4: b.platte(T(Vector3(0, -0.14 if o.rahmen == "scout" else 0.0, 0)), [[0.44, 1.26, 1.42, 0, -0.10, 2.7, 128, 412], [0.62, 1.20, 1.34, 0, -0.10, 2.7, 124, 416], [0.76, 1.12, 1.22, 0, -0.10, 2.7, 130, 410]] if o.rahmen == "spider" else [[1.52, 1.20, 1.06, 0, 0.02, 2.7, 128, 412], [1.80, 1.12, 0.98, 0, 0.02, 2.7, 124, 416], [2.02, 0.98, 0.84, 0, 0.02, 2.7, 130, 410]] if o.rahmen != "ramme" else [[1.56, 1.48, 1.16, 0, 0.02, 2.7, 128, 412], [1.92, 1.36, 1.02, 0, 0.02, 2.7, 124, 416], [2.10, 1.20, 0.90, 0, 0.02, 2.7, 130, 410]], PZ, 0.07, 0.10, 14, Bau.METALL, 0.0, true)
	t = tr
	punkte["kern"] = tr * Vector3(0, R.sy * 0.8, 0)
	for i in 2:
		var x := -1.0 if i == 0 else 1.0
		_arm(Vector3(x * R.sx, R.sy, 0), x, s, (o.get("arme", ["", ""]) as Array)[i], i)
		var art: String = (o.get("schultern", ["", ""]) as Array)[i]
		if art != "": _schulterwaffe(x, i, art, R)
	t = Transform3D()

func _schulterwaffe(x: float, i: int, art: String, R: Dictionary) -> void:
	var s: float = R.s; b.knochen(nr["rumpf"])
	var tt := T(Vector3(x * R.wp[0], R.wp[1], R.wp[2]))
	b.dreh(tt, [[0.34 * s, -0.42 * s], [0.30 * s, 0.0], [0.40 * s, 0.06 * s], [0.40 * s, 0.20 * s], [0.01, 0.22 * s]], DK, Bau.METALL, 14)
	if R.has("wt"): b.dreh(tt, [[0.24 * s, -(0.42 + R.wt) * s], [0.24 * s, -0.30 * s]], DK, Bau.METALL, 12)      # Saeule bis auf den Rumpf
	var dp := tt * Vector3(0, 0.60 * s, 0); K("schulter%d" % i, Transform3D(Basis(), dp))
	waffe(Transform3D(Basis().scaled(Vector3.ONE * s * 0.92), dp), art, "schulter%d" % i)

func _taille(hy: float, r: float) -> void: b.dreh(T(Vector3(0, hy, 0)), [[0.62 * r, -0.12], [0.70 * r, -0.02], [0.70 * r, 0.14], [0.58 * r, 0.22], [0.50 * r, 0.42]], DK, Bau.METALL, 20)
# ---------------------------------------------------------------- Beine
func _gelenk(p: Vector3, r: float, br: float, achse := Vector3.RIGHT, kappe := true) -> void:
	var z := t * Bau.zw(p - achse * br * 0.5, p + achse * br * 0.5)
	b.dreh(z, [[r * 0.72, -0.5 * br], [r * 0.80, -0.40 * br], [r, -0.32 * br], [r, 0.32 * br], [r * 0.80, 0.40 * br], [r * 0.72, 0.5 * br]], DK, Bau.METALL, 12)
	for q in [-1, 1]:
		var P := [[r * 0.72, 0.5 * br], [r * 0.50, 0.55 * br], [0.01, 0.56 * br]] if kappe else [[r * 0.72, 0.5 * br], [0.01, 0.5 * br]]
		if q < 0: P.reverse(); P = P.map(func(k): return [k[0], -k[1]])
		b.dreh(z, P, f2 if kappe else ST, Bau.LACK if kappe else Bau.METALL, 12)
func _ober(G: Transform3D, l: float, s: float, x: float) -> void:   # Oberschenkel, Huefte im Ursprung, zeigt nach -Y
	b.loft(G, [[0.05 * s, 0.24 * s, 0.30 * s, 0, 0, 2.6], [-l * 0.35, 0.27 * s, 0.34 * s, 0, 0.02 * s, 2.6], [-l, 0.20 * s, 0.24 * s, 0, 0, 2.6]], DK, Bau.METALL, 12)
	b.loft(G, [[-l * 0.45, 0.40 * s, 0.48 * s, 0, 0, 2.7], [-l * 0.37, 0.40 * s, 0.48 * s, 0, 0, 2.7]], DK, Bau.METALL, 14)      # Spant traegt die Schale
	b.platte(G, sp([[-0.02 * s, 0.38 * s, 0.44 * s, 0, 0, 2.7, -165, 35], [-l * 0.22, 0.45 * s, 0.54 * s, 0, -0.02 * s, 2.7, -170, 45], [-l * 0.55, 0.42 * s, 0.50 * s, 0, -0.02 * s, 2.7, -168, 40], [-l * 0.86, 0.32 * s, 0.36 * s, 0, 0, 2.7, -150, 10]], x), f1, 0.07 * s, 0.0, 10)
	b.platte(G, sp([[-l * 0.14, 0.45 * s, 0.50 * s, 0.03 * s, 0, 2.6, -38, 38], [-l * 0.36, 0.47 * s, 0.54 * s, 0.04 * s, 0, 2.6, -44, 44], [-l * 0.60, 0.43 * s, 0.46 * s, 0.03 * s, 0, 2.6, -30, 30]], x), f2, 0.06 * s, 0.02 * s, 6)
	if det > 0:
		var A := sp([[-l * 0.22, 0.45 * s, 0.54 * s, 0, -0.02 * s, 2.7], [-l * 0.55, 0.42 * s, 0.50 * s, 0, -0.02 * s, 2.7], [-l * 0.86, 0.32 * s, 0.36 * s, 0, 0, 2.7]], x)
		b.bolzen(G, A, [[0.1, -118], [0.1, -62], [1.5, -112], [1.5, -68]], 0.0, 0.045 * s); b.aufkleber(G, A, 0.25, 1.15, -122, -58, 0.0, 15, Color(0.85, 0.83, 0.76))
		for q in [0.0, 0.10]: b.zug(G, [[Vector3(-x * 0.20 * s, 0.10 * s, 0.34 * s + q * s), 0.035 * s, 0.035 * s], [Vector3(-x * 0.24 * s, -l * 0.35, 0.52 * s + q * s), 0.035 * s, 0.035 * s], [Vector3(-x * 0.16 * s, -l * 0.75, 0.44 * s + q * s), 0.035 * s, 0.035 * s], [Vector3(-x * 0.08 * s, -l * 0.98, 0.26 * s + q * s), 0.035 * s, 0.035 * s]], Vector3.RIGHT, GU if q > 0.0 else KABEL, Bau.GUMMI, 6, 2.0)
	if det > 1:
		b.bolzen(G, sp([[-l * 0.14, 0.45 * s, 0.50 * s, 0.03 * s, 0, 2.6], [-l * 0.60, 0.43 * s, 0.46 * s, 0.03 * s, 0, 2.6]], x), [[0.15, 28 if x > 0 else 152], [0.15, -28 if x > 0 else 208], [0.9, 18 if x > 0 else 162], [0.9, -18 if x > 0 else 198]], 0.05 * s, 0.05 * s)
		for q in [-0.2, 0.2]: b.kolben(G * Vector3(q * s, 0.02 * s, 0.42 * s), G * Vector3(q * s, -l * 0.86, 0.36 * s), 0.055 * s)
		for i in 4: b.dreh(G * Transform3D(Basis(), Vector3(0, -l * (0.86 + i * 0.03), 0)), [[0.22 * s, -0.012 * s], [0.31 * s, 0.0], [0.22 * s, 0.012 * s]], ST, Bau.METALL, 14)
func _unter(G: Transform3D, l: float, s: float, x: float) -> void:   # Unterschenkel, Knie im Ursprung
	b.loft(G, [[0.0, 0.20 * s, 0.22 * s, 0, 0, 2.6], [-l * 0.4, 0.22 * s, 0.26 * s, 0, 0.04 * s, 2.6], [-l, 0.17 * s, 0.17 * s, 0, 0, 2.6]], DK, Bau.METALL, 12)
	for q in [0.32, 0.74]: b.loft(G, [[-l * q - 0.05 * s, 0.38 * s, 0.45 * s, 0, 0.01 * s, 2.8], [-l * q + 0.05 * s, 0.38 * s, 0.45 * s, 0, 0.01 * s, 2.8]], DK, Bau.METALL, 14)      # Spanten tragen die Schale
	# Schienbeinschale: unten weiter, laeuft wie ein Stiefel aus
	b.platte(G, sp([[-0.20 * s, 0.30 * s, 0.38 * s, 0, 0, 2.8, -165, -15], [-l * 0.30, 0.42 * s, 0.50 * s, 0, 0.0, 2.8, -188, 8], [-l * 0.62, 0.44 * s, 0.50 * s, 0, 0.02 * s, 2.8, -194, 14], [-l * 0.90, 0.36 * s, 0.40 * s, 0, 0.0, 2.8, -180, 0]], x), f1, 0.07 * s, 0.0, 10, Bau.LACK, 0.0, true)
	b.platte(G, sp([[-l * 0.20, 0.30 * s, 0.34 * s, 0, 0.04 * s, 2.5, 42, 138], [-l * 0.38, 0.38 * s, 0.44 * s, 0, 0.05 * s, 2.5, 30, 150], [-l * 0.66, 0.32 * s, 0.36 * s, 0, 0.03 * s, 2.5, 42, 138]], x), f1, 0.06 * s, 0.0, 8)
	# Kniekappe
	b.platte(G, sp([[0.30 * s, 0.24 * s, 0.34 * s, 0, 0, 2.4, -140, -40], [0.10 * s, 0.33 * s, 0.46 * s, 0, 0, 2.4, -155, -25], [-0.18 * s, 0.33 * s, 0.50 * s, 0, 0, 2.4, -150, -30], [-0.46 * s, 0.22 * s, 0.50 * s, 0, 0, 2.4, -125, -55]], x), f2, 0.08 * s, 0.05 * s, 8)
	b.kasten(G * Transform3D(Basis(), Vector3(0, -l * 0.52, -0.53 * s)), Vector3(0.07 * s, l * 0.22, 0.05 * s), licht, Bau.GLAS, 0.015, 3.0)
	if det > 0:
		var A := sp([[-0.20 * s, 0.30 * s, 0.38 * s, 0, 0, 2.8], [-l * 0.30, 0.42 * s, 0.50 * s, 0, 0.0, 2.8], [-l * 0.62, 0.44 * s, 0.50 * s, 0, 0.02 * s, 2.8], [-l * 0.90, 0.36 * s, 0.40 * s, 0, 0.0, 2.8]], x); var au := -30.0 if x > 0 else -150.0
		b.aufkleber(G, A, 1.55, 2.25, au - 30, au + 30, 0.0, 12); b.bolzen(G, A, [[1.1, au - 14], [1.1, au + 30], [2.8, au - 8], [2.8, au + 22]], 0.0, 0.05 * s)
		b.platte(G, sp([[-l * 0.26, 0.42 * s, 0.50 * s, 0, 0, 2.8, -16, 22], [-l * 0.56, 0.44 * s, 0.50 * s, 0, 0.02 * s, 2.8, -18, 24]], x), DK, 0.03 * s, 0.015 * s, 5, Bau.METALL)
		for i in 4: b.kasten(G * Transform3D(Basis(Vector3.BACK, x * 0.35), Vector3(x * 0.455 * s, -l * (0.30 + i * 0.07), 0.02 * s)), Vector3(0.06 * s, 0.05 * s, 0.30 * s), ST, Bau.METALL, 0.012)
		for q in [-1.0, 1.0]: b.kolben(G * Vector3(q * 0.17 * s, -l * 0.42, 0.40 * s), G * Vector3(q * 0.13 * s, -l * 1.02, 0.20 * s), 0.055 * s)      # Achillessehnen
	if det > 1:
		for q in [-1.0, 1.0]:
			b.zug(G, [[Vector3(q * 0.18 * s, -0.05 * s, 0.24 * s), 0.035 * s, 0.035 * s], [Vector3(q * 0.44 * s, -l * 0.25, 0.42 * s), 0.035 * s, 0.035 * s], [Vector3(q * 0.42 * s, -l * 0.7, 0.44 * s), 0.035 * s, 0.035 * s], [Vector3(q * 0.16 * s, -l * 0.98, 0.20 * s), 0.035 * s, 0.035 * s]], Vector3.RIGHT, GU, Bau.GUMMI, 6, 2.0)
			b.kolben(G * Vector3(q * 0.40 * s, -l * 0.66, -0.22 * s), G * Vector3(q * 0.26 * s, -l * 1.04, -0.18 * s), 0.05 * s)
func _bein(i: int, h: Vector3, k: Vector3, a: Vector3, s: float, x: float) -> void:
	var o := t * Bau.zw(k, h); o.origin = t * h; var un := t * Bau.zw(a, k); un.origin = t * k
	var ko := K("ober%d" % i, o); _ober(o, h.distance_to(k), s, x); _gelenk(h, 0.40 * s, 0.78 * s)
	var ku := K("unter%d" % i, un); _unter(un, a.distance_to(k), s, x); _gelenk(k, 0.29 * s, 0.72 * s); _gelenk(a, 0.22 * s, 0.56 * s, Vector3.RIGHT, false)
	b.knochen(ko)
	for q in [-0.15, 0.15]: b.kolben(o * Vector3(q * s, -h.distance_to(k) * 0.55, 0.40 * s), un * Vector3(q * s, -a.distance_to(k) * 0.30, 0.36 * s), 0.075 * s, ku)
	if det > 0:      # Hydraulik von der Huefte zum Oberschenkel, vorn aussen
		b.knochen(nr["unten"]); b.kolben(t * (h + Vector3(-x * 0.42 * s, 0.20 * s, -0.36 * s)), o * Vector3(-x * 0.10 * s, -h.distance_to(k) * 0.42, -0.44 * s), 0.07 * s, ko); b.knochen(ko)
func _fuss(a: Vector3, s: float, hebt := 0.0) -> void:
	var g := T(a, hebt); var y := -0.52 * s
	var I := func(p: Vector3, ry := 0.0) -> Transform3D: return g * Transform3D(Basis(Vector3.UP, deg_to_rad(ry)), p)
	b.loft(I.call(Vector3(0, y, 0)), [[0.10 * s, 0.46 * s, 0.62 * s, 0, -0.05 * s, 3.2], [0.26 * s, 0.44 * s, 0.58 * s, 0, -0.03 * s, 3.0], [0.44 * s, 0.32 * s, 0.38 * s, 0, 0.04 * s, 2.8], [0.62 * s, 0.22 * s, 0.24 * s, 0, 0.05 * s, 2.6]], f1, Bau.LACK, 16, 0.05 * s)
	for q in [-1, 1]:   # Zehen
		b.loft(I.call(Vector3(q * 0.25 * s, y, -0.62 * s), -q * 7.0), [[0.08 * s, 0.20 * s, 0.44 * s, 0, -0.06 * s, 3.0], [0.22 * s, 0.19 * s, 0.38 * s, 0, -0.02 * s, 2.8], [0.36 * s, 0.13 * s, 0.22 * s, 0, 0.10 * s, 2.6]], f2, Bau.LACK, 12, 0.05 * s)
	b.loft(I.call(Vector3(0, y, 0.62 * s)), [[0.08 * s, 0.24 * s, 0.28 * s, 0, 0, 2.8], [0.32 * s, 0.16 * s, 0.18 * s, 0, -0.06 * s, 2.6]], DK, Bau.METALL, 12, 0.05 * s)
	b.loft(I.call(Vector3(0, y, 0)), [[0.0, 0.50 * s, 0.98 * s, 0, -0.14 * s, 3.4], [0.11 * s, 0.50 * s, 0.98 * s, 0, -0.14 * s, 3.4]], GU, Bau.GUMMI, 14)
static func knie(h: Vector3, a: Vector3, l1: float, l2: float, vor: Vector3) -> Vector3:
	var d := a - h; var L := minf(d.length(), (l1 + l2) * 0.999); var u := d.normalized(); var x := (l1 * l1 - l2 * l2 + L * L) / (2.0 * L)
	return h + u * x + (vor - u * vor.dot(u)).normalized() * sqrt(maxf(0.0, l1 * l1 - x * x))
func _zweibein(hy: float, s: float, r: float, o: Dictionary) -> void:
	b.loft(T(Vector3(0, hy, 0)), [[-0.62 * s, 0.30 * r, 0.30 * r, 0, 0, 2.6], [-0.36 * s, 0.52 * r, 0.46 * r, 0, 0, 2.8], [-0.04, 0.62 * r, 0.52 * r, 0, 0, 2.8]], DK, Bau.METALL, 16, 0.06)
	b.platte(T(Vector3(0, hy, 0)), [[-0.02, 0.60 * r, 0.56 * r, 0, 0, 2.6, -130, -50], [-0.34 * s, 0.56 * r, 0.62 * r, 0, 0, 2.6, -128, -52], [-0.86 * s, 0.30 * r, 0.52 * r, 0, 0, 2.6, -115, -65]], f2, 0.07 * s, 0.03, 8)
	b.platte(T(Vector3(0, hy, 0)), [[-0.02, 0.60 * r, 0.56 * r, 0, 0, 2.6, 50, 130], [-0.60 * s, 0.46 * r, 0.54 * r, 0, 0, 2.6, 58, 122]], f1, 0.07 * s, 0.03, 8)
	masse.fy = 0.52 * s; masse.l = hy * 0.52; masse.haft = []; masse.heim = []
	for i in 2:
		var x := -1.0 if i == 0 else 1.0; var h := Vector3(x * 0.80 * r, hy - 0.22 * s, 0.0)
		var a := Vector3(x * (0.86 * r + 0.14 * s), 0.52 * s, 0.10 * s); var g := hy * 0.52
		masse.haft.append(h - Vector3(0, hy, 0)); masse.heim.append(a)
		_bein(i, h, knie(h, a, g, g, Vector3(0, 0, -1)), a, s, x); K("fuss%d" % i, Transform3D(Basis(), a)); _fuss(a, s, 0.0)
func _vierbein(hy: float, s: float, r: float, o: Dictionary) -> void:
	b.loft(T(Vector3(0, hy, 0)), [[-0.55 * s, 0.6 * r, 0.7 * r, 0, 0, 2.6], [-0.28 * s, 0.98 * r, 1.12 * r, 0, 0, 2.6], [-0.05, 0.80 * r, 0.92 * r, 0, 0, 2.6]], f1, Bau.LACK, 20, 0.08)
	masse.fy = 0.34 * s; masse.haft = []; masse.heim = []; masse.ri = []
	for i in 4:
		var x := -1.0 if i % 2 == 0 else 1.0; var z := -1.0 if i < 2 else 1.0; var ri := Vector3(x * 0.80, 0, z * 0.62).normalized()
		var h := Vector3(x * 0.88 * r, hy - 0.25 * s, z * 0.86 * r); var a := h + ri * 2.0 * s; a.y = 0.34 * s
		var k := h + ri * 1.05 * s + Vector3(0, 0.62 * s, 0); var qu := ri.cross(Vector3.UP)
		var G := t * Bau.zw(k, h, Vector3(0, 1, 0)); G.origin = t * h; var U := t * Bau.zw(a, k, ri); U.origin = t * k
		masse.haft.append(h - Vector3(0, hy, 0)); masse.heim.append(a); masse.ri.append(ri); masse.l = h.distance_to(k); masse.l2 = a.distance_to(k)
		K("ober%d" % i, G); _ober(G, h.distance_to(k), s * 0.92, x); _gelenk(h, 0.42 * s, 0.7 * s, Vector3.UP)
		K("unter%d" % i, U); _unter(U, a.distance_to(k), s * 0.92, x); _gelenk(k, 0.29 * s, 0.7 * s, qu)
		K("fuss%d" % i, Transform3D(Basis(), a))
		b.dreh(T(Vector3(a.x, 0, a.z)), [[0.50 * s, 0.0], [0.56 * s, 0.05 * s], [0.56 * s, 0.12 * s], [0.46 * s, 0.22 * s], [0.26 * s, 0.34 * s], [0.16 * s, 0.52 * s]], f2, Bau.LACK, 16)
static func kettenpunkt(w: float, s: float) -> Vector3:     # Bahn der Kette, vorn hochgezogen, runde Umlenkung
	var p := Bau._rp([0, 2.05 * s, 0.66 * s, 0, 0, 3.0], w)
	return Vector3(0, 0.70 * s + p.z + 0.10 * s * maxf(0.0, -p.x / (2.05 * s)) * (1.0 if p.z < 0 else 0.0), p.x)
static func kettenglied(w: float, w2: float, s: float) -> Transform3D:
	var A := kettenpunkt(w, s); var B := kettenpunkt(w2, s)
	return Transform3D(Bau.zw(A, B, Vector3(1, 0, 0)).basis, A.lerp(B, 0.5))
const GLIEDER := 30
func _ketten(hy: float, s: float, r: float, _o: Dictionary) -> void:
	b.loft(T(Vector3(0, hy, 0)), [[-1.25 * s, 0.80 * r, 1.30 * s, 0, 0, 3.2], [-0.72 * s, 0.98 * r, 1.65 * s, 0, 0, 3.2], [-0.05, 0.72 * r, 0.95 * s, 0, 0, 2.8]], f1, Bau.LACK, 20, 0.10 * s)
	for x in [-1.0, 1.0]:
		var c := Vector3(x * (0.92 * r + 0.50 * s), 0, 0); var br := 0.80 * s
		masse.kx = absf(c.x); masse.rad = 0.66 * s
		for i in GLIEDER:
			var w := TAU * i / GLIEDER; var w2 := TAU * (i + 1) / GLIEDER; var G := kettenglied(w, w2, s); G.origin += c
			K("kette%d_%d" % [0 if x < 0 else 1, i], G); var schalt := b.schatten; b.schatten = false
			b.keil(G, Vector2(0.12 * s, br), Vector2(0.12 * s, br), kettenpunkt(w, s).distance_to(kettenpunkt(w2, s)) * 0.99, GU, Bau.GUMMI, Vector2.ZERO, 0.03); b.schatten = schalt
		b.knochen(nr["unten"])
		for z in [-0.85, 0.85]: b.stab(t * Vector3(x * 0.50 * r, hy - 0.95 * s, z * s), t * (c + Vector3(-x * 0.20 * s, 0.92 * s, z * s)), 0.16 * s, DK, Bau.METALL, 10)      # Achstraeger zwischen Wanne und Laufwerk
		for z in [-1.25, -0.62, 0.0, 0.62, 1.25]: _gelenk(c + Vector3(0, 0.46 * s, z * s), 0.30 * s, br * 1.04)
		b.loft(T(c + Vector3(0, 0.78 * s, 0)), [[-0.22 * s, br * 0.40, 1.45 * s, 0, 0, 3.4], [0.30 * s, br * 0.40, 1.55 * s, 0, 0, 3.4]], DK, Bau.METALL, 14, 0.06 * s)
		b.loft(T(c + Vector3(0, 1.46 * s, 0)), [[0.0, br * 0.64, 2.00 * s, 0, 0, 3.4], [0.16 * s, br * 0.60, 1.80 * s, 0, 0, 3.2], [0.32 * s, br * 0.36, 1.15 * s, 0, 0.1 * s, 3.0]], f1, Bau.LACK, 20, 0.07 * s)
		b.loft(T(c + Vector3(x * 0.44 * s, 0.98 * s, 0.05 * s), 0, 0, 0), [[-0.26 * s, 0.05 * s, 1.0 * s, 0, 0, 3.0], [0.0, 0.10 * s, 1.35 * s, 0, 0, 3.0], [0.40 * s, 0.09 * s, 1.55 * s, 0, 0, 3.0]], f2, Bau.LACK, 14, 0.04 * s)
func _raeder(hy: float, s: float, r: float, _o: Dictionary) -> void:
	b.loft(T(Vector3(0, hy, 0)), [[-0.85 * s, 0.56 * r, 1.55 * s, 0, 0, 3.0], [-0.45 * s, 0.78 * r, 1.95 * s, 0, 0, 3.0], [-0.05, 0.66 * r, 0.95 * s, 0, 0, 2.8]], f1, Bau.LACK, 20, 0.10 * s)
	var R := 0.72 * s; masse.rad = R; masse.rz = 1.52 * s; masse.kx = 0.86 * r + 0.62 * s
	for x in [-1.0, 1.0]:
		for z in [-1.0, 1.0]:
			var c := Vector3(x * (0.86 * r + 0.62 * s), R, z * 1.52 * s); var A := T(c, 0, 0, -90 * x)
			K("rad%d" % ((0 if z < 0 else 2) + (0 if x < 0 else 1)), Transform3D(Basis(), c))
			b.dreh(A, [[R * 0.62, -0.30 * s], [R * 0.90, -0.30 * s], [R, -0.18 * s], [R, 0.18 * s], [R * 0.90, 0.30 * s], [R * 0.62, 0.30 * s]], GU, Bau.GUMMI, 22)
			for i in 16: b.keil(A * Transform3D(Basis(Vector3.UP, TAU * i / 16.0), Vector3.ZERO) * Transform3D(Basis(Vector3.UP, 0.0), Vector3(R * 0.985, 0, 0)), Vector2(0.09 * s, 0.13 * s), Vector2(0.09 * s, 0.13 * s), 0.46 * s, GU, Bau.GUMMI, Vector2.ZERO, 0.03)
			b.dreh(A, [[R * 0.64, 0.20 * s], [R * 0.60, 0.31 * s], [R * 0.44, 0.22 * s], [R * 0.30, 0.24 * s], [R * 0.24, 0.34 * s], [0.01, 0.36 * s]], f2, Bau.LACK, 16)
			b.knochen(nr["unten"])
			b.stab(T(Vector3.ZERO) * Vector3(x * 0.4 * r, hy - 0.42 * s, z * 1.0 * s), t * (c + Vector3(x * 0.27 * s, 0, 0)), 0.15 * s, DK, Bau.METALL, 10)
			b.kolben(t * Vector3(x * 0.55 * r, hy - 0.15 * s, z * 0.9 * s), t * (c + Vector3(-x * 0.34 * s, 0.12 * s, 0)), 0.09 * s); b.stab(t * Vector3(x * 0.50 * r, hy - 0.40 * s, z * 1.35 * s), t * (c + Vector3(-x * 0.22 * s, R * 1.17, 0)), 0.07 * s, DK, Bau.METALL, 8)      # Halter des Kotfluegels
			# Kotfluegel ueber dem Rad
			b.platte(T(c) * Transform3D(Basis(Vector3(0, 0, 1), -PI / 2), Vector3.ZERO), [[-0.40 * s, R * 1.10, R * 1.10, 0, 0, 2.0, 118, 242], [-0.30 * s, R * 1.24, R * 1.24, 0, 0, 2.0, 112, 248], [0.30 * s, R * 1.24, R * 1.24, 0, 0, 2.0, 112, 248], [0.40 * s, R * 1.10, R * 1.10, 0, 0, 2.0, 118, 242]], f1, 0.07 * s, 0.0, 12)

# Schwebefahrwerk: Rumpfwanne mit vier schwenkbaren Schubduesen
func _hover(hy: float, s: float, r: float, _o: Dictionary) -> void:
	var c0 := T(Vector3(0, hy, 0)); masse.kx = 1.0 * r + 0.55 * s; masse.rad = 0.6 * s; masse.pods = []
	b.loft(c0, [[-1.05 * s, 0.34 * r, 0.55 * s, 0, 0, 2.6], [-0.72 * s, 0.70 * r, 1.05 * s, 0, 0, 2.6], [-0.34 * s, 0.92 * r, 1.42 * s, 0, 0, 2.6], [-0.06, 0.66 * r, 0.86 * s, 0, 0, 2.5]], f1, Bau.LACK, 22, 0.09 * s)
	for z in [-1.0, 1.0]: b.platte(c0, [[-0.74 * s, 0.72 * r, 1.08 * s, 0, 0, 2.6, 90 * z - 30, 90 * z + 30], [-0.34 * s, 0.94 * r, 1.45 * s, 0, 0, 2.6, 90 * z - 26, 90 * z + 26], [-0.10 * s, 0.74 * r, 1.00 * s, 0, 0, 2.6, 90 * z - 20, 90 * z + 20]], f2, 0.07 * s, 0.04 * s, 8)
	b.kasten(c0 * Transform3D(Basis(), Vector3(0, -0.44 * s, -1.46 * s)), Vector3(0.52 * s, 0.07 * s, 0.06 * s), licht, Bau.GLAS, 0.015, 3.2)
	b.dreh(c0, [[0.46 * s, -1.34 * s], [0.52 * s, -1.30 * s], [0.44 * s, -1.02 * s]], ST, Bau.METALL, 18); b.dreh(c0, [[0.01, -1.24 * s], [0.44 * s, -1.24 * s]], GL, Bau.GLAS, 16, 4.0)
	for x in [-1.0, 1.0]:
		for z in [-1.0, 1.0]:
			var i := (0 if z < 0 else 2) + (0 if x < 0 else 1); var c := Vector3(x * (0.96 * r + 0.78 * s), hy - 0.42 * s, z * 1.30 * s)
			b.stab(c0 * Vector3(x * 0.62 * r, -0.40 * s, z * 0.80 * s), t * c, 0.17 * s, DK, Bau.METALL, 10); b.kolben(c0 * Vector3(x * 0.62 * r, -0.12 * s, z * 0.55 * s), t * (c + Vector3(-x * 0.45 * s, 0.32 * s, 0)), 0.075 * s)
			K("pod%d" % i, Transform3D(Basis(), t * c)); var g := T(c); masse.pods.append(c)
			b.dreh(g, [[0.44 * s, -0.66 * s], [0.60 * s, -0.56 * s], [0.70 * s, -0.20 * s], [0.70 * s, 0.14 * s], [0.62 * s, 0.44 * s], [0.52 * s, 0.56 * s], [0.44 * s, 0.52 * s], [0.42 * s, 0.30 * s]], f1, Bau.LACK, 22)
			b.dreh(g, [[0.705 * s, -0.10 * s], [0.735 * s, -0.05 * s], [0.735 * s, 0.05 * s], [0.70 * s, 0.10 * s]], f2, Bau.LACK, 22)
			b.dreh(g, [[0.43 * s, 0.30 * s], [0.01, 0.30 * s]], GU, Bau.GUMMI, 16); b.dreh(g, [[0.14 * s, 0.30 * s], [0.12 * s, 0.46 * s], [0.01, 0.54 * s]], ST, Bau.METALL, 12)
			for q in 6: b.kasten(g * Transform3D(Basis(Vector3.UP, TAU * q / 6.0) * Basis(Vector3.RIGHT, 0.5), Vector3.ZERO) * Transform3D(Basis(), Vector3(0.27 * s, 0.36 * s, 0)), Vector3(0.32 * s, 0.025 * s, 0.14 * s), ST, Bau.METALL, 0.005)
			b.dreh(g, [[0.40 * s, -0.94 * s], [0.46 * s, -0.92 * s], [0.42 * s, -0.62 * s]], ST, Bau.METALL, 18); b.dreh(g, [[0.40 * s, -0.94 * s], [0.34 * s, -0.70 * s], [0.01, -0.68 * s]], GL, Bau.GLAS, 16, 3.5)
			b.loft(g * Transform3D(Basis(Vector3.BACK, -x * 1.25), Vector3(x * 0.66 * s, 0.06 * s, 0.16 * s)), [[0.0, 0.06 * s, 0.40 * s, 0, 0, 3.0], [0.52 * s, 0.035 * s, 0.22 * s, 0, 0.16 * s, 3.0]], f2, Bau.LACK, 12, 0.03 * s)
			if det > 0:
				var R := [[-0.20 * s, 0.70 * s, 0.70 * s, 0, 0, 2.0], [0.14 * s, 0.70 * s, 0.70 * s, 0, 0, 2.0], [0.44 * s, 0.62 * s, 0.62 * s, 0, 0, 2.0]]
				b.aufkleber(g, R, 1.1, 2.0, -110, -70, 0.0, 14); b.zug(t, [[c + Vector3(-x * 0.55 * s, 0.30 * s, 0.25 * s), 0.04 * s, 0.04 * s], [c + Vector3(-x * 0.85 * s, 0.55 * s, 0.12 * s), 0.04 * s, 0.04 * s], [Vector3(x * 0.60 * r, hy - 0.10 * s, z * 0.6 * s), 0.04 * s, 0.04 * s]], Vector3.UP, GU, Bau.GUMMI, 6, 2.0)
			b.knochen(nr["unten"])

# ---------------------------------------------------------------- Rumpf (im Massstab 1, Taille im Ursprung)
func _ruecken(H: float, z: float, br: float, o: Dictionary) -> void:   # Motorblock mit Kuehlschlitzen und Duesen
	b.loft(T(Vector3(0, 0, z)), [[H * 0.30, br * 0.70, 0.30, 0, -0.06, 3.0], [H * 0.50, br, 0.42, 0, 0, 3.0], [H * 0.86, br * 0.94, 0.44, 0, 0, 3.0], [H * 1.04, br * 0.66, 0.28, 0, -0.06, 2.8]], DK, Bau.METALL, 16, 0.07)
	b.platte(T(Vector3(0, 0, z)), [[H * 0.42, br * 0.9, 0.40, 0, 0, 3.0, 62, 118], [H * 0.62, br, 0.44, 0, 0, 3.0, 50, 130], [H * 0.90, br * 0.92, 0.44, 0, 0, 3.0, 56, 124]], f1, 0.06, 0.06, 8)
	for i in 3: b.kasten(T(Vector3(0, H * (0.56 + 0.10 * i), z + 0.52)), Vector3(br * (0.62 - 0.06 * absf(i - 1.0)), 0.075, 0.06), licht, Bau.GLAS, 0.025, 3.4)
	for x in [-1, 1]:
		b.dreh(T(Vector3(x * br * 0.80, H * 0.34, z + 0.18), 24), [[0.15, -0.46], [0.25, -0.44], [0.27, -0.34], [0.22, -0.10], [0.25, 0.10], [0.20, 0.30], [0.01, 0.38]], ST, Bau.METALL, 16)
		b.dreh(T(Vector3(x * br * 0.80, H * 0.34, z + 0.18), 24), [[0.01, -0.45], [0.21, -0.45]], Color(0.35, 0.72, 1.0), Bau.GLAS, 14, 4.0)
		if "kuehler" in o.get("module", []):
			for i in 3: b.loft(T(Vector3(x * br * 0.62, H * 0.98, z - 0.10 + i * 0.16), -8), [[0.0, 0.17, 0.035, 0, 0, 3.0], [0.46, 0.13, 0.03, 0, 0, 3.0]], ST, Bau.METALL, 10, 0.02)
func _auge(p: Vector3, br: float, h: float, tief: float) -> void:    # gewoelbtes Glasband
	b.platte(T(p), [[-h, br, tief, 0, 0, 2.2, -148, -32], [0, br, tief * 1.04, 0, 0, 2.2, -152, -28], [h, br * 0.96, tief * 0.98, 0, 0, 2.2, -148, -32]], licht, 0.05, 0.0, 12, Bau.GLAS, 2.2)
func _rumpf_zange(o: Dictionary) -> void:
	var H := 2.1
	b.loft(T(Vector3.ZERO), [[0.0, 0.48, 0.40, 0, 0, 2.6], [0.30, 0.56, 0.48, 0, 0, 2.6], [0.62, 0.86, 0.72, 0, 0, 2.7], [1.35, 1.12, 0.84, 0, 0, 2.7], [1.85, 0.90, 0.66, 0, 0.02, 2.7], [2.02, 0.56, 0.44, 0, 0.02, 2.6]], DK, Bau.METALL, 20, 0.05)
	# Bauchlamellen
	for i in 3: b.platte(T(Vector3(0, 0.06 + i * 0.17, 0)), [[0.0, 0.50 + 0.07 * i, 0.46 + 0.07 * i, 0, 0, 2.6, -140, -40], [0.15, 0.53 + 0.07 * i, 0.50 + 0.07 * i, 0, 0, 2.6, -142, -38]], f2, 0.05, 0.03, 8)
	# Brust: zwei grosse gewoelbte Backen, wie die Backen einer Zange, dazwischen das Auge
	for x in [-1.0, 1.0]:
		b.platte(T(Vector3.ZERO), sp([[0.50, 0.80, 0.80, 0, -0.06, 2.7, -84, -8], [0.82, 1.10, 1.06, 0, -0.10, 2.7, -80, 22], [1.24, 1.26, 1.18, 0, -0.12, 2.7, -72, 30], [1.62, 1.22, 1.02, 0, -0.08, 2.7, -68, 30], [1.90, 0.98, 0.74, 0, -0.02, 2.7, -70, 20]], x), f1, 0.10, 0.02, 12)
		b.platte(T(Vector3.ZERO), sp([[0.56, 0.84, 0.76, 0, 0.0, 2.7, 24, 74], [1.0, 1.18, 0.98, 0, 0.0, 2.7, 34, 74], [1.55, 1.18, 0.96, 0, 0.0, 2.7, 36, 74], [1.88, 0.96, 0.72, 0, 0.0, 2.7, 30, 74]], x), f1, 0.09, 0.0, 8)
		b.platte(T(Vector3.ZERO), sp([[0.94, 1.18, 1.14, 0, -0.11, 2.7, -66, -34], [1.22, 1.26, 1.19, 0, -0.12, 2.7, -62, -28], [1.46, 1.25, 1.12, 0, -0.10, 2.7, -58, -32]], x), f2, 0.06, 0.09, 6)
		# Lufteinlass oben
		b.loft(T(Vector3(x * 0.52, 1.86, -0.36), -18, 0, -x * 10), [[0.0, 0.26, 0.24, 0, 0, 2.8], [0.16, 0.20, 0.18, 0, 0.03, 2.8]], f2, Bau.LACK, 12, 0.05)
	b.loft(T(Vector3(0, 0, -0.96)), [[0.62, 0.15, 0.14, 0, 0.12, 2.4], [1.0, 0.20, 0.22, 0, 0, 2.4], [1.36, 0.20, 0.22, 0, 0, 2.4], [1.70, 0.14, 0.14, 0, 0.18, 2.4]], DK, Bau.METALL, 12, 0.05)
	b.kasten(T(Vector3(0, 1.16, -1.19)), Vector3(0.14, 0.46, 0.05), licht, Bau.GLAS, 0.02, 3.5)
	_ruecken(H, 0.72, 0.74, o)
	for x in [-1.0, 1.0]:   # Schlaeuche vom Motorblock zur Schulter
		for q in 2: b.zug(t, [[Vector3(x * 0.52, 0.98 + q * 0.22, 1.00), 0.05, 0.05], [Vector3(x * 0.86, 0.86 + q * 0.24, 1.10), 0.05, 0.05], [Vector3(x * 1.16, 0.98 + q * 0.24, 0.80), 0.05, 0.05], [Vector3(x * 1.26, 1.22 + q * 0.16, 0.40), 0.05, 0.05]], Vector3.UP, GU, Bau.GUMMI, 7, 2.0)
	# Kopf: flache Haube mit breitem Glasband
	b.dreh(T(Vector3(0, 2.02, -0.10)), [[0.32, -0.06], [0.30, 0.10], [0.24, 0.20]], DK, Bau.METALL, 14)
	b.loft(T(Vector3(0, 2.14, -0.18)), [[0.0, 0.34, 0.38, 0, 0.04, 2.5], [0.16, 0.42, 0.50, 0, 0, 2.5], [0.36, 0.40, 0.48, 0, 0.02, 2.4], [0.54, 0.22, 0.28, 0, 0.08, 2.2]], f1, Bau.LACK, 16, 0.05)
	_auge(Vector3(0, 2.36, -0.20), 0.43, 0.075, 0.53)
	b.platte(T(Vector3(0, 2.14, -0.18)), [[0.30, 0.42, 0.50, 0, 0.02, 2.4, -150, -30], [0.42, 0.36, 0.46, 0, 0.03, 2.3, -140, -40], [0.55, 0.22, 0.32, 0, 0.08, 2.2, -120, -60]], f2, 0.05, 0.05, 8)
	punkte["kopf"] = t * Vector3(0, 2.9, 0)
func _rumpf_niete(o: Dictionary) -> void:      # rundlicher Kessel mit einem grossen Auge
	b.loft(T(Vector3.ZERO), [[0.0, 0.42, 0.40, 0, 0, 2.2], [0.30, 0.55, 0.52, 0, 0, 2.2]], DK, Bau.METALL, 16)
	b.loft(T(Vector3.ZERO), [[0.22, 0.62, 0.60, 0, 0, 2.2], [0.60, 1.05, 1.02, 0, 0, 2.2], [1.10, 1.24, 1.18, 0, 0, 2.2], [1.60, 1.08, 1.04, 0, 0, 2.2], [2.00, 0.66, 0.66, 0, 0.02, 2.1]], f1, Bau.LACK, 24, 0.10)
	b.platte(T(Vector3.ZERO), [[0.92, 1.24, 1.19, 0, 0, 2.2, 24, 156], [1.10, 1.26, 1.21, 0, 0, 2.2, 20, 160], [1.28, 1.23, 1.18, 0, 0, 2.2, 24, 156]], f2, 0.06, 0.05, 12)
	for x in [-1.0, 1.0]: b.platte(T(Vector3.ZERO), sp([[0.92, 1.24, 1.19, 0, 0, 2.2, -58, 10], [1.10, 1.26, 1.21, 0, 0, 2.2, -62, 14], [1.28, 1.23, 1.18, 0, 0, 2.2, -58, 10]], x), f2, 0.06, 0.05, 8)
	b.dreh(T(Vector3(0, 1.22, -1.06), -84), [[0.52, -0.10], [0.54, 0.10], [0.46, 0.20], [0.38, 0.16]], DK, Bau.METALL, 22)
	b.dreh(T(Vector3(0, 1.22, -1.06), -84), [[0.40, 0.13], [0.30, 0.22], [0.16, 0.28], [0.01, 0.30]], licht, Bau.GLAS, 20, 2.6)
	b.platte(T(Vector3.ZERO), [[1.52, 1.06, 1.22, 0, -0.04, 2.2, -122, -58], [1.74, 0.90, 1.14, 0, -0.04, 2.2, -126, -54], [1.92, 0.70, 0.86, 0, 0, 2.2, -120, -60]], f2, 0.07, 0.06, 8)
	b.stab(T(Vector3.ZERO) * Vector3(0.5, 1.8, 0.3), T(Vector3.ZERO) * Vector3(0.62, 2.9, 0.42), 0.025, ST, Bau.METALL, 6)
	_ruecken(1.95, 0.94, 0.56, o)
	punkte["kopf"] = t * Vector3(0, 2.5, 0)
# Sichtbare Technik am Rumpf, gleiche Lage fuer alle Rahmen (Massstab 1)
func _technik_rumpf(ra: String) -> void:
	var w := {"niete": 0.86, "zange": 1.0, "ramme": 1.12, "darksider": 1.12}[ra] as float; var br := {"niete": 1.02, "zange": 1.0, "ramme": 1.14, "darksider": 1.14}[ra] as float
	for x in [-1.0, 1.0]:
		b.kolben(t * Vector3(x * 0.52 * w, -0.10, -0.34), t * Vector3(x * 0.80 * w, 0.62, -0.42), 0.065); b.kolben(t * Vector3(x * 0.52 * w, -0.10, 0.36), t * Vector3(x * 0.80 * w, 0.66, 0.40), 0.065)
		b.zug(t, [[Vector3(x * 0.40, 1.0, 1.12), 0.045, 0.045], [Vector3(x * 0.52, 1.62, 1.16), 0.045, 0.045], [Vector3(x * 0.40, 2.10, 0.72), 0.045, 0.045], [Vector3(x * 0.20, 2.16, 0.22), 0.045, 0.045]], Vector3.RIGHT, KABEL, Bau.GUMMI, 7, 2.0)
		for q in 2: b.zug(t, [[Vector3(x * (0.40 + q * 0.13) * w, -0.02, -0.44 + q * 0.12), 0.05, 0.05], [Vector3(x * (0.66 + q * 0.13) * w, 0.20, -0.74 + q * 0.16), 0.05, 0.05], [Vector3(x * (0.72 + q * 0.16) * w, 0.62, -0.72 + q * 0.18), 0.05, 0.05]], Vector3.UP, GU if q else KABEL, Bau.GUMMI, 7, 2.0)
	if ra == "zange":
		var A := [[0.50, 0.80, 0.80, 0, -0.06, 2.7], [0.82, 1.10, 1.06, 0, -0.10, 2.7], [1.24, 1.26, 1.18, 0, -0.12, 2.7], [1.62, 1.22, 1.02, 0, -0.08, 2.7], [1.90, 0.98, 0.74, 0, -0.02, 2.7]]
		b.aufkleber(t, A, 0.35, 1.45, -74, -46, 0.02, 0, Color(0.80, 0.77, 0.68)); b.aufkleber(t, A, 0.55, 1.35, -134, -110, 0.02, 12)
		for x in [-1.0, 1.0]:
			var V := func(a: float) -> float: return a if x > 0 else 180.0 - a
			b.bolzen(t, A, [[0.35, V.call(-70)], [0.5, V.call(-26)], [3.55, V.call(-62)], [3.4, V.call(8)], [1.2, V.call(16)], [2.2, V.call(23)]], 0.02, 0.045)
	elif ra in ["ramme", "darksider"]:
		var A := [[0.52, 1.16, 0.94, 0, 0, 2.9], [1.0, 1.38, 1.10, 0, 0, 2.8], [1.50, 1.42, 1.06, 0, 0, 2.8], [1.86, 1.12, 0.80, 0, 0.02, 2.7]]
		for x in [-1.0, 1.0]:
			var V := func(a: float) -> float: return a if x > 0 else 180.0 - a
			b.bolzen(t, A, [[0.2, V.call(-20)], [0.2, V.call(14)], [2.7, V.call(-30)], [2.7, V.call(20)], [1.2, V.call(28)]], 0.02, 0.05)
	else:
		var A := [[0.60, 1.05, 1.02, 0, 0, 2.2], [1.10, 1.24, 1.18, 0, 0, 2.2], [1.60, 1.08, 1.04, 0, 0, 2.2]]
		b.bolzen(t, A, [[0.35, -50], [0.35, -130], [0.35, -20], [0.35, -160], [1.7, -40], [1.7, -140], [1.7, -10], [1.7, -170]], 0.0, 0.05); b.aufkleber(t, A, 1.2, 1.9, -44, -22, 0.0, 12)
	if det > 1:
		for x in [-1.0, 1.0]:
			b.dreh(T(Vector3(x * 0.98 * br, 1.30, 0.86), 18, 0, -x * 10), [[0.10, -0.9], [0.13, -0.8], [0.13, 0.55], [0.17, 0.62], [0.17, 0.92], [0.11, 0.95], [0.10, 0.7]], ST, Bau.METALL, 14)      # Auspuffrohre
			b.kolben(t * Vector3(x * 0.30, 2.02, -0.02), t * Vector3(x * 0.72, 1.82, 0.10), 0.05)
			b.zug(t, [[Vector3(x * 0.26, 0.60, -0.92), 0.045, 0.045], [Vector3(x * 0.34, 0.36, -0.86), 0.045, 0.045], [Vector3(x * 0.20, 0.08, -0.56), 0.045, 0.045]], Vector3.RIGHT, KABEL, Bau.GUMMI, 6, 2.0)
			for q in 2: b.zug(t, [[Vector3(x * 0.66, 0.56 + q * 0.1, 0.96), 0.045, 0.045], [Vector3(x * 1.10 * br, 0.62 + q * 0.12, 0.66), 0.045, 0.045], [Vector3(x * 1.20 * br, 0.90 + q * 0.12, 0.20), 0.045, 0.045], [Vector3(x * 0.98 * br, 0.80 + q * 0.12, -0.40), 0.045, 0.045]], Vector3.UP, GU, Bau.GUMMI, 6, 2.0)
			for q in 3: b.kasten(T(Vector3(x * (1.19 * br), 1.02 + q * 0.13, 0.30), 0, 0, -x * 6), Vector3(0.07, 0.06, 0.34), DK, Bau.METALL, 0.012)
			b.stab(t * Vector3(x * 0.66, 1.9, 0.62), t * Vector3(x * 0.78, 2.95 + x * 0.25, 0.78), 0.022, ST, Bau.METALL, 6)
			b.dreh(T(Vector3(x * 0.92 * br, 1.92, -0.30), -90), [[0.10, -0.16], [0.15, -0.05], [0.16, 0.14], [0.13, 0.16]], DK, Bau.METALL, 14); b.dreh(T(Vector3(x * 0.92 * br, 1.92, -0.30), -90), [[0.13, 0.14], [0.01, 0.17]], Color(1.0, 0.9, 0.7), Bau.GLAS, 12, 4.0)
# Darksider (Marek Drexler): breite Brust unter einer Mondsichel, nur ein halbes Gesicht leuchtet
func _rumpf_darksider(o: Dictionary) -> void:
	var H := 2.1; var he := Color(0.62, 0.63, 0.68)
	b.loft(T(Vector3.ZERO), [[0.0, 0.50, 0.44, 0, 0, 2.6], [0.30, 0.58, 0.52, 0, 0, 2.6], [0.62, 1.06, 0.80, 0, 0, 2.8], [1.30, 1.30, 0.94, 0, 0, 2.8], [1.80, 1.14, 0.80, 0, 0.04, 2.8], [1.96, 0.70, 0.52, 0, 0.06, 2.6]], DK, Bau.METALL, 20, 0.05)
	for i in 3: b.platte(T(Vector3(0, 0.04 + i * 0.18, 0)), [[0.0, 0.52 + 0.09 * i, 0.50 + 0.08 * i, 0, 0, 2.5, -145, -35], [0.16, 0.56 + 0.09 * i, 0.55 + 0.08 * i, 0, 0, 2.5, -148, -32]], f2, 0.05, 0.03, 8, Bau.METALL)
	for x in [-1.0, 1.0]:
		b.platte(T(Vector3.ZERO), sp([[0.46, 0.92, 0.98, 0, -0.08, 2.5, -82, -6], [0.84, 1.26, 1.26, 0, -0.12, 2.5, -80, 20], [1.28, 1.42, 1.30, 0, -0.12, 2.6, -76, 30], [1.68, 1.36, 1.10, 0, -0.06, 2.6, -70, 32], [1.94, 1.06, 0.80, 0, 0.0, 2.6, -66, 24]], x), f1, 0.11, 0.02, 12)
		b.platte(T(Vector3.ZERO), sp([[0.56, 1.02, 0.86, 0, 0.0, 2.7, 26, 74], [1.10, 1.32, 1.04, 0, 0.0, 2.7, 34, 74], [1.62, 1.30, 0.98, 0, 0.0, 2.7, 36, 74], [1.90, 1.04, 0.76, 0, 0.0, 2.7, 30, 74]], x), f1, 0.09, 0.0, 8)
		b.zug(t, [[Vector3(x * 0.30, 0.62, -1.24), 0.03, 0.03], [Vector3(x * 0.80, 1.02, -1.26), 0.035, 0.035], [Vector3(x * 1.20, 1.44, -0.86), 0.035, 0.035], [Vector3(x * 1.34, 1.72, -0.36), 0.02, 0.02]], Vector3.UP, licht, Bau.GLAS, 6, 2.0, 2.6)
	b.dreh(T(Vector3(0, 1.20, -1.30), -92), [[0.30, -0.10], [0.36, 0.0], [0.34, 0.10], [0.26, 0.12]], DK, Bau.METALL, 20); b.dreh(T(Vector3(0, 1.20, -1.30), -92), [[0.27, 0.09], [0.14, 0.15], [0.01, 0.16]], licht, Bau.GLAS, 18, 3.2)
	# Mondsichel hinter dem Kopf: aussen dick, an den Spitzen duenn
	var S := []
	for i in 15:
		var u := i / 14.0; var w := lerpf(-128.0, 128.0, u); var d := sin(u * PI); S.append([Vector3(sin(deg_to_rad(w)) * 1.10, 2.62 - cos(deg_to_rad(w)) * 0.98, 0.34), 0.02 + 0.09 * d, 0.03 + 0.25 * d])
	b.zug(t, S, Vector3(0, 0, 1), he, Bau.METALL, 10, 2.4)
	b.dreh(T(Vector3(0, 1.93, -0.24)), [[0.36, -0.06], [0.32, 0.14]], DK, Bau.METALL, 14)
	b.loft(T(Vector3(0, 2.02, -0.34)), [[0.0, 0.26, 0.42, 0, 0.02, 2.4], [0.20, 0.37, 0.50, 0, 0, 2.4], [0.44, 0.38, 0.48, 0, 0.03, 2.3], [0.68, 0.22, 0.30, 0, 0.10, 2.1]], f1, Bau.LACK, 16, 0.05)
	b.platte(T(Vector3(0, 2.36, -0.34)), [[-0.09, 0.38, 0.52, 0, 0, 2.2, -92, -26], [0.0, 0.39, 0.54, 0, 0, 2.2, -92, -20], [0.09, 0.38, 0.51, 0, 0, 2.2, -92, -30]], licht, 0.04, 0.0, 8, Bau.GLAS, 4.0)
	b.platte(T(Vector3(0, 2.02, -0.34)), [[0.02, 0.28, 0.46, 0, 0.0, 2.4, -178, -92], [0.40, 0.40, 0.55, 0, 0.0, 2.3, -186, -92], [0.70, 0.22, 0.34, 0, 0.08, 2.1, -176, -92]], f2, 0.05, 0.04, 8, Bau.METALL)
	_ruecken(H, 0.84, 0.84, o)
	punkte["kopf"] = t * Vector3(0, 3.7, 0)
func _rumpf_ramme(o: Dictionary) -> void:      # breite Brust, geduckter Kopf, gebogener Rammbug
	var H := 2.1
	b.loft(T(Vector3.ZERO), [[0.0, 0.52, 0.46, 0, 0, 2.6], [0.30, 0.64, 0.56, 0, 0, 2.6], [0.56, 1.12, 0.84, 0, 0, 2.9], [1.30, 1.34, 0.96, 0, 0, 2.9], [1.78, 1.18, 0.82, 0, 0.04, 2.8], [1.96, 0.70, 0.52, 0, 0.06, 2.6]], DK, Bau.METALL, 20, 0.05)
	for x in [-1.0, 1.0]:
		b.platte(T(Vector3.ZERO), sp([[0.52, 1.16, 0.94, 0, 0, 2.9, -52, 24], [1.0, 1.38, 1.10, 0, 0, 2.8, -54, 34], [1.50, 1.42, 1.06, 0, 0, 2.8, -58, 36], [1.86, 1.12, 0.80, 0, 0.02, 2.7, -66, 28]], x), f1, 0.11, 0.02, 10)
		b.platte(T(Vector3.ZERO), sp([[0.58, 1.14, 0.88, 0, 0, 2.9, 38, 76], [1.45, 1.36, 1.02, 0, 0, 2.8, 42, 76], [1.84, 1.06, 0.78, 0, 0.02, 2.7, 36, 76]], x), f1, 0.09, 0.0, 6)
		# Nackenwulst
		b.loft(T(Vector3(x * 0.62, 1.86, 0.0), 0, 0, -x * 16), [[0.0, 0.42, 0.62, 0, 0, 2.6], [0.18, 0.34, 0.50, 0, 0.02, 2.6]], f2, Bau.LACK, 14, 0.07)
	# Rammbug: drei uebereinander liegende Schalen
	for i in 3:
		var w := 1.22 - 0.20 * i; var y := 1.34 - 0.36 * i
		b.platte(T(Vector3(0, y, 0)), [[-0.26, w * 0.86, 1.12 - 0.10 * i, 0, -0.10, 2.4, -140, -40], [-0.04, w, 1.36 - 0.10 * i, 0, -0.10, 2.4, -146, -34], [0.16, w * 0.94, 1.22 - 0.10 * i, 0, -0.10, 2.4, -142, -38]], f1 if i != 1 else f2, 0.12, 0.0, 12)
	b.dreh(T(Vector3(0, 1.93, -0.30)), [[0.40, -0.06], [0.36, 0.10]], DK, Bau.METALL, 14)
	b.loft(T(Vector3(0, 1.96, -0.42)), [[0.0, 0.34, 0.40, 0, 0.04, 2.5], [0.14, 0.42, 0.48, 0, 0, 2.5], [0.30, 0.38, 0.44, 0, 0.03, 2.4], [0.42, 0.22, 0.28, 0, 0.08, 2.2]], f1, Bau.LACK, 16, 0.05)
	_auge(Vector3(0, 2.13, -0.44), 0.42, 0.055, 0.50)
	b.platte(T(Vector3(0, 1.96, -0.42)), [[0.22, 0.43, 0.52, 0, 0.0, 2.4, -152, -28], [0.42, 0.26, 0.34, 0, 0.06, 2.2, -125, -55]], f2, 0.05, 0.05, 8)
	_ruecken(H, 0.86, 0.86, o)
	punkte["kopf"] = t * Vector3(0, 2.6, 0)

# ---------------------------------------------------------------- Arme und Waffen
func _arm(p: Vector3, x: float, s: float, art: String, i: int) -> void:
	var ab := 8.0; b.knochen(nr["rumpf"]); var P := t * p
	_gelenk(p - Vector3(x * 0.18 * s, 0, 0), 0.34 * s, 0.70 * s)
	var karm := K("arm%d" % i, Transform3D(Basis(), P))
	var S := T(p + Vector3(x * 0.16 * s, 0, 0), 0, 0, x * ab)
	# Schulterschale: grosse Kuppel, darunter heller Saum
	b.platte(S, sp([[-0.42 * s, 0.50 * s, 0.68 * s, 0.10 * s, 0, 2.6, -112, 112], [-0.10 * s, 0.56 * s, 0.76 * s, 0.10 * s, 0, 2.6, -118, 118], [0.24 * s, 0.50 * s, 0.68 * s, 0.06 * s, 0, 2.5, -130, 130], [0.46 * s, 0.32 * s, 0.44 * s, 0.0, 0, 2.4, -150, 150], [0.55 * s, 0.10 * s, 0.16 * s, -0.04 * s, 0, 2.2, -170, 170]], x), f1, 0.08 * s, 0.0, 16)
	b.platte(S, sp([[-0.62 * s, 0.44 * s, 0.56 * s, 0.13 * s, 0, 2.6, -88, 88], [-0.34 * s, 0.52 * s, 0.70 * s, 0.12 * s, 0, 2.6, -96, 96]], x), f2, 0.06 * s, 0.05 * s, 12)
	var e := p + Vector3(x * (0.14 + ab * 0.012) * s, -1.02 * s, 0.16 * s); var oa := t * Bau.zw(e, p)
	b.loft(oa, [[-0.5 * s, 0.17 * s, 0.19 * s, 0, 0, 2.5], [0.0, 0.23 * s, 0.26 * s, 0, 0, 2.5], [0.5 * s, 0.20 * s, 0.22 * s, 0, 0, 2.5]], DK, Bau.METALL, 12)
	if panzer >= 1: b.platte(S, sp([[-0.22 * s, 0.56 * s, 0.76 * s, 0.10 * s, 0, 2.6, -70, 70], [0.12 * s, 0.55 * s, 0.74 * s, 0.08 * s, 0, 2.6, -74, 74], [0.36 * s, 0.42 * s, 0.58 * s, 0.04 * s, 0, 2.5, -60, 60]], x), PZ, 0.07 * s, 0.09 * s, 10, Bau.METALL)
	var kun := K("unterarm%d" % i, Transform3D(Basis(), t * e)); masse["ell%d" % i] = t * e
	_gelenk(e, 0.25 * s, 0.60 * s)
	var u := T(e) * Transform3D(Basis(Vector3.RIGHT, -PI / 2), Vector3.ZERO)    # +Y = nach vorn, +Z = oben
	b.loft(u, [[-0.24 * s, 0.18 * s, 0.18 * s, 0, 0, 2.5], [0.30 * s, 0.24 * s, 0.24 * s, 0, 0, 2.5], [0.98 * s, 0.24 * s, 0.24 * s, 0, 0, 2.5]], DK, Bau.METALL, 12, 0.04 * s)
	b.platte(u, sp([[-0.20 * s, 0.28 * s, 0.32 * s, 0, 0.02 * s, 2.7, -55, 150], [0.16 * s, 0.37 * s, 0.40 * s, 0, 0.02 * s, 2.7, -75, 165], [0.60 * s, 0.37 * s, 0.38 * s, 0, 0.02 * s, 2.7, -75, 165], [0.90 * s, 0.31 * s, 0.31 * s, 0, 0.0, 2.7, -60, 150]], x), f1, 0.06 * s, 0.0, 14)
	b.platte(u, [[0.0, 0.38 * s, 0.40 * s, 0, 0.02 * s, 2.7, 62, 118], [0.44 * s, 0.38 * s, 0.41 * s, 0, 0.02 * s, 2.7, 52, 128], [0.74 * s, 0.36 * s, 0.37 * s, 0, 0.02 * s, 2.7, 66, 114]], f2, 0.05 * s, 0.04 * s, 6)
	if panzer >= 3: b.platte(u, sp([[0.06 * s, 0.37 * s, 0.40 * s, 0, 0.02 * s, 2.7, -40, 40], [0.70 * s, 0.37 * s, 0.38 * s, 0, 0.02 * s, 2.7, -40, 40]], x), PZ, 0.06 * s, 0.08 * s, 6, Bau.METALL)
	b.knochen(karm); b.kolben(oa * Vector3(0, 0.05 * s, -0.24 * s), u * Vector3(0, 0.40 * s, 0.24 * s), 0.07 * s, kun); b.knochen(kun)
	if det > 0:
		b.knochen(nr["rumpf"]); b.kolben(P + Vector3(-x * 0.42 * s, 0.30 * s, -0.30 * s), oa * Vector3(-x * 0.06 * s, 0.05 * s, -0.26 * s), 0.06 * s, karm); b.kolben(P + Vector3(-x * 0.42 * s, 0.26 * s, 0.34 * s), oa * Vector3(-x * 0.06 * s, 0.05 * s, 0.24 * s), 0.06 * s, karm); b.knochen(karm)
		var K := sp([[-0.42 * s, 0.50 * s, 0.68 * s, 0.10 * s, 0, 2.6], [-0.10 * s, 0.56 * s, 0.76 * s, 0.10 * s, 0, 2.6], [0.24 * s, 0.50 * s, 0.68 * s, 0.06 * s, 0, 2.5], [0.46 * s, 0.32 * s, 0.44 * s, 0.0, 0, 2.4]], x)
		var m0 := 0.0 if x > 0 else 180.0; b.bolzen(S, K, [[0.25, m0 - 74], [0.25, m0 + 74], [1.6, m0 - 62], [1.6, m0 + 62], [0.25, m0]], 0.0 if panzer < 1 else 0.09 * s, 0.05 * s)
		b.aufkleber(S, K, 0.30, 1.80, m0 - 78 if x > 0 else m0 + 26, m0 - 26 if x > 0 else m0 + 78, 0.0 if panzer < 1 else 0.092 * s, 6)
		for q in 2: b.zug(oa, [[Vector3(x * 0.16 * s, 0.42 * s, 0.24 * s), 0.035 * s, 0.035 * s], [Vector3(x * (0.30 + q * 0.09) * s, 0.0, 0.34 * s), 0.035 * s, 0.035 * s], [Vector3(x * (0.24 + q * 0.09) * s, -0.45 * s, 0.24 * s), 0.035 * s, 0.035 * s]], Vector3.RIGHT, GU if q else KABEL, Bau.GUMMI, 6, 2.0)
		b.knochen(kun); var U := sp([[0.16 * s, 0.37 * s, 0.40 * s, 0, 0.02 * s, 2.7], [0.60 * s, 0.37 * s, 0.38 * s, 0, 0.02 * s, 2.7], [0.90 * s, 0.31 * s, 0.31 * s, 0, 0.0, 2.7]], x)
		b.aufkleber(u, U, 0.25, 0.95, m0 - 20, m0 + 24, 0.0 if panzer < 3 else 0.082 * s, 13); b.bolzen(u, U, [[0.1, m0 + 34], [1.1, m0 + 34], [0.1, m0 - 30], [1.1, m0 - 30]], 0.0, 0.04 * s)
	if det > 1:
		b.knochen(karm)
		for q in 3: b.dreh(oa * Transform3D(Basis(), Vector3(0, (-0.30 + q * 0.14) * s, 0)), [[0.20 * s, -0.03 * s], [0.30 * s, -0.02 * s], [0.30 * s, 0.02 * s], [0.20 * s, 0.03 * s]], ST, Bau.METALL, 14)
		b.kolben(oa * Vector3(x * 0.22 * s, 0.30 * s, -0.16 * s), oa * Vector3(x * 0.20 * s, -0.42 * s, -0.16 * s), 0.05 * s)
		b.knochen(kun)
		for q in [-1.0, 1.0]: b.kolben(u * Vector3(q * 0.30 * s, -0.10 * s, -0.30 * s), u * Vector3(q * 0.24 * s, 0.98 * s, -0.24 * s), 0.05 * s)
		for q in 3: b.kasten(u * Transform3D(Basis(), Vector3(0, (0.18 + q * 0.17) * s, 0.44 * s)), Vector3(0.34 * s, 0.09 * s, 0.06 * s), DK, Bau.METALL, 0.015)
	var name := "arm%d" % i
	if art == "":
		b.dreh(u, [[0.20 * s, 0.98 * s], [0.24 * s, 1.04 * s], [0.18 * s, 1.14 * s], [0.01, 1.18 * s]], f2, Bau.LACK, 14); punkte[name] = t * e + Vector3(0, 0, -1.1 * s); return
	if art == "gatling": K("dreh%d" % i, Transform3D(Basis(), t * e)); b.knochen(kun)
	waffe(T(e) * Transform3D(Basis().scaled(Vector3.ONE * s), Vector3(0, 0, -1.02 * s)), art, name)

const GL := Color(0.25, 0.72, 1.0)
func waffe(w: Transform3D, art: String, name := "") -> void:
	var alt := f1
	if fw.a > 0.0: f1 = fw
	_waffe(w, art, name); f1 = alt
const GRUEN := Color(0.45, 1.0, 0.12); const VIOLETT := Color(0.70, 0.35, 1.0)
func _waffe(w: Transform3D, art: String, name := "") -> void:
	var V := w * Transform3D(Basis(Vector3.RIGHT, -PI / 2), Vector3.ZERO)     # +Y = nach vorn, +Z = oben
	var A := func(x: float, y: float) -> Transform3D: return V * Transform3D(Basis(), Vector3(x, 0, y))
	var m := Vector3(0, 0, -2)
	match art:
		"kanone":
			b.loft(V, [[-0.35, 0.30, 0.32, 0, 0, 3.0], [0.0, 0.38, 0.38, 0, 0, 3.0], [0.55, 0.36, 0.34, 0, 0, 3.0], [0.85, 0.26, 0.24, 0, 0, 2.8]], DK, Bau.METALL, 14, 0.06)
			b.platte(V, [[-0.15, 0.39, 0.40, 0, 0, 3.0, 30, 150], [0.40, 0.39, 0.40, 0, 0, 3.0, 24, 156], [0.66, 0.34, 0.33, 0, 0, 3.0, 40, 140]], f1, 0.05, 0.03, 10)
			b.dreh(V, [[0.17, 0.80], [0.17, 1.10], [0.12, 1.16], [0.12, 1.86], [0.19, 1.90], [0.20, 2.20], [0.15, 2.24], [0.10, 2.22], [0.09, 1.95]], ST, Bau.METALL, 16)
			m = Vector3(0, 0, -2.3)
		"gatling":
			b.dreh(V, [[0.20, -0.42], [0.36, -0.36], [0.42, -0.22], [0.42, 0.20], [0.36, 0.34], [0.20, 0.40]], DK, Bau.METALL, 18)
			b.platte(V, [[-0.28, 0.42, 0.42, 0, 0, 2.2, -10, 190], [0.02, 0.46, 0.46, 0, 0, 2.2, -20, 200], [0.24, 0.42, 0.42, 0, 0, 2.2, -10, 190]], f1, 0.05, 0.02, 14)
			b.loft(A.call(0.0, 0.46), [[-0.24, 0.10, 0.08, 0, 0, 3.0], [0.22, 0.10, 0.08, 0, 0, 3.0]], f2, Bau.LACK, 10, 0.03)
			var kv := b.kn
			if name != "" and nr.has(name.replace("arm", "dreh")): b.knochen(nr[name.replace("arm", "dreh")])
			for i in 6: b.dreh(A.call(cos(TAU * i / 6.0) * 0.20, sin(TAU * i / 6.0) * 0.20), [[0.075, 0.45], [0.075, 1.94], [0.045, 1.98], [0.01, 1.94]], ST, Bau.METALL, 8)
			for q in [0.72, 1.62]: b.dreh(A.call(0, 0), [[0.20, q - 0.07], [0.31, q - 0.07], [0.33, q - 0.03], [0.33, q + 0.05], [0.31, q + 0.09], [0.20, q + 0.09]], DK, Bau.METALL, 18)
			b.knochen(kv)
			m = Vector3(0, 0, -2.1)
		"schiene":
			b.loft(V, [[-0.60, 0.26, 0.28, 0, 0, 2.8], [-0.2, 0.36, 0.38, 0, 0, 2.8], [0.60, 0.34, 0.36, 0, 0, 2.8], [1.0, 0.22, 0.26, 0, 0, 2.8]], f1, Bau.LACK, 16, 0.07)
			for y in [-1, 1]: b.loft(A.call(0, y * 0.17), [[0.7, 0.17, 0.09, 0, 0, 2.8], [2.6, 0.13, 0.075, 0, 0, 2.8], [3.1, 0.08, 0.05, 0, -y * 0.02, 2.8]], DK, Bau.METALL, 12, 0.03)
			b.loft(V, [[0.8, 0.055, 0.055, 0, 0, 2.0], [3.0, 0.045, 0.045, 0, 0, 2.0]], GL, Bau.GLAS, 10, 0.02, 4.5)
			for q in [1.15, 1.75, 2.35]: b.loft(V, [[q - 0.08, 0.24, 0.31, 0, 0, 2.8], [q + 0.08, 0.23, 0.30, 0, 0, 2.8]], f2 if q < 1.2 else ST, Bau.METALL if q > 1.2 else Bau.LACK, 14, 0.03)
			m = Vector3(0, 0, -3.2)
		"raketen":
			b.loft(V, [[-0.72, 0.46, 0.38, 0, 0.08, 3.6], [-0.50, 0.58, 0.50, 0, 0.08, 3.8], [0.50, 0.60, 0.52, 0, 0.08, 3.8], [0.74, 0.55, 0.47, 0, 0.08, 3.8]], f1, Bau.LACK, 20, 0.07)
			b.platte(V, [[-0.42, 0.60, 0.53, 0, 0.08, 3.8, 40, 140], [0.42, 0.61, 0.54, 0, 0.08, 3.8, 36, 144]], f2, 0.05, 0.03, 8)
			for i in 9:
				var x := (i % 3 - 1) * 0.32; var y := (i / 3 - 1) * 0.27 + 0.08
				if i == 0: b.bild(w * Transform3D(Basis(Vector3.UP, PI), Vector3(0, 0.08, 0.735)), Vector2(0.62, 0.62), 0, f2)
				b.dreh(A.call(x, y), [[0.13, 0.70], [0.13, 0.79], [0.115, 0.81], [0.10, 0.79], [0.095, 0.74]], ST, Bau.METALL, 9); b.dreh(A.call(x, y), [[0.09, 0.74], [0.06, 0.82], [0.005, 0.89]], Color(1.0, 0.36, 0.12), Bau.LACK, 8)
			m = Vector3(0, 0.08, -0.95)
		"moerser":
			b.loft(w, [[-0.35, 0.40, 0.42, 0, 0, 2.8], [0.10, 0.44, 0.46, 0, 0, 2.8], [0.34, 0.30, 0.32, 0, 0, 2.6]], DK, Bau.METALL, 16, 0.07)
			var M := w * Transform3D(Basis(Vector3.RIGHT, deg_to_rad(-48)), Vector3(0, 0.30, -0.05))
			b.dreh(M, [[0.10, -0.42], [0.30, -0.34], [0.36, -0.10], [0.33, 0.30], [0.30, 0.90]], f1, Bau.LACK, 20)
			b.dreh(M, [[0.32, 0.84], [0.37, 0.88], [0.38, 1.12], [0.33, 1.17], [0.25, 1.15], [0.23, 0.70]], DK, Bau.METALL, 20); b.dreh(M, [[0.352, 0.22], [0.365, 0.28], [0.355, 0.40], [0.33, 0.44]], f2, Bau.LACK, 20)
			m = Vector3(0, 1.05, -0.95)
		"laser":     # langer schlanker Koerper, dicke Linse
			b.loft(V, [[-0.55, 0.22, 0.24, 0, 0, 2.6], [-0.15, 0.32, 0.36, 0, 0, 2.6], [0.70, 0.30, 0.32, 0, 0, 2.6], [1.25, 0.20, 0.22, 0, 0, 2.6]], f1, Bau.LACK, 16, 0.07)
			b.dreh(V, [[0.18, 1.18], [0.18, 1.90], [0.27, 1.98], [0.30, 2.20], [0.26, 2.34], [0.20, 2.30]], ST, Bau.METALL, 18); b.dreh(V, [[0.22, 2.24], [0.13, 2.32], [0.01, 2.35]], GL, Bau.GLAS, 14, 5.0)
			for q in [1.36, 1.52, 1.68]: b.dreh(V, [[0.18, q - 0.05], [0.255, q - 0.03], [0.255, q + 0.03], [0.18, q + 0.05]], DK, Bau.METALL, 16)
			b.platte(V, [[-0.10, 0.34, 0.38, 0, 0, 2.6, 58, 122], [0.62, 0.32, 0.34, 0, 0, 2.6, 58, 122]], f2, 0.05, 0.03, 6); b.loft(A.call(0.0, 0.42), [[-0.10, 0.045, 0.03, 0, 0, 3.0], [0.55, 0.045, 0.03, 0, 0, 3.0]], GL, Bau.GLAS, 8, 0.02, 3.0)
			m = Vector3(0, 0, -2.4)
		"plasma":     # runde Brennkammer zwischen drei Krallen
			b.loft(V, [[-0.45, 0.28, 0.28, 0, 0, 2.6], [0.0, 0.42, 0.42, 0, 0, 2.6], [0.45, 0.36, 0.36, 0, 0, 2.6]], f1, Bau.LACK, 18, 0.08)
			b.kugel(V * Transform3D(Basis(), Vector3(0, 0.88, 0)), 0.41, Color(0.30, 0.62, 1.0), Bau.GLAS, 3.2)
			for i in 3:
				var g := V * Transform3D(Basis(Vector3.UP, TAU * i / 3.0 + 0.52), Vector3.ZERO); b.zug(g, [[Vector3(0.34, 0.30, 0), 0.10, 0.13], [Vector3(0.50, 0.70, 0), 0.08, 0.13], [Vector3(0.47, 1.10, 0), 0.07, 0.11], [Vector3(0.30, 1.50, 0), 0.055, 0.09], [Vector3(0.26, 1.80, 0), 0.03, 0.05]], Vector3.RIGHT, f2 if i == 0 else DK, Bau.LACK if i == 0 else Bau.METALL, 8, 2.6)
			b.dreh(V, [[0.36, 0.40], [0.47, 0.44], [0.47, 0.54], [0.36, 0.58]], ST, Bau.METALL, 18)
			m = Vector3(0, 0, -1.7)
		"spritze":     # Korrosion: glaeserner Tank oben, breite Duese
			b.loft(V, [[-0.40, 0.26, 0.26, 0, 0, 2.8], [0.0, 0.34, 0.32, 0, 0, 2.8], [0.90, 0.28, 0.26, 0, 0, 2.8]], f1, Bau.LACK, 16, 0.07)
			b.dreh(A.call(0, 0.44), [[0.10, -0.42], [0.22, -0.34], [0.22, 0.52], [0.10, 0.60]], GRUEN, Bau.GLAS, 16, 1.5)
			for q in [-0.36, 0.10, 0.54]: b.dreh(A.call(0, 0.44), [[0.20, q - 0.05], [0.255, q - 0.04], [0.255, q + 0.04], [0.20, q + 0.05]], DK, Bau.METALL, 16)
			b.zug(V, [[Vector3(0, 0.58, 0.44), 0.05, 0.05], [Vector3(0.10, 0.92, 0.42), 0.05, 0.05], [Vector3(0.10, 1.10, 0.18), 0.05, 0.05]], Vector3.RIGHT, GU, Bau.GUMMI, 7, 2.0)
			b.dreh(V, [[0.16, 0.85], [0.16, 1.35], [0.24, 1.42], [0.30, 1.75], [0.25, 1.77], [0.17, 1.50]], ST, Bau.METALL, 16); b.dreh(V, [[0.17, 1.50], [0.01, 1.52]], GRUEN, Bau.GLAS, 12, 3.0)
			m = Vector3(0, 0, -1.85)
		"granat":     # Trommel mit sechs Kammern, kurzes dickes Rohr
			b.loft(V, [[-0.50, 0.22, 0.24, 0, 0, 2.8], [-0.10, 0.28, 0.30, 0, 0, 2.8]], f1, Bau.LACK, 14, 0.05)
			b.dreh(V, [[0.10, -0.12], [0.44, -0.08], [0.47, 0.0], [0.47, 0.62], [0.42, 0.70], [0.10, 0.72]], DK, Bau.METALL, 24)
			for i in 6: b.dreh(A.call(cos(TAU * i / 6.0) * 0.30, sin(TAU * i / 6.0) * 0.30), [[0.12, 0.70], [0.11, 0.78], [0.01, 0.82]], Color(1.0, 0.45, 0.08), Bau.LACK, 10)
			b.platte(V, [[0.02, 0.48, 0.48, 0, 0, 2.0, 30, 150], [0.60, 0.48, 0.48, 0, 0, 2.0, 30, 150]], f2, 0.05, 0.03, 8)
			b.dreh(A.call(0, 0.12), [[0.19, 0.70], [0.21, 0.80], [0.21, 1.55], [0.27, 1.60], [0.27, 1.82], [0.21, 1.85], [0.17, 1.70]], ST, Bau.METALL, 18)
			m = Vector3(0, 0.12, -1.9)
		"schwarm":     # flacher Kasten mit zwanzig kleinen Rohren
			b.loft(V, [[-0.60, 0.50, 0.28, 0, 0.06, 3.6], [-0.40, 0.66, 0.42, 0, 0.06, 3.8], [0.44, 0.68, 0.44, 0, 0.06, 3.8], [0.62, 0.62, 0.38, 0, 0.06, 3.8]], f1, Bau.LACK, 20, 0.07)
			b.platte(V, [[-0.30, 0.68, 0.45, 0, 0.06, 3.8, 48, 132], [0.36, 0.69, 0.46, 0, 0.06, 3.8, 46, 134]], f2, 0.05, 0.03, 8)
			for i in 20: b.dreh(A.call((i % 5 - 2) * 0.225, (i / 5 - 1.5) * 0.17 + 0.06), [[0.075, 0.58], [0.075, 0.66], [0.055, 0.66], [0.04, 0.70], [0.002, 0.74]], ST if i % 2 else Color(1.0, 0.45, 0.10), Bau.METALL, 8)
			m = Vector3(0, 0.06, -0.85)
		"kuppel":     # Kuppelwerfer: Schale mit leuchtender Kugel
			b.dreh(w, [[0.30, -0.52], [0.36, -0.10], [0.28, 0.02], [0.24, 0.16], [0.44, 0.30], [0.60, 0.50], [0.56, 0.54], [0.38, 0.38], [0.14, 0.30]], f1, Bau.LACK, 22); b.dreh(w, [[0.10, 0.28], [0.24, 0.38], [0.27, 0.54], [0.19, 0.70], [0.01, 0.78]], GL, Bau.GLAS, 18, 3.4)
			for i in 3: var g := w * Transform3D(Basis(Vector3.UP, TAU * i / 3.0), Vector3.ZERO); b.zug(g, [[Vector3(0.54, 0.46, 0), 0.05, 0.08], [Vector3(0.56, 0.72, 0), 0.04, 0.07], [Vector3(0.40, 0.96, 0), 0.025, 0.04]], Vector3.RIGHT, f2, Bau.LACK, 8, 2.6)
			m = Vector3(0, 0.55, 0)
		"schild":     # gewoelbter Schildwerfer
			b.loft(V, [[-0.3, 0.24, 0.24, 0, 0, 2.6], [0.55, 0.20, 0.20, 0, 0, 2.6]], DK, Bau.METALL, 12, 0.05)
			b.platte(w * Transform3D(Basis(), Vector3(0, 0.05, 0.55)), [[-1.34, 0.9, 1.18, 0, 0, 2.2, -102, -78], [-1.22, 0.96, 1.26, 0, 0, 2.2, -115, -65], [-0.90, 1.02, 1.34, 0, 0, 2.2, -127, -53], [-0.30, 1.10, 1.41, 0, 0, 2.2, -136, -44], [0.35, 1.12, 1.42, 0, 0, 2.2, -139, -41], [0.80, 1.06, 1.37, 0, 0, 2.2, -135, -45], [1.02, 1.0, 1.30, 0, 0, 2.2, -124, -56], [1.10, 0.95, 1.24, 0, 0, 2.2, -108, -72]], f1, 0.10, 0.0, 12, Bau.LACK, 0.0, true)
			b.platte(w * Transform3D(Basis(), Vector3(0, 0.05, 0.55)), [[-0.95, 0.98, 1.36, 0, 0, 2.3, -101, -79], [0.10, 1.12, 1.43, 0, 0, 2.3, -106, -74], [0.88, 1.0, 1.36, 0, 0, 2.3, -101, -79]], f2, 0.06, 0.06, 6)
			b.platte(w * Transform3D(Basis(), Vector3(0, 0.05, 0.55)), [[-0.66, 0.98, 1.37, 0, 0, 2.3, -94, -86], [0.10, 1.12, 1.43, 0, 0, 2.3, -95, -85], [0.64, 1.0, 1.38, 0, 0, 2.3, -94, -86]], GL, 0.04, 0.11, 4, Bau.GLAS, 2.0)
			m = Vector3(0, 0.05, -1.05)
	if name != "": punkte[name] = w * m

# Aufstellschild: steht auf eigenen Fuessen, traegt zwischen zwei Masten eine Schildwand
static func aufsteller(b: Bau, t: Transform3D, f1: Color, f2: Color, br := 3.3) -> void:
	for x in [-1.0, 1.0]:
		var g := t * Transform3D(Basis(), Vector3(x * br, 0, 0))
		b.loft(g, [[0.0, 0.62, 0.85, 0, 0, 3.0], [0.22, 0.52, 0.70, 0, 0, 3.0], [0.40, 0.30, 0.40, 0, 0, 2.8]], DK, Bau.METALL, 16, 0.06)
		b.loft(g, [[0.36, 0.26, 0.34, 0, 0, 2.8], [2.2, 0.22, 0.28, 0, 0, 2.8], [4.3, 0.16, 0.20, 0, 0, 2.8]], f1, Bau.LACK, 14, 0.06)
		b.loft(g, [[1.0, 0.285, 0.34, 0, 0, 2.8], [1.35, 0.28, 0.33, 0, 0, 2.8]], f2, Bau.LACK, 14, 0.04)
		b.kasten(g * Transform3D(Basis(), Vector3(-x * 0.24, 2.4, 0)), Vector3(0.10, 3.3, 0.16), GL, Bau.GLAS, 0.03, 4.0)
		b.kolben(g * Vector3(0, 1.5, 0.24), g * Vector3(0, 0.12, 1.25), 0.10); b.loft(g * Transform3D(Basis(), Vector3(0, 0, 1.3)), [[0.0, 0.34, 0.34, 0, 0, 2.4], [0.16, 0.24, 0.24, 0, 0, 2.4]], DK, Bau.METALL, 12, 0.04)
