shader_type spatial;
// Kulisse (nie Spielfiguren oder Gegner, Weisung ARK-104): Farben je Ecke wie stoff.gdshader, dazu Fels, Haustein, Metall oder Eis aus einem
// gemeinsamen Bild (bilder/stoffe.png, je Kanal eine Oberflaeche). Alle Netze sind kantig: die Richtung der Flaeche sagt, von wo das Bild daraufliegt,
// so braucht kein Modell eigene Bildkoordinaten und ein Blick ins Bild genuegt. UV.x = leuchtet selbst, UV.y = schwingt im Wasser.
render_mode specular_disabled, diffuse_lambert, shadows_disabled, cull_back;

uniform sampler2D bild : filter_linear_mipmap, repeat_enable;
// welcher Kanal gilt, wie viele Meter das Bild breit ist und wie kraeftig es ist
uniform vec4 kanal = vec4(1.0, 0.0, 0.0, 0.0);
uniform float breit = 4.0;
uniform float kraft = 1.6;
// am Fuss dunkler, wo das Stueck im Grund steckt (0 = aus)
uniform float fuss = 0.35;
// wie stark der Ort des Stuecks das Bild verschiebt, damit nicht alle gleich aussehen (0 = es laeuft ueber aneinanderliegende Stuecke durch)
uniform float streuen = 0.37;

// mehrere Modelle in einem Netz (Schar.Gemeinsam): jedes Stueck zeigt nur das Modell, dessen Nummer es traegt
uniform bool gemeinsam = false;

varying vec2 lage;
varying float schatten;

void vertex() {
	vec3 ort = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	vec3 p = VERTEX * vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
	vec3 a = abs(NORMAL);
	lage = (a.y >= a.x && a.y >= a.z ? p.xz : (a.x >= a.z ? p.zy : p.xy)) / breit + fract(ort.xz * streuen);
	float hoch = (MODEL_MATRIX * vec4(VERTEX, 1.0)).y - ort.y;
	schatten = 1.0 - fuss * (1.0 - smoothstep(0.0, 1.3, hoch));
	VERTEX.x += sin(TIME * 1.1 + ort.x * 0.7 + ort.z + VERTEX.y * 1.1) * UV.y * 0.22;
	if (gemeinsam && UV2.x != INSTANCE_CUSTOM.x) {
		VERTEX = vec3(0.0);
	}
	if (!OUTPUT_IS_SRGB) {
		COLOR.rgb = pow(COLOR.rgb, vec3(2.2));
	}
}

void fragment() {
	float muster = dot(texture(bild, lage), kanal);
	float hell = schatten * max(0.0, 1.0 + (muster - 0.5) * kraft);
	// die Helligkeit des Bildes gilt in Bildschirmfarben, sonst waere sie mit Vulkan schwaecher
	ALBEDO = COLOR.rgb * (OUTPUT_IS_SRGB ? hell : pow(hell, 2.2));
	EMISSION = COLOR.rgb * UV.x * COLOR.a;
	ROUGHNESS = 1.0;
}
