// Kuppel der Schilddrohne (ARK-42): wie Pings Schild, aber blau. Eckenfarbe = Lage im Dreieck (Kanten hell).
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
instance uniform float staerke = 1.0;
void fragment() {
	float k = min(COLOR.r, min(COLOR.g, COLOR.b));
	float kante = 1.0 - smoothstep(0.0, 0.07, k);
	ALBEDO = mix(vec3(0.05, 0.35, 0.9), vec3(0.45, 0.85, 1.0), kante);
	ALPHA = mix(0.18, 0.8, kante) * staerke;
}
