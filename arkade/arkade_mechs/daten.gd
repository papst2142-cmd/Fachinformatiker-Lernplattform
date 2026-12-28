# Alle Zahlen des Testprogramms an einer Stelle. Keine Knoten, keine Anzeige.
extends RefCounted
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Mech = preload("res://arkade/arkade_mechs/mech.gd")
const Schilde = preload("res://arkade/arkade_mechs/schilde.gd")

const PLAETZE := ["rahmen", "unten", "arm0", "arm1", "schulter0", "schulter1", "motor", "steuerung", "zielhilfe", "modul", "panzer"]
const PLATZNAME := {rahmen = "Rahmen", unten = "Unterteil", arm0 = "Arm links", arm1 = "Arm rechts", schulter0 = "Schulter links", schulter1 = "Schulter rechts",
	motor = "Motor", steuerung = "Waffensteuerung", zielhilfe = "Zielhilfe", modul = "Zusatzmodul", panzer = "Panzerung"}
# art = Gruppe der Teile, die auf einen Platz passen
const GRUPPE := {rahmen = "rahmen", unten = "unten", arm0 = "arm", arm1 = "arm", schulter0 = "schulter", schulter1 = "schulter", motor = "motor", steuerung = "steuerung", zielhilfe = "zielhilfe", modul = "modul", panzer = "panzer"}

# e = Energieverbrauch, k = Kronen, s = Stahl, c = Kupfer
const TEILE := {
	"rahmen": {
		"scout": {n = "Scout", t = "Leicht und flink, trifft von hinten 25 % stärker", hp = 290.0, tempo = 1.12, raum = 2, kniff = "ruecken", k = 0, s = 0},
		"bastion": {n = "Bastion", t = "Laufender Bunker, seine Raketen laden 25 % schneller nach", hp = 520.0, tempo = 0.82, raum = 4, kniff = "lader", k = 1100, s = 90},
		"titan": {n = "Titan", t = "Großer Ritter mit ruhiger Hand: halbe Streuung", hp = 460.0, tempo = 0.92, raum = 4, kniff = "ruhig", k = 1500, s = 110},
		"viper": {n = "Viper", t = "Scharfes Auge: trifft ab 22 m Abstand 25 % stärker", hp = 330.0, tempo = 1.04, raum = 3, kniff = "distanz", k = 1300, s = 90},
		"specter": {n = "Specter", t = "Funkstörer: sein EMP-Gewehr lädt 40 % schneller", hp = 350.0, tempo = 1.08, raum = 3, kniff = "funker", k = 1300, s = 90},
		"atlas": {n = "Atlas", t = "Bergungsriese, flickt seinen Rumpf im Kampf von selbst", hp = 560.0, tempo = 0.85, raum = 4, kniff = "flickt", k = 1800, s = 150},
		"spider": {n = "Spider", t = "Steht sie still, trifft jeder Schuss genau ins Ziel", hp = 450.0, tempo = 0.92, raum = 4, kniff = "stand", k = 1700, s = 130},
		"crusher": {n = "Crusher", t = "Schläger: seine Hiebe werfen doppelt so weit zurück", hp = 620.0, tempo = 0.90, raum = 4, kniff = "wurf", k = 1900, s = 170},
		"phantom": {n = "Phantom", t = "Springt beim Hieb aus 24 statt 15 m an den Gegner", hp = 310.0, tempo = 1.16, raum = 3, kniff = "satz", k = 1600, s = 100},
		"aegis": {n = "Aegis", t = "Schwebt knapp über dem Boden, sein Hüllschild hält 60 % mehr", hp = 480.0, tempo = 0.90, raum = 4, kniff = "huelle", k = 2200, s = 160},
		"niete": {n = "Niete", t = "Leichter Rahmen, der treue erste Mech", hp = 300.0, tempo = 1.0, raum = 2, k = 0, s = 0},
		"feile": {n = "Feile", t = "Schneller Läufer, trifft von hinten 25 % stärker", hp = 290.0, tempo = 1.15, raum = 3, kniff = "ruecken", k = 800, s = 50},
		"zange": {n = "Zange", bald = true, t = "Mittlerer Rahmen, kann von allem etwas", hp = 430.0, tempo = 0.97, raum = 3, k = 900, s = 60},
		"meissel": {n = "Meißel", t = "Ruhige Hand: halbe Streuung, Schienenkanone lädt schneller", hp = 380.0, tempo = 0.98, raum = 4, kniff = "ruhig", k = 1300, s = 80},
		"ramme": {n = "Ramme", t = "Stier: Der Ausweichstoß rammt den Gegner", hp = 600.0, tempo = 0.88, raum = 4, kniff = "ramme", k = 2200, s = 160},
		"amboss": {n = "Amboss", t = "Dicker Klotz, sein Frontschild deckt auch die Seiten", hp = 700.0, tempo = 0.75, raum = 4, kniff = "breitschild", k = 2300, s = 180},
		"hochofen": {n = "Hochofen", t = "Koloss, langsam und kaum kleinzukriegen", hp = 900.0, tempo = 0.7, raum = 4, k = 3600, s = 260},
		"darksider": {n = "Darksider", bald = true, hp = 900.0, tempo = 0.95, raum = 5, k = 0, s = 0}},
	"unten": {
		"hover": {n = "Schweber", nur = "aegis", t = "Vier Triebwerke halten den Mech knapp über dem Boden, er gleitet weich", hp = 150.0, tempo = 12.5, e = 32, k = 0, s = 0, werte = [4, 1, 5]},
		"zweibein": {n = "2 Beine", t = "Schnell und wendig, aber hungrig und dünn gepanzert", hp = 170.0, tempo = 11.5, e = 24, k = 0, s = 0, werte = [4, 1, 4]},
		"vierbein": {n = "4 Beine", t = "Fällt nie aus dem Tritt und schießt ruhig", hp = 290.0, tempo = 8.0, e = 18, k = 0, s = 0, werte = [2, 3, 3]},
		"ketten": {n = "Ketten", t = "Langsam, stark gepanzert, überrollt Deckung", hp = 460.0, tempo = 6.3, e = 12, k = 0, s = 0, werte = [1, 5, 2]},
		"raeder": {n = "Räder", t = "Am schnellsten geradeaus, dreht weit", hp = 220.0, tempo = 15.0, e = 8, k = 0, s = 0, werte = [5, 2, 1]}},
	# "bald" = gebaut und fuer die Spielbilder gebraucht, im Testprogramm noch nicht waehlbar
	"arm": {
		"saege": {n = "Säge", bald = true, sa = "projektil", e = 10, k = 0, s = 0}, "hammer": {n = "Hammer", bald = true, sa = "wucht", e = 10, k = 0, s = 0},
		"sturm": {n = "Sturmgewehr", wie = "gatling", t = "Feuerstöße zu drei Schuss, sofort bereit und genauer als die Gatling", sa = "projektil", e = 12, k = 700, s = 50, schaden = 9.5, takt = 0.07, stoss = 3, ruhe = 0.42, anlauf = 0.0, hitze = 2.1, v = 200.0, streu = 0.2},
		"praezision": {n = "Präzisionsgewehr", kurz = "Präzision", t = "Kurz laden, dann ein Schuss ohne Flugzeit und ohne Streuung", sa = "projektil", e = 18, k = 1300, s = 100, schaden = 105.0, takt = 1.9, hitze = 15.0, v = 0.0, streu = 0.0, laden = 0.5, nicht = ["bastion", "viper", "aegis"], warum = "der lange Schaft stößt an die Schulterwaffe"},
		"faust": {n = "Hydraulikfaust", kurz = "Faust", wie = "klinge", t = "Schlägt nur ganz nah zu und wirft den Gegner zurück", sa = "wucht", e = 10, k = 700, s = 80, schaden = 74.0, takt = 1.1, hitze = 7.5, reich = 8.0, wirft = 14.0},
		"rotation": {n = "Rotationskanone", kurz = "Rotation", wie = "gatling", t = "Läuft lange an, trifft dann hart und wird schnell heiß", sa = "projektil", e = 20, k = 1200, s = 110, schaden = 5.4, takt = 0.08, anlauf = 58.0, hitze = 2.2, v = 190.0, streu = 0.7},
		"klaue": {n = "Bergeklaue", kurz = "Klaue", wie = "klinge", t = "Packt ganz nah zu und hält den Gegner 1,2 Sekunden fest", sa = "wucht", e = 10, k = 700, s = 80, schaden = 55.0, takt = 1.4, hitze = 7.0, reich = 8.5, packt = 1.2},
		"waben": {n = "Wabenschild", kurz = "Waben", wie = "schild", t = "Leichter Frontschild, hält weniger aus, lädt aber doppelt so schnell", e = 12, k = 600, s = 60, haelt = 210.0, lad = 2.0},
		"granat": {n = "Granatwerfer", bald = true, sa = "wucht", e = 12, schaden = 40.0, takt = 0.8, hitze = 6.0, v = 30.0, streu = 1.0, k = 0, s = 0},
		"": {n = "leer", t = "Kein Teil an diesem Arm", e = 0, k = 0, s = 0},
		# nur = gehoert zu diesem Rahmen; wie = verhaelt sich im Kampf wie diese Waffe
		"mini": {n = "Leichte Gatling", kurz = "Gatling", nur = "scout", wie = "gatling", t = "Hauptwaffe des Scout, läuft an und streut etwas", sa = "projektil", e = 10, k = 350, s = 30, schaden = 3.2, takt = 0.09, hitze = 1.15, v = 190.0, streu = 0.6},
		"schwer": {n = "Schwergewehr", kurz = "Schwer", nur = "titan", wie = "kanone", t = "Hauptwaffe des Titan, harte und sehr genaue Schüsse", sa = "projektil", e = 16, k = 1200, s = 90, schaden = 40.0, takt = 0.85, hitze = 7.5, v = 190.0, streu = 0.1},
		"zwilling": {n = "Zwillingsrohr", kurz = "Zwilling", nur = "bastion", wie = "kanone", t = "Zwei kurze Rohre fest am Unterarm", sa = "wucht", e = 8, k = 0, s = 0, schaden = 12.0, takt = 0.5, hitze = 3.4, v = 150.0, streu = 0.4},
		"klinge": {n = "Laserschwert", kurz = "Schwert", t = "Nur ganz nah, dafür mit Satz nach vorn und voller Wucht", sa = "energie", e = 14, k = 800, s = 60, schaden = 85.0, takt = 0.95, hitze = 9.0, reich = 8.5},
		"emp": {n = "EMP-Gewehr", kurz = "EMP", t = "Lähmt den Gegner für 2 Sekunden, danach ist er 8 Sekunden geschützt", sa = "energie", e = 18, k = 1000, s = 70, schaden = 18.0, takt = 3.6, hitze = 14.0, v = 72.0, streu = 0.0},
		"kanone": {n = "Kanone", t = "Wuchtiger Einzelschuss, bricht den Frontschild", sa = "wucht", e = 14, k = 0, s = 0, schaden = 41.0, takt = 1.1, hitze = 8.0, v = 150.0, streu = 0.0},
		"gatling": {n = "Gatling", t = "Läuft an, dann Kugelregen durch den Schild auf den Stahl", sa = "projektil", e = 14, k = 500, s = 40, schaden = 4.3, takt = 0.09, hitze = 1.6, v = 190.0, streu = 0.55},
		"laser": {n = "Lasergewehr", kurz = "Laser", t = "Strahl auf dem Ziel halten, er wird immer stärker", sa = "energie", e = 16, k = 600, s = 40, schaden = 4.3, takt = 0.1, hitze = 1.7, v = 0.0, streu = 0.0},
		"plasma": {n = "Plasmawerfer", kurz = "Plasma", t = "Langsame Kugel, reißt leuchtende Schilde weg", sa = "energie", e = 20, k = 900, s = 70, schaden = 52.0, takt = 0.95, hitze = 13.0, v = 62.0, streu = 0.0},
		"spritze": {n = "Säurespritze", kurz = "Säure", t = "Geht durch jeden Schild und frisst weiter, reicht aber nur 25 m", sa = "korrosion", e = 14, k = 500, s = 50, schaden = 2.1, takt = 0.1, hitze = 0.55, v = 38.0, streu = 1.2},
		"schild": {n = "Frontschild", kurz = "Schild", t = "Wand vor dem Mech, stark gegen Geschosse, belegt einen Arm", e = 12, k = 400, s = 50, haelt = 300.0},
		"schiene": {n = "Schienenkanone", kurz = "Schiene", t = "Lädt auf, dann geht der Schuss durch alle Teile in einer Linie", sa = "projektil", e = 26, k = 1500, s = 120, schaden = 130.0, takt = 2.3, hitze = 22.0, v = 0.0, streu = 0.0, laden = 0.7}},
	"schulter": {
		"doppel": {n = "Schulter-Doppelkanone", kurz = "Doppel", wie = "kanone", t = "Zwei wuchtige Schüsse kurz nacheinander", sa = "wucht", e = 16, k = 900, s = 80, schaden = 34.0, takt = 0.15, stoss = 2, ruhe = 1.25, hitze = 4.0, v = 150.0, streu = 0.2},
		"vipergewehr": {n = "Schultergewehr", kurz = "Schulter", nur = "viper", wie = "kanone", t = "Hauptwaffe der Viper: weit, schnell und ohne Streuung, langsamer Takt", sa = "projektil", e = 16, k = 1100, s = 80, schaden = 62.0, takt = 1.35, hitze = 9.0, v = 260.0, streu = 0.0},
		"artillerie": {n = "Artillerierohr", kurz = "Artillerie", wie = "moerser", t = "Sehr hoher Bogen, großer Einschlag, ein Kreis am Boden zeigt wo", sa = "wucht", e = 20, k = 1100, s = 90, schaden = 115.0, takt = 2.0, hitze = 13.0, v = 30.0, munition = 2, salve = 1, nachladen = 6.5, umkreis = 6.5, bogen = 1.25, wurf = 2.4},
		"turm": {n = "Schulter-MG", bald = true, sa = "projektil", e = 14, k = 0, s = 0},
		"schwarm": {n = "Schwarmraketen", bald = true, sa = "wucht", e = 18, schaden = 9.0, takt = 1.1, hitze = 9.0, v = 34.0, munition = 20, salve = 20, nachladen = 11.0, k = 0, s = 0}, "kuppel": {n = "Kuppelwerfer", bald = true, e = 24, k = 0, s = 0},
		"": {n = "leer", t = "Kein Teil auf dieser Schulter", e = 0, k = 0, s = 0},
		"kasten9": {n = "Raketenkasten", kurz = "Raketen", nur = "bastion", wie = "raketen", t = "Hauptwaffe der Bastion: neun Raketen, die ihr Ziel suchen", sa = "wucht", e = 11, k = 0, s = 0, schaden = 26.0, takt = 1.1, hitze = 6.5, v = 34.0, munition = 9, salve = 3, nachladen = 10.0},
		"raketen": {n = "Raketenwerfer", kurz = "Raketen", t = "9 Raketen, suchen ihr Ziel", sa = "wucht", e = 16, k = 700, s = 60, schaden = 30.0, takt = 1.1, hitze = 7.0, v = 34.0, munition = 9, salve = 3, nachladen = 9.0},
		"moerser": {n = "Mörser", t = "Hoher Bogen, trifft hinter Schild und Deckung", sa = "wucht", e = 12, k = 450, s = 40, schaden = 62.0, takt = 1.6, hitze = 11.0, v = 30.0, munition = 3, salve = 1, nachladen = 8.0, umkreis = 5.0}},
	"motor": {
		"1": {n = "Stufe 1", t = "Liefert 70 Energie", liefert = 70, stufe = 1, k = 0, s = 0},
		"2": {n = "Stufe 2", t = "Liefert 100 Energie", liefert = 100, stufe = 2, k = 600, s = 40, c = 20},
		"3": {n = "Stufe 3", t = "Liefert 130 Energie, zu groß für den Rahmen Scout", liefert = 130, stufe = 3, k = 1400, s = 90, c = 60},
		"4": {n = "Stufe 4", t = "Liefert 165 Energie, braucht viel Platz im Rahmen", liefert = 165, stufe = 4, k = 2600, s = 150, c = 110}},
	"steuerung": {
		"1": {n = "Stufe 1", t = "Einfache Waffensteuerung", e = 3, stufe = 1, k = 0, s = 0},
		"2": {n = "Stufe 2", t = "Schneller nachladen, weniger Hitze", e = 5, stufe = 2, k = 450, s = 0, c = 25},
		"3": {n = "Stufe 3", t = "Noch schneller, noch kühler", e = 7, stufe = 3, k = 1100, s = 0, c = 60}},
	"zielhilfe": {
		"1": {n = "Stufe 1", t = "Einfaches Fadenkreuz", e = 3, stufe = 1, k = 0, s = 0},
		"2": {n = "Stufe 2", t = "Ruhigere Waffe, zeigt die schwächste Stelle", e = 5, stufe = 2, k = 400, s = 0, c = 25},
		"3": {n = "Stufe 3", t = "Raketen suchen viel besser", e = 7, stufe = 3, k = 1000, s = 0, c = 60}},
	"modul": {
		"": {n = "leer", t = "Kein Zusatzmodul", e = 0, k = 0, s = 0},
		"kuehler": {n = "Kühler", t = "Hitze sinkt deutlich schneller", e = 2, k = 300, s = 30},
		"duese": {n = "Sprungdüse", t = "Ein zweiter Ausweichstoß gleich danach", e = 4, k = 500, s = 40},
		"platten": {n = "Zusatzpanzer", t = "Der Rumpf hält 20 % mehr aus", e = 3, k = 450, s = 80},
		"huelle": {n = "Hüllschild", t = "Leuchtende Haut rundum, lädt nach 6 Sekunden Ruhe nach", e = 10, k = 700, s = 50, haelt = 160.0},
		"flicker": {n = "Reparaturarm", t = "Flickt den Rumpf während des Kampfs", e = 6, k = 800, s = 60}},
	"panzer": {
		"0": {n = "Grundstahl", t = "Panzerung ohne Verstärkung", stufe = 0, k = 0, s = 0},
		"1": {n = "Stufe 1", t = "8 % mehr Panzerung, Platten an den Schultern", stufe = 1, k = 100, s = 60},
		"2": {n = "Stufe 2", t = "16 % mehr Panzerung, dazu Schürzen an der Hüfte", stufe = 2, k = 200, s = 110},
		"3": {n = "Stufe 3", t = "24 % mehr Panzerung, dazu Platten an den Unterarmen", stufe = 3, k = 300, s = 170},
		"4": {n = "Stufe 4", t = "32 % mehr Panzerung, dazu ein Kragen um den Rumpf", stufe = 4, k = 450, s = 240}}}

# ---------------------------------------------------------------- Schadensarten (Konzept Fassung 3, Abschnitt 3b)
const ARTEN := {
	"projektil": {n = "Projektil", f = Color(1.0, 0.72, 0.30)},
	"wucht": {n = "Wucht", f = Color(1.0, 0.48, 0.14)},
	"energie": {n = "Energie", f = Color(0.30, 0.68, 1.0)},
	"korrosion": {n = "Korrosion", f = Color(0.48, 0.95, 0.16)}}
# Schild: [Wirkung auf den Schild, Anteil, der hindurchgeht]
const GEGEN_SCHILD := {
	"huelle": {"projektil": [0.5, 0.30], "wucht": [0.75, 0.05], "energie": [2.0, 0.0], "korrosion": [0.0, 1.0]},
	"front": {"projektil": [0.25, 0.20], "wucht": [2.0, 0.0], "energie": [0.75, 0.0], "korrosion": [0.0, 1.0]}}
const GEGEN_PANZER := {
	"stahl": {"projektil": 1.25, "wucht": 0.75, "energie": 0.75, "korrosion": 1.5},
	"verbund": {"projektil": 0.5, "wucht": 1.5, "energie": 0.75, "korrosion": 0.75}}
# Was wirkt gut? [[Art, Wirkung]], staerkste zuerst
static func schwaeche(tab: Dictionary, ab_wert: float) -> Array:
	var o := []
	for a in tab:
		var w: float = tab[a][0] if tab[a] is Array else tab[a]
		if w >= ab_wert: o.append([a, w])
	o.sort_custom(func(x, y): return x[1] > y[1]); return o
const SCHILDNAME := {"": "keiner", "front": "Frontschild", "huelle": "Hüllschild"}
const PANZERNAME := {"stahl": "Stahl", "verbund": "Verbund"}
static func mal(w: float) -> String:
	if is_equal_approx(w, 0.25): return "¼"
	if is_equal_approx(w, 0.5): return "½"
	if is_equal_approx(w, 0.75): return "¾"
	return "×" + str(snappedf(w, 0.01)).trim_suffix(".0").replace(".", ",")
static func schildart(bau: Dictionary) -> String: return "huelle" if bau.modul == "huelle" else ("front" if schildarm(bau) >= 0 else "")
static func ist_schild(k: String) -> bool: return TEILE.arm[k].get("wie", k) == "schild"
static func schildarm(bau: Dictionary) -> int: return 0 if ist_schild(bau.arm0) else (1 if ist_schild(bau.arm1) else -1)

const START := {
	bau = {rahmen = "scout", unten = "zweibein", arm0 = "", arm1 = "mini", schulter0 = "", schulter1 = "", motor = "1", steuerung = "1", zielhilfe = "1", modul = "", panzer = "0"},
	kronen = 900, stahl = 120, kupfer = 30}

# Unterteil: Stoss = Ausweichweite, Drehen in Grad je Sekunde, wende: faehrt nur in Blickrichtung des Fahrwerks
const FAHRWERK := {
	"hover": {stoss = 11.0, pause = 1.4, dreh = 200.0, beschl = 22.0, wende = false, ruhig = 1.3},
	"zweibein": {stoss = 9.5, pause = 1.5, dreh = 260.0, beschl = 42.0, wende = false, ruhig = 1.0},
	"vierbein": {stoss = 7.0, pause = 1.7, dreh = 170.0, beschl = 34.0, wende = false, ruhig = 0.35},
	"ketten": {stoss = 6.0, pause = 2.0, dreh = 110.0, beschl = 18.0, wende = true, ruhig = 0.6},
	"raeder": {stoss = 9.0, pause = 1.7, dreh = 150.0, beschl = 24.0, wende = true, ruhig = 0.9}}

# art: linie, doppel, dreischlag, kreuz, ansturm. von = Teil, das den Angriff traegt; faellt es ab, faellt auch der Angriff weg
const GEGNER := [
	{name = "Blechkopf", ort = "Schrottplatz", rang = 30, gr = 1.0, vorhalt = 0.0, dreh = 110.0, stark = 1.0, abstand = 17.0, hp = 3.7, schirm = 1.0,
		text = "Ein alter Haudegen mit Kanone und Gatling. Seine rote Bahn verrät jeden schweren Schuss.", panzer = "stahl",
		bau = {rahmen = "scout", unten = "zweibein", arm0 = "kanone", arm1 = "mini", schulter0 = "", schulter1 = "", motor = "2", steuerung = "1", zielhilfe = "1", modul = "", panzer = "0"},
		muster = [{art = "linie", dauer = 1.7, von = "arm1", schaden = 85.0}, {art = "linie", dauer = 1.5, von = "arm0", schaden = 85.0}], pause = 2.2, feuer = 0.35,
		preis = 700, stahl = 60, kupfer = 20, farbe = [Color(0.20, 0.30, 0.18), Color(0.62, 0.60, 0.50)], licht = Color(1.0, 0.75, 0.2), mustertext = "Linie"},
	{name = "Zwickmühle", ort = "Schrottplatz", rang = 27, gr = 1.08, vorhalt = 0.45, dreh = 130.0, stark = 1.0, abstand = 19.0, hp = 3.0, schirm = 2.6, saeulen = [Vector3(-12, 0, -4), Vector3(12, 0, 4)],
		text = "Steht auf vier Beinen und trägt einen leuchtenden Hüllschild. Bricht er, bleiben dir nur Sekunden.", panzer = "verbund",
		bau = {rahmen = "bastion", unten = "vierbein", arm0 = "plasma", arm1 = "zwilling", schulter0 = "kasten9", schulter1 = "kasten9", motor = "3", steuerung = "1", zielhilfe = "1", modul = "huelle", panzer = "1"},
		muster = [{art = "linie", dauer = 1.5, von = "arm1", schaden = 90.0}, {art = "doppel", dauer = 1.7, von = "schulter1", schaden = 95.0}, {art = "raketen", dauer = 0.6, von = "schulter1", schaden = 20.0}], pause = 2.0, feuer = 0.28,
		preis = 1300, stahl = 100, kupfer = 45, farbe = [Color(0.10, 0.22, 0.40), Color(0.62, 0.62, 0.62)], licht = Color(0.35, 0.8, 1.0), mustertext = "Linie, Doppellinie, Raketen"},
	{name = "Bulldogge", ort = "Eisenring", rang = 23, gr = 1.35, vorhalt = 0.7, dreh = 120.0, stark = 1.0, abstand = 20.0, hp = 5.7, schirm = 2.0, halle = 1, saeulen = [Vector3(-14, 0, 10), Vector3(14, 0, 10), Vector3(0, 0, -16)],
		text = "Ein Koloss mit Schwergewehr. Rennt er seine Bahn entlang und prallt an die Wand, ist er für Sekunden wehrlos.", panzer = "stahl",
		bau = {rahmen = "titan", unten = "zweibein", arm0 = "schild", arm1 = "schwer", schulter0 = "moerser", schulter1 = "", motor = "4", steuerung = "2", zielhilfe = "1", modul = "", panzer = "1"},
		muster = [{art = "dreischlag", dauer = 1.45, von = "arm1", schaden = 95.0}, {art = "ansturm", dauer = 1.5, von = "", schaden = 130.0}, {art = "kreuz", dauer = 1.7, von = "schulter0", schaden = 100.0}, {art = "linie", dauer = 1.2, von = "arm1", schaden = 110.0}], pause = 1.0, feuer = 0.0,
		preis = 2400, stahl = 180, kupfer = 90, farbe = [Color(0.13, 0.14, 0.17), Color(0.62, 0.36, 0.04)], licht = Color(1.0, 0.12, 0.05), mustertext = "Dreischlag, Ansturm, Kreuz, Linie"},
	{name = "Sandnatter", ort = "Eisenring", rang = 20, gr = 1.12, vorhalt = 0.75, dreh = 150.0, stark = 1.0, abstand = 26.0, hp = 7.4, schirm = 1.0, halle = 1, saeulen = [Vector3(-10, 0, 0), Vector3(10, 0, 0)],
		text = "Sie hält Abstand und lässt sich Zeit. Ihr Schultergewehr zieht schnelle Bahnen, bleib nie auf einer Linie stehen.", panzer = "verbund",
		bau = {rahmen = "viper", unten = "zweibein", arm0 = "", arm1 = "sturm", schulter0 = "vipergewehr", schulter1 = "", motor = "3", steuerung = "2", zielhilfe = "2", modul = "", panzer = "1"},
		muster = [{art = "linie", dauer = 1.0, von = "schulter0", schaden = 100.0}, {art = "dreischlag", dauer = 1.15, von = "schulter0", schaden = 90.0}, {art = "linie", dauer = 0.9, von = "arm1", schaden = 80.0}], pause = 1.6, feuer = 0.25,
		preis = 2700, stahl = 190, kupfer = 95, farbe = [Color(0.42, 0.33, 0.16), Color(0.16, 0.17, 0.15)], licht = Color(1.0, 0.45, 0.08), mustertext = "Linie, Dreischlag"},
	{name = "Störfunk", ort = "Eisenring", rang = 17, gr = 1.15, vorhalt = 0.6, dreh = 150.0, stark = 1.0, abstand = 18.0, hp = 6.6, schirm = 3.0, halle = 1, saeulen = [Vector3(-14, 0, -8), Vector3(14, 0, 8)],
		text = "Rast auf Rädern um dich herum. Trifft dich sein EMP, stehst du zwei Sekunden still, also weiche der blauen Kugel aus.", panzer = "stahl",
		bau = {rahmen = "specter", unten = "raeder", arm0 = "emp", arm1 = "sturm", schulter0 = "", schulter1 = "raketen", motor = "4", steuerung = "2", zielhilfe = "1", modul = "huelle", panzer = "1"},
		muster = [{art = "doppel", dauer = 1.4, von = "arm1", schaden = 95.0}, {art = "raketen", dauer = 0.6, von = "schulter1", schaden = 20.0}, {art = "linie", dauer = 1.1, von = "arm1", schaden = 95.0}], pause = 1.7, feuer = 0.22,
		preis = 3000, stahl = 200, kupfer = 110, farbe = [Color(0.10, 0.12, 0.15), Color(0.10, 0.34, 0.36)], licht = Color(0.20, 1.0, 0.85), mustertext = "Doppellinie, Raketen, Linie"},
	{name = "Schrottkönig", ort = "Eisenring", rang = 14, gr = 1.25, vorhalt = 0.5, dreh = 100.0, stark = 1.0, abstand = 15.0, hp = 8.4, schirm = 1.0, halle = 1, saeulen = [Vector3(0, 0, -12), Vector3(-15, 0, 9), Vector3(15, 0, 9)],
		text = "Er überrollt jede Deckung. Komm seiner Bergeklaue nicht zu nah, und lass dich nicht auf seine Bahn treiben.", panzer = "stahl",
		bau = {rahmen = "atlas", unten = "ketten", arm0 = "klaue", arm1 = "rotation", schulter0 = "", schulter1 = "raketen", motor = "4", steuerung = "2", zielhilfe = "1", modul = "", panzer = "2"},
		muster = [{art = "ansturm", dauer = 1.4, von = "", schaden = 130.0}, {art = "doppel", dauer = 1.5, von = "arm1", schaden = 100.0}, {art = "raketen", dauer = 0.5, von = "schulter1", schaden = 20.0}, {art = "dreischlag", dauer = 1.3, von = "arm1", schaden = 95.0}], pause = 1.4, feuer = 0.30,
		preis = 3400, stahl = 230, kupfer = 120, farbe = [Color(0.50, 0.30, 0.04), Color(0.20, 0.20, 0.21)], licht = Color(1.0, 0.70, 0.15), mustertext = "Ansturm, Doppellinie, Raketen, Dreischlag"},
	{name = "Schwarze Witwe", ort = "Eisenring", rang = 11, gr = 1.2, vorhalt = 0.6, dreh = 130.0, stark = 1.0, abstand = 24.0, hp = 6.0, schirm = 1.0, halle = 1, saeulen = [Vector3(-12, 0, 6), Vector3(12, 0, -6)],
		text = "Ihr Rohr schießt steil nach oben. Der rote Kreis am Boden zeigt, wo es einschlägt, also lauf hinaus, bevor er sich schließt.", panzer = "verbund",
		bau = {rahmen = "spider", unten = "vierbein", arm0 = "gatling", arm1 = "gatling", schulter0 = "artillerie", schulter1 = "", motor = "4", steuerung = "2", zielhilfe = "2", modul = "", panzer = "2"},
		muster = [{art = "einschlaege", dauer = 0.9, von = "schulter0", schaden = 80.0}, {art = "doppel", dauer = 1.4, von = "arm1", schaden = 100.0}, {art = "einschlaege", dauer = 0.7, von = "schulter0", schaden = 80.0}, {art = "kreuz", dauer = 1.5, von = "arm0", schaden = 105.0}], pause = 1.3, feuer = 0.25,
		preis = 3800, stahl = 250, kupfer = 130, farbe = [Color(0.05, 0.05, 0.06), Color(0.40, 0.03, 0.03)], licht = Color(1.0, 0.10, 0.12), mustertext = "Einschläge, Doppellinie, Kreuz"},
	{name = "Dampfhammer", ort = "Eisenring", rang = 8, gr = 1.3, vorhalt = 0.7, dreh = 140.0, stark = 1.0, abstand = 9.0, hp = 8.0, schirm = 1.0, halle = 1, saeulen = [Vector3(-13, 0, 0), Vector3(13, 0, 0), Vector3(0, 0, 13)],
		text = "Er will dich vor die Fäuste bekommen. Locke ihn an eine Säule: Rennt er dagegen, steht er offen da.", panzer = "stahl",
		bau = {rahmen = "crusher", unten = "zweibein", arm0 = "faust", arm1 = "faust", schulter0 = "", schulter1 = "", motor = "4", steuerung = "2", zielhilfe = "1", modul = "", panzer = "3"},
		muster = [{art = "ansturm", dauer = 1.2, von = "", schaden = 130.0}, {art = "kreuz", dauer = 1.4, von = "arm0", schaden = 105.0}, {art = "ansturm", dauer = 1.0, von = "", schaden = 130.0}, {art = "dreischlag", dauer = 1.2, von = "arm1", schaden = 100.0}], pause = 1.1, feuer = 0.35,
		preis = 4200, stahl = 280, kupfer = 140, farbe = [Color(0.20, 0.23, 0.26), Color(0.62, 0.40, 0.03)], licht = Color(1.0, 0.60, 0.10), mustertext = "Ansturm, Kreuz, Dreischlag"},
	{name = "Nachtklinge", ort = "Eisenring", rang = 5, gr = 1.15, vorhalt = 0.85, dreh = 190.0, stark = 1.0, abstand = 13.0, hp = 10.5, schirm = 2.2, halle = 1, saeulen = [Vector3(-9, 0, -9), Vector3(9, 0, 9)],
		text = "Schnell, leise und immer schon hinter dir. Ihr Sprung reicht doppelt so weit, wie du denkst.", panzer = "verbund",
		bau = {rahmen = "phantom", unten = "zweibein", arm0 = "schild", arm1 = "klinge", schulter0 = "", schulter1 = "", motor = "4", steuerung = "3", zielhilfe = "2", modul = "", panzer = "2"},
		muster = [{art = "ansturm", dauer = 0.95, von = "", schaden = 120.0}, {art = "linie", dauer = 0.9, von = "arm1", schaden = 110.0}, {art = "dreischlag", dauer = 1.0, von = "arm1", schaden = 100.0}, {art = "ansturm", dauer = 0.85, von = "", schaden = 120.0}], pause = 1.0, feuer = 0.35,
		preis = 4800, stahl = 300, kupfer = 160, farbe = [Color(0.05, 0.05, 0.08), Color(0.22, 0.10, 0.36)], licht = Color(0.65, 0.25, 1.0), mustertext = "Ansturm, Linie, Dreischlag"},
	{name = "Bollwerk", ort = "Eisenring", rang = 2, gr = 1.3, vorhalt = 0.75, dreh = 140.0, stark = 1.0, abstand = 20.0, hp = 7.0, schirm = 3.6, halle = 1, saeulen = [Vector3(-14, 0, 10), Vector3(14, 0, 10), Vector3(0, 0, -16)],
		text = "Schwebt hinter zwei Schilden auf dich zu. Reiß erst die leuchtende Haut auf, dann bleibt nur ein kurzes Fenster.", panzer = "stahl",
		bau = {rahmen = "aegis", unten = "hover", arm0 = "waben", arm1 = "plasma", schulter0 = "doppel", schulter1 = "doppel", motor = "4", steuerung = "2", zielhilfe = "2", modul = "huelle", panzer = "3"},
		muster = [{art = "doppel", dauer = 1.2, von = "schulter0", schaden = 110.0}, {art = "kreuz", dauer = 1.3, von = "schulter1", schaden = 110.0}, {art = "dreischlag", dauer = 1.1, von = "arm1", schaden = 100.0}, {art = "doppel", dauer = 1.0, von = "schulter1", schaden = 110.0}], pause = 1.0, feuer = 0.25,
		preis = 6000, stahl = 360, kupfer = 200, farbe = [Color(0.60, 0.60, 0.58), Color(0.08, 0.16, 0.36)], licht = Color(0.25, 0.70, 1.0), mustertext = "Doppellinie, Kreuz, Dreischlag"}]

# Wissenskarten, passend zum gewaehlten Teil. Wortlaut prueft Chat.
const WISSEN := {
	"unten:zweibein": "Hydraulik: In einer Flüssigkeit wirkt Druck überall gleich. Drückt ein kleiner Kolben, hebt ein größerer mit mehr Kraft, aber auf kürzerem Weg.",
	"unten:vierbein": "Mit vier Beinen kann ein Roboter langsam gehen und dabei immer drei Füße am Boden lassen. So steht er in jedem Moment sicher.",
	"unten:ketten": "Ketten verteilen das Gewicht auf viel Fläche. Deshalb sinkt ein schweres Fahrzeug auf weichem Boden weniger ein.",
	"unten:raeder": "Räder rollen auf hartem Boden mit wenig Widerstand. Darum brauchen sie dort weniger Energie als Ketten.",
	"arm:schiene": "Eine Schienenkanone braucht kein Pulver. Sehr starker Strom und sein Magnetfeld schieben das Geschoss zwischen zwei Schienen an.",
	"arm:laser": "Laserlicht besteht aus Wellen, die im Gleichtakt schwingen. Darum bleibt der Strahl schmal und bringt viel Energie auf einen kleinen Fleck.",
	"arm:spritze": "Säure löst viele Metalle auf. Edelstahl schützt sich durch eine hauchdünne Schicht aus Chromoxid, die von selbst nachwächst.",
	"arm:mini": "Drehkanonen haben mehrere Läufe. Sie schießen reihum, und jeder Lauf kann dazwischen abkühlen.",
	"arm:emp": "Ein starker elektromagnetischer Impuls erzeugt in Leitungen kurze hohe Spannungen. Elektronik kann davon ausfallen, ein geschlossenes Metallgehäuse schirmt ab.",
	"arm:klinge": "Licht allein ergibt kein Schwert, ein Strahl läuft einfach weiter. Heißes Plasma dagegen lässt sich mit Magnetfeldern in Form halten.",
	"arm:gatling": "Drehkanonen haben mehrere Läufe. Jeder Lauf feuert nur jedes sechste Mal und kann dazwischen abkühlen.",
	"unten:hover": "Ein Luftkissenfahrzeug schwebt auf Luft, die ein Gebläse unter seinen Rumpf drückt. Weil fast nichts reibt, gleitet es weit nach.",
	"arm:sturm": "Wird Metall sehr oft schnell heiß und wieder kalt, bekommt es feine Risse. Kurze Feuerstöße schonen deshalb den Lauf.",
	"arm:rotation": "Eine schwere Trommel braucht Zeit zum Anlaufen. Das nennt man Trägheit, und sie sorgt auch dafür, dass sie noch weiterdreht.",
	"arm:praezision": "Auch das schnellste Geschoss fällt unterwegs nach unten. Auf weite Strecken zielt man deshalb etwas höher als das Ziel.",
	"arm:faust": "Kraft mal Zeit ergibt den Schwung, den ein Schlag weitergibt. Der Getroffene fliegt zurück, und den Rückstoß spürt auch der Schläger.",
	"arm:klaue": "Greifer an Baggern arbeiten mit Hydraulik. Ein Ventil sperrt das Öl ein, darum hält der Greifer fest, auch wenn die Pumpe ruht.",
	"arm:waben": "Sechsecke füllen eine Fläche ohne Lücken und brauchen dabei wenig Wand. Darum sind leichte Platten im Flugzeugbau innen oft Waben.",
	"schulter:artillerie": "Im hohen Bogen fliegt ein Geschoss über Deckung hinweg. Ohne Luft käme es bei 45 Grad am weitesten.",
	"schulter:vipergewehr": "Ein langer Lauf gibt dem Gas mehr Zeit, das Geschoss anzuschieben. So wird es schneller und fliegt gerader.",
	"schulter:doppel": "Beim Abfeuern drückt es die Waffe nach hinten, genauso stark wie das Geschoss nach vorn. Eine Bremse mit Öl und Feder fängt den Stoß auf.",
	"steuerung": "Im Auto reden Steuergeräte über gemeinsame Leitungen, etwa den CAN-Bus. Wollen zwei zugleich senden, hat die wichtigere Nachricht Vorrang.",
	"modul:kuehler": "Fast der ganze Strom eines Prozessors wird zu Wärme. Wird es ihm zu heiß, drosselt er sich selbst, genau wie dein Mech.",
	"motor": "Leistung ist Energie pro Zeit. Ein Netzteil muss die Summe aller Verbraucher liefern können, sonst schaltet es ab.",
	"panzer": "Glühender Stahl, der schnell abkühlt, wird hart, aber spröde. Danach erwärmt man ihn mäßig, das nennt man Anlassen: Er wird wieder zäher."}

# Nicos zehn Arten (MX-W18). Die alten Rahmen bleiben fuer die Pruefungen, im Hangar stehen sie nicht.
static var rahmenwahl := ["scout", "bastion", "titan", "viper", "specter", "atlas", "spider", "crusher", "phantom", "aegis"]
# Hauptwaffe je Art = Startbestueckung beim Kauf der Art; sie gehoert dazu und laesst sich ausbauen wie jedes andere Teil (Nico, MX-W18)
const HAUPT := {"scout": {arm1 = "mini"}, "bastion": {schulter0 = "kasten9", schulter1 = "kasten9"}, "titan": {arm1 = "schwer"}, "viper": {schulter0 = "vipergewehr"}, "specter": {arm1 = "sturm"}, "atlas": {arm0 = "klaue", arm1 = "rotation"}, "spider": {schulter0 = "artillerie"}, "crusher": {arm0 = "faust", arm1 = "faust"}, "phantom": {arm1 = "klinge"}, "aegis": {schulter0 = "doppel", schulter1 = "doppel"}}      # Viper und Aegis: Schulterplaetze seit MX-W16
const DAZU := {"bastion": {arm1 = "zwilling"}}      # bekommt der Platz, wenn dort eine Hauptwaffe wegfaellt
# Unterteil, mit dem eine Art ausgeliefert wird; ohne Eintrag bleibt das bisherige
const FAHRT := {"specter": "raeder", "atlas": "ketten", "spider": "vierbein", "aegis": "hover", "viper": "zweibein", "crusher": "zweibein", "phantom": "zweibein"}
static func fest(rahmen: String, platz: String) -> String: return HAUPT.get(rahmen, {}).get(platz, "")
static func wie(platz: String, k: String) -> String: return teil(platz, k).get("wie", k)
# Bauplan auf einen anderen Rahmen umsetzen: Hauptwaffen tauschen, der Rest bleibt
static func umbau(bau: Dictionary, rahmen: String) -> Dictionary:
	var b := bau.duplicate(); b.rahmen = rahmen; b.unten = FAHRT.get(rahmen, bau.unten)
	if not passt("unten", b.unten, rahmen): b.unten = "zweibein"
	for p in ["arm0", "arm1", "schulter0", "schulter1"]:
		if fest(rahmen, p) != "": b[p] = fest(rahmen, p)
		elif not passt(p, b[p], rahmen): b[p] = DAZU.get(rahmen, {}).get(p, "")
	return b
# Teile, die an einzelne Rahmen nicht passen (MX-W17): Liste "nicht" und Grund "warum" am Teil
static func erlaubt(platz: String, k: String, rahmen: String) -> bool: return rahmen not in teil(platz, k).get("nicht", [])
static func passt(platz: String, k: String, rahmen: String) -> bool: return teil(platz, k).get("nur", rahmen) == rahmen and erlaubt(platz, k, rahmen)
# Bauplan aus einem Spielstand: nur Teile, die es zu kaufen gibt und die an diesen Rahmen passen
static func gueltig(bau: Dictionary) -> bool:
	for p in PLAETZE:
		if not waehlbar(GRUPPE[p], bau.rahmen if p != "rahmen" else "", p).has(bau.get(p, "?")) or (p != "rahmen" and not passt(p, bau[p], bau.rahmen)): return false
	return werte(bau).geht
static func rahmenname(rahmen: String) -> String: return TEILE.rahmen[rahmen].n if TEILE.rahmen.has(rahmen) else rahmen.capitalize()
static func kniff(bau: Dictionary) -> String: return TEILE.rahmen.get(bau.rahmen, {}).get("kniff", "")
# Teile, die im Hangar zur Wahl stehen
static func waehlbar(gruppe: String, rahmen := "", _platz := "") -> Dictionary:      # mit Rahmen und Platz: nur, was dort hinpasst
	var o := {}      # der leere Platz steht immer vorn
	if TEILE[gruppe].has(""): o[""] = TEILE[gruppe][""]
	for k in TEILE[gruppe]:
		if TEILE[gruppe][k].get("bald", false) or (gruppe == "rahmen" and k not in rahmenwahl): continue
		if rahmen != "" and TEILE[gruppe][k].get("nur", rahmen) != rahmen: continue
		o[k] = TEILE[gruppe][k]
	return o
static func teil(platz: String, k: String) -> Dictionary:
	return TEILE[GRUPPE[platz]][k]
# Zeit von Schuss zu Schuss im Mittel (Feuerstoss: stoss Schuesse im Abstand takt, danach ruhe)
static func zeit(q: Dictionary) -> float: return (q.takt * (q.stoss - 1) + q.ruhe) / q.stoss if q.has("stoss") else q.takt

static func werte(bau: Dictionary) -> Dictionary:
	var ra := teil("rahmen", bau.rahmen); var un := teil("unten", bau.unten); var w := {}
	w.liefert = teil("motor", bau.motor).liefert
	w.e_unten = un.e; w.e_waffen = 0; w.e_module = 0
	for p in ["arm0", "arm1", "schulter0", "schulter1"]: w.e_waffen += teil(p, bau[p]).e
	for p in ["steuerung", "zielhilfe", "modul"]: w.e_module += teil(p, bau[p]).e
	w.verbrauch = w.e_unten + w.e_waffen + w.e_module; w.rest = w.liefert - w.verbrauch
	w.motor_passt = teil("motor", bau.motor).stufe <= ra.raum
	w.geht = w.rest >= 0 and w.motor_passt
	var pz: float = 1.0 + 0.08 * teil("panzer", bau.panzer).stufe; w.faktor = pz
	var hr: float = ra.hp * pz * (1.2 if bau.modul == "platten" else 1.0)
	w.zonen = {rumpf = hr, arm0 = ra.hp * 0.36 * pz, arm1 = ra.hp * 0.36 * pz, unten = un.hp * pz * (0.75 + ra.hp / 1720.0)}
	for i in 2:
		if bau["schulter%d" % i] != "": w.zonen["schulter%d" % i] = ra.hp * 0.26 * pz
	w.panzerung = 0.0
	for z in w.zonen: w.panzerung += w.zonen[z]
	w.tempo = un.tempo * ra.tempo
	var st: int = teil("steuerung", bau.steuerung).stufe; w.takt = [1.0, 0.90, 0.80][st - 1]; w.heiz = [1.0, 0.88, 0.76][st - 1]
	w.ziel = teil("zielhilfe", bau.zielhilfe).stufe
	w.emp = 0.6 if kniff(bau) == "funker" else 1.0      # Specter: EMP laedt schneller
	w.lader = w.takt * (0.75 if kniff(bau) == "lader" else 1.0)      # Nachladen der Magazine
	w.kuehl = 13.0 * (1.5 if bau.modul == "kuehler" else 1.0)
	var sa := schildarm(bau); var sq: Dictionary = TEILE.arm[bau["arm%d" % sa]] if sa >= 0 else TEILE.arm.schild
	w.schild_voll = sq.haelt; w.schild_lad = (0.05 * w.schild_voll + maxf(0.0, w.rest)) * sq.get("lad", 1.0)
	w.huelle_voll = TEILE.modul.huelle.haelt * (1.6 if kniff(bau) == "huelle" else 1.0) if bau.modul == "huelle" else 0.0
	# Feuerkraft = Schaden je Sekunde, Heizrate = Hitze je Sekunde bei Dauerfeuer
	var f := 0.0; var h := 0.0
	for p in ["arm0", "arm1", "schulter0", "schulter1"]:
		var q := teil(p, bau[p])
		if not q.has("schaden"): continue
		if q.has("munition"): var z: float = q.nachladen * w.lader + q.takt * w.takt * (q.munition / q.salve - 1); f += q.schaden * q.munition / z; h += q.hitze * w.heiz * (q.munition / q.salve) / z
		else: var z: float = zeit(q) * w.takt * (w.emp if wie(p, bau[p]) == "emp" else 1.0); f += q.schaden / z; h += q.hitze * w.heiz / z
	w.feuerkraft = f; w.heizrate = h
	w.hitze = 100.0 * h / (h + w.kuehl) if h > 0.0 else 0.0
	return w

# Preis, um von den vorhandenen Teilen aus ein Teil einzubauen. lager: "gruppe:teil" -> Anzahl
static func frei(lager: Dictionary, bau: Dictionary, platz: String, k: String) -> bool:
	var t := teil(platz, k)
	if (t.k == 0 and t.s == 0) or fest(bau.rahmen, platz) == k: return true
	var belegt := 0
	for p in PLAETZE:
		if p != platz and GRUPPE[p] == GRUPPE[platz] and bau[p] == k and fest(bau.rahmen, p) != k: belegt += 1
	return lager.get(GRUPPE[platz] + ":" + k, 0) > belegt

# Was ein Bauplan ueber den Startmech hinaus kostet: [Kronen, Stahl, Kupfer]; Startteile und die Hauptwaffen des Rahmens sind dabei
static func kosten(bau: Dictionary) -> Array:
	var o := [0, 0, 0]
	for p in PLAETZE:
		if bau[p] == START.bau[p] or (p != "rahmen" and fest(bau.rahmen, p) == bau[p]): continue
		var t := teil(p, bau[p]); o[0] += t.k; o[1] += t.s; o[2] += t.get("c", 0)
	return o
# So viel hat man hoechstens verdient, wenn man zum ersten Mal vor diesem Gegner steht: Startgeld und jeder Gegner davor einmal besiegt, heiler Rumpf, keine Abschaltung, zwei Teile abgetrennt
static func kasse(nr: int) -> Array:
	var o := [START.kronen, START.stahl, START.kupfer]
	for i in nr: o[0] += roundi(GEGNER[i].preis * 1.4) + 200; o[1] += GEGNER[i].stahl; o[2] += GEGNER[i].kupfer
	return o
static func leistbar(bau: Dictionary, nr: int) -> bool:
	var k := kosten(bau); var g := kasse(nr); return k[0] <= g[0] and k[1] <= g[1] and k[2] <= g[2]
# Bestenliste (MX-W22), alles im echten Spiel gemessen (probe bestbau, kreuz, pruefen liste):
# GRENZE = kuerzeste Zeit, die ein fehlerfreier Probespieler mit dem schnellsten Bauplan ueberhaupt (BESTBAU) braucht. Aendern sich Werte der Mechs, wird "pruefen liste" rot.
const GRENZE := [4.2, 8.6, 20.2, 9.9, 17.6, 25.3, 14.5, 29.1, 18.7, 49.2]
# PLATZ1 (Nico 28.12.2026, MX-W23 und MX-W25: "Ueberall nach dem Mech", "es soll immer erreichbar sein"): sehr guter Mensch mit einem ueblichen Mech, den man vor diesem Gegner beim ersten Mal
# bezahlen kann = bestes Viertel aller Siege von 60 bis 150 zufaelligen Bauplaenen (probe typbau). Letzter Wert = ganze Leiter mit selbst verdientem Geld und allen Fehlversuchen, bestes Viertel von
# 24 Laeufen (probe leiterlauf). TYPBAU = je Arena ein solcher Mech, mit dem Platz 1 im echten Ablauf erreicht wird (pruefen platz1). Mit einem spaeteren, staerkeren Mech ist man schneller als Platz 1.
const PLATZ1 := [61.6, 37.5, 63.5, 46.6, 49.8, 74.3, 40.4, 67.1, 47.6, 68.8, 717.1]
const TYPBAU := [
	{arm0 = "", arm1 = "kanone", modul = "", motor = "1", panzer = "0", rahmen = "scout", schulter0 = "doppel", schulter1 = "", steuerung = "1", unten = "vierbein", zielhilfe = "1"},
	{arm0 = "", arm1 = "zwilling", modul = "kuehler", motor = "1", panzer = "0", rahmen = "bastion", schulter0 = "kasten9", schulter1 = "moerser", steuerung = "1", unten = "zweibein", zielhilfe = "1"},
	{arm0 = "", arm1 = "sturm", modul = "platten", motor = "1", panzer = "0", rahmen = "specter", schulter0 = "artillerie", schulter1 = "", steuerung = "3", unten = "zweibein", zielhilfe = "1"},
	{arm0 = "faust", arm1 = "schiene", modul = "kuehler", motor = "2", panzer = "2", rahmen = "scout", schulter0 = "", schulter1 = "doppel", steuerung = "1", unten = "zweibein", zielhilfe = "3"},
	{arm0 = "schiene", arm1 = "faust", modul = "kuehler", motor = "4", panzer = "0", rahmen = "crusher", schulter0 = "artillerie", schulter1 = "raketen", steuerung = "3", unten = "zweibein", zielhilfe = "3"},
	{arm0 = "plasma", arm1 = "spritze", modul = "kuehler", motor = "4", panzer = "4", rahmen = "aegis", schulter0 = "doppel", schulter1 = "artillerie", steuerung = "3", unten = "vierbein", zielhilfe = "3"},
	{arm0 = "klinge", arm1 = "schild", modul = "duese", motor = "4", panzer = "4", rahmen = "titan", schulter0 = "doppel", schulter1 = "doppel", steuerung = "3", unten = "ketten", zielhilfe = "2"},
	{arm0 = "rotation", arm1 = "sturm", modul = "duese", motor = "3", panzer = "2", rahmen = "atlas", schulter0 = "raketen", schulter1 = "artillerie", steuerung = "3", unten = "ketten", zielhilfe = "2"},
	{arm0 = "emp", arm1 = "kanone", modul = "kuehler", motor = "4", panzer = "4", rahmen = "bastion", schulter0 = "kasten9", schulter1 = "doppel", steuerung = "3", unten = "zweibein", zielhilfe = "3"},
	{arm0 = "klinge", arm1 = "sturm", modul = "kuehler", motor = "2", panzer = "4", rahmen = "bastion", schulter0 = "moerser", schulter1 = "doppel", steuerung = "3", unten = "ketten", zielhilfe = "3"}]
const BESTBAU := [
	{arm0 = "praezision", arm1 = "schwer", modul = "kuehler", motor = "4", panzer = "4", rahmen = "titan", schulter0 = "raketen", schulter1 = "raketen", steuerung = "3", unten = "ketten", zielhilfe = "3"},
	{arm0 = "faust", arm1 = "faust", modul = "kuehler", motor = "4", panzer = "4", rahmen = "titan", schulter0 = "doppel", schulter1 = "artillerie", steuerung = "3", unten = "zweibein", zielhilfe = "3"},
	{arm0 = "schiene", arm1 = "schiene", modul = "kuehler", motor = "3", panzer = "1", rahmen = "titan", schulter0 = "raketen", schulter1 = "raketen", steuerung = "3", unten = "ketten", zielhilfe = "1"},
	{arm0 = "kanone", arm1 = "kanone", modul = "kuehler", motor = "2", panzer = "3", rahmen = "aegis", schulter0 = "doppel", schulter1 = "raketen", steuerung = "3", unten = "ketten", zielhilfe = "2"},
	{arm0 = "schiene", arm1 = "schiene", modul = "kuehler", motor = "3", panzer = "1", rahmen = "titan", schulter0 = "raketen", schulter1 = "raketen", steuerung = "3", unten = "ketten", zielhilfe = "1"},
	{arm0 = "schiene", arm1 = "schiene", modul = "kuehler", motor = "3", panzer = "1", rahmen = "viper", schulter0 = "vipergewehr", schulter1 = "artillerie", steuerung = "3", unten = "zweibein", zielhilfe = "1"},
	{arm0 = "kanone", arm1 = "kanone", modul = "flicker", motor = "2", panzer = "0", rahmen = "aegis", schulter0 = "doppel", schulter1 = "doppel", steuerung = "3", unten = "ketten", zielhilfe = "3"},
	{arm0 = "schiene", arm1 = "schiene", modul = "kuehler", motor = "3", panzer = "1", rahmen = "viper", schulter0 = "vipergewehr", schulter1 = "artillerie", steuerung = "3", unten = "zweibein", zielhilfe = "1"},
	{arm0 = "faust", arm1 = "faust", modul = "kuehler", motor = "4", panzer = "4", rahmen = "aegis", schulter0 = "doppel", schulter1 = "doppel", steuerung = "3", unten = "hover", zielhilfe = "3"},
	{arm0 = "schiene", arm1 = "praezision", modul = "kuehler", motor = "4", panzer = "4", rahmen = "titan", schulter0 = "artillerie", schulter1 = "artillerie", steuerung = "3", unten = "zweibein", zielhilfe = "3"}]
static func bestwerte(w: Node) -> void: w.Bestwerte(PackedFloat64Array(PLATZ1.slice(0, GEGNER.size()).map(func(x): return x / 1.25)), PLATZ1[-1] / 1.25)      # die Grundlage rechnet Platz 1 = 1,25 x B bis Platz 10 = 4 x B
