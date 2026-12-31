shader_type spatial;
render_mode fog_disabled, unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled;
void fragment(){ float q=max(0.0,1.0-abs(UV.x*2.0-1.0)); float a=q*q*(3.0-2.0*q)*pow(max(0.0,1.0-UV.y),1.6); ALBEDO=COLOR.rgb*a; }
