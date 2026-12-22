namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Schritt 2): Shader-Quellen der Stadt als Teil der Engine. Reiner Umzug aus
/// <c>src/Lernplattform.App/Spiel/StadtFlaeche.Shader.cs</c> (Kopf, Autos, Quellen, Kacheln, Jahreszeit-Konstanten) und
/// <c>StadtFlaeche.Instanzen.cs</c> (Ecken-Shader der Saetze, Laubformen); Text der Shader unveraendert. Statt der Avalonia-Version
/// stehen Haupt- und Nebennummer der GL-Version da. Nutzer: die alte Zeichenflaeche (bis A 1.68.0) und der Godot-Erzeuger
/// (<c>werkzeuge/godot/erzeuger</c>, vorher per Reflexion aus Lernplattform.App).
/// </summary>
public static class StadtShaderQuellen
{
    /// <summary>
    /// Kopf eines Shaders. Patch A 0.75.1 (Sammelliste 340, Pixelfehler Tab A8 mit Mali-G52): unter OpenGL ES rechnet der
    /// Ecken-Shader mit <c>highp</c> (32 Bit). Bis A 0.75.0 stand <c>precision mediump float;</c> auch vor dem Ecken-Shader;
    /// ein Mali-Chip rechnet mediump wirklich mit 16 Bit (10 Bit Mantisse), eine Weltkoordinate um 100 liegt dann bis
    /// 2^6 x 2^-10 = 0,0625 daneben, lange Flaechen der Stadt (Strassen, Kreisverkehr, Teich) zerfallen in Scherben.
    /// Der Pixel-Shader bleibt mediump (Farben, nichts an Lagen). Am PC (Desktop-GLSL) aendert sich nichts.
    /// </summary>
    public static string Kopf(bool es, int major, int minor, bool ecke) =>
        es ? (ecke ? "#version 300 es\nprecision highp float;\n" : "#version 300 es\nprecision mediump float;\n")
        : major > 3 || (major == 3 && minor >= 3) ? "#version 330 core\n" : "#version 150\n";

    /// <summary>
    /// Weisung P8-14b: alle Autos in einem Netz und einem Zeichenaufruf. Jede Ecke traegt die Nummer ihres Autos
    /// (aNummer), die Lage jedes Autos kommt je Bild aus dem Feld uAutos.
    /// </summary>
    private const string AutoEcke = """
        in vec3 aOrt;
        in vec3 aNormale;
        in vec3 aFarbe;
        in float aNummer;
        uniform mat4 uSichtProj;
        uniform mat4 uAutos[16];
        out vec3 vFarbe;
        out vec3 vNormale;
        out vec3 vWelt;
        void main() {
            mat4 lage = uAutos[int(aNummer + 0.5)];
            vWelt = (lage * vec4(aOrt, 1.0)).xyz;
            gl_Position = uSichtProj * vec4(vWelt, 1.0);
            vNormale = (lage * vec4(aNormale, 0.0)).xyz;
            vFarbe = aFarbe;
        }
        """;

    /// <summary>
    /// Patch A 0.75.1: ganze Quelltexte (Kopf plus Rumpf) von Ecken- und Pixel-Shader, wie sie der Treiber bekommt (Tests pruefen
    /// den Kopf je Art). A 1.51.0 (Lauf 1447): <paramref name="ohneTex"/> = Zeichnung ohne Grafikkarte (dort nie Texturen,
    /// <c>Grafikstufen.TexturenErlaubt</c>): die Texturteile fallen schon beim Uebersetzen weg (<c>OHNE_TEX</c>), das Bild ist
    /// gleich, weil sie dort nie laufen; ANGLE am PC ohne Grafikkarte brauchte fuer den vollen Shader 1218 statt 149 ms je Oeffnen.
    /// </summary>
    /// <remarks>
    /// A 1.53.1 (Weisung P12-695, Lenovo GPU): <paramref name="jz"/> = Jahreszeit fest im Pixel-Shader (0 Fruehling, 1 Sommer, 2 Herbst,
    /// 3 Winter, <c>StadtFlaeche.Jahreszeitnummer</c>); vorher ein Uniform (uJz), dann blieb der Code aller Jahreszeiten im Programm.
    /// </remarks>
    public static (string Ecke, string Pixel) Quellen(bool es, int major, int minor, bool autos = false, bool instanzen = false, bool ohneTex = false, int jz = 1,
        ShaderTeil teil = ShaderTeil.Voll)
    {
        if (jz is < 0 or > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(jz));
        }
        if (teil != ShaderTeil.Voll && (autos || ohneTex))
        {
            // B-08 (B3): Teilprogramme gibt es nur fuer Stadt und Saetze mit Texturteilen
            throw new ArgumentOutOfRangeException(nameof(teil));
        }
        var ecke = autos ? AutoEcke : instanzen ? InstanzEcke : """
            in vec3 aOrt;
            in vec3 aNormale;
            in vec3 aFarbe;
            uniform mat4 uMvp;
            uniform mat4 uModell;
            out vec3 vFarbe;
            out vec3 vNormale;
            out vec3 vWelt;
            void main() {
                gl_Position = uMvp * vec4(aOrt, 1.0);
                vWelt = (uModell * vec4(aOrt, 1.0)).xyz;
                vNormale = (uModell * vec4(aNormale, 0.0)).xyz;
                vFarbe = aFarbe;
            }
            """;
        var pixel = """
            in vec3 vFarbe;
            in vec3 vNormale;
            in highp vec3 vWelt;
            uniform float uHell;
            uniform float uDurch;
            uniform float uTag;
            uniform float uTonR;
            uniform float uTonG;
            uniform float uTonB;
            uniform float uNacht;
            uniform float uAugeX;
            uniform float uAugeY;
            uniform float uAugeZ;
            uniform float uDunst;
            uniform float uDunstVon;
            uniform float uDunstBis;
            uniform float uDunstR;
            uniform float uDunstG;
            uniform float uDunstB;
            uniform mediump sampler2DArray uTexFarbe;
            uniform mediump sampler2DArray uTexTiefe;
            uniform float uTexAn;
            uniform float uTiefeAn;
            uniform highp float uMeter;
            uniform mediump sampler2D uSchatten;
            uniform highp vec4 uSchattenRahmen;
            uniform float uSchattenAn;
            uniform float uWasserAn;
            uniform highp float uZeit;
            uniform float uKarteAn;
            uniform highp vec4 uKarteRahmen;
            uniform mediump sampler2D uBodenKarte;
            uniform highp vec4 uLampen[22];
            //KACHELN
            out vec4 fFarbe;
            // A 1.51.0 Herbst V3 Bunt (Entwurf P12-603): einzelne Blaetter der Laub-Kachel zeigen, deren Rang (Gruen der Maske)
            // unter der Dichte der Bodenkarte liegt; R der Maske = Deckung, B = Schattensaum
            #ifndef OHNE_TEX
            // A 1.52.0 GPU-Fix F1 (Weisung P12-660/684): Normal-Maps nur in der Naehe; ab 30 m weich ausblenden, ab 40 m gar nicht
            // mehr lesen (spart je Pixel bis zu drei Textur-Abrufe; aus der Ferne ist die Feinstruktur ohnehin nicht zu sehen)
            float tiefeGewicht() {
                if (uTiefeAn < 0.5) { return 0.0; }
                highp float d = distance(vec3(uAugeX, uAugeY, uAugeZ), vWelt) / uMeter;
                return 1.0 - smoothstep(30.0, 40.0, d);
            }
            vec3 hlaub(vec3 tf, highp vec2 w, float dl) {
                if (dl <= 0.003) { return tf; }
                highp vec2 lu = w / (uKachel[cLaub] * uMeter);
                vec3 m = texture(uTexFarbe, vec3(lu, float(cLaubMaske))).rgb;
                float zeigen = smoothstep(m.g - 0.015, m.g + 0.015, dl);
                float deck = clamp((m.r - 0.3) * 2.5, 0.0, 1.0) * zeigen;
                tf *= 1.0 - 0.35 * m.b * zeigen * (1.0 - deck);
                return mix(tf, texture(uTexFarbe, vec3(lu, float(cLaub))).rgb, deck);
            }
            #endif
            void main() {
                // halb durchsichtig ohne Mischen: jedes zweite Pixel faellt weg (Schachbrett)
                if (uDurch > 0.5 && mod(floor(gl_FragCoord.x) + floor(gl_FragCoord.y), 2.0) < 0.5) {
                    discard;
                }
                vec3 licht = normalize(vec3(0.35, 0.85, 0.45));
                vec3 nn = normalize(vNormale);
                // Welle G5a: Materialmarke +16 * (Schicht + 1) auf Gruen (Texturen.Marke) zuerst abziehen, auch ohne Texturen
                vec3 roh = vFarbe;
                int mat = -1;
                if (roh.g > 15.5) { float m = floor(roh.g / 16.0); roh.g -= 16.0 * m; mat = int(m) - 1; }
                // GU-45q: Fassadenfarbe gewaehlt (Texturen.FassadeGewaehlt): Farbe mit Wandstruktur. Nur Waende: Laub und
                // Tannen tragen hier ihre Lage im Baum (bis 12,5, GU-45v)
                bool fassadeGewaehlt = mat >= cWandVon && mat <= cWandBis && roh.g > 7.5;
                if (fassadeGewaehlt) { roh.g -= 8.0; }
                // A 1.51.0 Jahreszeiten (nur mit Texturen; ohne Grafikkarte bleiben die Farben wie bisher): Wiese im Fruehling
                // Grass008, im Winter Schnee; Daecher im Winter ganz Schnee (Weisung P12-610); Wasser mit Wellen, im Winter Eis
                // A 1.53.1 (Weisung P12-695, Lenovo GPU): die Jahreszeit ist fest im Programm (je Jahreszeit ein Programm, JZ), der
                // Uebersetzer laesst den Code der anderen Jahreszeiten weg; gleiche Rechnung, gleiches Bild
                const int jz = JZ;
                #ifdef OHNE_TEX
                bool mitTex = false;
                #else
                bool mitTex = uTexAn > 0.5;
                #endif
                float nass = 0.0;
                bool eis = false;
                bool wasser = false;
                #ifndef OHNE_BODEN
                if (mat == cWasserMarke) { if (jz == 3 && mitTex) { mat = cEis; eis = true; } else { mat = -1; wasser = mitTex && uWasserAn > 0.5; } }
                #endif
                int basis = mat;
                bool dach = basis == cBitumen || (basis >= cZiegelVon && basis <= cZiegelBis) || basis == cDachMarke;
                #ifndef OHNE_BODEN
                if (mat == uBodenGras) { if (jz == 0) { mat = cWieseFruehling; } else if (jz == 3) { mat = cSchneeBoden; } }
                #endif
                if (mat == cDachMarke) { mat = -1; }
                if (dach && jz == 3) { mat = cSchneeDach; }
                // Welle G5b (Uferrand b): zweite Marke auf Blau = Textur aussen + 0,5 + 7 * Anteil (verlaeuft ueber das Dreieck);
                // ohne Texturen Blau = 0,72 * Gruen (Kies und Wiese)
                int matAussen = -1;
                float anteil = 0.0;
                #ifndef OHNE_BODEN
                if (roh.b > 15.5) { float m2 = floor(roh.b / 16.0); anteil = clamp((roh.b - 16.0 * m2 - 0.5) / 7.0, 0.0, 1.0); matAussen = int(m2) - 1; roh.b = roh.g * 0.72; }
                #endif
                // A 1.51.0 (P12-638 bis P12-644): Tannen nach Nicos Vorbild. Gruen nach der Marke = 0,5 + 12 u (u = 0 tief innen .. 1
                // Spitze des Bueschels), Rot/Blau = Richtung nach aussen: glatte Normale wie ein Kegel (keine flachen Dreiecksflaechen),
                // darauf Nadel-Textur und ihre Normal-Map (viele kleine Bueschel); ohne Texturen dieselben Farben. Marke +2 mehr Schnee.
                // Schnee als Auflage oben auf jeder Lage, Spitzen und Unterseiten gruen, Flecken nur von oben (keine Streifen)
                #ifndef OHNE_BAUM
                if (mat >= cTanneNadel && mat <= cTanneNadel + 3) {
                    int tv = mat - cTanneNadel;
                    bool mehrSchnee = tv >= 2;
                    // P12-1046: Marke + 14 = Schnee-Kappe der Saeule (Tannenersatz.KappeZusatz; liegt an der obersten Lage, Schnee ohne Neigungsgrenze)
                    float kappe = step(13.0, roh.g); // ohne Verzweigung (Shader-Budget)
                    float tu = (1.0 - kappe) * clamp((roh.g - 0.5) / 12.0, 0.0, 1.0);
                    vec2 rad = vec2(roh.r, roh.b) * 2.0 - 1.0;
                    vec3 bl0 = normalize(vec3(uAugeX, uAugeY, uAugeZ) - vWelt);
                    vec3 fn = dot(nn, bl0) < 0.0 ? -nn : nn;
                    vec3 glatt = normalize(vec3(rad.x * 0.8, 0.6, rad.y * 0.8));
                    float hell = 1.0;
                    float fleck = 0.5;
                    vec3 nk = glatt;
                    #ifndef OHNE_TEX
                    if (mitTex) {
                        highp vec3 w = vWelt / (uKachel[cNadeln] * uMeter);
                        vec3 bw = pow(abs(glatt), vec3(6.0));
                        bw /= (bw.x + bw.y + bw.z);
                        highp vec2 pa = vec2(w.z, -w.y);
                        highp vec2 pb = vec2(w.x, w.z);
                        highp vec2 pc = vec2(w.x, -w.y);
                        vec3 tx = texture(uTexFarbe, vec3(pa, float(cNadeln))).rgb * bw.x
                            + texture(uTexFarbe, vec3(pb, float(cNadeln))).rgb * bw.y
                            + texture(uTexFarbe, vec3(pc, float(cNadeln))).rgb * bw.z;
                        hell = dot(tx, vec3(0.299, 0.587, 0.114)) / 0.31;
                        hell = clamp(pow(hell, 1.25), 0.35, 1.7);
                        // Schnee-Flecken nur aus der Sicht von oben (grosse, weiche Flecken; keine senkrechten Streifen)
                        fleck = texture(uTexFarbe, vec3(vWelt.xz / (uKachel[cNadeln] * uMeter * 9.0), float(cNadeln))).g / 0.37 * 0.5;
                        float tg = tiefeGewicht();
                        if (tg > 0.0) {
                            vec2 ta = texture(uTexTiefe, vec3(pa, float(cNadeln))).rg * 2.0 - 1.0;
                            vec2 tb = texture(uTexTiefe, vec3(pb, float(cNadeln))).rg * 2.0 - 1.0;
                            vec2 tc = texture(uTexTiefe, vec3(pc, float(cNadeln))).rg * 2.0 - 1.0;
                            vec3 st = vec3(0.0, ta.y, ta.x) * bw.x + vec3(tb.x, 0.0, tb.y) * bw.y + vec3(tc.x, tc.y, 0.0) * bw.z;
                            nk = normalize(glatt + st * (1.4 * tg));
                        }
                    }
                    #endif
                    vec3 tief = vec3(0.05, 0.14, 0.04);
                    vec3 mittel = vec3(0.17, 0.42, 0.09);
                    vec3 spitze = vec3(0.30, 0.56, 0.12);
                    vec3 tf = mix(tief, mittel, smoothstep(0.2, 0.85, tu));
                    tf = mix(tf, spitze, smoothstep(0.8, 1.0, tu) * 0.5);
                    tf *= hell;
                    if (jz == 2) { tf *= vec3(1.04, 0.95, 0.80) * 0.93; }
                    if (jz == 0) { tf = mix(tf, tf * vec3(1.1, 1.12, 0.9), smoothstep(0.7, 1.0, tu)); }
                    vec3 zus = vec3(0.0);
                    if (jz == 3) {
                        // Auflage: oben auf der Lage (u klein bis mittel, Flaeche schaut nach oben), Spitzen (u nahe 1) gruen
                        float auf = (1.0 - tu) * 0.7 + fn.y * 0.45 + (fleck - 0.5) * 0.6 + (hell - 1.0) * 0.06;
                        float s = mehrSchnee ? smoothstep(0.25, 0.45, auf) : smoothstep(0.5, 0.66, auf);
                        s *= mix(smoothstep(0.15, 0.35, fn.y), 1.0, kappe);
                        tf = mix(tf, vec3(0.90, 0.93, 0.97) * (0.92 + 0.08 * hell), s * 0.92);
                        if (s > 0.5) { zus = vec3(2.0); nk = normalize(mix(nk, vec3(0.0, 1.0, 0.0), 0.5)); }
                    }
                    nn = nk;
                    roh = tf + zus;
                    mat = -1;
                }
                #endif
                // A 1.51.0 (Weisungen P12-643/P12-646): Laubbaeume (Laubersatz). Marke Blatt/Fransen + Ton (je Baum fest): Rot/Blau = glatte
                // Kronen-Normale x/z (Blau + 2 = Bueschel zeigt nach unten), Gruen nach der Marke 0,5 + 12 a, a = 0 Mitte/Kern .. 1 Rand.
                // Blattwerk-Textur (Helligkeit, Normal-Map) und Maske (R Zweige, G Deckung, B Wert je Blatt); Jahreszeit: Fruehling
                // hellgruen (8 von 15 bluehen rosa oder weiss, Blau + 4/+ 8), Sommer sattgruen, Herbst eine Farbe je Baum, Winter kahl (nur die
                // Zweige der Maske) mit Schnee oben. Marke Rinde + Ton: Farbe direkt, Birke (hell) mit dunklen Flecken
                #ifndef OHNE_BAUM
                if (mat >= cLaubBlatt && mat <= cLaubFransen + 7) {
                    int lg = (mat - cLaubBlatt) / 8;
                    int lton = (mat - cLaubBlatt) - 8 * lg;
                    vec3 bl0 = normalize(vec3(uAugeX, uAugeY, uAugeZ) - vWelt);
                    vec3 fn = dot(nn, bl0) < 0.0 ? -nn : nn;
                    vec3 zus = vec3(0.0);
                    if (lg == 1) {
                        vec3 rf = roh;
                        if (rf.r > 0.7) {
                            // Birke: dunkle quer liegende Flecken
                            float fl = fract(vWelt.y * 6.3 + sin(vWelt.x * 9.1 + vWelt.z * 7.7) * 0.35);
                            float fl2 = fract(vWelt.y * 2.1 + 0.37);
                            if (fl < 0.10 && fl2 < 0.6) { rf *= 0.22; }
                        } else {
                            rf *= 0.88 + 0.12 * fract(sin(dot(floor(vWelt.xz * 40.0), vec2(12.9898, 78.233))) * 43758.5453);
                        }
                        if (jz == 3 && fn.y > 0.45) { rf = mix(rf, vec3(0.92, 0.94, 0.97), smoothstep(0.45, 0.75, fn.y) * 0.9); zus = vec3(2.0); }
                        roh = rf + zus;
                    } else {
                        // Blau: + 8 Bluete weiss, + 4 Bluete rosa, + 2 Bueschel nach unten (je Baum bzw. Bueschel fest)
                        int lbl = roh.b > 7.5 ? 2 : roh.b > 3.5 ? 1 : 0;
                        roh.b -= 4.0 * float(lbl);
                        bool unten = roh.b > 1.5;
                        float la = clamp((roh.g - 0.5) / 12.0, 0.0, 1.0);
                        vec2 rad = vec2(roh.r, roh.b - (unten ? 2.0 : 0.0)) * 2.0 - 1.0;
                        float ny = sqrt(max(0.04, 1.0 - dot(rad, rad))) * (unten ? -1.0 : 1.0);
                        vec3 glatt = normalize(vec3(rad.x, ny, rad.y));
                        float hell = 1.0;
                        float deck = 1.0;
                        float zweig = 1.0;
                        float bw2 = 0.5;
                        vec3 nk = glatt;
                        #ifndef OHNE_TEX
                        if (mitTex) {
                            highp vec3 w = vWelt / (cBlattwerkMeter * uMeter);
                            vec3 bw = pow(abs(nn), vec3(6.0));
                            bw /= (bw.x + bw.y + bw.z);
                            highp vec2 pa = vec2(w.z, -w.y);
                            highp vec2 pb = vec2(w.x, w.z);
                            highp vec2 pc = vec2(w.x, -w.y);
                            vec3 tx = texture(uTexFarbe, vec3(pa, float(cBlattwerk))).rgb * bw.x
                                + texture(uTexFarbe, vec3(pb, float(cBlattwerk))).rgb * bw.y
                                + texture(uTexFarbe, vec3(pc, float(cBlattwerk))).rgb * bw.z;
                            vec3 mk = texture(uTexFarbe, vec3(pa, float(cBlattwerkM))).rgb * bw.x
                                + texture(uTexFarbe, vec3(pb, float(cBlattwerkM))).rgb * bw.y
                                + texture(uTexFarbe, vec3(pc, float(cBlattwerkM))).rgb * bw.z;
                            hell = clamp(dot(tx, vec3(0.299, 0.587, 0.114)) / 0.49, 0.15, 1.5);
                            zweig = mk.r;
                            deck = mk.g;
                            bw2 = mk.b;
                            float tg = tiefeGewicht();
                            if (tg > 0.0) {
                                vec2 ta = texture(uTexTiefe, vec3(pa, float(cBlattwerk))).rg * 2.0 - 1.0;
                                vec2 tb = texture(uTexTiefe, vec3(pb, float(cBlattwerk))).rg * 2.0 - 1.0;
                                vec2 tc = texture(uTexTiefe, vec3(pc, float(cBlattwerk))).rg * 2.0 - 1.0;
                                vec3 st = vec3(0.0, ta.y, ta.x) * bw.x + vec3(tb.x, 0.0, tb.y) * bw.y + vec3(tc.x, tc.y, 0.0) * bw.z;
                                nk = normalize(glatt + st * (1.4 * tg));
                            }
                            // weicher Rand: Luecken zwischen den Blaettern fallen weg (aussen mehr, mit Fransen noch mehr)
                            // grob (dreifach groesser) fuer einen blattartigen Umriss der Bueschel, fein fuer kleine Luecken
                            highp vec3 wg = w / 3.0;
                            vec2 grobM = texture(uTexFarbe, vec3(vec2(wg.z, -wg.y), float(cBlattwerkM))).gb * bw.x
                                + texture(uTexFarbe, vec3(vec2(wg.x, wg.z), float(cBlattwerkM))).gb * bw.y
                                + texture(uTexFarbe, vec3(vec2(wg.x, -wg.y), float(cBlattwerkM))).gb * bw.z;
                            float grob = grobM.x;
                            // zum Rand des Bueschels hin faellt immer mehr weg (blattartiger Umriss statt gerader Kante)
                            // P12-649: grosse Lappen (Wert je Blatt der Maske, zehnfach groesser) verschieben die Grenze, so folgt der Umriss
                            // keiner geraden Faecherkante
                            highp vec3 wl = w / 10.0;
                            float lappen = texture(uTexFarbe, vec3(vec2(wl.z, -wl.y), float(cBlattwerkM))).b * bw.x
                                + texture(uTexFarbe, vec3(vec2(wl.x, wl.z), float(cBlattwerkM))).b * bw.y
                                + texture(uTexFarbe, vec3(vec2(wl.x, -wl.y), float(cBlattwerkM))).b * bw.z;
                            float la2 = la + (lappen - 0.5) * 0.55;
                            float rand = smoothstep(0.30, 1.0, la2) * (lg == 2 ? 1.15 : 1.05);
                            // P12-649: auch am Umriss der ganzen Krone (glatte Normale quer zum Blick) und an Faechern, die man von der
                            // Kante sieht, faellt Blattwerk weg: der Umriss wird blattartig rund statt einer geraden Kante oder flachen Platte
                            float sil = 1.0 - abs(dot(glatt, bl0));
                            float flach = 1.0 - abs(dot(nn, bl0));
                            rand = max(rand, max(smoothstep(0.62, 1.0, sil) * 1.15, smoothstep(0.55, 0.95, flach) * 1.2));
                            // P12-649: zum Rand fallen ganze grosse Blaetter einzeln weg (Wert je Blatt, Blau der Maske), nicht entlang einer Linie
                            if (jz != 3 && la > 0.1 && (deck < 0.42 || (grob < 0.5 && rand > 0.12) || grobM.y < rand)) { discard; }
                            // Winter: kahl, nur die Zweige der Maske (zweifach groesser, damit die Zweige lang und fein wirken; zum Rand
                            // des Bueschels weniger)
                            if (jz == 3) {
                                highp vec3 wz = w / 2.0;
                                zweig = texture(uTexFarbe, vec3(vec2(wz.z, -wz.y), float(cBlattwerkM))).r * bw.x
                                    + texture(uTexFarbe, vec3(vec2(wz.x, wz.z), float(cBlattwerkM))).r * bw.y
                                    + texture(uTexFarbe, vec3(vec2(wz.x, -wz.y), float(cBlattwerkM))).r * bw.z;
                                if (zweig < 0.5 + 0.3 * smoothstep(0.6, 1.0, la)) { discard; }
                            }
                        }
                        #endif
                        vec3 tief0 = vec3(0.10, 0.20, 0.05);
                        vec3 mittel = vec3(0.33, 0.58, 0.14);
                        vec3 licht0 = vec3(0.56, 0.78, 0.24);
                        float tv = (float(lton) - 3.5) / 3.5;
                        mittel *= vec3(1.0 + 0.06 * tv, 1.0 + 0.03 * tv, 1.0 - 0.05 * tv);
                        if (jz == 0) { mittel = vec3(0.40, 0.66, 0.14); licht0 = vec3(0.66, 0.86, 0.30); tief0 = vec3(0.12, 0.24, 0.05); }
                        if (jz == 2) {
                            vec3 hb = lton == 0 ? vec3(0.86, 0.68, 0.12) : lton == 1 ? vec3(0.88, 0.44, 0.08) : lton == 2 ? vec3(0.72, 0.15, 0.07)
                                : lton == 3 ? vec3(0.82, 0.58, 0.10) : lton == 4 ? vec3(0.84, 0.30, 0.07) : lton == 5 ? vec3(0.64, 0.62, 0.16)
                                : lton == 6 ? vec3(0.62, 0.36, 0.12) : vec3(0.56, 0.11, 0.10);
                            mittel = hb * 0.78; licht0 = hb * 1.08; tief0 = hb * 0.22;
                        }
                        vec3 tf = mix(tief0, mittel, smoothstep(0.0, 0.3, la));
                        tf = mix(tf, licht0, smoothstep(0.55, 1.0, la) * 0.55);
                        // Unterseite der Krone dunkler, einzelne Blaetter etwas verschieden (nur leicht: keine Flecken)
                        tf *= mix(0.78, 1.0, smoothstep(-0.6, 0.3, glatt.y));
                        tf *= hell * (0.92 + 0.16 * bw2);
                        if (jz == 0 && lbl > 0 && bw2 > 0.28) {
                            // Bluetenbaum: ganze Bluetenblaetter in einer Farbe (rosa oder cremeweiss), dazwischen frisches Gruen
                            vec3 bluete = lbl == 1 ? vec3(0.98, 0.70, 0.82) : vec3(0.98, 0.96, 0.88);
                            tf = mix(tf, bluete * (0.88 + 0.12 * clamp(hell, 0.0, 1.0)), 0.92 * smoothstep(0.1, 0.5, la));
                        }
                        if (jz == 3) {
                            // kahle Zweige graubraun, Schnee oben auf
                            tf = vec3(0.27, 0.23, 0.19) * (0.85 + 0.15 * hell);
                            float sch = smoothstep(0.35, 0.75, fn.y * 0.6 + glatt.y * 0.5);
                            if (sch > 0.02) { tf = mix(tf, vec3(0.90, 0.93, 0.97), sch * 0.9); if (sch > 0.5) { zus = vec3(2.0); } }
                            nk = normalize(mix(glatt, vec3(0.0, 1.0, 0.0), 0.3));
                        }
                        nn = nk;
                        roh = tf + zus;
                    }
                    mat = -1;
                }
                #endif
                #ifndef OHNE_TEX
                if (mat >= 0 && mat < uSchichten && uTexAn > 0.5) {
                    // Textur nach der Lage in der Welt: Boden und Dach von oben, Wand laengs der Wand und senkrecht
                    vec3 an = abs(nn);
                    bool oben = an.y > 0.7 || mat == uBodenGras || mat == uBodenKies;
                    highp vec2 uv = oben ? vWelt.xz : (an.x > an.z ? vec2(vWelt.z, -vWelt.y) : vec2(vWelt.x, -vWelt.y));
                    // Schnee auf schraegen Daechern von oben (keine Naht am First)
                    if (dach && jz == 3) { uv = vWelt.xz; oben = true; }
                    highp vec3 st = vec3(uv / (uKachel[mat] * uMeter), float(mat));
                    vec3 tex = texture(uTexFarbe, st).rgb;
                    if (fassadeGewaehlt) {
                        // Struktur = Helligkeit der Textur geteilt durch ihr Mittel (kleinste Stufe), mal gewaehlte Farbe
                        vec3 lw = vec3(0.2126, 0.7152, 0.0722);
                        float mittel = max(dot(textureLod(uTexFarbe, st, 12.0).rgb, lw), 0.02);
                        tex = roh * (dot(tex, lw) / mittel);
                    }
                    float misch = 0.0;
                    highp vec3 st2 = st;
                    #ifndef OHNE_BODEN
                    if (matAussen >= 0 && matAussen < uSchichten) {
                        // weicher Rand: Mischung nach dem Anteil, aufgeraut mit der Helligkeit des Kieses (einzelne Steine
                        // reichen in die Wiese hinein)
                        st2 = vec3(uv / (uKachel[matAussen] * uMeter), float(matAussen));
                        vec3 tex2 = texture(uTexFarbe, st2).rgb;
                        float stein = dot(tex, vec3(0.333));
                        misch = clamp((anteil - 0.5) * 2.4 + 0.5 - (stein - 0.45) * 1.6, 0.0, 1.0);
                        tex = mix(tex, tex2, misch);
                    }
                    #endif
                    vec3 zusatz = roh.r > 3.5 ? vec3(4.0) : (roh.r > 1.5 ? vec3(2.0) : vec3(0.0));
                    // Schnee aus der Textur wird wie Schnee nicht abgedunkelt
                    if (mat != basis && jz == 3) { zusatz = vec3(2.0); }
                    #ifndef OHNE_BODEN
                    if (jz == 2) {
                        // Herbst: Wiese etwas matter und gelblicher; Laub nach der Bodenkarte (Wiese, Gehweg, Rinnstein)
                        if (basis == uBodenGras) { tex = mix(tex, tex * vec3(1.12, 1.0, 0.68), 0.18) * 0.982; }
                        if (uKarteAn > 0.5 && (basis == uBodenGras || basis == cGehweg || basis == cStrasse)) {
                            float dl = texture(uBodenKarte, (vWelt.xz - uKarteRahmen.xy) / uKarteRahmen.zw).r;
                            tex = hlaub(tex, oben ? vWelt.xz : uv, dl);
                        }
                        // nasse Strasse und Gehweg: dunkler, glaenzt (unten), nachts mit dem Schein der Laternen
                        if (basis == cGehweg || basis == cStrasse) { tex *= 0.62; nass = basis == cStrasse ? 1.0 : 0.6; }
                    }
                    #endif
                    #ifndef OHNE_BODEN
                    if (jz == 0 && basis == uBodenGras) {
                        // Fruehling: Blumen auf der Wiese (eigenes Bild, Maske in R)
                        highp vec2 bu = uv / (uKachel[cBlumen] * uMeter);
                        float mk = texture(uTexFarbe, vec3(bu, float(cBlumenMaske))).r;
                        tex = mix(tex, texture(uTexFarbe, vec3(bu, float(cBlumen))).rgb, mk);
                    }
                    #endif
                    #ifndef OHNE_BODEN
                    if (jz == 3 && (basis == cGehweg || basis == cStrasse)) {
                        // Winter: Schnee auf dem Gehweg, auf der Strasse nur Reste am Rand (Matsch)
                        vec3 sf = texture(uTexFarbe, vec3(uv / (uKachel[cSchneeBoden] * uMeter), float(cSchneeBoden))).rgb;
                        float fleck = texture(uTexFarbe, vec3(uv / (uKachel[cSchneeBoden] * uMeter * 3.7), float(cSchneeBoden))).r;
                        float cov = basis == cGehweg ? 0.8 + 0.15 * smoothstep(0.4, 0.7, fleck) : 0.3 * smoothstep(0.55, 0.8, fleck);
                        tex = mix(tex, basis == cStrasse ? sf * vec3(0.78, 0.76, 0.74) : sf, cov);
                    }
                    #endif
                    #ifndef OHNE_BODEN
                    if (eis) { tex = mix(vec3(0.70, 0.83, 0.90), tex * 1.25, 0.45); nass = 0.45; }
                    #endif
                    roh = tex + zusatz;
                    float tg = tiefeGewicht();
                    if (tg > 0.0) {
                        vec2 t2 = (mix(texture(uTexTiefe, st).rg, texture(uTexTiefe, st2).rg, misch) * 2.0 - 1.0) * tg;
                        vec3 tx = oben ? vec3(1.0, 0.0, 0.0) : (an.x > an.z ? vec3(0.0, 0.0, 1.0) : vec3(1.0, 0.0, 0.0));
                        vec3 ty = oben ? vec3(0.0, 0.0, 1.0) : vec3(0.0, -1.0, 0.0);
                        nn = normalize(tx * t2.x + ty * t2.y + nn * sqrt(max(0.0, 1.0 - dot(t2, t2))));
                    }
                }
                #endif
                vec3 wasserGlanz = vec3(0.0);
                float tuerkisLicht = 0.0;
                #ifndef OHNE_TEX
                #ifndef OHNE_BODEN
                if (wasser) {
                    // A 1.51.0 Wasser A (klar und ruhig, Nico 03.12.2026, Weisung P12-606): Wellen aus der eigenen Normal-Map
                    // (zwei Lagen, langsam bewegt; bei „Niedrig“ steht die Zeit), Spiegelung des Himmels, zur Mitte tiefer
                    highp vec2 wp = vWelt.xz / (uKachel[cWellen] * uMeter);
                    vec2 g = vec2(0.0);
                    if (uTiefeAn > 0.5) {
                        g = (texture(uTexTiefe, vec3(wp + vec2(0.013, 0.007) * uZeit, float(cWellen))).rg
                            + texture(uTexTiefe, vec3(wp * 1.7 + vec2(-0.009, 0.011) * uZeit, float(cWellen))).rg) - 1.0;
                    }
                    float tiefe = uKarteAn > 0.5 ? texture(uBodenKarte, (vWelt.xz - uKarteRahmen.xy) / uKarteRahmen.zw).g : 0.5;
                    vec3 wn = normalize(vec3(g.x * 0.25, 1.0, -g.y * 0.25));
                    vec3 bl = normalize(vec3(uAugeX, uAugeY, uAugeZ) - vWelt);
                    vec3 rr = reflect(-bl, wn);
                    float fr = clamp(0.08 + 0.92 * pow(1.0 - max(dot(wn, bl), 0.0), 4.0), 0.0, 1.0);
                    vec3 himmel = mix(vec3(0.70, 0.80, 0.90), vec3(0.42, 0.62, 0.90), clamp(rr.y, 0.0, 1.0));
                    vec3 grund = mix(roh * vec3(0.95, 1.05, 1.0), vec3(0.05, 0.20, 0.36), smoothstep(0.0, 1.0, tiefe) * 0.9);
                    roh = mix(grund, himmel * (1.0 - 0.85 * uNacht), fr * (1.0 - 0.7 * uNacht));
                    wasserGlanz = vec3(1.0, 0.97, 0.88) * 0.35 * pow(max(dot(rr, licht), 0.0), 60.0) * (1.0 - uNacht);
                    nn = normalize(mix(vec3(0.0, 1.0, 0.0), wn, 0.35));
                }
                #endif
                #endif
                #ifndef OHNE_FENSTER
                if (mat == 41) {
                    // A 1.51.0 Fenster b (Netz.FensterBild): Rahmen, Sprossen, Fensterbank und Glas aus u (Rot) und v (Blau)
                    float lit = roh.r > 3.5 ? 4.0 : 0.0;
                    float u = clamp((roh.r - lit - 0.02) / 0.96, 0.0, 1.0);
                    // Blau ab 1,5: Scheibe eines tuerkisen Kastens (Rechenzentrum, Netz.TuerkisZusatz), Glas und Licht tuerkis
                    if (roh.b > 1.5) { tuerkisLicht = 1.0; roh.b -= 2.0; }
                    float v = clamp(roh.b, 0.0, 1.0);
                    float rbu = 0.075;
                    float rbv = 0.06;
                    if (v < 0.07) { roh = vec3(0.80, 0.79, 0.76); nn = normalize(nn * 0.6 + vec3(0.0, 0.8, 0.0)); }
                    else if (u < rbu || u > 1.0 - rbu || v < 0.07 + rbv || v > 1.0 - rbv || abs(u - 0.5) < 0.02 || abs(v - 0.64) < 0.02) {
                        roh = vec3(0.94, 0.94, 0.92);
                        float kante = min(min(u, 1.0 - u) / rbu, min(v - 0.07, 1.0 - v) / rbv);
                        if (kante > 0.75 && kante < 1.0) { roh *= 0.86; }
                    } else {
                        float tief = smoothstep(0.0, 0.05, min(u - rbu, v - 0.07 - rbv));
                        roh = mix(vec3(0.36, 0.45, 0.53), vec3(0.13, 0.62, 0.70), tuerkisLicht) * mix(0.72, 1.0, tief) + vec3(lit);
                        mat = 40;
                    }
                }
                #endif
                #ifndef OHNE_FENSTER
                if (mat == 40) {
                    // Glas: Toenung und Spiegelung des Himmels, nachts wie bisher (das Lampenlicht kommt weiter unten dazu)
                    vec3 bl = normalize(vec3(uAugeX, uAugeY, uAugeZ) - vWelt);
                    vec3 rr = reflect(-bl, nn);
                    float fr = 0.25 + 0.55 * pow(1.0 - abs(dot(nn, bl)), 3.0);
                    vec3 himmel = mix(vec3(0.62, 0.66, 0.70), vec3(0.78, 0.88, 0.98), clamp(rr.y * 0.5 + 0.5, 0.0, 1.0));
                    vec3 marke = roh.r > 3.5 ? vec3(4.0) : vec3(0.0);
                    vec3 glas = roh - marke;
                    roh = mix(glas * vec3(0.80, 0.90, 0.95), himmel, fr * (1.0 - uNacht)) + marke;
                }
                #endif
                float d = abs(dot(nn, licht));
                // Phase 8 W9 (Nico 5b): Schnee traegt die Marke +2 (Jahreszeitfarben.SchneeMarke) und wird im dunklen
                // Design nicht abgedunkelt
                vec3 farbe = roh;
                float hell = uHell;
                // Phase 8 W10 (Nico 3b): Marke +4 = leuchtet nachts (Fenster, Laternen; beim Netzbau gesetzt,
                // Nachtlicht.Marke); am Tag sieht die Flaeche aus wie vorher
                float glut = 0.0;
                if (farbe.r > 3.5) {
                    farbe -= vec3(4.0);
                    // fast von der Seite gesehen (Fenster an einer Seitenwand) kein heller Strich: das Licht nimmt
                    // mit dem flachen Blick ab (Weisung P8-34, Seitenkante der Bank)
                    vec3 blick = normalize(vec3(uAugeX, uAugeY, uAugeZ) - vWelt);
                    glut = smoothstep(0.15, 0.45, abs(dot(normalize(vNormale), blick)));
                }
                if (farbe.r > 1.5) {
                    farbe -= vec3(2.0);
                    hell = uTag;
                }
                // Welle G5b: gebackenes Licht (Lichtkarte) nur auf dem Boden: R Sonnenschatten (nachts aus), G Saum am Hausfuss
                if (uSchattenAn > 0.5 && normalize(vNormale).y > 0.7 && vWelt.y < 0.09) {
                    vec2 sh = texture(uSchatten, (vWelt.xz - uSchattenRahmen.xy) / uSchattenRahmen.zw).rg;
                    farbe *= mix(1.0, sh.r, 1.0 - uNacht) * sh.g;
                }
                vec3 ton = vec3(uTonR, uTonG, uTonB);
                vec3 normal = farbe * (0.48 + 0.52 * d) * hell * ton;
                // P8-49: die Lichter am Bahnuebergang (Bahnuebergang.Licht, dunkelrot) leuchten nachts rot, alles andere im Lampenlicht
                vec3 leuchten = distance(farbe, vec3(0.55, 0.07, 0.06)) < 0.02 ? vec3(1.0, 0.12, 0.08) : vec3(0.99, 0.86, 0.55);
                if (tuerkisLicht > 0.5) { leuchten = vec3(0.20, 0.85, 0.95); }
                // Welle A 0.60.0: Lampen der Ampeln (Ampeln.LichtRot, LichtGelb, LichtGruen) leuchten in ihrer Farbe, auch am Tag
                float nacht = uNacht;
                if (distance(farbe, vec3(0.92, 0.10, 0.08)) < 0.02) { leuchten = vec3(1.0, 0.16, 0.10); nacht = max(uNacht, 0.6); }
                else if (distance(farbe, vec3(0.95, 0.66, 0.08)) < 0.02) { leuchten = vec3(1.0, 0.78, 0.18); nacht = max(uNacht, 0.6); }
                else if (distance(farbe, vec3(0.12, 0.80, 0.32)) < 0.02) { leuchten = vec3(0.30, 1.0, 0.50); nacht = max(uNacht, 0.6); }
                vec3 aus = mix(normal, leuchten, glut * nacht);
                aus += wasserGlanz;
                #ifndef OHNE_BODEN
                if (nass > 0.0) {
                    // A 1.51.0 nasse Strasse (Herbst) und Eis: Spiegelung des Himmels am Tag, Schein der Laternen in der Nacht
                    vec3 bl = normalize(vec3(uAugeX, uAugeY, uAugeZ) - vWelt);
                    float fr = 0.08 + 0.5 * pow(1.0 - max(dot(nn, bl), 0.0), 4.0);
                    vec3 himmel = vec3(0.70, 0.76, 0.825) * hell;
                    aus = mix(aus, himmel, min(1.0, fr * 1.6) * nass * (1.0 - uNacht));
                    vec3 hh = normalize(licht + bl);
                    aus += vec3(1.0, 0.97, 0.9) * pow(max(hh.y, 0.0), 90.0) * 0.45 * nass * (1.0 - uNacht);
                    // B-08 (B3): die Schleife ueber die Laternen nur nachts (am Tag ist uNacht 0, der Schein zaehlt nicht: gleiches Bild)
                    if (uNacht > 0.0) {
                        vec3 schein = vec3(0.0);
                        for (int i = 0; i < 22; i++) {
                            vec3 zl = uLampen[i].xyz - vWelt;
                            float dl = length(zl);
                            vec3 h2 = normalize(zl / dl + bl);
                            schein += vec3(1.0, 0.82, 0.5) * pow(max(h2.y, 0.0), 24.0) * 0.9 / (1.0 + dl * dl * 1.5) * uLampen[i].w;
                        }
                        aus += schein * nass * uNacht;
                    }
                }
                #endif
                // Welle Nachladen A 0.82.0 (Nico 3b): leichter Dunst am Rand der Sicht in der Farbe des Himmels (Dunst.cs);
                // ohne Nachladen ist uDunst 0 und das Bild wie vorher; naeher als uDunstVon ist der Anteil 0 (dort nichts
                // rechnen: das Bild bleibt gleich, die Rechnung je Bildpunkt entfaellt fast ueberall, P12-281 Punkt 3)
                vec2 vomAuge = vWelt.xz - vec2(uAugeX, uAugeZ);
                float weit2 = dot(vomAuge, vomAuge);
                if (uDunst > 0.0 && weit2 > uDunstVon * uDunstVon) {
                    aus = mix(aus, vec3(uDunstR, uDunstG, uDunstB), uDunst * smoothstep(uDunstVon, uDunstBis, sqrt(weit2)));
                }
                fFarbe = vec4(aus, 1.0);
            }
            """;
        pixel = pixel.Replace("//KACHELN", (ohneTex ? "#define OHNE_TEX 1\n" : "") + ShaderTeile.Schalter(teil) + "#define JZ " + jz.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\n"
            + KachelnQuelle, StringComparison.Ordinal);
        return (Kopf(es, major, minor, ecke: true) + ecke, Kopf(es, major, minor, ecke: false) + pixel);
    }

    /// <summary>Welle G5a: Kachelgroessen aller Texturen als feste Tabelle im Shader (Meter je Kachel, Reihenfolge = Schicht).</summary>
    public static readonly string KachelnQuelle = "const int uSchichten = " + Texturen.Alle.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";\n"
        // Welle G5b: Wiese und Kies (auch steiles Gelaende) immer von oben auf die Welt gelegt, nie laengs einer Wand
        + "const int uBodenGras = " + Texturen.Schicht("acg_Grass004").ToString(System.Globalization.CultureInfo.InvariantCulture) + ";\n"
        + "const int uBodenKies = " + Texturen.Schicht("acg_Gravel022").ToString(System.Globalization.CultureInfo.InvariantCulture) + ";\n"
        + JahreszeitKonstanten()
        + "const float uKachel[" + Texturen.Alle.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + "] = float["
        + Texturen.Alle.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]("
        + string.Join(", ", Texturen.Alle.Select(t => t.KachelMeter.ToString("0.0###", System.Globalization.CultureInfo.InvariantCulture))) + ");";

    /// <summary>A 1.51.0: feste Schichten und Marken fuer Jahreszeiten und Wasser (Weisung P12-622), als GLSL-Konstanten.</summary>
    private static string JahreszeitKonstanten()
    {
        var ziegel = Enumerable.Range(0, Texturen.Alle.Count).Where(i => Texturen.Alle[i].Art == "ziegel").ToList();
        var wand = Enumerable.Range(0, Texturen.Alle.Count).Where(Texturen.IstWand).ToList();
        var werte = new (string, int)[]
        {
            ("cWandVon", wand.Min()),
            ("cWandBis", wand.Max()),
            ("cWasserMarke", Texturen.Wasser),
            ("cDachMarke", Texturen.Dach),
            ("cBitumen", Texturen.Bitumen),
            ("cZiegelVon", ziegel.Count > 0 ? ziegel.Min() : -10),
            ("cZiegelBis", ziegel.Count > 0 ? ziegel.Max() : -10),
            ("cWieseFruehling", Texturen.Jahreszeitschichten.WieseFruehling),
            ("cSchneeBoden", Texturen.Jahreszeitschichten.SchneeBoden),
            ("cSchneeDach", Texturen.Jahreszeitschichten.SchneeDach),
            ("cEis", Texturen.Jahreszeitschichten.Eis),
            ("cGehweg", Texturen.Schicht("acg_PavingStones081")),
            ("cStrasse", Texturen.Schicht("ph_clean_asphalt")),
            ("cLaub", Texturen.Jahreszeitschichten.Laub),
            ("cLaubMaske", Texturen.Jahreszeitschichten.LaubMaske),
            ("cBlumen", Texturen.Jahreszeitschichten.Blumen),
            ("cBlumenMaske", Texturen.Jahreszeitschichten.BlumenMaske),
            ("cWellen", Texturen.Jahreszeitschichten.Wellen),
            ("cNadeln", Texturen.Schicht("eigen_Nadeln")),
            ("cTanneNadel", Tannenersatz.Nadel),
            ("cBlattwerk", Texturen.ZusatzSchicht("eigen_Blattwerk")),
            ("cBlattwerkM", Texturen.ZusatzSchicht("eigen_Blattwerkm")),
            ("cLaubBlatt", Laubersatz.Blatt),
            ("cLaubRinde", Laubersatz.Rinde),
            ("cLaubFransen", Laubersatz.BlattFransen),
        };
        return string.Concat(werte.Select(w => "const int " + w.Item1 + " = " + w.Item2.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";\n"))
            // A 1.51.0 (P12-646): Kachelgroesse des Blattwerks (Zusatz-Schicht, nicht in uKachel)
            + "const float cBlattwerkMeter = " + Texturen.Zusatz[0].KachelMeter.ToString("0.0###", System.Globalization.CultureInfo.InvariantCulture) + ";\n";
    }

    private static readonly string InstanzEcke = LaubFormenQuelle() + """
        in vec3 aOrt;
        in vec3 aNormale;
        in vec3 aFarbe;
        in vec4 aLage0;
        in vec4 aLage1;
        in vec4 aLage2;
        in vec4 aLage3;
        uniform mat4 uSichtProj;
        uniform float uTanneAn;
        uniform float uTanneSaat;
        uniform float uTanneB;
        uniform float uTanneH;
        uniform float uTanneFuss;
        uniform float uLaubH;
        out vec3 vFarbe;
        out vec3 vNormale;
        out vec3 vWelt;
        void main() {
            mat4 lage = mat4(aLage0, aLage1, aLage2, aLage3);
            vec3 ort = aOrt;
            vec3 farbe = aFarbe;
            // A 1.51.0 (P12-642 Nachtrag, P12-644): Tannen-Satz (W-Modell) waehlt je Baum nach der Lage Schnee und Form, gleich wie
            // Tannenersatz.LageHash (ganze Achtel, Bit 12 mehr Schnee, Bit 13 Hoehe wie heute); ein Netz fuer alle Baeume
            if (uTanneAn > 0.5) {
                ivec2 q = ivec2(floor(aLage3.xz * 8.0 + 0.5));
                uint h = ((uint(q.x) * 73856093u) ^ (uint(q.y) * 19349663u));
                h = (h + uint(uTanneSaat + 0.5)) * 2654435761u;
                float m = floor(farbe.g / 16.0);
                if (((h >> 12u) & 1u) == 1u && m >= 45.0 && m <= 46.0) { farbe.g += 32.0; }
                if (((h >> 13u) & 1u) == 1u) { ort = vec3(ort.x * uTanneB, uTanneFuss + (ort.y - uTanneFuss) * uTanneH, ort.z * uTanneB); }
            }
            // A 1.51.0 (P12-650, Nico a): Laub-Satz (ein Netz der Form L2 fuer alle Baeume der grossen Gruppe) bekommt je Baum
            // seine Form L1-L6 aus der Lage (Bits 20-23, wie Laubersatz.Variante): Krone nach Breite, Ansatz, Oben/Unten, Ei-Form
            // und Lappen der Form verformt, Rinde der Form, Blaetter mit Fransen (L5, L6); gleiche Dreiecke, ein Aufruf
            if (uLaubH > 0.0) {
                ivec2 qf = ivec2(floor(aLage3.xz * 8.0 + 0.5));
                uint hf = ((uint(qf.x) * 73856093u) ^ (uint(qf.y) * 19349663u));
                hf = (hf + 77u) * 2654435761u;
                int lf = int(((hf >> 20u) & 15u) % 6u);
                vec4 fa = cLaubFormA[lf];
                vec4 fb = cLaubFormB[lf];
                vec4 f0 = cLaubFormA[cLaubSatzform - 1];
                vec4 g0 = cLaubFormB[cLaubSatzform - 1];
                float yb0 = uLaubH * f0.y;
                float ybk = uLaubH * fa.y;
                float t = (ort.y - yb0) / (uLaubH - yb0);
                float s = fa.x / f0.x;
                if (t >= 0.0) {
                    float d = 2.0 * t - 1.0;
                    float d2 = d < 0.0 ? d * fa.w / f0.w : d * fa.z / f0.z;
                    s *= (1.0 - fb.x * d2) / (1.0 - g0.x * d);
                    ort.y = (ybk + uLaubH) * 0.5 + d2 * (uLaubH - ybk) * 0.5;
                } else {
                    ort.y = ort.y * ybk / yb0;
                    s = mix(1.0, s, clamp(t / 0.3 + 1.0, 0.0, 1.0));
                }
                if (fb.y > 1.5) { s *= 1.0 + 0.14 * cos(3.0 * atan(ort.z, ort.x) - 0.4) * clamp(t * 3.0, 0.0, 1.0); }
                ort.xz *= s;
                float lm0 = floor(farbe.g / 16.0) - 1.0;
                if (lm0 >= 55.5 && lm0 <= 63.5) { farbe = vec3(cLaubRindeF[lf].x, floor(farbe.g) + cLaubRindeF[lf].y, cLaubRindeF[lf].z); }
                if (fb.z > 0.5 && lm0 >= 47.5 && lm0 <= 55.5) { farbe.g += 256.0; }
            }
            vWelt = (lage * vec4(ort, 1.0)).xyz;
            gl_Position = uSichtProj * vec4(vWelt, 1.0);
            vNormale = (lage * vec4(aNormale, 0.0)).xyz;
            // A 1.51.0 (P12-643/P12-646): Laubbaum im Instancing (Ton 0, keine Bluete im Netz) bekommt Ton und Bluete je Baum aus
            // der Lage, gleich wie Laubersatz.LageHash (ganze Achtel, Saat 77): Ton Bits 16-18; Bluete Bit 24, rosa Bit 25
            // (Blau + 4 rosa, + 8 weiss, nur Blaetter); Marken 48, 56, 64 (Blatt, Rinde, Blatt mit Fransen)
            float lm = floor(farbe.g / 16.0) - 1.0;
            if (lm >= 47.5 && lm <= 71.5 && mod(lm - 48.0, 8.0) < 0.5) {
                ivec2 q = ivec2(floor(aLage3.xz * 8.0 + 0.5));
                uint h = ((uint(q.x) * 73856093u) ^ (uint(q.y) * 19349663u));
                h = (h + 77u) * 2654435761u;
                farbe.g += 16.0 * float((h >> 16u) & 7u);
                if (lm < 55.5 || lm > 63.5) {
                    if (((h >> 24u) & 1u) == 1u) { farbe.b += ((h >> 25u) & 1u) == 1u ? 4.0 : 8.0; }
                }
            }
            vFarbe = farbe;
        }
        """;

    /// <summary>
    /// A 1.51.0 (P12-650): Formen L1-L6 der Laubbaeume als GLSL-Tabellen fuer die Verformung im Laub-Satz (aus
    /// <see cref="Laubersatz.Verformung"/>): A = Breite, Ansatz, Oben, Unten; B = Ei, Lappen, Fransen; Rinde = Farbe.
    /// </summary>
    public static string LaubFormenQuelle()
    {
        static string Z(float x) => x.ToString("0.0#####", System.Globalization.CultureInfo.InvariantCulture);
        var f = Enumerable.Range(1, 6).Select(Laubersatz.Verformung).ToList();
        return "const int cLaubSatzform = " + Laubersatz.Satzform.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";\n"
            + "const vec4 cLaubFormA[6] = vec4[6](" + string.Join(", ", f.Select(v => $"vec4({Z(v.Breite)}, {Z(v.KroneUnten)}, {Z(v.Oben)}, {Z(v.Unten)})")) + ");\n"
            + "const vec4 cLaubFormB[6] = vec4[6](" + string.Join(", ", f.Select(v => $"vec4({Z(v.Ei)}, {Z(v.Lappen)}, {(v.Fransen ? "1.0" : "0.0")}, 0.0)")) + ");\n"
            + "const vec3 cLaubRindeF[6] = vec3[6](" + string.Join(", ", f.Select(v => $"vec3({Z(v.Rinde.X)}, {Z(v.Rinde.Y)}, {Z(v.Rinde.Z)})")) + ");\n";
    }
}
