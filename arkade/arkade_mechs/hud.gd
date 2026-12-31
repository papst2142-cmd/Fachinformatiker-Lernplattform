# Anzeige im Kampf. Alles gezeichnet, Mass 1920 x 1080, Ecken haengen am Bildrand.
extends Control
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Cockpit = preload("res://arkade/arkade_mechs/cockpit.gd")
const Daten = preload("res://arkade/arkade_mechs/daten.gd")
const Kampf = preload("res://arkade/arkade_mechs/kampf.gd")
const Mech = preload("res://arkade/arkade_mechs/mech.gd")
const Stil = preload("res://arkade/arkade_mechs/stil.gd")
const Flaeche = preload("res://arkade/arkade_mechs/flaeche.gd")
const Teilbild = preload("res://arkade/arkade_mechs/teilbild.gd")
var k: Kampf
var fl: Flaeche      # alle Formen in einem Netz, dann Bilder, dann Schrift (ARK-107: wenige Zeichenaufrufe)
var bilder := {}
var finger := false      # mit dem Finger gespielt: Tafeln machen den Sticks und Knoepfen Platz
var tafel := Stil.tafel(); var tafel_an := Stil.tafel(20, Color(0.14, 0.11, 0.07, 0.88), Stil.O, 3); var tafel_w := Stil.tafel(20)
func _init(kampf: Kampf) -> void:
	k = kampf; fl = Flaeche.new(self); mouse_filter = Control.MOUSE_FILTER_IGNORE; set_anchors_preset(Control.PRESET_FULL_RECT)
	for g in ["arm", "schulter"]:
		for n in Daten.TEILE[g]: if n != "" and not Daten.TEILE[g][n].get("bald", false): bilder[n] = Teilbild.bild("res://arkade/arkade_mechs/tex/teil_%s.png" % n)
# Knoepfe auf dem Bildschirm: [Aufgabe, Text, Mitte, Halbmesser, als Ereignis]; nur, was der Mech auch hat
func tasten() -> Array:
	var W := size.x; var H := size.y; var b: Dictionary = k.spieler.bau; var o := [["pause", "II", Vector2(W - 62, 66), 40.0, true], ["sicht", "Sicht", Vector2(W - 62, 168), 44.0, false]]
	o.append(["feuer", "Feuer", Vector2(W - 170, H - 190), 100.0, false]); o.append(["stoss", "Aus-\nweichen", Vector2(500, H - 130), 72.0, false]); o.append(["einheit", "%d\nEinheit" % roundi(k.spieler.einheit), _einheit_ort(), 74.0, false])
	if b.schulter0 != "" or b.schulter1 != "": o.append(["feuer2", "Schulter", Vector2(W - 150, H - 400), 80.0, false])
	if b.schulter0 != "" and b.schulter1 != "": o.append(["wechsel", "Wechsel", Vector2(W - 330, H - 440), 58.0, true])
	if k.spieler.hat_schild() >= 0: o.append(["schild", "Schild", Vector2(500, H - 300), 64.0, false])
	return o
func _einheit_ort() -> Vector2: return Vector2(size.x - 740, size.y - 110) if finger else Vector2(size.x - 116, size.y - 112)
func farbe(u: float) -> Color: return Color(0.35, 0.37, 0.40, 0.5) if u <= 0.0 else (Stil.R if u < 0.34 else (Stil.O if u < 0.67 else Stil.G))
func eck(r: Rect2, rad: float, f: Color) -> void: fl.flaeche(r, int(rad), f)
# Umriss des Mechs, spiegel = Gegner von vorn gesehen
func mech(m: Mech, o: Vector2, s: float, spiegel := false, schwach := "") -> void:
	var F := {}
	for z in ["rumpf", "arm0", "arm1", "schulter0", "schulter1", "unten"]:
		F[z] = farbe(m.anteil(z)) if m.zonen.has(z) else Color(0, 0, 0, 0)
		if m.ab.has(z): F[z] = Color(0.35, 0.37, 0.40, 0.35)
		if z == schwach and fmod(k.uhr, 0.6) < 0.3: F[z] = Color.WHITE
	var l := "0" if not spiegel else "1"; var r := "1" if not spiegel else "0"
	var K := func(a: float, b: float, w: float, h: float, q: float, f: Color) -> void: if f.a > 0.0: eck(Rect2(o + Vector2(a, b) * s, Vector2(w, h) * s), q * s, f)
	K.call(41, 10, 18, 14, 6, F.rumpf); K.call(27, 28, 46, 38, 9, F.rumpf); K.call(6, 30, 17, 24, 8, F["arm" + l]); K.call(8, 57, 13, 30, 6, F["arm" + l]); K.call(77, 30, 17, 24, 8, F["arm" + r]); K.call(79, 57, 13, 30, 6, F["arm" + r])
	K.call(17, 5, 17, 19, 5, F["schulter" + l]); K.call(66, 5, 17, 19, 5, F["schulter" + r])
	if m.bau.unten in ["ketten", "raeder"]:
		K.call(36, 70, 28, 14, 5, F.unten)
		if m.bau.unten == "ketten": K.call(18, 84, 26, 30, 12, F.unten); K.call(56, 84, 26, 30, 12, F.unten)
		else: K.call(20, 88, 24, 24, 12, F.unten); K.call(56, 88, 24, 24, 12, F.unten)
	elif m.bau.unten == "vierbein":
		for q in [[14, 78, 13, 38], [33, 74, 13, 46], [54, 74, 13, 46], [73, 78, 13, 38]]: K.call(q[0], q[1], q[2], q[3], 6, F.unten)
	elif m.bau.unten == "hover":
		K.call(36, 70, 28, 14, 5, F.unten)
		for q in [[12, 82, 22, 16], [66, 82, 22, 16], [28, 102, 18, 13], [54, 102, 18, 13]]: K.call(q[0], q[1], q[2], q[3], 7, F.unten)
	else: K.call(31, 70, 16, 24, 7, F.unten); K.call(29, 98, 18, 24, 7, F.unten); K.call(53, 70, 16, 24, 7, F.unten); K.call(53, 98, 18, 24, 7, F.unten)
func kreuz(o: Vector2, f: Color, h: float) -> void:
	for d in [[7.0, Color(0, 0, 0, 0.45)], [3.0, f]]:
		for i in 4: fl.bogen(o, 30, TAU * i / 4 + 0.35, TAU * (i + 1) / 4 - 0.35, 12, d[1], d[0] * 0.8)
		for v in [Vector2.UP, Vector2.DOWN, Vector2.LEFT, Vector2.RIGHT]: fl.linie(o + v * 38, o + v * 48, d[1], d[0] * 0.8)
	fl.kreis(o, 5.0, Color(0, 0, 0, 0.5)); fl.kreis(o, 3.2, f)
	if h > 0.0:
		var w := 14.0 + 6.0 * (1.0 - h)
		for v in [Vector2(1, 1), Vector2(-1, 1), Vector2(1, -1), Vector2(-1, -1)]: fl.linie(o + v * w, o + v * (w + 10), Color(1, 1, 1, h), 3.5)
	# Hitze als Bogen am Fadenkreuz: man muss nicht wegschauen
	var hz := k.spieler.hitze / 100.0; var hf := Stil.O if hz < 0.8 else Stil.R
	fl.bogen(o, 62, 0.65, -0.65, 24, Color(0, 0, 0, 0.35), 8); fl.bogen(o, 62, 0.65, 0.65 - 1.3 * hz, 24, hf, 6)
func klammer(r: Rect2, f: Color) -> void:
	var q := 30.0
	for d in [[7.0, Color(0, 0, 0, 0.4)], [3.5, f]]:
		for e in [[r.position, 1, 1], [r.position + Vector2(r.size.x, 0), -1, 1], [r.position + Vector2(0, r.size.y), 1, -1], [r.end, -1, -1]]:
			fl.linienzug(PackedVector2Array([e[0] + Vector2(q * e[1], 0), e[0] + Vector2(8 * e[1], 0), e[0] + Vector2(0, 8 * e[2]), e[0] + Vector2(0, q * e[2])]), d[1], d[0])
func schwach() -> String:
	if k.spieler.w.ziel < 2: return ""
	var b := ""; var bu := 0.8
	for z in k.gegner.zonen:
		if k.gegner.hat(z) and k.gegner.zonen[z][0] > 0.0 and k.gegner.anteil(z) < bu: bu = k.gegner.anteil(z); b = z
	return b
func _draw() -> void:
	if k == null or k.spieler == null: return
	var s := k.spieler; var g := k.gegner; var W := size.x; var H := size.y; var mitte := size * 0.5; var d := k.d; fl.anfang()
	if k.innen and s.hitze > 80.0: fl.rechteck(Rect2(Vector2.ZERO, size), Color(1.0, 0.2, 0.05, 0.05 + 0.03 * sin(k.uhr * 12.0)))
	if s.einheit_an > 0.0: _rand(Color(0.25, 0.65, 1.0, 0.35))
	elif s.getroffen > 0.0: _rand(Color(1.0, 0.15, 0.05, 1.4 * s.getroffen))
	if k.schaden_t > 0.0:
		var a := -k.schaden_ri - PI / 2; fl.bogen(mitte, 190, a - 0.28, a + 0.28, 20, Color(1.0, 0.25, 0.1, minf(1.0, k.schaden_t * 1.6)), 12)
	# Gegner im Bild einklammern
	if not g.tot:
		var r := Rect2(); var erst := true; var hinten := false
		for f in g.formen():
			for p in [f[1], f[2]]:
				if k.cam.is_position_behind(p): hinten = true; continue
				var q := k.cam.unproject_position(p); var rr: float = f[3] / maxf(k.cam.global_position.distance_to(p), 1.0) * H / (2.0 * tan(deg_to_rad(k.cam.fov * 0.5))); var e := Rect2(q - Vector2(rr, rr), Vector2(rr, rr) * 2.0)
				r = e if erst else r.merge(e); erst = false
		if not erst and not hinten and r.position.x < W and r.end.x > 0: klammer(r.grow(10), Stil.R)
		else: _pfeil(g)
		if k.innen and not hinten and not erst:
			var x := clampf(r.get_center().x - 170, 30, W - 370); var y := maxf(r.position.y - 84, 40); Stil.text(self, Vector2(x, y), "%s  %d m" % [d.name, s.global_position.distance_to(g.global_position)], 28, Stil.C, 3, -1, 0, 6)
			if g.schirm() >= 0.0: Stil.balken(self, Rect2(x, y + 12, 340, 11), g.schirm(), Stil.B)
			Stil.balken(self, Rect2(x, y + 28, 340, 11), g.anteil("rumpf"), Stil.R)
	if not s.tot: kreuz(mitte, Color.WHITE if not k.ziel_gegner else Color(1.0, 0.78, 0.62), k.treffer_zeichen)
	if not k.innen or k.phase == "ende" and s.tot: _aussen(W, H)
	else: _innen()
	if k.meldung_t > 0.0:
		var gr := 74 if k.meldung in ["SIEG", "NIEDERLAGE", "KAMPF!", "EINHEIT"] else 40
		Stil.text(self, Vector2(0, H * (0.29 if gr > 50 else 0.74)), k.meldung, gr, Color(1, 1, 1, minf(1.0, k.meldung_t * 3.0)), 3, W, HORIZONTAL_ALIGNMENT_CENTER, 10)
	if k.phase == "tor":
		Stil.text(self, Vector2(0, H * 0.25), d.name, 84, Stil.C, 3, W, HORIZONTAL_ALIGNMENT_CENTER, 12); Stil.text(self, Vector2(0, H * 0.25 + 46), "%s · Rang %d" % [d.ort, d.rang], 34, Stil.O, 2, W, HORIZONTAL_ALIGNMENT_CENTER, 8)
	fl.ende()
func _rand(f: Color) -> void:
	var n := Color(f.r, f.g, f.b, 0.0); var W := size.x; var H := size.y; var q := 150.0
	for p in [[Vector2(0, 0), Vector2(W, 0), Vector2(W, q), Vector2(0, q)], [Vector2(0, H), Vector2(W, H), Vector2(W, H - q), Vector2(0, H - q)], [Vector2(0, 0), Vector2(0, H), Vector2(q, H), Vector2(q, 0)], [Vector2(W, 0), Vector2(W, H), Vector2(W - q, H), Vector2(W - q, 0)]]: fl.vieleck(PackedVector2Array(p), PackedColorArray([f, f, n, n]))
func _pfeil(g: Mech) -> void:
	var q := g.global_position - k.spieler.global_position; var a := angle_difference(k.gier, atan2(-q.x, -q.z)); var x := 60.0 if a > 0.0 else size.x - 60.0; var v := -1.0 if a > 0.0 else 1.0; var y := size.y * 0.5
	fl.vieleck(PackedVector2Array([Vector2(x + 26 * v, y), Vector2(x - 14 * v, y - 30), Vector2(x - 14 * v, y + 30)]), PackedColorArray([Stil.R, Stil.R, Stil.R]))
func waffen() -> Array:   # [Bild, Name, Text, an, Anteil bereit, tot]
	var s := k.spieler; var o := []
	for p in ["arm0", "arm1", "schulter0", "schulter1"]:
		var art: String = s.bau[p]
		if art == "": continue
		var t := Daten.teil(p, art)
		if Daten.wie(p, art) == "schild": o.append([bilder[art], t.kurz, "%d %%" % roundi(100.0 * s.schild / s.w.schild_voll), s.schild_an, (s.schild / s.w.schild_voll), s.ab.has(p) or s.schild_kaputt > 0.0]); continue
		var w: Dictionary = s.waffe[p]; var lang: float = t.get("ruhe", t.takt) * (s.w.emp if art == "emp" else 1.0); var u: float = 1.0 - w.t / (lang * s.w.takt) if lang > 0.5 else 1.0
		if w.mun == 0: u = w.lad
		o.append([bilder[art], t.get("kurz", t.n), str(maxi(w.mun, 0)) if t.has("munition") else "", p.begins_with("arm") or int(p.right(1)) == s.schulterwahl, clampf(u, 0.0, 1.0), s.ab.has(p), Daten.ARTEN[t.sa].f])
	return o
func _aussen(W: float, H: float) -> void:
	var s := k.spieler; var g := k.gegner; var d := k.d
	fl.tafel(tafel, Rect2(28, 24, 320, 98)); Stil.text(self, Vector2(52, 68), d.ort, 36, Stil.C, 3); Stil.text(self, Vector2(52, 102), "Kampf %d von %d · Rang %d" % [k.nummer + 1, Daten.GEGNER.size(), d.rang], 23, Stil.M)
	var x := W * 0.5 - 310; fl.tafel(tafel, Rect2(x, 24, 620, 124)); mech(g, Vector2(x + 18, 32), 0.83, true, schwach())
	Stil.text(self, Vector2(x + 114, 64), d.name, 32, Stil.C, 3); var rt: String = Daten.rahmenname(d.bau.rahmen) + ", " + Daten.TEILE.unten[d.bau.unten].n; Stil.text(self, Vector2(x + 594 - Stil.breite(rt, 22), 62), rt, 22, Stil.M)
	if g.schirm() >= 0.0: Stil.balken(self, Rect2(x + 114, 84, 480, 13), g.schirm(), Stil.B if not g.schirm_bricht() else Stil.M)
	Stil.balken(self, Rect2(x + 114, 108, 480, 13), g.anteil("rumpf"), Stil.R)
	var y := H - 200 if not finger else 140.0; fl.tafel(tafel, Rect2(28, y, 470, 172)); mech(s, Vector2(46, y + 18), 1.05)
	Stil.text(self, Vector2(164, y + 42), Daten.rahmenname(s.bau.rahmen), 30, Stil.C, 3)
	var hz := s.hitze / 100.0
	for z in [["Rumpf", s.anteil("rumpf"), farbe(s.anteil("rumpf")), str(ceili(s.zonen.rumpf[0]))], ["Schild", s.schirm(), Stil.B if not s.schirm_bricht() else Stil.M, "%d %%" % roundi(100.0 * s.schirm())] if s.schirm() >= 0.0 else ["Antrieb", s.anteil("unten"), farbe(s.anteil("unten")), str(ceili(s.zonen.unten[0]))], ["Hitze", hz, Stil.O if hz < 0.8 else Stil.R, "%d %%" % roundi(s.hitze)]]:
		y += 38; Stil.text(self, Vector2(164, y + 38), z[0], 23); Stil.balken(self, Rect2(262, y + 24, 140, 13), z[1], z[2]); Stil.text(self, Vector2(404, y + 38), z[3], 24, Stil.C, 3, 72, HORIZONTAL_ALIGNMENT_RIGHT)
	fl.linie(Vector2(262 + 112, y + 20), Vector2(262 + 112, y + 41), Color.WHITE, 2.5, false)
	var l := waffen(); x = W - 230 - l.size() * 190; y = H - 144
	if finger: fl.lage(Transform2D(0.0, Vector2.ONE * 0.66, 0.0, Vector2(W - 128 - l.size() * 190 * 0.66, 24))); x = 0.0; y = 0.0      # klein oben rechts
	for w in l:
		fl.tafel(tafel_an if w[3] and not w[5] else tafel_w, Rect2(x, y, 176, 116)); var f := Color(1, 1, 1, 1) if not w[5] else Color(0.4, 0.4, 0.4, 0.5)
		var t: Texture2D = w[0]; var h := 68.0; var b := h * t.get_width() / t.get_height(); fl.bild(t, Rect2(x + 88 - b * 0.5, y + 6, b, h), f)
		Stil.text(self, Vector2(x + 15, y + 98), w[1], 21, f); Stil.text(self, Vector2(x + 96, y + 99), w[2], 25, Stil.O * f, 3, 66, HORIZONTAL_ALIGNMENT_RIGHT)
		if w.size() > 6 and not w[5]: fl.kreis(Vector2(x + 160, y + 17), 6.5, w[6])      # Farbe der Schadensart
		if w[4] < 1.0 and not w[5]: Stil.balken(self, Rect2(x + 14, y + 104, 148, 6), w[4], Stil.O)
		x += 190
	fl.lage(Transform2D())
	_einheit(_einheit_ort(), 78)
func _einheit(o: Vector2, r: float) -> void:
	var s := k.spieler; fl.kreis(o, r, Color(0.055, 0.07, 0.10, 0.85)); fl.bogen(o, r, 0, TAU, 48, Color(1, 1, 1, 0.16), 2); fl.bogen(o, r - 20, 0, TAU, 48, Color(1, 1, 1, 0.14), 10)
	var voll := s.einheit >= 100.0; var f := Stil.B.lerp(Color.WHITE, 0.5 + 0.5 * sin(k.uhr * 8.0)) if voll else Stil.B
	if s.einheit > 1.0: fl.bogen(o, r - 20, -PI / 2, -PI / 2 + TAU * s.einheit / 100.0, 48, f, 10)
	if finger: return      # die Zahl steht auf dem Knopf
	Stil.text(self, o + Vector2(-60, 8), str(roundi(s.einheit)), 40, Color.WHITE, 3, 120, HORIZONTAL_ALIGNMENT_CENTER); Stil.text(self, o + Vector2(-60, 32), "Einheit", 21, Color("bfe6ff"), 2, 120, HORIZONTAL_ALIGNMENT_CENTER)
func _innen() -> void:
	if k.cockpit == null: return
	var s := k.spieler; var c: Cockpit = k.cockpit; var hz := s.hitze / 100.0
	for i in 3:
		var P := []
		for e in c.schirm[i]: P.append(k.cam.unproject_position(c.global_transform * e))
		fl.lage(Transform2D((P[1] - P[0]) / 360.0, (P[2] - P[0]) / 165.0, P[0]))
		match i:
			0:
				Stil.text(self, Vector2(18, 46), "Hitze", 34); Stil.text(self, Vector2(200, 46), "%d %%" % roundi(s.hitze), 34, Stil.C, 3, 142, HORIZONTAL_ALIGNMENT_RIGHT); Stil.balken(self, Rect2(18, 58, 324, 14), hz, Stil.O if hz < 0.8 else Stil.R)
				if s.schirm() >= 0.0: Stil.text(self, Vector2(18, 118), "Schild", 34); Stil.text(self, Vector2(200, 118), "%d %%" % roundi(100.0 * s.schirm()), 34, Stil.C, 3, 142, HORIZONTAL_ALIGNMENT_RIGHT); Stil.balken(self, Rect2(18, 130, 324, 14), s.schirm(), Stil.B)
			1: mech(s, Vector2(22, 8), 1.2); Stil.text(self, Vector2(165, 42), "Rumpf", 28, Stil.M); Stil.text(self, Vector2(165, 94), str(ceili(s.zonen.rumpf[0])), 60, Stil.C, 3); Stil.text(self, Vector2(165, 140), "Einheit %d" % roundi(s.einheit), 30, Stil.B if s.einheit < 100.0 else Color.WHITE, 3)
			2:
				var y := 38.0
				for w in waffen():
					var f := Stil.C if not w[5] else Color(1, 1, 1, 0.3)
					Stil.text(self, Vector2(18, y), w[1], 30, f if w[3] else Stil.M, 3 if w[3] else 2)
					if w[2] != "" and w[4] >= 1.0 or w[1] in ["Schild", "Waben"]: Stil.text(self, Vector2(200, y), w[2], 30, Stil.O, 3, 142, HORIZONTAL_ALIGNMENT_RIGHT)
					elif w[4] < 1.0 and not w[5]: Stil.balken(self, Rect2(222, y - 18, 120, 12), w[4], Stil.O)
					y += 35.0
	fl.lage(Transform2D())
