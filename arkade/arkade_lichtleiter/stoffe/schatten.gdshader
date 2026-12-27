shader_type spatial;
// Weicher Schatten am Grund (Weisung ARK-88): zeigt, wo gleich etwas aufschlaegt. In der Mitte dunkel, zum Rand hin ganz durchsichtig.
// COLOR.a = wie dunkel (0 bis 1). Er ist ein flaches Viereck knapp ueber Sand und Kabel; damit Huegel und Kabel ihn nicht anschneiden, rechnet er
// seine Tiefe etwas naeher zur Kamera. Der Ort im Bild bleibt derselbe.
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

const float NAEHER = 0.7;

void vertex() {
	vec4 sicht = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	sicht.xyz *= 1.0 - NAEHER / length(sicht.xyz);
	POSITION = PROJECTION_MATRIX * sicht;
}

void fragment() {
	float weit = length(UV * 2.0 - 1.0);
	float dicht = 1.0 - smoothstep(0.0, 1.0, weit);
	ALBEDO = vec3(0.01, 0.03, 0.05);
	ALPHA = dicht * 0.8 * COLOR.a;
}
