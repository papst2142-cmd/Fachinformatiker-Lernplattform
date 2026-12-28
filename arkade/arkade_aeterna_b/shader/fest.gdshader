// Alle festen Geschosse und Bruchstuecke in einem Netz: UV.x der Ecke = Nummer der Form, INSTANCE_CUSTOM.x = gewuenschte Form.
// Die Ecken der anderen Formen fallen auf einen Punkt zusammen; so bleibt es ein Zeichenaufruf.
shader_type spatial;
render_mode cull_disabled;
varying flat vec2 stoff;   // x = Leuchten, y = Glanz
void vertex() {
	if (abs(UV.x - INSTANCE_CUSTOM.x) > 0.5) { VERTEX = vec3(0.0); }
	stoff = INSTANCE_CUSTOM.yz;
}
void fragment() {
	ALBEDO = COLOR.rgb;
	EMISSION = COLOR.rgb * stoff.x;
	ROUGHNESS = mix(0.88, 0.18, stoff.y);
	SPECULAR = mix(0.35, 0.8, stoff.y);
}
