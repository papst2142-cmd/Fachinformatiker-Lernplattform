# Weg (b): Spielregeln als GDScript im Paket.
extends Node2D
@export var grafik: Texture2D
@export var ton: AudioStream

func Spielen(schritte: int) -> String:
	var w = JSON.parse_string(FileAccess.get_file_as_string("res://gd/level.json"))
	var g: float = w["schwerkraft"]; var sprung: float = w["sprung"]
	var y := 0.0; var v := 0.0; var landungen := 0
	for i in schritte:
		v -= g / 60.0; y += v / 60.0
		if y <= 0.0:
			y = 0.0; v = sprung; landungen += 1
	return "GDScript aus dem Paket: Level '%s', %d Landungen, Grafik %dx%d, Ton %.2f s" % [w["name"], landungen, grafik.get_width(), grafik.get_height(), ton.get_length()]
