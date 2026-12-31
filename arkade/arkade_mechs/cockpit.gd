# Kanzel fuer die Sicht von innen. Haengt an der Kamera. Bildschirme zeichnet die Anzeige an die Ecken aus "schirm".
extends Node3D
# Namen der Skripte (aus dem Paket geladen, deshalb ohne class_name)
const Bau = preload("res://arkade/arkade_mechs/bau.gd")
var schirm := []
func bauen(mat: Material) -> void:
	var c := Bau.new(); c.schatten = false; c.uvm = 2.6; c.teiler = 3; c.fein = 0.8; var C := Transform3D()
	var I := func(x: float, y: float, z: float, rx := 0.0, ry := 0.0, rz := 0.0) -> Transform3D: return C * Transform3D(Basis.from_euler(Vector3(deg_to_rad(rx), deg_to_rad(ry), deg_to_rad(rz))), Vector3(x, y, z))
	var gr := Color(0.13, 0.135, 0.15)
	for x in [-1.0, 1.0]:   # gebogene Kanzelholme mit heller Innenkante
		c.zug(C, [[Vector3(x * 0.80, -0.75, -0.82), 0.055, 0.10], [Vector3(x * 0.96, -0.35, -0.95), 0.060, 0.11], [Vector3(x * 1.06, 0.10, -0.98), 0.055, 0.11], [Vector3(x * 1.02, 0.45, -0.95), 0.060, 0.11], [Vector3(x * 0.82, 0.72, -0.88), 0.07, 0.11], [Vector3(x * 0.48, 0.86, -0.80), 0.07, 0.11]], Vector3(1, 0.3 * x, 0), gr, Bau.LACK, 12, 3.2)
		c.zug(C, [[Vector3(x * 0.745, -0.75, -0.84), 0.012, 0.030], [Vector3(x * 0.895, -0.35, -0.97), 0.012, 0.030], [Vector3(x * 0.998, 0.10, -1.0), 0.012, 0.030], [Vector3(x * 0.955, 0.43, -0.97), 0.012, 0.030], [Vector3(x * 0.76, 0.675, -0.90), 0.012, 0.030]], Vector3(1, 0, 0), Color(0.50, 0.06, 0.045), Bau.LACK, 8, 2.4)
		# Seitenpult
		c.loft(I.call(x * 0.90, -0.62, -0.58, 0, x * -28), [[0.0, 0.27, 0.24, 0, 0, 3.4], [0.17, 0.25, 0.21, 0, 0.02, 3.4]], gr, Bau.LACK, 20, 0.035)
		for q in 5: c.dreh(I.call(x * (0.74 + q * 0.065), -0.448, -0.60 - q * 0.030, 0, 0), [[0.020, 0.0], [0.019, 0.012], [0.012, 0.018], [0.001, 0.019]], [Color(1, 0.3, 0.1), Color(1, 0.7, 0.2), Color(0.3, 1, 0.5), Color(0.3, 0.7, 1), Color(1, 0.7, 0.2)][q], Bau.GLAS, 12, 1.6)
		# Steuerknueppel und Hand im Handschuh, Unterarm mit Neuralband
		var H: Transform3D = I.call(x * 0.57, -0.36, -0.72, -14, x * 12, x * -6)
		c.zug(H, [[Vector3(0, -0.36, 0.04), 0.020, 0.020], [Vector3(0, -0.10, 0.01), 0.020, 0.020], [Vector3(0, -0.07, 0.0), 0.029, 0.033], [Vector3(0, 0.03, -0.004), 0.025, 0.029], [Vector3(0, 0.085, -0.008), 0.027, 0.032], [Vector3(0, 0.110, -0.010), 0.033, 0.037], [Vector3(0, 0.134, -0.012), 0.034, 0.038], [Vector3(0, 0.146, -0.013), 0.030, 0.034], [Vector3(0, 0.152, -0.013), 0.020, 0.024]], Vector3(1, 0, 0), Color(0.06, 0.062, 0.07), Bau.GUMMI, 18, 2.4)
		c.dreh(H * Transform3D(Basis(), Vector3(0, 0.148, -0.012)), [[0.013, 0.0], [0.012, 0.010], [0.001, 0.014]], Color(1, 0.15, 0.05), Bau.GLAS, 12, 2.4)
		var hand := Color(0.15, 0.155, 0.17); var pol := Color(0.42, 0.055, 0.045)
		c.zug(H, [[Vector3(x * 0.052, -0.090, 0.075), 0.030, 0.034], [Vector3(x * 0.052, -0.045, 0.060), 0.040, 0.038], [Vector3(x * 0.050, 0.005, 0.045), 0.044, 0.037], [Vector3(x * 0.046, 0.052, 0.034), 0.038, 0.027], [Vector3(x * 0.044, 0.070, 0.030), 0.024, 0.016]], Vector3(1, 0, 0.6 * x), hand, Bau.GUMMI, 14, 2.5)
		for q in 4:   # Finger liegen um den Griff
			var y := 0.052 - q * 0.031; var d := 0.0145 - 0.0008 * absf(q - 1.2)
			c.zug(H, [[Vector3(x * 0.058, y, 0.022), d, d], [Vector3(x * 0.056, y + 0.001, -0.016), d * 1.12, d * 1.12], [Vector3(x * 0.040, y, -0.042), d * 1.08, d * 1.08], [Vector3(x * 0.012, y - 0.001, -0.051), d * 1.05, d * 1.05], [Vector3(x * -0.018, y - 0.002, -0.044), d * 0.98, d * 0.98], [Vector3(x * -0.034, y - 0.002, -0.028), d * 0.7, d * 0.7]], Vector3(0, 1, 0), hand.lightened(0.05), Bau.GUMMI, 9, 2.0)
			c.zug(H, [[Vector3(x * 0.070, y, 0.010), d * 0.70, 0.003], [Vector3(x * 0.071, y, -0.012), d * 0.80, 0.006], [Vector3(x * 0.062, y, -0.030), d * 0.6, 0.003]], Vector3(0, 1, 0), pol, Bau.LACK, 8, 2.6)
		c.zug(H, [[Vector3(x * 0.040, 0.012, 0.056), 0.020, 0.022], [Vector3(x * 0.030, 0.050, 0.046), 0.021, 0.021], [Vector3(x * 0.016, 0.084, 0.038), 0.0185, 0.0185], [Vector3(x * 0.002, 0.112, 0.030), 0.0185, 0.0175], [Vector3(x * -0.006, 0.134, 0.022), 0.0165, 0.0150], [Vector3(x * -0.009, 0.146, 0.016), 0.0080, 0.0070]], Vector3(1, 0, 0), hand.lightened(0.05), Bau.GUMMI, 10, 2.0)
		c.zug(H, [[Vector3(x * 0.082, -0.030, 0.062), 0.020, 0.004], [Vector3(x * 0.084, 0.006, 0.052), 0.024, 0.008], [Vector3(x * 0.076, 0.040, 0.040), 0.018, 0.004]], Vector3(0, 0, 1), pol, Bau.LACK, 10, 2.8)
		var hg: Vector3 = Vector3(x * 0.052, -0.080, 0.078); var ell: Vector3 = Vector3(x * 0.16, -0.42, 0.24)
		c.zug(H, [[hg, 0.036, 0.040], [hg.lerp(ell, 0.10), 0.046, 0.050], [hg.lerp(ell, 0.5), 0.060, 0.064], [ell, 0.070, 0.074]], Vector3(1, 0, 0), Color(0.30, 0.045, 0.035), Bau.GUMMI, 16, 2.2)
		for q in 3: c.zug(H, [[hg.lerp(ell, 0.12 + q * 0.09), 0.051 + q * 0.0035, 0.055 + q * 0.0035], [hg.lerp(ell, 0.145 + q * 0.09), 0.053 + q * 0.0035, 0.057 + q * 0.0035]], Vector3(1, 0, 0), Color(0.2, 0.75, 1.0), Bau.GLAS, 16, 2.2, 2.2)
	# Dachholm und Armaturenbrett, beide gewoelbt
	c.zug(C, [[Vector3(-0.60, 0.80, -0.84), 0.07, 0.10], [Vector3(-0.3, 0.85, -0.93), 0.07, 0.10], [Vector3(0, 0.865, -0.96), 0.07, 0.10], [Vector3(0.3, 0.85, -0.93), 0.07, 0.10], [Vector3(0.60, 0.80, -0.84), 0.07, 0.10]], Vector3(0, 1, 0), gr, Bau.LACK, 12, 3.0)
	c.zug(C, [[Vector3(-1.05, -0.86, -0.66), 0.10, 0.17], [Vector3(-0.72, -0.76, -0.86), 0.11, 0.19], [Vector3(-0.36, -0.715, -0.97), 0.11, 0.20], [Vector3(0, -0.70, -1.0), 0.11, 0.20], [Vector3(0.36, -0.715, -0.97), 0.11, 0.20], [Vector3(0.72, -0.76, -0.86), 0.11, 0.19], [Vector3(1.05, -0.86, -0.66), 0.10, 0.17]], Vector3(0, 1, 0), gr, Bau.LACK, 14, 3.0)
	for q in 3: c.loft(I.call((q - 1) * 0.45, -0.550, -0.96, 58), [[0.0, 0.212, 0.102, 0, 0, 6.0], [0.014, 0.206, 0.096, 0, 0, 6.0]], Color(0.012, 0.014, 0.018), Bau.GUMMI, 28, 0.004)
	for q in 3:
		var S: Transform3D = I.call((q - 1) * 0.45, -0.545, -0.96, 58); schirm.append([S * Vector3(-0.20, 0.01, -0.09), S * Vector3(0.20, 0.01, -0.09), S * Vector3(-0.20, 0.01, 0.09)])
	var lp := OmniLight3D.new(); lp.position = C * Vector3(0, -0.15, -0.35); lp.light_color = Color(0.5, 0.75, 1.0); lp.light_energy = 0.35; lp.omni_range = 1.8; lp.light_specular = 0.0; add_child(lp)
	var l2 := OmniLight3D.new(); l2.position = C * Vector3(0, 0.6, -0.5); l2.light_color = Color(1.0, 0.6, 0.35); l2.light_energy = 0.55; l2.omni_range = 2.0; l2.light_specular = 0.2; add_child(l2)
	c.rein(self, mat)
