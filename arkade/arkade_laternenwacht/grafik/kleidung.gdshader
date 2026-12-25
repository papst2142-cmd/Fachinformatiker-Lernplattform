shader_type spatial;
// Mehrere einfache Stoffe der App-Figur in einem Zeichenaufruf: die Bilder liegen als Stapel uebereinander, jede Ecke kennt ihre
// Ebene (UV2.x), ihre Rauheit (UV2.y) und ihre Stofffarbe in Lichtwerten (CUSTOM0). Rechnet sonst genau wie Godots Standardstoff.
render_mode blend_mix, depth_draw_opaque, cull_disabled, diffuse_burley, specular_schlick_ggx;

uniform sampler2DArray bilder : source_color, filter_linear_mipmap, repeat_enable;

varying flat vec2 stoff;
varying vec3 farbe;

void vertex() {
	stoff = UV2;
	farbe = CUSTOM0.rgb;
}

// OpenGL (Compatibility) nimmt alles, was ein Stoff ausgibt, als Bildschirmwerte und liefert Bilder mit source_color ungewandelt (ARK-63 2a,
// gemessen in Meldung AR-15). Gerechnet wird in Lichtwerten, am Ende ausgeben(): dann zeigen Vulkan und OpenGL dasselbe.
vec3 lichtwert(vec3 c, bool bildschirm) {
	return bildschirm ? mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), c)) : c;
}
vec3 ausgeben(vec3 c, bool bildschirm) {
	c = max(c, vec3(0.0));
	return bildschirm ? mix(c * 12.92, pow(c, vec3(1.0 / 2.4)) * 1.055 - 0.055, step(vec3(0.0031308), c)) : c;
}

void fragment() {
	ALBEDO = ausgeben(lichtwert(texture(bilder, vec3(UV, stoff.x)).rgb, OUTPUT_IS_SRGB) * COLOR.rgb * farbe, OUTPUT_IS_SRGB);
	ROUGHNESS = stoff.y;
	METALLIC = 0.0;
	SPECULAR = 0.5;
}
