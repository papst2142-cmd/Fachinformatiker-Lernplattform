// Laeufer (ARK-42): wie form (Eckenfarbe, Alpha 0 = leuchtet), dazu schwingen die Beine (UV.y = 1, UV.x = Seite) um die Huefte.
shader_type spatial;
uniform float hell = 1.0;
uniform vec2 huefte = vec2(1.3, -0.05);
// schritt: Phase des Laufens (Bogenmass); weit: wie weit die Beine schwingen; hocke: wie weit sie im Sprung angezogen sind (Bogenmass);
// heben: wie weit der Fuss beim Schwingen hochgeht, damit er nie durch den Boden reicht (ARK-55 Fund 4; Probe --messen, Zeile GEGNERUMRISS, rechnet das nach)
instance uniform float schritt = 0.0;
instance uniform float weit = 0.0;
instance uniform float hocke = 0.0;
instance uniform float heben = 0.0;
// aus: abgeschaltet sind Visier, Muendung und Antennenspitze dunkel (ARK-58)
instance uniform float aus = 0.0;
varying vec4 f;
void vertex() {
	f = COLOR;
	if (UV.y > 0.5) {
		float a = sin(schritt) * weit * UV.x - hocke;
		float unten = 1.0 - clamp(VERTEX.y / huefte.x, 0.0, 1.0);
		vec2 p = VERTEX.yz - huefte;
		float c = cos(a), s = sin(a);
		vec2 q = vec2(p.x * c - p.y * s, p.x * s + p.y * c);
		VERTEX.yz = huefte + q;
		VERTEX.y += heben * abs(sin(a)) * unten;
		NORMAL.yz = vec2(NORMAL.y * c - NORMAL.z * s, NORMAL.y * s + NORMAL.z * c);
	}
}
void fragment() {
	vec3 c = pow(f.rgb, vec3(2.2));
	ALBEDO = c * f.a;
	ROUGHNESS = 0.4;
	EMISSION = c * (1.0 - f.a) * hell * (1.0 - aus);
}
