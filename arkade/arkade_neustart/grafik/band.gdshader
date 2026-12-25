// Laufendes Foerderband: dunkler Gummi mit hellen Pfeilen in Laufrichtung. weg = zurueckgelegter Weg (m), damit es in der Pause steht.
shader_type spatial;
uniform float weg = 0.0;
uniform float tempo = 1.0;
varying vec3 ort_w;
void vertex() { ort_w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	float r = sign(tempo);
	float x = (ort_w.x - weg) * r;
	float rille = smoothstep(0.42, 0.5, abs(fract(ort_w.x - weg) * 2.0 - 1.0) * 0.5);
	float pfeil = abs(fract((x + abs(ort_w.z) * 0.9) / 2.0) - 0.5) * 2.0;
	float an = smoothstep(0.62, 0.7, pfeil) * step(abs(ort_w.z), 1.45);
	ALBEDO = mix(vec3(0.035, 0.037, 0.045), vec3(0.62, 0.38, 0.03), an) * (1.0 - 0.35 * rille);
	ROUGHNESS = 0.8;
}
