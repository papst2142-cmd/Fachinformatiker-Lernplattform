shader_type spatial;
// Schwert und Laterne: Farbe aus den Ecken (Bildschirmwerte), Deckung 0 = die Stelle leuchtet selbst.
uniform float glanz = 0.35;

void fragment() {
	vec3 c = pow(COLOR.rgb, vec3(2.2));
	ALBEDO = c * COLOR.a;
	EMISSION = c * (1.0 - COLOR.a) * 2.4;
	METALLIC = glanz;
	ROUGHNESS = 0.42;
}
