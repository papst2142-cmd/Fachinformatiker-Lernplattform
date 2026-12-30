shader_type canvas_item;
// Pixel-Optik: das Bild ist schon klein berechnet, hier kommen die wenigen Farbstufen mit Punktraster dazu.
uniform float stufen = 14.0;

float raster(ivec2 p) {
	const float m[16] = float[16](0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0);
	return (m[(p.y % 4) * 4 + (p.x % 4)] + 0.5) / 16.0 - 0.5;
}

void fragment() {
	vec2 groesse = vec2(textureSize(TEXTURE, 0));
	vec3 c = texture(TEXTURE, UV).rgb;
	c = floor(c * stufen + 0.5 + raster(ivec2(UV * groesse)) * 0.7) / stufen;
	COLOR = vec4(c, 1.0);
}
