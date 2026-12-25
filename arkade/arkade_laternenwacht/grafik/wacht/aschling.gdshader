shader_type spatial;
// Aschling: verkohlte Schollen, Deckung des Bildes unter 1 = Glut in den Rissen, Eckenfarbe a = leuchtende Augen. zerfall 0 bis 1 loest ihn zu Asche auf.
uniform sampler2D bild : source_color, filter_linear_mipmap, repeat_enable;
uniform float treffer = 0.0;
uniform float gluehen = 0.0;
uniform float zerfall = 0.0;
// Bosse: andere Glut in den Rissen (Donnerfuerst blau, Engel golden) und hellere Haut (Engel)
uniform vec3 glutfarbe = vec3(1.0, 0.16, 0.02);
uniform float hell = 1.0;
// Bosse: so viel grauer (0 = Farbe des Bildes, 1 = ganz grau), der Donnerfuerst schiefergrau, der Engel bleich wie Stein
uniform float grau = 0.0;

// OpenGL (Compatibility) liefert Bilder mit source_color ungewandelt in Bildschirmwerten und nimmt alles, was der Stoff ausgibt, als
// Bildschirmwerte (ARK-63 2a/3a, gemessen in Meldung AR-15). Gerechnet wird darum ueberall in Lichtwerten: Bilder einlesen mit lichtwert(),
// Eckenfarben stehen schon in Lichtwerten (in beiden Darstellern unveraendert), am Ende ausgeben(). Dann zeigen Vulkan und OpenGL dasselbe.
vec3 lichtwert(vec3 c, bool bildschirm) {
	return bildschirm ? mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), c)) : c;
}
vec3 ausgeben(vec3 c, bool bildschirm) {
	c = max(c, vec3(0.0));
	return bildschirm ? mix(c * 12.92, pow(c, vec3(1.0 / 2.4)) * 1.055 - 0.055, step(vec3(0.0031308), c)) : c;
}

void fragment() {
	vec4 farbe = COLOR;
	vec4 b = texture(bild, UV);
	b.rgb = lichtwert(b.rgb, OUTPUT_IS_SRGB);
	float glut = pow((1.0 - b.a) * 1.27, 1.6);
	vec3 haut = b.rgb * farbe.rgb * 0.62 * mix(1.0, 0.25, zerfall);
	haut = mix(haut, vec3(dot(haut, vec3(0.3, 0.59, 0.11))), grau) * hell;
	float kante = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	ALBEDO = ausgeben(haut * (1.0 - farbe.a), OUTPUT_IS_SRGB);
	ROUGHNESS = 0.6;
	SPECULAR = 0.4;
	vec3 licht = glutfarbe * glut * (2.0 + gluehen * 3.0) + farbe.rgb * farbe.a * 2.2 + mix(vec3(1.0, 0.25, 0.08), glutfarbe, 0.5) * kante * (0.07 + gluehen * 0.5);
	licht += vec3(1.0, 0.8, 0.6) * treffer * 0.7;
	if (zerfall > 0.0) {
		float w = fract(sin(dot(floor(UV * 40.0), vec2(12.9898, 78.233))) * 43758.5453);
		if (w < zerfall) {
			discard;
		}
		licht += vec3(1.0, 0.3, 0.05) * smoothstep(0.16, 0.0, w - zerfall) * 2.5;
	}
	EMISSION = ausgeben(licht, OUTPUT_IS_SRGB);
}
