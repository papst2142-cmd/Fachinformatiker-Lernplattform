shader_type spatial;
// Echsen-Umriss im Giftnebel: dieselbe Echse noch einmal, ohne Nebel, als geschlossener Koerper.
// cull_disabled wie das Welt-Material: der Rumpf der Echse ist andersherum gewickelt und fiele sonst weg.
// depth_prepass_alpha: nur die vorderste Flaeche bekommt Farbe (keine Ueberlagerung von Rumpf, Beinen, Stacheln).
// Ecken leicht zur Kamera geschoben, damit der Umriss nicht mit der echten Echse um die Tiefe streitet
// (gleiche Tiefe = Flimmern, Rumpf faellt stellenweise weg). Hinter Tuermen bleibt er verdeckt.
render_mode unshaded, fog_disabled, cull_disabled, depth_prepass_alpha, shadows_disabled;
uniform float deckkraft = 0.55;
uniform float vorschub = 0.06;     // Meter zur Kamera
uniform vec3 randlicht = vec3(0.55, 0.85, 0.35);
// Nur im Nebel: Mittelpunkte der Nebelwand (x, z, Radius); ausserhalb bleibt die Echse wie sonst
uniform vec3 nebel_punkte[24];
uniform int nebel_anzahl = 0;
uniform float pruef_farbe = 0.0;   // 1 = deckend Magenta fuer die Pruefung "Umriss ohne Luecken"

void vertex() {
	vec3 v = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	v += normalize(-v) * vorschub;
	POSITION = PROJECTION_MATRIX * vec4(v, 1.0);
}

void fragment() {
	// Art-Farbe schwach erhalten, Form durch Licht von oben und Randlicht
	vec3 nn = FRONT_FACING ? NORMAL : -NORMAL;
	float oben = clamp((INV_VIEW_MATRIX * vec4(nn, 0.0)).y * 0.5 + 0.5, 0.0, 1.0);
	float rand = pow(1.0 - abs(dot(nn, VIEW)), 2.0);
	vec3 grund = COLOR.rgb * mix(0.35, 0.75, oben);
	ALBEDO = mix(mix(grund, randlicht, rand * 0.6), vec3(1.0, 0.0, 1.0), pruef_farbe);
	vec3 welt = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float im_nebel = 0.0;
	for (int i = 0; i < nebel_anzahl; i++) {
		vec3 q = nebel_punkte[i];
		float d = length(welt.xz - q.xy);
		im_nebel = max(im_nebel, 1.0 - smoothstep(q.z - 0.8, q.z, d));
	}
	ALPHA = deckkraft * im_nebel;
}
