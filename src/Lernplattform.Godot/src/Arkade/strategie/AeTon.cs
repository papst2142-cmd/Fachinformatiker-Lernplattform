using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Einfache Geraeusche des Prototyps, im Spiel erzeugt (keine fremden Tondateien). Jeder Spieler laeuft ueber den gemeinsamen
/// Tonkanal der Grundlage (<see cref="ArkadeTon"/>), die Lautstaerke ist deshalb wie in allen Arkade-Spielen.
/// </summary>
public sealed partial class AeTon : Node
{
    private readonly float _laut;
    private readonly Dictionary<string, AudioStreamWav> _toene = [];
    private readonly List<AudioStreamPlayer> _spieler = [];
    private readonly Dictionary<string, double> _zuletzt = [];
    private double _zeit;

    public AeTon(float laut) => _laut = laut;

    public AeTon() : this(1) { }

    /// <summary>Welche Geraeusche es gibt: Name, Grundton (Hz), Dauer (s), Art.</summary>
    public static readonly IReadOnlyList<(string Name, float Hz, float Dauer, string Art)> Liste =
    [
        ("bauplan", 520, 0.12f, "klick"),
        ("waehlen", 880, 0.06f, "klick"),
        ("befehl", 660, 0.09f, "klick"),
        ("gebaut", 330, 0.35f, "holz"),
        ("nacht", 110, 1.6f, "brumm"),
        ("morgen", 440, 1.2f, "glocke"),
        ("bauplan_frei", 600, 0.8f, "glocke"),
        ("held_faellt", 180, 0.6f, "fallen"),
        ("versiegelt", 300, 0.9f, "glocke"),
        ("riss", 90, 0.9f, "brumm"),
        ("riss_abwehr", 75, 0.7f, "brumm"),
        ("obelisk", 220, 2.4f, "glocke"),
        ("treffer", 150, 0.08f, "holz"),
    ];

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        foreach (var (name, hz, dauer, art) in Liste)
        {
            _toene[name] = Erzeugen(hz, dauer, art);
        }
        for (var i = 0; i < 6; i++)
        {
            var s = new AudioStreamPlayer { VolumeDb = Mathf.LinearToDb(Math.Max(0.001f, _laut)) - 10 };
            AddChild(s);
            _spieler.Add(s);
        }
    }

    public override void _Process(double delta) => _zeit += delta;

    /// <summary>Spielt ein Geraeusch; unbekannte Namen sind still. Dasselbe Geraeusch hoechstens alle 0,1 s.</summary>
    public void Spielen(string name)
    {
        if (!_toene.TryGetValue(name, out var ton) || (_zuletzt.TryGetValue(name, out var t) && _zeit - t < 0.1))
        {
            return;
        }
        _zuletzt[name] = _zeit;
        var frei = _spieler.FirstOrDefault(s => !s.Playing) ?? _spieler[0];
        frei.Stream = ton;
        frei.Play();
    }

    private static AudioStreamWav Erzeugen(float hz, float dauer, string art)
    {
        const int rate = 22050;
        var n = (int)(rate * dauer);
        var daten = new byte[n * 2];
        var zufall = new Random(7);
        for (var i = 0; i < n; i++)
        {
            var t = i / (float)rate;
            var huelle = Math.Min(1, t / 0.01f) * MathF.Exp(-t * (art == "glocke" ? 2.2f : art == "brumm" ? 1.4f : 9f / dauer));
            var w = art switch
            {
                "glocke" => (MathF.Sin(MathF.Tau * hz * t) * 0.6f) + (MathF.Sin(MathF.Tau * hz * 2.76f * t) * 0.25f),
                "brumm" => (MathF.Sin(MathF.Tau * hz * t) * 0.7f) + (MathF.Sin(MathF.Tau * hz * 1.5f * t) * 0.3f),
                "holz" => (MathF.Sin(MathF.Tau * hz * t) * 0.5f) + (((float)zufall.NextDouble() - 0.5f) * 0.5f * MathF.Exp(-t * 40)),
                "fallen" => MathF.Sin(MathF.Tau * hz * (1 - (t / dauer * 0.5f)) * t) * 0.7f,
                _ => MathF.Sin(MathF.Tau * hz * t) * 0.6f,
            };
            var s = (short)Math.Clamp(w * huelle * 22000, short.MinValue, short.MaxValue);
            daten[i * 2] = (byte)(s & 0xff);
            daten[(i * 2) + 1] = (byte)((s >> 8) & 0xff);
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, Stereo = false, Data = daten };
    }
}
