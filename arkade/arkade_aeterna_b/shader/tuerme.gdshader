// Alle Tuerme und leeren Sockel einer Karte in einem Netz (Ecken in Weltmassen), Farben wie welt.gdshader.
// CUSTOM0 = Drehpunkt x/z, dreht mit (0/1), Nummer des Sockels: Schuetzen und Kanonenrohr drehen um winkel[Sockel].
shader_type spatial;
render_mode cull_disabled;
uniform float winkel[16];
void vertex() {
	float w = winkel[int(CUSTOM0.w + 0.5)] * CUSTOM0.z;
	mat2 dreh = mat2(vec2(cos(w), -sin(w)), vec2(sin(w), cos(w)));
	VERTEX.xz = dreh * (VERTEX.xz - CUSTOM0.xy) + CUSTOM0.xy;
	NORMAL.xz = dreh * NORMAL.xz;
}
void fragment() {
	ALBEDO = COLOR.rgb;
	EMISSION = COLOR.rgb * UV2.x * 0.4;
	ROUGHNESS = mix(0.88, 0.18, UV2.y);
	SPECULAR = mix(0.35, 0.8, UV2.y);
	if (!FRONT_FACING) { NORMAL = -NORMAL; }
}
