shader_type spatial;
// Mauern, Boden, Grabsteine: die Farbe steckt in den Ecken, je Stueck kommt eine eigene Toenung dazu (MultiMesh-Farbe).
render_mode specular_disabled;

void vertex() {
	COLOR.rgb = pow(COLOR.rgb, vec3(2.2));
}

void fragment() {
	ALBEDO = COLOR.rgb;
	ROUGHNESS = 1.0;
}
