// Laeufer (ARK-42): wie form (Eckenfarbe, Alpha 0 = leuchtet), dazu schwingen die Beine (UV.y = 1, UV.x = Seite) um die Huefte.
shader_type spatial;
uniform float hell = 1.0;
uniform vec2 huefte = vec2(1.3, -0.05);
// schritt: Phase des Laufens (Bogenmass); weit: wie weit die Beine schwingen; hocke: angezogen im Sprung (0 bis 1)
instance uniform float schritt = 0.0;
instance uniform float weit = 0.0;
instance uniform float hocke = 0.0;
varying vec4 f;
void vertex() {
	f = COLOR;
	if (UV.y > 0.5) {
		float a = sin(schritt) * weit * UV.x - hocke * 0.5;
		vec2 p = VERTEX.yz - huefte;
		float c = cos(a), s = sin(a);
		vec2 q = vec2(p.x * c - p.y * s, p.x * s + p.y * c);
		VERTEX.yz = huefte + q;
		NORMAL.yz = vec2(NORMAL.y * c - NORMAL.z * s, NORMAL.y * s + NORMAL.z * c);
	}
}
void fragment() {
	vec3 c = pow(f.rgb, vec3(2.2));
	ALBEDO = c * f.a;
	ROUGHNESS = 0.4;
	EMISSION = c * (1.0 - f.a) * hell;
}
