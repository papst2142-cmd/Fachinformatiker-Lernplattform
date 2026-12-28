// Schleicher: durchsichtig, erst mit Wachposten deutlich zu sehen (lage.w)
shader_type spatial;
render_mode cull_disabled, depth_draw_never, blend_mix;
#include "wesen.gdshaderinc"
void fragment() {
	float rand = pow(1.0 - abs(dot(NORMAL, VIEW)), 2.0);
	ALBEDO = haut(COLOR.rgb);
	ALPHA = clamp(COLOR.a + rand * UV2.y, 0.0, 1.0) * lage.w;
	EMISSION = COLOR.rgb * (UV2.x + rand * UV2.y * 3.0) * 0.4 + vec3(lage.z * 0.08);
	ROUGHNESS = 0.4;
}
