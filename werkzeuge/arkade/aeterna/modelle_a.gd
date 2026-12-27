# Modelle von Teil A fuer den Prototyp "Flussschlucht" (Weisung AE-26). Alles selbst gebaut mit dem Baukasten von Teil B
# (Bau, Figuren; gemeinsame Datei, unveraendert). Jedes Modell steht im eigenen Ursprung auf dem Boden (y = 0), Blick nach -Z.
# Herkunft: Formen aus den Spielbildern AEA-6/6a (rts.gd), umgeschrieben auf eigenen Ursprung statt Gelaendehoehe.
# Farbe mit Alpha < 1 markiert Teile, die der Shader im Spiel umfaerbt oder einzeln zeigt (siehe Zubehoer und Jacke).
class_name ModelleA
extends RefCounted

const ZELT := Color(0.78, 0.7, 0.52)
const HOLZ_H := Color(0.55, 0.38, 0.22)
const HOLZ_D := Color(0.36, 0.24, 0.14)
const STEIN := Color(0.62, 0.6, 0.56)
const WILDS_GRUEN := Color(0.35, 0.95, 0.25)
# Jacke wird je Figur im Shader gesetzt (Alpha 0.5 = Jacke)
const JACKE := Color(1.0, 0.0, 1.0, 0.5)

static func tp(p: Vector3, dreh := 0.0, gr := 1.0) -> Transform3D:
	return Figuren.tp(p, dreh, gr)

static func tf(t: Transform3D, lokal: Vector3, form: Vector3, dreh := Basis.IDENTITY) -> Transform3D:
	return Figuren.tf(t, lokal, form, dreh)

static func zelt(b: Bau, t: Transform3D, f := ZELT) -> void:
	var a := t * Vector3(-1.2, 0, 1.4); var bb := t * Vector3(1.2, 0, 1.4); var c := t * Vector3(0, 1.7, 1.5)
	var a2 := t * Vector3(-1.2, 0, -1.4); var b2 := t * Vector3(1.2, 0, -1.4); var c2 := t * Vector3(0, 1.7, -1.5)
	var m := t * Vector3(0, 0.6, 0)
	# Weisung AE-44 Fund 3: eine Dachseite war eine einzige glatte Flaeche in einer Farbe (von hinten bei Tag wie bei Nacht ein flacher
	# Kasten ohne Form). Jetzt laeuft jede Seite in drei Bahnen von hell (oben am First, faengt Himmelslicht) nach dunkel (unten), mit
	# dunklem Saum und einer Naht am First; dazu Firststange, Stangen an beiden Giebeln und gespannte Schnuere mit Heringen.
	for seite in [[a, c, c2, a2, f], [bb, c, c2, b2, f.darkened(0.12)]]:
		var u0: Vector3 = seite[0]; var o0: Vector3 = seite[1]; var o1: Vector3 = seite[2]; var u1: Vector3 = seite[3]; var fs: Color = seite[4]
		var stufen := [0.0, 0.1, 0.4, 0.72, 1.0]
		var farben := [fs.darkened(0.42), fs.darkened(0.16), fs, fs.lightened(0.1)]
		for k in 4:
			var s0: float = stufen[k]; var s1: float = stufen[k + 1]
			b.viereck(u0.lerp(o0, s0), u0.lerp(o0, s1), u1.lerp(o1, s1), u1.lerp(o1, s0), farben[k], 0.0, 0.0, m)
	b.dreieck(a2, b2, c2, f.darkened(0.05), 0.0, 0.0, m)
	b.dreieck(a, bb, c, Color(0.22, 0.17, 0.12), 0.0, 0.0, m)
	b.glied(c + Vector3(0, -0.02, 0), c2 + Vector3(0, -0.02, 0), 0.06, 0.06, HOLZ_D, 4)
	for g in [[c, t * Vector3(0, 0, 1.5), t * Vector3(0, 0, 2.7)], [c2, t * Vector3(0, 0, -1.5), t * Vector3(0, 0, -2.7)]]:
		var spitze: Vector3 = g[0]; var fuss: Vector3 = g[1]; var hering: Vector3 = g[2]
		b.glied(fuss, spitze + (spitze - fuss).normalized() * 0.3, 0.05, 0.04, HOLZ_D, 4)
		b.glied(spitze, hering, 0.02, 0.02, Color(0.9, 0.86, 0.72), 3)
		b.glied(hering, hering + Vector3(0, 0.2, 0), 0.04, 0.03, HOLZ_D, 3)

static func feuer(b: Bau, t: Transform3D, brennt := true) -> void:
	for k in 7:
		var w := TAU * k / 7.0
		b.kugel(tf(t, Vector3(cos(w) * 0.6, 0.08, sin(w) * 0.6), Vector3(0.18, 0.12, 0.16)), Color(0.4, 0.38, 0.36), 2, 4)
	if brennt:
		b.kristall(tf(t, Vector3(0, 0.15, 0), Vector3.ONE), 0.35, 0.2, 0.7, 5, Color(1.0, 0.55, 0.15), 6.0, 0.0, 0.05)
		b.kristall(tf(t, Vector3(0.1, 0.15, 0.1), Vector3(0.6, 1.3, 0.6)), 0.25, 0.2, 0.6, 4, Color(1.0, 0.8, 0.3), 7.0, 0.0, 0.05)

static func kiste(b: Bau, t: Transform3D, gr := 0.7) -> void:
	b.quader(tf(t, Vector3(0, gr * 0.5, 0), Vector3.ONE), Vector3(gr * 1.2, gr, gr), HOLZ_H)
	b.quader(tf(t, Vector3(0, gr * 0.5, 0), Vector3.ONE), Vector3(gr * 1.24, gr * 0.12, gr * 1.04), HOLZ_D)

static func stamm_stapel(b: Bau, t: Transform3D, lagen := 3) -> void:
	for l in lagen:
		for k in lagen - l + 1:
			var x := (k - (lagen - l) * 0.5) * 0.42
			b.glied(t * Vector3(x, 0.2 + l * 0.36, -1.3), t * Vector3(x, 0.2 + l * 0.36, 1.3), 0.2, 0.2, HOLZ_H.darkened(0.08 * ((k + l) % 2)), 5)

static func stein_haufen(b: Bau, t: Transform3D, anz := 7) -> void:
	var r := RandomNumberGenerator.new(); r.seed = 7
	for k in anz:
		var q := Vector3(r.randf_range(-0.7, 0.7), 0.2 + (0.3 if k > 4 else 0.0), r.randf_range(-0.7, 0.7))
		b.quader(tf(t, q, Vector3.ONE, Basis(Vector3.UP, r.randf() * 3.0)), Vector3(0.5, 0.35, 0.4), STEIN.darkened(r.randf() * 0.15))

# ---------------- Gebaeude (je ein Modell, Ursprung = Mitte am Boden)
static func lager1(b: Bau) -> void:
	var t := Transform3D.IDENTITY
	zelt(b, tp(Vector3(-3.0, 0, 1.5), 0.5))
	zelt(b, tp(Vector3(2.8, 0, 2.5), -0.4))
	zelt(b, tp(Vector3(-0.2, 0, 5.0), 0.05, 1.1), Color(0.62, 0.66, 0.5))
	feuer(b, tp(Vector3(0, 0, 0.5)))
	for k in 6:
		kiste(b, tp(Vector3(4.5 + (k % 3) * 0.95, 0, -1.2 + int(k / 3) * 0.9), 0.1 * k))
	# Fahne der Expedition
	b.glied(Vector3(-4.6, 0, -1.0), Vector3(-4.6, 4.2, -1.0), 0.05, 0.04, HOLZ_D, 4)
	b.viereck(Vector3(-4.6, 4.1, -1.0), Vector3(-3.4, 3.9, -1.0), Vector3(-3.4, 3.3, -1.0), Vector3(-4.6, 3.4, -1.0), Color(0.15, 0.45, 0.75))

static func blockhaus(b: Bau, t: Transform3D, dach := Color(0.42, 0.25, 0.16)) -> void:
	for l in 5:
		for s in [-1.0, 1.0]:
			b.glied(t * Vector3(-2.6, 0.2 + l * 0.45, s * 2.0), t * Vector3(2.6, 0.2 + l * 0.45, s * 2.0), 0.22, 0.22, HOLZ_H.darkened(0.06 * (l % 2)), 5)
			b.glied(t * Vector3(s * 2.4, 0.42 + l * 0.45, -2.2), t * Vector3(s * 2.4, 0.42 + l * 0.45, 2.2), 0.22, 0.22, HOLZ_H.darkened(0.06 * ((l + 1) % 2)), 5)
	var m := t * Vector3(0, 2.6, 0)
	for s in [-1.0, 1.0]:
		b.dreieck(t * Vector3(s * 2.4, 2.4, -2.2), t * Vector3(s * 2.4, 2.4, 2.2), t * Vector3(s * 2.4, 3.8, 0), HOLZ_H, 0.0, 0.0, m)
	schindeln(b, t * Transform3D(Basis(Vector3.UP, PI / 2)), 2.5, 2.9, 2.4, 4.0, dach)
	# Tuer und Fenster auf beiden Seiten: die Grundstellung der Kamera sieht sonst nur die blanke Rueckwand
	for v in [-1.0, 1.0]:
		b.quader(tf(t, Vector3(0, 0.9, v * 2.2), Vector3.ONE), Vector3(1.0, 1.7, 0.12), Color(0.25, 0.17, 0.1))
		for s in [-1.0, 1.0]:
			b.quader(tf(t, Vector3(s * 1.5, 1.3, v * 2.21), Vector3.ONE), Vector3(0.74, 0.64, 0.06), HOLZ_D)
			b.quader(tf(t, Vector3(s * 1.5, 1.3, v * 2.24), Vector3.ONE), Vector3(0.6, 0.5, 0.06), Color(1.0, 0.78, 0.4), 2.5)
	b.glied(t * Vector3(2.2, 2.0, 2.0), t * Vector3(2.2, 6.0, 2.0), 0.05, 0.04, HOLZ_D, 4)
	b.viereck(t * Vector3(2.2, 5.9, 2.0), t * Vector3(3.4, 5.7, 2.0), t * Vector3(3.4, 5.1, 2.0), t * Vector3(2.2, 5.2, 2.0), Color(0.15, 0.45, 0.75))

static func lager2(b: Bau) -> void:
	blockhaus(b, tp(Vector3(0, 0, 3.0), PI))
	feuer(b, tp(Vector3(0, 0, -1.0)))
	stamm_stapel(b, tp(Vector3(-4.0, 0, -2.5), 0.3), 2)
	stein_haufen(b, tp(Vector3(4.0, 0, -2.5)), 5)
	for k in 3:
		kiste(b, tp(Vector3(-4.2 + k * 0.9, 0, 2.6), 0.3 * k, 0.6))

static func zelt_geb(b: Bau) -> void:
	zelt(b, tp(Vector3.ZERO, 0.0, 1.05), Color(0.7, 0.68, 0.52))
	kiste(b, tp(Vector3(1.7, 0, 1.2), 0.4, 0.5))

static func holzfaeller(b: Bau) -> void:
	# Blockhuette mit Schindeldach, Tuer zur Kamera
	var t := Transform3D(Basis(Vector3.UP, PI), Vector3.ZERO)
	blockwaende(b, t, 1.25, 1.0, 1.85, 2.9)
	schindeln(b, t, 1.6, 1.4, 1.8, 3.05, Color(0.4, 0.3, 0.2))
	b.zyl(tp(Vector3(2.2, 0, 0.6)), 0.35, 0.35, 0.5, 7, HOLZ_H, 0.0, 0.0, true, Color(0.75, 0.6, 0.42))
	b.glied(Vector3(2.2, 0.5, 0.6), Vector3(2.4, 1.1, 0.7), 0.03, 0.03, HOLZ_D, 4)
	b.quader(tp(Vector3(2.42, 1.12, 0.72)), Vector3(0.1, 0.12, 0.26), Color(0.55, 0.55, 0.6), 0.0, 0.6)
	stamm_stapel(b, tp(Vector3(-0.2, 0, -2.4), PI / 2), 2)

static func steinbruch(b: Bau) -> void:
	for k in 3:
		var w := TAU * k / 3.0
		b.glied(Vector3(cos(w) * 1.4, -0.1, sin(w) * 1.4), Vector3(0, 3.6, 0), 0.09, 0.07, HOLZ_D, 4)
	b.glied(Vector3(0, 3.6, 0), Vector3(0, 1.2, 0), 0.02, 0.02, Color(0.8, 0.7, 0.5), 3)
	b.quader(tp(Vector3(0, 1.0, 0)), Vector3(0.6, 0.45, 0.5), Color(0.66, 0.64, 0.6))
	stein_haufen(b, tp(Vector3(2.2, 0, 0.8)))
	b.quader(tp(Vector3(-1.9, 0.35, 1.2), 0.4), Vector3(1.2, 0.7, 0.9), STEIN.darkened(0.1))

static func sammler(b: Bau) -> void:
	# kleine Huette aus Zweigen mit Koerben voll Beeren
	b.zyl(Transform3D.IDENTITY, 1.5, 0.15, 2.4, 7, Color(0.45, 0.36, 0.22), 0.0, 0.0, false)
	b.quader(tp(Vector3(0, 0.55, -1.25)), Vector3(0.7, 1.1, 0.1), Color(0.2, 0.15, 0.1))
	for k in 3:
		var q := Vector3(1.6 + 0.0 * k, 0, -0.7 + k * 0.75)
		b.zyl(tp(q), 0.28, 0.33, 0.35, 6, Color(0.6, 0.45, 0.25))
		b.kugel(tf(tp(q), Vector3(0, 0.36, 0), Vector3(0.26, 0.1, 0.26)), Color(0.55, 0.12, 0.25), 2, 5)

static func fischer(b: Bau) -> void:
	# Trockengestell mit Fischen, Steg-Pfosten und kleines Boot
	for s in [-1.0, 1.0]:
		b.glied(Vector3(s * 1.3, 0, 0), Vector3(s * 1.3, 1.8, 0), 0.06, 0.05, HOLZ_D, 4)
	b.glied(Vector3(-1.4, 1.7, 0), Vector3(1.4, 1.7, 0), 0.04, 0.04, HOLZ_D, 4)
	for k in 5:
		var x := -1.0 + k * 0.5
		b.kugel(tf(Transform3D.IDENTITY, Vector3(x, 1.35, 0), Vector3(0.07, 0.3, 0.13)), Color(0.62, 0.66, 0.7), 2, 4, 0.0, 0.6)
	b.quader(tp(Vector3(0.0, 0.15, 1.6), 0.2), Vector3(0.9, 0.3, 2.6), HOLZ_H.darkened(0.15))
	b.quader(tp(Vector3(0.0, 0.33, 1.6), 0.2), Vector3(0.7, 0.08, 2.3), HOLZ_H)
	zelt(b, tp(Vector3(-2.2, 0, -1.4), 0.6, 0.7), Color(0.55, 0.6, 0.62))

static func vorrat(b: Bau) -> void:
	zelt(b, tp(Vector3.ZERO, 0.0, 1.5), Color(0.7, 0.56, 0.38))
	for k in 4:
		kiste(b, tp(Vector3(-1.8 + k * 0.9, 0, 2.8), k * 0.3, 0.6))
	for k in 3:
		b.kugel(tf(Transform3D.IDENTITY, Vector3(1.9, 0.35, -1.0 + k * 0.7), Vector3(0.35, 0.4, 0.3)), Color(0.75, 0.66, 0.45), 3, 5)

# Palisade: ein Stueck von 4 m Laenge entlang X, Spitzen nach oben
static func palisade(b: Bau) -> void:
	var n := 10
	for k in n:
		var x := -1.8 + k * 0.4
		var hh := 2.3 + 0.25 * sin(k * 2.3)
		b.zyl(tp(Vector3(x, -0.3, 0), k), 0.2, 0.19, hh, 5, HOLZ_D.lightened(0.08 * (k % 3)), 0.0, 0.0, false)
		b.zyl(tp(Vector3(x, hh - 0.3, 0), k), 0.19, 0.0, 0.45, 5, HOLZ_D)
	b.glied(Vector3(-2.0, 1.4, 0.25), Vector3(2.0, 1.4, 0.25), 0.08, 0.08, HOLZ_D, 4)

static func tor(b: Bau) -> void:
	for s in [-1.0, 1.0]:
		b.zyl(tp(Vector3(s * 1.9, -0.3, 0)), 0.26, 0.24, 3.4, 6, HOLZ_D)
		b.zyl(tp(Vector3(s * 1.9, 3.1, 0)), 0.24, 0.0, 0.5, 6, HOLZ_D)
	b.glied(Vector3(-2.1, 2.9, 0), Vector3(2.1, 2.9, 0), 0.14, 0.14, HOLZ_H, 5)
	b.viereck(Vector3(-0.7, 2.75, 0.16), Vector3(0.7, 2.75, 0.16), Vector3(0.7, 2.15, 0.16), Vector3(-0.7, 2.15, 0.16), Color(0.15, 0.45, 0.75))

static func wachturm(b: Bau) -> void:
	Figuren.turm2(b, tp(Vector3(0, -0.15, 0), 0.3, 1.2), "bogen", 1)

static func leuchtfeuer(b: Bau, nacht := false) -> void:
	var t := Transform3D.IDENTITY
	b.zyl(t, 0.5, 0.4, 0.3, 6, Color(0.5, 0.48, 0.45))
	b.zyl(tp(Vector3(0, 0.3, 0)), 0.14, 0.12, 2.6, 6, HOLZ_D)
	b.zyl(tp(Vector3(0, 2.9, 0)), 0.25, 0.55, 0.35, 7, Color(0.3, 0.3, 0.32), 0.0, 0.6)
	b.kristall(tp(Vector3(0, 3.35, 0)), 0.22, 0.4, 0.35, 5, Color(1.0, 0.85, 0.5), 7.0 if nacht else 2.0)

static func vorposten(b: Bau) -> void:
	zelt(b, tp(Vector3(-1.6, 0, 0.6), 0.3, 0.9))
	kiste(b, tp(Vector3(1.6, 0, 1.4), 0.2)); kiste(b, tp(Vector3(2.2, 0, 0.6), 0.6))
	b.glied(Vector3(1.0, 0, -1.4), Vector3(1.0, 3.4, -1.4), 0.06, 0.05, HOLZ_D, 4)
	b.viereck(Vector3(1.0, 3.3, -1.4), Vector3(2.0, 3.1, -1.4), Vector3(2.0, 2.6, -1.4), Vector3(1.0, 2.7, -1.4), Color(0.15, 0.45, 0.75))
	# Messpunkt der Kartografin (Dreibein mit Messlatte)
	for k in 3:
		var w := TAU * k / 3.0
		b.glied(Vector3(-0.4 + cos(w) * 0.4, 0, -1.6 + sin(w) * 0.4), Vector3(-0.4, 1.3, -1.6), 0.03, 0.03, HOLZ_D, 3)
	b.quader(tp(Vector3(-0.4, 1.4, -1.6)), Vector3(0.25, 0.15, 0.15), Color(0.7, 0.6, 0.3), 0.0, 0.7)

# ---------------- Neue Gebaeude (Nico TP1, 27.12.2026: viel mehr zu bauen)
const EISEN := Color(0.42, 0.43, 0.47)
const BRETT := Color(0.74, 0.57, 0.36)
const STROH := Color(0.72, 0.6, 0.32)

# offenes Dach auf vier Pfosten: halbe Breite x, halbe Tiefe z, Hoehe der Traufe, Hoehe des Firsts
static func dach_offen(b: Bau, t: Transform3D, x: float, z: float, h: float, first: float, f: Color) -> void:
	for sx in [-1.0, 1.0]:
		for sz in [-1.0, 1.0]:
			b.glied(t * Vector3(sx * x * 0.88, 0, sz * z * 0.85), t * Vector3(sx * x * 0.88, h, sz * z * 0.85), 0.09, 0.08, HOLZ_D, 5)
		b.glied(t * Vector3(sx * x * 0.88, h, -z * 0.95), t * Vector3(sx * x * 0.88, h, z * 0.95), 0.07, 0.07, HOLZ_D, 4)
	schindeln(b, t, x, z, h, first, f)

# Satteldach (First entlang Z) in Reihen Schindeln, jede Reihe etwas anders hell
static func schindeln(b: Bau, t: Transform3D, x: float, z: float, h: float, first: float, f: Color) -> void:
	var m := t * Vector3(0, h - 0.6, 0)
	var n := 5
	for s in [-1.0, 1.0]:
		for k in n:
			var a := float(k) / n; var e := float(k + 1) / n + 0.03
			var pa := Vector3(s * x * (1.0 - a), lerpf(h, first, a) + 0.05, 0); var pe := Vector3(s * x * (1.0 - e), lerpf(h, first, e), 0)
			# versetzte Reihen mit leisen Unterschieden: gleich grosse Felder im Wechsel hell/dunkel sahen aus wie ein Schachbrett
			var spalten := 6 + k % 2
			for q in spalten:
				var z0 := clampf(lerpf(-z, z, (q - 0.5 * (k % 2)) / 6.0), -z, z); var z1 := clampf(lerpf(-z, z, (q + 1 - 0.5 * (k % 2)) / 6.0), -z, z)
				b.viereck(t * (pa + Vector3(0, 0, z0)), t * (pa + Vector3(0, 0, z1)), t * (pe + Vector3(0, 0, z1)), t * (pe + Vector3(0, 0, z0)), f.darkened(0.03 * ((k * 7 + q * 5 + q * q) % 5)), 0.0, 0.0, m)
		b.viereck(t * Vector3(s * x, h - 0.04, -z), t * Vector3(s * x, h - 0.04, z), t * Vector3(0, first - 0.12, z), t * Vector3(0, first - 0.12, -z), f.darkened(0.5), 0.0, 0.0, t * Vector3(0, first + 3, 0))
	b.glied(t * Vector3(0, first + 0.03, -z - 0.08), t * Vector3(0, first + 0.03, z + 0.08), 0.07, 0.07, f.darkened(0.35), 4)

# Blockwand-Koerper aus Rundstaemmen mit gekreuzten Ecken, Tuer vorn (-Z), Fenster
static func blockwaende(b: Bau, t: Transform3D, x: float, z: float, h: float, giebel: float) -> void:
	var n := int(ceil(h / 0.34))
	for l in n:
		var y := 0.17 + l * (h / n)
		var f := HOLZ_H.darkened(0.07 * (l % 3))
		for s in [-1.0, 1.0]:
			b.glied(t * Vector3(-x - 0.18, y, s * z), t * Vector3(x + 0.18, y, s * z), 0.18, 0.18, f, 5)
			b.glied(t * Vector3(s * x, y + 0.1, -z - 0.18), t * Vector3(s * x, y + 0.1, z + 0.18), 0.18, 0.18, f.darkened(0.08), 5)
	for s in [-1.0, 1.0]:
		b.dreieck(t * Vector3(-x, h, s * z), t * Vector3(x, h, s * z), t * Vector3(0, giebel, s * z), HOLZ_H.darkened(0.15), 0.0, 0.0, t * Vector3(0, h, 0))
	b.quader(tf(t, Vector3(0, 0.85, -z - 0.17), Vector3.ONE), Vector3(0.85, 1.6, 0.1), Color(0.24, 0.16, 0.09))
	b.quader(tf(t, Vector3(0.28, 0.85, -z - 0.24), Vector3.ONE), Vector3(0.07, 0.07, 0.06), EISEN, 0.0, 0.6)
	for s in [-1.0, 1.0]:
		if x < 1.5: continue
		b.quader(tf(t, Vector3(s * x * 0.62, 1.2, -z - 0.18), Vector3.ONE), Vector3(0.62, 0.56, 0.06), HOLZ_D)
		b.quader(tf(t, Vector3(s * x * 0.62, 1.2, -z - 0.2), Vector3.ONE), Vector3(0.48, 0.42, 0.06), Color(1.0, 0.78, 0.4), 2.0)

static func bretter_stapel(b: Bau, t: Transform3D, lagen := 5) -> void:
	for l in lagen:
		for k in 3:
			b.quader(tf(t, Vector3((k - 1) * 0.34, 0.1 + l * 0.13, 0.05 * ((l + k) % 2)), Vector3.ONE), Vector3(0.3, 0.09, 2.1), BRETT.darkened(0.08 * ((l + k) % 3)))
	for s in [-1.0, 1.0]:
		b.quader(tf(t, Vector3(0, 0.04, s * 0.7), Vector3.ONE), Vector3(1.1, 0.08, 0.12), HOLZ_D)

static func fass(b: Bau, t: Transform3D, f := Color(0.5, 0.34, 0.2)) -> void:
	b.zyl(t, 0.24, 0.31, 0.38, 8, f, 0.0, 0.0, false)
	b.zyl(tf(t, Vector3(0, 0.38, 0), Vector3.ONE), 0.31, 0.24, 0.38, 8, f.darkened(0.06), 0.0, 0.0, true, f.lightened(0.1))
	for y in [0.16, 0.56]:
		b.zyl(tf(t, Vector3(0, y, 0), Vector3.ONE), 0.31, 0.31, 0.06, 8, EISEN, 0.0, 0.5, false)

static func saegewerk(b: Bau) -> void:
	var t := Transform3D.IDENTITY
	dach_offen(b, tp(Vector3(-0.3, 0, 0)), 1.7, 2.0, 2.1, 3.1, Color(0.42, 0.29, 0.19))
	# Saegebank mit Stamm und rundem Saegeblatt
	b.quader(tp(Vector3(-0.3, 0.72, 0)), Vector3(0.9, 0.12, 3.0), HOLZ_H)
	for sx in [-0.65, 0.05]:
		for sz in [-1.2, 0.0, 1.2]:
			b.glied(Vector3(sx, 0, sz), Vector3(sx, 0.7, sz), 0.06, 0.06, HOLZ_D, 4)
	b.glied(Vector3(-0.3, 0.97, -1.7), Vector3(-0.3, 0.97, 0.5), 0.2, 0.2, HOLZ_H.lightened(0.05), 7)
	for k in 14:
		var w0 := TAU * k / 14.0; var w1 := TAU * (k + 0.55) / 14.0; var w2 := TAU * (k + 1) / 14.0
		var m := Vector3(-0.28, 0.92, 0.62)
		for s in [-0.02, 0.02]:
			var mm := m + Vector3(s, 0, 0)
			b.dreieck(mm, mm + Vector3(0, cos(w0), sin(w0)) * 0.46, mm + Vector3(0, cos(w1), sin(w1)) * 0.54, EISEN.lightened(0.25), 0.0, 0.8, m - Vector3(s * 30, 0, 0))
			b.dreieck(mm, mm + Vector3(0, cos(w1), sin(w1)) * 0.54, mm + Vector3(0, cos(w2), sin(w2)) * 0.46, EISEN.lightened(0.25), 0.0, 0.8, m - Vector3(s * 30, 0, 0))
	stamm_stapel(b, tp(Vector3(1.75, 0, -1.0), 0.0, 0.8), 2)
	bretter_stapel(b, tp(Vector3(1.75, 0, 1.3), 0.05), 6)
	for k in 5: # Saegespaene
		b.kugel(tf(t, Vector3(-0.2 + 0.2 * sin(k * 2.0), 0.04, 0.8 + 0.2 * cos(k * 3.0)), Vector3(0.3, 0.1, 0.25)), Color(0.85, 0.7, 0.45), 2, 5)

static func schmiede(b: Bau) -> void:
	dach_offen(b, tp(Vector3(-0.2, 0, 0.2)), 1.8, 1.6, 2.1, 3.0, Color(0.33, 0.33, 0.36))
	# Esse aus Stein mit Glut und Schornstein
	for l in 3:
		for k in 4:
			b.quader(tp(Vector3(-1.45 + k * 0.42 + 0.1 * (l % 2), 0.16 + l * 0.3, 1.0)), Vector3(0.4, 0.28, 0.9), STEIN.darkened(0.06 * ((k + l * 2) % 4)))
	b.quader(tp(Vector3(-0.8, 0.95, 0.95)), Vector3(1.0, 0.1, 0.55), Color(1.0, 0.42, 0.1), 5.0)
	for l in 8:
		b.quader(tp(Vector3(-0.8, 1.15 + l * 0.36, 1.45), 0.05 * (l % 2)), Vector3(0.72 - l * 0.025, 0.36, 0.55), STEIN.darkened(0.07 * (l % 3)))
	# Amboss auf Klotz
	b.zyl(tp(Vector3(0.55, 0, -0.2)), 0.32, 0.3, 0.5, 8, HOLZ_H, 0.0, 0.0, true, BRETT)
	b.quader(tp(Vector3(0.55, 0.6, -0.2)), Vector3(0.25, 0.2, 0.22), EISEN, 0.0, 0.6)
	b.quader(tp(Vector3(0.55, 0.76, -0.2)), Vector3(0.62, 0.16, 0.28), EISEN.lightened(0.1), 0.0, 0.7)
	b.glied(Vector3(0.84, 0.77, -0.2), Vector3(1.12, 0.79, -0.2), 0.1, 0.02, EISEN.lightened(0.1), 6)
	fass(b, tp(Vector3(1.5, 0, 0.9)), Color(0.4, 0.3, 0.2))
	# Gestell mit fertigem Werkzeug
	b.glied(Vector3(1.0, 1.2, 1.6), Vector3(2.0, 1.2, 1.6), 0.04, 0.04, HOLZ_D, 4)
	for k in 4:
		var x := 1.1 + k * 0.26
		b.glied(Vector3(x, 1.18, 1.56), Vector3(x, 0.5, 1.5), 0.03, 0.03, HOLZ_H, 4)
		b.quader(tp(Vector3(x, 0.52, 1.5)), Vector3(0.2, 0.12, 0.08), EISEN, 0.0, 0.6)
	stein_haufen(b, tp(Vector3(-1.9, 0, -1.0), 0.5, 0.7), 6)

static func kristallgrube(b: Bau) -> void:
	# Stolleneingang im Fels, Lore auf Schienen, Kristalle
	for q in [[-1.0, 0.7, 1.1, 1.1], [1.0, 0.6, 1.2, 1.0], [0.0, 1.5, 1.5, 1.3], [-0.2, 0.7, 1.9, 1.5]]:
		b.kugel(tf(Transform3D.IDENTITY, Vector3(q[0], q[1], q[2]), Vector3(q[3], q[3] * 0.9, q[3] * 0.8)), Color(0.42, 0.42, 0.45).darkened(0.05 * q[3]), 3, 6)
	b.quader(tp(Vector3(0, 0.75, 0.32)), Vector3(1.1, 1.5, 0.3), Color(0.04, 0.04, 0.06))
	for s in [-1.0, 1.0]:
		b.glied(Vector3(s * 0.66, 0, 0.12), Vector3(s * 0.6, 1.6, 0.12), 0.11, 0.1, HOLZ_D, 5)
	b.glied(Vector3(-0.85, 1.65, 0.12), Vector3(0.85, 1.65, 0.12), 0.13, 0.13, HOLZ_H, 5)
	for s in [-0.28, 0.28]:
		b.glied(Vector3(s, 0.06, 0.2), Vector3(s, 0.06, -1.9), 0.03, 0.03, EISEN, 4)
	for k in 6:
		b.quader(tp(Vector3(0, 0.03, 0.0 - k * 0.36)), Vector3(0.85, 0.05, 0.14), HOLZ_D)
	b.quader(tp(Vector3(0, 0.42, -1.2)), Vector3(0.7, 0.42, 0.95), HOLZ_H.darkened(0.2))
	for s in [-0.33, 0.33]:
		for z in [-0.85, -1.55]:
			b.kugel(tf(Transform3D.IDENTITY, Vector3(s, 0.17, z), Vector3(0.05, 0.14, 0.14)), EISEN, 2, 7, 0.0, 0.6)
	for k in 5:
		b.kristall(tp(Vector3(-0.2 + 0.11 * k, 0.55, -1.45 + 0.13 * k), k), 0.1, 0.1, 0.42, 5, Color(0.5, 0.85, 1.0), 2.4)
	for k in 3:
		b.kristall(tp(Vector3(1.5 + 0.2 * k, 0, 0.1 - 0.35 * k), k), 0.14, 0.15, 0.5 + 0.15 * k, 5, Color(0.5, 0.85, 1.0), 2.4)

static func acker(b: Bau) -> void:
	# Beet in Furchen, Korn, Zaun und Vogelscheuche
	b.quader(tp(Vector3(0, 0.03, 0)), Vector3(4.2, 0.1, 4.0), Color(0.3, 0.2, 0.12))
	for r in 6:
		var x := -1.75 + r * 0.7
		b.glied(Vector3(x, 0.08, -1.85), Vector3(x, 0.08, 1.85), 0.16, 0.16, Color(0.37, 0.25, 0.15), 4)
		for k in 9:
			var z := -1.7 + k * 0.42
			var h := 0.62 + 0.12 * sin(r * 2.1 + k * 1.7)
			b.zyl(tf(Transform3D.IDENTITY, Vector3(x + 0.04 * sin(k * 3.0), 0.12, z), Vector3.ONE, Basis(Vector3(1, 0, 0.4).normalized(), 0.1 * sin(k + r))), 0.03, 0.07, h, 3, Color(0.62, 0.62, 0.22).lerp(STROH, 0.5 + 0.5 * sin(k * 1.3 + r)), 0.0, 0.0, false)
			b.kugel(tf(Transform3D.IDENTITY, Vector3(x + 0.04 * sin(k * 3.0), 0.12 + h, z), Vector3(0.08, 0.16, 0.08)), Color(0.86, 0.68, 0.28), 2, 4)
	for s in [-1.0, 1.0]:
		for k in 5:
			b.glied(Vector3(s * 2.2, 0, -2.0 + k), Vector3(s * 2.2, 0.75, -2.0 + k), 0.05, 0.05, HOLZ_D, 4)
		b.glied(Vector3(s * 2.2, 0.55, -2.1), Vector3(s * 2.2, 0.55, 2.1), 0.035, 0.035, HOLZ_H, 4)
	b.glied(Vector3(0.35, 0, 0.2), Vector3(0.35, 1.7, 0.2), 0.05, 0.05, HOLZ_D, 4)
	b.glied(Vector3(-0.3, 1.3, 0.2), Vector3(1.0, 1.3, 0.2), 0.05, 0.05, HOLZ_D, 4)
	b.quader(tp(Vector3(0.35, 1.15, 0.2)), Vector3(0.55, 0.6, 0.18), Color(0.3, 0.38, 0.5))
	b.kugel(tf(Transform3D.IDENTITY, Vector3(0.35, 1.72, 0.2), Vector3(0.17, 0.19, 0.17)), STROH, 3, 6)
	b.zyl(tp(Vector3(0.35, 1.84, 0.2)), 0.34, 0.05, 0.32, 7, Color(0.45, 0.33, 0.18))

static func foerster(b: Bau) -> void:
	var t := tp(Vector3(0, 0, 0.3))
	blockwaende(b, t, 1.1, 0.95, 1.6, 2.6)
	schindeln(b, t, 1.5, 1.35, 1.55, 2.75, Color(0.25, 0.36, 0.2))
	# Setzlinge in Toepfen und Reihe junger Baeume
	for k in 4:
		var q := Vector3(-1.6 + k * 0.45, 0, -1.6 + 0.1 * (k % 2))
		b.zyl(tp(q), 0.12, 0.17, 0.24, 6, Color(0.6, 0.36, 0.22))
		b.zyl(tp(q + Vector3(0, 0.24, 0)), 0.2, 0.0, 0.5, 6, Color(0.24, 0.46, 0.17))
	for k in 2:
		var q := Vector3(1.75, 0, -0.9 + k * 0.95)
		b.zyl(tp(q), 0.05, 0.04, 0.4, 5, HOLZ_D)
		b.zyl(tp(q + Vector3(0, 0.3, 0)), 0.38, 0.0, 0.8, 7, Color(0.2, 0.4, 0.15))
		b.zyl(tp(q + Vector3(0, 0.7, 0)), 0.27, 0.0, 0.65, 7, Color(0.24, 0.46, 0.17))
	b.glied(Vector3(1.2, 0, -1.4), Vector3(1.35, 1.1, -0.95), 0.03, 0.03, HOLZ_H, 4)
	b.quader(tp(Vector3(1.2, 0.12, -1.42)), Vector3(0.2, 0.28, 0.04), EISEN, 0.0, 0.6)

static func uebungsplatz(b: Bau) -> void:
	b.zyl(tp(Vector3(0, -0.04, 0)), 2.7, 2.6, 0.1, 14, Color(0.6, 0.5, 0.34))
	for k in 12:
		if k in [8, 9]: continue
		var w := TAU * k / 12.0; var w2 := TAU * (k + 1) / 12.0
		var p := Vector3(cos(w), 0, sin(w)) * 2.65
		b.glied(p, p + Vector3(0, 0.85, 0), 0.07, 0.06, HOLZ_D, 5)
		if not k in [7]:
			b.glied(p + Vector3(0, 0.65, 0), Vector3(cos(w2) * 2.65, 0.65, sin(w2) * 2.65), 0.04, 0.04, HOLZ_H, 4)
	# zwei Strohpuppen
	for s in [-1.0, 1.0]:
		var q := Vector3(s * 1.1, 0, 0.9)
		b.glied(q, q + Vector3(0, 1.6, 0), 0.06, 0.06, HOLZ_D, 4)
		b.glied(q + Vector3(-0.5, 1.2, 0), q + Vector3(0.5, 1.2, 0), 0.06, 0.06, HOLZ_D, 4)
		b.kugel(tf(tp(q), Vector3(0, 1.0, 0), Vector3(0.27, 0.42, 0.22)), STROH, 3, 7)
		b.kugel(tf(tp(q), Vector3(0, 1.62, 0), Vector3(0.17, 0.2, 0.17)), STROH.darkened(0.1), 3, 6)
		b.zyl(tf(tp(q), Vector3(0, 0.95, -0.2), Vector3.ONE, Basis(Vector3.RIGHT, -PI / 2)), 0.15, 0.15, 0.05, 8, Color(0.8, 0.2, 0.15))
	# Zielscheibe und Waffenstaender
	b.zyl(tf(tp(Vector3(-0.0, 1.0, 1.9)), Vector3.ZERO, Vector3.ONE, Basis(Vector3.RIGHT, -PI / 2)), 0.62, 0.62, 0.12, 12, STROH)
	for k in 3:
		b.zyl(tf(tp(Vector3(0, 1.0, 1.77 - k * 0.012)), Vector3.ZERO, Vector3.ONE, Basis(Vector3.RIGHT, -PI / 2)), 0.5 - k * 0.17, 0.5 - k * 0.17, 0.02, 12, [Color(0.85, 0.85, 0.8), Color(0.2, 0.35, 0.65), Color(0.85, 0.2, 0.15)][k])
	for s in [-0.4, 0.4]:
		b.glied(Vector3(s, 0, 2.2), Vector3(s, 1.4, 1.95), 0.05, 0.05, HOLZ_D, 4)
	b.glied(Vector3(-2.2, 0.8, -0.5), Vector3(-2.0, 0.8, 0.5), 0.05, 0.05, HOLZ_H, 4)
	for k in 4:
		var z := -0.4 + k * 0.27
		b.glied(Vector3(-1.95, 0, z), Vector3(-2.2, 1.9, z), 0.03, 0.03, HOLZ_H, 4)
		b.zyl(tp(Vector3(-2.2, 1.88, z)), 0.07, 0.0, 0.3, 4, EISEN.lightened(0.2), 0.0, 0.7)
	b.glied(Vector3(2.0, 0, 1.75), Vector3(2.0, 3.2, 1.75), 0.05, 0.04, HOLZ_D, 4)
	b.viereck(Vector3(2.0, 3.1, 1.75), Vector3(2.9, 2.9, 1.75), Vector3(2.9, 2.4, 1.75), Vector3(2.0, 2.5, 1.75), Color(0.15, 0.45, 0.75))

static func heilerzelt(b: Bau) -> void:
	zelt(b, tp(Vector3(0, 0, 0.4), PI, 1.35), Color(0.88, 0.86, 0.78))
	# Zeichen der Heilung (gruenes Blatt-Kreuz) am Schild, Kraeuter und Kessel
	b.glied(Vector3(1.5, 0, -1.5), Vector3(1.5, 1.7, -1.5), 0.05, 0.05, HOLZ_D, 4)
	b.quader(tp(Vector3(1.5, 1.4, -1.56)), Vector3(0.7, 0.7, 0.06), Color(0.93, 0.9, 0.8))
	b.quader(tp(Vector3(1.5, 1.4, -1.6)), Vector3(0.5, 0.16, 0.05), Color(0.2, 0.55, 0.25))
	b.quader(tp(Vector3(1.5, 1.4, -1.6)), Vector3(0.16, 0.5, 0.05), Color(0.2, 0.55, 0.25))
	for k in 3:
		var w := TAU * k / 3.0
		b.glied(Vector3(-1.4 + cos(w) * 0.4, 0, -1.3 + sin(w) * 0.4), Vector3(-1.4, 1.15, -1.3), 0.03, 0.03, HOLZ_D, 4)
	b.zyl(tp(Vector3(-1.4, 0.3, -1.3)), 0.17, 0.27, 0.28, 8, Color(0.16, 0.16, 0.18), 0.0, 0.5, true, Color(0.35, 0.75, 0.4))
	b.kristall(tp(Vector3(-1.4, 0.02, -1.3)), 0.16, 0.08, 0.25, 5, Color(1.0, 0.5, 0.15), 4.0)
	for k in 4:
		fass(b, tp(Vector3(1.75, 0, -0.5 + k * 0.5), 0.0, 0.55), Color(0.55, 0.42, 0.28)) if k % 2 == 0 else b.kugel(tf(tp(Vector3(1.75, 0, -0.5 + k * 0.5)), Vector3(0, 0.18, 0), Vector3(0.25, 0.22, 0.22)), Color(0.3, 0.55, 0.25), 3, 6)

static func werkstatt(b: Bau) -> void:
	var t := tp(Vector3(-0.35, 0, 0.35))
	blockwaende(b, t, 1.55, 1.2, 1.9, 3.0)
	schindeln(b, t, 1.95, 1.6, 1.85, 3.1, Color(0.5, 0.3, 0.17))
	# grosses Zahnrad als Zeichen, Werkbank, Rad
	var m := Vector3(-0.35, 2.35, -1.0)
	for k in 10:
		var w := TAU * k / 10.0
		b.quader(tf(Transform3D.IDENTITY, m + Vector3(cos(w) * 0.4, sin(w) * 0.4, 0), Vector3.ONE, Basis(Vector3.BACK, w)), Vector3(0.17, 0.13, 0.1), Color(0.75, 0.58, 0.25), 0.0, 0.7)
	b.zyl(tf(Transform3D.IDENTITY, m + Vector3(0, 0, 0.05), Vector3.ONE, Basis(Vector3.RIGHT, -PI / 2)), 0.37, 0.37, 0.1, 12, Color(0.75, 0.58, 0.25), 0.0, 0.7)
	b.zyl(tf(Transform3D.IDENTITY, m + Vector3(0, 0, -0.04), Vector3.ONE, Basis(Vector3.RIGHT, -PI / 2)), 0.14, 0.14, 0.03, 8, Color(0.25, 0.18, 0.1))
	b.quader(tp(Vector3(1.8, 0.75, -0.6)), Vector3(0.7, 0.1, 1.5), BRETT)
	for sx in [1.52, 2.08]:
		for sz in [-1.25, 0.05]:
			b.glied(Vector3(sx, 0, sz), Vector3(sx, 0.72, sz), 0.05, 0.05, HOLZ_D, 4)
	b.quader(tp(Vector3(1.8, 0.88, -0.9), 0.4), Vector3(0.12, 0.14, 0.4), EISEN, 0.0, 0.6)
	b.quader(tp(Vector3(1.75, 0.84, -0.3), 1.0), Vector3(0.1, 0.06, 0.5), HOLZ_H)
	for k in 8:
		var w := TAU * k / 8.0
		b.glied(Vector3(1.75, 0.55, 1.2), Vector3(1.75, 0.55 + cos(w) * 0.5, 1.2 + sin(w) * 0.5), 0.03, 0.03, HOLZ_H, 3)
		b.glied(Vector3(1.75, 0.55 + cos(w) * 0.5, 1.2 + sin(w) * 0.5), Vector3(1.75, 0.55 + cos(w + TAU / 8) * 0.5, 1.2 + sin(w + TAU / 8) * 0.5), 0.06, 0.06, HOLZ_D, 4)

static func blockhaus_geb(b: Bau) -> void:
	var t := Transform3D.IDENTITY
	blockwaende(b, t, 2.1, 1.6, 2.2, 3.6)
	schindeln(b, t, 2.6, 2.1, 2.1, 3.75, Color(0.46, 0.26, 0.17))
	for l in 9:
		b.quader(tp(Vector3(1.35, 0.25 + l * 0.46, 1.75), 0.04 * (l % 2)), Vector3(0.7, 0.46, 0.6), STEIN.darkened(0.06 * (l % 3)))
	for k in 3:
		b.quader(tp(Vector3(0, 0.08 + k * 0.0, -2.05 - 0.0 * k)), Vector3(1.3, 0.14, 0.55), HOLZ_D)
	fass(b, tp(Vector3(-1.9, 0, -2.0)))
	stamm_stapel(b, tp(Vector3(2.55, 0, 0.0), 0.0, 0.55), 2)

static func steinmauer(b: Bau) -> void:
	var r := RandomNumberGenerator.new(); r.seed = 21
	for l in 5:
		var x := -2.0 - 0.3 * (l % 2)
		while x < 2.0:
			var br := r.randf_range(0.5, 0.85)
			var x0 := maxf(x, -2.0); var x1 := minf(x + br, 2.0)
			if x1 - x0 > 0.12:
				b.quader(tp(Vector3((x0 + x1) * 0.5, -0.05 + l * 0.42, r.randf_range(-0.03, 0.03))), Vector3(x1 - x0 - 0.03, 0.4, 0.74 - l * 0.04), STEIN.darkened(r.randf() * 0.2))
			x += br
	for k in 4:
		b.quader(tp(Vector3(-1.5 + k, 2.12, -0.12)), Vector3(0.55, 0.5, 0.34), STEIN.lightened(0.03 * k))

static func laternenpfahl(b: Bau, an: bool) -> void:
	b.zyl(tp(Vector3(0, 0, 0)), 0.22, 0.16, 0.25, 6, STEIN)
	b.glied(Vector3(0, 0.2, 0), Vector3(0, 2.4, 0), 0.08, 0.06, HOLZ_D, 5)
	b.glied(Vector3(0, 2.3, 0), Vector3(0.55, 2.35, 0), 0.05, 0.05, HOLZ_D, 4)
	b.glied(Vector3(0, 1.85, 0), Vector3(0.35, 2.3, 0), 0.035, 0.035, HOLZ_D, 4)
	b.zyl(tp(Vector3(0.5, 2.18, 0)), 0.17, 0.02, 0.17, 6, EISEN)
	b.zyl(tp(Vector3(0.5, 1.86, 0)), 0.11, 0.14, 0.32, 6, Color(1.0, 0.78, 0.38), 6.0 if an else 0.7)
	b.zyl(tp(Vector3(0.5, 1.8, 0)), 0.15, 0.15, 0.07, 6, EISEN)

static func balliste(b: Bau) -> void:
	# Steinsockel, darauf grosse Armbrust, Blick nach -Z
	for l in 3:
		for k in 9:
			var w := TAU * (k + 0.5 * (l % 2)) / 9.0
			b.quader(tf(Transform3D.IDENTITY, Vector3(cos(w) * (1.3 - l * 0.06), 0.18 + l * 0.36, sin(w) * (1.3 - l * 0.06)), Vector3.ONE, Basis(Vector3.UP, -w)), Vector3(0.42, 0.35, 0.86), STEIN.darkened(0.05 * ((k + l) % 4)))
	b.zyl(tp(Vector3(0, 0.98, 0)), 1.35, 1.35, 0.1, 10, BRETT.darkened(0.15))
	b.zyl(tp(Vector3(0, 1.05, 0)), 0.3, 0.22, 0.5, 7, HOLZ_D)
	b.quader(tp(Vector3(0, 1.68, -0.1)), Vector3(0.36, 0.24, 2.5), HOLZ_H)
	b.quader(tp(Vector3(0, 1.83, -0.1)), Vector3(0.12, 0.07, 2.4), HOLZ_D)
	for s in [-1.0, 1.0]:
		var a := Vector3(s * 0.18, 1.72, -1.0); var e := Vector3(s * 0.85, 1.76, -1.0); var i := Vector3(s * 1.35, 1.8, -0.6)
		b.glied(a, e, 0.1, 0.08, HOLZ_D, 5); b.glied(e, i, 0.08, 0.04, HOLZ_D, 5)
		b.glied(i, Vector3(0, 1.86, 0.35), 0.018, 0.018, Color(0.9, 0.86, 0.72), 3)
		b.quader(tp(Vector3(s * 0.25, 1.73, -1.0)), Vector3(0.12, 0.3, 0.3), EISEN, 0.0, 0.6)
	b.glied(Vector3(0, 1.92, 0.35), Vector3(0, 1.92, -1.55), 0.04, 0.04, BRETT, 4)
	b.zyl(tf(Transform3D.IDENTITY, Vector3(0, 1.92, -1.5), Vector3.ONE, Basis(Vector3.RIGHT, -PI / 2)), 0.11, 0.0, 0.35, 4, EISEN.lightened(0.2), 0.0, 0.8)
	for k in 3:
		b.glied(Vector3(-0.85, 1.05, 0.2 + k * 0.14), Vector3(-0.85, 1.1 + k * 0.05, 1.1), 0.035, 0.035, BRETT, 4)

# Bruecke ueber die Schlucht: laenge entlang -Z (Anfang bei +laenge/2 auf Hoehe y0, Ende bei -laenge/2 auf Hoehe y1), tief = Flussboden (relativ)
# anteil 0..1: so viel ist gebaut (Pfeiler, Balken, Belag, Gelaender)
static func bruecke(b: Bau, laenge: float, y0: float, y1: float, tief: float, anteil: float) -> void:
	var z0 := laenge * 0.5; var z1 := -laenge * 0.5
	for k in 2:
		if anteil <= 0.15 + 0.15 * k: continue
		var z := lerpf(z0, z1, 0.33 + 0.34 * k); var y := lerpf(y0, y1, 0.33 + 0.34 * k)
		for s in [-1.0, 1.0]:
			b.glied(Vector3(s * 1.1, tief, z), Vector3(s * 1.1, y, z), 0.22, 0.2, HOLZ_D, 5)
		b.glied(Vector3(-1.4, y - 0.3, z), Vector3(1.4, y - 0.3, z), 0.18, 0.18, HOLZ_D, 5)
		b.glied(Vector3(-1.1, tief + 0.8, z), Vector3(1.1, y - 0.6, z), 0.09, 0.09, HOLZ_D, 4)
	var balken := clampf((anteil - 0.3) / 0.3, 0.0, 1.0)
	if balken > 0.0:
		for s in [-1.0, 1.0]:
			var a := Vector3(s * 0.9, y0 - 0.15, z0); var e := Vector3(s * 0.9, y1 - 0.15, z1)
			b.glied(a, a.lerp(e, balken), 0.16, 0.16, HOLZ_H.darkened(0.15), 5)
	var belag := clampf((anteil - 0.5) / 0.45, 0.0, 1.0)
	var n := 24
	for k in n:
		var tt := (k + 0.5) / n
		if tt > belag: break
		b.quader(tp(Vector3(0, lerpf(y0, y1, tt), lerpf(z0, z1, tt))), Vector3(2.4, 0.1, laenge / n * 0.92), HOLZ_H.darkened(0.08 * (k % 3)))
	if anteil >= 1.0:
		for s in [-1.0, 1.0]:
			for k in 6:
				var tt := k / 5.0
				var p := Vector3(s * 1.15, lerpf(y0, y1, tt), lerpf(z0, z1, tt))
				b.glied(p, p + Vector3(0, 1.0, 0), 0.06, 0.05, HOLZ_D, 4)
			b.glied(Vector3(s * 1.15, y0 + 0.95, z0), Vector3(s * 1.15, y1 + 0.95, z1), 0.035, 0.035, Color(0.75, 0.62, 0.4), 4)

# ---------------- Natur und Fundorte
static func baum(b: Bau, form: int, blatt: Color) -> void:
	# Grenze seit ARK-78 125 000 Dreiecke: Krone aus mehreren Ballen bzw. Astlagen statt einer einzigen Kugel (Nico TP1: polieren)
	var stamm := Color(0.36, 0.24, 0.15)
	if form == 1:
		b.zyl(Transform3D.IDENTITY, 0.2, 0.1, 1.5, 5, stamm, 0.0, 0.0, false)
		for k in 5:
			var r := 1.35 - k * 0.24
			b.zyl(tf(Transform3D.IDENTITY, Vector3(0.05 * sin(k * 2.0), 0.85 + k * 0.62, 0.05 * cos(k * 3.0)), Vector3.ONE, Basis(Vector3.UP, k * 0.5)), r, r * 0.18, 0.95, 7, blatt.darkened(0.16 - k * 0.05) if k < 3 else blatt.lightened((k - 2) * 0.05), 0.0, 0.0, false)
		return
	b.glied(Vector3.ZERO, Vector3(0.05, 1.5, 0), 0.2, 0.14, stamm, 5)
	b.glied(Vector3(0.03, 1.0, 0), Vector3(0.65, 1.95, 0.2), 0.09, 0.05, stamm, 3)
	b.glied(Vector3(0.03, 1.15, 0), Vector3(-0.5, 2.0, -0.3), 0.08, 0.05, stamm, 3)
	for q in [[0.05, 2.75, 0.0, 0.95, 0.06], [0.7, 2.3, 0.25, 0.72, -0.06], [-0.6, 2.35, -0.35, 0.75, 0.0], [-0.15, 2.2, 0.65, 0.68, -0.09], [0.3, 2.35, -0.65, 0.66, 0.03]]:
		b.kugel(tf(Transform3D.IDENTITY, Vector3(q[0], q[1], q[2]), Vector3(q[3], q[3] * 0.82, q[3]), Basis(Vector3.UP, q[0] * 5.0)), blatt.lightened(q[4]) if q[4] >= 0.0 else blatt.darkened(-q[4]), 3, 6)

static func stumpf(b: Bau) -> void:
	b.zyl(Transform3D.IDENTITY, 0.24, 0.2, 0.45, 6, Color(0.36, 0.24, 0.15), 0.0, 0.0, true, Color(0.75, 0.6, 0.42))

static func busch(b: Bau, beeren: bool) -> void:
	var g := Color(0.22, 0.42, 0.14)
	b.kugel(tf(Transform3D.IDENTITY, Vector3(0, 0.45, 0), Vector3(0.8, 0.55, 0.75)), g, 2, 6)
	b.kugel(tf(Transform3D.IDENTITY, Vector3(0.45, 0.35, 0.2), Vector3(0.5, 0.4, 0.5)), g.lightened(0.1), 2, 5)
	if beeren:
		for k in 6:
			var w := TAU * k / 6.0
			b.kugel(tf(Transform3D.IDENTITY, Vector3(cos(w) * 0.62, 0.55 + 0.15 * sin(k * 2.0), sin(w) * 0.55), Vector3.ONE * 0.09), Color(0.75, 0.1, 0.28), 2, 3, 0.4)

static func fels(b: Bau, gross: float, farbe := Color(0.5, 0.5, 0.47)) -> void:
	var r := RandomNumberGenerator.new(); r.seed = int(gross * 100)
	Figuren.fels(b, tp(Vector3.ZERO, 0.0, gross), farbe, r)

static func ader(b: Bau) -> void:
	# Lichtkristall-Ader: Felsbrocken mit hellblauen Kristallen
	fels(b, 1.4, Color(0.42, 0.42, 0.45))
	for k in 5:
		var w := TAU * k / 5.0 + 0.3
		b.kristall(tf(Transform3D.IDENTITY, Vector3(cos(w) * 0.9, 0.5 + 0.2 * (k % 2), sin(w) * 0.9), Vector3.ONE * (0.7 + 0.15 * (k % 3)), Basis(Vector3(cos(w), 0.0, sin(w)).cross(Vector3.UP).normalized(), 0.35)), 0.2, 0.5, 0.35, 5, Color(0.7, 0.9, 1.0), 2.5, 1.0)

static func ahnenstein(b: Bau, besetzt: bool) -> void:
	# alter Stein der Ahnen: hoher, schmaler Stein mit Runenband (leuchtet gruen, wenn besetzt)
	b.zyl(Transform3D.IDENTITY, 1.1, 0.9, 0.3, 7, Color(0.4, 0.4, 0.37))
	b.kristall(tp(Vector3(0, 0.3, 0), 0.3), 0.45, 2.6, 0.5, 4, Color(0.48, 0.47, 0.42), 0.0, 0.2)
	for i in 4:
		b.quader(tf(Transform3D.IDENTITY, Vector3(0, 0.9 + i * 0.5, 0.0), Vector3.ONE, Basis(Vector3.UP, 0.3 + i * 0.4)), Vector3(0.7, 0.06, 0.7), WILDS_GRUEN if besetzt else WILDS_GRUEN.darkened(0.7), 4.0 if besetzt else 0.4)

static func runenstein(b: Bau, gelesen: bool) -> void:
	# Fund: umgestuerzte Platte mit Bruecken-Ritzung
	b.quader(tp(Vector3(0, 0.25, 0), 0.2), Vector3(1.8, 0.5, 1.1), Color(0.5, 0.49, 0.45))
	b.quader(tp(Vector3(0, 0.51, 0), 0.2), Vector3(1.3, 0.03, 0.12), WILDS_GRUEN if not gelesen else Color(0.6, 0.6, 0.55), 3.0 if not gelesen else 0.0)
	for s in [-1.0, 1.0]:
		b.quader(tp(Vector3(s * 0.5, 0.51, 0.25), 0.2), Vector3(0.08, 0.03, 0.4), WILDS_GRUEN if not gelesen else Color(0.6, 0.6, 0.55), 3.0 if not gelesen else 0.0)

static func obelisk_wurzeln(b: Bau, wach: bool) -> void:
	var r := RandomNumberGenerator.new(); r.seed = 88
	# Erdhuegel flach UNTER der Steinplattform (Weisung AE-33 Fund 3: vorher ragte ein runder Fels 2,8 m hoch ueber die Plattform und
	# verdeckte sie; der Kristall schwebte 5,8 m darueber und sah aus wie neben dem Bau)
	Figuren.fels(b, Figuren.tf(Transform3D.IDENTITY, Vector3(0, -0.6, 0), Vector3(3.2, 1.0, 3.2)), Color(0.42, 0.44, 0.38), r)
	for k in 7:
		var w := TAU * k / 7.0
		b.glied(Vector3(cos(w) * 1.6, 0.6, sin(w) * 1.6), Vector3(cos(w) * 4.2, -0.2, sin(w) * 4.2), 0.25, 0.08, Color(0.34, 0.24, 0.15), 5)
	# schlafend ruht der Kristall in seinem Sockel, erwacht hebt er sich ueber den Lichtschein (vorher 1,6 / 4,2 m)
	Figuren.obelisk(b, tp(Vector3(0, 0.6, 0)), WILDS_GRUEN if wach else WILDS_GRUEN.darkened(0.75), 1.4 if wach else 0.6)

# ---------------- Menschen und Zubehoer
# Grundfigur fuer die Draufsicht (sparsam, etwa 110 Dreiecke): Jacke mit Alpha 0.5 (Shader setzt die Farbe je Figur);
# Beine (unter y = 0.85) schwingen im Shader. Gleiche Masse wie Figuren.mensch von Teil B.
static func mensch(b: Bau) -> void:
	var hose := Color(0.3, 0.28, 0.25)
	for s in [-1.0, 1.0]:
		b.quader(tp(Vector3(0.1 * s, 0.45, 0)), Vector3(0.14, 0.85, 0.15), hose)
		b.quader(tp(Vector3(0.11 * s, 0.04, -0.05)), Vector3(0.13, 0.08, 0.26), Color(0.25, 0.17, 0.1))
	# Rumpf mit Guertel und Schultern, Arme mit Ellbogen und Haenden, Kopf mit Nase (Grenze 125 000: feiner als TP1)
	var haut := Color(0.86, 0.68, 0.55)
	b.zyl(tf(Transform3D.IDENTITY, Vector3(0, 0.86, 0), Vector3(1.0, 1.0, 0.78)), 0.22, 0.27, 0.46, 7, JACKE)
	b.zyl(tf(Transform3D.IDENTITY, Vector3(0, 1.32, 0), Vector3(1.0, 1.0, 0.78)), 0.27, 0.12, 0.15, 7, JACKE)
	b.zyl(tf(Transform3D.IDENTITY, Vector3(0, 0.88, 0), Vector3(1.0, 1.0, 0.8)), 0.235, 0.235, 0.07, 7, Color(0.25, 0.17, 0.1), 0.0, 0.0, false)
	for s in [-1.0, 1.0]:
		b.glied(Vector3(0.26 * s, 1.36, 0), Vector3(0.34 * s, 1.1, 0.02), 0.075, 0.062, JACKE, 5)
		b.glied(Vector3(0.34 * s, 1.12, 0.02), Vector3(0.31 * s, 0.93, -0.14), 0.062, 0.05, JACKE, 5)
		b.quader(tp(Vector3(0.305 * s, 0.9, -0.17)), Vector3(0.08, 0.09, 0.1), haut)
	b.zyl(tp(Vector3(0, 1.44, 0)), 0.065, 0.065, 0.08, 5, haut, 0.0, 0.0, false)
	b.kugel(tf(Transform3D.IDENTITY, Vector3(0, 1.63, 0), Vector3(0.145, 0.17, 0.155)), haut, 4, 7)
	b.quader(tp(Vector3(0, 1.62, -0.16)), Vector3(0.035, 0.05, 0.05), haut.darkened(0.08))
	b.kugel(tf(Transform3D.IDENTITY, Vector3(0, 1.7, 0.035), Vector3(0.165, 0.12, 0.165)), Color(0.28, 0.19, 0.11), 3, 7)
	b.quader(tp(Vector3(0, 1.15, 0.27)), Vector3(0.34, 0.45, 0.2), Color(0.42, 0.3, 0.18))
	b.glied(Vector3(-0.19, 1.43, 0.3), Vector3(0.19, 1.43, 0.3), 0.07, 0.07, Color(0.3, 0.45, 0.35), 4)

# Zubehoer, je Teil eine Nummer (Alpha = (nr + 1) / 32), der Shader zeigt nur die Teile, deren Bit gesetzt ist
const ZUBEHOER := ["axt", "brett", "stein", "korb", "kristall", "speer", "armbrust", "laterne"]
static func zubehoer(b: Bau, nr: int) -> void:
	var a := (nr + 1) / 32.0
	var t := Transform3D.IDENTITY
	match ZUBEHOER[nr]:
		"axt":
			b.glied(Vector3(-0.32, 0.95, -0.1), Vector3(-0.32, 1.75, -0.35), 0.03, 0.03, Color(0.45, 0.3, 0.15, a), 4)
			b.quader(tp(Vector3(-0.32, 1.75, -0.42)), Vector3(0.08, 0.14, 0.26), Color(0.55, 0.55, 0.6, a), 0.0, 0.6)
		"brett":
			# ein Stamm auf der Schulter (vorher zwei 2,2 m lange Bohlen ueber dem Kopf, sie ragten durch die Nachbarn)
			b.glied(Vector3(0.24, 1.52, -0.72), Vector3(0.24, 1.55, 0.72), 0.1, 0.09, Color(0.42, 0.29, 0.18, a), 6)
			b.glied(Vector3(0.24, 1.52, -0.735), Vector3(0.24, 1.55, 0.735), 0.075, 0.065, Color(0.78, 0.62, 0.4, a), 5)
		"stein":
			b.quader(tp(Vector3(0.0, 1.95, -0.05), 0.3), Vector3(0.45, 0.35, 0.4), Color(0.66, 0.64, 0.6, a))
		"korb":
			b.zyl(tp(Vector3(0.0, 0.95, -0.38)), 0.22, 0.28, 0.32, 6, Color(0.6, 0.45, 0.25, a))
			b.kugel(tf(t, Vector3(0.0, 1.27, -0.38), Vector3(0.24, 0.09, 0.24)), Color(0.55, 0.12, 0.25, a), 2, 5)
		"kristall":
			b.kristall(tp(Vector3(0.0, 1.0, -0.4)), 0.14, 0.3, 0.2, 5, Color(0.7, 0.9, 1.0, a), 3.0, 1.0)
		"speer":
			b.glied(Vector3(0.36, 0.0, -0.2), Vector3(0.36, 2.4, -0.4), 0.025, 0.025, Color(HOLZ_D, a), 4)
			b.kristall(tp(Vector3(0.36, 2.4, -0.4)), 0.05, 0.05, 0.25, 4, Color(0.8, 0.8, 0.85, a), 0.0, 0.8)
		"armbrust":
			# in beiden Haenden vor dem Bauch (vorher ein T in Kopfhoehe, sah aus wie eine Hacke)
			b.quader(tp(Vector3(0.0, 1.02, -0.42)), Vector3(0.08, 0.09, 0.62), Color(HOLZ_D, a))
			for s in [-1.0, 1.0]:
				b.glied(Vector3(0, 1.05, -0.68), Vector3(0.32 * s, 1.05, -0.54), 0.03, 0.02, Color(0.55, 0.55, 0.6, a), 4)
				b.glied(Vector3(0.32 * s, 1.05, -0.54), Vector3(0, 1.07, -0.36), 0.01, 0.01, Color(0.85, 0.8, 0.7, a), 3)
		"laterne":
			b.glied(Vector3(0.34, 0.9, -0.05), Vector3(0.34, 2.3, -0.2), 0.025, 0.025, Color(HOLZ_D, a), 4)
			b.zyl(tp(Vector3(0.34, 2.0, -0.2)), 0.12, 0.12, 0.25, 6, Color(1.0, 0.85, 0.5, a), 6.0)

# Hut fuer Helden und Wachen (Eisenhut): grau, der Shader faerbt ihn je Figur (Helligkeit bleibt)
static func hut(b: Bau) -> void:
	b.zyl(tp(Vector3(0, 1.73, 0.02)), 0.29, 0.27, 0.04, 7, Color(0.75, 0.75, 0.75))
	b.zyl(tp(Vector3(0, 1.76, 0.02)), 0.16, 0.12, 0.17, 6, Color(0.92, 0.92, 0.92))
