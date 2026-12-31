shader_type spatial;
// Alles Fluechtige in einem Zeichenaufruf. Angabe je Stueck: x = Art, y bis w je nach Art.
//  0 weicher Schatten am Boden   1 Lichthof zur Kamera   2 Splitter (y = Drehung)
//  3 Ring oder Bogen in der Ebene des Stuecks (y = innerer Rand 0 bis 1, z = Anfangswinkel, w = Laenge in Umdrehungen; unter 1 laeuft er weich aus)
//  4 Seelenflamme zur Kamera (y = Zeit)   5 Flamme zur Kamera (y = Zeit)
//  6 Warnung eines Bosses am Boden: Scheibe mit hellem Rand (y = innerer Rand 0 bis 1, z = Richtung der Luecke im Bogenmass, w = halbe Luecke, 0 = keine;
//    die Farbe a ist die Fuellung, der Rand bleibt hell)
//  7 Warnung als Streifen am Boden (Laenge und Breite stehen in der Lage des Stuecks; Farbe a = Fuellung)
//  8 Blitz zur Kamera, von unten bis oben durch das ganze Stueck (y = Zeit)
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

varying flat vec4 angabe;

void vertex() {
	angabe = INSTANCE_CUSTOM;
	bool boden = angabe.x < 0.5 || (angabe.x > 2.5 && angabe.x < 3.5) || (angabe.x > 5.5 && angabe.x < 7.5);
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

// OpenGL (Compatibility) nimmt alles, was ein Stoff ausgibt, als Bildschirmwerte und liefert Bilder mit source_color ungewandelt (ARK-63 2a,
// gemessen in Meldung AR-15). Diese Stuecke sind aber durchsichtig: OpenGL mischt sie in Bildschirmwerten auf das fertige Bild, Vulkan in
// Lichtwerten. Mit ausgeben() wurde der Schein in OpenGL 1,25- bis 1,31-mal heller als in Vulkan (Wachfeuer aus der Naehe, weisser Schleier),
// ohne Umrechnung 0,93- bis 0,95-mal (AR-15). Genau gleich ginge nur mit einer Kopie des Bildes darunter (Kosten, Frage in AR-15); bis dahin
// geben die Stuecke ihre Lichtwerte in beiden Darstellern unveraendert aus.
vec3 lichtwert(vec3 c, bool bildschirm) {
	return bildschirm ? mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), c)) : c;
}
vec3 ausgeben(vec3 c, bool bildschirm) {
	c = max(c, vec3(0.0));
	return bildschirm ? mix(c * 12.92, pow(c, vec3(1.0 / 2.4)) * 1.055 - 0.055, step(vec3(0.0031308), c)) : c;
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
	} else if (art > 5.5 && art < 6.5) {
		float r = length(p) * 2.0;
		float weich = fwidth(r) * 1.5;
		float drin = 1.0 - smoothstep(1.0 - weich, 1.0, r);
		float rand = smoothstep(0.9 - weich, 0.9, r) * drin;
		float flaeche = drin * smoothstep(angabe.y - weich, angabe.y + weich, r);
		if (angabe.w > 0.0) {
			// Luecke: dort ist nichts, nur ein dunkler Saum zeigt ihren Rand
			float w = abs(mod(atan(p.y, p.x) - angabe.z + PI, TAU) - PI);
			float zu = smoothstep(angabe.w, angabe.w + 0.04, w);
			flaeche *= zu;
			rand *= zu;
		}
		float a = max(rand, flaeche * COLOR.a);
		ALBEDO = f * a;
		ALPHA = a * 0.55;
	} else if (art > 6.5 && art < 7.5) {
		float q = abs(p.y) * 2.0;
		float l = abs(p.x) * 2.0;
		float weich = fwidth(q) * 1.5;
		float drin = (1.0 - smoothstep(1.0 - weich, 1.0, q)) * (1.0 - smoothstep(1.0 - fwidth(l) * 1.5, 1.0, l));
		float rand = smoothstep(0.72 - weich, 0.72, q) * drin;
		float a = max(rand, drin * COLOR.a);
		ALBEDO = f * a;
		ALPHA = a * 0.55;
	} else if (art > 7.5) {
		float t = angabe.y;
		float y = UV.y;
		float mitte = 0.5 + 0.07 * sin(y * 23.0 + t * 31.0) + 0.04 * sin(y * 61.0 - t * 47.0);
		float d = abs(UV.x - mitte);
		float kern = 1.0 - smoothstep(0.006, 0.02, d);
		float hof = (1.0 - smoothstep(0.0, 0.16, d)) * 0.45;
		float enden = smoothstep(0.0, 0.08, y) * smoothstep(0.0, 0.08, 1.0 - y);
		ALBEDO = (f * hof + vec3(1.0) * kern) * enden * COLOR.a;
		ALPHA = 0.0;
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
	ALBEDO = ausgeben(ALBEDO, false);  // siehe oben: in beiden Darstellern Lichtwerte
}
