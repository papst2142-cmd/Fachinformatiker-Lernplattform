shader_type spatial;
// Weiche runde Flecken und kleine Splitter in einem Zeichenaufruf, Farbe und Staerke aus der Farbe des Stuecks. Angabe je Stueck: x = 0 dunkler Fleck, der
// auf dem Boden liegt (Schatten unter den Figuren, deckt ab), x = 1 Lichthof um Funken, Seelen und Flammen (zur Kamera gedreht, zaehlt dazu),
// x = 2 Splitter (Asche, Funkenregen, Seelenstaub): kleines Viereck zur Kamera, deckt ab, y = Drehung.
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled;

varying flat float art;

void vertex() {
	art = INSTANCE_CUSTOM.x;
	if (art > 0.5) {
		if (art > 1.5) {
			float s = sin(INSTANCE_CUSTOM.y);
			float c = cos(INSTANCE_CUSTOM.y);
			VERTEX.xy = mat2(vec2(c, s), vec2(-s, c)) * VERTEX.xy;
		}
		float g = length(MODEL_MATRIX[0].xyz);
		MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * g, INV_VIEW_MATRIX[1] * g, INV_VIEW_MATRIX[2] * g, MODEL_MATRIX[3]);
	} else {
		VERTEX = vec3(VERTEX.x, 0.0, -VERTEX.y);
	}
}

// Gerechnet wird immer in Lichtwerten. OpenGL erwartet die Farbe am Ende aber in Bildschirmwerten und rechnet sie selbst zurueck:
// ohne diese Zeile waere dort alles fast schwarz.
vec3 ausgeben(vec3 licht, bool bildschirm) {
	return bildschirm ? pow(max(licht, vec3(0.0)), vec3(1.0 / 2.2)) : licht;
}

void fragment() {
	float d = clamp(1.0 - length(UV - vec2(0.5)) * 2.0, 0.0, 1.0);
	if (art > 1.5) {
		ALBEDO = ausgeben(pow(COLOR.rgb, vec3(2.2)), OUTPUT_IS_SRGB);
		ALPHA = 1.0;
	} else if (art > 0.5) {
		// OpenGL zaehlt den Schein erst in Bildschirmwerten dazu, das wirkt staerker: deshalb dort weniger
		ALBEDO = ausgeben(COLOR.rgb * d * d * COLOR.a, OUTPUT_IS_SRGB) * (OUTPUT_IS_SRGB ? 0.6 : 1.0);
		ALPHA = 0.0;
	} else {
		float deckung = smoothstep(0.0, 0.7, d) * COLOR.a;
		ALBEDO = ausgeben(COLOR.rgb, OUTPUT_IS_SRGB) * deckung;
		ALPHA = deckung;
	}
}
