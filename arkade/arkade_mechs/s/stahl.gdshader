shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx;
uniform sampler2D maske : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D norm : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D bilder : source_color, filter_linear_mipmap_anisotropic;
uniform float schmutz = 0.18;
uniform float kantenlicht = 0.22;
varying flat float typ;
void vertex(){ typ = UV2.y; }
void fragment(){
	int t = int(typ+0.5);
	vec3 col = COLOR.rgb*COLOR.rgb*(COLOR.rgb*0.305+0.6822)+COLOR.rgb*0.0125; // sRGB -> linear
	if (t==4){
		vec4 b = texture(bilder, UV); if (b.a<0.5) discard;
		ALBEDO = b.rgb*col; ROUGHNESS=0.4;
	} else {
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
		float dreck = schmutz*smoothstep(0.45,0.9,m.g)*(t==5?0.0:1.0);
		col = mix(col, vec3(0.10,0.08,0.06), dreck); r=mix(r,0.8,dreck);
		ALBEDO=col; ROUGHNESS=r; METALLIC=me; SPECULAR=0.5; CLEARCOAT=cc; CLEARCOAT_ROUGHNESS=0.18;
		if (UV2.x>0.0){ EMISSION=COLOR.rgb*COLOR.rgb*UV2.x; }
		else if (t!=5) { RIM=kantenlicht; RIM_TINT=0.35; }
	}
}
