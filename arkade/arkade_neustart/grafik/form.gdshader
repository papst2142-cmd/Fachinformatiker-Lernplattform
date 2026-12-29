// Eigene einfache Formen: Eckenfarbe, Alpha 0 = leuchtet selbst, Alpha 1 = nur beleuchtet.
shader_type spatial;
uniform float hell = 1.0;
varying vec4 f;
void vertex() { f = COLOR; }
void fragment() {
	vec3 c = pow(f.rgb, vec3(2.2));
	ALBEDO = c * f.a;
	ROUGHNESS = 0.4;
	EMISSION = c * (1.0 - f.a) * hell;
}
