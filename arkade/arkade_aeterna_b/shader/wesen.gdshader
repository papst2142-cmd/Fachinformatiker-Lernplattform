shader_type spatial;
render_mode cull_disabled;
#include "wesen.gdshaderinc"
void fragment() {
	ALBEDO = haut(COLOR.rgb);
	EMISSION = COLOR.rgb * UV2.x * 0.4 + vec3(lage.z * 0.08);
	ROUGHNESS = mix(0.88, 0.18, UV2.y);
	SPECULAR = mix(0.35, 0.8, UV2.y);
	if (!FRONT_FACING) { NORMAL = -NORMAL; }
}
