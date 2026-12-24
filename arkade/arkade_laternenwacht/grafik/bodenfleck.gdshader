shader_type spatial;
// Weicher Fleck auf dem Boden: Schatten unter den Figuren.
render_mode unshaded, blend_mix, depth_draw_never, shadows_disabled;

// Gerechnet wird immer in Lichtwerten. OpenGL erwartet die Farbe am Ende aber in Bildschirmwerten und rechnet sie selbst zurueck:
// ohne diese Zeile waere dort alles fast schwarz.
vec3 ausgeben(vec3 licht, bool bildschirm) {
	return bildschirm ? pow(max(licht, vec3(0.0)), vec3(1.0 / 2.2)) : licht;
}

void fragment() {
	float d = clamp(1.0 - length(UV - vec2(0.5)) * 2.0, 0.0, 1.0);
	ALBEDO = COLOR.rgb;
	ALPHA = smoothstep(0.0, 0.7, d) * COLOR.a;
	ALBEDO = ausgeben(ALBEDO, OUTPUT_IS_SRGB);
}
