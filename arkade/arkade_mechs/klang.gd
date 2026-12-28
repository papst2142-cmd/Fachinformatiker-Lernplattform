# Klaenge: ein kleiner Vorrat an Abspielern. Musik laeuft leise in Schleife.
extends Node
var ton := {}
var frei: Array[AudioStreamPlayer] = []
var musik: AudioStreamPlayer
var stumm := false
var zuletzt := {}
var laut := 0.8                   # 0..1 Lautstaerke aus den Optionen des Spiels
var ton_app := 1.0; var musik_app := 1.0      # Lautstaerke der App (Kontext der Arkade-Grundlage), 0..1
func _ready() -> void:
	for f in DirAccess.get_files_at("res://arkade/arkade_mechs/ton/"):
		var n := f.trim_suffix(".import").trim_suffix(".remap")
		if (n.ends_with(".wav") or n.ends_with(".ogg")) and not ton.has(n.get_basename()): ton[n.get_basename()] = load("res://arkade/arkade_mechs/ton/" + n)
	for i in 20: var a := AudioStreamPlayer.new(); add_child(a); frei.append(a)
	musik = AudioStreamPlayer.new(); add_child(musik); lautstaerke(laut)
# Pegel ueber den Tonkanal der Grundlage (ArkadeTon haengt jeden Abspieler dieses Spiels an „Arkade“); hier nie den Hauptkanal aendern
func lautstaerke(l: float) -> void: laut = l; musik.volume_db = _musik_db + _db(musik_app)
func _db(app: float) -> float: return linear_to_db(maxf(laut * app, 0.0001))
var _musik_db := -9.0
var _zufall := RandomNumberGenerator.new()      # eigene Zahlenfolge: ob ein Klang kommt, haengt an der echten Uhr und darf den Kampf (gemeinsamer Zufall) nicht veraendern
static var eigen := true      # aus nur fuer die Gegenprobe
func spiel(n: String, db := 0.0, hoehe := 0.0) -> void:
	if stumm or not ton.has(n): return
	var jetzt := Time.get_ticks_msec()
	if jetzt - zuletzt.get(n, -999) < (45 if n in ["gatling", "treffer", "schild"] else 25): return
	zuletzt[n] = jetzt; var a := frei[0]
	for q in frei:
		if not q.playing: a = q; break
	frei.erase(a); frei.append(a); a.stream = ton[n]; a.volume_db = db - 6.0 + _db(ton_app); a.pitch_scale = (_zufall.randf_range(0.94, 1.06) if eigen else randf_range(0.94, 1.06)) if hoehe == 0.0 else hoehe; a.play()
func musik_an(n: String, db := -9.0) -> void:
	if stumm or not ton.has(n) or (musik.playing and musik.stream == ton[n]): return
	musik.stream = ton[n]
	if musik.stream is AudioStreamOggVorbis: musik.stream.loop = true
	_musik_db = db; musik.volume_db = -45.0; musik.play(); create_tween().tween_property(musik, "volume_db", db + _db(musik_app), 2.5)
# Alles anhalten; die Tonausgabe gibt die Klaenge erst nach ihrem naechsten Durchlauf frei
func aus() -> void:
	stumm = true; musik.stop()
	for a in frei: a.stop()
