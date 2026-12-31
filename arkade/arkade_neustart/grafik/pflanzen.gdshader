// Alle Pflanzen eines Levels: Karten mit einem gemeinsamen Bild, ausgeschnitten statt durchsichtig (kein Sortieren, kein Mischen).
// UV2.x = Art (0 starr, 1 wiegt sich, 2 dazu glimmende Blueten, -7 Vordergrund: Umriss im Gegenlicht), dazu 0.5 an den Ecken, die sich bewegen;
// UV2.y = Hoehe der Lampenreihe an diesem Ort (-1000 = keine, -2000 = im Freien), COLOR = Toenung, Alpha = Klarheit der Luft.
shader_type spatial;
#include "licht.gdshaderinc"
uniform sampler2D farbe : source_color, filter_linear_mipmap;
uniform sampler2D normale : hint_normal, filter_linear_mipmap;
uniform float zeit = 0.0;
varying vec3 ort_w;
varying flat vec2 art;
void vertex() {
	art = vec2(floor(UV2.x), UV2.y);
	float weg = step(0.5, art.x) * (UV2.x - art.x) * 2.0;
	VERTEX.x += weg * (0.05 * sin(zeit * 1.3 + VERTEX.x * 0.4) + 0.02 * sin(zeit * 3.1 + VERTEX.x * 1.7));
	ort_w = VERTEX;
}
void fragment() {
	vec4 bild = texture(farbe, UV);
	ALPHA = bild.a;
	ALPHA_SCISSOR_THRESHOLD = 0.35;
	float licht = licht_an(ort_w.x);
	SPECULAR = 0.0;
	if (art.x < -0.5) {
		ALBEDO = vec3(0.0);
		EMISSION = (vec3(0.006, 0.009, 0.018) + bild.rgb * 0.1) * mix(0.45, 1.0, licht);
	} else {
		float frei = step(art.y, -1500.0);
		float nebel = nebel_bei(COLOR.a, ort_w.z);
		// Blueten leuchten von selbst, mit und ohne Strom, und fangen dafuer kaum Lampenlicht: rosa hat mehr Blau, gelb deutlich mehr Rot als Gruen
		float bluete = step(1.5, art.x) * step(0.12, bild.r) * max(step(bild.g * 1.3, bild.b), step(bild.g * 1.35, bild.r));
		vec3 grund = bild.rgb * COLOR.rgb * COLOR.rgb * mix(1.3, 0.2, bluete);
		NORMAL_MAP = texture(normale, UV).rgb;
		ROUGHNESS = 0.8;
		ALBEDO = grund * mix(mix(dunkel, SONNE, frei), 1.0, licht) * (1.0 - nebel);
		EMISSION = schein(grund, ort_w, art.y, 0.0, licht, frei) + bild.rgb * bluete * mix(0.8, 0.62, licht);
		EMISSION = im_nebel(EMISSION, licht, nebel);
	}
}
