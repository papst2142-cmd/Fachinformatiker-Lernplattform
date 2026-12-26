shader_type spatial;
// Tinte der Krake (Weisung ARK-34 Punkt 1): weiche, teils durchscheinende Wolke mit ausfransendem Rand statt fester Brocken.
// Jedes Stueck ist ein flaches Viereck; COLOR = Farbe und Dichte, INSTANCE_CUSTOM.x = eigene Form (Saat), INSTANCE_CUSTOM.y = Zeit (aus der Meereswelt,
// damit Aufnahmen gleich bleiben). Rauschen nur aus zwei Stufen Wertrauschen: wenig Rechnung je Bildpunkt, auch fuer das Mindestgeraet.
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

varying flat vec2 form;

void vertex() {
	form = INSTANCE_CUSTOM.xy;
}

float zufall(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float rauschen(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(zufall(i), zufall(i + vec2(1.0, 0.0)), u.x), mix(zufall(i + vec2(0.0, 1.0)), zufall(i + vec2(1.0, 1.0)), u.x), u.y);
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	vec2 q = UV * 3.0 + vec2(form.x * 7.3, form.x * 3.1) + vec2(form.y * 0.11, -form.y * 0.07);
	float n = rauschen(q) * 0.65 + rauschen(q * 2.3 + 5.0) * 0.35;
	// runde Wolke, deren Rand vom Rauschen ausgefranst wird
	float weit = length(p) + (n - 0.5) * 0.55;
	float dicht = 1.0 - smoothstep(0.3, 0.98, weit);
	ALBEDO = COLOR.rgb * (0.7 + 0.6 * n);
	ALPHA = sqrt(dicht) * dicht * (0.7 + 0.3 * n) * COLOR.a;
}
