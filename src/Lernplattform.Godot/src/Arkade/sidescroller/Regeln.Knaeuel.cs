namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

public enum GreiferZustand
{
    Ruht,
    /// <summary>Zielt auf das Boot; das letzte Stueck davon steht der Punkt schon fest.</summary>
    Zielt,
    Stoesst,
    Zurueck,
    /// <summary>Ins Leere gegriffen und im eigenen Kabel haengen geblieben.</summary>
    Verheddert,
}

/// <summary>Einer der Greifarme des Knaeuels. <paramref name="platz"/> = 0 oben, 1 Mitte, 2 unten.</summary>
public sealed class Greifer(int platz)
{
    public int Platz { get; } = platz;
    public GreiferZustand Zustand { get; internal set; }
    public float Uhr { get; internal set; }
    /// <summary>Wohin er greift; steht fest in der Welt.</summary>
    public float ZielX { get; internal set; }
    public float ZielY { get; internal set; }
    /// <summary>Der Punkt wandert nicht mehr mit dem Boot mit.</summary>
    public bool Fest { get; internal set; }
}

public enum KnaeuelZustand
{
    Wartet,
    Kommt,
    Kaempft,
    /// <summary>Alle Greifarme sind verheddert, ein loses Kabelende haengt heraus.</summary>
    Offen,
    /// <summary>Alle Kabel gezogen oder vom Signal gesprengt.</summary>
    Zerfallen,
}

/// <summary>
/// Der letzte grosse Gegner: ein Berg aus altem Kabel, der vor dem Signal her rollt. Seine Greifarme stossen nach dem Boot. Greifen alle ins Leere,
/// verheddern sie sich, und der Greifarm des Bootes kann ein Kabel herausziehen. Was am Ende noch darin steckt, kostet je Kabel einen Balken.
/// </summary>
public sealed class Knaeuel(float meter, int kabel)
{
    public const int Arme = 3;
    public float Meter { get; } = meter;
    /// <summary>So viele Kabel waren es am Anfang.</summary>
    public int Alle { get; } = kabel;
    /// <summary>So viele stecken noch darin.</summary>
    public int Kabel { get; internal set; } = kabel;
    public float X { get; internal set; }
    public KnaeuelZustand Zustand { get; internal set; }
    public float Uhr { get; internal set; }
    /// <summary>0 bis 1 am losen Ende; bleibt erhalten, wenn man loslassen muss.</summary>
    public float Fortschritt { get; internal set; }
    public IReadOnlyList<Greifer> Greifer { get; } = [.. Enumerable.Range(0, Arme).Select(i => new Greifer(i))];
    public bool Da => Zustand is KnaeuelZustand.Kommt or KnaeuelZustand.Kaempft or KnaeuelZustand.Offen;
    internal float Pause { get; set; }
    internal int Naechster { get; set; }
}

public sealed partial class Regeln
{
    public Knaeuel? Knaeuel { get; }
    /// <summary>Der Greifarm zieht gerade am losen Ende.</summary>
    public bool AmEnde { get; private set; }

    /// <summary>Wo das lose Kabelende haengt.</summary>
    public (float X, float Y) EndeOrt(Knaeuel k) => (k.X - _w.KnaeuelRadius - 0.7f, _a.KabelHoehe(k.X) + _w.KnaeuelMitte - 0.6f);

    /// <summary>Haelt der Spieler den Greifarm am losen Ende, zieht er ein Kabel heraus.</summary>
    private bool EndeZiehen()
    {
        AmEnde = false;
        if (Knaeuel is not { Zustand: KnaeuelZustand.Offen } k || EndeOrt(k) is var (x, y) && Abstand(x, y, BootX, BootY) > _w.EndeReichweite)
        {
            return false;
        }
        AmEnde = true;
        k.Fortschritt += Takt / _w.KabelZieht;
        if (k.Fortschritt < 1f)
        {
            return true;
        }
        AmEnde = false;
        k.Fortschritt = 0;
        k.Kabel--;
        Punkte += _w.PunkteKabel;
        Melden(Ereignis.KabelGezogen, EndeOrt(k).X, EndeOrt(k).Y);
        if (k.Kabel > 0)
        {
            KnaeuelWird(k, KnaeuelZustand.Kaempft);
            return true;
        }
        Punkte += _w.PunkteKnaeuel;
        KnaeuelWird(k, KnaeuelZustand.Zerfallen);
        Melden(Ereignis.KnaeuelWeg, k.X, _a.KabelHoehe(k.X) + _w.KnaeuelMitte);
        return true;
    }

    /// <summary>In jedem neuen Zustand sind die Greifarme wieder frei.</summary>
    private void KnaeuelWird(Knaeuel k, KnaeuelZustand neu)
    {
        (k.Zustand, k.Uhr, k.Pause) = (neu, 0, _w.GreiferPause);
        foreach (var g in neu == KnaeuelZustand.Offen ? [] : k.Greifer)
        {
            GreiferWird(g, g.Zustand == GreiferZustand.Verheddert ? GreiferZustand.Zurueck : GreiferZustand.Ruht);
        }
    }

    private static void GreiferWird(Greifer g, GreiferZustand neu) => (g.Zustand, g.Uhr, g.Fest) = (neu, 0, false);

    private void KnaeuelBewegen()
    {
        if (Knaeuel is not { } k || (k.Zustand == KnaeuelZustand.Wartet && Rechts < k.Meter))
        {
            return;
        }
        if (k.Zustand == KnaeuelZustand.Wartet)
        {
            k.X = Rechts + 5f;
            KnaeuelWird(k, KnaeuelZustand.Kommt);
            Melden(Ereignis.KnaeuelKommt, k.X, 0);
        }
        k.Uhr += Takt;
        if (k.Zustand == KnaeuelZustand.Zerfallen)
        {
            return;
        }
        // rollt vor dem Boot her, kurz vor der Kueste ist Schluss
        var fehlt = MathF.Min(Links + _w.KnaeuelVorn, _a.Laenge - 14f) - k.X;
        k.X += Math.Clamp(fehlt * 2f, -5f, 6f) * Takt;
        if (k.Zustand == KnaeuelZustand.Kommt && MathF.Abs(fehlt) < 1.6f)
        {
            KnaeuelWird(k, KnaeuelZustand.Kaempft);
        }
        else if (k.Zustand == KnaeuelZustand.Offen && k.Uhr >= _w.KnaeuelOffen && !AmEnde)
        {
            KnaeuelWird(k, KnaeuelZustand.Kaempft);
        }
        else if (k.Zustand == KnaeuelZustand.Kaempft)
        {
            GreiferSchicken(k);
        }
        foreach (var g in k.Greifer)
        {
            GreiferBewegen(k, g);
        }
        if (k.Zustand == KnaeuelZustand.Kaempft && k.Greifer.All(g => g.Zustand == GreiferZustand.Verheddert))
        {
            KnaeuelWird(k, KnaeuelZustand.Offen);
            Melden(Ereignis.EndeFrei, EndeOrt(k).X, EndeOrt(k).Y);
        }
        if (Abstand(k.X, _a.KabelHoehe(k.X) + _w.KnaeuelMitte, BootX, BootY) < _w.KnaeuelRadius + (_w.BootRadius * 0.6f))
        {
            BootTreffen(BootX, BootY);
        }
    }

    /// <summary>Reihum greift einer nach dem anderen; je weniger Kabel noch darin stecken, desto kuerzer die Pausen.</summary>
    private void GreiferSchicken(Knaeuel k)
    {
        if ((k.Pause -= Takt) > 0 || k.Greifer.Any(g => g.Zustand is GreiferZustand.Zielt or GreiferZustand.Stoesst))
        {
            return;
        }
        for (var i = 0; i < Knaeuel.Arme; i++)
        {
            var g = k.Greifer[(k.Naechster + i) % Knaeuel.Arme];
            if (g.Zustand != GreiferZustand.Ruht)
            {
                continue;
            }
            k.Naechster = g.Platz + 1;
            k.Pause = _w.GreiferPause * (0.55f + (0.45f * k.Kabel / k.Alle));
            GreiferWird(g, GreiferZustand.Zielt);
            (g.ZielX, g.ZielY) = (BootX, BootY);
            Melden(Ereignis.GreiferZielt, BootX, BootY);
            return;
        }
    }

    private void GreiferBewegen(Knaeuel k, Greifer g)
    {
        g.Uhr += Takt;
        switch (g.Zustand)
        {
            case GreiferZustand.Zielt when g.Uhr < _w.GreiferZielt:
                (g.ZielX, g.ZielY) = (BootX, BootY);
                break;
            case GreiferZustand.Zielt when g.Uhr < _w.GreiferZielt + _w.GreiferFest:
                // der Punkt wandert ab jetzt nur noch mit dem Bild
                g.Fest = true;
                g.ZielX += Tempo * Takt;
                break;
            case GreiferZustand.Zielt:
                GreiferWird(g, GreiferZustand.Stoesst);
                Melden(Ereignis.GreiferStoesst, g.ZielX, g.ZielY);
                break;
            case GreiferZustand.Stoesst when g.Uhr >= _w.GreiferStoesst:
                Zugreifen(g);
                break;
            case GreiferZustand.Zurueck when g.Uhr >= _w.GreiferZurueck:
                GreiferWird(g, GreiferZustand.Ruht);
                break;
        }
    }

    private void Zugreifen(Greifer g)
    {
        var getroffen = Abstand(g.ZielX, g.ZielY, BootX, BootY) < _w.GreiferRadius + (_w.BootRadius * 0.6f) && Schutz <= 0;
        if (getroffen)
        {
            BootTreffen(BootX, BootY);
            GreiferWird(g, GreiferZustand.Zurueck);
            return;
        }
        // wer dicht ueber dem Kabel ausweicht, laesst ihn ins Kabel greifen
        if (g.ZielY < _a.KabelHoehe(g.ZielX) + 1.7f && g.ZielX > Signal + 1f && _brueche.All(b => MathF.Abs(b.Meter - g.ZielX) >= _w.BruchAbstand))
        {
            _brueche.Add(new Bruch(g.ZielX, true));
            Melden(Ereignis.NeuerBruch, g.ZielX, _a.KabelHoehe(g.ZielX));
        }
        GreiferWird(g, GreiferZustand.Verheddert);
        Melden(Ereignis.GreiferVerheddert, g.ZielX, g.ZielY);
    }

    /// <summary>Das Echolot verscheucht einen Greifarm, der gerade zielt; am Kabelberg prallt es ab.</summary>
    private void KnaeuelRing(Ring r, float radius)
    {
        if (Knaeuel is not { Da: true } k || Abstand(k.X, _a.KabelHoehe(k.X) + _w.KnaeuelMitte, r.X, r.Y) >= _w.KnaeuelRadius + radius)
        {
            return;
        }
        r.Weg = _w.RingWeite;
        if (k.Greifer.FirstOrDefault(g => g.Zustand == GreiferZustand.Zielt) is { } g)
        {
            GreiferWird(g, GreiferZustand.Zurueck);
        }
        Melden(Ereignis.AnkerAbprall, r.X, r.Y);
    }

    /// <summary>Kommt das Signal am Knaeuel an, reisst jedes Kabel, das noch darin steckt, einen Balken weg.</summary>
    private void SignalAmKnaeuel()
    {
        if (Ausgang != Ausgang.Laeuft || Knaeuel is not { Da: true } k || Signal < k.X - 1.5f)
        {
            return;
        }
        Balken = Math.Max(0, Balken - k.Kabel);
        KnaeuelWird(k, KnaeuelZustand.Zerfallen);
        Melden(Ereignis.BalkenWeg, k.X, _a.KabelHoehe(k.X));
        if (Balken == 0)
        {
            Ausgang = Ausgang.Verloren;
            Melden(Ereignis.Verloren, k.X, 0);
        }
    }
}
