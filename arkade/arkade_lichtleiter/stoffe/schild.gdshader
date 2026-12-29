shader_type spatial;
// Hinweisschild im Hintergrund: die Tafel bleibt klar zu lesen, nur Rahmen und Pfosten verblassen im Wasser wie alles andere dort hinten.
render_mode unshaded, cull_disabled, fog_disabled, shadows_disabled;

uniform sampler2D bild : source_color, filter_linear_mipmap_anisotropic;
uniform vec3 pfosten : source_color;

void fragment() {
	// COLOR.r: 1 = Tafel, 0 = Rahmen und Pfosten
	ALBEDO = mix(pfosten, texture(bild, UV).rgb, COLOR.r);
}
