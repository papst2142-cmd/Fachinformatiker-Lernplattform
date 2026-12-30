// Die ganze feste Station mit einem Material: UV2.x = Schicht der Texturen (+0.25 = Bildtafel der Kulisse; -1 glatte Farbe, -2 Leuchtkante, -3 Lampe, -4 Notlicht, -5 glimmt,
// -6 frei im All: immer in der Sonne, -7 Vordergrund: Umriss im Gegenlicht),
// UV2.y = Hoehe der Lampenreihe an diesem Ort (-1000 = keine, -2000 = im Freien), COLOR = Toenung, Alpha = Klarheit der Luft (1 = kein Nebel).
// Im Freien scheint immer die Sonne: ohne Strom fehlen dort nur die Scheinwerfer der Station. Drinnen bleibt ohne Strom ein schwaches Restlicht.
shader_type spatial;
#include "licht.gdshaderinc"
uniform sampler2DArray farbe : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2DArray normale : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2DArray orm : repeat_enable, filter_linear_mipmap;
uniform sampler2D zufall : repeat_enable, filter_linear;
varying vec3 ort_w;
varying flat float liegt;
varying float oben;
// weiches Rauschen aus einer Textur mit 64 x 64 Zufallszahlen
float rau(vec2 p) {
	vec2 f = fract(p);
	return texture(zufall, (floor(p) + f * f * (3.0 - 2.0 * f) + 0.5) / 64.0).r;
}
varying flat vec2 art;
void vertex() {
	ort_w = VERTEX;
	liegt = step(0.6, NORMAL.y);
	oben = NORMAL.y;
	art = UV2;
}
void fragment() {
	float licht = licht_an(ort_w.x);
	float frei = step(art.y, -1500.0);
	float tag = mix(mix(dunkel, SONNE, frei), 1.0, licht);
	float welle = welle_bei(ort_w.x);
	vec3 ton = COLOR.rgb * COLOR.rgb;
	float nebel = nebel_bei(COLOR.a, ort_w.z);
	if (art.x < -6.5) {
		ALBEDO = vec3(0.0);
		SPECULAR = 0.0;
		EMISSION = mix(vec3(0.006, 0.009, 0.018), ton * 0.13 + 0.018, smoothstep(0.1, 1.0, oben)) * mix(0.45, 1.0, licht);
	} else if (art.x < -5.5) {
		ALBEDO = ton * (0.8 + 0.3 * rau(ort_w.xy * 3.0));
		ROUGHNESS = 0.95;
		SPECULAR = 0.1;
	} else if (art.x < -4.5) {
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
		SPECULAR = 0.5 * mix(licht, max(licht, SONNE), frei);
		if (art.x > -0.5) {
			vec3 stelle = vec3(UV, floor(art.x));
			vec3 o = texture(orm, stelle).rgb;
			// die dunklen Platten des Baukastens sind fast schwarz: angehoben, damit der Ton des Ortes zu sehen ist; die Tafeln der Kulisse nicht
			vec3 bild = texture(farbe, stelle).rgb;
			grund *= fract(art.x) > 0.1 ? bild * 1.15 : bild * 0.8 + 0.2;
			ROUGHNESS = max(o.g, 0.35);
			METALLIC = o.b * 0.25 * licht;
			NORMAL_MAP = texture(normale, stelle).rgb;
		}
		// Schatten in der Ecke zwischen Boden und Rueckwand, feine Schlieren, blanke Laufspuren auf dem Boden
		vec2 q = mix(ort_w.xy + ort_w.z, ort_w.xz, liegt);
		float breit = rau(q * vec2(0.9, 0.7));
		grund *= mix(1.0, mix(0.42, 1.0, smoothstep(-6.0, -1.6, ort_w.z)), liegt) * (0.84 + 0.2 * breit + 0.12 * rau(q * vec2(14.0, 1.6)));
		ROUGHNESS *= mix(1.0, mix(0.55, 1.0, breit), liegt);
		ALBEDO = grund * tag;
		EMISSION = schein(grund, ort_w, art.y, oben, licht, frei);
	}
	ALBEDO *= 1.0 - nebel;
	SPECULAR *= 1.0 - nebel;
	EMISSION = im_nebel(EMISSION, licht, nebel);
}
