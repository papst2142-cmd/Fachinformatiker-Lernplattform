shader_type spatial;
// Flammen, Glut, Kerzen, Fensterglas, Laternenlicht: leuchten selbst. "flackern" laesst die Spitzen wandern.
render_mode unshaded;

uniform float staerke = 1.6;
uniform float flackern = 0.0;

void vertex() {
	COLOR.rgb = pow(COLOR.rgb, vec3(2.2));
	float eigen = MODEL_MATRIX[3].x * 3.7 + MODEL_MATRIX[3].z * 5.3;
	float hoch = max(VERTEX.y, 0.0);
	VERTEX.x += sin(TIME * 9.0 + eigen + hoch * 6.0) * hoch * 0.22 * flackern;
	VERTEX.z += cos(TIME * 7.3 + eigen * 1.7 + hoch * 5.0) * hoch * 0.18 * flackern;
	VERTEX.y *= 1.0 + sin(TIME * 13.0 + eigen) * 0.14 * flackern;
}

// Gerechnet wird immer in Lichtwerten. OpenGL erwartet die Farbe am Ende aber in Bildschirmwerten und rechnet sie selbst zurueck:
// ohne diese Zeile waere dort alles fast schwarz.
vec3 ausgeben(vec3 licht, bool bildschirm) {
	return bildschirm ? pow(max(licht, vec3(0.0)), vec3(1.0 / 2.2)) : licht;
}

void fragment() {
	ALBEDO = COLOR.rgb * staerke;
	ALBEDO = ausgeben(ALBEDO, OUTPUT_IS_SRGB);
}
