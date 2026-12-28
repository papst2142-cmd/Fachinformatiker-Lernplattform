// Licht der Station, gemeinsam fuer station.gdshader und pflanzen.gdshader.
// Hell bis zur Lichtgrenze (strom_x), dahinter dunkel mit rotem Notlicht unter den Lampen; an der Grenze laeuft ein tuerkiser Schein mit.
// welle_x: Lichtwelle, die nach dem Hauptschalter durch die Station zuruecklaeuft.
uniform float strom_x = 0.0;
uniform float welle_x = -9999.0;
uniform float dunkel = 0.1;
// so hell ist es im Freien ohne Strom, verglichen mit dem Licht der Scheinwerfer
const float SONNE = 0.5;
float licht_an(float x) {
	return 1.0 - smoothstep(strom_x - 1.5, strom_x, x);
}
float welle_bei(float x) {
	return exp(-abs(x - welle_x) * 0.35);
}
// alles Licht, das nicht von den Lampen der Szene kommt; lampe = Hoehe der Lampenreihe, frei = 1 im Freien
vec3 schein(vec3 grund, vec3 ort, float lampe, float oben, float licht, float frei) {
	// Lichtfleck unter jeder Lampe (alle acht Meter); je weiter hinten, desto schwaecher
	vec2 ab = vec2(mod(ort.x, 8.0) - 4.0, ort.y - lampe + 0.6);
	ab.y *= ab.y > 0.0 ? 1.6 : 0.55;
	float fleck = exp(-dot(ab, ab) * 0.16) * smoothstep(-16.0, -4.0, ort.z);
	vec3 e = grund * fleck * mix(vec3(1.5, 0.16, 0.08), vec3(0.75, 0.8, 0.9), licht);
	// Restlicht: rot, wo Notlampen haengen, sonst kuehl
	e += (grund * 0.14 + 0.02) * mix(vec3(1.0, 0.42, 0.36), vec3(0.5, 0.66, 1.0), step(lampe, -500.0)) * (1.0 - licht) * (1.0 - frei);
	// mit Strom wirft der helle Boden Licht zurueck: Unterseiten und dunkle Teile bleiben erkennbar
	e += (grund * 0.35 * max(-oben, 0.0) + 0.014) * max(licht, frei);
	return e + vec3(0.05, 0.6, 0.55) * exp(-abs(ort.x - strom_x) * 1.5) + grund * welle_bei(ort.x) * vec3(0.5, 1.6, 1.5);
}
// Nebel: nach hinten hin wird alles gleich hell, ohne Strom gleich dunkel (klar = 1: keiner)
float nebel_bei(float klar, float z) {
	return (1.0 - klar) * (1.0 - smoothstep(-11.0, -2.2, z));
}
vec3 im_nebel(vec3 e, float licht, float nebel) {
	return mix(e, mix(vec3(0.022, 0.045, 0.042), vec3(0.13, 0.25, 0.21), licht), nebel);
}
