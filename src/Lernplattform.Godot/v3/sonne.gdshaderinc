// Weisung GP-06, Variante V3 "Godot kann mehr": echte Sonnenschatten ueber Godots eigenes Licht.
// Die Probe haengt diese Datei nur in V3 an den Shader des Spiels an (stadt.gdshader / instanz.gdshader) und schaltet
// dort "unshaded" ab. Die Farbe rechnet weiter der Spiel-Shader (ALBEDO, wie V2); Godot legt nur den Schatten der
// Sonne darueber: im Schatten wird die Flaeche um uSonneStaerke dunkler, in der Sonne bleibt sie gleich.
// Umgebungslicht und Glanz sind aus (render_mode ambient_light_disabled, specular_disabled), damit nichts anderes
// die Farbe veraendert. Nachts ist uSonneStaerke 0 (kein Schatten).
uniform float uSonneStaerke = 0.0;

void light() {
	DIFFUSE_LIGHT += vec3(mix(1.0 - uSonneStaerke, 1.0, ATTENUATION));
}
