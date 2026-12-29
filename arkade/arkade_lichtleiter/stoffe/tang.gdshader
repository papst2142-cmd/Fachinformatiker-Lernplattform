shader_type spatial;
// Tang: Farben wie stoff.gdshader, dazu biegt sich der ganze Halm zu einem Bogen. Der Fuss bleibt fest, Blaetter bleiben am Stiel.
// INSTANCE_CUSTOM.x = Winkel der Spitze (positiv nach rechts).
render_mode specular_disabled, diffuse_lambert, cull_disabled;

const float HOEHE = 2.2;

void vertex() {
	vec3 ort = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	float anteil = max(VERTEX.y, 0.0) / HOEHE;
	float winkel = INSTANCE_CUSTOM.x + sin(TIME * 1.1 + ort.x * 2.7 + ort.z * 3.0) * 0.13;
	// gleichmaessiger Bogen: je hoeher die Ecke, desto weiter ist der Halm dort schon gedreht
	float w = winkel * anteil;
	float k = winkel / HOEHE;
	vec2 bogen = abs(k) < 0.001 ? vec2(0.0, VERTEX.y) : vec2(1.0 - cos(w), sin(w)) / k;
	VERTEX.xy = bogen + VERTEX.x * vec2(cos(w), -sin(w));
	NORMAL.xy = mat2(vec2(cos(w), -sin(w)), vec2(sin(w), cos(w))) * NORMAL.xy;
	if (!OUTPUT_IS_SRGB) {
		COLOR.rgb = pow(COLOR.rgb, vec3(2.2));
	}
}

void fragment() {
	ALBEDO = COLOR.rgb;
	ROUGHNESS = 1.0;
}
