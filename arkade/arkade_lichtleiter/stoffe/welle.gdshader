shader_type spatial;
// Wasseroberflaeche im Sturm von unten (Weisung ARK-108): eine durchgehende Flaeche statt einzelner Wellenboegen. Fuenf Wellen verschiedener Laenge und
// Richtung laufen uebereinander, darum wiederholt sich nichts sichtbar. Wo der Sog zieht (zug_a, zug_b: von, bis, Staerke), tuermt sie sich auf und schaeumt.
render_mode unshaded, cull_disabled, shadows_disabled;

uniform sampler2D grund : filter_linear_mipmap, repeat_enable;
uniform vec3 wasser = vec3(0.1, 0.5, 0.65);
// Uhr der Meereswelt: sie rechnet dieselben Wellen (WellenHoehe), damit Treibgut darauf schwimmt
uniform float zeit = 0.0;
uniform vec4 zug_a = vec4(0.0);
uniform vec4 zug_b = vec4(0.0);

varying vec2 lage;
varying vec3 neigung;
varying float zug;
varying vec4 dunst;

vec3 schirm(vec3 c, bool srgb) {
	return srgb ? c : pow(c, vec3(2.2));
}

vec3 linear(vec3 c) {
	return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

float bereich(vec4 z, float x) {
	return z.z * smoothstep(z.x - 5.0, z.x + 3.0, x) * (1.0 - smoothstep(z.y - 3.0, z.y + 5.0, x));
}

// Hoehe und Neigung (x, z) einer Welle: Richtung mal Wellenzahl, Tempo, Hoehe
vec3 welle(vec2 p, vec2 k, float tempo, float hoch) {
	float w = dot(p, k) + zeit * tempo;
	return vec3(sin(w), cos(w) * k) * hoch;
}

void vertex() {
	vec3 ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	lage = ort.xz;
	zug = max(bereich(zug_a, ort.x), bereich(zug_b, ort.x));
	vec3 h = welle(lage, vec2(0.23, 0.11), 1.1, 0.34) + welle(lage, vec2(0.41, -0.29), 1.6, 0.2) + welle(lage, vec2(-0.13, 0.37), 1.3, 0.22)
			+ welle(lage, vec2(0.71, 0.17), 2.1, 0.1) + welle(lage, vec2(0.59, 0.53), 2.4, 0.08);
	h *= 0.75 + 1.1 * zug;
	VERTEX.y += h.x;
	neigung = h;
	dunst = vec4(linear(wasser), pow(smoothstep(26.0, 72.0, length((MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz)), 0.8));
}

void fragment() {
	// kleine Wellen nur im Bild: zwei Lagen desselben Musters gegeneinander
	vec2 klein = vec2(texture(grund, lage / 13.0 + vec2(zeit * 0.03, zeit * 0.011)).b, texture(grund, lage.yx / 9.0 - vec2(zeit * 0.021, zeit * 0.027)).b);
	float glanz = klein.x + klein.y;
	// von unten: die Haenge zum Licht hin sind hell, die anderen spiegeln das dunkle Wasser
	float hell = clamp(0.42 + neigung.y * 1.1 - neigung.z * 0.9 + neigung.x * 0.25 + (glanz - 0.6) * 0.35, 0.0, 1.0);
	vec3 c = mix(wasser * 0.85, mix(wasser, vec3(0.86, 0.96, 0.97), 0.62), hell);
	// Schaum auf den Kaemmen, viel davon, wo es zieht
	float schaum = smoothstep(0.62, 0.95, neigung.x * 0.45 + glanz * 0.55 + zug * 0.42);
	c = mix(c, vec3(0.94, 0.98, 0.98), schaum * 0.85);
	ALBEDO = schirm(c, OUTPUT_IS_SRGB);
	FOG = dunst;
}
