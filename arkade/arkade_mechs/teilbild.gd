# Teilbilder (tex/teil_*.png) in einem gemeinsamen Bild (Atlas): Bilder aus demselben Atlas zeichnet Godot in einem Aufruf,
# jedes eigene Bild kostet dagegen einen eigenen (ARK-107/ARK-104). Der Atlas entsteht beim ersten Gebrauch aus den Einzelbildern.
extends RefCounted
const ORDNER := "res://arkade/arkade_mechs/tex/"
const SPALTEN := 8
static var atlas: ImageTexture
static var stuecke := {}      # Pfad -> AtlasTexture
static func bild(pfad: String) -> Texture2D:
	if atlas == null: _bauen()
	return stuecke[pfad] if stuecke.has(pfad) else load(pfad)
static func _bauen() -> void:
	var namen := Array(ResourceLoader.list_directory(ORDNER)).filter(func(n: String): return n.begins_with("teil_") and n.ends_with(".png")); namen.sort()
	var erst: Image = (load(ORDNER + namen[0]) as Texture2D).get_image(); var w := erst.get_width(); var h := erst.get_height()
	var bild := Image.create_empty(w * SPALTEN, h * ceili(namen.size() / float(SPALTEN)), false, Image.FORMAT_RGBA8); var orte := {}
	for i in namen.size():
		var e: Image = (load(ORDNER + namen[i]) as Texture2D).get_image()
		if e.get_size() != Vector2i(w, h): continue      # andere Groesse bleibt Einzelbild
		if e.get_format() != Image.FORMAT_RGBA8: e.convert(Image.FORMAT_RGBA8)
		var o := Vector2i(i % SPALTEN * w, i / SPALTEN * h); bild.blit_rect(e, Rect2i(Vector2i.ZERO, e.get_size()), o); orte[ORDNER + namen[i]] = Rect2(o, Vector2(w, h))
	atlas = ImageTexture.create_from_image(bild)
	for p in orte: var a := AtlasTexture.new(); a.atlas = atlas; a.region = orte[p]; stuecke[p] = a
