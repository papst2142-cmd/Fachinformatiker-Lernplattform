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
	b.viereck(a, c, c2, a2, f, 0.0, 0.0, m)
	b.viereck(bb, c, c2, b2, f.darkened(0.12), 0.0, 0.0, m)
	b.dreieck(a2, b2, c2, f.darkened(0.05), 0.0, 0.0, m)
	b.dreieck(a, bb, c, Color(0.22, 0.17, 0.12), 0.0, 0.0, m)
	b.glied(c + Vector3(0, -0.1, 0), c2 + Vector3(0, -0.1, 0), 0.05, 0.05, HOLZ_D, 4)
	# Weisung AE-44 Fund 3: eine Dachseite allein war eine glatte Flaeche ohne jede Form (von hinten bei Tag wie bei Nacht ein flacher
	# Kasten). Jetzt Bahnen wie bei echtem Zeltstoff: dunkle Naehte quer und laengs, ein dunkler Saum am Boden, Firststange mit
	# Stangen an beiden Giebeln und gespannte Schnuere mit Heringen. So bleibt die Form auch im Dunkeln an den Kanten erkennbar.
	var naht := f.darkened(0.38)
	for seite in [[a, c, c2, a2], [bb, c, c2, b2]]:
		var u0: Vector3 = seite[0]; var o0: Vector3 = seite[1]; var o1: Vector3 = seite[2]; var u1: Vector3 = seite[3]
		var n := (o0 - u0).cross(u1 - u0).normalized()
		if n.dot(u0 - m) < 0.0:
			n = -n
		var aus := n * 0.025
		# Saum unten
		b.viereck(u0 + aus, u0.lerp(o0, 0.09) + aus, u1.lerp(o1, 0.09) + aus, u1 + aus, naht, 0.0, 0.0, m)
		# Laengsnaht in halber Hoehe
		b.viereck(u0.lerp(o0, 0.52) + aus, u0.lerp(o0, 0.57) + aus, u1.lerp(o1, 0.57) + aus, u1.lerp(o1, 0.52) + aus, naht, 0.0, 0.0, m)
		# zwei Quernaehte (drei Bahnen)
		for k in [0.33, 0.67]:
			var q0 := u0.lerp(u1, k - 0.02); var q1 := u0.lerp(u1, k + 0.02)
			var r0 := o0.lerp(o1, k - 0.02); var r1 := o0.lerp(o1, k + 0.02)
			b.viereck(q0 + aus, r0 + aus, r1 + aus, q1 + aus, naht, 0.0, 0.0, m)
	# Stangen an den Giebeln, Schnuere mit Heringen vorn und hinten
	for g in [[c, t * Vector3(0, 0, 1.5), t * Vector3(0, 0, 2.6)], [c2, t * Vector3(0, 0, -1.5), t * Vector3(0, 0, -2.6)]]:
		var spitze: Vector3 = g[0]; var fuss: Vector3 = g[1]; var hering: Vector3 = g[2]
		b.glied(fuss, spitze + (spitze - fuss).normalized() * 0.25, 0.05, 0.04, HOLZ_D, 4)
		b.glied(spitze, hering, 0.015, 0.015, Color(0.85, 0.82, 0.7), 3)
		b.glied(hering, hering + Vector3(0, 0.18, 0), 0.04, 0.03, HOLZ_D, 3)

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
		b.viereck(t * Vector3(-2.9, 2.4, s * 2.5), t * Vector3(2.9, 2.4, s * 2.5), t * Vector3(2.9, 4.0, 0), t * Vector3(-2.9, 4.0, 0), dach.darkened(0.1 if s > 0 else 0.0), 0.0, 0.0, m)
		b.dreieck(t * Vector3(s * 2.4, 2.4, -2.2), t * Vector3(s * 2.4, 2.4, 2.2), t * Vector3(s * 2.4, 3.8, 0), HOLZ_H, 0.0, 0.0, m)
	b.quader(tf(t, Vector3(0, 0.9, 2.15), Vector3.ONE), Vector3(1.0, 1.7, 0.12), Color(0.25, 0.17, 0.1))
	for s in [-1.0, 1.0]:
		b.quader(tf(t, Vector3(s * 1.5, 1.3, 2.17), Vector3.ONE), Vector3(0.6, 0.5, 0.06), Color(1.0, 0.78, 0.4), 2.5)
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
	var t := Transform3D.IDENTITY
	b.quader(tf(t, Vector3(0, 1.0, 0), Vector3.ONE), Vector3(2.6, 2.0, 2.2), HOLZ_H.darkened(0.1))
	var m := Vector3(0, 2.0, 0)
	for s in [-1.0, 1.0]:
		b.viereck(Vector3(-1.5, 1.9, s * 1.4), Vector3(1.5, 1.9, s * 1.4), Vector3(1.5, 3.0, 0), Vector3(-1.5, 3.0, 0), Color(0.4, 0.3, 0.2), 0.0, 0.0, m)
		b.dreieck(Vector3(s * 1.3, 2.0, -1.1), Vector3(s * 1.3, 2.0, 1.1), Vector3(s * 1.3, 2.95, 0), HOLZ_H, 0.0, 0.0, m)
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
	# sparsam (RTS-Abstand): Stamm 5 Seiten, Krone ein Kegel bzw. eine Kugel
	var stamm := Color(0.36, 0.24, 0.15)
	b.zyl(Transform3D.IDENTITY, 0.2, 0.13, 1.9, 4, stamm, 0.0, 0.0, false)
	if form == 1:
		b.zyl(tp(Vector3(0, 1.1, 0)), 1.35, 0.0, 2.2, 6, blatt.darkened(0.08), 0.0, 0.0, false)
		b.zyl(tp(Vector3(0, 2.4, 0)), 0.95, 0.0, 1.7, 6, blatt.lightened(0.05), 0.0, 0.0, false)
		return
	b.kugel(tf(Transform3D.IDENTITY, Vector3(0.1, 2.5, 0.0), Vector3(1.25, 1.05, 1.25)), blatt, 3, 6)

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
	b.zyl(tp(Vector3(0, 0.82, 0)), 0.21, 0.25, 0.64, 5, JACKE)
	for s in [-1.0, 1.0]:
		b.glied(Vector3(0.28 * s, 1.38, 0), Vector3(0.33 * s, 0.95, -0.08), 0.065, 0.055, JACKE, 3)
	b.kugel(tf(Transform3D.IDENTITY, Vector3(0, 1.62, 0), Vector3(0.15, 0.17, 0.15)), Color(0.86, 0.68, 0.55), 2, 5)
	b.kugel(tf(Transform3D.IDENTITY, Vector3(0, 1.71, 0.03), Vector3(0.16, 0.1, 0.16)), Color(0.28, 0.19, 0.11), 2, 5)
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
			b.quader(tp(Vector3(0.3, 1.75, 0.0)), Vector3(0.3, 0.08, 2.2), Color(HOLZ_H.lightened(0.1), a))
			b.quader(tp(Vector3(0.3, 1.84, 0.0)), Vector3(0.28, 0.08, 2.0), Color(HOLZ_H, a))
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
			b.quader(tp(Vector3(0.0, 1.35, -0.45)), Vector3(0.08, 0.08, 0.6), Color(HOLZ_D, a))
			b.quader(tp(Vector3(0.0, 1.35, -0.7)), Vector3(0.7, 0.05, 0.06), Color(HOLZ_D, a))
		"laterne":
			b.glied(Vector3(0.34, 0.9, -0.05), Vector3(0.34, 2.3, -0.2), 0.025, 0.025, Color(HOLZ_D, a), 4)
			b.zyl(tp(Vector3(0.34, 2.0, -0.2)), 0.12, 0.12, 0.25, 6, Color(1.0, 0.85, 0.5, a), 6.0)

# Hut fuer Helden und Wachen (Eisenhut): grau, der Shader faerbt ihn je Figur (Helligkeit bleibt)
static func hut(b: Bau) -> void:
	b.zyl(tp(Vector3(0, 1.73, 0.02)), 0.29, 0.27, 0.04, 7, Color(0.75, 0.75, 0.75))
	b.zyl(tp(Vector3(0, 1.76, 0.02)), 0.16, 0.12, 0.17, 6, Color(0.92, 0.92, 0.92))
