// Meer der Missionskarte: Wellen aus wellen.png, an der Kueste (kueste.png) hell und mit Schaum.
shader_type spatial;
uniform sampler2D wellen : filter_linear_mipmap, repeat_enable;
uniform sampler2D kueste : filter_linear, repeat_disable;
uniform vec4 bereich = vec4(-52.0, -39.0, 104.0, 78.0);
uniform vec3 tief : source_color = vec3(0.04, 0.24, 0.52);
uniform vec3 flach : source_color = vec3(0.13, 0.6, 0.7);
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	vec3 a = texture(wellen, wp.xz * 0.045 + vec2(TIME * 0.006, TIME * 0.004)).rgb;
	vec3 b = texture(wellen, wp.zx * 0.075 - vec2(TIME * 0.007, 0.0)).rgb;
	vec2 n = a.xy + b.yx - 1.0;
	vec2 u = (wp.xz - bereich.xy) / bereich.zw;
	float k = texture(kueste, u).r * step(abs(u.x - 0.5), 0.5) * step(abs(u.y - 0.5), 0.5);
	NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(n.x * 0.25, 0.0, n.y * 0.25, 0.0)).xyz);
	float schaum = smoothstep(0.92, 1.08, k + (a.z + b.z) * 0.12) * 0.75 + a.z * b.z * 0.25 * smoothstep(0.1, 0.7, k);
	ALBEDO = mix(mix(tief, flach, k * k * 0.9 + n.x * 0.12), vec3(0.92, 0.98, 1.0), schaum);
	ROUGHNESS = 0.45;
	SPECULAR = 0.5;
}
