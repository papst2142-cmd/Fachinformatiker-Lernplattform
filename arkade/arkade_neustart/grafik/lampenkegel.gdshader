// Lichtkegel unter einer Lampe mit etwas Staub darin (Station.Lichtkegel); rechts der Lichtgrenze (strom_x) ist die Lampe noch aus.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled;
uniform float strom_x = 0.0;
varying vec3 ort_w;
varying flat float an;
float zufall(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
void vertex() {
	ort_w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	an = 1.0 - smoothstep(strom_x - 1.5, strom_x, MODEL_MATRIX[3].x);
}
void fragment() {
	float weit = mix(0.2, 0.95, UV.y);
	float kegel = 1.0 - smoothstep(weit * 0.25, weit, abs(UV.x * 2.0 - 1.0));
	vec2 g = ort_w.xy * 2.2 + vec2(sin(TIME * 0.3) * 0.3, -TIME * 0.12);
	vec2 z = floor(g), f = fract(g) - 0.5;
	float staub = step(0.72, zufall(z)) * smoothstep(0.075, 0.02, length(f - (vec2(zufall(z + 3.0), zufall(z + 7.0)) - 0.5) * 0.7));
	ALBEDO = vec3(0.75, 0.88, 1.0);
	ALPHA = kegel * an * (mix(0.30, 0.03, pow(UV.y, 0.7)) + staub * 0.5 * (1.0 - UV.y * 0.6));
}
