# Gegner-Steuerung: wartet, kreist, kuendigt jeden schweren Angriff als Bahn an und haelt sich an seine feste Reihenfolge.
extends RefCounted
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Arena = preload("res://arkade/arkade_mechs/arena.gd")
const Mech = preload("res://arkade/arkade_mechs/mech.gd")
var k: Node                       # Kampf
var m: Mech
var d: Dictionary                 # Daten.GEGNER[n]
var zustand := "warten"
var t := 1.2
var schritt := 0
var seite := 1.0
var seite_t := 3.0
var plan: Dictionary = {}
var rest: Array = []              # noch zu setzende Bahnen: [Zeit, Art]
var renn := Vector3.ZERO
var renn_treffer := false
var blick := Vector3.ZERO
var uhr := 0.0
func _init(kampf: Node, mech: Mech, daten: Dictionary) -> void: k = kampf; m = mech; d = daten; blick = m.global_position + m.vorn() * 20.0

func tick(dt: float) -> Dictionary:
	var s: Mech = k.spieler; uhr += dt; t -= dt
	var hin := s.global_position - m.global_position; hin.y = 0.0; var ab := hin.length(); var ri := hin / maxf(ab, 0.01); var quer := ri.cross(Vector3.UP)
	var wackel := Vector3(sin(uhr * 1.3) * 1.3, sin(uhr * 1.9) * 0.6, cos(uhr * 1.1) * 1.3)
	var ein := {lauf = Vector3.ZERO, ziel = s.global_position + Vector3(0, s.rumpfhoehe() * 0.85, 0) + wackel, dreh = d.dreh, tempo = 0.55}
	if m.gelaehmt > 0.0:      # EMP: der angefangene Angriff ist hin, danach braucht er kurz
		if zustand != "warten": zustand = "warten"; rest = []; t = d.pause * 0.5
		t = maxf(t, 0.4); return ein
	if m.gehalten > 0.0 and zustand in ["anlauf", "rennt"]: zustand = "warten"; t = d.pause * 0.5      # gepackt: der Ansturm faellt aus
	if m.offen > 0.0: zustand = "warten"; t = maxf(t, 0.8); return ein
	match zustand:
		"warten":
			seite_t -= dt
			if seite_t <= 0.0: seite = -seite; seite_t = 2.6 + 1.7 * fposmod(uhr * 0.37, 1.0)
			var zu := clampf((ab - d.abstand) / 6.0, -1.0, 1.0); var l := quer * seite * 0.8 + ri * zu
			var naechst: Vector3 = m.global_position + l * 5.0
			if Vector2(naechst.x, naechst.z).length() > Arena.INNEN - 3.0: l = (-m.global_position).normalized() + quer * seite * 0.4; seite_t = minf(seite_t, 0.8)
			ein.lauf = l.limit_length(1.0)
			var anteil: float = t / d.pause
			if m.hat_schild() >= 0 and m.schild_kaputt <= 0.0 and anteil > 0.45: ein.schild = true
			elif d.feuer > 0.0: ein.feuer = fposmod(uhr, 1.0) < d.feuer * 2.0 or anteil < 0.4
			if t <= 0.0: _beginnen(s)
		"laden":     # steht fest, Bahnen laufen
			for r in rest: r[0] -= dt
			while not rest.is_empty() and rest[0][0] <= 0.0: _bahn(rest.pop_front()[1], s)
			ein.ziel = blick; ein.dreh = d.dreh * 1.6
			if t <= 0.0: zustand = "warten"; t = d.pause * (1.0 if m.anteil("rumpf") > 0.5 else 0.65)
		"anlauf":
			ein.ziel = m.global_position + renn * 20.0 + Vector3(0, 4, 0); ein.dreh = 260.0
			if t <= 0.0: zustand = "rennt"; t = 3.0; renn_treffer = false; k.klang.spiel("ansturm", 0.0)
		"rennt":
			ein.ziel = m.global_position + renn * 20.0 + Vector3(0, 3, 0); ein.lauf = renn; ein.zwang = renn * 27.0
			var p := m.global_position + renn * 1.5; var vor := s.global_position - m.global_position; vor.y = 0.0
			if not renn_treffer and vor.length() < 2.1 * m.gr + 1.4: renn_treffer = true; k.schwer_treffen(s, plan.schaden, m.global_position, renn)
			if Vector2(p.x, p.z).length() > Arena.INNEN - 1.2 * m.gr or k.arena.saeule_auf(m.global_position + Vector3(0, 1, 0), p + renn * 1.2 + Vector3(0, 1, 0), 1.0) < INF or t <= 0.0:
				m.v = Vector3.ZERO; m.offen = 2.8; zustand = "warten"; t = d.pause * (1.0 if m.anteil("rumpf") > 0.5 else 0.65); k.prall(m, m.global_position + renn * 2.5)
	return ein

func _beginnen(s: Mech) -> void:
	for i in d.muster.size():          # naechster Angriff, dessen Teil noch dran ist
		var q: Dictionary = d.muster[(schritt + i) % d.muster.size()]
		if q.von == "" or m.hat(q.von): plan = q; schritt = (schritt + i + 1) % d.muster.size(); break
		plan = {}
	if plan.is_empty(): plan = {art = "ansturm", dauer = 1.6, von = "", schaden = 90.0}
	zustand = "laden"; rest = []
	match plan.art:
		"linie": rest = [[0.0, "linie"]]; t = plan.dauer + 0.3
		"doppel": rest = [[0.0, "doppel"]]; t = plan.dauer + 0.3
		"dreischlag": rest = [[0.0, "linie"], [0.6, "linie"], [1.2, "linie"]]; t = plan.dauer + 1.5
		"kreuz": rest = [[0.0, "kreuz"]]; t = plan.dauer + 0.3
		"raketen": k.feindraketen(m, plan); t = plan.dauer
		"einschlaege": rest = [[0.0, "einschlag"], [0.55, "einschlag"], [1.1, "einschlag"]]; t = 1.4
		"ansturm":
			renn = s.global_position + s.v * 0.35 - m.global_position; renn.y = 0.0; renn = renn.normalized(); zustand = "anlauf"; t = plan.dauer
			k.bahn(m.global_position + renn * 1.5, renn, 4.6 * m.gr, plan.dauer, 0.0, m, "")
	k.klang.spiel("warnung", -3.0)

func _bahn(art: String, s: Mech) -> void:
	var von := m.global_position; var z: Vector3 = s.global_position + s.v * d.vorhalt * plan.dauer * 0.6; z.y = 0.0
	var ri := z - von; ri.y = 0.0; ri = ri.normalized() if ri.length() > 0.1 else m.vorn()
	var qu := ri.cross(Vector3.UP); blick = von + ri * 25.0 + Vector3(0, 1.0, 0); var br := 4.2 * (1.0 if m.gr < 1.2 else 1.15)
	match art:
		"einschlag": k.feindartillerie(m, plan, s.global_position + s.v * d.vorhalt * plan.dauer)
		"linie": k.bahn(von + ri * 2.0 * m.gr, ri, br, plan.dauer, plan.schaden, m, plan.von)
		"doppel":
			for q in [-1.0, 1.0]: k.bahn(von + ri * 2.0 * m.gr + qu * q * 4.4, ri, br, plan.dauer, plan.schaden, m, plan.von)
		"kreuz":
			for w in [PI / 4, -PI / 4]:
				var r2 := ri.rotated(Vector3.UP, w); var a := z - r2 * 15.0
				var l := Vector2(a.x, a.z); if l.length() > Arena.R - 1.0: l = l.normalized() * (Arena.R - 1.0); a = Vector3(l.x, 0, l.y); r2 = (z - a).normalized()
				k.bahn(a, r2, br, plan.dauer, plan.schaden, m, plan.von, 30.0)
