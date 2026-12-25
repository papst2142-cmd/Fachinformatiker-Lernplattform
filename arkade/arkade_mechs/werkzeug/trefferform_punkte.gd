extends SceneTree
func _init():
	var C = load("res://chassis.gd"); var BB = load("res://bau.gd"); var MB = load("res://mechbau.gd"); var o := {}
	for ra in ["niete", "zange", "feile", "meissel", "ramme", "amboss", "hochofen"]:
		var b = BB.new(); b.fein = 0.5; var m = C.new(b, Transform3D(), Color.RED, Color.WHITE, Color.WHITE)
		m.baue({rahmen = ra, unten = "zweibein", arme = ["", ""], schultern = ["", ""], panzer = 0, module = [""], det = 0})
		var R = MB.RAHMEN[ra]; var q := {}
		for t in [["rumpf", R.r], ["arm1", R.s], ["unterarm1", R.s]]:
			var k: int = m.nr[t[0]]; var inv: Transform3D = m.ruhe[k].affine_inverse(); var l := []
			for i in b.v.size():
				if b.bo[i * 4] == k: var p: Vector3 = inv * b.v[i] / t[1]; l.append_array([snappedf(p.x, 0.001), snappedf(p.y, 0.001), snappedf(p.z, 0.001)])
			q[t[0]] = l
		o[ra] = q
	var f = FileAccess.open("/tmp/dump.json", FileAccess.WRITE); f.store_string(JSON.stringify(o)); f.close(); quit()
