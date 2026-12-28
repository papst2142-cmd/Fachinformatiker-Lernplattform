shader_type spatial;
// Meeresboden und Fernsicht in einem Netz, also ein Zeichenaufruf (Weisung ARK-104).
// Boden: Rippeln oder Asche, grobe Flecken und das wandernde Lichtnetz der Wellen aus einem Bild (bilder/grund.png, je Kanal eine Oberflaeche).
// Fernsicht (UV.x = 1, UV.y = Meter ueber dem Grund): zwei Bildebenen aus bilder/ferne_*.png; die weite wandert langsamer mit als die nahe.
render_mode specular_disabled, diffuse_lambert, cull_back;

uniform sampler2D grund : filter_linear_mipmap, repeat_enable;
uniform sampler2D ferne : filter_linear_mipmap, repeat_enable;
// die Wasserfarbe des Abschnitts, wie sie auf dem Schirm steht
uniform vec3 wasser = vec3(0.1, 0.5, 0.65);
// 0 = Sandrippeln, 1 = Asche und Geroell
uniform float asche = 0.0;
// Staerke des Lichtnetzes am Boden und der Lichtstrahlen im Wasser (0 bei Nacht)
uniform float lichtnetz = 0.0;
uniform float strahlen = 0.0;
// wie viel heller das Wasser nach oben wird
uniform float oben = 0.2;
// jeder Abschnitt beginnt an einer anderen Stelle des Bildes
uniform float versatz = 0.0;

const float BREIT = 160.0;
const float HOCH = 40.0;
const float UNTEN = 4.0;

varying vec3 ort;
varying float kamera_x;

vec3 schirm(vec3 c, bool srgb) {
	// OpenGL rechnet hier direkt in den Bildschirmfarben, Vulkan nicht
	return srgb ? c : pow(c, vec3(2.2));
}

vec3 linear(vec3 c) {
	return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void vertex() {
	ort = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	kamera_x = CAMERA_POSITION_WORLD.x;
	COLOR.rgb = schirm(COLOR.rgb, OUTPUT_IS_SRGB);
}

void fragment() {
	ROUGHNESS = 1.0;
	if (UV.x > 0.5) {
		float v = 1.0 - clamp((UV.y + UNTEN) / HOCH, 0.004, 0.996);
		vec4 nah = texture(ferne, vec2((ort.x + versatz) / BREIT, v));
		vec4 weit = texture(ferne, vec2((ort.x + versatz * 1.7 - kamera_x * 0.5) / BREIT, v));
		float h = clamp(UV.y / 30.0, 0.0, 1.0);
		vec3 c = mix(wasser, vec3(1.0), oben * h);
		// Lichtstrahlen: weiche Streifen, die schraeg von oben einfallen und langsam wandern
		float s = texture(grund, vec2((ort.x - UV.y * 0.45) / 55.0, TIME * 0.006)).a;
		c += wasser * smoothstep(0.52, 0.85, s) * strahlen * h;
		c = mix(c, wasser * (0.35 + 1.5 * weit.b), weit.a);
		c = mix(c, wasser * (0.35 + 1.5 * nah.r), nah.g);
		ALBEDO = vec3(0.0);
		EMISSION = schirm(c, OUTPUT_IS_SRGB);
		FOG = vec4(0.0);
	} else {
		vec4 b = texture(grund, ort.xz / 7.0);
		float flecken = texture(grund, ort.zx / 43.0).a;
		float muster = mix(b.r, b.g, asche);
		float hell = (0.5 + muster) * (1.0 + (flecken - 0.5) * 0.45);
		if (lichtnetz > 0.0) {
			float n = min(texture(grund, ort.xz / 9.0 + vec2(TIME * 0.021, TIME * 0.013)).b, texture(grund, ort.zx / 7.7 - vec2(TIME * 0.017, TIME * 0.022)).b);
			hell *= 1.0 + n * lichtnetz;
		}
		ALBEDO = COLOR.rgb * (OUTPUT_IS_SRGB ? hell : pow(hell, 2.2));
		// derselbe Dunst wie bei allen anderen Stuecken (Umgebung: Tiefe 26 bis 72 m, Kurve 0,8): wer FOG setzt, muss ihn ueberall setzen.
		// FOG nimmt Godot auf jedem Geraet als lineare Farbe, anders als ALBEDO und EMISSION
		FOG = vec4(linear(wasser), pow(smoothstep(26.0, 72.0, length(VERTEX)), 0.8));
	}
}
