shader_type spatial;
// Weicher Lichtfleck (Signal, Funken, Stromfeld, Knall): Farbe und Staerke je Stueck, wird nur dazugezaehlt.
// INSTANCE_CUSTOM.x = 1: Lichtkegel des Scheinwerfers, Spitze bei UV.x = 0. INSTANCE_CUSTOM.y = 1: Schein ohne hellen Kern.
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

varying flat vec2 form;

void vertex() {
	form = INSTANCE_CUSTOM.xy;
}

void fragment() {
	float weit = length(UV - vec2(0.5)) * 2.0;
	float kern = clamp(1.0 - weit, 0.0, 1.0);
	ALBEDO = COLOR.rgb;
	float fleck = kern * kern * 0.75 + smoothstep(0.75, 1.0, kern) * 0.8 * (1.0 - form.y);
	float rand = abs(UV.y - 0.5) * 2.0 / mix(0.07, 1.0, UV.x);
	float strahl = smoothstep(1.0, 0.25, rand) * pow(1.0 - UV.x, 1.4);
	ALPHA = mix(fleck, strahl, form.x) * COLOR.a;
}
