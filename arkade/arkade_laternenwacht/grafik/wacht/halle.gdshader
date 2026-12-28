shader_type spatial;
// Die ganze Halle in einem Zeichenaufruf: Farbbilder und Oberflaechen liegen als Stapel uebereinander, UV2.x sagt je Ecke, welche Ebene gilt
// (0 Mauer, 1 Boden, 2 Rahmenstein, 3 = einfarbig aus der Ecke, 4 = Glut in einer Grube, 5 und 6 = Kulissenbilder des
// Abschnitts auf Stapel-Ebene 3 und 4: Umriss in der Deckung, im Richtungsbild blau = die Stelle leuchtet selbst). Eckenfarbe a = die Stelle leuchtet selbst.
render_mode specular_schlick_ggx;

uniform sampler2DArray farben : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray richtungen : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D zeichen : filter_linear_mipmap, repeat_disable;
uniform vec3 zeichen_ort = vec3(0.0);

uniform vec3 held = vec3(0.0, -50.0, 0.0);

// Abschnitt (ARK-46 Fund 5): 0 Klosterruine wie gemalt, 1 Gruft kalter gruener Stein mit Moos in den Fugen, 2 Glutschlund schwarzer Basalt, in den Fugen glueht es
uniform int abschnitt = 0;

// OpenGL (Compatibility) liefert Bilder mit source_color ungewandelt in Bildschirmwerten und nimmt alles, was der Stoff ausgibt, als
// Bildschirmwerte (ARK-63 2a/3a, gemessen in Meldung AR-15). Gerechnet wird darum ueberall in Lichtwerten: Bilder einlesen mit lichtwert(),
// Eckenfarben stehen schon in Lichtwerten (in beiden Darstellern unveraendert), am Ende ausgeben(). Dann zeigen Vulkan und OpenGL dasselbe.
vec3 lichtwert(vec3 c, bool bildschirm) {
	return bildschirm ? mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), c)) : c;
}
vec3 ausgeben(vec3 c, bool bildschirm) {
	c = max(c, vec3(0.0));
	return bildschirm ? mix(c * 12.92, pow(c, vec3(1.0 / 2.4)) * 1.055 - 0.055, step(vec3(0.0031308), c)) : c;
}

varying flat float ebene;
varying vec3 welt;

void vertex() {
	ebene = UV2.x;
	welt = VERTEX;
}

void fragment() {
	// Guckloch: was zwischen Kamera und Held steht, wird rund um ihn durchscheinend (Punktmuster)
	vec3 zum = held - CAMERA_POSITION_WORLD;
	float weit = length(zum);
	vec3 ab = welt - CAMERA_POSITION_WORLD;
	float tief = dot(ab, zum) / weit;
	if (welt.y > 0.5 && tief < weit - 0.45) {
		float nah = 1.0 - smoothstep(0.75, 1.25, length(ab - zum * (tief / weit)));
		float muster = fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715))));
		if (muster < nah * 0.78) {
			discard;
		}
	}
	vec3 c = COLOR.rgb;
	ROUGHNESS = 0.9;
	// ohne eigenes Oberflaechenbild gerade nach vorn; bleibt das offen, sind diese Stellen mit OpenGL fast unbeleuchtet
	NORMAL_MAP = vec3(0.5, 0.5, 1.0);
	float glut = 0.0;
	vec3 hitze = vec3(0.0);
	float selbst = COLOR.a;
	if (ebene > 4.5) {
		vec4 bild = texture(farben, vec3(UV, ebene - 2.0));
		if (bild.a < 0.5) {
			discard;
		}
		c *= lichtwert(bild.rgb, OUTPUT_IS_SRGB);
		vec3 r = texture(richtungen, vec3(UV, ebene - 2.0)).rgb;
		NORMAL_MAP = vec3(r.rg, 1.0);
		selbst = max(selbst, r.b * 0.85);
	} else if (ebene > 3.5) {
		// Glutgrube (ARK-63 Fund 5): Platten aus erkaltender Kruste wie der Boden, in den Fugen fluessige Glut, die langsam wogt; auch die Kruste
		// glimmt von unten, heller wo sie duenn ist (dunkle Stellen des Bodenbilds)
		vec3 bild = lichtwert(texture(farben, vec3(UV, 1.0)).rgb, OUTPUT_IS_SRGB);
		float hell = dot(bild, vec3(0.3, 0.59, 0.11));
		float welle = 0.5 + 0.5 * sin(TIME * 0.9 + welt.x * 1.3 - welt.z * 0.8 + hell * 14.0);
		glut = (1.0 - smoothstep(0.01, 0.07, hell)) * (0.75 + 0.25 * welle) / (0.7 + 0.3 * sin(TIME * 1.3 + welt.x * 0.7 + welt.z * 0.45));
		// Bodenbild in Lichtwerten: Fugen unter 0,04, Plattenmitte um 0,14; nur nahe den Fugen glimmt die Kruste, die Mitte bleibt dunkel
		hitze = vec3(0.5, 0.07, 0.015) * (1.0 - smoothstep(0.04, 0.16, hell)) * (0.3 + 0.4 * welle) + vec3(0.04, 0.006, 0.001);
		c *= hell * vec3(0.30, 0.20, 0.17);
		NORMAL_MAP = texture(richtungen, vec3(UV, 1.0)).rgb;
		NORMAL_MAP_DEPTH = 1.0;
		ROUGHNESS = 0.7;
	} else if (ebene < 2.5) {
		vec3 bild = lichtwert(texture(farben, vec3(UV, ebene)).rgb, OUTPUT_IS_SRGB);
		float hell = dot(bild, vec3(0.3, 0.59, 0.11));
		if (abschnitt == 1) {
			bild = mix(bild, hell * vec3(0.74, 0.92, 0.88), 0.7) * 0.8;
			bild = mix(bild, vec3(0.035, 0.06, 0.03), (1.0 - smoothstep(0.012, 0.06, hell)) * 0.85);
		} else if (abschnitt == 2) {
			bild = hell * vec3(0.55, 0.44, 0.40) * 0.7;
			if (ebene > 0.5 && ebene < 1.5) {
				glut = 1.0 - smoothstep(0.008, 0.045, hell);
			}
		}
		c *= bild;
		NORMAL_MAP = texture(richtungen, vec3(UV, ebene)).rgb;
		NORMAL_MAP_DEPTH = 1.0;
		ROUGHNESS = 0.82;
		if (ebene > 0.5 && ebene < 1.5) {
			// eingelegtes Zeichen im Boden
			vec2 z = (welt.xz - zeichen_ort.xy) / (2.0 * zeichen_ort.z) + 0.5;
			float m = texture(zeichen, z).r * step(abs(z.x - 0.5), 0.5) * step(abs(z.y - 0.5), 0.5);
			c = mix(c, vec3(0.69, 0.48, 0.19), m * 0.30);
			ROUGHNESS = mix(ROUGHNESS, 0.5, m);
		}
	}
	SPECULAR = 0.35;
	ALBEDO = ausgeben(c * (1.0 - selbst), OUTPUT_IS_SRGB);
	EMISSION = ausgeben(c * selbst * 1.6 + hitze + vec3(1.6, 0.34, 0.05) * glut * (0.7 + 0.3 * sin(TIME * 1.3 + welt.x * 0.7 + welt.z * 0.45)), OUTPUT_IS_SRGB);
}
