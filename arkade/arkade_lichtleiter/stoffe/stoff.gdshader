shader_type spatial;
// Ein Stoff fuer alle Modelle: glatte Farben je Ecke, UV.x = leuchtet selbst (0 bis 1, je Stueck mal COLOR.a), UV.y = wie stark die Ecke im Wasser schwingt.
render_mode specular_disabled, diffuse_lambert, cull_back;

// so hell ist die Farbe auch ohne Licht (Spielfiguren bei Nacht)
uniform float grundlicht = 0.0;

void vertex() {
	vec3 ort = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	VERTEX.x += sin(TIME * 1.1 + ort.x * 0.7 + ort.z + VERTEX.y * 1.1) * UV.y * 0.22;
	// OpenGL rechnet hier direkt in den Bildschirmfarben, Vulkan nicht: sonst saehe jedes Geraet andere Farben
	if (!OUTPUT_IS_SRGB) {
		COLOR.rgb = pow(COLOR.rgb, vec3(2.2));
	}
}

void fragment() {
	ALBEDO = COLOR.rgb;
	EMISSION = COLOR.rgb * max(grundlicht, UV.x * COLOR.a);
	ROUGHNESS = 1.0;
}
