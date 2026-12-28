# Gelaende der Ansichtsprobe: Hoehen aus Rauschen, Wege und Fluss eingeebnet,
# Maske fuer den Boden-Shader (R = Weg, G = Fels, B = Glut).
class_name Gelaende
extends RefCounted

var x0 := -40.0
var z0 := -28.0
var breite := 80.0
var tiefe := 56.0
var px := 4.0
var w := 0
var h := 0
var wegd := PackedFloat32Array()
var flussd := PackedFloat32Array()
var glutd := PackedFloat32Array()
var rausch := FastNoiseLite.new()
var rausch2 := FastNoiseLite.new()
var huegel := 1.6
var rand_hoehe := 6.0
var spiel_rand := Rect2(-31, -19, 62, 38)
var plateaus := []   # [Vector2 mitte, radius, hoehe]
var fluss_tiefe := -1.1
var wege := []       # Polylinien (Array von Vector2), dicht abgetastet
var fluesse := []
var gluten := []
var weg_breite := 1.25

func _init(seed := 7) -> void:
	rausch.seed = seed
	rausch.frequency = 0.045
	rausch.fractal_octaves = 3
	rausch2.seed = seed + 11
	rausch2.frequency = 0.012
	w = int(breite * px)
	h = int(tiefe * px)

static func glatt(pkt: Array, schritt := 0.25) -> Array:
	# Catmull-Rom durch die Stuetzpunkte, gleichmaessig abgetastet
	var aus := []
	for i in pkt.size() - 1:
		var p0: Vector2 = pkt[max(i - 1, 0)]
		var p1: Vector2 = pkt[i]
		var p2: Vector2 = pkt[i + 1]
		var p3: Vector2 = pkt[min(i + 2, pkt.size() - 1)]
		var anz := int(ceil(p1.distance_to(p2) / schritt))
		for k in anz:
			var t := float(k) / anz
			var t2 := t * t
			var t3 := t2 * t
			aus.append(0.5 * ((2.0 * p1) + (-p0 + p2) * t + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t2 + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * t3))
	aus.append(pkt[pkt.size() - 1])
	return aus

func _feld(linien: Array, radius: float) -> PackedFloat32Array:
	var f := PackedFloat32Array()
	f.resize(w * h)
	f.fill(999.0)
	var rp := int(ceil(radius * px))
	for lin in linien:
		for p in lin:
			var cx := int((p.x - x0) * px)
			var cz := int((p.y - z0) * px)
			for dz in range(-rp, rp + 1):
				var zz := cz + dz
				if zz < 0 or zz >= h:
					continue
				for dx in range(-rp, rp + 1):
					var xx := cx + dx
					if xx < 0 or xx >= w:
						continue
					var wx := x0 + (xx + 0.5) / px
					var wz := z0 + (zz + 0.5) / px
					var d := Vector2(wx, wz).distance_to(p)
					var i := zz * w + xx
					if d < f[i]:
						f[i] = d
	return f

# AE-50 (Fund I1: der Glutstrom lief unter der Obelisk-Plattform durch): der Glutstrom weicht festen Bauten aus.
# bauten = [[Mitte, Abstand]]: jeder Punkt eines Glutstroms naeher als Abstand an der Mitte wird auf den Kreis geschoben.
# Gibt die Zahl der verschobenen Punkte zurueck. Danach berechne() aufrufen.
func gluten_ausweichen(bauten: Array) -> int:
	var n := 0
	for lin in gluten:
		for i in lin.size():
			for b in bauten:
				var d: Vector2 = lin[i] - b[0]
				if d.length() < b[1]:
					lin[i] = b[0] + (d.normalized() if d.length() > 1e-3 else Vector2(-1, 0)) * b[1]
					n += 1
	return n

func berechne() -> void:
	wegd = _feld(wege, 6.0)
	flussd = _feld(fluesse, 5.0)
	glutd = _feld(gluten, 8.5)   # AE-50: weit genug fuer die Regel "kein Bau im Glutstrom" (Fussrand + 3,9 m)

func probe(f: PackedFloat32Array, x: float, z: float) -> float:
	if f.is_empty():
		return 999.0
	var fx := clampf((x - x0) * px - 0.5, 0, w - 1.001)
	var fz := clampf((z - z0) * px - 0.5, 0, h - 1.001)
	var ix := int(fx)
	var iz := int(fz)
	var ax := fx - ix
	var az := fz - iz
	var a := lerpf(f[iz * w + ix], f[iz * w + ix + 1], ax)
	var b := lerpf(f[(iz + 1) * w + ix], f[(iz + 1) * w + ix + 1], ax)
	return lerpf(a, b, az)

func hoehe(x: float, z: float) -> float:
	var hn := (rausch.get_noise_2d(x, z) * 0.5 + 0.5) * huegel + maxf(rausch2.get_noise_2d(x, z), 0.0) * huegel * 2.0
	var rd := minf(minf(x - spiel_rand.position.x, spiel_rand.end.x - x), minf(z - spiel_rand.position.y, spiel_rand.end.y - z))
	hn += rand_hoehe * (1.0 - smoothstep(-6.0, 3.0, rd)) * (0.7 + 0.6 * (rausch.get_noise_2d(x * 2.0, z * 2.0) * 0.5 + 0.5))
	for p in plateaus:
		var d: float = Vector2(x, z).distance_to(p[0])
		hn = lerpf(p[2], hn, smoothstep(p[1], p[1] + 3.0, d))
	var dw := probe(wegd, x, z)
	hn = lerpf(0.02 * rausch.get_noise_2d(x * 5.0, z * 5.0), hn, smoothstep(weg_breite + 0.4, weg_breite + 3.4, dw))
	var df := probe(flussd, x, z)
	if df < 4.0:
		hn = lerpf(fluss_tiefe, hn, smoothstep(1.0, 3.6, df))
	return hn

func netz(fehler: float) -> ArrayMesh:
	# Haenge am Kartenrand sind nur von weitem zu sehen: dort zaehlt der Fehler weniger
	return Feinnetz.new(Rect2(x0, z0, breite, tiefe), hoehe, func(p: Vector2): return 1.0 if spiel_rand.has_point(p) else 0.35).netz(fehler)

# kontakt = [Mitte x, z, Radius] von allem, was auf dem Boden steht: dunkler Saum am Fuss (A), sonst scheint es zu schweben
func maske(kontakt: Array) -> Image:
	var img := Image.create(w, h, false, Image.FORMAT_RGBA8)
	for z in h:
		for x in w:
			var i := z * w + x
			var r := 1.0 - smoothstep(weg_breite - 0.15, weg_breite + 0.45, wegd[i])
			var ufer := (1.0 - smoothstep(1.4, 2.6, flussd[i])) * 0.55
			var ort := Vector2(x0 + (x + 0.5) / px, z0 + (z + 0.5) / px)
			var gefaelle := Vector2(hoehe(ort.x + 0.25, ort.y) - hoehe(ort.x - 0.25, ort.y), hoehe(ort.x, ort.y + 0.25) - hoehe(ort.x, ort.y - 0.25)) / 0.5
			var g := maxf((1.0 - smoothstep(0.8, 2.2, flussd[i])) * 0.6, 1.0 - smoothstep(0.62, 0.82, 1.0 / sqrt(1.0 + gefaelle.length_squared())))
			var bb := 1.0 - smoothstep(0.5, 1.6, glutd[i]) if not glutd.is_empty() else 0.0
			img.set_pixel(x, z, Color(maxf(r, ufer), g, bb, 1.0))
	for k in kontakt:
		var weit: float = k[2] + 0.9
		for z in range(maxi(int((k[1] - weit - z0) * px), 0), mini(int((k[1] + weit - z0) * px) + 1, h)):
			for x in range(maxi(int((k[0] - weit - x0) * px), 0), mini(int((k[0] + weit - x0) * px) + 1, w)):
				var d := Vector2(x0 + (x + 0.5) / px - k[0], z0 + (z + 0.5) / px - k[1]).length()
				var f := img.get_pixel(x, z)
				f.a = minf(f.a, lerpf(0.45, 1.0, smoothstep(k[2] * 0.7, weit, d)))
				img.set_pixel(x, z, f)
	return img

# Punkt auf dem Weg: Lage und Richtung bei Anteil t (0..1)
static func auf_linie(lin: Array, t: float) -> Array:
	var i := clampi(int(t * (lin.size() - 1)), 0, lin.size() - 2)
	var a: Vector2 = lin[i]
	var b: Vector2 = lin[i + 1]
	return [a, (b - a).normalized()]
