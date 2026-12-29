using Godot;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Kulisse ueber Bilddateien (Weisungen ARK-104/107): alle Gebaeude, Baeume, Felsen und Graeser teilen sich EIN Bildfeld („Stoffe“), der Boden
/// ein zweites. Die Nummer des Stoffs steht im Netz (Farbe, Alpha x 32; 32 = ohne Bild), die Bildlage in CUSTOM0; so bleibt jedes Netz ein Aufruf.
/// Leute, Wesen und Drache benutzen nichts davon, sie bleiben echte Koerper. Bilder: werkzeuge/arkade/aeterna/bilder/kulisse.py.
/// </summary>
public sealed class AeKulisse
{
    /// <summary>Ab hier sind die Stoffe Ausschnitte (Laub, Nadeln, Gras, Blumen, Laubkugel, Beeren).</summary>
    public const int ErstesLaub = 11;

    public const int Holz = 2;

    /// <summary>Fuer alle Stoffe: Bild holen, Laub ausschneiden, Neigung aus dem Bild. Kommt in fragment() vor die Farbe; danach gilt <c>stoff_farbe</c>.</summary>
    public const string StoffTeil = """
        uniform sampler2DArray stoffe : filter_linear_mipmap, repeat_enable;
        uniform sampler2DArray stoffe_neigung : filter_linear_mipmap, repeat_enable;
        varying vec2 lage;
        varying flat int schicht;
        // Neigung aus dem Bild ohne gespeicherte Tangenten: die Richtung der Bildachsen folgt aus Ort und Bildlage der Nachbarpunkte
        vec3 geneigt(vec3 n, vec3 ort, vec2 l, vec2 xy) {
            vec3 px = dFdx(ort); vec3 py = dFdy(ort);
            vec2 lx = dFdx(l); vec2 ly = dFdy(l);
            vec3 qx = cross(py, n); vec3 qy = cross(n, px);
            vec3 t = qx * lx.x + qy * ly.x;
            vec3 b = qx * lx.y + qy * ly.y;
            float g = inversesqrt(max(max(dot(t, t), dot(b, b)), 1e-12));
            float s = sign(dot(px, qx));
            return normalize(n + (t * xy.x - b * xy.y) * g * s);
        }
        """;

    /// <summary>Stufe niedrig: Kulisse ohne Relief-Bilder. Das halbiert die Bildzugriffe je Bildpunkt; das Relief faellt dort ohne Schatten kaum auf.</summary>
    public static bool Einfach { get; set; }

    /// <summary>
    /// Laub, Gras, Blumen, Laubkugel, Beeren (Schicht 11 und 13 bis 16): jede Tafel liegt im Modell fast als Punkt und wird hier zur Kamera hin aufgespannt. Fest stehende Tafeln sah man
    /// von der Seite als lange Striche in der Krone. Die ganzen Zahlen der Bildlage tragen Breite (x, je 2 cm) und Drehung (y, je 0,7) (kulisse_blender.py, „bueschel“).
    /// </summary>
    public const string StoffVertex = """
        lage = CUSTOM0.xy; schicht = int(round(COLOR.a * 32.0));
        if (schicht >= 11 && schicht != 12 && schicht < 32) {
            float breite = floor(lage.x) * 0.02;
            float dreh = floor(lage.y) * 0.7;
            lage = fract(lage);
            // Gras und Blumen (13, 14) stehen mit dem Fuss auf dem Boden, Laub und Beeren haengen mit der Mitte
            vec2 ecke = vec2(lage.x - 0.5, (schicht == 13 || schicht == 14 ? 1.0 : 0.5) - lage.y) * breite;
            ecke = vec2(ecke.x * cos(dreh) - ecke.y * sin(dreh), ecke.x * sin(dreh) + ecke.y * cos(dreh));
            vec3 zur_kamera = INV_VIEW_MATRIX[0].xyz * ecke.x + INV_VIEW_MATRIX[1].xyz * ecke.y;
            mat3 m = mat3(MODEL_MATRIX);
            // zurueck in die Achsen des Modells; Baeume sind nur gleichmaessig vergroessert, die Tafel waechst mit
            VERTEX += transpose(m) * zur_kamera / length(m[0]);
            // Laubkugel (15): das Licht laeuft rund ueber die flache Tafel, zur Haelfte zaehlt die Lage in der Krone
            if (schicht == 15) { NORMAL = normalize(NORMAL * 0.8 + transpose(m) * normalize(zur_kamera / breite * 2.0 + INV_VIEW_MATRIX[2].xyz * 0.45) / length(m[0])); }
        }
        """;

    public const string StoffFragment = """
        vec3 stoff_farbe = vec3(1.0);
        float stoff_rau = 0.75;
        if (schicht > 0 && schicht < 32) {
            vec4 bild = texture(stoffe, vec3(lage, float(schicht)));
            if (schicht >= 11) {
                // in der Ferne mitteln sich duenne Blaetter weg: Deckung mit der Verkleinerung anheben, sonst werden Baeume licht
                vec2 dx = dFdx(lage) * 512.0; vec2 dy = dFdy(lage) * 512.0;
                float stufe = max(0.0, 0.5 * log2(max(dot(dx, dx), dot(dy, dy))));
                float deckung = bild.a * (1.0 + stufe * 0.25);
                if (deckung < 0.5) { discard; }
            }
            stoff_farbe = bild.rgb * 2.0;
            #ifdef EINFACH
            stoff_rau = 0.85;
            #else
            vec3 neig = texture(stoffe_neigung, vec3(lage, float(schicht))).rgb;
            stoff_rau = neig.b;
            NORMAL = geneigt(NORMAL, VERTEX, lage, neig.rg * 2.0 - 1.0);
            #endif
        }
        """;

    public const string GelaendeShader = """
        shader_type spatial;
        render_mode cull_disabled;
        uniform sampler2DArray boden : source_color, filter_linear_mipmap, repeat_enable;
        uniform sampler2DArray boden_neigung : filter_linear_mipmap, repeat_enable;
        // R = dicht ueber dem Boden steht etwas, G = Wald, B = Baumkrone darueber
        uniform sampler2D grund : filter_linear, repeat_disable;
        uniform vec2 sonne_versatz = vec2(0.0);
        uniform float kronen_schatten = 0.5;
        uniform vec4 lichter[16];
        uniform int anzahl = 0;
        uniform float nacht = 0.0;
        """ + AeBild.NebelTeil + """
        varying vec3 farbe;
        varying vec3 hoch;
        void vertex() { welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; farbe = COLOR.rgb; hoch = NORMAL; }
        // ein Boden dazu; hoehere Stellen des Bildes gewinnen am Uebergang (Steine ragen aus dem Gras, statt durchzuscheinen)
        // stufe = Verkleinerung des Bildes; vorher gerechnet, denn hinter der Abfrage kennt die Grafik keine Nachbarpunkte mehr
        void dazu(float art, float w, vec2 uv, float stufe, inout vec3 c, inout vec3 n, inout float summe) {
            if (w < 0.02) { return; }
            vec4 b = textureLod(boden, vec3(uv, art), stufe);
            float g = w * w * exp(b.a * 5.0);
            c += b.rgb * g;
            #ifndef EINFACH
            n += textureLod(boden_neigung, vec3(uv, art), stufe).rgb * g;
            #endif
            summe += g;
        }
        void fragment() {
            vec2 karte = vec2((welt.x - bereich.x) * bereich.z, (welt.z - bereich.y) * bereich.w);
            vec3 g = texture(grund, karte).rgb;
            float krone = texture(grund, karte + sonne_versatz).b;
            float fels = clamp(farbe.r * 1.5, 0.0, 1.0);
            float kies = clamp(farbe.g * 1.2, 0.0, 1.0) * (1.0 - fels * 0.8);
            float weg = farbe.b * (1.0 - fels) * (1.0 - kies);
            float rest = max(0.0, 1.0 - fels - kies - weg);
            float wald = smoothstep(0.15, 0.7, g.g) * rest;
            // grosse Flecken gegen sichtbare Wiederholung: dasselbe Bild noch einmal, stark vergroessert
            float fleck = texture(boden, vec3(welt.zx * 0.031, 1.0)).a;
            #ifdef EINFACH
            float fleck2 = fleck;
            #else
            float fleck2 = texture(boden, vec3(welt.xz * 0.013 + 0.3, 2.0)).a;
            #endif
            vec3 wx = dFdx(welt); vec3 wy = dFdy(welt);
            float stufe = 0.5 * log2(max(dot(wx, wx), dot(wy, wy)) + 1e-9) + log2(512.0 * 0.27) - 0.3;
            wald = clamp(wald + (fleck - 0.62) * 1.4 * rest, 0.0, rest);
            vec3 c = vec3(0.0); vec3 n = vec3(0.0); float summe = 0.0001;
            vec2 uv = welt.xz * 0.27;
            dazu(0.0, rest - wald, uv, stufe, c, n, summe);
            dazu(1.0, wald, uv * 0.9, stufe, c, n, summe);
            // steile Waende: das Bild laeuft den Hang hinunter weiter, statt sich zu strecken
            dazu(2.0, fels, vec2(welt.x, welt.z - sign(hoch.z * hoch.y) * welt.y) * 0.3, stufe, c, n, summe);
            dazu(3.0, weg, uv, stufe, c, n, summe);
            dazu(4.0, kies, uv * 1.3, stufe + 0.4, c, n, summe);
            c /= summe; n /= summe;
            c *= mix(0.78, 1.22, fleck2) * mix(vec3(1.0), mix(vec3(0.9, 1.0, 0.86), vec3(1.16, 1.05, 0.82), fleck), rest);
            c *= (1.0 - 0.5 * g.r) * (1.0 - kronen_schatten * krone * (1.0 - nacht));
            float e = erkundet(welt);
            float ring = 0.0; float innen = 0.0;
            for (int i = 0; i < anzahl; i++) {
                float d = length(welt.xz - lichter[i].xy);
                float r = lichter[i].z;
                innen = max(innen, smoothstep(r, r - 2.0, d) * lichter[i].w);
                ring = max(ring, smoothstep(0.35, 0.0, abs(d - r)) * lichter[i].w);
            }
            ALBEDO = neblig(nachts(c, nacht * (1.0 - innen)), e);
            #ifdef EINFACH
            ROUGHNESS = 0.9;
            #else
            vec2 xy = n.rg * 2.0 - 1.0;
            NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(xy.x, 0.0, -xy.y, 0.0)).xyz * 0.9);
            ROUGHNESS = clamp(n.b, 0.6, 1.0);
            #endif
            SPECULAR = 0.3;
            EMISSION = nacht * e * (vec3(1.0, 0.72, 0.38) * ring * 0.9 + vec3(0.32, 0.22, 0.12) * innen * 0.35);
        }
        """;

    public static TextureLayered Feld(string datei) => GD.Load<TextureLayered>("res://arkade/arkade_aeterna_a/grafik/" + datei);

    // ---------------- Bodenbild: wo etwas steht, wo Wald ist, wo Kronen Schatten werfen
    private const int JeMeter = 4;
    public static readonly int Breit = (int)((AeKarte.X1 - AeKarte.X0) * JeMeter), Tief = (int)((AeKarte.Z1 - AeKarte.Z0) * JeMeter);

    /// <summary>Ein Fleck: Mitte, Halbmesser (m), Kanal (0 steht, 1 Wald, 2 Krone), Staerke.</summary>
    public readonly record struct Fleck(float X, float Z, float R, int Kanal, float Staerke);

    /// <summary>Malt alle Flecken mit weichem Rand; laeuft auf einem Nebenstrang und fasst nichts von Godot an.</summary>
    public static byte[] Malen(List<Fleck> flecken)
    {
        var b = new byte[Breit * Tief * 3];
        foreach (var f in flecken)
        {
            var (mx, mz, r) = ((f.X - AeKarte.X0) * JeMeter, (f.Z - AeKarte.Z0) * JeMeter, f.R * JeMeter);
            var (x0, x1) = (Math.Max(0, (int)(mx - r)), Math.Min(Breit - 1, (int)(mx + r) + 1));
            var (z0, z1) = (Math.Max(0, (int)(mz - r)), Math.Min(Tief - 1, (int)(mz + r) + 1));
            for (var z = z0; z <= z1; z++)
            {
                for (var x = x0; x <= x1; x++)
                {
                    var (dx, dz) = (x + 0.5f - mx, z + 0.5f - mz);
                    var q = 1 - (((dx * dx) + (dz * dz)) / (r * r));
                    if (q <= 0)
                    {
                        continue;
                    }
                    var k = (((z * Breit) + x) * 3) + f.Kanal;
                    var wert = (int)(q * f.Staerke * 255);
                    // Wald zaehlt zusammen (viele Baeume = dichter Wald), sonst gilt der staerkste Fleck
                    b[k] = (byte)Math.Min(255, f.Kanal == 1 ? b[k] + wert : Math.Max(b[k], wert));
                }
            }
        }
        return b;
    }

    // ---------------- Gras und Blumen
    private const int Zelle = 8;
    private const int Zahlen = 16; // je Bueschel: 12 Lage, 4 Farbe
    public const int HoechstensBueschel = 1500;
    private readonly List<(Vector3 Mitte, float[] Gras, float[] Blumen)> _zellen = [];
    private readonly List<int> _sichtbar = [];
    private List<int> _vorher = [];

    /// <summary>Verteilt die Bueschel fest ueber die Karte (immer gleich), nicht auf Wegen, im Fluss, am Fels oder unter Gebaeuden.</summary>
    public void Verteilen(AeSim sim, Func<Vector3, bool> frei)
    {
        _zellen.Clear();
        _vorher = [-1];
        var dichte = new FastNoiseLite { Seed = 77, Frequency = 0.05f };
        var r = new RandomNumberGenerator { Seed = 4711 };
        for (var x = AeKarte.X0; x < AeKarte.X1; x += Zelle)
        {
            for (var z = AeKarte.Z0; z < AeKarte.Z1; z += Zelle)
            {
                var gras = new List<float>();
                var blumen = new List<float>();
                for (var i = 0; i < Zelle * Zelle * 0.7f; i++)
                {
                    var p = new Vector3(x + (r.Randf() * Zelle), 0, z + (r.Randf() * Zelle));
                    var (dreh, gr, hell, art) = (r.Randf() * Mathf.Tau, r.RandfRange(0.7f, 1.35f), r.RandfRange(0.8f, 1.15f), r.Randf());
                    var d = dichte.GetNoise2D(p.X, p.Z);
                    if (r.Randf() > 0.55f + (d * 1.6f) || p.X > AeKarte.X1 || p.Z > AeKarte.Z1 || AeSim.AufWeg(p) || sim.Karte.ImFluss(p, 0.9f)
                        || AeSim.Flach(p, AeKarte.Lager) < 9.5f || AeSim.Flach(p, AeKarte.Obelisk) < 5 || !frei(p))
                    {
                        continue;
                    }
                    p = sim.Karte.Auf(p);
                    if (Mathf.Abs(sim.Karte.Boden(p.X + 0.5f, p.Z) - p.Y) + Mathf.Abs(sim.Karte.Boden(p.X, p.Z + 0.5f) - p.Y) > 0.35f)
                    {
                        continue;
                    }
                    var b = new Basis(Vector3.Up, dreh).Scaled(Vector3.One * gr);
                    var l = art < 0.09f && d > -0.1f ? blumen : gras;
                    l.AddRange([b.X.X, b.Y.X, b.Z.X, p.X, b.X.Y, b.Y.Y, b.Z.Y, p.Y - 0.03f, b.X.Z, b.Y.Z, b.Z.Z, p.Z, hell, hell, hell * 0.95f, 1]);
                }
                if (gras.Count + blumen.Count > 0)
                {
                    var m = new Vector3(x + (Zelle / 2), 0, z + (Zelle / 2));
                    _zellen.Add((sim.Karte.Auf(m), [.. gras], [.. blumen]));
                }
            }
        }
    }

    /// <summary>Waehlt die Felder im Bild; schreibt nur, wenn sich die Auswahl aendert (ein einziger Aufruf je Netz statt einer je Bueschel).</summary>
    public void Zeigen(Camera3D kamera, Func<Vector3, bool> imBild, MultiMesh gras, MultiMesh blumen)
    {
        _sichtbar.Clear();
        var auge = kamera.GlobalPosition;
        var platz = HoechstensBueschel;
        foreach (var i in Enumerable.Range(0, _zellen.Count).Where(i => _zellen[i].Mitte.DistanceTo(auge) < Weit + Zelle).OrderBy(i => _zellen[i].Mitte.DistanceSquaredTo(auge)))
        {
            if (imBild(_zellen[i].Mitte))
            {
                platz -= _zellen[i].Gras.Length / Zahlen;
                if (platz < 0)
                {
                    break;
                }
                _sichtbar.Add(i);
            }
        }
        _sichtbar.Sort();
        if (_sichtbar.SequenceEqual(_vorher))
        {
            return;
        }
        _vorher = [.. _sichtbar];
        Schreiben(gras, z => z.Gras);
        Schreiben(blumen, z => z.Blumen);
    }

    /// <summary>Bis hierhin (m von der Kamera) steht Gras; davor wird es im Shader immer kleiner, damit nichts aufspringt.</summary>
    public const float Weit = 58;

    private readonly float[] _puffer = new float[HoechstensBueschel * Zahlen];

    private void Schreiben(MultiMesh mm, Func<(Vector3 Mitte, float[] Gras, float[] Blumen), float[]> teil)
    {
        if (mm.InstanceCount != HoechstensBueschel)
        {
            mm.InstanceCount = HoechstensBueschel;
        }
        var n = 0;
        foreach (var i in _sichtbar)
        {
            var q = teil(_zellen[i]);
            q.CopyTo(_puffer, n);
            n += q.Length;
        }
        mm.Buffer = _puffer;
        mm.VisibleInstanceCount = n / Zahlen;
    }
}
