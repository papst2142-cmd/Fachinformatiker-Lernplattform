// Gelaende: Gras, Weg und Fels aus CC0-Bildern (ambientCG), gemischt ueber eine Maske
// (R = Weg, G = Fels, B = Glut, A = Schatten am Fuss von Baeumen, Felsen und Sockeln).
// Steile Stellen stehen schon als Fels in der Maske. relief.png gibt die Hoehen dazu (Kanten und Relief), wiese.png Blumen und Klee.
// Gelesen wird je Bildpunkt nur, was dort zu sehen ist.
shader_type spatial;
uniform sampler2D gras : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D weg : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D fels : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D relief : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D wiese : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D maske : filter_linear, repeat_disable;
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
float h(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
float rausch(vec2 p) { vec2 i = floor(p); vec2 f = fract(p); f = f*f*(3.0-2.0*f);
	return mix(mix(h(i), h(i+vec2(1,0)), f.x), mix(h(i+vec2(0,1)), h(i+vec2(1,1)), f.x), f.y); }
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); }
void fragment() {
	vec4 m = texture(maske, (wp.xz - bereich.xy) / bereich.zw);
	vec2 t = wp.xz * kachel;
	float flecken = rausch(wp.xz * 0.15) * 0.5 + rausch(wp.xz * 0.6) * 0.5;
	float felsk = m.g;
	float wegk = m.r + (flecken - 0.5) * 0.25;
	vec2 tx = dFdx(t);
	vec2 ty = dFdy(t);
	vec3 c = vec3(0.0);
	float hoehe = 0.0;    // Relief in Metern
	float saum = 1.0;
	if (wegk < 0.7 && felsk < 0.99) {
		float h = textureGrad(relief, t, tx, ty).r;
		c = textureGrad(gras, t, tx, ty).rgb * gras_ton * (0.8 + 0.4 * flecken) * (0.65 + 0.7 * h);
		// Wiese: Klee und Blumen in Flecken, nie am Wegrand
		vec4 bl = textureGrad(wiese, t * 0.62, tx * 0.62, ty * 0.62);
		c = mix(c, bl.rgb * (0.75 + 0.5 * h), bl.a * smoothstep(0.48, 0.6, flecken) * (1.0 - smoothstep(0.02, 0.2, m.r)));
		hoehe = h * 0.05;
		wegk += (0.5 - h) * 0.35;   // Halme ragen in den Weg
		saum = 1.0 - 0.4 * smoothstep(0.1, 0.4, wegk);
	}
	wegk = smoothstep(0.4, 0.56, wegk);
	c *= mix(saum, 1.0, wegk);
	if (wegk > 0.0) {
		float h = textureGrad(relief, t * 0.8, tx * 0.8, ty * 0.8).g;
		vec3 w = textureGrad(weg, t * 0.8, tx * 0.8, ty * 0.8).rgb * weg_ton * (0.9 + 0.2 * flecken) * (0.6 + 0.8 * h);
		c = mix(c, w, wegk);
		hoehe = mix(hoehe, h * 0.05 - 0.04, wegk);
	}
	if (felsk > 0.0) {
		// Steilwand: von der Seite aufgelegt, sonst zoege sich das Bild in die Laenge
		vec3 s = abs(wn) * vec3(1.0, 1.25, 1.0) + (flecken - 0.5) * vec3(0.1, 0.0, -0.1);
		vec3 q = wp * kachel * 0.6;
		vec3 qx = dFdx(q);
		vec3 qy = dFdy(q);
		bool auf = s.y >= max(s.x, s.z);
		bool seite = s.x > s.z;
		vec2 f = auf ? q.xz : (seite ? q.zy : q.xy);
		vec2 fx = auf ? qx.xz : (seite ? qx.zy : qx.xy);
		vec2 fy = auf ? qy.xz : (seite ? qy.zy : qy.xy);
		float h = textureGrad(relief, f, fx, fy).b;
		float k = smoothstep(0.0, 0.35, felsk * 1.35 - (1.0 - h) * 0.6);
		c = mix(c, textureGrad(fels, f, fx, fy).rgb * fels_ton * (0.5 + h), k);
		hoehe = mix(hoehe, h * 0.16, k);
	}
	c *= m.a;
	vec3 px = dFdx(VERTEX);
	vec3 py = dFdy(VERTEX);
	vec3 rx = cross(py, NORMAL);
	vec3 ry = cross(NORMAL, px);
	float det = dot(px, rx);
	NORMAL = normalize(abs(det) * NORMAL - sign(det) * clamp(1.6 + VERTEX.z * 0.03, 0.0, 1.0) * (dFdx(hoehe) * rx + dFdy(hoehe) * ry));
	float gl = m.b * (0.65 + 0.35 * flecken);
	c = mix(c, glut * 0.4, clamp(gl * glut_kraft, 0.0, 1.0));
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
