shader_type spatial;
render_mode cull_disabled;
uniform sampler2D b : source_color, filter_linear_mipmap;
void fragment(){ vec4 c=texture(b,UV); if(c.a<0.5) discard; float hell=step(0.93,min(c.r,min(c.g,c.b))); ALBEDO=c.rgb*0.8; ROUGHNESS=0.9; EMISSION=vec3(1.0,0.95,0.8)*hell*3.0; }
