shader_type spatial;
// Kabel: hinter dem Signal leuchtet es, davor ist es dunkel.
render_mode specular_disabled, diffuse_lambert, shadows_disabled, cull_back;

uniform float signal = 0.0;
uniform float grundlicht = 0.0;
uniform vec3 dunkel : source_color = vec3(0.13, 0.16, 0.19);
uniform vec3 hell : source_color = vec3(0.13, 0.86, 0.98);
varying float meter;

void vertex() {
	meter = (MODEL_MATRIX * vec4(VERTEX, 1.0)).x;
}

void fragment() {
	float an = 1.0 - smoothstep(signal - 0.4, signal, meter);
	float welle = 0.82 + 0.18 * sin(meter * 1.6 - TIME * 6.0);
	ALBEDO = mix(dunkel, hell * 0.6, an);
	EMISSION = hell * an * welle * 0.75 + vec3(0.55, 0.72, 0.85) * grundlicht * (1.0 - an);
	ROUGHNESS = 1.0;
}
