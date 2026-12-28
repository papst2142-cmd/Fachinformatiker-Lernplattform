extends SceneTree
## Rechnet Erde bei Nacht, Milchstrasse und Morgenrot einmal als Bild. Im Spiel kostet das Weltall dadurch nur einen Bildpunkt aus einer Textur
## statt vieler Rechenschritte je Bildpunkt, und es sieht auf jedem Grafikchip gleich aus.
## Aufruf ueber werkzeuge/arkade/neustart_weltall.sh [Zieldatei]
##
## Das Bild zeigt 64 x 48 Meter der Flaeche hinter der Station (grafik/weltall.gdshader). Farbe = Wurzel aus der halben Helligkeit
## (dunkle Stufen bleiben fein, Werte bis 2 passen hinein).

const RECHNUNG := "
shader_type canvas_item;
render_mode unshaded;
float zufall(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float rausch(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(zufall(i), zufall(i + vec2(1.0, 0.0)), f.x), mix(zufall(i + vec2(0.0, 1.0)), zufall(i + vec2(1.0, 1.0)), f.x), f.y);
}
float wolke(vec2 p) { return rausch(p) * 0.5 + rausch(p * 2.1) * 0.27 + rausch(p * 4.3) * 0.15 + rausch(p * 8.7) * 0.08; }
void fragment() {
	vec2 p = (UV - 0.5) * vec2(64.0, 48.0) + vec2(0.0, 4.0);
	// Milchstrasse
	float band = exp(-pow((p.y + 13.0 + p.x * 0.35) / 7.0, 2.0));
	vec3 c = band * smoothstep(0.3, 0.75, wolke(p * 0.16 + 4.0)) * mix(vec3(0.12, 0.10, 0.26), vec3(0.34, 0.22, 0.30), wolke(p * 0.3));
	// Erde bei Nacht: Bogen von unten, Staedte, Wolken, Luftschicht; rechts daemmert der Morgen
	const float R = 60.0;
	vec2 q = p - vec2(9.0, 63.0);
	float d = length(q);
	float morgen = smoothstep(-6.0, 34.0, p.x);
	if (d < R) {
		vec2 k = vec2(atan(q.x, -q.y) * 62.0 + 14.0, (R - d) * 1.7 + pow(R - d, 1.25));
		float land = smoothstep(0.48, 0.54, wolke(k * vec2(0.085, 0.07) + 2.3));
		c = mix(vec3(0.012, 0.035, 0.085), vec3(0.03, 0.045, 0.05), land);
		float dicht = smoothstep(0.45, 0.78, wolke(k * vec2(0.22, 0.2) + 7.0));
		vec2 z = floor(k * 2.6), f = fract(k * 2.6) - 0.5;
		c += land * dicht * step(0.55, zufall(z + 1.7)) * smoothstep(0.42, 0.05, length(f)) * vec3(1.6, 1.0, 0.42);
		c += land * dicht * dicht * vec3(0.20, 0.11, 0.035);
		c = mix(c, vec3(0.09, 0.12, 0.19), smoothstep(0.52, 0.8, wolke(k * vec2(0.11, 0.19) + 21.0)) * 0.75);
		float rand = smoothstep(R - 7.0, R, d);
		c += rand * rand * mix(vec3(0.05, 0.22, 0.55), vec3(0.95, 0.55, 0.32), morgen) * (0.55 + morgen);
	} else {
		c += exp(-(d - R) * 1.1) * mix(vec3(0.08, 0.36, 0.9), vec3(1.5, 0.75, 0.35), morgen) + exp(-(d - R) * 0.28) * vec3(0.03, 0.09, 0.22) * (0.6 + morgen);
		float sonne = length(p - vec2(27.0, 5.4));
		c += vec3(1.0, 0.85, 0.6) * (exp(-sonne * 0.55) * 1.6 + 0.35 * exp(-sonne * 0.14));
	}
	COLOR = vec4(sqrt(c * 0.5), 1.0);
}"


func _initialize() -> void:
	var bild := SubViewport.new()
	bild.size = Vector2i(2048, 1536)
	bild.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	var flaeche := ColorRect.new()
	flaeche.size = bild.size
	var stoff := ShaderMaterial.new()
	stoff.shader = Shader.new()
	stoff.shader.code = RECHNUNG
	flaeche.material = stoff
	bild.add_child(flaeche)
	root.add_child(bild)
	for i in 30:
		await process_frame
	await RenderingServer.frame_post_draw
	var fehler := bild.get_texture().get_image().save_webp(OS.get_cmdline_user_args()[0], true, 0.95)
	print("WELTALL ", error_string(fehler))
	quit(0 if fehler == OK else 1)
