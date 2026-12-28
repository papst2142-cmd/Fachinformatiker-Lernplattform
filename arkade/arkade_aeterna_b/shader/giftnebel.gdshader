shader_type fog;
// Giftnebelwand: die Dichte formt selbst Hoehe, wolkige Oberkante und Schwaden.
// Der Koerper (Box) ist nur der Rahmen; Rand und Kante entstehen hier.
uniform sampler3D rausch : repeat_enable, filter_linear;
uniform vec3 farbe = vec3(0.55, 0.70, 0.30);
uniform float dichte = 3.0;
uniform float boden = 0.0;      // Weltboden unter dem Koerper
uniform float hoehe = 3.5;      // mittlere Wandhoehe ueber dem Boden
uniform float kante = 0.7;      // Breite der Oberkante (klein = scharf)
uniform float luecken = 1.0;    // 1 = dichte Schwaden mit Luecken, 0 = gleichmaessig (Gegenprobe AEB-8/8a)
uniform float fuss = 0.05;      // Dichte-Anteil in Echsenhoehe
uniform float leucht = 1.0;     // Eigenleuchten (Gegenprobe AEB-8a: 0.37)

void fog() {
	vec3 p = WORLD_POSITION;
	float grob = texture(rausch, p * vec3(0.06, 0.09, 0.06) + vec3(0.0, TIME * 0.01, 0.0)).r;
	float fein = texture(rausch, p * 0.23 + vec3(3.1, 0.0, 1.7)).r;
	float h = p.y - boden;
	// unruhige Oberkante: Hoehe schwankt mit grobem Rauschen, Schwaden mit feinem
	float top = hoehe * (0.55 + 0.9 * grob) + (fein - 0.5) * 1.2;
	float form = 1.0 - smoothstep(top - kante, top, h);
	// nur zu den Seiten duenner (UVW 0..1 im Koerper); Boden und Oberkante formt die Hoehe, nicht der Kasten
	vec2 seite = min(UVW.xz, 1.0 - UVW.xz);
	float rand = smoothstep(0.0, 0.35, seite.x) * smoothstep(0.0, 0.35, seite.y);
	float wolke = smoothstep(0.25, 0.75, fein * 0.6 + grob * 0.6);
	// am Boden duenner, damit Echsen als Umriss erkennbar bleiben; die Wand steht darueber
	float unten = fuss + (1.0 - fuss) * smoothstep(0.5, 2.2, h);
	// Schwaden: feines Rauschen (1,5-3 m) trennt dichte Ballen von klaren Luecken
	float gap = texture(rausch, p * vec3(0.11, 0.08, 0.11) + vec3(7.3, TIME * 0.02, 2.9)).r;
	float schwade = mix(1.0, smoothstep(0.50, 0.62, gap), luecken);
	DENSITY = dichte * form * rand * unten * schwade * (0.35 + 0.9 * wolke);
	ALBEDO = farbe;
	// unten etwas Eigenglanz (Gift), oben nur Sonnenlicht
	EMISSION = leucht * farbe * (0.45 + 1.20 * clamp(h / max(top, 0.1), 0.0, 1.0)) * (0.3 + 0.9 * wolke) * form * rand * mix(1.0, 0.25 + 0.75 * schwade, luecken);
}
