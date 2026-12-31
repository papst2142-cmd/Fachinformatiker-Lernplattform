// Feuertor der Brandmauer: Flammen in der Farbe des Tors; „da“ faellt auf 0, wenn der Schild dieselbe Farbe hat.
shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never;
uniform vec3 farbe : source_color = vec3(1.0, 0.35, 0.2);
uniform float da = 1.0;
uniform float zeit = 0.0;
float wurf(vec2 i) {
	return fract(sin(dot(i, vec2(127.1, 311.7))) * 43758.5);
}
float rau(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(wurf(i), wurf(i + vec2(1.0, 0.0)), f.x), mix(wurf(i + vec2(0.0, 1.0)), wurf(i + vec2(1.0, 1.0)), f.x), f.y);
}
void fragment() {
	vec2 p = vec2(UV.x * 4.0, UV.y * 9.0 + zeit * 3.0);
	float v = rau(p) * 0.6 + rau(p * 2.3) * 0.4;
	float rand = 1.0 - pow(abs(UV.x * 2.0 - 1.0), 3.0);
	float f = smoothstep(0.2, 0.7, v + 0.25 * UV.y) * rand;
	ALBEDO = mix(farbe * 0.35, mix(farbe, vec3(1.0), 0.18), f * f);
	ALPHA = clamp(0.6 * smoothstep(0.0, 0.5, rand) + 0.4 * f, 0.0, 1.0) * mix(0.12, 1.0, da);
}
