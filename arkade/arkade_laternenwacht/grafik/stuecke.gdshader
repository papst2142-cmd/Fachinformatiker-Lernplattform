shader_type spatial;
// Seelen und Funken in einem Zeichenaufruf: das Netz enthaelt beide Formen (Nummer in UV.x), jedes Stueck zeigt nur seine.
// Angabe je Stueck: x = Nummer der Form.
render_mode unshaded;

uniform float staerke = 1.6;

void vertex() {
	COLOR.rgb = pow(COLOR.rgb, vec3(2.2));
	if (abs(UV.x - INSTANCE_CUSTOM.x) > 0.5) {
		VERTEX = vec3(0.0);
	}
}

// Gerechnet wird immer in Lichtwerten. OpenGL erwartet die Farbe am Ende aber in Bildschirmwerten und rechnet sie selbst zurueck:
// ohne diese Zeile waere dort alles fast schwarz.
vec3 ausgeben(vec3 licht, bool bildschirm) {
	return bildschirm ? pow(max(licht, vec3(0.0)), vec3(1.0 / 2.2)) : licht;
}

void fragment() {
	ALBEDO = ausgeben(COLOR.rgb * staerke, OUTPUT_IS_SRGB);
}
