// Wesen einer Art als MultiMesh. bewegung = Laufbewegung aus Blender: Spalte UV.x = Ecke, oben je Phase eine Zeile Orte, darunter die Normalen.
// INSTANCE_CUSTOM.x = Umlaeufe der Bewegung (Bruchteil = Phase), .y = Gift (0 bis 1), .z = Treffer (0 bis 1), .w = Deckung (nur getarnt).
uniform highp sampler2D bewegung : filter_nearest, repeat_disable;
varying flat vec4 lage;
void vertex() {
	int phasen = textureSize(bewegung, 0).y / 2;
	float s = fract(INSTANCE_CUSTOM.x) * float(phasen);
	int a = int(s) % phasen;
	int b = (a + 1) % phasen;
	int i = int(UV.x + 0.5);
	VERTEX = mix(texelFetch(bewegung, ivec2(i, a), 0).xyz, texelFetch(bewegung, ivec2(i, b), 0).xyz, fract(s));
	NORMAL = normalize(mix(texelFetch(bewegung, ivec2(i, phasen + a), 0).xyz, texelFetch(bewegung, ivec2(i, phasen + b), 0).xyz, fract(s)));
	lage = INSTANCE_CUSTOM;
}
// Ein Treffer hellt die eigene Farbe kurz auf; mit Weiss gemischt sah das Wesen aus wie unbemalt
vec3 haut(vec3 farbe, float gift) {
	return mix(farbe, vec3(0.16, 0.6, 0.08), gift * 0.55) * (1.0 + lage.z * 1.8) + vec3(0.03, 0.02, 0.04) * lage.z;
}
