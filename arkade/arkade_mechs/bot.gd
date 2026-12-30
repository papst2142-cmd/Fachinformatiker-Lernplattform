# Probespieler: spielt mit denselben Eingaben wie ein Mensch (Blick drehen, laufen, ausweichen, schiessen).
# koennen 0..1: schlechte Spieler reagieren spaet und zielen daneben.
extends RefCounted
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Daten = preload("res://arkade/arkade_mechs/daten.gd")
const Kampf = preload("res://arkade/arkade_mechs/kampf.gd")
var k: Kampf
var gut := 1.0
var uhr := 0.0
var seite := 1.0; var seite_t := 2.0
var stoss_sperre := 0.0
var kuehlt := false
static var kreise := true      # aus nur fuer die Gegenprobe
func _init(kampf: Kampf, koennen := 1.0) -> void: k = kampf; gut = koennen
func eingabe(dt: float) -> Dictionary:
	uhr += dt; seite_t -= dt; stoss_sperre -= dt
	var s := k.spieler; var g := k.gegner; var hin := g.global_position - s.global_position; hin.y = 0; var ab := hin.length(); var ri := hin.normalized(); var quer := ri.cross(Vector3.UP)
	var zone := "rumpf"
	if g.hat_schild() >= 0 and g.anteil("arm%d" % g.hat_schild()) > 0.0 and gut > 0.4 and g.anteil("rumpf") > 0.3: zone = "arm%d" % g.hat_schild()
	var z := k._zonenmitte(g, zone) + g.v * (k.cam.global_position.distance_to(g.global_position) / 150.0) * gut + Vector3(sin(uhr * 2.3), cos(uhr * 1.7) * 0.7, 0) * 2.6 * (1.0 - gut)
	var K := k._kamlage(); var l := (z - K.origin).normalized(); var sg := atan2(-l.x, -l.z); var sn := asin(clampf(l.y, -1, 1))
	var e := {gier = clampf(angle_difference(k.gier, sg), -5.0 * dt, 5.0 * dt), nick = clampf(sn - k.nick, -3.0 * dt, 3.0 * dt), lauf = Vector3.ZERO}
	if seite_t < 0.0: seite = -seite; seite_t = 2.0 + fposmod(uhr * 0.7, 2.0)
	var nah: bool = s.bau.arm0 == "spritze" or s.bau.arm1 == "spritze"
	var schwert: bool = "klinge" in [Daten.wie("arm0", s.bau.arm0), Daten.wie("arm1", s.bau.arm1)]
	var li := quer * seite * 0.7 + ri * clampf((ab - (5.5 if schwert else (14.0 if nah else 18.0))) / 5.0, -1.0, 1.0) * 0.8
	var p := s.global_position
	if Vector2(p.x, p.z).length() > 27.0: li += -p.normalized() * 1.2
	# Bahnen: raus, sobald man sie erkannt hat
	for b in k.bahnen:
		if b.nach > 0.0 or b.t < lerpf(0.95, 0.25, gut) * b.dauer: continue
		var n := Kampf.neben_bahn(b, p)
		if n < 0.6:
			var q: Vector3 = (b.ri as Vector3).cross(Vector3.UP); var x := (p - (b.a as Vector3)).dot(q); var weg := q * (1.0 if x >= 0.0 else -1.0)
			if Vector2((p + weg * 5.0).x, (p + weg * 5.0).z).length() > 31.0: weg = -weg
			for c in k.bahnen:
				if c != b and Kampf.auf_bahn(c, p + weg * (0.8 - n)): weg = -weg
			li = weg
			if stoss_sperre <= 0.0 and b.dauer - b.t < 0.75: e.stoss = true; stoss_sperre = 0.4
	# Roter Kreis eines Einschlags: hinauslaufen wie ein Mensch, sobald er ihn erkannt hat (vorher blieb der Probespieler darin stehen, MX-W23)
	for c in k.geschosse if kreise else []:
		if c.von == s or not c.get("ring", false) or c.t < lerpf(0.95, 0.25, gut) * c.d: continue
		var w := p - (c.z as Vector3); w.y = 0.0
		if w.length() < c.r + 1.5 * s.gr:
			li = w.normalized() if w.length() > 0.5 else quer * seite
			if Vector2((p + li * 5.0).x, (p + li * 5.0).z).length() > 31.0: li = quer * seite
			if stoss_sperre <= 0.0: e.stoss = true; stoss_sperre = 0.4
	e.lauf = li.limit_length(1.0)
	var heiss := s.hitze > lerpf(97.0, 80.0, gut)
	if heiss: kuehlt = true
	if s.hitze < 45.0: kuehlt = false
	heiss = kuehlt
	e.feuer = k.ziel_gegner and not heiss; e.feuer2 = k.ziel_gegner and not heiss
	if s.waffe.has("schulter0") and s.waffe.has("schulter1") and s.waffe["schulter%d" % s.schulterwahl].mun == 0: e.wechsel = true
	e.einheit = s.einheit >= 100.0
	return e
