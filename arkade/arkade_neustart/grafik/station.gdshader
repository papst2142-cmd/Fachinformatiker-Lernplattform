// Die ganze feste Station mit einem Material: UV2.x = Schicht der Texturen (-1 glatte Farbe, -2 Leuchtkante), COLOR = Toenung.
// Hell bis zur Lichtgrenze (strom_x), dahinter dunkel; an der Grenze laeuft ein tuerkiser Schein mit.
shader_type spatial;
uniform sampler2DArray farbe : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2DArray normale : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2DArray orm : repeat_enable, filter_linear_mipmap;
uniform float strom_x = 0.0;
uniform float dunkel = 0.1;
varying float wx;
varying flat float schicht;
void vertex() {
	wx = VERTEX.x;
	schicht = UV2.x;
}
void fragment() {
	float licht = 1.0 - smoothstep(strom_x - 1.5, strom_x, wx);
	vec3 ton = COLOR.rgb * COLOR.rgb;
	if (schicht < -1.5) {
		ALBEDO = vec3(0.0);
		EMISSION = vec3(0.03, 0.66, 0.58) * mix(0.32, 1.25, licht);
	} else {
		ALBEDO = ton * mix(dunkel, 1.0, licht);
		ROUGHNESS = 0.7;
		// auch der Glanz geht aus, sonst wirkt Metall ohne Strom hell
		SPECULAR = 0.5 * licht;
		if (schicht > -0.5) {
			vec3 ort = vec3(UV, schicht);
			vec3 o = texture(orm, ort).rgb;
			ALBEDO *= texture(farbe, ort).rgb;
			ROUGHNESS = max(o.g, 0.35);
			METALLIC = o.b * 0.5 * licht;
			NORMAL_MAP = texture(normale, ort).rgb;
		}
		EMISSION = vec3(0.05, 0.6, 0.55) * exp(-abs(wx - strom_x) * 1.5);
	}
}
