// Wesen im Giftnebel bleiben als Umriss erkennbar (Weisung AE-19): sie zeichnen sich nach dem Nebel und mischen seine Farbe selbst dazu.
// nebel_ort: x, z, Radius und Staerke jeder Giftwolke.
uniform vec4 nebel_ort[24];
uniform int nebel_zahl = 0;
const vec3 NEBEL_FARBE = vec3(0.14, 0.19, 0.08);   // dunkler als der Nebel: die Wesen heben sich als dunkler Koerper ab
const float NEBEL_ANTEIL = 0.45;
const float NEBEL_HOCH = 2.4;
// Es zaehlt der ganze Blick bis zur Kamera, soweit er unter der Oberkante des Nebels liegt: auch wer dahinter laeuft, ist verschleiert.
vec4 nebel_davor(vec3 welt, vec3 auge) {
	vec3 blick = auge - welt;
	vec2 weg = blick.xz * (blick.y > NEBEL_HOCH ? NEBEL_HOCH / blick.y : 1.0);
	float a = 0.0;
	for (int i = 0; i < nebel_zahl; i++) {
		vec2 m = nebel_ort[i].xy - welt.xz;
		float t = clamp(dot(m, weg) / max(dot(weg, weg), 0.0001), 0.0, 1.0);
		a = max(a, nebel_ort[i].w * (1.0 - 0.6 * t) * (1.0 - smoothstep(nebel_ort[i].z * 0.6, nebel_ort[i].z, length(m - weg * t))));
	}
	return vec4(NEBEL_FARBE, a * NEBEL_ANTEIL);
}
