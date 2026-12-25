// Dr. Nachtweih als Hologramm: Helligkeit aus dem Bild, eigenes festes Licht (bei Licht und im Dunkeln gleich), wandernde Zeilen.
// da = wie weit er aufgebaut ist (0 weg, 1 ganz), von den Fuessen zum Kopf mit heller Kante.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_always, fog_disabled;
uniform sampler2D bild : filter_linear_mipmap_anisotropic;
uniform float da = 1.0;
uniform float hoch = 1.85;
varying vec3 ort;
varying vec3 normale;
void vertex() {
	ort = VERTEX;
	normale = NORMAL;
	// ab und zu verrutscht kurz ein Streifen
	float ruck = step(0.93, fract(sin(floor(TIME * 9.0) * 12.9) * 437.5));
	VERTEX.x += ruck * 0.05 * step(0.8, sin(VERTEX.y * 9.0 + TIME * 20.0));
}
void fragment() {
	float kante = da * (hoch + 0.1);
	if (ort.y > kante) discard;
	// Innenseiten (Kragen, Saum) sind mit im Bild, nur dunkler: sonst klafft dort ein Loch
	float licht = FRONT_FACING ? 0.5 + 0.6 * max(dot(normalize(normale), normalize(vec3(-0.45, 0.55, 0.7))), 0.0) : 0.3;
	float h = texture(bild, UV).r * licht;
	float rand = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), 2.5);
	// feine Zeilen; wo sie kleiner als etwa drei Bildpunkte waeren, laufen sie weich aus statt zu flimmern
	float y = ort.y * 22.0;
	float zeile = mix(0.76, 1.0, smoothstep(0.25, 0.5, abs(fract(y - TIME * 0.8) * 2.0 - 1.0)));
	zeile = mix(zeile, 0.9, smoothstep(0.22, 0.4, fwidth(y)));
	vec3 c = mix(vec3(0.03, 0.26, 0.48), vec3(0.6, 0.96, 1.0), clamp(h, 0.0, 1.0)) * zeile;
	c += vec3(0.1, 0.55, 0.6) * rand * 0.6;
	c += vec3(0.5, 1.0, 1.0) * smoothstep(0.12, 0.0, kante - ort.y) * step(da, 0.999);
	c *= 0.96 + 0.04 * sin(TIME * 31.0);
	ALBEDO = pow(c, vec3(2.2));
	ALPHA = 0.9;
}
