shader_type spatial;
render_mode cull_disabled, depth_draw_always, blend_mix;
uniform vec3 farbe : source_color = vec3(0.10, 0.45, 0.55);
uniform vec3 tief : source_color = vec3(0.03, 0.18, 0.28);
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	float w = sin(wp.x * 2.3 + wp.z * 1.1) * 0.5 + sin(wp.x * -1.3 + wp.z * 3.1) * 0.5;
	NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(0.06 * w, 0.0, 0.06 * cos(wp.z * 2.0 + wp.x), 0.0)).xyz);
	float rand = pow(1.0 - abs(dot(NORMAL, VIEW)), 3.0);
	ALBEDO = mix(tief, farbe, 0.5 + 0.3 * w);
	ALPHA = 0.78 + 0.2 * rand;
	ROUGHNESS = 0.05;
	SPECULAR = 0.9;
	EMISSION = farbe * 0.12;
}
