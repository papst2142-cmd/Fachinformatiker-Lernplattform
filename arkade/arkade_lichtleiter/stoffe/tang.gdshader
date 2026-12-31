shader_type spatial;
// Tang: Farben wie stoff.gdshader, dazu neigt sich der ganze Halm um den Fuss. Der Fuss bleibt fest, Blaetter bleiben am Stiel.
// INSTANCE_CUSTOM.x = Winkel der Spitze (positiv nach rechts).
render_mode specular_disabled, diffuse_lambert, shadows_disabled, cull_disabled;

void vertex() {
	vec3 ort = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	float winkel = INSTANCE_CUSTOM.x + sin(TIME * 1.1 + ort.x * 2.7 + ort.z * 3.0) * 0.13;
	// Der Halm folgt der Sehne des Bogens (ARK-68: Stiel ohne Zwischenstufen, 36 Dreiecke weniger je Halm). Alles am Halm wird gleich
	// abgebildet: Stiel und Blaetter bleiben beieinander, der Halm neigt sich als Ganzes und ist so lang wie der Bogen.
	float h = max(VERTEX.y, 0.0);
	float w = winkel * 0.5;
	VERTEX.xy = vec2(sin(w) * h, cos(w) * h) + VERTEX.x * vec2(cos(w), -sin(w));
	NORMAL.xy = mat2(vec2(cos(w), -sin(w)), vec2(sin(w), cos(w))) * NORMAL.xy;
	if (!OUTPUT_IS_SRGB) {
		COLOR.rgb = pow(COLOR.rgb, vec3(2.2));
	}
}

void fragment() {
	ALBEDO = COLOR.rgb;
	ROUGHNESS = 1.0;
}
