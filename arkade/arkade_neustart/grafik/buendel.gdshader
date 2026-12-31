// Zusammengelegte Flaechen eines Koerpers (Buendel.cs), sonst wie Godots Standardstoff: CUSTOM0 = Farbe (linear) und Nummer des Farbbilds,
// CUSTOM1 = Nummern der Bilder fuer Normalen sowie Rauheit und Metall (unter 0: keins), UV2 = Rauheit und Metall.
shader_type spatial;
render_mode cull_disabled;
uniform sampler2DArray farbe : source_color, repeat_enable, filter_linear_mipmap;
uniform sampler2DArray normale : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2DArray orm : repeat_enable, filter_linear_mipmap;
varying vec3 ton;
varying flat vec3 nummer;
void vertex() {
	ton = CUSTOM0.rgb * COLOR.rgb;
	nummer = vec3(CUSTOM0.a, CUSTOM1.xy);
}
void fragment() {
	// alle Bilder ausserhalb der Abfragen lesen: innerhalb faende die Grafikkarte die Verkleinerungsstufe nicht
	vec3 f = texture(farbe, vec3(UV, max(nummer.x, 0.0))).rgb;
	vec3 n = texture(normale, vec3(UV, max(nummer.y, 0.0))).rgb;
	vec3 o = texture(orm, vec3(UV, max(nummer.z, 0.0))).rgb;
	ALBEDO = (nummer.x < 0.0 ? vec3(1.0) : f) * ton;
	ROUGHNESS = (nummer.z < 0.0 ? 1.0 : o.g) * UV2.x;
	METALLIC = (nummer.z < 0.0 ? 1.0 : o.b) * UV2.y;
	NORMAL_MAP = nummer.y < 0.0 ? vec3(0.5, 0.5, 1.0) : n;
}
