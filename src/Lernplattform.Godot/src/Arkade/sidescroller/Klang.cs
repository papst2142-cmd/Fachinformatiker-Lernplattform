using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Toene und Musik aus dem Paket. Jeder geflickte Bruch klingt etwas hoeher als der davor, bis ein Balken verloren geht.</summary>
public sealed partial class Klang(float laut, float musik) : Node
{
    private const string Ordner = "res://arkade/arkade_lichtleiter/toene/";

    private readonly Dictionary<string, AudioStream> _toene = [];
    private readonly AudioStreamPlayer[] _stimmen = [.. Enumerable.Range(0, 8).Select(_ => new AudioStreamPlayer())];
    // Nico 24.12.2026: die Geraeusche beim Start leiser. Das Brummen des Bootes blendet auf, vor dem Spiel nur halb so laut wie darin
    private const float ImSpiel = -9, VorDemSpiel = -16, Stumm = -50;
    private readonly AudioStreamPlayer _brummen = new() { VolumeDb = Stumm };
    private readonly AudioStreamPlayer _flicken = new() { VolumeDb = -6 };
    // sieben Spuren, die zusammen ein Stueck ergeben: mit jedem geflickten Bruch kommt eine dazu, die letzte gehoert den grossen Gegnern (Konzept Abschnitt 3)
    private static readonly string[] Spuren = ["1_flaeche", "2_bass", "3_puls", "4_schlag", "5_melodie", "6_glanz", "7_gefahr"];
    private const float MusikImSpiel = 0.5f, MusikDavor = 0.16f;
    private readonly AudioStreamPlayer _musik = new() { VolumeDb = Stumm };
    private readonly AudioStreamSynchronized _spuren = new() { StreamCount = Spuren.Length };
    private readonly float[] _spurLaut = [1, 0, 0, 0, 0, 0, 0];
    private int _an = 1;
    private int _naechste;
    private int _folge;

    private static readonly IReadOnlyDictionary<Ereignis, string> Zu = new Dictionary<Ereignis, string>
    {
        [Ereignis.Ring] = "ring", [Ereignis.SignalDurch] = "durch", [Ereignis.BalkenWeg] = "balken", [Ereignis.Lahm] = "lahm",
        [Ereignis.KrabbeGetroffen] = "krabbe", [Ereignis.KrabbeSchneidet] = "klappern", [Ereignis.Entdeckt] = "hinweis", [Ereignis.MineGegriffen] = "greifen", [Ereignis.MineGeworfen] = "greifen",
        [Ereignis.MineKnall] = "knall", [Ereignis.Kiste] = "kiste", [Ereignis.NetzBeginn] = "greifen", [Ereignis.NetzWeg] = "krabbe",
        [Ereignis.AnkerKommt] = "schiff", [Ereignis.AnkerWarnt] = "kette", [Ereignis.AnkerSchlag] = "anker", [Ereignis.AnkerAbprall] = "abprall", [Ereignis.GliedGetroffen] = "krabbe", [Ereignis.GliedAuf] = "glied", [Ereignis.AnkerFaellt] = "anker",
        [Ereignis.Dampf] = "dampf", [Ereignis.BohrerWarnt] = "bohrer_warnt", [Ereignis.BohrerSaust] = "bohrer", [Ereignis.StroemungBeginn] = "stroemung", [Ereignis.KnaeuelKommt] = "schiff",
        [Ereignis.GreiferZielt] = "kette", [Ereignis.GreiferStoesst] = "greifer", [Ereignis.GreiferVerheddert] = "verheddert", [Ereignis.EndeFrei] = "ende_frei", [Ereignis.KabelGezogen] = "kabel", [Ereignis.KnaeuelWeg] = "knall", [Ereignis.Notgeflickt] = "kiste",
        [Ereignis.Hinweis] = "hinweis", [Ereignis.Geschafft] = "geschafft", [Ereignis.Verloren] = "verloren",
    };

    public override void _Ready()
    {
        foreach (var name in Zu.Values.Distinct().Append("geflickt"))
        {
            _toene[name] = GD.Load<AudioStream>(Ordner + name + ".res");
        }
        foreach (var s in _stimmen)
        {
            s.VolumeDb = Mathf.LinearToDb(laut);
            AddChild(s);
        }
        _brummen.Stream = GD.Load<AudioStream>(Ordner + "brummen.res");
        _flicken.Stream = GD.Load<AudioStream>(Ordner + "flicken.res");
        _flicken.VolumeDb += Mathf.LinearToDb(laut);
        AddChild(_brummen);
        AddChild(_flicken);
        _brummen.Play();
        for (var i = 0; i < Spuren.Length; i++)
        {
            _spuren.SetSyncStream(i, GD.Load<AudioStream>($"{Ordner}musik_{Spuren[i]}.res"));
            _spuren.SetSyncStreamVolume(i, Mathf.LinearToDb(Mathf.Max(1e-3f, _spurLaut[i])));
        }
        _musik.Stream = _spuren;
        AddChild(_musik);
        if (musik > 0)
        {
            _musik.Play();
        }
    }

    /// <summary>Alles gleitet zu seiner Lautstaerke, nichts springt an. Auf den Tafeln ist es leiser.</summary>
    /// <param name="gross">Ein grosser Gegner ist da.</param>
    public void Mischen(bool imSpiel, bool brummen, bool gross, float dt)
    {
        _brummen.VolumeLinear = Mathf.MoveToward(_brummen.VolumeLinear, Mathf.DbToLinear(brummen ? ImSpiel : VorDemSpiel) * laut, dt * 0.25f);
        _musik.VolumeLinear = Mathf.MoveToward(_musik.VolumeLinear, (imSpiel ? MusikImSpiel : MusikDavor) * musik, dt * 0.3f);
        for (var i = 0; i < Spuren.Length; i++)
        {
            var soll = i == Spuren.Length - 1 ? (gross ? 1f : 0f) : i < _an ? 1f : 0f;
            if (_spurLaut[i] != soll)
            {
                _spurLaut[i] = Mathf.MoveToward(_spurLaut[i], soll, dt * 0.7f);
                _spuren.SetSyncStreamVolume(i, Mathf.LinearToDb(Mathf.Max(1e-3f, _spurLaut[i])));
            }
        }
    }

    /// <summary>Am Ziel spielt alles zusammen.</summary>
    public void AlleSpuren() => _an = Spuren.Length - 1;

    public void Neu() => (_folge, _an) = (0, 1);

    public void Spielen(Ereignis e)
    {
        if (e is Ereignis.Geflickt or Ereignis.Notgeflickt)
        {
            _an = Math.Min(Spuren.Length - 1, _an + 1);
        }
        if (e == Ereignis.Geflickt)
        {
            // Durtonleiter aufwaerts, ueber eine Oktave bleibt es oben
            int[] stufen = [0, 2, 4, 5, 7, 9, 11, 12];
            Ton("geflickt", Mathf.Pow(2f, stufen[Math.Min(_folge++, stufen.Length - 1)] / 12f));
        }
        else if (Zu.TryGetValue(e, out var name))
        {
            if (e == Ereignis.BalkenWeg)
            {
                (_folge, _an) = (0, Math.Max(1, _an - 1));
            }
            Ton(name, 1f);
        }
    }

    public void Flicken(bool an)
    {
        if (an != _flicken.Playing)
        {
            _flicken.Playing = an;
        }
    }

    private void Ton(string name, float hoehe)
    {
        var s = _stimmen[_naechste++ % _stimmen.Length];
        (s.Stream, s.PitchScale) = (_toene[name], hoehe);
        s.Play();
    }
}
