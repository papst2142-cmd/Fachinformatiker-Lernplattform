// Wesen einer Art als MultiMesh. VERTEX und CUSTOM0 bis CUSTOM2 = Orte der Ecke in den vier Schritten.
// INSTANCE_CUSTOM.x = Schritt (0 bis 4), .y = Gift (0 bis 1), .z = Treffer (0 bis 1), .w = Deckung (nur getarnt).
varying flat vec4 lage;
void vertex() {
	vec3 a;
	vec3 b;
	float s = fract(INSTANCE_CUSTOM.x * 0.25) * 4.0;
	if (s < 1.0) { a = VERTEX; b = CUSTOM0.xyz; }
	else if (s < 2.0) { a = CUSTOM0.xyz; b = CUSTOM1.xyz; }
	else if (s < 3.0) { a = CUSTOM1.xyz; b = CUSTOM2.xyz; }
	else { a = CUSTOM2.xyz; b = VERTEX; }
	VERTEX = mix(a, b, fract(s));
	lage = INSTANCE_CUSTOM;
}
// Ein Treffer hellt die eigene Farbe kurz auf; mit Weiss gemischt sah das Wesen aus wie unbemalt
vec3 haut(vec3 farbe) {
	return mix(farbe, vec3(0.16, 0.6, 0.08), lage.y * 0.55) * (1.0 + lage.z * 1.8) + vec3(0.03, 0.02, 0.04) * lage.z;
}
