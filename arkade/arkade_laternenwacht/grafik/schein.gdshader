shader_type spatial;
// Weicher Lichthof um Funken, Seelen und Flammen, immer zur Kamera gedreht. Farbe und Staerke aus der Farbe des Stuecks.
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;

void vertex() {
	float g = length(MODEL_MATRIX[0].xyz);
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * g, INV_VIEW_MATRIX[1] * g, INV_VIEW_MATRIX[2] * g, MODEL_MATRIX[3]);
}

// Gerechnet wird immer in Lichtwerten. OpenGL erwartet die Farbe am Ende aber in Bildschirmwerten und rechnet sie selbst zurueck:
// ohne diese Zeile waere dort alles fast schwarz.
vec3 ausgeben(vec3 licht, bool bildschirm) {
	return bildschirm ? pow(max(licht, vec3(0.0)), vec3(1.0 / 2.2)) : licht;
}

void fragment() {
	float d = clamp(1.0 - length(UV - vec2(0.5)) * 2.0, 0.0, 1.0);
	ALBEDO = COLOR.rgb * d * d * COLOR.a;
	// OpenGL zaehlt den Schein erst in Bildschirmwerten dazu, das wirkt staerker: deshalb dort weniger
	ALBEDO = ausgeben(ALBEDO, OUTPUT_IS_SRGB) * (OUTPUT_IS_SRGB ? 0.6 : 1.0);
}
