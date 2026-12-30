// Lichtkegel der Suchdrohne (ARK-40/42): UV.x 0 = linke, 1 = rechte Kante; UV.y 0 = an der Lampe, 1 = auf der Flaeche, 2 = Lichtfleck.
// lampe = Lampe (x, y), flaeche = Hoehe der Flaeche, kanten = links und rechts auf der Flaeche, alles in Weltmetern. sieht: rot statt gelb.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_add;
instance uniform vec2 lampe = vec2(0.0, 5.0);
instance uniform float flaeche = 0.0;
instance uniform vec2 kanten = vec2(-1.0, 1.0);
instance uniform float sieht = 0.0;
varying float unten;
varying float fleck;
void vertex() {
	unten = min(UV.y, 1.0);
	fleck = step(1.5, UV.y);
	float x = mix(lampe.x + mix(-0.15, 0.15, UV.x), mix(kanten.x, kanten.y, UV.x), unten);
	float y = mix(lampe.y, flaeche + 0.03, unten);
	float z = VERTEX.z * mix(0.15, 1.2, unten);
	VERTEX = (inverse(MODEL_MATRIX) * vec4(x, y, z, 1.0)).xyz;
}
void fragment() {
	vec3 c = mix(vec3(1.0, 0.85, 0.45), vec3(1.0, 0.25, 0.15), sieht);
	ALBEDO = c;
	ALPHA = fleck > 0.5 ? 0.35 : mix(0.24, 0.05, unten);
}
