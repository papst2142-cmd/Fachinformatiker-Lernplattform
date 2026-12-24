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

void fragment() {
	ALBEDO = texture(bilder, vec3(UV, stoff.x)).rgb * COLOR.rgb * farbe;
	ROUGHNESS = stoff.y;
	METALLIC = 0.0;
	SPECULAR = 0.5;
}
