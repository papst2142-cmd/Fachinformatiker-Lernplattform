shader_type spatial;
// Weicher Lichtfleck (Signal, Funken, Stromfeld, Knall): Farbe und Staerke je Stueck, wird nur dazugezaehlt.
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

void fragment() {
	float weit = length(UV - vec2(0.5)) * 2.0;
	float kern = clamp(1.0 - weit, 0.0, 1.0);
	ALBEDO = COLOR.rgb;
	ALPHA = (kern * kern * 0.75 + smoothstep(0.75, 1.0, kern) * 0.8) * COLOR.a;
}
