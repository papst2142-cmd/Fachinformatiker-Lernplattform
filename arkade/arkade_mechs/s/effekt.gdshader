shader_type spatial;
render_mode fog_disabled, unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, shadows_disabled;
// Rauch laeuft zum Boden (y = 0) weich aus, sonst schneidet der Boden eine harte Kante hinein.
// pow nur mit max/abs/clamp davor: bei Kantenglaettung liegt UV am Rand knapp ueber 1, pow(negativ) ist auf echten Grafikkarten NaN, und
// der Glow macht daraus einen schwarzen Strich in gleissendem Licht (N2, MX-W20). Pruefung: probe.gd p_shader
// UV = Bild, UV2.x = Staerke, UV2.y = Art: 0 Glut, 1 Rauch, 2 Muendungsstern, 3 Strahl laengs, 4 Schockring
varying flat float art; varying flat float st;
float h(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
float r2(vec2 p){ vec2 i=floor(p),f=fract(p); f=f*f*(3.0-2.0*f); return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x),f.y); }
float fb(vec2 p){ return 0.5*r2(p)+0.25*r2(p*2.1+3.0)+0.125*r2(p*4.3+7.0)+0.07*r2(p*8.7); }
varying flat vec2 z; varying flat vec3 f; varying float hoch;
void vertex(){ art=INSTANCE_CUSTOM.y; st=INSTANCE_CUSTOM.x; f=COLOR.rgb; z=vec2(COLOR.a*37.0,COLOR.a*91.0); hoch=(MODEL_MATRIX*vec4(VERTEX,1.0)).y; }
void fragment(){
	vec2 p=UV*2.0-1.0; float d=length(p); vec3 c=f; float a=0.0; float e=0.0;
	int t=int(art+0.5);
	if(t==0){ e=pow(max(0.0,1.0-d),2.2)*st; a=0.0; }
	else if(t==1){ float n=fb(p*2.2+z); a=smoothstep(1.0,0.35,d+0.9*(n-0.45))*min(st,1.0)*smoothstep(0.0,0.7,hoch); c*=0.45+1.1*fb(p*2.8+z+vec2(0.0,0.35)); }
	else if(t==2){ float w=atan(p.y,p.x); float s=pow(abs(cos(w*2.5+z.x)),14.0)*0.45+0.30+0.10*fb(vec2(w*3.0+z.x,z.y)); e=pow(max(0.0,1.0-d/max(s,0.01)),2.2)*st*1.3+pow(max(0.0,1.0-d),3.0)*st*0.25; }
	else if(t==3){ e=pow(max(0.0,1.0-abs(p.x)),2.0)*st*smoothstep(0.0,0.08,UV.y)*smoothstep(1.0,0.7,UV.y); }
	else if(t==5){ float q=max(0.0,1.0-abs(p.x)); e=q*q*(3.0-2.0*q)*pow(max(0.0,1.0-UV.y),1.6)*smoothstep(0.0,0.12,UV.y)*st; }
	else { e=smoothstep(0.14,0.0,abs(d-0.8))*st; }
	ALBEDO=t==1? c*a : c*e; ALPHA=t==1? a : clamp(e*0.25,0.0,0.6)*0.0+0.001;
}
