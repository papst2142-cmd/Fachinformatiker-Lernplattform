shader_type fog;
// Giftnebel am PC (Forward+): die Dichte formt selbst Hoehe, wolkige Oberkante und Schwaden. Der Koerper (Box) ist nur der Rahmen.
// Alle Zeiten kommen als Spielzeit herein: in der Pause steht der Nebel.
uniform sampler3D rausch : repeat_enable, filter_linear;
uniform vec3 farbe = vec3(0.60, 0.80, 0.32);
uniform float dichte = 3.0;
uniform float staerke = 1.0;    // 0 bis 1: zieht auf und verfliegt
uniform float boden = 0.0;      // Welthoehe des Bodens unter der Wolke
uniform float hoehe = 3.5;      // mittlere Hoehe der Wand ueber dem Boden
uniform float luecken = 1.0;    // 1 = dichte Schwaden mit Luecken, 0 = geschlossener Ballen
uniform float zeit = 0.0;
uniform float glanz = 0.6;
const float FUSS = 0.6;         // Anteil der Dichte ganz unten: dort laufen die Wesen
const float HOECHSTENS = 2.4;  // Dichte je Meter, 1 m davon deckt schon neun Zehntel
const float KANTE = 0.7;        // Breite der Oberkante

void fog() {
	vec3 p = WORLD_POSITION;
	float grob = texture(rausch, p * vec3(0.06, 0.09, 0.06) + vec3(0.0, zeit * 0.01, 0.0)).r;
	float fein = texture(rausch, p * 0.23 + vec3(3.1, zeit * 0.02, 1.7)).r;
	float h = p.y - boden;
	float top = staerke * hoehe * (0.55 + 0.9 * grob) + (fein - 0.5) * 1.2;
	float form = 1.0 - smoothstep(top - KANTE, top, h);
	// rund wie die Wirkung der Wolke, der Rand vom Rauschen ausgefranst
	float rand = 1.0 - smoothstep(0.45, 1.0, length(UVW.xz - 0.5) * 2.0 + (fein - 0.5) * 0.8);
	float wolke = smoothstep(0.25, 0.75, fein * 0.6 + grob * 0.6);
	float unten = FUSS + (1.0 - FUSS) * smoothstep(0.5, 2.2, h);
	float gap = texture(rausch, p * vec3(0.11, 0.08, 0.11) + vec3(7.3, zeit * 0.02, 2.9)).r;
	float schwade = mix(1.0, smoothstep(0.50, 0.62, gap), luecken);
	// Godot begrenzt das Eigenlicht je Nebelzelle: ueber HOECHSTENS kaeme nur noch Dichte dazu und der Kern wuerde grau
	DENSITY = min(staerke * dichte * form * rand * unten * (0.25 + 0.75 * schwade) * (0.35 + 0.9 * wolke), HOECHSTENS);
	ALBEDO = farbe;
	// Eigenlicht nach der Dichte: Godot rechnet beides getrennt, ein dichter Nebel mit festem Licht wuerde dunkel wie Rauch
	float kuppe = clamp(h / max(top, 0.1), 0.0, 1.0);
	EMISSION = farbe * DENSITY * glanz * (0.5 + 0.5 * kuppe) * (0.55 + 0.85 * smoothstep(0.35, 0.65, mix(fein, gap, 0.4)));
}
