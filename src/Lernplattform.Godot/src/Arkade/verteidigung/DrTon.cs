using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Geraeusche des Spiels, beim Start selbst erzeugt (keine fremden Tondateien). Die Lautstaerke regelt der gemeinsame Kanal der Grundlage
/// (<see cref="ArkadeTon"/>). Musik gibt es noch nicht: Nicos Lied „Die Drachen“ liegt nicht als Tondatei vor.
/// </summary>
public sealed partial class DrTon : Node
{
    private const int Rate = 22050;
    private const int Stimmen = 10;

    /// <summary>Name, Tonhoehen in Hz (nacheinander, jede um <c>Schritt</c> spaeter), Dauer, Rauschanteil, Abfall der Tonhoehe, Lautstaerke, Mindestabstand.</summary>
    private sealed record Klang(string Name, float[] Hz, float Dauer, float Rauschen = 0, float Fall = 0, float Laut = 0.5f, float Abstand = 0.08f, float Schritt = 0.09f, float Glocke = 0);

    private static readonly Klang[] Liste =
    [
        new("knopf", [760], 0.05f, Laut: 0.28f),
        new("nein", [190, 150], 0.12f, Laut: 0.35f, Schritt: 0.1f),
        new("bauen", [262, 392], 0.28f, Rauschen: 0.35f, Laut: 0.5f),
        new("ausbauen", [392, 523, 659], 0.32f, Rauschen: 0.1f, Laut: 0.48f, Glocke: 0.3f),
        new("verkaufen", [440, 294], 0.22f, Rauschen: 0.3f, Laut: 0.42f),
        new("welle", [147, 196], 0.9f, Rauschen: 0.05f, Laut: 0.62f, Schritt: 0.28f, Glocke: 0.15f),
        new("welle_geschafft", [523, 659, 784], 0.5f, Laut: 0.42f, Glocke: 0.35f),
        new("kristall", [1320], 0.16f, Laut: 0.2f, Fall: 0.35f, Abstand: 0.09f, Glocke: 0.5f),
        new("pfeil", [620], 0.08f, Rauschen: 0.7f, Fall: 0.5f, Laut: 0.16f, Abstand: 0.09f),
        new("kugel", [85], 0.32f, Rauschen: 0.55f, Fall: 0.5f, Laut: 0.5f, Abstand: 0.15f),
        new("gift", [210, 260], 0.22f, Rauschen: 0.45f, Laut: 0.24f, Abstand: 0.25f),
        new("atem", [330], 0.24f, Rauschen: 0.75f, Fall: 0.6f, Laut: 0.36f, Abstand: 0.15f),
        new("treffer", [170], 0.07f, Rauschen: 0.4f, Laut: 0.2f, Abstand: 0.07f),
        new("besiegt", [420], 0.26f, Rauschen: 0.3f, Fall: 0.75f, Laut: 0.36f, Abstand: 0.1f),
        new("obelisk", [98, 92], 0.7f, Rauschen: 0.12f, Laut: 0.68f, Schritt: 0.05f, Glocke: 0.4f),
        new("ruf", [220, 330, 440], 0.75f, Rauschen: 0.25f, Laut: 0.62f, Glocke: 0.25f),
        new("bereit", [660, 880], 0.3f, Laut: 0.3f, Glocke: 0.4f),
        new("chronik", [587, 740, 880], 0.45f, Laut: 0.3f, Glocke: 0.5f),
        new("sieg", [392, 494, 587, 784], 1.3f, Laut: 0.6f, Schritt: 0.17f, Glocke: 0.35f),
        new("niederlage", [294, 233, 175], 1.2f, Laut: 0.55f, Schritt: 0.26f, Glocke: 0.2f),
    ];

    private readonly float _laut;
    private readonly Dictionary<string, (AudioStreamWav Ton, float Abstand)> _toene = [];
    private readonly Dictionary<string, double> _zuletzt = [];
    private readonly AudioStreamPlayer[] _spieler = new AudioStreamPlayer[Stimmen];
    private double _zeit;
    private int _naechster;

    public DrTon() : this(1)
    {
    }

    public DrTon(float laut) => _laut = laut;

    /// <summary>Welche Geraeusche schon zu hoeren waren (Proben).</summary>
    public IReadOnlyCollection<string> Gespielt => _zuletzt.Keys;

    public static IEnumerable<string> Namen => Liste.Select(k => k.Name);

    public override void _Ready()
    {
        Name = "Geraeusche";
        ProcessMode = ProcessModeEnum.Always;
        foreach (var k in Liste)
        {
            _toene[k.Name] = (Erzeugen(k), k.Abstand);
        }
        for (var i = 0; i < Stimmen; i++)
        {
            AddChild(_spieler[i] = new AudioStreamPlayer { VolumeDb = Mathf.LinearToDb(Math.Max(0.0001f, _laut)) - 6 });
        }
    }

    public override void _Process(double delta) => _zeit += delta;

    /// <summary>Derselbe Klang kommt nie zu dicht hintereinander: zehn Tuerme klingen sonst wie ein Presslufthammer.</summary>
    public void Spielen(string name)
    {
        var (ton, abstand) = _toene[name];
        if (_zuletzt.TryGetValue(name, out var t) && _zeit - t < abstand)
        {
            return;
        }
        _zuletzt[name] = _zeit;
        var spieler = _spieler.FirstOrDefault(s => !s.Playing) ?? _spieler[_naechster = (_naechster + 1) % Stimmen];
        spieler.Stream = ton;
        spieler.Play();
    }

    private static AudioStreamWav Erzeugen(Klang k)
    {
        var laenge = k.Dauer + (k.Schritt * (k.Hz.Length - 1));
        var summe = new float[(int)(Rate * laenge)];
        var zufall = new Random(7);
        for (var n = 0; n < k.Hz.Length; n++)
        {
            var ab = (int)(Rate * k.Schritt * n);
            var phase = 0f;
            var dumpf = 0f;
            for (var i = 0; i < (int)(Rate * k.Dauer) && ab + i < summe.Length; i++)
            {
                var t = i / (float)Rate;
                var anteil = t / k.Dauer;
                phase += k.Hz[n] * (1 - (k.Fall * anteil)) / Rate;
                dumpf = Mathf.Lerp(dumpf, ((float)zufall.NextDouble() * 2) - 1, 0.35f);
                var grund = (MathF.Sin(MathF.Tau * phase) * 0.75f) + (MathF.Sin(MathF.Tau * phase * 2) * 0.17f) + (MathF.Sin(MathF.Tau * phase * 2.76f) * k.Glocke * MathF.Exp(-anteil * 5));
                var huelle = Math.Min(1, t / 0.006f) * MathF.Exp(-anteil * 4.2f) * Math.Min(1, (1 - anteil) * 12);
                summe[ab + i] += Mathf.Lerp(grund, dumpf * 1.4f, k.Rauschen) * huelle * k.Laut;
            }
        }
        var daten = new byte[summe.Length * 2];
        for (var i = 0; i < summe.Length; i++)
        {
            BitConverter.TryWriteBytes(daten.AsSpan(i * 2), (short)(Math.Clamp(summe[i], -1, 1) * 32000));
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = daten };
    }
}
