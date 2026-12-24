shader_type spatial;
// Eigene Figuren (Krieger, Daemonen, Platzhalter-Held): Farbe aus den Ecken, Deckung der Ecke = wie stark die Stelle glueht.
render_mode specular_disabled;

uniform vec3 rand : source_color = vec3(1.0);
uniform float treffer = 0.0;
uniform float gluehen = 0.0;

void vertex() {
	COLOR.rgb = pow(COLOR.rgb, vec3(2.2));
}

// Gerechnet wird immer in Lichtwerten. OpenGL erwartet die Farbe am Ende aber in Bildschirmwerten und rechnet sie selbst zurueck:
// ohne diese Zeile waere dort alles fast schwarz.
vec3 ausgeben(vec3 licht, bool bildschirm) {
	return bildschirm ? pow(max(licht, vec3(0.0)), vec3(1.0 / 2.2)) : licht;
}

void fragment() {
	float kante = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	ALBEDO = COLOR.rgb;
	ROUGHNESS = 1.0;
	EMISSION = COLOR.rgb * COLOR.a * (1.4 + gluehen * 2.2) + rand * kante * (0.35 + gluehen * 0.5);
	EMISSION += vec3(1.0, 0.85, 0.7) * treffer * 0.9;
	ALBEDO = ausgeben(ALBEDO, OUTPUT_IS_SRGB);
	EMISSION = ausgeben(EMISSION, OUTPUT_IS_SRGB);
}
