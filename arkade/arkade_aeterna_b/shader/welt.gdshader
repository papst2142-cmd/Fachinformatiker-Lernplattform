// Feste Teile (Felsen, Baeume, Ruinen, Bruecke, Obelisk, Insel): Farbe aus der Ecke, UV2.x = Leuchten, UV2.y = Glanz (Kristalle).
// UV.x = Stoff (0 glatt, 1 Fels, 2 Holz, 3 Laub, 4 Mauerwerk): seine Hoehen aus stoffe.png geben Zeichnung und Relief ohne ein Dreieck mehr.
// UV.y = Richtung der Maserung auf waagrechten Flaechen. Flach je Dreieck gerechnet, darum ohne Verzerrung und ohne eigene Bildkoordinaten.
shader_type spatial;
render_mode cull_disabled;
uniform sampler2D stoffe : filter_linear_mipmap, repeat_enable;
uniform float mass = 1.0;      // Groesse der Zeichnung (Insel der Missionskarte: kleiner Massstab)
const vec4 KACHEL = vec4(0.4, 0.8, 0.32, 0.55);   // Wiederholungen je Meter
const vec4 TIEFE = vec4(0.09, 0.03, 0.05, 0.035); // Hoehe des Reliefs in Metern
const vec4 KRAFT = vec4(0.9, 1.0, 1.15, 0.7);     // wie stark die Hoehen hell und dunkel zeichnen
varying vec3 wp;
varying flat vec3 quer;
varying flat vec3 hoch;
varying flat vec4 stoff;
void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 a = abs(NORMAL.y) > 0.85 ? vec3(sin(UV.y), 0.0, cos(UV.y)) : vec3(0.0, 1.0, 0.0);
	quer = normalize(cross(a, NORMAL));
	hoch = cross(NORMAL, quer);
	stoff = vec4(equal(vec4(floor(UV.x + 0.5)), vec4(1.0, 2.0, 3.0, 4.0)));
}
void fragment() {
	ALBEDO = COLOR.rgb;
	EMISSION = COLOR.rgb * UV2.x * 0.4;
	ROUGHNESS = mix(0.88, 0.18, UV2.y);
	SPECULAR = mix(0.35, 0.8, UV2.y);
	if (!FRONT_FACING) { NORMAL = -NORMAL; }
	if (dot(stoff, vec4(1.0)) > 0.0) {
		float kachel = dot(stoff, KACHEL) * mass;
		vec2 uv = vec2(dot(wp, quer), -dot(wp, hoch)) * kachel;
		float h = dot(texture(stoffe, uv), stoff);
		ALBEDO *= 1.0 + (h - 0.5) * 1.6 * dot(stoff, KRAFT);
		// Relief aus dem Gefaelle der Hoehe, nur in der Naehe: weiter weg flimmert es und ist nicht zu sehen
		float nah = clamp(1.6 + VERTEX.z * mass * 0.03, 0.0, 1.0);
		if (nah > 0.0) {
			const float SCHRITT = 1.5 / 1024.0;
			vec2 steigt = vec2(dot(texture(stoffe, uv + vec2(SCHRITT, 0.0)), stoff), dot(texture(stoffe, uv - vec2(0.0, SCHRITT)), stoff)) - h;
			steigt *= dot(stoff, TIEFE) * nah * kachel / (SCHRITT * mass);
			NORMAL = normalize(NORMAL - mat3(VIEW_MATRIX) * (quer * steigt.x + hoch * steigt.y));
		}
	}
}
