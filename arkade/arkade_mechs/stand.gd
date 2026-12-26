# Spielstand: eine Datei, unbekannte Felder bleiben erhalten.
class_name Stand
extends RefCounted
const FORMAT := 1
var ort := "user://stand.json"
var d := {}
func _init(pfad := "user://stand.json") -> void: ort = pfad; neu()
func neu() -> void: d = {format = FORMAT, kronen = Daten.START.kronen, stahl = Daten.START.stahl, kupfer = Daten.START.kupfer, bau = Daten.START.bau.duplicate(), lager = {}, siege = 0, zeiten = {"0": [], "1": [], "2": [], "3": []}, versuche = {}, leiter = 0.0, name = "Hagen Voss", optionen = {voll = true, maus = 1.0, laut = 0.8, grafik = 2, umkehr = false}}
func laden() -> void:
	if not FileAccess.file_exists(ort): return
	var q = JSON.parse_string(FileAccess.get_file_as_string(ort))
	if not (q is Dictionary) or int(q.get("format", 0)) != FORMAT:
		DirAccess.copy_absolute(ProjectSettings.globalize_path(ort), ProjectSettings.globalize_path(ort + ".alt")); return      # unlesbar: beiseite legen, nie loeschen
	var alt := d
	for k in q: d[k] = q[k]
	for k in alt.optionen: if not d.optionen.has(k): d.optionen[k] = alt.optionen[k]
	for p in Daten.PLAETZE:
		if not d.bau.has(p) or not Daten.TEILE[Daten.GRUPPE[p]].has(d.bau[p]): d.bau = Daten.START.bau.duplicate(); break
	if not Daten.werte(d.bau).geht or not Daten.waehlbar("rahmen").has(d.bau.rahmen) or Daten.umbau(d.bau, d.bau.rahmen) != d.bau: d.bau = Daten.START.bau.duplicate()
func sichern() -> void:
	var f := FileAccess.open(ort + ".neu", FileAccess.WRITE)
	if f == null: return
	f.store_string(JSON.stringify(d, " ")); f.close(); DirAccess.rename_absolute(ProjectSettings.globalize_path(ort + ".neu"), ProjectSettings.globalize_path(ort))
# Warum geht der Einbau nicht? Leer = geht
# So saehe der Bauplan mit diesem Teil aus; ein neuer Rahmen bringt seine Hauptwaffe mit
func plan(platz: String, k: String) -> Dictionary:
	if platz == "rahmen": return Daten.umbau(d.bau, k)
	var b: Dictionary = d.bau.duplicate(); b[platz] = k; return b
func hindernis(platz: String, k: String) -> String:
	var b := plan(platz, k); var w := Daten.werte(b)
	if platz != "rahmen" and Daten.fest(d.bau.rahmen, platz) not in ["", k]: return "Hier sitzt die Hauptwaffe, sie ist fest verbaut"
	if platz != "rahmen" and Daten.teil(platz, k).get("nur", d.bau.rahmen) != d.bau.rahmen: return "Passt nur an den Rahmen %s" % Daten.TEILE.rahmen[Daten.teil(platz, k).nur].n
	if platz != "rahmen" and not Daten.erlaubt(platz, k, d.bau.rahmen): return "Nicht am Rahmen %s: %s" % [Daten.rahmenname(d.bau.rahmen), Daten.teil(platz, k).warum]
	if not w.motor_passt: return "Motor Stufe %d passt nicht in den Rahmen %s" % [Daten.teil("motor", b.motor).stufe, Daten.teil("rahmen", b.rahmen).n]
	if w.rest < 0: return "Dem Motor fehlen %d Energie" % -w.rest
	if not Daten.frei(d.lager, d.bau, platz, k):
		var t := Daten.teil(platz, k); var f := []
		if d.kronen < t.k: f.append("%d Kronen" % (t.k - d.kronen))
		if d.stahl < t.s: f.append("%d Stahl" % (t.s - d.stahl))
		if d.kupfer < t.get("c", 0): f.append("%d Kupfer" % (t.c - d.kupfer))
		if not f.is_empty(): return "Es fehlen " + " und ".join(f)
	return ""
func einbauen(platz: String, k: String) -> bool:
	if hindernis(platz, k) != "": return false
	if not Daten.frei(d.lager, d.bau, platz, k):
		var t := Daten.teil(platz, k); d.kronen -= t.k; d.stahl -= t.s; d.kupfer -= t.get("c", 0)
		var n: String = Daten.GRUPPE[platz] + ":" + k; d.lager[n] = d.lager.get(n, 0) + 1
	d.bau = plan(platz, k); sichern(); return true
# Ergebnis eintragen; Rueckgabe {best, platz, neu}
func eintragen(e: Dictionary) -> Dictionary:
	d.kronen += e.kronen; d.stahl += e.stahl; d.kupfer += e.kupfer; var n := str(e.nummer); d.versuche[n] = int(d.versuche.get(n, 0)) + 1; var r := {}
	if d.siege < 3: d.leiter += e.zeit            # ganze Leiter: Fehlversuche zaehlen mit
	if e.sieg:
		var alt := INF
		for q in d.zeiten[n]: alt = minf(alt, q.wert)
		r = {best = minf(alt, e.zeit), neu = e.zeit < alt, platz = Daten.platz(e.nummer, e.zeit)}
		d.zeiten[n].append({name = "Du", wert = snappedf(e.zeit, 0.1), datum = Time.get_date_string_from_system(), herkunft = "hier"})
		if e.nummer == d.siege:
			d.siege += 1
			if d.siege == 3: d.zeiten["3"].append({name = "Du", wert = snappedf(d.leiter, 0.1), datum = Time.get_date_string_from_system(), herkunft = "hier"}); r.leiter = d.leiter; r.leiterplatz = Daten.platz(3, d.leiter)
	sichern(); return r
