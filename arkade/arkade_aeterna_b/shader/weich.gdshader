// Alles Weiche (Funke, Rauch, Flamme, Giftballen) und die Lebensbalken in einem Zeichenaufruf. Leuchtendes addiert sich (ALPHA 0),
// Rauch und Gift decken: beides geht zusammen nur mit vormultiplizierter Deckung.
// Lage der Instanz: Spalte 0 = (Groesse, Drehung, Hoehe zu Breite), Spalte 1 = Streckung in Flugrichtung (Welt), Spalte 3 = Ort.
// INSTANCE_CUSTOM: x = Art, y = Zufall 0..1 (Balken: Anteil Leben), z = so viele Meter naeher einsortiert, w = Zeit in Sekunden.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled, fog_disabled;
uniform sampler2D rausch : filter_linear_mipmap, repeat_enable;
varying flat vec4 daten;
void vertex() {
	daten = INSTANCE_CUSTOM;
	vec3 mass = MODEL_MATRIX[0].xyz;
	vec3 zug = (VIEW_MATRIX * vec4(MODEL_MATRIX[1].xyz, 0.0)).xyz;
	vec2 q = VERTEX.xy * vec2(1.0, mass.z) * mass.x;
	float c = cos(mass.y);
	float s = sin(mass.y);
	vec3 p = (VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0)).xyz;
	float lang = length(zug.xy);
	if (lang > 0.001) {
		vec2 l = zug.xy / lang;
		p.xy += l * VERTEX.y * (mass.x + lang) + vec2(l.y, -l.x) * VERTEX.x * mass.x;
	} else {
		p.xy += vec2(q.x * c - q.y * s, q.x * s + q.y * c);
	}
	UV = VERTEX.xy * 2.0;
	vec4 bild = PROJECTION_MATRIX * vec4(p, 1.0);
	vec4 nah = PROJECTION_MATRIX * vec4(p * max(0.1, 1.0 - daten.z / max(0.1, length(p))), 1.0);
	bild.z = nah.z / nah.w * bild.w;
	POSITION = bild;
}
void fragment() {
	float d = length(UV);
	vec3 farbe = COLOR.rgb;
	float a = 0.0;
	float deckt = 1.0;
	if (daten.x < 0.5) {            // Funke
		a = pow(clamp(1.0 - d, 0.0, 1.0), 2.0) * COLOR.a;
		farbe = mix(farbe, vec3(1.0), a * 0.5) * 2.5;
		deckt = 0.0;
	} else if (daten.x < 1.5) {     // Rauch
		float n = texture(rausch, UV * 0.22 + daten.y * 7.0).r;
		a = smoothstep(0.0, 0.55, (1.0 - d) * (0.55 + 0.9 * n)) * COLOR.a;
		farbe *= 0.75 + 0.35 * UV.y + 0.3 * n;
	} else if (daten.x < 2.5) {     // Flamme: unten breit, oben spitz
		float h = clamp(0.5 - UV.y * 0.5, 0.0, 1.0);
		float n = texture(rausch, vec2(UV.x * 0.3 + daten.y * 5.0, UV.y * 0.25 - daten.w * 0.7)).r;
		float quer = abs(UV.x + (n - 0.5) * 0.7 * (1.0 - h)) / (0.03 + 0.75 * pow(h, 0.7));
		a = clamp((1.0 - quer) * 2.0, 0.0, 1.0) * smoothstep(0.0, 0.35, h) * clamp((1.0 + UV.y) * 2.5, 0.0, 1.0) * COLOR.a;
		float kern = clamp(1.0 - quer * 1.3, 0.0, 1.0) * h;
		farbe *= mix(vec3(1.5, 0.45, 0.06), vec3(2.0, 1.6, 0.8), kern);
		deckt = 0.35;
	} else if (daten.x < 3.5) {     // Giftballen: zieht langsam durch sich selbst
		float n = texture(rausch, UV * 0.2 + vec2(daten.y * 9.0, daten.y * 4.0 - daten.w * 0.03)).r;
		float m = texture(rausch, UV * 0.45 + vec2(daten.w * 0.05, daten.y * 3.0)).r;
		a = smoothstep(0.05, 0.7, (1.0 - d * d) * (0.35 + 0.8 * n + 0.35 * m)) * COLOR.a;
		farbe *= 0.55 + 0.35 * UV.y + 0.65 * m;
	} else {                        // Lebensbalken mit dunklem Rand
		vec2 r = (1.0 - abs(UV)) * vec2(7.0, 1.0);
		float innen = step(0.28, min(r.x, r.y));
		vec3 fuell = UV.x * 0.5 / (1.0 - 0.04) + 0.5 < daten.y ? farbe * (1.0 + 0.35 * UV.y) : vec3(0.022, 0.012, 0.016);
		farbe = mix(vec3(0.012, 0.01, 0.014), fuell, innen);
		a = 0.94;
	}
	ALBEDO = farbe * a;
	ALPHA = a * deckt;
}
