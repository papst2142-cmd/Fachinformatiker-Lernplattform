// Haut der Wesen fuers Bild (den Schatten wirft wesen.gdshader). Voll deckend, aber in der Reihe der durchsichtigen Dinge: so kommt sie nach dem
// Giftnebel der Tablets und vor Funken und Rauch. Die Tiefe schreibt sie selbst, darum verdecken sich die Wesen richtig.
shader_type spatial;
render_mode cull_disabled, depth_draw_always, blend_mix;
#include "wesen.gdshaderinc"
#include "nebel.gdshaderinc"
void fragment() {
	FOG = nebel_davor((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD);
	// mitten im Nebel zeigt der schon das Gift: dort behaelt das Wesen seine Farbe, sonst waere es gruen in gruen
	ALBEDO = haut(COLOR.rgb, lage.y * (1.0 - FOG.a / NEBEL_ANTEIL));
	EMISSION = COLOR.rgb * UV2.x * 0.4;
	ROUGHNESS = mix(0.88, 0.18, UV2.y);
	SPECULAR = mix(0.35, 0.8, UV2.y);
	ALPHA = 1.0;
}
