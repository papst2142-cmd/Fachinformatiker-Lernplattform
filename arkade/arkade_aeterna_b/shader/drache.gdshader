// Der Kommandant: wie welt.gdshader, die Fluegel schlagen (aussen am weitesten). schlag = Hub der Fluegelspitze in Metern.
shader_type spatial;
render_mode cull_disabled;
uniform float schlag = 0.0;
void vertex() {
	float aussen = max(abs(VERTEX.x) - 0.45, 0.0) / 4.0;
	VERTEX.y += schlag * aussen * (0.55 + 0.45 * aussen);
	VERTEX.x *= 1.0 - 0.06 * abs(schlag) * aussen;
}
void fragment() {
	ALBEDO = COLOR.rgb;
	EMISSION = COLOR.rgb * UV2.x * 0.4;
	ROUGHNESS = mix(0.88, 0.18, UV2.y);
	SPECULAR = mix(0.35, 0.8, UV2.y);
	if (!FRONT_FACING) { NORMAL = -NORMAL; }
}
