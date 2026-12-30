// Sonnensturm: eine Bahn aus Licht, so breit, wie sie trifft; unter jedem Dach ist sie ausgeschnitten (dort ist man sicher).
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never;
// je Dach: linker Rand, rechter Rand, Hoehe
uniform vec3 dach[24];
uniform int daecher = 0;
uniform float zeit = 0.0;
varying vec2 ort;
void vertex() {
	ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xy;
}
void fragment() {
	float da = 1.0;
	for (int i = 0; i < daecher; i++) {
		vec3 d = dach[i];
		da *= 1.0 - step(ort.y, d.z) * smoothstep(d.x - 0.1, d.x + 0.1, ort.x) * smoothstep(d.y + 0.1, d.y - 0.1, ort.x);
	}
	float q = 1.0 - abs(UV.x * 2.0 - 1.0);
	// schraege Streifen wie Strahlen von rechts oben
	float s = ort.x + ort.y * 0.36;
	float streifen = 0.72 + 0.18 * sin(s * 5.3 + zeit * 2.0) + 0.14 * sin(s * 13.0 - zeit * 5.0);
	ALBEDO = mix(vec3(1.0, 0.3, 0.04), vec3(1.0, 0.5, 0.14), q * streifen);
	ALPHA = smoothstep(0.0, 0.12, q) * streifen * da * 0.5;
}
