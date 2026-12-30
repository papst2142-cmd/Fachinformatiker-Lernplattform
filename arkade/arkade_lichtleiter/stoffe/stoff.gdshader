shader_type spatial;
// Ein Stoff fuer alle Modelle: glatte Farben je Ecke, UV.x = leuchtet selbst (0 bis 1, je Stueck mal COLOR.a), UV.y = wie stark die Ecke im Wasser schwingt.
render_mode specular_disabled, diffuse_lambert, shadows_disabled, cull_back;

// so hell ist die Farbe auch ohne Licht (Spielfiguren bei Nacht)
uniform float grundlicht = 0.0;

// nur beim Greifarm gesetzt (seine Laenge in Metern, 0 = kein Arm): der Arm wird auf seine Laenge gestreckt, aber nur der Oberarm (Netz y 0 bis -0,45)
// waechst mit; Unterarm, Klaue und was daran sitzt (Magnet, Spule, Duese) behalten ihre Groesse wie beim Arm in Ruhe (Laenge 0,8584)
uniform float arm_laenge = 0.0;

// mehrere Modelle in einem Netz (Schar.Gemeinsam): jedes Stueck zeigt nur das Modell, dessen Nummer es traegt
uniform bool gemeinsam = false;

void vertex() {
	if (arm_laenge > 0.0) {
		float kopf = min(1.0, 0.8584 / arm_laenge);
		float schaft = (1.0 - 0.55 * kopf) / 0.45;
		float s = VERTEX.y >= -0.45 ? schaft : kopf;
		VERTEX.y = VERTEX.y >= -0.45 ? VERTEX.y * schaft : (-0.45 * schaft) + ((VERTEX.y + 0.45) * kopf);
		NORMAL = normalize(vec3(NORMAL.x, NORMAL.y / s, NORMAL.z));
	}
	vec3 ort = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	VERTEX.x += sin(TIME * 1.1 + ort.x * 0.7 + ort.z + VERTEX.y * 1.1) * UV.y * 0.22;
	if (gemeinsam && UV2.x != INSTANCE_CUSTOM.x) {
		VERTEX = vec3(0.0);
	}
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
