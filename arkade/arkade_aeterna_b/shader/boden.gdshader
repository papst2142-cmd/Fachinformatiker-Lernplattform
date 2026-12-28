// Gelaende: Gras, Weg und Fels aus CC0-Bildern (ambientCG), gemischt ueber eine Maske
// (R = Weg, G = Fels, B = Glut, A = Schatten am Fuss von Baeumen, Felsen und Sockeln).
// Steile Stellen stehen schon als Fels in der Maske. Die Deckung (A) von Gras, Weg und Fels ist ihre Hoehe (Kanten und Relief), wiese.png gibt Blumen und Klee.
// Aus der Uebersicht steht all das (ohne Fels) schon fertig gemischt in einem Bild (ganz, bodenbild.py): eine Abfrage statt fuenf. Erst wo man naeher
// herangeht, als dieses Bild fein ist, wird aus den Kacheln gemischt. Wer hier etwas an der Mischung aendert, aendert auch bodenbild.py.
shader_type spatial;
uniform sampler2D gras : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D weg : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D fels : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D wiese : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D flecken_bild : filter_linear_mipmap, repeat_enable;
uniform sampler2D maske : filter_linear, repeat_disable;
uniform sampler2D ganz : source_color, filter_linear_mipmap, repeat_disable;
const float JE_METER = 48.0;   // Bildpunkte je Meter in ganz
uniform vec4 bereich = vec4(-32.0, -20.0, 64.0, 40.0);
uniform vec3 gras_ton : source_color = vec3(1.0);
uniform vec3 weg_ton : source_color = vec3(1.0);
uniform vec3 fels_ton : source_color = vec3(1.0);
uniform vec3 glut : source_color = vec3(1.0, 0.35, 0.05);
uniform float glut_kraft = 0.0;
uniform float kachel = 0.22;
uniform float raster = 0.0;
uniform float raster_weite = 2.9;
uniform vec2 raster_null = vec2(0.0);
uniform vec4 raster_bereich = vec4(-20.0, -11.6, 41.0, 23.2);
// Ringe der Bedienung (Reichweite, Ziel, Auswahl): Mitte x/z, Radius, 1 = Flaeche leicht gefuellt; Farbe mit Deckung (0 = aus)
uniform vec4 ring_ort[4];
uniform vec4 ring_farbe[4];
varying vec3 wp;
varying vec3 wn;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); }
// Farbe und Relief (Meter) aus den Kacheln, stufe = Mipstufe von gras. m = Maske
vec4 nahboden(vec3 m, vec2 t, float stufe, float flecken) {
	float wegk = m.r + (flecken - 0.5) * 0.25;
	vec3 c = vec3(0.0);
	float hoehe = 0.0;
	float saum = 1.0;
	if (wegk < 0.7) {
		vec4 g = textureLod(gras, t, stufe);
		float h = g.a;
		c = g.rgb * gras_ton * (0.8 + 0.4 * flecken) * (0.65 + 0.7 * h);
		// Wiese: Klee und Blumen in Flecken, nie am Wegrand
		float bunt = smoothstep(0.48, 0.6, flecken) * (1.0 - smoothstep(0.02, 0.2, m.r));
		if (bunt > 0.0) {
			vec4 bl = textureLod(wiese, t * 0.62, stufe - 0.69);
			c = mix(c, bl.rgb * (0.75 + 0.5 * h), bl.a * bunt);
		}
		hoehe = h * 0.05;
		wegk += (0.5 - h) * 0.35;   // Halme ragen in den Weg
		saum = 1.0 - 0.4 * smoothstep(0.1, 0.4, wegk);
	}
	wegk = smoothstep(0.4, 0.56, wegk);
	c *= mix(saum, 1.0, wegk);
	if (wegk > 0.0) {
		vec4 g = textureLod(weg, t * 0.8, stufe - 0.32);
		float h = g.a;
		c = mix(c, g.rgb * weg_ton * (0.9 + 0.2 * flecken) * (0.6 + 0.8 * h), wegk);
		hoehe = mix(hoehe, h * 0.05 - 0.04, wegk);
	}
	return vec4(c, hoehe);
}
void fragment() {
	vec2 karte = (wp.xz - bereich.xy) / bereich.zw;
	vec3 dx = dFdx(wp);
	vec3 dy = dFdy(wp);
	// Mipstufen selbst gerechnet: in den Verzweigungen darf der Shader keine Ableitungen bilden, und textureGrad ist teurer. 0 = ein Bildpunkt je Meter
	float fein = 0.5 * log2(max(dot(dx.xz, dx.xz), dot(dy.xz, dy.xz)));
	float schaerfe = fein + log2(JE_METER);   // unter 0 ist das fertige Bild groeber als der Schirm
	vec3 c;
	float hoehe = 0.0;    // Relief in Metern
	float felsk;
	if (schaerfe > -0.35) {
		vec4 g = textureLod(ganz, karte, schaerfe - 0.35);
		c = g.rgb;
		felsk = g.a;
	} else {
		vec4 m = textureLod(maske, karte, 0.0);
		vec4 g = nahboden(m.rgb, wp.xz * kachel, fein + log2(1024.0 * kachel) - 0.4, textureLod(flecken_bild, wp.xz * 0.009375, 0.0).r);
		c = g.rgb * m.a;
		hoehe = g.a;
		felsk = m.g;
	}
	if (felsk > 0.02) {
		// Steilwand: von der Seite aufgelegt, sonst zoege sich das Bild in die Laenge
		float flecken = textureLod(flecken_bild, wp.xz * 0.009375, 0.0).r;
		vec3 s = abs(wn) * vec3(1.0, 1.25, 1.0) + (flecken - 0.5) * vec3(0.1, 0.0, -0.1);
		vec3 q = wp * kachel * 0.6;
		vec2 f = s.y >= max(s.x, s.z) ? q.xz : (s.x > s.z ? q.zy : q.xy);
		vec4 g = textureLod(fels, f, 0.5 * log2(max(dot(dx, dx), dot(dy, dy))) + log2(1024.0 * 0.6 * kachel));
		float h = g.a;
		float k = smoothstep(0.0, 0.35, felsk * 1.35 - (1.0 - h) * 0.6);
		c = mix(c, g.rgb * fels_ton * (0.5 + h) * textureLod(maske, karte, 0.0).a, k);
		hoehe = mix(hoehe, h * 0.16, k);
	}
	vec3 px = dFdx(VERTEX);
	vec3 py = dFdy(VERTEX);
	vec3 rx = cross(py, NORMAL);
	vec3 ry = cross(NORMAL, px);
	float det = dot(px, rx);
	NORMAL = normalize(abs(det) * NORMAL - sign(det) * clamp(1.6 + VERTEX.z * 0.03, 0.0, 1.0) * (dFdx(hoehe) * rx + dFdy(hoehe) * ry));
	float gl = 0.0;
	if (glut_kraft > 0.0) {
		gl = textureLod(maske, karte, 0.0).b * (0.65 + 0.35 * textureLod(flecken_bild, wp.xz * 0.009375, 0.0).r);
		c = mix(c, glut * 0.4, clamp(gl * glut_kraft, 0.0, 1.0));
	}
	vec2 rq = abs(fract((wp.xz - raster_null) / raster_weite + 0.5) - 0.5) * raster_weite;
	vec2 rb = (wp.xz - raster_bereich.xy) / raster_bereich.zw;
	float drin = step(0.0, rb.x) * step(rb.x, 1.0) * step(0.0, rb.y) * step(rb.y, 1.0);
	float linie = (1.0 - smoothstep(0.03, 0.08, min(rq.x, rq.y))) * raster * drin;
	c = mix(c, vec3(0.75, 1.0, 0.95), linie * 0.4);
	vec3 schein = vec3(0.0);
	for (int i = 0; i < 4; i++) {
		if (ring_farbe[i].a <= 0.0) { continue; }
		float ab = distance(wp.xz, ring_ort[i].xy) - ring_ort[i].z;
		float breit = max(fwidth(ab), 0.02);
		float k = (1.0 - smoothstep(0.06, 0.06 + breit * 1.5, abs(ab))) + ring_ort[i].w * 0.16 * step(ab, 0.0);
		k = clamp(k, 0.0, 1.0) * ring_farbe[i].a;
		c = mix(c, ring_farbe[i].rgb, k * 0.7);
		schein += ring_farbe[i].rgb * k * 0.7;
	}
	ALBEDO = c;
	EMISSION = glut * gl * glut_kraft * 2.2 + vec3(0.3, 0.9, 0.8) * linie * 0.35 + schein;
	ROUGHNESS = 0.92;
	SPECULAR = 0.25;
}
