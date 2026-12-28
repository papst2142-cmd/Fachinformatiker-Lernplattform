// Gelaende der Missionskarte: gemaltes Bild von oben (insel.png aus weltkarte.gd), dazu Laub oder Fels aus stoffe.png je nach A.
shader_type spatial;
uniform sampler2D bild : source_color, filter_linear_mipmap;
uniform sampler2D stoffe : filter_linear_mipmap, repeat_enable;
uniform vec4 bereich = vec4(-40.0, -27.0, 80.0, 54.0);
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	vec4 b = texture(bild, (wp.xz - bereich.xy) / bereich.zw);
	vec4 s = texture(stoffe, (wp.xz + vec2(0.0, wp.y * 0.7)) * 0.16);
	float h = mix(s.b, s.r, b.a);
	ALBEDO = b.rgb * (1.0 + (h - 0.5) * 1.35);
	ROUGHNESS = 0.9;
	SPECULAR = 0.3;
}
