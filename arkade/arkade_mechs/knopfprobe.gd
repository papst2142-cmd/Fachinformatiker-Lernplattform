# Probe aller Knoepfe (MX-W26, AE-64, ARK-95): bedient jeden sichtbaren Knopf, Regler und das Namensfeld in jedem Zustand wirklich, mit Maus, Controller oder Finger.
# Die Knoepfe sucht sie selbst auf dem Bildschirm; steht einer nicht in _soll(), ist das ein Fehler, so faellt auch ein neuer Knopf auf. Nach jedem Druck wird
# der ganze Zustand verglichen, nicht nur die erwartete Wirkung. Umgebung: GERAET=maus|controller (mit --touch: finger|controller), PLATZ=rahmen,arm0,...
extends Node
const Daten = preload("res://arkade/arkade_mechs/daten.gd")
var p: Node      # die Probe mit den Eingabe-Hilfen
var m: Node
var geraet := "maus"
var fehler := []
var gedrueckt := {}      # Bereich -> Zahl der Drucke
var klassen := {}      # vorgekommene Zustaende der Teile
func _init(probe: Node) -> void: p = probe; m = probe.m
func beginnen() -> void:
	geraet = OS.get_environment("GERAET") if OS.has_environment("GERAET") else ("finger" if m.wirt.Finger() else "maus")
	if geraet == "controller":
		if m.wirt.Finger(): m.wirt.TabletProbe(true)
		else: m.wirt.GamepadProbe(true, false)
		for q in 6: p._achse(q, 0.0)
	elif geraet == "finger": p._tipp(9, Vector2(900, 500), true); p._tipp(9, Vector2(900, 500), false)
	await p._warte(3)

# ---------------------------------------------------------------- Eingabe
func _ort(b: Control, x := 0.5) -> Vector2: return b.get_global_transform_with_canvas() * Vector2(b.size.x * x, b.size.y * 0.5)
func _klick(o: Vector2) -> void:
	var q: Vector2 = get_tree().root.get_final_transform() * o; var b := InputEventMouseMotion.new(); b.position = q; b.global_position = q; Input.parse_input_event(b); await p._warte(1)
	for an in [true, false]: var e := InputEventMouseButton.new(); e.button_index = MOUSE_BUTTON_LEFT; e.position = q; e.global_position = q; e.pressed = an; e.button_mask = MOUSE_BUTTON_MASK_LEFT if an else 0; Input.parse_input_event(e); await p._warte(1)
	await p._warte(1)
func druecken(b: Control, x := 0.5) -> bool:      # false: mit diesem Geraet nicht zu erreichen
	if geraet == "controller": return await p._hin(b)
	var o := _ort(b, x)
	if not get_viewport().get_visible_rect().has_point(o): return false
	if geraet == "maus": await _klick(o)
	else: p._tipp(6, o, true); await p._warte(2); p._tipp(6, o, false); await p._warte(2)
	return true

# ---------------------------------------------------------------- Zustand
func _tafel() -> Array:      # [Art, Nummer] der offenen Arena-Tafel
	var h = m.hangar
	if h == null or h.arena_tafel == null: return ["", -1]
	for b in h.arena_tafel.find_children("kampf*", "Button", true, false): return ["gegner", int(str(b.name).trim_prefix("kampf"))]
	return ["liste", h.liste_nr]
func ist() -> Dictionary:
	var d: Dictionary = m.stand.d; var o := {tafel = m.menue.name if m.menue else &"", kampf = m.kampf.nummer if m.kampf else -1, kronen = d.kronen, stahl = d.stahl, kupfer = d.kupfer, bau = d.bau.duplicate(), lager = d.lager.duplicate(), optionen = d.optionen.duplicate(), name = d.name, steht = get_tree().paused, siege = d.siege}
	o.arena = _tafel(); o.platz = m.hangar.platz if m.hangar else ""; o.wahl = m.hangar.wahl if m.hangar else ""; return o
func alle() -> Array:      # was gerade zu sehen und zu bedienen ist; liegt eine Tafel darueber, nur sie
	var w: Node = m.menue if m.menue else (m.hangar.arena_tafel if m.hangar and m.hangar.arena_tafel else (m.hangar.oben if m.hangar else null)); var o := []
	if w == null: return o
	for b in w.find_children("*", "Control", true, false): if (b is BaseButton or b is Slider or b is LineEdit) and b.is_visible_in_tree() and not b.is_queued_for_deletion(): o.append(b)
	return o
func name_von(b: Control) -> String:
	if m.hangar and m.hangar.knoepfe.values().has(b): return "Platz " + m.hangar.knoepfe.find_key(b)
	var n := str(b.name)
	if n.begins_with("k_"): return "Karte " + n.trim_prefix("k_").replace("leer", "")
	if b is LineEdit: return "Name"
	if b is Slider: return (b.get_parent().get_child(0) as Label).text
	if m.hangar and b == m.hangar.einbau: return "Einbau"
	return str(b.text)
# Was der Druck bewirken muss; null = der Knopf steht nicht in der Liste
func _soll(b: Control, z: Dictionary) -> Variant:
	var s := z.duplicate(true); var n := name_von(b); var h = m.hangar
	if z.tafel == &"Pause":
		match n:
			"Weiter": s.tafel = &""; s.steht = false; return s
			"normal": s.optionen.umkehr = false; return s
			"umgekehrt": s.optionen.umkehr = true; return s
			"Kampf abbrechen, zurück in die Werkstatt": s.tafel = &""; s.steht = false; s.kampf = -1; s.platz = "rahmen"; s.wahl = z.bau.rahmen; return s
		return null
	if z.tafel == &"Start": if n == "In die Werkstatt": s.tafel = &""; return s
	if z.tafel == &"Ergebnis":
		if n == "Noch einmal": s.tafel = &""; return s
		if n == "In die Werkstatt": s.tafel = &""; s.kampf = -1; s.platz = "rahmen"; s.wahl = z.bau.rahmen; return s
		return null
	if z.tafel != &"": return null
	if z.arena[0] != "":
		var i := b.get_index()
		if n == "Zurück": s.arena = ["", -1]
		elif n == "Bestenliste": s.arena = ["liste", h.liste_nr]
		elif n == "Gegner": s.arena = ["gegner", clampi(h.gegner_nr if h.gegner_nr >= 0 else z.siege, 0, 9)]
		elif str(b.name).begins_with("gegner") or (z.arena[0] == "liste" and b.get_parent() is VBoxContainer): s.arena[1] = i
		elif n == "Kämpfen" and z.arena[1] <= z.siege: s.kampf = z.arena[1]; s.arena = ["", -1]; s.platz = ""; s.wahl = ""
		elif n == "Gesperrt" and z.arena[1] > z.siege: pass
		else: return null
		return s
	if n.begins_with("Platz "): s.platz = n.trim_prefix("Platz "); s.wahl = z.bau[s.platz]; return s
	if n.begins_with("Karte "): s.wahl = n.trim_prefix("Karte "); return s
	if n == "Zur Arena": s.arena = ["gegner", clampi(h.gegner_nr if h.gegner_nr >= 0 else z.siege, 0, 9)]; s.wahl = z.bau[z.platz]; return s
	if n == "Pause": s.tafel = &"Pause"; s.steht = true; return s
	if n == "Einbau":
		var k := art(z)
		if k in ["Lager", "kaufen"]:
			if k == "kaufen":
				var t := Daten.teil(z.platz, z.wahl); s.kronen -= t.k; s.stahl -= t.s; s.kupfer -= t.get("c", 0); var l: String = Daten.GRUPPE[z.platz] + ":" + z.wahl; s.lager[l] = s.lager.get(l, 0) + 1
			s.bau = m.stand.plan(z.platz, z.wahl)
		return s
	return null
# Zustand des gewaehlten Teils, aus Preis, Kasse und Bauplan selbst gerechnet (nicht aus dem Knopf gelesen)
func art(z: Dictionary) -> String:
	if z.bau[z.platz] == z.wahl: return "eingebaut"
	var plan: Dictionary = m.stand.plan(z.platz, z.wahl); var t := Daten.teil(z.platz, z.wahl)
	if z.platz != "rahmen" and not Daten.passt(z.platz, z.wahl, z.bau.rahmen): return "passt nicht an den Rahmen"
	var w := Daten.werte(plan)
	if not w.motor_passt: return "Motor zu gross"
	if w.rest < 0: return "Energie fehlt"
	if Daten.frei(z.lager, z.bau, z.platz, z.wahl): return "Lager"
	return "kaufen" if z.kronen >= t.k and z.stahl >= t.s and z.kupfer >= t.get("c", 0) else "Geld fehlt"

# ---------------------------------------------------------------- ein Druck mit Vergleich
func _falsch(was: String) -> void: if fehler.size() < 400: fehler.append(was)
func wo(z: Dictionary) -> String: return "%s%s %s/%s" % [z.tafel, z.arena, z.platz, z.wahl]
func druck(b: Control, bereich: String) -> bool:
	var z := ist(); var n := name_von(b); var s = _soll(b, z); var aus: bool = b is BaseButton and b.disabled; var ar := art(z) if n == "Einbau" else ""
	gedrueckt[bereich] = gedrueckt.get(bereich, 0) + 1
	if s == null: _falsch("%s: Knopf ohne Eintrag (%s)" % [n, wo(z)]); return false
	if n == "Einbau":
		var text: String = {eingebaut = "Eingebaut", Lager = "Einbauen"}.get(ar, "Einbauen" if Daten.frei(z.lager, z.bau, z.platz, z.wahl) else "Kaufen und einbauen"); klassen[ar] = klassen.get(ar, 0) + 1
		if aus != (ar not in ["Lager", "kaufen"]) or b.text != text: _falsch("Einbau bei '%s': gesperrt %s, Text '%s' (%s)" % [ar, aus, b.text, wo(z)])
		if ar not in ["eingebaut", "Lager", "kaufen"] and m.stand.hindernis(z.platz, z.wahl) == "": _falsch("Einbau gesperrt ohne Grund in der Tafel (%s)" % wo(z))
	elif aus and n != "Gesperrt": _falsch("%s ist gesperrt (%s)" % [n, wo(z)])
	if not await druecken(b): _falsch("%s nicht zu erreichen (%s)" % [n, wo(z)]); return false
	if s.kampf != z.kampf: await p._warte(6)
	if n == "Noch einmal": await p._warte(6); if m.kampf == null or m.kampf.phase != "tor": _falsch("Noch einmal: kein neuer Kampf")
	var j := ist()
	for q in s: if s[q] != j[q]: _falsch("%s (%s): %s ist %s statt %s" % [n, wo(z), q, j[q], s[q]]); return false
	return true
func finde(n: String) -> Control:
	for b in alle(): if name_von(b) == n: return b
	return null
func druck_auf(n: String, bereich: String) -> bool:
	var b := finde(n)
	if b == null: _falsch("%s nicht zu sehen (%s)" % [n, wo(ist())]); return false
	return await druck(b, bereich)

# ---------------------------------------------------------------- Werkstatt: jeder Platz, jede Karte, jeder Zustand des Teils
func werkstatt(plaetze: Array, bau := "") -> void:
	m.werkstatt(); await p._warte(3); var h = m.hangar
	for kasse in ["leer", "voll", "Lager"]:      # Lager: alles gekauft, was in "voll" ging
		if kasse == "leer":
			m.stand.neu(); m.stand.d.kronen = 0; m.stand.d.stahl = 0; m.stand.d.kupfer = 0
			if bau: m.stand.d.bau = p.BAUTEN[bau].duplicate(true)
		if kasse == "voll": m.stand.d.kronen = 900000; m.stand.d.stahl = 9000; m.stand.d.kupfer = 9000
		for pl in plaetze:
			await druck_auf("Platz " + pl, "Plaetze")
			for k in Daten.waehlbar(Daten.GRUPPE[pl], m.stand.d.bau.rahmen, pl).keys():
				if finde("Karte " + k) == null: _falsch("Karte %s fehlt (%s)" % [k, pl]); continue
				await druck_auf("Karte " + k, "Karten"); var a := art(ist())
				for b in alle().map(name_von):      # bei jeder gewaehlten Karte alle anderen Knoepfe
					if b == "Einbau" or b.begins_with("Karte "): continue
					await druck_auf(b, "andere Knoepfe je Karte")
					if m.hangar.arena_tafel: await druck_auf("Zurück", "Arena")
					if m.menue: await druck_auf("Weiter", "Pause")
					if h.platz != pl: h._platz(pl, false)
					h._waehlen(k); await p._warte(1)
				var d: float = h.dreh; gedrueckt["Drehen"] = gedrueckt.get("Drehen", 0) + 1
				if geraet == "maus": await _ziehen()
				else: await p._drehen(geraet == "finger")
				if absf(h.dreh - d) < 5.0: _falsch("Mech drehen geht nicht (%s)" % wo(ist()))
				await druck_auf("Einbau", "Einbauen")
				if a in ["Lager", "kaufen"]: await druck_auf("Einbau", "Einbauen")      # direkt noch einmal: darf nicht doppelt kaufen
func _ziehen() -> void:
	var o: Vector2 = get_tree().root.get_final_transform() * Vector2(960, 520)
	for an in [true, false]:
		var e := InputEventMouseButton.new(); e.button_index = MOUSE_BUTTON_LEFT; e.position = o; e.global_position = o; e.pressed = an; Input.parse_input_event(e); await p._warte(1)
		if an: for i in 10: o.x += 12; var b := InputEventMouseMotion.new(); b.position = o; b.global_position = o; b.relative = Vector2(12, 0); b.button_mask = MOUSE_BUTTON_MASK_LEFT; Input.parse_input_event(b); await p._warte(1)

# ---------------------------------------------------------------- Arena: jeder Gegner frei und gesperrt, jede Liste, jeder Kampf beginnt
func arena() -> void:
	m.stand.neu(); m.werkstatt(); await p._warte(3); var h = m.hangar
	for siege in [0, 4, 10]:
		m.stand.d.siege = siege; h.gegner_nr = -1; await druck_auf("Zur Arena", "Arena")
		for i in 10:
			await druck(h.arena_tafel.find_child("gegner%d" % i, true, false), "Gegner")
			if i > siege: await druck_auf("Gesperrt", "Gegner")
			await druck_auf("Bestenliste", "Arena"); await druck_auf("Gegner", "Arena"); await druck_auf("Zurück", "Arena"); await druck_auf("Zur Arena", "Arena")
		await druck_auf("Bestenliste", "Arena")
		for i in 11:
			var l := alle().filter(func(b): return b.get_parent() is VBoxContainer); await druck(l[i], "Bestenliste")
			await druck_auf("Gegner", "Arena"); await druck_auf("Bestenliste", "Arena"); await druck_auf("Zurück", "Arena"); await druck_auf("Zur Arena", "Arena"); await druck_auf("Bestenliste", "Arena")
		await druck_auf("Zurück", "Arena")
func kaempfe() -> void:      # "Kaempfen" bei jedem Gegner, Pause im Einmarsch und im Kampf, abbrechen
	m.stand.neu(); m.stand.d.siege = 10; m.werkstatt(); await p._warte(3)
	for i in 10:
		await druck_auf("Zur Arena", "Arena"); await druck(m.hangar.arena_tafel.find_child("gegner%d" % i, true, false), "Gegner"); await druck_auf("Kämpfen", "Kampf beginnen")
		if m.kampf == null: m.werkstatt(); await p._warte(4); continue
		if i % 2: m.kampf.phase = "kampf"
		await pausentaste(true); await druck_auf("Weiter", "Pause"); await pausentaste(true); await druck_auf("Kampf abbrechen, zurück in die Werkstatt", "Pause"); await p._warte(3)
func pausentaste(auf: bool) -> void:
	for an in [true, false]:
		if geraet == "finger": p._druck("pause", an)
		elif geraet == "controller": p._pad(JOY_BUTTON_START, an)
		else: _taste(KEY_ESCAPE, an)
		await p._warte(2)
	if (m.menue != null and m.menue.name == "Pause") != auf or get_tree().paused != auf: _falsch("Pausentaste: Tafel %s (%s)" % ["auf" if m.menue else "zu", wo(ist())])
func _taste(t: int, an: bool, zeichen := 0) -> void: var e := InputEventKey.new(); e.keycode = t; e.physical_keycode = t; e.unicode = zeichen if an else 0; e.pressed = an; Input.parse_input_event(e)

# ---------------------------------------------------------------- Pause: Regler an beide Enden, Umkehr hin und her, Weiter, Beenden
func pause(im_kampf: bool) -> void:
	m.stand.neu(); m.werkstatt(); await p._warte(3)
	if im_kampf: m.kaempfen(0); await p._warte(8); await pausentaste(true)
	else: await druck_auf("Pause", "Pause")
	var o: Dictionary = m.stand.d.optionen
	for r in [["Lautstärke", "laut"], ["Maus und Stick", "maus"]]:
		for q in [[0.03, true], [0.97, false], [0.5, true]]:
			var s := finde(r[0]) as Slider; gedrueckt["Pause"] = gedrueckt.get("Pause", 0) + 1; var vor: float = o[r[1]]
			if geraet == "controller":
				if not await p._hin(s, false): _falsch("%s nicht zu erreichen" % r[0]); continue
				for i in 60: if (s.value > (s.min_value + s.max_value) * 0.5 if q[0] == 0.5 else (s.value > s.min_value if q[1] else s.value < s.max_value)): p._pad(JOY_BUTTON_DPAD_LEFT if q[1] else JOY_BUTTON_DPAD_RIGHT, true); await p._warte(1); p._pad(JOY_BUTTON_DPAD_LEFT if q[1] else JOY_BUTTON_DPAD_RIGHT, false); await p._warte(1)
			else: await druecken(s, q[0])
			if is_equal_approx(vor, o[r[1]]) or not is_equal_approx(o[r[1]], s.value) or absf((s.value - s.min_value) / (s.max_value - s.min_value) - q[0]) > 0.08: _falsch("%s: %.2f, Regler %.2f, soll bei %.0f %%" % [r[0], o[r[1]], s.value, q[0] * 100])
	for n in ["umgekehrt", "normal", "normal", "umgekehrt"]: await druck_auf(n, "Pause")
	await druck_auf("Weiter", "Pause")
	if geraet != "finger": await pausentaste(true); await pausentaste(false)
	else:      # Zurueck-Geste am Tablet: auf, zu und in der Arena-Tafel einen Schritt
		for auf in [true, false]: m.notification(NOTIFICATION_WM_GO_BACK_REQUEST); await p._warte(2); if (m.menue != null) != auf: _falsch("Zurueck-Geste: Pause %s" % m.menue)
		if not im_kampf: await druck_auf("Zur Arena", "Arena"); m.notification(NOTIFICATION_WM_GO_BACK_REQUEST); await p._warte(2); if m.hangar.arena_tafel: _falsch("Zurueck-Geste schliesst die Gegnerwahl nicht")
	if geraet == "controller":      # B geht ueberall einen Schritt zurueck
		m.pausieren(); await p._warte(3); p._pad(JOY_BUTTON_B, true); await p._warte(2); p._pad(JOY_BUTTON_B, false); await p._warte(2)
		if m.menue != null: _falsch("Pause: B schliesst sie nicht"); await druck_auf("Weiter", "Pause")
func starttafel() -> void:
	for q in [["Ada", "Ada"], ["   ", "Hagen Voss"]]:
		m.stand.neu(); m.werkstatt(); m.start_tafel(); await p._warte(4); var e := finde("Name") as LineEdit; gedrueckt["Start"] = gedrueckt.get("Start", 0) + 1
		if not (await p._hin(e) if geraet == "controller" else await druecken(e)) or get_viewport().gui_get_focus_owner() != e: _falsch("Namensfeld nicht zu erreichen")
		e.select_all()
		for c in q[0]: _taste(KEY_A, true, c.unicode_at(0)); await p._warte(1); _taste(KEY_A, false); await p._warte(1)
		if e.text != q[0]: _falsch("Namensfeld: '%s' statt '%s'" % [e.text, q[0]])
		var b := finde("In die Werkstatt")
		if not await druecken(b) or m.menue != null or m.stand.d.name != q[1]: _falsch("Starttafel: Name '%s' statt '%s', Tafel %s" % [m.stand.d.name, q[1], m.menue])
		gedrueckt["Start"] += 1
func beenden(im_kampf: bool) -> void:      # letzter Druck: danach ist das Spiel zu
	m.stand.neu(); m.werkstatt(); await p._warte(3)
	if im_kampf: m.kaempfen(0); await p._warte(8); await pausentaste(true)
	else: await druck_auf("Pause", "Pause")
	var b := finde("Spiel beenden"); gedrueckt["Beenden"] = 1; b.pressed.connect(func(): p.knopfende(self))      # gleich nach dem Beenden, denn danach nimmt die Grundlage das Spiel samt dieser Probe heraus
	if not await druecken(b): _falsch("Spiel beenden nicht zu erreichen")
	p.knopfende(self)

# ---------------------------------------------------------------- Ergebnis nach Sieg und Niederlage
func ergebnis() -> void:
	for sieg in [true, false]:
		for n in ["Noch einmal", "In die Werkstatt"]:
			m.stand.neu(); m.kaempfen(0); await p._warte(8); var k = m.kampf; k.phase = "kampf"; await p._warte(20); var opfer = k.gegner if sieg else k.spieler; opfer.zonen.rumpf[0] = 1.0; opfer.schild = 0.0; k._trifft(opfer, "rumpf", 99.0, Vector3.ZERO, Vector3.FORWARD, k.spieler if sieg else k.gegner, "kanone")
			var t := 0
			while m.menue == null and t < 1800: t += 1; await p._warte(1)
			if m.menue == null: _falsch("Ergebnistafel kommt nicht"); return
			for b in alle(): if not b.disabled: _falsch("Ergebnis: %s sofort scharf" % b.text)
			await p._warte(70); await druck_auf(n, "Ergebnis"); await p._warte(4)

# ---------------------------------------------------------------- Kampf: jede Taste, wenn es nichts auszuloesen gibt oder das Teil gerade nicht kann
func _halte(n: String, bilder: int) -> void:
	var e: Variant = n
	if geraet != "finger":
		for q in InputMap.action_get_events(m.aktion(n)): if (q is InputEventJoypadButton or q is InputEventJoypadMotion) == (geraet == "controller"): e = q; break
	elif p._taste(n).x < 0.0: return      # am Tablet ist der Knopf dann gar nicht da
	p._druck(e, true); await p._warte(bilder); p._druck(e, false); await p._warte(3)
func kampf() -> void:
	var ohne: Dictionary = Daten.START.bau.duplicate(true); ohne.arm0 = ""; ohne.schulter0 = ""; ohne.schulter1 = ""; var eine: Dictionary = p.BAUTEN.titan1.merged({arm0 = "schild", schulter0 = "", schulter1 = "raketen"}, true); var zwei: Dictionary = eine.merged({schulter0 = "moerser"}, true)
	for bau in [ohne, eine, zwei]:
		m.stand.neu(); m.stand.d.bau = bau.duplicate(true); m.kaempfen(0); await p._warte(8); var k = m.kampf; var sp = k.spieler; k.ki.d = k.ki.d.duplicate(); k.ki.d.pause = 999.0; k.ki.t = 999.0; k.ki.d.feuer = 0.0; var was := "%d Schultern" % int(int(bau.schulter0 != "") + int(bau.schulter1 != ""))
		var s0: int = sp.gefeuert; await _halte("feuer", 20); await _halte("feuer2", 20); if sp.gefeuert != s0: _falsch("Einmarsch: es wird geschossen")
		await _halte("einheit", 3); if sp.einheit_an > 0.0: _falsch("Einmarsch: Einheit laeuft")
		k.phase = "kampf"
		for q in [["feuer", true], ["feuer2", bau.schulter1 != ""]]:
			s0 = sp.gefeuert; sp.hitze = 0.0; await _halte(q[0], 90); gedrueckt["Kampf"] = gedrueckt.get("Kampf", 0) + 1; if (sp.gefeuert > s0) != q[1]: _falsch("%s, %s: geschossen %s" % [was, q[0], sp.gefeuert > s0])
		var w0: int = sp.schulterwahl; await _halte("wechsel", 2); if (sp.schulterwahl != w0) != (bau.schulter0 != "" and bau.schulter1 != ""): _falsch("%s: Wechsel %d -> %d" % [was, w0, sp.schulterwahl])
		sp.einheit = 40.0; await _halte("einheit", 3); if sp.einheit_an > 0.0: _falsch("Einheit loest mit 40 von 100 aus")
		sp.einheit = 100.0; await _halte("einheit", 3); if sp.einheit_an <= 0.0: _falsch("Einheit loest voll nicht aus")
		sp.stoss_vorrat = 0; sp.stoss_pause = 9.0; await _halte("stoss", 2); if sp.stoss > 0.0: _falsch("Ausweichen ohne Vorrat")
		sp.stoss_vorrat = 1; await _halte("stoss", 2); if sp.stoss <= 0.0: _falsch("Ausweichen mit Vorrat geht nicht")
		for t in 2: var inn: bool = k.innen; await _halte("sicht", 3); if k.innen == inn: _falsch("Sicht wechselt nicht")
		gedrueckt["Kampf"] += 9
		await pausentaste(true); s0 = sp.gefeuert; if geraet != "finger": await _halte("feuer", 20); if sp.gefeuert != s0: _falsch("Pause: es wird geschossen")
		if m.menue == null: _falsch("Pause: Feuer schliesst die Tafel"); continue
		await druck_auf("Weiter", "Pause"); await druck_ende()
func druck_ende() -> void:      # nach der Entscheidung geht keine Pause mehr auf
	var k = m.kampf; k.gegner.zonen.rumpf[0] = 1.0; k.gegner.schild = 0.0; k._trifft(k.gegner, "rumpf", 99.0, Vector3.ZERO, Vector3.FORWARD, k.spieler, "kanone"); await p._warte(2)
	if k.phase != "ende": _falsch("Gegner nicht besiegt"); return
	await _halte("pause", 2); if m.menue != null and m.menue.name == "Pause": _falsch("Pause geht nach der Entscheidung auf")

# ---------------------------------------------------------------- Gegenprobe: ein absichtlich kaputter Knopf muss auffallen, und nur er
func gegenprobe() -> Array:      # [[was, gefunden, Funde]]
	var o := []
	var faelle := [["Arena gesperrt", "Zur Arena", func(h): h.oben.get_node("Arena").disabled = true],
		["Einbau immer gesperrt", "Einbau", func(h): h.einbau.draw.connect(func(): h.einbau.disabled = true)],
		["Platz Motor tut nichts, sobald ein anderes Teil gewaehlt ist (Art des Fehlers aus Aeterna A)", "Platz motor", func(h):
			for c in h.knoepfe.motor.pressed.get_connections(): h.knoepfe.motor.pressed.disconnect(c.callable)
			h.knoepfe.motor.pressed.connect(func(): if h.wahl == m.stand.d.bau[h.platz]: h._platz("motor"))],
		["unsichtbare Flaeche ueber Einbau, mit dem Controller nicht erreichbar", "Einbau", func(h): h.einbau.focus_mode = Control.FOCUS_NONE; var c := Control.new(); c.size = h.einbau.size; h.einbau.add_child(c)],
		["neuer Knopf ohne Eintrag", "Neu", func(h): var b := Button.new(); b.text = "Neu"; b.position = Vector2(700, 400); b.size = Vector2(120, 60); h.oben.add_child(b)]]
	for f in faelle:
		fehler = []; if m.hangar: m.hangar.queue_free(); m.hangar = null
		m.werkstatt(); await p._warte(3); f[2].call(m.hangar); await werkstatt(["panzer"])
		var fremd := fehler.filter(func(t): return not t.begins_with(f[1])); o.append([f[0], not fehler.is_empty() and fremd.is_empty(), "%d Funde, z. B. %s%s" % [fehler.size(), fehler[0] if not fehler.is_empty() else "keiner", "; fremd: " + fremd[0] if not fremd.is_empty() else ""]])
	fehler = []; return o
