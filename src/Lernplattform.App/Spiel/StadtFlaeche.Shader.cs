using System.Collections.Concurrent;
using System.Diagnostics;
using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Avalonia.Rendering;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Core.Texte;
using static Avalonia.OpenGL.GlConsts;

namespace Lernplattform.Spiel;

/// <summary>
/// Engine festigen 3 (A 1.16.0, Weisung P12-395/P12-399): Teil von <see cref="StadtFlaeche"/> mit den Shader-Quellen und dem
/// Uebersetzen der Programme. Reiner Umzug aus StadtFlaeche.cs, nichts geaendert.
/// </summary>
public sealed partial class StadtFlaeche
{
    /// <summary>
    /// Kopf eines Shaders. Patch A 0.75.1 (Sammelliste 340, Pixelfehler Tab A8 mit Mali-G52): unter OpenGL ES rechnet der
    /// Ecken-Shader mit <c>highp</c> (32 Bit). Bis A 0.75.0 stand <c>precision mediump float;</c> auch vor dem Ecken-Shader;
    /// ein Mali-Chip rechnet mediump wirklich mit 16 Bit (10 Bit Mantisse), eine Weltkoordinate um 100 liegt dann bis
    /// 2^6 x 2^-10 = 0,0625 daneben, lange Flaechen der Stadt (Strassen, Kreisverkehr, Teich) zerfallen in Scherben.
    /// Der Pixel-Shader bleibt mediump (Farben, nichts an Lagen). Am PC (Desktop-GLSL) aendert sich nichts.
    /// </summary>
    internal static string Kopf(bool es, GlVersion v, bool ecke) =>
        es ? (ecke ? "#version 300 es\nprecision highp float;\n" : "#version 300 es\nprecision mediump float;\n")
        : v.Major > 3 || (v.Major == 3 && v.Minor >= 3) ? "#version 330 core\n" : "#version 150\n";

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

    /// <summary>Patch A 0.75.1: ganze Quelltexte (Kopf plus Rumpf) von Ecken- und Pixel-Shader, wie sie der Treiber bekommt (Tests pruefen den Kopf je Art).</summary>
    internal static (string Ecke, string Pixel) Quellen(bool es, GlVersion v, bool autos = false, bool instanzen = false)
    {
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
            //KACHELN
            out vec4 fFarbe;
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
                // Welle G5b (Uferrand b): zweite Marke auf Blau = Textur aussen + 0,5 + 7 * Anteil (verlaeuft ueber das Dreieck);
                // ohne Texturen Blau = 0,72 * Gruen (Kies und Wiese)
                int matAussen = -1;
                float anteil = 0.0;
                if (roh.b > 15.5) { float m2 = floor(roh.b / 16.0); anteil = clamp((roh.b - 16.0 * m2 - 0.5) / 7.0, 0.0, 1.0); matAussen = int(m2) - 1; roh.b = roh.g * 0.72; }
                if (mat >= 0 && mat < uSchichten && uTexAn > 0.5) {
                    // Textur nach der Lage in der Welt: Boden und Dach von oben, Wand laengs der Wand und senkrecht
                    vec3 an = abs(nn);
                    bool oben = an.y > 0.7 || mat == uBodenGras || mat == uBodenKies;
                    highp vec2 uv = oben ? vWelt.xz : (an.x > an.z ? vec2(vWelt.z, -vWelt.y) : vec2(vWelt.x, -vWelt.y));
                    highp vec3 st = vec3(uv / (uKachel[mat] * uMeter), float(mat));
                    vec3 tex = texture(uTexFarbe, st).rgb;
                    float misch = 0.0;
                    highp vec3 st2 = st;
                    if (matAussen >= 0 && matAussen < uSchichten) {
                        // weicher Rand: Mischung nach dem Anteil, aufgeraut mit der Helligkeit des Kieses (einzelne Steine
                        // reichen in die Wiese hinein)
                        st2 = vec3(uv / (uKachel[matAussen] * uMeter), float(matAussen));
                        vec3 tex2 = texture(uTexFarbe, st2).rgb;
                        float stein = dot(tex, vec3(0.333));
                        misch = clamp((anteil - 0.5) * 2.4 + 0.5 - (stein - 0.45) * 1.6, 0.0, 1.0);
                        tex = mix(tex, tex2, misch);
                    }
                    roh = tex + (roh.r > 3.5 ? vec3(4.0) : (roh.r > 1.5 ? vec3(2.0) : vec3(0.0)));
                    if (uTiefeAn > 0.5) {
                        vec2 t2 = mix(texture(uTexTiefe, st).rg, texture(uTexTiefe, st2).rg, misch) * 2.0 - 1.0;
                        vec3 tx = oben ? vec3(1.0, 0.0, 0.0) : (an.x > an.z ? vec3(0.0, 0.0, 1.0) : vec3(1.0, 0.0, 0.0));
                        vec3 ty = oben ? vec3(0.0, 0.0, 1.0) : vec3(0.0, -1.0, 0.0);
                        nn = normalize(tx * t2.x + ty * t2.y + nn * sqrt(max(0.0, 1.0 - dot(t2, t2))));
                    }
                }
                if (mat == 41) {
                    // A 1.51.0 Fenster b (Netz.FensterBild): Rahmen, Sprossen, Fensterbank und Glas aus u (Rot) und v (Blau)
                    float lit = roh.r > 3.5 ? 4.0 : 0.0;
                    float u = clamp((roh.r - lit - 0.02) / 0.96, 0.0, 1.0);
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
                        roh = vec3(0.36, 0.45, 0.53) * mix(0.72, 1.0, tief) + vec3(lit);
                        mat = 40;
                    }
                }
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
                // Welle A 0.60.0: Lampen der Ampeln (Ampeln.LichtRot, LichtGelb, LichtGruen) leuchten in ihrer Farbe, auch am Tag
                float nacht = uNacht;
                if (distance(farbe, vec3(0.92, 0.10, 0.08)) < 0.02) { leuchten = vec3(1.0, 0.16, 0.10); nacht = max(uNacht, 0.6); }
                else if (distance(farbe, vec3(0.95, 0.66, 0.08)) < 0.02) { leuchten = vec3(1.0, 0.78, 0.18); nacht = max(uNacht, 0.6); }
                else if (distance(farbe, vec3(0.12, 0.80, 0.32)) < 0.02) { leuchten = vec3(0.30, 1.0, 0.50); nacht = max(uNacht, 0.6); }
                vec3 aus = mix(normal, leuchten, glut * nacht);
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
        pixel = pixel.Replace("//KACHELN", KachelnQuelle, StringComparison.Ordinal);
        return (Kopf(es, v, ecke: true) + ecke, Kopf(es, v, ecke: false) + pixel);
    }

    /// <summary>Welle G5a: Kachelgroessen aller Texturen als feste Tabelle im Shader (Meter je Kachel, Reihenfolge = Schicht).</summary>
    internal static readonly string KachelnQuelle = "const int uSchichten = " + Texturen.Alle.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";\n"
        // Welle G5b: Wiese und Kies (auch steiles Gelaende) immer von oben auf die Welt gelegt, nie laengs einer Wand
        + "const int uBodenGras = " + Texturen.Schicht("acg_Grass004").ToString(System.Globalization.CultureInfo.InvariantCulture) + ";\n"
        + "const int uBodenKies = " + Texturen.Schicht("acg_Gravel022").ToString(System.Globalization.CultureInfo.InvariantCulture) + ";\n"
        + "const float uKachel[" + Texturen.Alle.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + "] = float["
        + Texturen.Alle.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]("
        + string.Join(", ", Texturen.Alle.Select(t => t.KachelMeter.ToString("0.0###", System.Globalization.CultureInfo.InvariantCulture))) + ");";

    private static int Programm(GlInterface gl, bool es, GlVersion v, bool autos = false, bool instanzen = false)
    {
        var (eckeQuelle, pixelQuelle) = Quellen(es, v, autos, instanzen);
        var vs = gl.CreateShader(GL_VERTEX_SHADER);
        var fehler = gl.CompileShaderAndGetError(vs, eckeQuelle);
        if (fehler is not null)
        {
            throw new InvalidOperationException("Ecken-Shader: " + fehler);
        }
        var fs = gl.CreateShader(GL_FRAGMENT_SHADER);
        fehler = gl.CompileShaderAndGetError(fs, pixelQuelle);
        if (fehler is not null)
        {
            throw new InvalidOperationException("Pixel-Shader: " + fehler);
        }
        var p = gl.CreateProgram();
        gl.AttachShader(p, vs);
        gl.AttachShader(p, fs);
        gl.BindAttribLocationString(p, 0, "aOrt");
        gl.BindAttribLocationString(p, 1, "aNormale");
        gl.BindAttribLocationString(p, 2, "aFarbe");
        if (autos)
        {
            gl.BindAttribLocationString(p, 3, "aNummer");
        }
        if (instanzen)
        {
            for (var k = 0; k < 4; k++)
            {
                gl.BindAttribLocationString(p, 4 + k, "aLage" + k);
            }
        }
        fehler = gl.LinkProgramAndGetError(p);
        gl.DeleteShader(vs);
        gl.DeleteShader(fs);
        if (fehler is not null)
        {
            throw new InvalidOperationException("Programm: " + fehler);
        }
        return p;
    }
}
