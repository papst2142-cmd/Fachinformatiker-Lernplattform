using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Alle Giftwolken (Weisungen AE-14, AE-19, AE-65). In der Grundstellung (niedrig, passend fuer das Lenovo) sind es weiche Ballen in einem
/// MultiMesh. In der hoeheren Stufe mit Forward+ ist jede Wolke ein Nebelkoerper (<c>FogVolume</c>); gewaehlt wird beim Start, nie von selbst.
/// Alles laeuft in Spielzeit und kommt aus dem Spielstand: in der Pause steht der Nebel.
/// </summary>
public sealed partial class DrNebel : Node3D
{
    /// <summary>So viele Wolken kennt der Shader der Wesen; mehr stehen nie zugleich, die aeltesten fielen weg.</summary>
    public const int Hoechstens = 24;
    private const int BallenBund = 30, BallenAllein = 22, Zahlen = 20;   // Zahlen je Ballen: 12 Lage, 4 Farbe, 4 Angaben

    /// <summary>Eine Farbe fuer beide Wege, wie auf dem Bildschirm (sRGB).</summary>
    private static readonly Color Farbe = new(0.62f, 0.78f, 0.24f);
    private static readonly Color Dunkel = new(0.26f, 0.42f, 0.12f);

    private readonly DrSim _sim;
    private readonly List<(FogVolume Koerper, ShaderMaterial Stoff)> _koerper = [];
    private readonly ImageTexture3D? _rausch;
    private readonly MultiMesh? _ballen;
    private readonly float[] _puffer = [];
    private readonly List<(float Tiefe, Vector3 Ort, float Gross, float Los, Color Farbe)> _liste = [];

    /// <param name="sim">Der Spielstand.</param>
    /// <param name="volumen">Nebelkoerper statt Ballen, siehe <see cref="Volumen"/>; die Farbprobe zeigt beide an derselben Stelle.</param>
    public DrNebel(DrSim sim, bool volumen)
    {
        _sim = sim;
        if (volumen)
        {
            // sofort gerechnet: NoiseTexture3D braucht einige Bilder und waere bei der ersten Wolke leer
            using var rausch = new FastNoiseLite { Seed = 7, Frequency = 0.09f, FractalOctaves = 3 };
            var bilder = rausch.GetSeamlessImage3D(48, 48, 48);
            _rausch = new ImageTexture3D();
            _rausch.Create(bilder[0].GetFormat(), 48, 48, 48, false, bilder);
            Koerper(0);   // Shader schon beim Start der Mission bereit, nicht erst bei der ersten Wolke
            return;
        }
        _puffer = new float[Hoechstens * BallenBund * Zahlen];
        _ballen = DrGeschosse.Neu(ArkadeFesthalten.Halten(new QuadMesh()), Hoechstens * BallenBund);
        var stoff = DrGeschosse.WeicherStoff();
        stoff.RenderPriority = 1;   // die Wesen (2) kommen danach
        AddChild(DrGeschosse.Knoten(_ballen, stoff, sim));
    }

    /// <summary>Volumennebel gehoert zur gewaehlten hoeheren Grafikstufe (Weisung AE-66a) und braucht Forward+; sonst sind es Ballen.</summary>
    public static bool Volumen(ArkadeGrafik grafik) => grafik != ArkadeGrafik.Niedrig && RenderingServer.GetCurrentRenderingMethod() == "forward_plus";

    /// <summary>Zeichnet dieser Nebel mit Nebelkoerpern?</summary>
    public bool IstVolumen => _ballen is null;

    /// <summary>x, z, Radius und Staerke (0 bis 1) der Wolken im letzten Bild; die ersten <see cref="Zahl"/> gelten.</summary>
    public Vector4[] Orte { get; } = new Vector4[Hoechstens];

    public int Zahl { get; private set; }

    /// <summary>Gegenprobe: Anteil der Dichte, 1 = wie im Spiel.</summary>
    public float DichteFuerProbe { get; set; } = 1;

    /// <summary>Farbe der hellen Schwaden; die Gegenprobe setzt hier das alte Beige.</summary>
    public Color FarbeFuerProbe { get; set; } = Farbe;

    public void FarbeZurueck() => FarbeFuerProbe = Farbe;

    /// <summary>Nur die Nebelkoerper geben Nebel, die Welt bleibt klar. Ohne Forward+ laesst Godot diese Angaben liegen.</summary>
    public static void Einrichten(Godot.Environment e, ArkadeGrafik grafik)
    {
        if (!Volumen(grafik))
        {
            return;
        }
        e.VolumetricFogEnabled = true;
        e.VolumetricFogDensity = 0;
        e.VolumetricFogLength = 64;
        e.VolumetricFogDetailSpread = 1;   // die Uebersicht schaut aus 18 bis 44 m: gleich fein in der ganzen Tiefe
        e.VolumetricFogAmbientInject = 0.15f;
        e.VolumetricFogAnisotropy = 0.4f;
        e.VolumetricFogGIInject = 0;
        e.VolumetricFogTemporalReprojectionEnabled = false;   // sonst zoege der Nebel beim Schwenken der Kamera nach
        var (breit, tief) = grafik switch { ArkadeGrafik.Mittel => (128, 96), _ => (192, 128) };
        RenderingServer.EnvironmentSetVolumetricFogVolumeSize(breit, tief);
    }

    private static float Staerke(DrWolke w, float zeit) => Mathf.Clamp(Math.Min((zeit - w.Von) / 0.45f, (w.Bis - zeit) / 0.7f), 0, 1);

    /// <summary><paramref name="blick"/> = Blickrichtung der Kamera: nach ihr werden die Ballen von hinten nach vorn geordnet.</summary>
    public void Zeigen(Vector3 blick)
    {
        var wolken = Visible ? _sim.Wolken.TakeLast(Hoechstens).ToArray() : [];
        Zahl = wolken.Length;
        for (var i = 0; i < Zahl; i++)
        {
            var w = wolken[i];
            Orte[i] = new Vector4(w.Ort.X, w.Ort.Y, w.Radius * 1.25f, Staerke(w, _sim.Zeit));
        }
        if (_ballen is null)
        {
            for (var i = 0; i < Math.Max(Zahl, _koerper.Count); i++)
            {
                var k = Koerper(i);
                k.Koerper.Visible = i < Zahl;
                if (i < Zahl)
                {
                    Setzen(k, wolken[i]);
                }
            }
            return;
        }
        _liste.Clear();
        foreach (var w in wolken)
        {
            Ballen(w, blick);
        }
        _liste.Sort((a, b) => b.Tiefe.CompareTo(a.Tiefe));
        for (var i = 0; i < _liste.Count; i++)
        {
            var b = _liste[i];
            var f = b.Farbe.SrgbToLinear();
            ReadOnlySpan<float> werte = [b.Gross, 0, 0, b.Ort.X, b.Los * Mathf.Tau, 0, 0, b.Ort.Y, 1, 0, 1, b.Ort.Z, f.R, f.G, f.B, b.Farbe.A, DrGeschosse.GiftArt, b.Los, 0.9f, _sim.Zeit];
            werte.CopyTo(_puffer.AsSpan(i * Zahlen));
        }
        DrGeschosse.Abgeben(_ballen, _puffer, _liste.Count);
    }

    private (FogVolume Koerper, ShaderMaterial Stoff) Koerper(int i)
    {
        while (_koerper.Count <= i)
        {
            var stoff = DrBild.Shader("giftnebel");
            stoff.SetShaderParameter("rausch", _rausch!);
            var k = new FogVolume { Shape = RenderingServer.FogVolumeShape.Box, Material = stoff, Visible = false };
            AddChild(k);
            _koerper.Add((k, stoff));
        }
        return _koerper[i];
    }

    /// <summary>Im Giftbund eine Wand, deutlich hoeher als die Wesen; ein einzelner Kelch macht eine kleine Wolke ohne Luecken.</summary>
    private void Setzen((FogVolume Koerper, ShaderMaterial Stoff) k, DrWolke w)
    {
        var hoch = w.Bund ? 3.6f : 2.2f;
        var breit = w.Radius * 2.45f;   // der Rand laeuft weich aus, sichtbar bleibt etwa der Umkreis der Wirkung
        k.Koerper.Size = new Vector3(breit, hoch + 2.6f, breit);
        k.Koerper.Position = _sim.Karte.Stand(w.Ort, (hoch / 2) + 0.6f);
        k.Stoff.SetShaderParameter("farbe", FarbeFuerProbe);
        k.Stoff.SetShaderParameter("dunkel", FarbeFuerProbe == Farbe ? Farbe.Lerp(Dunkel, 0.6f) : FarbeFuerProbe);
        k.Stoff.SetShaderParameter("boden", _sim.Karte.Hoehe(w.Ort));
        k.Stoff.SetShaderParameter("hoehe", hoch);
        k.Stoff.SetShaderParameter("luecken", w.Bund ? 1 : 0);
        k.Stoff.SetShaderParameter("dichte", w.Bund ? 16 : 5);
        k.Stoff.SetShaderParameter("anteil", DichteFuerProbe);
        k.Stoff.SetShaderParameter("staerke", Staerke(w, _sim.Zeit));
        k.Stoff.SetShaderParameter("zeit", _sim.Zeit);
    }

    /// <summary>Ballen in der Kreisflaeche (Sonnenblumen-Muster), im Giftbund dichter und hoeher; sie kreisen langsam.</summary>
    private void Ballen(DrWolke w, Vector3 blick)
    {
        var zahl = w.Bund ? BallenBund : BallenAllein;
        var mitte = _sim.Karte.Hoehe(w.Ort);
        var da = Staerke(w, _sim.Zeit);
        for (var i = 0; i < zahl; i++)
        {
            var los = (i * 0.618f) % 1;
            var r = Mathf.Sqrt((i + 0.5f) / zahl);
            var winkel = (i * 2.4f) + ((_sim.Zeit - w.Von) * 0.25f * (1.2f - r));
            var p = _sim.Karte.Stand(w.Ort + (new Vector2(Mathf.Cos(winkel), Mathf.Sin(winkel)) * r * w.Radius * (0.55f + (0.35f * da))));
            // auf einer Bruecke bleibt die Wolke oben, statt am Rand ins Flussbett zu fallen
            p.Y = Math.Max(p.Y, mitte - 0.3f) + 0.35f + ((1 - (r * 0.7f)) * (0.35f + los) * (w.Bund ? 1.5f : 0.9f));
            var farbe = new Color(Farbe.Lerp(Dunkel, (i % 3) * 0.45f), da * (w.Bund ? 0.68f : 0.55f) * DichteFuerProbe);
            _liste.Add((p.Dot(blick), p, w.Radius * (0.62f + (0.25f * los)) * (0.6f + (0.4f * da)), los, farbe));
        }
    }
}
