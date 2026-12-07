using System.Numerics;
using Avalonia.OpenGL;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using static Avalonia.OpenGL.GlConsts;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle D2 (Weisung P12-157, Nico 1a): Instancing. Jeder <see cref="InstanzSatz"/> ist ein Netz im Raum des Modells plus
/// eine Liste von Lagen; je Bild kommen nur die Lagen der Stuecke im Sichtkegel in den Puffer, gezeichnet wird mit EINEM
/// Aufruf (glDrawElementsInstanced, Lage als Attribut 4-7 je Stueck). Fehlt dem Treiber das (OpenGL unter 3.3 ohne
/// Erweiterung), zeichnet die Flaeche jedes Stueck einzeln mit dem Programm der Szene (gleiches Bild, mehr Aufrufe).
/// </summary>
public sealed partial class StadtFlaeche
{
    private const int GlDynamicDraw = 0x88E8;

    /// <summary>Ein hochgeladener Satz: Netz nah, fern (oder null), Puffer fuer die Lagen.</summary>
    private sealed record GlSatz(InstanzSatz Satz, GlNetz Nah, GlNetz? Fern, int LagenNah, int LagenFern);

    private readonly List<GlSatz> _instanzen = [];
    private Matrix4x4[] _instanzLagen = [];
    private int _instanzProgramm;
    private int _instanzOrtSichtProj;
    private int _instanzOrtHell;
    private int _instanzOrtDurch;
    private int[] _instanzTanneOrte = [];
    private int[] _instanzLichtOrte = [];
    private int[] _instanzDunstOrte = [];
    private IntPtr _glTeiler;
    private IntPtr _glInstanziert;

    /// <summary>Gegenprobe (Start-Test): Instancing der Grafikkarte nicht nutzen, jedes Stueck einzeln zeichnen.</summary>
    public static bool InstanzenEinzelnFuerTests { get; set; }

    /// <summary>Hat der Treiber Instancing (glVertexAttribDivisor und glDrawElementsInstanced, Vertex-Arrays)?</summary>
    public bool InstancingDa { get; private set; }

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
    internal static string LaubFormenQuelle()
    {
        static string Z(float x) => x.ToString("0.0#####", System.Globalization.CultureInfo.InvariantCulture);
        var f = Enumerable.Range(1, 6).Select(Laubersatz.Verformung).ToList();
        return "const int cLaubSatzform = " + Laubersatz.Satzform.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";\n"
            + "const vec4 cLaubFormA[6] = vec4[6](" + string.Join(", ", f.Select(v => $"vec4({Z(v.Breite)}, {Z(v.KroneUnten)}, {Z(v.Oben)}, {Z(v.Unten)})")) + ");\n"
            + "const vec4 cLaubFormB[6] = vec4[6](" + string.Join(", ", f.Select(v => $"vec4({Z(v.Ei)}, {Z(v.Lappen)}, {(v.Fransen ? "1.0" : "0.0")}, 0.0)")) + ");\n"
            + "const vec3 cLaubRindeF[6] = vec3[6](" + string.Join(", ", f.Select(v => $"vec3({Z(v.Rinde.X)}, {Z(v.Rinde.Y)}, {Z(v.Rinde.Z)})")) + ");\n";
    }

    private static IntPtr GlFunktion(GlInterface gl, params string[] namen)
    {
        foreach (var n in namen)
        {
            var f = gl.GetProcAddress(n);
            if (f != IntPtr.Zero)
            {
                return f;
            }
        }
        return IntPtr.Zero;
    }

    /// <summary>Beim Einrichten: die beiden Funktionen des Treibers (das Programm fuer Saetze kommt seit A 1.53.1 mit dem Programmsatz der Jahreszeit, <see cref="ProgrammeWaehlen"/>).</summary>
    private void InstanzenEinrichten(GlInterface gl)
    {
        _glTeiler = GlFunktion(gl, "glVertexAttribDivisor", "glVertexAttribDivisorARB", "glVertexAttribDivisorEXT");
        _glInstanziert = GlFunktion(gl, "glDrawElementsInstanced", "glDrawElementsInstancedARB", "glDrawElementsInstancedEXT");
        InstancingDa = _glTeiler != IntPtr.Zero && _glInstanziert != IntPtr.Zero && gl.IsGenVertexArraysAvailable;
    }

    /// <summary>Saetze hochladen (alte vorher frei).</summary>
    private void InstanzenLaden(GlInterface gl, Instanzplan? plan)
    {
        InstanzenFrei(gl);
        foreach (var s in plan?.Saetze ?? [])
        {
            var (nah, pn) = SatzNetz(gl, s.Nah);
            var (fern, pf) = s.Fern is { } f ? SatzNetz(gl, f) : (null, 0);
            _instanzen.Add(new GlSatz(s, nah, fern, pn, pf));
            if (_instanzLagen.Length < s.Lagen.Length)
            {
                _instanzLagen = new Matrix4x4[s.Lagen.Length];
            }
        }
    }

    private void InstanzenFrei(GlInterface gl)
    {
        foreach (var s in _instanzen)
        {
            s.Nah.Freigeben(gl);
            s.Fern?.Freigeben(gl);
            foreach (var p in new[] { s.LagenNah, s.LagenFern })
            {
                if (p != 0)
                {
                    gl.DeleteBuffer(p);
                }
            }
        }
        _instanzen.Clear();
    }

    /// <summary>
    /// Welle A 0.92.0: die ersten <paramref name="zahl"/> Lagen ordnen: zuerst die Stuecke bis <see cref="IchSicht.KachelnVollBis"/>
    /// vom Auge (waagrecht), dann die bis <see cref="IchSicht.Sichtweite"/>; weiter weg (im vollen Dunst) faellt weg.
    /// Rueckgabe = (Zahl der nahen, Zahl der nahen und mittleren).
    /// </summary>
    private (int Nah, int Sicht) IchNahZuerst(int zahl, Vector2 auge)
    {
        var nah = 0;
        for (var i = 0; i < zahl; i++)
        {
            var t = _instanzLagen[i].Translation;
            if (Vector2.Distance(new Vector2(t.X, t.Z), auge) <= IchSicht.KachelnVollBis)
            {
                (_instanzLagen[nah], _instanzLagen[i]) = (_instanzLagen[i], _instanzLagen[nah]);
                nah++;
            }
        }
        var sicht = nah;
        for (var i = nah; i < zahl; i++)
        {
            var t = _instanzLagen[i].Translation;
            if (Vector2.Distance(new Vector2(t.X, t.Z), auge) <= IchSicht.Sichtweite)
            {
                (_instanzLagen[sicht], _instanzLagen[i]) = (_instanzLagen[i], _instanzLagen[sicht]);
                sicht++;
            }
        }
        return (nah, sicht);
    }

    /// <summary>Netz eines Satzes; mit Instancing im eigenen Vertex-Array mit Puffer fuer die Lagen (Attribute 4-7, eins je Stueck).</summary>
    private unsafe (GlNetz Netz, int Lagen) SatzNetz(GlInterface gl, Netz netz)
    {
        var g = GlNetz.Laden(gl, netz);
        if (!InstancingDa || InstanzenEinzelnFuerTests)
        {
            return (g, 0);
        }
        g.Binden(gl);
        var puffer = gl.GenBuffer();
        gl.BindBuffer(GL_ARRAY_BUFFER, puffer);
        gl.BufferData(GL_ARRAY_BUFFER, new IntPtr(64), IntPtr.Zero, GlDynamicDraw);
        var teiler = (delegate* unmanaged[Stdcall]<uint, uint, void>)_glTeiler;
        for (var k = 0; k < 4; k++)
        {
            gl.VertexAttribPointer(4 + k, 4, GL_FLOAT, 0, 64, new IntPtr(k * 16));
            gl.EnableVertexAttribArray(4 + k);
            teiler((uint)(4 + k), 1);
        }
        gl.BindVertexArray(0);
        return (g, puffer);
    }

    /// <summary>
    /// Alle Saetze dieses Bilds: Stadt immer, Kleingruen nur bis <see cref="GruenWeite"/>; fern die Fernform. Jeder Satz mit
    /// Stuecken im Bild ist ein Aufruf und zaehlt Netz mal Stuecke Dreiecke.
    /// </summary>
    private unsafe void InstanzenZeichnen(GlInterface gl, Matrix4x4 sichtProj, bool fernBild, float abstand, Tageslicht.Licht licht, Vector3 auge)
    {
        if (_instanzen.Count == 0)
        {
            return;
        }
        var mitProgramm = false;
        var instanzTeilJetzt = 0;
        var gesetzt = 0;
        foreach (var s in _instanzen)
        {
            if (s.Satz.Ziel == Instanzen.Gruen && !_gw.Gruen(abstand) && _ichFern is null)
            {
                continue;
            }
            // Welle Grafik G3a: verdeckte Stuecke fallen weg (nicht in der Ich-Sicht der grossen Karte: dort ordnet IchNahZuerst um)
            var zahl = s.Satz.ImBild(new Sichtkegel(sichtProj), _instanzLagen, _ichFern is null ? _zeichenTiefe : null, out var weg, alle: OhneSparenFuerTests);
            if (weg > 0)
            {
                // ohne Verdeckung: so viele Stuecke mehr in derselben Form; ohne Instancing je Stueck ein Aufruf, sonst einer je Satz
                VerdecktZaehlen((long)(s.Nah.Anzahl / 3) * weg, s.LagenNah == 0 ? weg : zahl == 0 ? 1 : 0);
            }
            if (zahl == 0)
            {
                continue;
            }
            var nahZahl = zahl;
            if (_ichFern is { } ich && !OhneSparenFuerTests)
            {
                // Welle A 0.92.0: in der Ich-Sicht (Blick waagrecht weit) nur Stuecke nahe am Auge in voller Form; weiter weg
                // die Fernform, hinter der Sichtweite (voller Dunst) nichts; Kleingruen nur nah (wie sonst bis GruenBis).
                (nahZahl, zahl) = IchNahZuerst(zahl, ich);
                if (s.Satz.Ziel == Instanzen.Gruen)
                {
                    zahl = nahZahl;
                }
                else if (s.Fern is null)
                {
                    nahZahl = zahl;
                }
            }
            var fernAlle = fernBild && s.Fern is not null;
            if (fernAlle)
            {
                nahZahl = 0;
            }
            foreach (var (fern, von, anzahl) in new[] { (false, 0, nahZahl), (true, nahZahl, zahl - nahZahl) })
            {
                if (anzahl <= 0)
                {
                    continue;
                }
                var netz = fern ? s.Fern! : s.Nah;
                var puffer = fern ? s.LagenFern : s.LagenNah;
                if (TeilprobeWeg(netz.Teil))
                {
                    // Teilprobe (B-09 2a): Saetze dieses Teils weglassen
                    continue;
                }
                if (puffer == 0)
                {
                    // ohne Instancing: jedes Stueck ein Aufruf mit dem Programm der Szene
                    for (var i = von; i < von + anzahl; i++)
                    {
                        Zeichnen(gl, netz, _instanzLagen[i], sichtProj);
                        _festAufrufe++;
                        _festDreiecke += netz.Anzahl / 3;
                    }
                    continue;
                }
                // B-08 (B3): Programm des Teils dieses Netzes (Baeume: Baum-Programm); Werte des Bilds beim ersten Gebrauch je Teil
                var teil = InstanzTeil(netz.Teil);
                var io = _instanzTeile[teil];
                var tanneOrte = io?.Tanne ?? _instanzTanneOrte;
                if (!mitProgramm || teil != instanzTeilJetzt)
                {
                    gl.UseProgram(io?.Programm ?? _instanzProgramm);
                    if ((gesetzt & (1 << teil)) == 0)
                    {
                        gl.UniformMatrix4fv(io?.SichtProj ?? _instanzOrtSichtProj, 1, false, &sichtProj);
                        gl.Uniform1f(io?.Hell ?? _instanzOrtHell, (_bildDunkel ? 0.72f : 1f) * licht.Hell);
                        LichtSetzen(gl, io?.Licht ?? _instanzLichtOrte, licht, auge);
                        DunstSetzen(gl, io?.Dunst ?? _instanzDunstOrte);
                        gl.Uniform1f(io?.Durch ?? _instanzOrtDurch, 0f);
                        gesetzt |= 1 << teil;
                    }
                    mitProgramm = true;
                    instanzTeilJetzt = teil;
                }
                _aufrufeTeil[teil]++;
                // A 1.51.0 (P12-642 Nachtrag, P12-644): Tannen-Satz mit Wahl je Baum (Fernform: nur Schnee, Groesse wie das Original)
                var streck = Tannenersatz.Streckung(s.Satz.Modell);
                gl.Uniform1f(tanneOrte[0], streck is null ? 0f : 1f);
                gl.Uniform1f(tanneOrte[1], Tannenersatz.Saat);
                gl.Uniform1f(tanneOrte[2], streck is { } sb && !fern ? sb.X : 1f);
                gl.Uniform1f(tanneOrte[3], streck is { } sh && !fern ? sh.Y : 1f);
                gl.Uniform1f(tanneOrte[4], streck?.Z ?? 0f);
                // A 1.51.0 (P12-650): Laub-Satz mit Form je Baum (Fernform: das Original, nicht verformt)
                gl.Uniform1f(tanneOrte[5], !fern && Laubersatz.SatzHoehe(s.Satz.Modell) is { } lh ? lh : 0f);
                netz.Binden(gl);
                gl.BindBuffer(GL_ARRAY_BUFFER, puffer);
                fixed (Matrix4x4* lagen = _instanzLagen)
                {
                    gl.BufferData(GL_ARRAY_BUFFER, new IntPtr(anzahl * 64), new IntPtr(lagen + von), GlDynamicDraw);
                }
                ((delegate* unmanaged[Stdcall]<int, int, int, IntPtr, int, void>)_glInstanziert)(GL_TRIANGLES, netz.Anzahl, GlUnsignedInt, IntPtr.Zero, anzahl);
                _aufrufe++;
                _dreiecke += (long)(netz.Anzahl / 3) * anzahl;
                _festAufrufe++;
                _festDreiecke += (long)(netz.Anzahl / 3) * anzahl;
            }
        }
        if (mitProgramm)
        {
            ProgrammNormal(gl);
        }
    }
}
