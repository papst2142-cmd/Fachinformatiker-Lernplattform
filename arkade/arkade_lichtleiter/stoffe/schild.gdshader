shader_type spatial;
// Hinweisschild weit hinten: die Tafel bleibt klar zu lesen, nur die Masten verblassen im Wasser wie alles andere dort hinten.
render_mode unshaded, cull_disabled, fog_disabled, shadows_disabled;

uniform sampler2D bild : source_color, filter_linear_mipmap_anisotropic;
uniform vec3 mast : source_color;

void fragment() {
	// COLOR.r: 1 = Tafel, 0 = Mast
	ALBEDO = mix(mast, texture(bild, UV).rgb, COLOR.r);
}
