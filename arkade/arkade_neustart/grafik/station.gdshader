// Die ganze feste Station mit einem Material: UV2.x = Schicht der Texturen (-1 glatte Farbe, -2 Leuchtkante, -3 Lampe, -4 Notlicht, -5 glimmt),
// UV2.y = Hoehe der Lampenreihe an diesem Ort, COLOR = Toenung, Alpha = Klarheit der Luft (1 = kein Nebel).
// Hell bis zur Lichtgrenze (strom_x), dahinter dunkel mit rotem Notlicht unter den Lampen; an der Grenze laeuft ein tuerkiser Schein mit.
// welle_x: Lichtwelle, die nach dem Hauptschalter durch die Station zuruecklaeuft.
shader_type spatial;
uniform sampler2DArray farbe : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2DArray normale : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2DArray orm : repeat_enable, filter_linear_mipmap;
uniform float strom_x = 0.0;
uniform float welle_x = -9999.0;
uniform float dunkel = 0.1;
varying vec3 ort_w;
varying flat vec2 art;
void vertex() {
	ort_w = VERTEX;
	art = UV2;
}
void fragment() {
	float licht = 1.0 - smoothstep(strom_x - 1.5, strom_x, ort_w.x);
	float welle = exp(-abs(ort_w.x - welle_x) * 0.35);
	vec3 ton = COLOR.rgb * COLOR.rgb;
	float nebel = (1.0 - COLOR.a) * (1.0 - smoothstep(-11.0, -2.2, ort_w.z));
	if (art.x < -4.5) {
		ALBEDO = ton * 0.3;
		EMISSION = ton * mix(0.9, 0.6, licht);
	} else if (art.x < -1.5) {
		ALBEDO = vec3(0.0);
		if (art.x > -2.5) {
			EMISSION = vec3(0.03, 0.66, 0.58) * (mix(0.32, 1.25, licht) + welle * 2.0);
		} else if (art.x > -3.5) {
			EMISSION = ton * mix(0.02, 1.6, licht);
		} else {
			EMISSION = vec3(1.0, 0.07, 0.03) * mix(1.3, 0.03, licht);
		}
	} else {
		vec3 grund = ton;
		ROUGHNESS = 0.7;
		// auch der Glanz geht aus, sonst wirkt Metall ohne Strom hell
		SPECULAR = 0.5 * licht;
		if (art.x > -0.5) {
			vec3 stelle = vec3(UV, art.x);
			vec3 o = texture(orm, stelle).rgb;
			// die dunklen Platten des Baukastens sind fast schwarz: angehoben, damit der Ton des Ortes zu sehen ist
			grund *= texture(farbe, stelle).rgb * 0.8 + 0.2;
			ROUGHNESS = max(o.g, 0.35);
			METALLIC = o.b * 0.25 * licht;
			NORMAL_MAP = texture(normale, stelle).rgb;
		}
		ALBEDO = grund * mix(dunkel, 1.0, licht);
		// Lichtfleck unter jeder Lampe (alle acht Meter); je weiter hinten, desto schwaecher
		vec2 ab = vec2(mod(ort_w.x, 8.0) - 4.0, ort_w.y - art.y + 0.6);
		ab.y *= ab.y > 0.0 ? 1.6 : 0.55;
		float fleck = exp(-dot(ab, ab) * 0.16) * smoothstep(-16.0, -4.0, ort_w.z);
		EMISSION = grund * fleck * mix(vec3(1.5, 0.16, 0.08), vec3(0.75, 0.8, 0.9), licht);
		EMISSION += vec3(0.05, 0.6, 0.55) * exp(-abs(ort_w.x - strom_x) * 1.5) + grund * welle * vec3(0.5, 1.6, 1.5);
	}
	// Nebel: nach hinten hin wird alles gleich hell, ohne Strom gleich dunkel
	ALBEDO *= 1.0 - nebel;
	SPECULAR *= 1.0 - nebel;
	EMISSION = mix(EMISSION, mix(vec3(0.022, 0.045, 0.042), vec3(0.42, 0.62, 0.54), licht), nebel);
}
