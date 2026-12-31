shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx;
uniform sampler2D maske : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D norm : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D bilder : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D kulisse : source_color, filter_linear_mipmap_anisotropic;   // Kulisse des Hangars (ARK-104), gebacken von probe.gd kulisse
uniform float schmutz = 0.18;
uniform float kantenlicht = 0.22;
instance uniform float technik = 0.0;      // 0 = glatt, 1 = feine Fugen dazu
instance uniform float abnutzung = 0.0;    // 0 = wie neu, 1 = viel gekaempft
instance uniform int muster = 0;           // 1 Rennstreifen, 2 Splitter, 3 Zacken, 4 Verlauf, 5 halb und halb, 6 Waben
instance uniform vec4 musterfarbe : source_color = vec4(0.8,0.8,0.8,1.0);
instance uniform vec4 huelle = vec4(0.0);  // Huellschild: Farbe und Staerke
#ifdef BLASS
uniform float deckkraft = 1.0;             // nur Saeulen zwischen Kamera und eigenem Mech (arena.gd), alles andere bleibt undurchsichtig
#endif
instance uniform vec4 huelltreffer = vec4(0.0); // Ort und Staerke des letzten Treffers
varying flat float typ; varying vec3 ort; varying vec3 welt; varying vec3 wn;
void vertex(){ typ = UV2.y; ort = CUSTOM0.xyz; welt=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; wn=normalize(MODEL_NORMAL_MATRIX*NORMAL); }
float hx(vec2 p){ p=abs(p); return max(dot(p,normalize(vec2(1.0,1.732))),p.x); }
float wabe(vec2 u){ vec2 s=vec2(1.0,1.732); vec2 a=mod(u,s)-s*0.5,b=mod(u-s*0.5,s)-s*0.5; return hx(dot(a,a)<dot(b,b)?a:b); }
float zu(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
float splitter(vec3 p){ // Dreiecke in drei Toenen
	vec2 q=vec2(p.x+p.z*0.9,p.y*0.8+p.z*0.15)*0.85; q.x+=q.y*0.5; vec2 i=floor(q),f=fract(q); float o=step(f.x,f.y); return zu(i+o*17.0);
}
float mustern(vec3 p){
	if (muster==1) return smoothstep(0.018,0.0,abs(abs(p.x)-0.36)-0.17);
	if (muster==2) { float h=splitter(p); return h<0.36?1.0:(h<0.62?0.45:0.0); }
	if (muster==3) { float z=abs(fract((p.x+p.z)*0.55)-0.5)*1.1; float h=p.y*0.42+z; return step(0.62,fract(h)); }
	if (muster==4) return smoothstep(2.2,6.6,p.y+0.25*sin(p.x*3.0));
	if (muster==5) return step(p.x,0.0);
	if (muster==6) return smoothstep(0.40,0.44,wabe(vec2(p.x+p.z,p.y)*2.6))*0.9;
	return 0.0;
}
void fragment(){
	int t = int(typ+0.5);
	vec3 col = COLOR.rgb*COLOR.rgb*(COLOR.rgb*0.305+0.6822)+COLOR.rgb*0.0125; // sRGB -> linear
	if (t==4){
		vec4 b = texture(bilder, UV); if (b.a<0.5) discard;
		ALBEDO = b.rgb*col; ROUGHNESS=0.4;
	} else if (t==7){
		vec4 k = texture(kulisse, UV); if (k.a<0.5) discard;
		ALBEDO = k.rgb; ROUGHNESS=0.72; SPECULAR=0.5; RIM=kantenlicht; RIM_TINT=0.35;   // wie die gebackenen Teile (Gummi-Oberflaeche)
	} else {
		bool hauptlack = t==6; if (hauptlack) { t=0; if (muster>0) col=mix(col,musterfarbe.rgb,mustern(ort)); }
		vec2 u = UV*0.30; vec3 m = texture(maske,u).rgb;
		vec3 dp1=dFdx(VERTEX), dp2=dFdy(VERTEX); vec2 du1=dFdx(UV), du2=dFdy(UV);
		vec3 p2=cross(dp2,NORMAL), p1=cross(NORMAL,dp1);
		vec3 T=p2*du1.x+p1*du2.x, B=p2*du1.y+p1*du2.y;
		float im=inversesqrt(max(max(dot(T,T),dot(B,B)),1e-12));
		float hs=sign(dot(cross(dp1,dp2),NORMAL)); T*=hs; B*=hs;
		vec3 nm=texture(norm,u).xyz*2.0-1.0; float platt = (t==0||t==3) ? 1.0 : 0.0;
		vec3 N0=NORMAL;
		NORMAL = normalize(T*im*nm.x*platt - B*im*nm.y*platt + NORMAL);
		float r=0.34, me=0.0, cc=0.0;
		if (t==3){ float w=fwidth(UV.x+UV.y)*1.1; float s=smoothstep(0.5-w,0.5+w,abs(fract((UV.x+UV.y)*1.1)*2.0-1.0)); col = mix(vec3(0.02),vec3(0.85,0.46,0.02),s); }
		if (platt>0.5){ col *= 0.90+0.20*m.g; col *= mix(0.42,1.0,m.r); r=0.40+0.14*m.g; me=0.10; cc=0.30; AO=mix(0.6,1.0,m.r); }
		else if (t==1){ col *= 0.88+0.24*m.g; me=0.85; r=0.30+0.16*m.b; }
		else if (t==2){ r=0.72; col*=0.9+0.2*m.b; }
		else { r=0.06; me=0.2; }
		if (technik>0.0 && platt>0.5){ // zweite, feinere Lage Fugen und Schrauben
			vec2 v2=UV*0.72+vec2(0.31,0.17); vec3 n2=texture(norm,v2).xyz*2.0-1.0; float a2=texture(maske,v2).r;
			NORMAL=normalize(NORMAL+(T*im*n2.x-B*im*n2.y)*0.85*technik); col*=mix(1.0,mix(0.50,1.0,a2),technik); AO*=mix(1.0,mix(0.6,1.0,a2),technik);
		}
		else if (technik>0.0 && t==1){ vec2 v2=UV*0.95+vec2(0.11,0.47); vec3 n2=texture(norm,v2).xyz*2.0-1.0; float a2=texture(maske,v2).r;
			NORMAL=normalize(NORMAL+(T*im*n2.x-B*im*n2.y)*0.9*technik); col*=mix(1.0,mix(0.45,1.12,a2),technik); r=mix(r,r+0.10,technik); }
		if (abnutzung>0.0 && platt>0.5){ // Lack platzt an Kanten ab: erst Grundierung, dann blankes Metall
			float f1=texture(maske,UV*1.3+0.37).g, f2=texture(maske,UV*4.1+0.11).g, kr=texture(maske,UV*0.9+0.53).b;
			float k=COLOR.a+(f1-0.5)*0.45+(f2-0.5)*0.60; float g=1.16-0.34*abnutzung;
			float ab=smoothstep(g,g+0.05,k); float rand=smoothstep(g-0.10,g-0.04,k)*(1.0-ab);
			float riss=smoothstep(0.62,0.95,kr)*smoothstep(0.55,0.75,f1)*abnutzung*0.7;
			col=mix(col,vec3(0.055,0.050,0.048),rand*0.8); col=mix(col,vec3(0.46,0.45,0.43),max(ab,riss)); me=mix(me,0.85,max(ab,riss)); r=mix(r,0.36,max(ab,riss)); cc*=1.0-ab;
		}
		float dreck = schmutz*smoothstep(0.45,0.9,m.g)*(t==5?0.0:1.0);
		col = mix(col, vec3(0.10,0.08,0.06), dreck); r=mix(r,0.8,dreck);
		ALBEDO=col; ROUGHNESS=r; METALLIC=me; SPECULAR=0.5; CLEARCOAT=cc; CLEARCOAT_ROUGHNESS=0.18;
		if (UV2.x>0.0){ EMISSION=COLOR.rgb*COLOR.rgb*UV2.x; }
		else if (t!=5) { RIM=kantenlicht; RIM_TINT=0.35; }
		if (huelle.a>0.0){ // Huellschild liegt als leuchtende Haut auf dem Lack: kein zusaetzliches Netz, kein Aufruf
			vec3 an=abs(wn); vec2 q=an.x>an.z? vec2(welt.z,welt.y):vec2(welt.x,welt.y); if(an.y>0.8) q=welt.xz;
			float rd=pow(max(0.0,1.0-clamp(dot(N0,VIEW),0.0,1.0)),1.7); float w=smoothstep(0.40,0.49,wabe(q*2.1)); float hit=huelltreffer.w*exp(-distance(welt,huelltreffer.xyz)*0.9);
			EMISSION+=huelle.rgb*huelle.a*(rd*(1.2+1.4*w)+0.10+0.26*w+hit*(1.0+2.5*w)); ALBEDO=mix(ALBEDO,huelle.rgb*0.4,0.35*huelle.a);
		}
	}
#ifdef BLASS
	ALPHA=deckkraft;
#endif
}
