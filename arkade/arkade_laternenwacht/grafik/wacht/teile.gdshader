shader_type spatial;
// Schwert und Laterne: Farbe aus den Ecken (Bildschirmwerte), Deckung 0 = die Stelle leuchtet selbst.
uniform float glanz = 0.35;

// OpenGL (Compatibility) nimmt alles, was ein Stoff ausgibt, als Bildschirmwerte und liefert Bilder mit source_color ungewandelt (ARK-63 2a,
// gemessen in Meldung AR-15). Gerechnet wird in Lichtwerten, am Ende ausgeben(): dann zeigen Vulkan und OpenGL dasselbe.
vec3 lichtwert(vec3 c, bool bildschirm) {
	return bildschirm ? mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), c)) : c;
}
vec3 ausgeben(vec3 c, bool bildschirm) {
	c = max(c, vec3(0.0));
	return bildschirm ? mix(c * 12.92, pow(c, vec3(1.0 / 2.4)) * 1.055 - 0.055, step(vec3(0.0031308), c)) : c;
}

void fragment() {
	vec3 c = pow(COLOR.rgb, vec3(2.2));
	ALBEDO = ausgeben(c * COLOR.a, OUTPUT_IS_SRGB);
	EMISSION = ausgeben(c * (1.0 - COLOR.a) * 2.4, OUTPUT_IS_SRGB);
	METALLIC = glanz;
	ROUGHNESS = 0.42;
}
