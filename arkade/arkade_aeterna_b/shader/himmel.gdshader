// Himmel wie ProceduralSkyMaterial (gleiche Farbverlaeufe, gleiches Licht von oben), davor das gemalte Bild der Ferne:
// Berge, Huegel und Wolken ohne ein Dreieck und ohne Zeichenaufruf. Das Bild ist 120 Grad breit und reicht von 33 Grad ueber bis 12 Grad unter den Horizont.
shader_type sky;
render_mode use_debanding;
uniform vec3 oben : source_color;
uniform vec3 horizont : source_color;
uniform vec3 unten : source_color;
uniform sampler2D ferne : source_color, filter_linear, repeat_enable, hint_default_transparent;
uniform float dreh = 0.0;
uniform float sonne_weit = 0.349;   // Hof der Sonne, 20 Grad
void sky() {
	float w = acos(clamp(EYEDIR.y, -1.0, 1.0));
	float c = 1.0 - w / (PI * 0.5);
	vec3 h = mix(horizont, oben, clamp(1.0 - pow(max(1.0 - c, 0.0), 4.0), 0.0, 1.0));
	if (LIGHT0_ENABLED) {
		float s = acos(clamp(dot(LIGHT0_DIRECTION, EYEDIR), -1.0, 1.0));
		if (s < LIGHT0_SIZE) { h = LIGHT0_COLOR * LIGHT0_ENERGY; }
		else if (s < sonne_weit) {
			float c2 = (s - LIGHT0_SIZE) / (sonne_weit - LIGHT0_SIZE);
			h = mix(LIGHT0_COLOR * LIGHT0_ENERGY, h, clamp(1.0 - pow(1.0 - c2, 4.0), 0.0, 1.0));
		}
	}
	vec3 b = mix(horizont, unten, clamp(1.0 - pow(1.0 + min(c, 0.0), 30.0), 0.0, 1.0));
	COLOR = mix(b, h, step(0.0, EYEDIR.y));
	// Das Licht der Umgebung kommt weiter nur aus dem Verlauf, darum bleiben alle Farben im Spiel, wie sie waren
	if (!AT_CUBEMAP_PASS) {
		float v = (33.0 - degrees(c * PI * 0.5)) / 45.0;
		if (v > 0.0 && v < 1.0) {
			vec4 f = textureLod(ferne, vec2(atan(EYEDIR.x, -EYEDIR.z) * 1.5 / PI + dreh, v), 0.0);
			COLOR = mix(COLOR, f.rgb, f.a);
		}
	}
}
