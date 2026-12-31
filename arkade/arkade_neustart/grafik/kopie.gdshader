// Rote Sicherungskopie der Figur: leuchtet, am Rand heller, mit waagerechten Streifen wie ein altes Bild.
shader_type spatial;
render_mode unshaded, blend_add, cull_back;
varying vec3 ort;
void vertex() {
	ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
void fragment() {
	float r = pow(1.0 - abs(dot(NORMAL, VIEW)), 1.5);
	float zeile = 0.65 + 0.35 * step(0.5, fract(ort.y * 9.0));
	ALBEDO = mix(vec3(0.75, 0.02, 0.1), vec3(1.0, 0.2, 0.32), r) * zeile;
	ALPHA = 0.4 + 0.6 * r;
}
