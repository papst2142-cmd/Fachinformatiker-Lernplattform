extends Node3D
var mat: ShaderMaterial
var klang: Klang
var kampf: Kampf
func _ready() -> void:
	mat = ShaderMaterial.new(); mat.shader = load("res://s/stahl.gdshader")
	for k in [["maske", "platte_m.png"], ["norm", "platte_n.png"], ["bilder", "bilder.png"]]: mat.set_shader_parameter(k[0], load("res://tex/" + k[1]))
	klang = Klang.new(); add_child(klang)
	var a := OS.get_cmdline_user_args()
	if a.size() > 0:
		var p = load("res://probe.gd").new(); p.m = self; add_child(p); p.start(a)

var ebene: CanvasLayer
func anzeige(k: Kampf) -> void:
	var c := Cockpit.new(); c.bauen(mat); k.cam.add_child(c); k.cockpit = c; c.visible = false
	if ebene: ebene.queue_free()
	ebene = CanvasLayer.new(); add_child(ebene); k.hud = Hud.new(k); ebene.add_child(k.hud)
