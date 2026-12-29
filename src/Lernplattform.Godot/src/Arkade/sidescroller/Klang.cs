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
        // ab Abschnitt 11 (Plan SS-12: jede neue Gefahr erkennt man auch am Ton)
        [Ereignis.FallWarnt] = "knacken", [Ereignis.Faellt] = "fallen", [Ereignis.Aufschlag] = "aufschlag", [Ereignis.Vereist] = "vereist", [Ereignis.EisBricht] = "eis_bricht",
        [Ereignis.FingerZurueck] = "eis_bricht", [Ereignis.KielKommt] = "kiel", [Ereignis.BimsGetroffen] = "bims", [Ereignis.Biss] = "biss", [Ereignis.SogWarnt] = "sog", [Ereignis.MineFrei] = "mine_frei",
        [Ereignis.BossKommt] = "boss_kommt", [Ereignis.BossTreffer] = "boss_treffer", [Ereignis.BossBesiegt] = "boss_besiegt", [Ereignis.RissLeuchtet] = "riss", [Ereignis.SchlotGlueht] = "brodeln",
        [Ereignis.Ausbruch] = "ausbruch", [Ereignis.DeckelGegriffen] = "greifen", [Ereignis.DeckelFaellt] = "stein", [Ereignis.SchlotZu] = "schlot_zu", [Ereignis.FaengerNaht] = "faenger", [Ereignis.Maul] = "maul",
        [Ereignis.Geblendet] = "geblendet", [Ereignis.SchlagWarnt] = "schlag_warnt", [Ereignis.Schlag] = "schlag", [Ereignis.ArmLos] = "arm_los", [Ereignis.Tinte] = "tinte", [Ereignis.AugenAuf] = "augen_auf",
        // die 15 Tiere (ARK-62): Warnung, Stupser, Greifen, Platzen, Zurueckweichen mit vorhandenen Toenen (ein Tier ist keine Maschine: kein neues Getoese)
        [Ereignis.TierWarnt] = "schlag_warnt", [Ereignis.TierStupst] = "abprall", [Ereignis.TierGegriffen] = "greifen", [Ereignis.BlasePlatzt] = "bims",
        [Ereignis.RingGeschluckt] = "verheddert", [Ereignis.TierZurueck] = "krabbe",
        // versunkene Stadt ab Abschnitt 31 (Plan SS-22): die Gefahren aus Stein leuchten nicht, man hoert sie
        [Ereignis.SaeuleWarnt] = "grollen", [Ereignis.SaeuleFaellt] = "fallen", [Ereignis.SaeuleSchlag] = "schlag", [Ereignis.TorWarnt] = "steintor", [Ereignis.TorFaehrt] = "steintor",
        [Ereignis.KugelPoltert] = "rollen", [Ereignis.SpiegelGedreht] = "spiegel", [Ereignis.GesichtWarnt] = "schlag_warnt", [Ereignis.GesichtStoesst] = "dampf", [Ereignis.SiegelGetroffen] = "glied",
        [Ereignis.SiegelAuf] = "arm_los", [Ereignis.Benommen] = "geblendet", [Ereignis.KernGegriffen] = "greifen", [Ereignis.KernFaellt] = "stein",
    };

    /// <summary>Gefahr-Spur je grossem Gegner (ab Abschnitt 11 hat jeder seine eigene, Plan SS-12 Abschnitt 4).</summary>
    private static readonly IReadOnlyDictionary<string, string> GefahrJeGegner = new Dictionary<string, string>
    {
        ["eisberg"] = "7_eisberg", ["feuerberg"] = "7_feuerberg", ["lichtfaenger"] = "7_faenger", ["krake"] = "7_krake", ["waechter"] = "7_waechter",
    };
    private string _gefahr = "7_gefahr";

    public override void _Ready()
    {
        foreach (var name in Zu.Values.Distinct().Append("geflickt"))
        {
            _toene[name] = ArkadeFesthalten.Halten(GD.Load<AudioStream>(Ordner + name + ".res"));
        }
        foreach (var s in _stimmen)
        {
            s.VolumeDb = Mathf.LinearToDb(laut);
            AddChild(s);
        }
        _brummen.Stream = ArkadeFesthalten.Halten(GD.Load<AudioStream>(Ordner + "brummen.res"));
        _flicken.Stream = ArkadeFesthalten.Halten(GD.Load<AudioStream>(Ordner + "flicken.res"));
        _flicken.VolumeDb += Mathf.LinearToDb(laut);
        AddChild(_brummen);
        AddChild(_flicken);
        _brummen.Play();
        for (var i = 0; i < Spuren.Length; i++)
        {
            _spuren.SetSyncStream(i, ArkadeFesthalten.Halten(GD.Load<AudioStream>($"{Ordner}musik_{Spuren[i]}.res")));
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

    /// <summary>Waehlt die Gefahr-Spur fuer den grossen Gegner dieses Abschnitts (ohne Gegner oder in 1 bis 10 die bisherige).</summary>
    public void Gegner(string? sorte)
    {
        var spur = sorte is not null && GefahrJeGegner.TryGetValue(sorte, out var s) ? s : "7_gefahr";
        if (spur != _gefahr && IsInsideTree())
        {
            _gefahr = spur;
            _spuren.SetSyncStream(Spuren.Length - 1, ArkadeFesthalten.Halten(GD.Load<AudioStream>($"{Ordner}musik_{spur}.res")));
            if (_musik.Playing)
            {
                // die Wiedergabe uebernimmt eine neue Spur erst beim Start; zu Beginn eines Abschnitts ist kaum etwas zu hoeren
                _musik.Play();
            }
        }
    }

    /// <param name="fern">Weit hinten in der Stadt: leise, damit man es nicht mit der Gefahr am eigenen Kabel verwechselt.</param>
    public void Spielen(Ereignis e, bool fern = false)
    {
        if (e is Ereignis.Geflickt or Ereignis.Notgeflickt)
        {
            _an = Math.Min(Spuren.Length - 1, _an + 1);
        }
        // beim Waechter beginnt die Musik klein, mit jedem Treffer kommt eine Spur dazu (Plan SS-22)
        if (_gefahr == "7_waechter" && e is (Ereignis.BossKommt or Ereignis.SiegelAuf or Ereignis.BossTreffer))
        {
            _an = e == Ereignis.BossKommt ? 1 : Math.Min(Spuren.Length - 1, _an + 1);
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
            Ton(name, 1f, fern ? 0.3f : 1f);
        }
    }

    public void Flicken(bool an)
    {
        if (an != _flicken.Playing)
        {
            _flicken.Playing = an;
        }
    }

    private void Ton(string name, float hoehe, float leise = 1f)
    {
        var s = _stimmen[_naechste++ % _stimmen.Length];
        (s.Stream, s.PitchScale, s.VolumeDb) = (_toene[name], hoehe, Mathf.LinearToDb(laut * leise));
        s.Play();
    }
}
