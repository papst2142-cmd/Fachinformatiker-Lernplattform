shader_type spatial;
// Fische: Farben wie stoff.gdshader, dazu die eigene Schwimmbewegung aus einer Tabelle (Spalte UV.x = Ecke, Zeile = Augenblick).
// COLOR.a je Stueck = Versatz in der Bewegung, damit nicht alle im Takt schwimmen.
render_mode specular_disabled, diffuse_lambert, shadows_disabled, cull_back;

uniform highp sampler2D bewegung : filter_nearest, repeat_disable;
uniform float dauer = 1.29;

void vertex() {
	int zeilen = textureSize(bewegung, 0).y;
	float t = fract(TIME / dauer + COLOR.a) * float(zeilen);
	int spalte = int(UV.x + 0.5);
	int zeile = min(int(t), zeilen - 1);
	VERTEX = mix(texelFetch(bewegung, ivec2(spalte, zeile), 0).xyz, texelFetch(bewegung, ivec2(spalte, (zeile + 1) % zeilen), 0).xyz, fract(t));
	if (!OUTPUT_IS_SRGB) {
		COLOR.rgb = pow(COLOR.rgb, vec3(2.2));
	}
}

void fragment() {
	ALBEDO = COLOR.rgb;
	ROUGHNESS = 1.0;
}
