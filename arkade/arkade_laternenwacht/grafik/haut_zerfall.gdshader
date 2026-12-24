shader_type spatial;
// Eigene Figuren (Krieger, Daemonen, Platzhalter-Held): Farbe aus den Ecken, Deckung der Ecke = wie stark die Stelle glueht.
render_mode specular_disabled;

uniform vec3 rand : source_color = vec3(1.0);
uniform float treffer = 0.0;
uniform float gluehen = 0.0;

uniform float zerfall = 0.0;
varying vec3 stelle;

float korn(vec3 p) {
	return fract(sin(dot(p, vec3(12.9898, 78.233, 37.719))) * 43758.5453);
}

void vertex() {
	stelle = VERTEX;
	COLOR.rgb = pow(COLOR.rgb, vec3(2.2));
}

// Eigene Fassung nur fuer Zerfallende: "discard" kostet auf dem Tablet die fruehe Tiefenpruefung, darum nie in der normalen Haut.
void fragment() {
	float k = korn(floor(stelle * 26.0)) * 0.85 + 0.15 * fract(stelle.y);
	if (k < zerfall) {
		discard;
	}
	float rest = smoothstep(zerfall + 0.22, zerfall, k);
	ALBEDO = COLOR.rgb * (1.0 - zerfall * 0.7);
	ROUGHNESS = 1.0;
	EMISSION = COLOR.rgb * COLOR.a * (1.4 - zerfall) + rand * rest * 2.2 + vec3(1.0, 0.85, 0.7) * treffer * 0.9;
}
