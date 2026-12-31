shader_type spatial;
uniform sampler2D d : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D nn : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D r : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D maske : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float gr = 0.16; uniform vec3 ton : source_color = vec3(1.0); uniform float nass = 0.0; uniform int art = 0; uniform bool wand = false;
varying vec3 wp; varying vec3 wn;
void vertex(){ wp=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; wn=normalize(MODEL_NORMAL_MATRIX*NORMAL); TANGENT=vec3(1,0,0); BINORMAL=vec3(0,0,-1); }
void fragment(){
	vec2 u=wp.xz*gr; if (wand && abs(wn.y)<0.7) u = (abs(wn.x)>abs(wn.z)? vec2(wp.z,-wp.y): vec2(wp.x,-wp.y))*gr;
	vec3 g=texture(maske,wp.xz*0.021).rgb; vec3 g2=texture(maske,wp.xz*0.13).rgb;
	vec3 c=mix(texture(d,u).rgb,texture(d,u*0.37+0.4).rgb,0.35)*ton*(0.72+0.5*g.g);
	float ro=texture(r,u).r; float linie=0.0;
	float R=length(wp.xz);
	if (art==1){ // Arena: Ringe, Mittellinie, Schleifspuren
		linie=max(step(abs(R-9.0),0.16),step(abs(R-25.0),0.22)); linie=max(linie,step(abs(wp.x),0.12)*step(R,25.0)*step(9.0,R));
		linie*=smoothstep(0.75,0.5,g2.g);
		c*=1.0-0.45*smoothstep(0.55,0.85,texture(maske,wp.xz*vec2(0.012,0.05)+0.2).g);
	} else if (art==2){ // Hangar: Hebebuehne mit gelbem Ring
		float a=atan(wp.x,wp.z); float s=step(0.5,fract(a*12.0/3.14159));
		if (R>6.2&&R<6.8){ c=mix(c,mix(vec3(0.02),vec3(0.75,0.40,0.02),s),0.85*smoothstep(0.85,0.55,g2.g)); }
		linie=step(abs(abs(wp.x)-9.5),0.10)*smoothstep(0.8,0.5,g2.g);
	}
	c=mix(c,vec3(0.75,0.72,0.62),linie*0.75);
	ALBEDO=c; float p=nass*smoothstep(0.35,0.75,g.g); ROUGHNESS=mix(ro,0.12,p); ALBEDO*=mix(1.0,0.6,p); SPECULAR=0.5;
	if(!wand){ NORMAL_MAP=texture(nn,u).rgb; NORMAL_MAP_DEPTH=mix(1.0,0.15,p);} 
}
