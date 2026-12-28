// Halb durchsichtige Teile (getarnte Echse, Feuerstrahl, Geisterkristalle):
// COLOR.a = Grunddeckung, UV2.x = Leuchten, UV2.y = Randlicht.
shader_type spatial;
render_mode cull_disabled, depth_draw_never, blend_mix;
void fragment() {
	float rand = pow(1.0 - abs(dot(NORMAL, VIEW)), 2.0);
	ALBEDO = COLOR.rgb;
	ALPHA = clamp(COLOR.a + rand * UV2.y, 0.0, 1.0);
	EMISSION = COLOR.rgb * (UV2.x + rand * UV2.y * 3.0) * 0.4;
	ROUGHNESS = 0.4;
}
