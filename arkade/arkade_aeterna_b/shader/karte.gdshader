// Missionskarte (AE-67): Nicos Karte, ringsum dasselbe Meer mit demselben Gitternetz weiter bis an jeden Bildrand.
// ort = Stelle in Bildpunkten der Originalkarte. Der Massstab ist ueberall gleich, darum stehen die Ableitungen fest.
shader_type canvas_item;
uniform sampler2D karte : filter_linear_mipmap, repeat_disable;
uniform sampler2D meer : filter_linear_mipmap, repeat_enable;
uniform vec4 fenster;     // Ausschnitt der Originalkarte in karte.webp: x, y, breit, hoch
uniform vec4 netz;        // Anfang und Groesse der Meereskachel
uniform vec2 anfang;      // Stelle der Karte oben links im Bild
uniform float schritt = 1.0; // Bildpunkte der Karte je Bildpunkt des Schirms
varying vec2 ort;
void vertex() { ort = anfang + VERTEX * schritt; }
void fragment() {
	vec2 uv = (ort - fenster.xy) / fenster.zw;
	vec2 s = vec2(schritt);
	bool drin = uv.x > 0.0 && uv.y > 0.0 && uv.x < 1.0 && uv.y < 1.0;
	COLOR = drin ? textureGrad(karte, uv, vec2(s.x / fenster.z, 0.0), vec2(0.0, s.y / fenster.w))
		: textureGrad(meer, (ort - netz.xy) / netz.zw, vec2(s.x / netz.z, 0.0), vec2(0.0, s.y / netz.w));
	COLOR.a = 1.0;
}
