// Gelaende: Gras, Weg und Fels aus CC0-Bildern (ambientCG), gemischt ueber eine Maske
// (R = Weg, G = Fels, B = Glut). Steile Stellen werden Fels.
shader_type spatial;
uniform sampler2D gras : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D weg : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D fels : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D maske : filter_linear;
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
	vec3 g = texture(gras, t).rgb * gras_ton * (0.8 + 0.4 * flecken);
	vec3 w = texture(weg, t * 0.8).rgb * weg_ton * (0.9 + 0.2 * flecken);
	vec3 f = texture(fels, t * 0.6).rgb * fels_ton;
	float steil = 1.0 - smoothstep(0.62, 0.82, wn.y);
	float wegk = smoothstep(0.35, 0.6, m.r + (flecken - 0.5) * 0.25);
	float saum = smoothstep(0.15, 0.4, m.r) * (1.0 - wegk);
	vec3 c = mix(g, w, wegk);
	c *= 1.0 - 0.35 * saum;
	c = mix(c, f, clamp(max(steil, m.g), 0.0, 1.0));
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
