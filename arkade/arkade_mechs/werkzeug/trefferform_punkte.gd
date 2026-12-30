extends SceneTree
func _init():
	var E = load("res://arkade/arkade_mechs/entwurf.gd"); var BB = load("res://arkade/arkade_mechs/bau.gd"); var MB = load("res://arkade/arkade_mechs/mechbau.gd"); var o := {}
	for ra in (OS.get_cmdline_user_args() if not OS.get_cmdline_user_args().is_empty() else PackedStringArray(E.ARTEN)):
		var b = BB.new(); b.fein = 0.5; var m = (E if ra in E.ARTEN else load("res://arkade/arkade_mechs/chassis.gd")).new(b, Transform3D(), Color.RED, Color.WHITE, Color.WHITE)
		m.baue({rahmen = ra, unten = "zweibein", arme = ["", ""], schultern = ["", ""], panzer = 0, module = [""], det = 0, spiel = true})
		var R = MB.RAHMEN[ra]; var q := {}
		for t in [["rumpf", R.r], ["arm1", R.s], ["unterarm1", R.s]]:
			var k: int = m.nr[t[0]]; var inv: Transform3D = m.ruhe[k].affine_inverse(); var l := []
			for i in b.v.size():
				if b.bo[i * 4] == k: var p: Vector3 = inv * b.v[i] / t[1]; l.append_array([snappedf(p.x, 0.001), snappedf(p.y, 0.001), snappedf(p.z, 0.001)])
			q[t[0]] = l
		o[ra] = q
	var f = FileAccess.open("/tmp/dump.json", FileAccess.WRITE); f.store_string(JSON.stringify(o)); f.close(); quit()
