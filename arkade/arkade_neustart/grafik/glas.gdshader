// Durchsichtige Bloecke (eine Null traegt nicht): Eckenfarbe mit Deckkraft, leuchtet selbst.
shader_type spatial;
render_mode unshaded, blend_mix, cull_back, depth_draw_never;
varying vec4 f;
void vertex() {
	f = COLOR;
}
void fragment() {
	ALBEDO = pow(f.rgb, vec3(2.2));
	ALPHA = f.a;
}
