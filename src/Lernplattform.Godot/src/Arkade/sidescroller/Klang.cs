using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Einfache Toene aus dem Paket. Jeder geflickte Bruch klingt etwas hoeher als der davor, bis ein Balken verloren geht.</summary>
public sealed partial class Klang(float laut) : Node
{
    private const string Ordner = "res://arkade/arkade_lichtleiter/toene/";

    private readonly Dictionary<string, AudioStream> _toene = [];
    private readonly AudioStreamPlayer[] _stimmen = [.. Enumerable.Range(0, 8).Select(_ => new AudioStreamPlayer())];
    // Nico 24.12.2026: die Geraeusche beim Start leiser. Das Brummen des Bootes blendet auf, vor dem Spiel nur halb so laut wie darin
    private const float ImSpiel = -9, VorDemSpiel = -16, Stumm = -50;
    private readonly AudioStreamPlayer _brummen = new() { VolumeDb = Stumm };
    private readonly AudioStreamPlayer _flicken = new() { VolumeDb = -6 };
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
    }

    /// <summary>Das Brummen gleitet zur passenden Lautstaerke, es springt nie an.</summary>
    public void Brummen(bool imSpiel, float dt)
    {
        var soll = Mathf.DbToLinear(imSpiel ? ImSpiel : VorDemSpiel) * laut;
        _brummen.VolumeLinear = Mathf.MoveToward(_brummen.VolumeLinear, soll, dt * 0.25f);
    }

    public void Neu() => _folge = 0;

    public void Spielen(Ereignis e)
    {
        if (e == Ereignis.Geflickt)
        {
            // Durtonleiter aufwaerts, ueber eine Oktave bleibt es oben
            int[] stufen = [0, 2, 4, 5, 7, 9, 11, 12];
            Ton("geflickt", Mathf.Pow(2f, stufen[Math.Min(_folge++, stufen.Length - 1)] / 12f));
        }
        else if (Zu.TryGetValue(e, out var name))
        {
            _folge = e == Ereignis.BalkenWeg ? 0 : _folge;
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
