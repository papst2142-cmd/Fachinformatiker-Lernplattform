shader_type spatial;
render_mode fog_disabled, unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled;
uniform vec3 treffer=vec3(0.0); uniform float rund=0.0; uniform float hell=1.0; varying vec3 wp;
void vertex(){ wp=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; }
float hx(vec2 p){ p=abs(p); return max(dot(p,normalize(vec2(1.0,1.732))),p.x); }
void fragment(){
	vec2 u=UV; vec2 s=vec2(1.0,1.732); vec2 a=mod(u,s)-s*0.5,b=mod(u-s*0.5,s)-s*0.5; vec2 g=dot(a,a)<dot(b,b)?a:b;
	float w=smoothstep(0.40,0.49,hx(g)); float r=UV2.x; float d=distance(wp,treffer);
	float hit=exp(-d*0.75); float ring=exp(-pow(abs(d-2.2)*1.6,2.0));
	float e=0.05+0.30*w+smoothstep(0.86,1.0,r)*0.9+hit*(1.2+2.0*w)+ring*0.55*(0.4+w);
	if(rund>0.0) e+=rund*pow(max(0.0,1.0-abs(dot(normalize(NORMAL),VIEW))),2.5)*(0.7+1.2*w); // Kuppel: der Umriss leuchtet
	ALBEDO=mix(COLOR.rgb,vec3(1.0),hit*0.6)*e*1.3*hell; ALPHA=1.0-smoothstep(0.98,1.0,r);
}
