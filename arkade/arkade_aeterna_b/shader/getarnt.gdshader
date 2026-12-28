// Schleicher: durchsichtig, erst mit Wachposten deutlich zu sehen (lage.w)
shader_type spatial;
render_mode cull_disabled, depth_draw_never, blend_mix;
#include "wesen.gdshaderinc"
#include "nebel.gdshaderinc"
void fragment() {
	float rand = pow(1.0 - abs(dot(NORMAL, VIEW)), 2.0);
	FOG = nebel_davor((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD);
	// mitten im Nebel zeigt der schon das Gift: dort behaelt das Wesen seine Farbe, sonst waere es gruen in gruen
	ALBEDO = haut(COLOR.rgb, lage.y * (1.0 - FOG.a / NEBEL_ANTEIL));
	ALPHA = clamp(COLOR.a + rand * UV2.y, 0.0, 1.0) * lage.w;
	EMISSION = COLOR.rgb * (UV2.x + rand * UV2.y * 3.0) * 0.4;
	ROUGHNESS = 0.4;
}
