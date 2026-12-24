shader_type spatial;
// Weicher Fleck auf dem Boden: Schatten unter den Figuren.
render_mode unshaded, blend_mix, depth_draw_never, shadows_disabled;

void fragment() {
	float d = clamp(1.0 - length(UV - vec2(0.5)) * 2.0, 0.0, 1.0);
	ALBEDO = COLOR.rgb;
	ALPHA = smoothstep(0.0, 0.7, d) * COLOR.a;
}
