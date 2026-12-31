shader_type spatial;
render_mode fog_disabled, unshaded, blend_mix, cull_disabled, depth_draw_never, shadows_disabled;
varying flat float fuell; varying flat float lang;
void vertex(){ fuell=UV2.x; lang=UV2.y; }
void fragment(){ // UV.x quer 0..1, UV.y laengs in Metern
	float q=abs(UV.x-0.5)*2.0; float rand=smoothstep(0.90,0.95,q);
	float pf=step(0.5,fract((UV.y+q*1.6)/3.0)); float an=step(UV.y,fuell*lang);
	float a=max(rand*0.95, mix(0.20,0.62*(0.45+0.55*pf),an));
	a*=smoothstep(0.0,1.5,UV.y)*smoothstep(lang,lang-1.5,UV.y);
	ALBEDO=COLOR.rgb*COLOR.rgb*(1.0+rand*2.2+an*pf*0.9); ALPHA=a*COLOR.a;
}
