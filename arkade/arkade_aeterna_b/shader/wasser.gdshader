// Fluss: Wellen und Schaum aus wellen.png, zwei Lagen verschieden schnell mit der Stroemung. UV = quer und laengs in Metern (level.gd).
// Das Ufer liegt rund 1,85 m neben der Mitte (gelaende.gd), dort liegt der Schaum.
shader_type spatial;
render_mode depth_draw_always, blend_mix;
uniform vec3 farbe : source_color = vec3(0.10, 0.45, 0.55);
uniform vec3 tief : source_color = vec3(0.02, 0.22, 0.36);
uniform sampler2D wellen : filter_linear_mipmap, repeat_enable;
void fragment() {
	vec3 b = texture(wellen, UV.yx * vec2(0.11, 0.2) + vec2(-TIME * 0.035, TIME * 0.02)).rgb;
	vec3 a = texture(wellen, UV * vec2(0.17, 0.13) + vec2(0.0, -TIME * 0.06) + (b.xy - 0.5) * 0.09).rgb;   // die eine Lage verzieht die andere
	vec2 n = a.xy + b.yx - 1.0;
	float mitte = 1.0 - smoothstep(0.9, 2.1, abs(UV.x));
	NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(n.x * 0.35, 0.0, n.y * 0.35, 0.0)).xyz);
	float netz = smoothstep(0.25, 1.0, a.z) * (0.35 + b.x);
	float ufer = smoothstep(0.75, 1.0, 1.0 - mitte + a.z * 0.45 + b.y * 0.2 - 0.27);
	float schaum = clamp(netz * 0.36 + ufer * 0.5, 0.0, 1.0);
	float rand = pow(1.0 - abs(dot(NORMAL, VIEW)), 3.0);
	ALBEDO = mix(mix(farbe, tief, mitte * 0.75 + n.x * 0.5), vec3(0.9, 0.98, 1.0), schaum);
	ALPHA = clamp(0.72 + 0.16 * mitte + 0.2 * rand + schaum * 0.3, 0.0, 1.0);
	ROUGHNESS = mix(0.08, 0.7, schaum);
	SPECULAR = 0.8;
	EMISSION = farbe * 0.1;
}
