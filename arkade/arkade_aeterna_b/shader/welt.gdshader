// Feste Teile (Felsen, Baeume, Tuerme, Obelisk, Echsen): Farbe aus der Ecke,
// UV2.x = Leuchten, UV2.y = Glanz (Kristalle).
shader_type spatial;
render_mode cull_disabled;
void fragment() {
	ALBEDO = COLOR.rgb;
	EMISSION = COLOR.rgb * UV2.x * 0.4;
	ROUGHNESS = mix(0.88, 0.18, UV2.y);
	SPECULAR = mix(0.35, 0.8, UV2.y);
	if (!FRONT_FACING) { NORMAL = -NORMAL; }
}
