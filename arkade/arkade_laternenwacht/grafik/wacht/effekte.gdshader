shader_type spatial;
// Alles Fluechtige in einem Zeichenaufruf. Angabe je Stueck: x = Art, y bis w je nach Art.
//  0 weicher Schatten am Boden   1 Lichthof zur Kamera   2 Splitter (y = Drehung)
//  3 Ring oder Bogen in der Ebene des Stuecks (y = innerer Rand 0 bis 1, z = Anfangswinkel, w = Laenge in Umdrehungen; unter 1 laeuft er weich aus)
//  4 Seelenflamme zur Kamera (y = Zeit)   5 Flamme zur Kamera (y = Zeit)
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

varying flat vec4 angabe;

void vertex() {
	angabe = INSTANCE_CUSTOM;
	bool boden = angabe.x < 0.5 || (angabe.x > 2.5 && angabe.x < 3.5);
	if (boden) {
		VERTEX = vec3(VERTEX.x, 0.0, -VERTEX.y);
	} else {
		if (angabe.x > 1.5 && angabe.x < 2.5) {
			float s = sin(angabe.y);
			float c = cos(angabe.y);
			VERTEX.xy = mat2(vec2(c, s), vec2(-s, c)) * VERTEX.xy;
		}
		float g = length(MODEL_MATRIX[0].xyz);
		// so weit zur Kamera geholt und verkleinert, dass es gleich aussieht, aber nicht am Boden abgeschnitten wird
		vec3 o = (VIEW_MATRIX * MODEL_MATRIX[3]).xyz;
		float k = 1.0 - 0.5 * g / length(o);
		MODELVIEW_MATRIX = mat4(vec4(g * k, 0.0, 0.0, 0.0), vec4(0.0, g * k, 0.0, 0.0), vec4(0.0, 0.0, g * k, 0.0), vec4(o * k, 1.0));
	}
}

float tropfen(vec2 p, float breit) {
	// p.y 0 unten bis 1 oben
	float w = breit * sqrt(max(0.0, p.y)) * pow(max(0.0, 1.0 - p.y), 0.85) * 2.1;
	return 1.0 - smoothstep(w * 0.45, w + 0.001, abs(p.x));
}

void fragment() {
	vec2 p = UV - vec2(0.5);
	float d = clamp(1.0 - length(p) * 2.0, 0.0, 1.0);
	vec3 f = COLOR.rgb;
	float art = angabe.x;
	if (art < 0.5) {
		float a = smoothstep(0.0, 0.7, d) * COLOR.a;
		ALBEDO = f * a;
		ALPHA = a;
	} else if (art < 1.5) {
		ALBEDO = f * d * d * COLOR.a;
		ALPHA = 0.0;
	} else if (art < 2.5) {
		ALBEDO = f;
		ALPHA = 1.0;
	} else if (art < 3.5) {
		float r = length(p) * 2.0;
		float weich = fwidth(r) * 1.5;
		float a = smoothstep(angabe.y - weich, angabe.y + weich, r) * (1.0 - smoothstep(1.0 - weich, 1.0, r));
		if (angabe.w < 0.999) {
			float w = fract((atan(p.x, -p.y) - angabe.z) / TAU);
			a *= step(w, angabe.w) * pow(w / angabe.w, 1.6) * mix(1.0, smoothstep(angabe.y, 1.0, r), 0.7);
		}
		ALBEDO = f * a * COLOR.a;
		ALPHA = a * COLOR.a * 0.25;
	} else {
		vec2 q = vec2(p.x * 2.0, 1.0 - UV.y);
		float t = angabe.y;
		q.x += sin(q.y * 7.0 - t * 9.0) * 0.12 * q.y;
		float aussen = tropfen(q, art < 4.5 ? 0.42 : 0.6);
		float innen = tropfen(vec2(q.x * 1.9, q.y * 1.55), art < 4.5 ? 0.42 : 0.6);
		vec3 c = f * aussen + (vec3(1.0) - f * 0.25) * innen * (art < 4.5 ? 0.9 : 0.8);
		ALBEDO = c * COLOR.a;
		ALPHA = aussen * 0.35 * COLOR.a;
	}
}
