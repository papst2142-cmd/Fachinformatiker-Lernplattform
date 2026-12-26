// Pings Schild: durchsichtige Dreiecke mit hellen Kanten (Eckenfarbe = Lage im Dreieck).
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
uniform float staerke = 0.0;
void fragment() {
	float k = min(COLOR.r, min(COLOR.g, COLOR.b));
	float kante = 1.0 - smoothstep(0.0, 0.07, k);
	ALBEDO = mix(vec3(0.02, 0.7, 0.62), vec3(0.4, 1.0, 0.9), kante);
	ALPHA = mix(0.2, 0.85, kante) * staerke;
}
