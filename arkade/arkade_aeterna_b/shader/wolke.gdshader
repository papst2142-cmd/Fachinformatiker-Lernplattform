// Giftwolke und Rauch: weiche Kugeln, Mitte dichter als der Rand.
shader_type spatial;
render_mode cull_back, depth_draw_never, blend_mix, unshaded;
varying vec3 wp;
float h(vec3 p) { return fract(sin(dot(p, vec3(12.9898, 78.233, 37.719))) * 43758.5453); }
float rausch(vec3 p) {
	vec3 i = floor(p); vec3 f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(h(i), h(i + vec3(1,0,0)), f.x), mix(h(i + vec3(0,1,0)), h(i + vec3(1,1,0)), f.x), f.y),
		mix(mix(h(i + vec3(0,0,1)), h(i + vec3(1,0,1)), f.x), mix(h(i + vec3(0,1,1)), h(i + vec3(1,1,1)), f.x), f.y), f.z);
}
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	float mitte = pow(abs(dot(NORMAL, VIEW)), 1.6);
	float r = rausch(wp * 1.7) * 0.6 + rausch(wp * 4.1) * 0.4;
	ALBEDO = COLOR.rgb * (0.75 + 0.5 * r) * (1.0 + UV2.x);
	ALPHA = clamp(COLOR.a * mitte * (0.55 + 0.9 * r), 0.0, 1.0);
}
