// Weltall hinter der Station (eine Flaeche, wandert mit der Kamera): Sterne gerechnet, davor Erde bei Nacht, Milchstrasse und Morgenrot aus einem
// fertigen Bild (werkzeuge/arkade/neustart_weltall.gd). Die Sterne ziehen langsam vorbei, die Erde ist so weit weg, dass sie stehen bleibt.
shader_type spatial;
render_mode unshaded, fog_disabled;
uniform sampler2D bild : filter_linear_mipmap, repeat_disable;
uniform float weg = 0.0;
float zufall(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
void fragment() {
	vec2 flaeche = (UV - 0.5) * vec2(160.0, 80.0);
	vec2 p = flaeche + vec2(weg, 0.0);
	vec3 c = mix(vec3(0.004, 0.008, 0.03), vec3(0.012, 0.02, 0.07), UV.y);
	vec2 z = floor(p * 0.9), f = fract(p * 0.9);
	float w = zufall(z);
	vec2 s = vec2(zufall(z + 3.1), zufall(z + 7.7)) * 0.7 + 0.15;
	c += step(0.86, w) * smoothstep(0.09, 0.02, distance(f, s)) * (0.35 + 0.65 * zufall(z + 5.0)) * vec3(0.85, 0.92, 1.0);
	// das Bild zeigt 64 x 48 Meter, vier Meter unter der Mitte
	vec3 fern = texture(bild, (flaeche - vec2(0.0, 4.0)) / vec2(64.0, 48.0) + 0.5).rgb;
	ALBEDO = c * step(60.0, distance(flaeche, vec2(9.0, 63.0))) + fern * fern * 2.0;
}
