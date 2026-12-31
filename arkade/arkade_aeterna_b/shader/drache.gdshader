// Der Kommandant: wie welt.gdshader, UV = (Leuchten, Glanz). Die Flughaut ist nur eine Flaeche und hat darum zwei Seiten.
shader_type spatial;
render_mode cull_disabled;
void fragment() {
	ALBEDO = COLOR.rgb;
	EMISSION = COLOR.rgb * UV.x * 0.4;
	ROUGHNESS = mix(0.88, 0.18, UV.y);
	SPECULAR = mix(0.35, 0.8, UV.y);
}
