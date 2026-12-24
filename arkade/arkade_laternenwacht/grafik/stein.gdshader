shader_type spatial;
// Mauern, Boden, Grabsteine: die Farbe steckt in den Ecken, je Stueck ist eine eigene Toenung eingerechnet.
render_mode specular_disabled;

void vertex() {
	COLOR.rgb = pow(COLOR.rgb, vec3(2.2));
}

// Gerechnet wird immer in Lichtwerten. OpenGL erwartet die Farbe am Ende aber in Bildschirmwerten und rechnet sie selbst zurueck:
// ohne diese Zeile waere dort alles fast schwarz.
vec3 ausgeben(vec3 licht, bool bildschirm) {
	return bildschirm ? pow(max(licht, vec3(0.0)), vec3(1.0 / 2.2)) : licht;
}

void fragment() {
	ALBEDO = COLOR.rgb;
	ROUGHNESS = 1.0;
	ALBEDO = ausgeben(ALBEDO, OUTPUT_IS_SRGB);
}
