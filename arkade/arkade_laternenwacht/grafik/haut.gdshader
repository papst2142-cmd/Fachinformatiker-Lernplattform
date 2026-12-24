shader_type spatial;
// Eigene Figuren (Krieger, Daemonen, Platzhalter-Held): Farbe aus den Ecken, Deckung der Ecke = wie stark die Stelle glueht.
render_mode specular_disabled;

uniform vec3 rand : source_color = vec3(1.0);
uniform float treffer = 0.0;
uniform float gluehen = 0.0;

void vertex() {
	COLOR.rgb = pow(COLOR.rgb, vec3(2.2));
}

void fragment() {
	float kante = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	ALBEDO = COLOR.rgb;
	ROUGHNESS = 1.0;
	EMISSION = COLOR.rgb * COLOR.a * (1.4 + gluehen * 2.2) + rand * kante * (0.35 + gluehen * 0.5);
	EMISSION += vec3(1.0, 0.85, 0.7) * treffer * 0.9;
}
