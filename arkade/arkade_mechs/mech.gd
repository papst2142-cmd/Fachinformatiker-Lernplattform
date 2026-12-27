# Ein Mech im Kampf: Regeln (Zonen, Hitze, Schild, Waffen) und Bewegung (Knochen, Schritte, Zielen).
# Spieler und Gegner sind dieselbe Klasse; nur die Eingabe "ein" kommt woanders her.
extends Node3D
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Bau = preload("res://arkade/arkade_mechs/bau.gd")
const Chassis = preload("res://arkade/arkade_mechs/chassis.gd")
const Daten = preload("res://arkade/arkade_mechs/daten.gd")
const Entwurf = preload("res://arkade/arkade_mechs/entwurf.gd")
const MechBau = preload("res://arkade/arkade_mechs/mechbau.gd")
const Trefferform = preload("res://arkade/arkade_mechs/trefferform.gd")

signal gefallen(zone: String)
signal schritt(ort: Vector3, wucht: float)

var bau: Dictionary
var w: Dictionary                 # Daten.werte
var fw: Dictionary                # Daten.FAHRWERK
var gr := 1.0
var spieler := false
var kampf: Node                   # nimmt Schuesse und Effekte an; darf fehlen (Hangar)

# ---- Zustand
var zonen := {}                   # Name -> [jetzt, voll]
var ab := {}                      # abgefallene Zonen
var hitze := 0.0
var gelaehmt := 0.0               # EMP: weder laufen noch schiessen, Restzeit
var gehalten := 0.0; var halt_schutz := 0.0      # Bergeklaue: kommt nicht vom Fleck, Restzeit; danach so lange nicht wieder zu packen
var emp_schutz := 0.0             # danach so lange unempfindlich
var aus := 0.0                    # Notabschaltung, Restzeit
var seit_schuss := 9.0
var schild := 1.0                  # Frontschild, jetziger Stand
var huelle := 0.0; var huelle_voll := 0.0; var huelle_kaputt := 0.0; var huelle_ruhe := 0.0; var huelltreffer := Vector4.ZERO
var saeure := {}                  # Zone -> Saeure, die noch frisst
var panzerart := "stahl"
var schild_an := false
var schild_kaputt := 0.0
var einheit := 0.0
var einheit_an := 0.0
var offen := 0.0                  # nach dem Prall wehrlos
var tot := false
var v := Vector3.ZERO
var kurs := 0.0                   # Drehung des Unterteils
var rumpf := 0.0                  # Drehung des Rumpfs (Welt)
var neig := 0.0                   # Neigung des Rumpfs
var stoss := 0.0; var stoss_ri := Vector3.ZERO; var stoss_pause := 0.0; var stoss_vorrat := 1
var waffe := {}                   # Platz -> {t, mun, lad, laden}
var schulterwahl := 0
var rueck := [0.0, 0.0]
var getroffen := 0.0
var gefeuert := 0                 # Zaehler fuer Pruefungen
var ausgerichtet := [false, false]
var treffer_schild := Vector3.ZERO
var schildblitz := 0.0

# ---- Figur
var form := {}
var nr := {}
var ruhe: Array[Transform3D] = []
var umk: Array[Transform3D] = []
var masse := {}
var halbbreit := 3.0               # halbe Breite in Ruhe (Rumpf, Arme, Schultern), fuer die Kamera
var punkte := {}
var teile := {}                   # Zone -> [Netz, Mitte]
var sk: Skeleton3D
var L: Array[Transform3D] = []    # jetzige Lage je Knochen (Raum des Mechs)
static var ARM_GIER := Vector2(0.40, 1.05)      # Bogenmass: wie weit die Arme gegenueber dem Rumpf nach innen (x) und aussen (y) zielen
static var ARM_NICK := Vector2(0.70, 0.40)      # Bogenmass: wie weit die Arme gegenueber dem Rumpf nach unten (x) und oben (y) zielen
# Arten mit Waffen auf der Schulter direkt ueber dem Arm heben die Arme weniger (MX-W16), gemessen mit der Pruefung koerper; "art/waffe" vor "art"
static var ARM_NICK_ART := {"bastion": Vector2(0.70, 0.25), "viper": Vector2(0.70, 0.10), "viper/klinge": Vector2(0.70, -0.10), "aegis": Vector2(0.70, 0.0), "titan/praezision": Vector2(0.70, 0.0), "atlas": Vector2(0.30, 0.40)}
var fuss := []                    # {p, von, ziel, steht, yaw, u}
var ph := 0.0
var senk := 0.0
var nick := Vector2.ZERO
var rollt := [0.0, 0.0]
var lenk := 0.0
var laufdreh := [0.0, 0.0]; var laufv := [0.0, 0.0]
var armlage := [Basis(), Basis()]
var zeit := 0.0
static var vorrat := {}

static func forme(o: Dictionary, f1: Color, f2: Color, li: Color, fein: float, grenze := 0) -> Dictionary:
	var k := str([o.rahmen, o.unten, o.arme, o.schultern, o.panzer, o.module, o.get("det", 0), o.get("waffenfarbe", 0), o.get("mit_ort", false), o.get("spiel", false), f1, f2, li, fein, grenze])
	if vorrat.has(k): return vorrat[k]
	var b := Bau.new(); b.fein = fein; var neu: GDScript = Entwurf if o.rahmen in Entwurf.ARTEN else Chassis
	var m: Chassis = neu.new(b, Transform3D(), f1, f2, li); m.baue(o)
	while grenze > 0 and b.v.size() / 3 > grenze and fein > 0.16:      # zu viele Dreiecke: Rundungen groeber, notfalls ohne aufgesetzte Technik
		if fein <= 0.35 and o.get("det", 0) > 0: o = o.duplicate(); o.det = 0; fein = 0.6
		fein = maxf(0.15, fein - 0.1); b = Bau.new(); b.fein = fein; m = neu.new(b, Transform3D(), f1, f2, li); m.baue(o)
	var skin := Skin.new()
	for i in m.ruhe.size(): skin.add_bind(i, m.ruhe[i].affine_inverse())
	var te := {}
	for i in 2:
		var kn := [m.nr["arm%d" % i], m.nr["unterarm%d" % i]]
		if m.nr.has("dreh%d" % i): kn.append(m.nr["dreh%d" % i])
		var mi: Vector3 = m.ruhe[m.nr["unterarm%d" % i]].origin; te["arm%d" % i] = [b.teilnetz(kn, mi), mi, kn]
		if m.nr.has("schulter%d" % i):
			var ks: int = m.nr["schulter%d" % i]; te["schulter%d" % i] = [b.teilnetz([ks], m.ruhe[ks].origin), m.ruhe[ks].origin, [ks]]
	var sn := b.schattennetz(true)
	for z in te: te[z].append(b.teilschatten(te[z][2], te[z][1]))
	var r := {bau = b, fein = fein, det = o.get("det", 0), netz = b.netz(true, o.get("mit_ort", false)), schatten = sn, skin = skin, nr = m.nr, ruhe = m.ruhe, masse = m.masse, punkte = m.punkte, teile = te, dreiecke = b.v.size() / 3}
	if vorrat.size() > 12: vorrat.erase(vorrat.keys()[0])
	vorrat[k] = r; return r

func aufbauen(b: Dictionary, f1: Color, f2: Color, li: Color, mat: Material, groesse := 1.0, fein := 0.8, grenze := 0) -> void:
	bau = b; w = Daten.werte(b if Daten.TEILE.rahmen.has(b.rahmen) else b.merged({rahmen = "meissel"}, true)); fw = Daten.FAHRWERK[b.unten]; gr = groesse
	var o := {rahmen = b.rahmen, unten = b.unten, arme = [b.arm0, b.arm1], schultern = [b.schulter0, b.schulter1], panzer = int(b.panzer), module = [b.modul], spiel = b.get("spiel", true)}
	for q in ["det", "waffenfarbe", "mit_ort"]:
		if b.has(q): o[q] = b[q]
	var f := forme(o, f1, f2, li, fein, grenze); form = f; nr = f.nr; ruhe = f.ruhe; masse = f.masse; punkte = f.punkte; teile = f.teile
	var bx: AABB = f.netz.get_aabb(); halbbreit = maxf(-bx.position.x, bx.end.x) * gr
	umk.clear()
	for r in ruhe: umk.append(r.affine_inverse())
	L.assign(ruhe)
	schild = w.schild_voll; huelle_voll = w.huelle_voll; huelle = huelle_voll
	for z in w.zonen: zonen[z] = [w.zonen[z], w.zonen[z]]
	for p in ["arm0", "arm1", "schulter0", "schulter1"]:
		var q := Daten.teil(p, b[p])
		if q.has("schaden"): waffe[p] = {t = 0.0, mun = q.get("munition", -1), lad = 0.0, laden = 0.0, schub = 0, warm = 0.0, hieb = 0.0, spur = [], strahl = 0.0, ende = Vector3.ZERO}
	if waffe.has("schulter1"): schulterwahl = 1
	stoss_vorrat = stossmenge()
	if sk == null:
		sk = Skeleton3D.new(); add_child(sk)
		for i in ruhe.size(): sk.add_bone("k%d" % i); sk.set_bone_rest(i, ruhe[i])
		for e in [[f.netz, mat, false], [f.schatten, null, true]]:
			var mi := MeshInstance3D.new(); mi.mesh = e[0]; mi.skin = f.skin; sk.add_child(mi); mi.skeleton = NodePath("..")
			mi.custom_aabb = AABB(Vector3(-6, -1, -6), Vector3(12, 12, 12))
			if e[2]:
				var mm := StandardMaterial3D.new(); mm.cull_mode = BaseMaterial3D.CULL_DISABLED; mi.material_override = mm; mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY; mi.name = "Schatten"
			else:
				mi.material_override = mat; mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; mi.name = "Netz"
				if o.get("det", 0) > 0: mi.set_instance_shader_parameter("technik", 1.0); mi.set_instance_shader_parameter("abnutzung", 0.45)
	basis = Basis(Vector3.UP, kurs).scaled(Vector3.ONE * gr)
	_fuesse_setzen()
	bewegen(0.0, global_position + Vector3(0, 4, 0) + vorn() * 20.0)

func stossmenge() -> int: return 2 if bau.modul == "duese" else 1
func vorn() -> Vector3: return -Basis(Vector3.UP, rumpf).z
func rumpfhoehe() -> float: return (masse.hy + 0.28 + masse.sy * 0.72) * gr
func hat(zone: String) -> bool: return zonen.has(zone) and not ab.has(zone)
func hat_schild() -> int:
	for i in 2:
		if Daten.ist_schild(bau["arm%d" % i]) and hat("arm%d" % i): return i
	return -1
func anteil(z: String) -> float: return clampf(zonen[z][0] / zonen[z][1], 0.0, 1.0) if zonen.has(z) else 0.0

# =============================================================== Regeln
# ein = {lauf: Vector3 (Welt, Laenge 0..1), ziel: Vector3, feuer, feuer2, stoss, schild, einheit: bool}
func tick(dt: float, ein: Dictionary) -> void:
	if tot: _fallen(dt); return
	zeit += dt; getroffen = maxf(0.0, getroffen - dt); offen = maxf(0.0, offen - dt); seit_schuss += dt; schildblitz = maxf(0.0, schildblitz - dt * 3.0)
	if gelaehmt > 0.0:
		gelaehmt -= dt
		if gelaehmt <= 0.0: gelaehmt = 0.0; emp_schutz = EMP_SCHUTZ
	else: emp_schutz = maxf(0.0, emp_schutz - dt)
	if gehalten > 0.0:
		gehalten -= dt
		if gehalten <= 0.0: gehalten = 0.0; halt_schutz = HALT_SCHUTZ
	else: halt_schutz = maxf(0.0, halt_schutz - dt)
	# Hitze
	if aus > 0.0:
		aus -= dt; hitze = maxf(35.0, hitze - dt * 30.0)
	elif einheit_an <= 0.0: hitze = maxf(0.0, hitze - w.kuehl * (1.0 if seit_schuss > 0.5 else 0.35) * dt)
	else: hitze = maxf(0.0, hitze - w.kuehl * dt)
	# Einheit
	if einheit_an > 0.0:
		einheit_an -= dt; einheit = 100.0 * maxf(0.0, einheit_an / 6.0)
	elif ein.get("einheit", false) and einheit >= 100.0 and aus <= 0.0:
		einheit_an = 6.0
		if kampf: kampf.einheit_beginnt(self)
	# Schild
	schild_kaputt = maxf(0.0, schild_kaputt - dt)
	schild_an = ein.get("schild", false) and hat_schild() >= 0 and schild_kaputt <= 0.0 and aus <= 0.0 and offen <= 0.0 and gelaehmt <= 0.0
	if schild_an: schild = maxf(0.0, schild - 0.03 * w.schild_voll * dt)
	elif schild_kaputt <= 0.0: schild = minf(w.schild_voll, schild + w.schild_lad * dt)
	if schild <= 0.0 and schild_kaputt <= 0.0: schild_kaputt = 6.0; schild = 0.0; schild_an = false
	# Huellschild: laedt nach 6 s Ruhe, gebrochen kommt er nach 12 s halb gefuellt wieder
	huelltreffer.w = maxf(0.0, huelltreffer.w - dt * 3.0); huelle_ruhe += dt
	if huelle_voll > 0.0:
		if huelle_kaputt > 0.0:
			huelle_kaputt -= dt
			if huelle_kaputt <= 0.0: huelle = huelle_voll * 0.5
		elif huelle_ruhe > 6.0: huelle = minf(huelle_voll, huelle + huelle_voll * 0.12 * dt)
	if bau.modul == "flicker": zonen.rumpf[0] = minf(zonen.rumpf[1], zonen.rumpf[0] + 1.6 * dt)
	if Daten.kniff(bau) == "flickt": zonen.rumpf[0] = minf(zonen.rumpf[1], zonen.rumpf[0] + FLICKT * dt)
	# Waffen
	for p in waffe:
		var s: Dictionary = waffe[p]; var q := Daten.teil(p, bau[p]); s.t = maxf(0.0, s.t - dt); s.strahl = maxf(0.0, s.strahl - dt); s.warm = maxf(0.0, s.warm - dt * (0.0 if s.strahl > 0.0 else 1.5))
		if s.hieb > 0.0:
			var vor: float = s.hieb; s.hieb = maxf(0.0, s.hieb - dt / HIEB)
			if vor > 0.5 and s.hieb <= 0.5 and kampf and hat(p) and gelaehmt <= 0.0: kampf.hieb(self, p, q, ein.ziel)
		if q.has("munition") and s.mun <= 0:
			s.lad += dt / (q.nachladen * w.lader)
			if s.lad >= 1.0: s.mun = q.munition; s.lad = 0.0
	_laufen(dt, ein)
	bewegen(dt, ein.ziel)
	for p in waffe:      # Schweif der Klinge: [nahe der Hand, Spitze], erst nach der Bewegung, sonst haengt er ein Bild nach
		var s: Dictionary = waffe[p]
		if bau[p] == "klinge" and s.hieb > 0.0 and 1.0 - s.hieb > HIEB_VON and 1.0 - s.hieb < HIEB_BIS:
			var hand: Vector3 = global_transform * (L[nr["unter" + p]] * Vector3(0, 0, -1.1 * masse.s)); var sp := muendung(p); s.spur.append([hand.lerp(sp, 0.28), sp])
			if s.spur.size() > 8: s.spur.pop_front()
		elif not s.spur.is_empty(): s.spur.pop_front()
	if aus <= 0.0 and offen <= 0.0 and gelaehmt <= 0.0 and not schild_an:
		for i in 2: _feuern("arm%d" % i, ein.get("feuer", false), dt, ein.ziel)
		_feuern("schulter%d" % schulterwahl, ein.get("feuer2", false), dt, ein.ziel)
	elif waffe.has("arm0") or waffe.has("arm1"):
		for p in waffe: waffe[p].laden = 0.0

const HALT_SCHUTZ := 5.0; const FLICKT := 2.4      # Sekunden; Panzerung je Sekunde (Atlas)
const EMP_DAUER := 2.0; const EMP_SCHUTZ := 8.0; const HIEB := 0.34      # Sekunden (Nico, MX-W11: 3 = a)
const HIEB_VON := 0.28; const HIEB_BIS := 0.72      # Teil des Hiebs, in dem die Klinge schneidet und den Schweif zieht
# Drehung des Unterarms im Hieb (seitlich, hoch), t = 0..1. Beginnt und endet in Ruhe, damit der Arm nie springt
static var HIEB_AUS := Vector2(-1.0, 0.35)      # Ausholen
static var HIEB_DURCH := Vector2(1.15, -0.75)      # Ende des Schwerthiebs: nach innen und unten (Bogenmass)
static func fauststoss(t: float) -> float: return -0.55 * smoothstep(0.0, HIEB_VON, t) if t < HIEB_VON else (lerpf(-0.55, 1.35, smoothstep(HIEB_VON, 0.5, t)) if t < 0.5 else 1.35 * (1.0 - smoothstep(0.5, 1.0, t)))      # Faust und Klaue: zurueckziehen, gerade nach vorn, zurueck
static func hiebwinkel(t: float) -> Vector2:
	var aus := HIEB_AUS; var durch := HIEB_DURCH
	if t < HIEB_VON: return aus * smoothstep(0.0, HIEB_VON, t)
	if t < HIEB_BIS: return aus.lerp(durch, (t - HIEB_VON) / (HIEB_BIS - HIEB_VON))
	return durch * (1.0 - smoothstep(HIEB_BIS, 1.0, t))
# EMP-Treffer. false = geschuetzt oder schon gelaehmt
func laehmen() -> bool:
	if tot or gelaehmt > 0.0 or emp_schutz > 0.0: return false
	gelaehmt = EMP_DAUER; stoss = 0.0; v = Vector3.ZERO; schild_an = false; return true

# Gepackt von der Bergeklaue: kein Schritt, kein Stoss; schiessen geht. false = geschuetzt
func packen(dauer: float) -> bool:
	if tot or gehalten > 0.0 or halt_schutz > 0.0: return false
	gehalten = dauer; stoss = 0.0; v = Vector3.ZERO; return true

func schulter_wechseln() -> void:
	var a := 1 - schulterwahl
	if waffe.has("schulter%d" % a) and hat("schulter%d" % a): schulterwahl = a

func _feuern(p: String, will: bool, dt: float, ziel: Vector3) -> void:
	if not waffe.has(p) or not hat(p): return
	var s: Dictionary = waffe[p]; var q := Daten.teil(p, bau[p]); var i := int(p.right(1))
	if q.has("laden"):         # Schienenkanone laedt von selbst weiter, sobald man einmal drueckt
		if s.laden > 0.0:
			s.laden += dt / (q.laden * (0.7 if Daten.kniff(bau) == "ruhig" else 1.0))
			if s.laden < 1.0: return
			s.laden = 0.0; _schuss(p, q, s, i, ziel); return
		if will and s.t <= 0.0 and (i > 1 or ausgerichtet[i]):
			s.laden = 0.001
			if kampf: kampf.laedt(self, p)
		return
	if p.begins_with("arm") and Daten.wie(p, bau[p]) == "gatling": laufv[i] = move_toward(laufv[i], 28.0 if will else 0.0, dt * (q.get("anlauf", 90.0) if will else 30.0))
	will = will or s.schub > 0      # ein begonnener Feuerstoss geht zu Ende
	if not will or s.t > 0.0 or s.mun == 0: return
	if p.begins_with("arm") and not ausgerichtet[i]: return
	if Daten.wie(p, bau[p]) == "gatling" and q.get("anlauf", 90.0) > 0.0 and laufv[i] < 26.0: return      # Laeufe muessen erst anlaufen
	_schuss(p, q, s, i, ziel)

func _schuss(p: String, q: Dictionary, s: Dictionary, i: int, ziel: Vector3) -> void:
	var pause: float = q.takt
	if q.has("stoss"):
		s.schub += 1
		if s.schub >= q.stoss:
			s.schub = 0; pause = q.ruhe
			if p.begins_with("schulter") and bau.schulter0 == bau.schulter1 and hat("schulter%d" % (1 - i)): schulterwahl = 1 - i; waffe["schulter%d" % (1 - i)].t = maxf(waffe["schulter%d" % (1 - i)].t, q.ruhe * 0.5 * w.takt)      # zwei gleiche feuern abwechselnd
	s.t += pause * w.takt * (w.emp if Daten.wie(p, bau[p]) == "emp" else 1.0); seit_schuss = 0.0; gefeuert += 1
	if s.mun > 0: s.mun -= q.get("salve", 1)
	if einheit_an <= 0.0:
		hitze += q.hitze * w.heiz
		if hitze >= 100.0:
			hitze = 100.0; aus = 2.4
			if kampf: kampf.notaus(self)
	if p.begins_with("arm"): rueck[i] = {"kanone": 0.45, "schiene": 0.7, "plasma": 0.3, "laser": 0.0, "spritze": 0.03, "schwer": 0.5, "zwilling": 0.2, "emp": 0.35, "klinge": 0.0, "faust": 0.0, "klaue": 0.0, "praezision": 0.55}.get(bau[p], 0.07)
	if kampf: kampf.schuss(self, p, bau[p], q, muendung(p), ziel)

# Ort der Muendung in der Welt
func muendung(p: String) -> Vector3:
	var k: int = nr[("unter" + p) if p.begins_with("arm") else p]
	return global_transform * (L[k] * (umk[k] * (punkte[p] as Vector3)))

func hitze_dazu(h: float) -> void: hitze = minf(99.0, hitze + h)

# Treffer an einer Zone. Rueckgabe: wirklich angerichteter Schaden
func treffer(zone: String, schaden: float, richtung: Vector3, schwer := false) -> float:
	if tot: return 0.0
	if offen > 0.0: schaden *= 1.5
	if stoss > 0.0 and bau.unten == "ketten": schaden *= 0.5
	if not hat(zone) or (zone == "unten" and zonen.unten[0] <= 0.0): zone = "rumpf"; schaden *= 0.7
	zonen[zone][0] -= schaden; getroffen = 0.25
	if schwer:
		if einheit_an <= 0.0: einheit = maxf(0.0, einheit - 12.0)
		if bau.unten != "vierbein": v += Vector3(richtung.x, 0, richtung.z).normalized() * 7.0
		nick += Vector2(0.10, 0.0)
	if zonen[zone][0] <= 0.0:
		zonen[zone][0] = 0.0
		if zone == "rumpf": tot = true; zeit = 0.0; schild_an = false
		elif zone != "unten": _abfallen(zone)
		gefallen.emit(zone)
	return schaden

func _abfallen(zone: String) -> void:
	ab[zone] = true
	if zone.begins_with("schulter") and int(zone.right(1)) == schulterwahl: schulter_wechseln()
	if kampf and teile.has(zone) and teile[zone][0] != null:
		var kn: int = teile[zone][2][-1 if zone.begins_with("schulter") else 1]
		kampf.teil_faellt(self, zone, teile[zone][0], global_transform * L[kn], teile[zone][3])
		if sk:
			var weg := []
			for z in ab:
				if teile.has(z): weg.append_array(teile[z][2])
			(sk.get_node("Netz") as MeshInstance3D).mesh = form.bau.netz_ohne(weg)

func _fallen(dt: float) -> void:
	zeit += dt; senk = minf(masse.hy * 0.55, senk + dt * 1.6); nick.x = move_toward(nick.x, 0.75, dt * 0.55); v = v.move_toward(Vector3.ZERO, dt * 20.0)
	bewegen(dt, global_position + vorn() * 6.0)

# =============================================================== Laufen
func _laufen(dt: float, ein: Dictionary) -> void:
	var lauf: Vector3 = ein.get("lauf", Vector3.ZERO); lauf.y = 0.0
	if lauf.length() > 1.0: lauf = lauf.normalized()
	if aus > 0.0: lauf *= 0.45
	if offen > 0.0 or gelaehmt > 0.0 or gehalten > 0.0: lauf = Vector3.ZERO
	var tempo: float = w.tempo * gr * ein.get("tempo", 1.0) * (0.5 if zonen.unten[0] <= 0.0 else 1.0) * (0.55 if schild_an else 1.0)
	stoss_pause -= dt
	if stoss_pause <= 0.0 and stoss_vorrat < stossmenge(): stoss_vorrat += 1; stoss_pause = fw.pause
	if ein.get("stoss", false) and stoss <= 0.0 and stoss_vorrat > 0 and aus <= 0.0 and offen <= 0.0 and gelaehmt <= 0.0 and gehalten <= 0.0:
		stoss_ri = lauf.normalized() if lauf.length() > 0.2 else -vorn(); stoss_ri.y = 0.0; stoss_ri = stoss_ri.normalized()
		stoss = 0.30; stoss_vorrat -= 1; stoss_pause = fw.pause
		if kampf: kampf.stoss_beginnt(self)
	var soll := lauf * tempo
	var zy := atan2(-(ein.ziel.x - global_position.x), -(ein.ziel.z - global_position.z))
	# Rumpf dreht zum Ziel
	var dr := deg_to_rad(fw.dreh if spieler else ein.get("dreh", 120.0)) * (0.35 if offen > 0.0 or aus > 0.0 else 1.0) * (0.0 if gelaehmt > 0.0 else 1.0)
	rumpf = rotate_toward(rumpf, zy, dr * dt)
	if fw.wende:
		if lauf.length() > 0.1:
			var hin := atan2(-lauf.x, -lauf.z); var ab_ := angle_difference(kurs, hin); var rueckw := absf(ab_) > 1.95
			if rueckw: ab_ = angle_difference(kurs, hin + PI)
			lenk = lerpf(lenk, clampf(ab_ * 1.3, -0.55, 0.55) * (-1.0 if rueckw else 1.0), 1.0 - exp(-10.0 * dt))
			kurs += clampf(ab_, -deg_to_rad(fw.dreh) * dt, deg_to_rad(fw.dreh) * dt)
			soll = Basis(Vector3.UP, kurs) * Vector3(0, 0, 1.0 if rueckw else -1.0) * tempo * lauf.length() * clampf(cos(ab_) * 1.15, 0.25, 1.0)
		else: lenk = lerpf(lenk, 0.0, 1.0 - exp(-6.0 * dt))
	else:
		var hin := rumpf
		if lauf.length() > 0.1:      # Beine drehen halb in die Laufrichtung, rueckwaerts bleibt rueckwaerts
			var q := angle_difference(rumpf, atan2(-lauf.x, -lauf.z))
			if absf(q) > 1.9: q = angle_difference(0.0, q + PI)
			hin = rumpf + clampf(q, -0.75, 0.75)
		kurs = rotate_toward(kurs, hin, 5.0 * dt)
	if stoss > 0.0:
		stoss -= dt; v = stoss_ri * (fw.stoss * gr / 0.30)
		if stoss <= 0.0: v = stoss_ri * maxf(tempo * 0.8, 4.0)
	else: v = v.move_toward(soll, fw.beschl * dt * (1.6 if lauf.length() < 0.1 or v.dot(soll) < 0.0 else 1.0))
	if ein.has("zwang") and gelaehmt <= 0.0 and gehalten <= 0.0: v = ein.zwang
	global_position += v * dt; global_position.y = 0.0
	if kampf: kampf.begrenzen(self)

func _fuesse_setzen() -> void:
	fuss.clear()
	for i in masse.get("heim", []).size():
		var p := _heim(i); fuss.append({p = p, von = p, steht = true, yaw = kurs, yv = kurs, u = 0.0})
func _heim(i: int) -> Vector3:
	var a: Vector3 = masse.heim[i]; return global_position + Basis(Vector3.UP, kurs) * Vector3(a.x, 0, a.z) * gr

# =============================================================== Haltung: berechnet alle Knochen neu
func bewegen(dt: float, ziel: Vector3) -> void:
	basis = Basis(Vector3.UP, kurs).scaled(Vector3.ONE * gr)
	var gt := global_transform; var gi := gt.affine_inverse(); var s: float = masse.s
	var vl := Basis(Vector3.UP, -kurs) * v; var tempo := v.length()
	nick = nick.lerp(Vector2(clampf(-vl.z * 0.008, -0.10, 0.10), clampf(-vl.x * 0.010, -0.14, 0.14)) if not tot else nick, 1.0 - exp(-5.0 * dt))
	var tief := 0.0; var wipp := 0.0
	if masse.has("heim"):
		_schritte(dt, tempo)
		if not tot: tief = clampf(tempo / maxf(w.tempo * gr, 1.0), 0.0, 1.3) * 0.11 * masse.hy * (0.6 if fuss.size() == 4 else 1.0) + (0.28 * s if stoss > 0.0 else 0.0)
		wipp = sin(ph * TAU * 2.0) * 0.07 * s * clampf(tempo / 5.0, 0.0, 1.0)
	else: wipp = sin(zeit * 31.0) * 0.012 * clampf(tempo / 6.0, 0.0, 1.0)
	if not tot: senk = lerpf(senk, tief, 1.0 - exp(-9.0 * dt)) if dt > 0.0 else tief
	var atem := sin(zeit * 1.7) * 0.012
	var hb := Basis.from_euler(Vector3(nick.x * -0.6, 0, nick.y))
	var U := Transform3D(hb, Vector3(0, masse.hy - senk + wipp, 0))
	if not masse.has("heim"): U = Transform3D(Basis.from_euler(Vector3(nick.x * -0.35, 0, nick.y * 0.5)), Vector3(0, masse.hy + wipp, 0))
	_setze("unten", U)
	match bau.unten:
		"zweibein", "vierbein": _beine(U, gi)
		"raeder":
			if masse.has("rad"):
				rollt[0] += -vl.z * dt / (masse.rad * gr)
				for i in 4:
					if not nr.has("rad%d" % i): continue      # Specter hat drei
					var r: Vector3 = ruhe[nr["rad%d" % i]].origin
					_setze("rad%d" % i, Transform3D(Basis(Vector3.UP, lenk if i < 2 else -lenk * 0.4) * Basis(Vector3.RIGHT, -rollt[0]), r))
		"hover":      # Duesen kippen in Fahrtrichtung, der Koerper wippt weich
			var kx := clampf(vl.z * 0.045, -0.5, 0.5); var kz := clampf(-vl.x * 0.045, -0.5, 0.5)
			for i in 4: _setze("pod%d" % i, Transform3D(U.basis * Basis.from_euler(Vector3(kx, 0, kz)), U * (ruhe[nr["pod%d" % i]].origin - Vector3(0, masse.hy, 0))))
		"ketten":
			for k in 2:
				var x: float = masse.kx * (-1.0 if k == 0 else 1.0); rollt[k] += (vl.z + lenk * 2.0 * (1.0 if k == 0 else -1.0) * clampf(tempo, 0.0, 1.0)) * dt / (masse.rad * gr) * 0.62
				var f := fposmod(rollt[k] / (TAU / MechBau.GLIEDER), 1.0)
				for i in MechBau.GLIEDER:
					var G := MechBau.kettenglied(TAU * (i + f) / MechBau.GLIEDER, TAU * (i + 1 + f) / MechBau.GLIEDER, masse.get("ks", s)); G.origin.x += x; _setze("kette%d_%d" % [k, i], G)
	# Rumpf
	var zl := gi * ziel; var rh := Vector3(0, masse.hy + 0.28 + masse.sy, 0); var dz := zl - rh
	if not tot: neig = lerpf(neig, clampf(atan2(dz.y, Vector2(dz.x, dz.z).length()) * 0.45, -0.22, 0.25), 1.0 - exp(-8.0 * dt)) if dt > 0.0 else 0.0
	var schw := sin(ph * TAU) * 0.05 * clampf(tempo / 6.0, 0.0, 1.0) if masse.has("heim") else 0.0
	var R := U * Transform3D(Basis(Vector3.UP, angle_difference(kurs, rumpf) + schw) * Basis(Vector3.RIGHT, neig + (nick.x * -0.5 if tot else 0.0) - (0.30 if offen > 0.0 else 0.0)), Vector3(0, 0.28 + atem, 0))
	_setze("rumpf", R)
	var Rr := R * umk[nr.rumpf]
	for i in 2:
		var x := -1.0 if i == 0 else 1.0
		var ka: int = nr["arm%d" % i]; var ku: int = nr["unterarm%d" % i]
		var A := Rr * ruhe[ka] * Transform3D(Basis(Vector3.RIGHT, sin(ph * TAU + (PI if i == 0 else 0.0)) * (0.10 if bau["arm%d" % i] != "praezision" else 0.03) * clampf(tempo / 6.0, 0.0, 1.0) - (0.0 if not (offen > 0.0 or tot) else 0.2)) * Basis(Vector3.BACK, x * 0.02), Vector3.ZERO)
		var E: Vector3 = A * (umk[ka] * ruhe[ku].origin)
		var soll := R.basis
		if Daten.ist_schild(bau["arm%d" % i]):
			soll = R.basis * Basis(Vector3.UP, x * (0.30 if schild_an else -0.10)) * Basis(Vector3.RIGHT, 0.12 if schild_an else -0.35)
			ausgerichtet[i] = false
		elif offen > 0.0 or aus > 0.0 or gelaehmt > 0.0 or tot: soll = R.basis * Basis(Vector3.RIGHT, -0.75); ausgerichtet[i] = false
		else:
			var d := (zl - E)
			if d.length() > 0.5:      # Arme heben und senken sich nur so weit, dass die Waffe frei bleibt (MX-W15); der Schuss fliegt trotzdem zum Ziel
				var dl := R.basis.orthonormalized().inverse() * d; var hz := Vector2(dl.x, dl.z).length(); var nk: Vector2 = ARM_NICK_ART.get(bau.rahmen + "/" + bau["arm%d" % i], ARM_NICK_ART.get(bau.rahmen, ARM_NICK)); var el := clampf(atan2(dl.y, hz), -nk.x, nk.y)
				var az := clampf(atan2(dl.x * x, -dl.z), -ARM_GIER.x, ARM_GIER.y)      # zur Seite: nach innen (x) und aussen (y)
				dl = Vector3(sin(az) * x * cos(el), sin(el), -cos(az) * cos(el)); d = R.basis.orthonormalized() * dl
				var q := Basis.looking_at(d.normalized(), Vector3.UP); var wi := (-R.basis.z).angle_to(d)
				if wi < 1.05: soll = q
				else: soll = Basis(Quaternion(R.basis.orthonormalized()).slerp(Quaternion(q), 1.05 / wi))
				var jetzt: Basis = armlage[i]; var diff := (-jetzt.z).angle_to(-soll.z)
				ausgerichtet[i] = wi < 1.05 and diff < maxf(0.05, 9.0 * dt)
		if ausgerichtet[i]: armlage[i] = soll
		else:
			var a := Quaternion((armlage[i] as Basis).orthonormalized()); var z := Quaternion(soll.orthonormalized()); var an := a.angle_to(z)
			armlage[i] = Basis(a.slerp(z, 1.0 if dt <= 0.0 or an < 0.001 else minf(1.0, 9.0 * dt / an)))
		rueck[i] = lerpf(rueck[i], 0.0, 1.0 - exp(-9.0 * dt))
		var F := Transform3D(armlage[i], E + (armlage[i] as Basis).z * rueck[i])
		if waffe.has("arm%d" % i) and waffe["arm%d" % i].hieb > 0.0:      # Hieb: ausholen, von aussen oben nach innen unten durchziehen, zurueck
			var t := 1.0 - (waffe["arm%d" % i].hieb as float); var h := hiebwinkel(t)
			if bau["arm%d" % i] != "klinge": F.origin -= F.basis.z * fauststoss(t) * s; h = Vector2.ZERO
			F.basis = F.basis * Basis(Vector3.UP, x * h.x) * Basis(Vector3.RIGHT, h.y)
		var weg := ab.has("arm%d" % i)
		_setze("arm%d" % i, A, weg); _setze("unterarm%d" % i, F, weg)
		if nr.has("dreh%d" % i):
			laufdreh[i] = fposmod(laufdreh[i] + laufv[i] * dt, TAU)
			if not waffe.has("arm%d" % i) or seit_schuss > 0.3: laufv[i] = move_toward(laufv[i], 0.0, dt * 30.0)
			_setze("dreh%d" % i, F * Transform3D(Basis(Vector3.FORWARD, laufdreh[i]), Vector3.ZERO), weg)
		if nr.has("schulter%d" % i):
			var ks: int = nr["schulter%d" % i]
			_setze("schulter%d" % i, Rr * ruhe[ks] * Transform3D(Basis(Vector3.RIGHT, 0.10 if bau["schulter%d" % i] == "raketen" else 0.0), Vector3.ZERO), ab.has("schulter%d" % i))
	for i in L.size():
		if sk: sk.set_bone_pose_position(i, L[i].origin); sk.set_bone_pose_rotation(i, L[i].basis.get_rotation_quaternion()) if not versteckt.has(i) else null; sk.set_bone_pose_scale(i, Vector3.ONE * (0.0001 if versteckt.has(i) else 1.0))

var versteckt := {}
func _setze(name: String, t: Transform3D, weg := false) -> void:
	var i: int = nr[name]; L[i] = t
	if weg: versteckt[i] = true
	else: versteckt.erase(i)

# Schrittfolge: ein stehender Fuss bleibt fest in der Welt, bis er wieder abhebt
func _schritte(dt: float, tempo: float) -> void:
	if dt <= 0.0: return
	var n := fuss.size(); var s: float = masse.s * gr
	var weit: float = (masse.hy * 0.98 if n == 2 else 1.75 * masse.s) * gr      # Weg des Rumpfs, waehrend ein Fuss steht
	var gleitet := stoss > 0.0 and not tot
	if gleitet:      # Duesenstoss: Fuesse knapp ueber dem Boden mitgezogen
		for i in n:
			var f: Dictionary = fuss[i]; var z := _heim(i) - stoss_ri * 0.55 * s; f.p = (f.p as Vector3).lerp(z + Vector3(0, 0.30 * s, 0), 1.0 - exp(-22.0 * dt)); f.steht = false; f.von = f.p; f.u = 0.0; f.yaw = lerp_angle(f.yaw, kurs, 1.0 - exp(-12.0 * dt)); f.yv = f.yaw; f.frei = true
		return
	if tempo > 0.8:
		ph = fposmod(ph + dt * tempo / (weit * 2.0), 1.0); var tst := weit / tempo
		for i in n:
			var f: Dictionary = fuss[i]; var q := fposmod(ph + (0.5 if (i % 2 == 1) != (i >= 2) else 0.0), 1.0)
			if q < 0.5:
				if not f.steht: _auf(f, _heim(i) + v * tst * (0.5 - q))
				if (f.p as Vector3).distance_to(_heim(i)) > weit * 0.85: f.steht = false; f.von = f.p; f.yv = f.yaw; f.not = 0.12     # zu weit weg: Notschritt
			else:
				if f.steht: f.steht = false; f.von = f.p; f.yv = f.yaw; f.u = 0.0; f.not = 0.0
			if not f.steht:
				var u := (q - 0.5) * 2.0
				if q < 0.5: u = 1.0
				var z := _heim(i) + v * tst * (0.5 + (1.0 - u) * 0.5); var e := u * u * (3.0 - 2.0 * u)
				if f.get("frei", false): f.von = (f.von as Vector3).lerp(z, 0.0); f.frei = false
				f.p = (f.von as Vector3).lerp(z, e); f.p.y = sin(u * PI) * 0.62 * s * clampf(tempo / 6.0, 0.35, 1.0) + maxf(0.0, (f.von as Vector3).y) * (1.0 - e); f.yaw = lerp_angle(f.yv, kurs, e); f.u = u
	else:      # Stand: hoechstens ein Fuss setzt um
		var laeuft := false
		for f in fuss:
			if not f.steht: laeuft = true
		for i in n:
			var f: Dictionary = fuss[i]; var h := _heim(i)
			if f.steht and not laeuft and ((f.p as Vector3).distance_to(h) > 0.45 * s or absf(angle_difference(f.yaw, kurs)) > 0.5): f.steht = false; f.von = f.p; f.yv = f.yaw; f.u = 0.0; laeuft = true
			elif not f.steht:
				if f.u >= 0.99: f.u = 0.0; f.von = f.p; f.yv = f.yaw
				f.u = minf(1.0, f.u + dt / 0.26); var e: float = f.u * f.u * (3.0 - 2.0 * f.u)
				f.p = (f.von as Vector3).lerp(h, e); f.p.y = sin(f.u * PI) * 0.3 * s + maxf(0.0, (f.von as Vector3).y) * (1.0 - e); f.yaw = lerp_angle(f.yv, kurs, e)
				if f.u >= 1.0: _auf(f, h)

func _auf(f: Dictionary, wo: Vector3) -> void:
	if (f.p as Vector3).distance_to(wo) > 0.6 * gr: wo = f.p       # nie springen: dort aufsetzen, wo der Fuss gerade ist
	f.p = Vector3(wo.x, 0, wo.z); f.steht = true; f.yaw = f.yaw; f.u = 0.0; schritt.emit(f.p, masse.s * gr)

func _beine(U: Transform3D, gi: Transform3D) -> void:
	var s: float = masse.s; var n := fuss.size()
	for i in n:
		var f: Dictionary = fuss[i]; var a: Vector3 = gi * (f.p as Vector3); var x := -1.0 if i % 2 == 0 else 1.0
		var kipp := 0.0; var kf: float = masse.get("kipp", 1.0)
		if not f.steht and n == 2: kipp = -0.45 * sin(minf(f.u * 1.6, 1.0) * PI) if stoss <= 0.0 else -0.35
		a.y += masse.fy; var h: Vector3 = U * (masse.haft[i] as Vector3); var l1: float = masse.l; var l2: float = masse.get("l2", l1)
		var mx := (l1 + l2) * 0.997
		if h.distance_to(a) > mx: a = h + (a - h).normalized() * mx; a.y = maxf(a.y, masse.fy)
		if n == 2:
			var k := MechBau.knie(h, a, l1, l2, U.basis * (masse.get("knie", Vector3(0, 0, -1)) as Vector3))
			var o := Bau.zw(k, h); o.origin = h; var un := Bau.zw(a, k); un.origin = k
			_setze("ober%d" % i, o); _setze("unter%d" % i, un)
			_setze("fuss%d" % i, Transform3D(Basis(Vector3.UP, angle_difference(kurs, f.yaw)) * Basis(Vector3.RIGHT, kipp * kf), a))
		else:
			var ri := Vector3(a.x - h.x, 0, a.z - h.z).normalized(); var k := MechBau.knie(h, a, l1, l2, Vector3(0, 1, 0) + ri * 0.2)
			var G := Bau.zw(k, h, Vector3(0, 1, 0)); G.origin = h; var W := Bau.zw(a, k, ri); W.origin = k
			_setze("ober%d" % i, G); _setze("unter%d" % i, W); _setze("fuss%d" % i, Transform3D(Basis(), a))

# =============================================================== Trefferformen (Kapseln in der Welt): [Zone, a, b, Radius]
func formen() -> Array:
	var o := []; var g := global_transform; var s: float = masse.s; var r: float = masse.r; var R := L[nr.rumpf]
	for q in Trefferform.liste(bau.rahmen, "rumpf"): o.append(["rumpf", g * (R * (q[0] * r)), g * (R * (q[1] * r)), q[2] * r * gr])
	for i in 2:
		var z := "arm%d" % i
		if hat(z):
			var A := L[nr[z]]; var F := L[nr["unterarm%d" % i]]
			o.append([z, g * A.origin, g * F.origin, 0.30 * s * gr])
			for q in Trefferform.liste(bau.rahmen, "arm", -1.0 if i == 0 else 1.0): o.append([z, g * (A * (q[0] * s)), g * (A * (q[1] * s)), q[2] * s * gr])
			o.append([z, g * F.origin, g * (F * Vector3(0, 0, -1.7 * s)), 0.42 * s * gr])
			if Daten.ist_schild(bau[z]): o.append([z, g * (F * Vector3(0, 0.7 * s, -1.3 * s)), g * (F * Vector3(0, -0.8 * s, -1.3 * s)), 0.75 * s * gr])
		z = "schulter%d" % i
		if hat(z): var S := L[nr[z]]; o.append([z, g * S.origin, g * (S * Vector3(0, 0.1, -0.4 * s)), 0.62 * s * gr])
	match bau.unten:
		"zweibein", "vierbein":
			o.append(["unten", g * (L[nr.unten] * Vector3(0, -0.2 * s, 0)), g * L[nr.unten].origin, 0.6 * r * gr])
			for i in fuss.size():
				var h := L[nr["ober%d" % i]].origin; var k := L[nr["unter%d" % i]].origin; var a := L[nr["fuss%d" % i]].origin
				o.append(["unten", g * h, g * k, 0.44 * s * gr]); o.append(["unten", g * k, g * a, 0.44 * s * gr])
		_ when masse.has("beinform"):
			for q in masse.beinform: o.append(["unten", g * (q[0] as Vector3), g * (q[1] as Vector3), q[2] * gr])
		_:
			for x in [-1.0, 0.0, 1.0]:
				var y: float = (0.85 if x != 0.0 else 1.25) * masse.get("ks", s); o.append(["unten", g * Vector3(x * masse.kx, y, -1.5 * masse.get("ks", s)), g * Vector3(x * masse.kx, y, 1.5 * masse.get("ks", s)), 0.72 * masse.get("ks", s) * gr])
	return o

# Strecke a-b gegen alle Formen: [Zone, Ort, Abstand] oder leer
func strahl(a: Vector3, b: Vector3, dick := 0.0) -> Array:
	var best := []; var d := (b - a).normalized(); var lang := a.distance_to(b)
	for f in formen():
		var q := Geometry3D.get_closest_points_between_segments(a, b, f[1], f[2]); var ab_: float = q[0].distance_to(q[1]); var r: float = f[3] + dick
		if ab_ >= r: continue
		var t := clampf(a.distance_to(q[0]) - sqrt(r * r - ab_ * ab_), 0.0, lang)
		if best.is_empty() or t < best[2]: best = [f[0], a + d * t, t]
	return best

# Schildstand fuer die Anzeige: 0..1, -1 = kein Schild
func schirm() -> float: return huelle / huelle_voll if huelle_voll > 0.0 else (schild / w.schild_voll if hat_schild() >= 0 else -1.0)
func schirm_bricht() -> bool: return huelle_kaputt > 0.0 if huelle_voll > 0.0 else schild_kaputt > 0.0
# Huellschild am Netz zeigen (steckt im Lack-Shader, kostet keinen Aufruf)
var _hzuletzt := -1.0
func huellbild(f: Color) -> void:
	if huelle_voll <= 0.0 or sk == null: return
	var a := 0.0 if huelle <= 0.0 or tot else 0.16 + 0.22 * huelle / huelle_voll + 0.35 * huelltreffer.w
	if absf(a - _hzuletzt) < 0.002: return
	_hzuletzt = a; var n := sk.get_node("Netz") as MeshInstance3D; n.set_instance_shader_parameter("huelle", Color(f.r, f.g, f.b, a)); n.set_instance_shader_parameter("huelltreffer", huelltreffer)

# Schildflaeche in der Welt: Mitte und Richtung
func schildlage() -> Transform3D:
	var c := global_position + Vector3(0, rumpfhoehe(), 0); return Transform3D(Basis(Vector3.UP, rumpf), c)
func schild_deckt(von: Vector3) -> bool:
	if not schild_an: return false
	var d := von - global_position; d.y = 0.0; return d.normalized().dot(vorn()) > (-0.35 if Daten.kniff(bau) == "breitschild" else 0.42)
