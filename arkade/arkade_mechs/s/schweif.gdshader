shader_type spatial;
render_mode fog_disabled, unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled;
// Schweif des Laserschwerts: UV.x = 0 nahe der Hand, 1 Spitze; UV.y = 0 altes Ende, 1 an der Klinge
void fragment(){
	float a=pow(max(0.0,UV.y),1.6)*smoothstep(0.0,0.5,UV.x)*smoothstep(1.0,0.96,UV.x); float rand=smoothstep(0.80,0.95,UV.x)*pow(max(0.0,UV.y),1.2);
	ALBEDO=COLOR.rgb*a*0.9+vec3(0.75,0.95,1.0)*rand*a*1.6;
}
