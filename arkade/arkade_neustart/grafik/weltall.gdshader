// Sterne und ein Planet hinter den Fenstern (eine Flaeche, wandert langsam mit der Kamera).
shader_type spatial;
render_mode unshaded, fog_disabled;
uniform float weg = 0.0;
float zufall(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
void fragment() {
	vec2 p = (UV - 0.5) * vec2(160.0, 80.0) + vec2(weg, 0.0);
	vec3 c = mix(vec3(0.004, 0.008, 0.03), vec3(0.012, 0.02, 0.07), UV.y);
	vec2 z = floor(p * 1.3), f = fract(p * 1.3);
	float w = zufall(z);
	vec2 s = vec2(zufall(z + 3.7), zufall(z + 9.1)) * 0.7 + 0.15;
	c += step(0.86, w) * smoothstep(0.09, 0.02, distance(f, s)) * (0.35 + 0.65 * zufall(z + 5.0)) * vec3(0.85, 0.92, 1.0);
	vec2 q = (UV - vec2(0.62, 0.44)) * vec2(160.0, 80.0) + vec2(mod(weg * 0.35, 90.0) - 45.0, 0.0);
	float r = length(q) / 11.0;
	if (r < 1.0) {
		float h = clamp(dot(normalize(vec3(q / 11.0 * vec2(1.0, -1.0), sqrt(1.0 - r * r))), normalize(vec3(-0.6, 0.5, 0.45))), 0.0, 1.0);
		float b = 0.5 + 0.5 * sin(q.y * 1.7 + sin(q.x * 0.35) * 1.2);
		c = mix(vec3(0.10, 0.22, 0.40), vec3(0.32, 0.46, 0.58), b) * h + vec3(0.02, 0.09, 0.16) * smoothstep(0.75, 1.0, r) * (0.3 + h);
	}
	ALBEDO = c * vec3(0.55, 0.5, 0.42);
}
