// Schuesse, Blitze und Schatten als flache Quadrate: COLOR = Farbe, INSTANCE_CUSTOM.x = Form (0 Kugel mit Ring, 1 Strich, 2 Stern, 3 Schatten, 4 Ring).
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
varying flat float form;
void vertex() { form = INSTANCE_CUSTOM.x; }
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p), a;
	vec3 c = pow(COLOR.rgb, vec3(2.2));
	if (form < 0.5) {
		float kern = smoothstep(0.52, 0.42, r);
		float ring = smoothstep(0.1, 0.05, abs(r - 0.85));
		c = mix(c, vec3(1.0, 0.8, 0.35), smoothstep(0.32, 0.1, r));
		a = max(kern, ring);
	} else if (form < 1.5) {
		float d = length(vec2(max(abs(p.x) - 0.7, 0.0) * 3.0, p.y));
		c = mix(c, vec3(0.85, 1.0, 0.98), smoothstep(0.45, 0.2, d));
		a = max(smoothstep(0.45, 0.35, d), 0.4 * smoothstep(1.0, 0.4, d));
	} else if (form < 2.5) {
		float zack = mix(0.45, 1.0, abs(fract(atan(p.y, p.x) / 6.2832 * 8.0) * 2.0 - 1.0));
		c = mix(c, vec3(1.0), smoothstep(0.6, 0.3, r / zack));
		a = smoothstep(1.0, 0.92, r / zack);
	} else if (form > 3.5) {
		a = smoothstep(0.12, 0.04, abs(r - 0.88));
	} else {
		a = 0.55 * smoothstep(1.0, 0.2, r);
	}
	ALBEDO = c;
	ALPHA = a * COLOR.a;
}
