namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

public enum TierZustand
{
    /// <summary>Noch nicht im Bild.</summary>
    Wartet,
    /// <summary>Im Bild, ruhig (lauert, schwimmt, kriecht).</summary>
    Lauert,
    /// <summary>Kuendigt den Angriff an (Licht, Form, Bewegung, Ton).</summary>
    Warnt,
    /// <summary>Greift an (schnellt vor, schiesst quer, stoesst herab).</summary>
    Greift,
    /// <summary>Von einem Schallring zurueckgetrieben, kommt nach einer Pause wieder.</summary>
    Zurueck,
    /// <summary>Vertrieben oder fort (zieht ab und ist dann aus dem Bild).</summary>
    Weg,
}

/// <summary>Glutblase eines Spuckfischs: fliegt im Bogen, ein Schallring laesst sie platzen.</summary>
public sealed class Glutblase(Wurf wurf)
{
    public Wurf Wurf { get; } = wurf;
    public float Geflogen { get; internal set; }
    public bool Weg { get; internal set; }
}

/// <summary>
/// Eins der 18 Tiere und Dinge der Gebiete (Weisung ARK-62 Frage 3 a, Plan SS-18 Abschnitt 4; Stadt: ARK-88): je Gebiet drei, jedes kuendigt sich an und hat eine
/// sichtbare Loesung. Tiere werden nur vertrieben, nie getoetet. Wo es steht, sagt <see cref="Meter"/> (Hoehle, Spalte, Startpunkt).
/// </summary>
public sealed class Tier(float meter, string sorte, float hoehe)
{
    public float Meter { get; } = meter;
    public string Sorte { get; } = sorte;
    /// <summary>Hoehe ueber dem Kabel (Kugelfisch, Spuckfisch, Viperfisch, Muell, Hoehle der Muraene).</summary>
    public float Hoehe { get; } = hoehe;
    /// <summary>Ort des Kopfes (oder des ersten Tiers der Reihe).</summary>
    public float X { get; internal set; } = meter;
    public float Y { get; internal set; }
    public TierZustand Zustand { get; internal set; }
    /// <summary>So lange ist es schon im jetzigen Zustand.</summary>
    public float Uhr { get; internal set; }
    /// <summary>Wie weit es gerade „offen“ ist, 0 bis 1: vorgeschnellt (Muraene, Glutaal, Viperfisch), aufgeblaeht (Kugelfisch), Faeden unten (Loewenmaehne).</summary>
    public float Offen { get; internal set; }
    /// <summary>Ziel des Angriffs, beim Warnen festgelegt (Muraene, Viperfisch, Kormoran, Hoehe der Barrakudas).</summary>
    public float ZielX { get; internal set; }
    public float ZielY { get; internal set; }
    /// <summary>Staatsqualle: Mitte der Luecke, die ein Schallring gerissen hat, und wie lange sie noch offen ist.</summary>
    public float RissY { get; internal set; }
    public float Riss { get; internal set; }
    /// <summary>Muell: hat sich in der Schraube verfangen.</summary>
    public bool Haengt { get; internal set; }
    /// <summary>Hat fuer das Vertreiben schon Punkte gegeben (wer wiederkommt, gibt nicht noch einmal Punkte).</summary>
    internal bool Bezahlt { get; set; }
    /// <summary>Wollhandkrabben: so lange graben sie schon an dieser Stelle.</summary>
    internal float Graben { get; set; }
    /// <summary>So lange ist es schon im Bild (Robbe und Hai ziehen danach ab).</summary>
    internal float Lebt { get; set; }
    public List<Glutblase> Blasen { get; } = [];
}

/// <summary>
/// Regeln der 18 Tiere (ARK-62, ARK-88). Kueste: Muraene, Kugelfisch, Barrakudas. Nordmeer: Robbe, Groenlandhai, Loewenmaehnenqualle. Feuergrund: Glutaal,
/// Eisenschnecke, Spuckfisch. Abgrund: Viperfisch, Schleimaal, Staatsqualle. Hafen: Muell, Kormoran, Wollhandkrabben. Stadt: Krebs, Rotfeuerfisch, Rochen. Fester Takt wie alles andere.
/// </summary>
public sealed partial class Regeln
{
    private readonly List<Tier> _tiere = [];

    public IReadOnlyList<Tier> Tiere => _tiere;

    /// <summary>Haengt Muell in der Schraube, faehrt das Boot langsamer.</summary>
    public bool MuellHaengt => _tiere.Any(t => t is { Haengt: true, Zustand: not TierZustand.Weg });

    /// <summary>So viele Glieder hat die Kette einer Staatsqualle (Anzeige und Regeln gleich).</summary>
    public const int StaatsGlieder = 18;

    /// <summary>So viele Barrakudas schwimmen in einer Reihe, so weit auseinander.</summary>
    public const int Barrakudas = 7;
    public const float BarrakudaAbstand = 1.6f;

    /// <summary>So viele Wollhandkrabben ziehen in einem Zug, so weit auseinander.</summary>
    public const int Wollkrabben = 5;
    public const float WollAbstand = 1.1f;

    private void TierDazu(Vorkommen v)
    {
        var t = new Tier(v.Meter, v.Sorte, v.Hoehe);
        t.Y = KabelY(v.Meter) + v.Hoehe;
        _tiere.Add(t);
    }

    private static void Wird(Tier t, TierZustand z) => (t.Zustand, t.Uhr) = (z, 0);

    /// <summary>Hoehle der Muraene, Spalte des Glutaals, Ruheplatz des Viperfischs.</summary>
    public (float X, float Y) TierHeim(Tier t) => (t.Meter, KabelY(t.Meter) + t.Hoehe);

    private void TiereBewegen()
    {
        foreach (var t in _tiere)
        {
            t.Uhr += Takt;
            t.Lebt += t.Zustand == TierZustand.Wartet ? 0 : Takt;
            if (t.Zustand == TierZustand.Weg)
            {
                TierZieht(t);
                continue;
            }
            if (t.Zustand == TierZustand.Wartet)
            {
                if (t.Meter > Rechts + 1f)
                {
                    continue;
                }
                TierKommt(t);
            }
            switch (t.Sorte)
            {
                case "muraene" or "viperfisch": Lauerer(t); break;
                case "kugelfisch": Kugelfisch(t); break;
                case "barrakuda": BarrakudaReihe(t); break;
                case "robbe": Robbe(t); break;
                case "hai": Hai(t); break;
                case "maehne": Maehne(t); break;
                case "glutaal": Glutaal(t); break;
                case "eisenschnecke": Schnecke(t); break;
                case "spuckfisch": Spuckfisch(t); break;
                case "schleimaal": (t.X, t.Y) = (t.Meter, KabelY(t.Meter) + 0.35f); break;
                case "staatsqualle": Staatsqualle(t); break;
                case "muell": Muell(t); break;
                case "kormoran": Kormoran(t); break;
                case "wollkrabbe": WollZug(t); break;
                case "krebs": Krebs(t); break;
                case "feuerfisch": Feuerfisch(t); break;
                case "rochen": Rochen(t); break;
            }
            // was hinten aus dem Bild ist, ist fort
            if (t.Zustand != TierZustand.Weg && t.X < Links - 4f)
            {
                Wird(t, TierZustand.Weg);
            }
        }
    }

    private void TierKommt(Tier t)
    {
        Wird(t, TierZustand.Lauert);
        switch (t.Sorte)
        {
            case "robbe": (t.X, t.Y) = (Rechts + 1.5f, Math.Clamp(BootY + 1f, KabelY(Rechts) + 2f, Decke - 0.5f)); break;
            // der Hai taucht vorn aus dem Dunkel auf und haengt sich an das Boot
            case "hai": (t.X, t.Y) = (Rechts + 3f, Math.Clamp(BootY - 0.5f, KabelY(Rechts) + 1.6f, Decke - 1f)); break;
            case "eisenschnecke": (t.X, t.Y) = (Rechts + 1f, KabelY(Rechts + 1f) + 0.55f); break;
            case "wollkrabbe": (t.X, t.Y) = (t.Meter, KabelY(t.Meter) + 0.25f); break;
            case "kormoran": (t.X, t.Y) = (t.Meter, Decke + 1.2f); break;
        }
        Melden(Ereignis.TierKommt, t.X, t.Y, t.Sorte);
    }

    /// <summary>Vertrieben: zieht ab (Anzeige), gibt einmal Punkte.</summary>
    private void Vertreiben(Tier t, TierZustand neu = TierZustand.Weg)
    {
        Wird(t, neu);
        t.Offen = MathF.Min(t.Offen, 1f);
        if (!t.Bezahlt)
        {
            t.Bezahlt = true;
            Punkte += _w.PunkteGegner;
        }
        Melden(neu == TierZustand.Weg ? Ereignis.GegnerWeg : Ereignis.TierZurueck, t.X, t.Y, t.Sorte);
    }

    /// <summary>Was abzieht, bewegt sich noch, bis es aus dem Bild ist.</summary>
    private void TierZieht(Tier t)
    {
        switch (t.Sorte)
        {
            case "kugelfisch" or "kormoran": t.Y += 4f * Takt; break;
            case "robbe" or "hai" or "viperfisch": (t.X, t.Y) = (t.X + (5f * Takt), t.Y - (1.5f * Takt)); break;
            case "wollkrabbe" or "eisenschnecke": t.X += 3f * Takt; break;
            case "schleimaal" or "muell": t.Y += 2.5f * Takt; break;
            case "krebs": t.X += 4.5f * Takt; t.Y = KabelY(t.X) + 0.45f; break;
            case "feuerfisch": (t.X, t.Y) = (t.X + (2.5f * Takt), t.Y + (1.8f * Takt)); break;
            case "rochen": (t.X, t.Y) = (t.X - (2.5f * Takt), t.Y + (_w.RochenTempo * Takt)); break;
        }
        t.Offen = MathF.Max(0, t.Offen - (Takt * 2f));
    }

    private bool BeruehrtBoot(float x, float y, float radius) => Abstand(x, y, BootX, BootY) < radius + (_w.BootRadius * 0.6f);

    // ---------- Muraene und Viperfisch: lauern, warnen, schnellen vor ----------

    /// <summary>Kopf eines Lauerers: zwischen Heim und Ziel, so weit er vorgeschnellt ist.</summary>
    public (float X, float Y) KopfOrt(Tier t)
    {
        var (hx, hy) = TierHeim(t);
        return (hx + ((t.ZielX - hx) * t.Offen), hy + ((t.ZielY - hy) * t.Offen));
    }

    private void Lauerer(Tier t)
    {
        var viper = t.Sorte == "viperfisch";
        var (hx, hy) = TierHeim(t);
        var weite = viper ? _w.ViperWeite : _w.MuraeneWeite;
        switch (t.Zustand)
        {
            case TierZustand.Lauert:
                t.Offen = MathF.Max(0, t.Offen - (Takt * 2f));
                (t.ZielX, t.ZielY) = t.Offen > 0 ? (t.ZielX, t.ZielY) : (hx, hy);
                if (t.Uhr > _w.TierPause && Abstand(hx, hy, BootX, BootY) < weite + 0.6f && hx > Signal)
                {
                    Wird(t, TierZustand.Warnt);
                    Melden(Ereignis.TierWarnt, hx, hy, t.Sorte);
                }
                break;
            case TierZustand.Warnt:
                // er zielt dorthin, wo das Boot beim Zustossen ist, hoechstens so weit, wie er reicht
                var (dx, dy) = (BootX - hx, BootY - hy);
                var lang = MathF.Max(0.1f, MathF.Sqrt((dx * dx) + (dy * dy)));
                var reicht = MathF.Min(lang, weite);
                (t.ZielX, t.ZielY) = (hx + (dx / lang * reicht), hy + (dy / lang * reicht));
                if (t.Uhr >= _w.TierWarnung * (viper ? 0.7f : 1f))
                {
                    Wird(t, TierZustand.Greift);
                    Melden(Ereignis.Biss, hx, hy, t.Sorte);
                }
                break;
            case TierZustand.Greift:
                // schnell vor, kurz halten, langsam zurueck
                t.Offen = t.Uhr < 0.25f ? t.Uhr / 0.25f : t.Uhr < 0.6f ? 1f : MathF.Max(0, 1f - ((t.Uhr - 0.6f) / 0.6f));
                var (kx, ky) = KopfOrt(t);
                if (t.Offen > 0.3f && BeruehrtBoot(kx, ky, 0.65f))
                {
                    BootTreffen(kx, ky);
                }
                if (t.Uhr >= 1.2f)
                {
                    Wird(t, TierZustand.Lauert);
                }
                break;
            case TierZustand.Zurueck:
                t.Offen = MathF.Max(0, t.Offen - (Takt * 4f));
                if (t.Uhr >= _w.TierZurueck)
                {
                    Wird(t, TierZustand.Lauert);
                }
                break;
        }
        (t.X, t.Y) = KopfOrt(t);
    }

    // ---------- Kugelfisch: blaeht sich nahe am Boot auf ----------

    /// <summary>Radius des Kugelfischs: klein 0,45 m, ganz aufgeblaeht 1,2 m.</summary>
    public static float KugelRadius(Tier t) => 0.45f + (0.75f * t.Offen);

    private void Kugelfisch(Tier t)
    {
        (t.X, t.Y) = (t.Meter, KabelY(t.Meter) + t.Hoehe + (0.25f * MathF.Sin((Zeit * 1.3f) + t.Meter)));
        var nah = Abstand(t.X, t.Y, BootX, BootY) < _w.KugelNah && t.X > Signal - 2f;
        var vorher = t.Offen;
        t.Offen = Math.Clamp(t.Offen + ((nah ? 1f : -0.5f) * Takt / _w.KugelBlaeht), 0f, 1f);
        if (vorher == 0 && t.Offen > 0)
        {
            Melden(Ereignis.TierWarnt, t.X, t.Y, t.Sorte);
        }
        // nur aufgeblaeht stehen die Stacheln
        if (t.Offen > 0.5f && BeruehrtBoot(t.X, t.Y, KugelRadius(t)))
        {
            BootTreffen(t.X, t.Y);
        }
    }

    // ---------- Barrakudas: Silberblitzen am Rand, dann eine Reihe quer durchs Bild ----------

    /// <summary>Ort des <paramref name="i"/>. Barrakudas der Reihe.</summary>
    public (float X, float Y) BarrakudaOrt(Tier t, int i) => (t.X + (i * BarrakudaAbstand), t.Y + (0.25f * MathF.Sin((i * 0.9f) + (Zeit * 6f))));

    private void BarrakudaReihe(Tier t)
    {
        switch (t.Zustand)
        {
            case TierZustand.Lauert:
                // Hoehe der Reihe: wo das Boot jetzt ist; am rechten Rand blitzt es silbern
                Wird(t, TierZustand.Warnt);
                (t.X, t.Y) = (Rechts - 0.4f, Math.Clamp(BootY, KabelY(BootX) + 1.4f, Decke - 0.6f));
                Melden(Ereignis.TierWarnt, t.X, t.Y, t.Sorte);
                break;
            case TierZustand.Warnt:
                t.X = Rechts - 0.4f;
                if (t.Uhr >= _w.BarrakudaWarnung)
                {
                    (t.X, t.Zustand, t.Uhr) = (Rechts + 1f, TierZustand.Greift, 0);
                    Melden(Ereignis.BohrerSaust, t.X, t.Y, t.Sorte);
                }
                break;
            case TierZustand.Greift:
                t.X -= _w.BarrakudaTempo * Takt;
                for (var i = 0; i < Barrakudas; i++)
                {
                    var (x, y) = BarrakudaOrt(t, i);
                    if (MathF.Abs(x - BootX) < 0.8f + (_w.BootRadius * 0.6f) && MathF.Abs(y - BootY) < 0.35f + (_w.BootRadius * 0.6f))
                    {
                        BootTreffen(x, y);
                    }
                }
                if (BarrakudaOrt(t, Barrakudas - 1).X < Links - 2f)
                {
                    Wird(t, TierZustand.Weg);
                }
                break;
        }
    }

    // ---------- Robbe: stupst das Boot zurueck und schnappt nach Minen am Arm ----------

    private void Robbe(Tier t)
    {
        if (t.Lebt > _w.RobbeDauer && t.Zustand != TierZustand.Zurueck)
        {
            // satt: sie taucht ab
            Wird(t, TierZustand.Weg);
            return;
        }
        if (t.Zustand == TierZustand.Zurueck)
        {
            // nach dem Stupser schwimmt sie ein Stueck nach vorn oben und kommt wieder
            (t.X, t.Y) = (t.X + ((Tempo + 2.5f) * Takt), MathF.Min(Decke - 0.5f, t.Y + (1.2f * Takt)));
            if (t.Uhr >= 2.2f)
            {
                (t.Zustand, t.Uhr) = (TierZustand.Lauert, 3f);
            }
            return;
        }
        var (dx, dy) = (BootX - t.X, BootY + 0.3f - t.Y);
        var lang = MathF.Max(0.05f, MathF.Sqrt((dx * dx) + (dy * dy)));
        var tempo = MathF.Min(lang * 4f, _w.RobbeTempo);
        (t.X, t.Y) = (t.X + ((Tempo + (dx / lang * tempo)) * Takt), t.Y + (dy / lang * tempo * Takt));
        if (BeruehrtBoot(t.X, t.Y, 0.7f) && Schutz <= 0)
        {
            // Stupser: das Boot wird zurueckgeschoben, eine Mine am Arm schnappt sie weg
            BootX = MathF.Max(Links + 1.6f, BootX - 1.2f);
            BootY = Math.Clamp(BootY, KabelY(BootX) + _w.MindestHoehe, Decke);
            BootVX = -_w.RobbeStoss;
            if (AmArm is { } m)
            {
                m.Zustand = MinenZustand.Weg;
                AmArm = null;
            }
            BruchLoslassen();
            Melden(Ereignis.TierStupst, t.X, t.Y, t.Sorte);
            Wird(t, TierZustand.Zurueck);
        }
    }

    // ---------- Groenlandhai: langsam, folgt dem Boot ----------

    private void Hai(Tier t)
    {
        switch (t.Zustand)
        {
            case TierZustand.Lauert or TierZustand.Greift:
                if (t.Lebt > _w.HaiDauer)
                {
                    Wird(t, TierZustand.Weg);
                    return;
                }
                // er bleibt vor dem Boot, den Kopf (links) zum Boot, und kommt langsam naeher
                var (dx, dy) = (BootX + 1.2f - t.X, BootY - t.Y);
                var lang = MathF.Max(0.05f, MathF.Sqrt((dx * dx) + (dy * dy)));
                var tempo = MathF.Min(lang, _w.HaiTempo);
                (t.X, t.Y) = (t.X + ((Tempo + (dx / lang * tempo)) * Takt), t.Y + (dy / lang * tempo * Takt));
                if (t.Zustand == TierZustand.Lauert && lang < 3.5f)
                {
                    Wird(t, TierZustand.Greift);
                    Melden(Ereignis.TierWarnt, t.X, t.Y, t.Sorte);
                }
                if (BeruehrtBoot(t.X - 0.9f, t.Y, 0.7f))
                {
                    BootTreffen(t.X - 0.9f, t.Y);
                    (t.Zustand, t.Uhr) = (TierZustand.Zurueck, _w.TierZurueck - 2.5f);
                }
                break;
            case TierZustand.Zurueck:
                // vertrieben: dreht ab nach vorn ins Dunkel, kommt dann wieder
                t.X = MathF.Min(t.X + ((Tempo + 3f) * Takt), Rechts + 4f);
                if (t.Uhr >= _w.TierZurueck)
                {
                    Wird(t, TierZustand.Lauert);
                }
                break;
        }
    }

    // ---------- Loewenmaehnenqualle: Vorhang aus Nesselfaeden ----------

    /// <summary>Glocke der Loewenmaehne (oben unter der Decke) und Spitze der Faeden.</summary>
    public float MaehneGlocke => Decke - 0.6f;

    public float MaehneSpitze(Tier t) => MaehneGlocke - ((MaehneGlocke - KabelY(t.Meter) - 0.5f) * t.Offen);

    /// <summary>Halbe Breite des Vorhangs.</summary>
    public const float MaehneBreite = 0.9f;

    private void Maehne(Tier t)
    {
        (t.X, t.Y) = (t.Meter, MaehneGlocke);
        if (t.Zustand == TierZustand.Zurueck)
        {
            t.Offen = MathF.Max(0.12f, t.Offen - (Takt * 3f));
            if (t.Uhr >= _w.MaehneZu)
            {
                Wird(t, TierZustand.Lauert);
            }
        }
        else
        {
            t.Offen = MathF.Min(1f, t.Offen + (Takt / (t.Uhr < 0.1f && t.Offen == 0 ? 0.01f : _w.MaehneWaechst)));
        }
        if (MathF.Abs(BootX - t.X) < MaehneBreite + (_w.BootRadius * 0.5f) && BootY > MaehneSpitze(t) - (_w.BootRadius * 0.5f))
        {
            BootTreffen(t.X, BootY);
        }
    }

    // ---------- Glutaal: schlaengelt sich aus der heissen Spalte ----------

    /// <summary>So hoch ragt der Glutaal gerade aus der Spalte, und wie weit sein Kopf zur Seite schwingt.</summary>
    public float GlutHoch(Tier t) => _w.GlutHoch * t.Offen;

    public float GlutSchwung(Tier t, float anteil) => 0.45f * anteil * MathF.Sin((Zeit * 3.2f) + (anteil * 2.4f));

    private void Glutaal(Tier t)
    {
        var (hx, hy) = (t.Meter, KabelY(t.Meter) + 0.15f);
        switch (t.Zustand)
        {
            case TierZustand.Lauert:
                t.Offen = MathF.Max(0, t.Offen - (Takt / 0.6f));
                if (t.Uhr > _w.TierPause && MathF.Abs(BootX - hx) < 7f && hx > Signal - 1f)
                {
                    Wird(t, TierZustand.Warnt);
                    Melden(Ereignis.TierWarnt, hx, hy, t.Sorte);
                }
                break;
            case TierZustand.Warnt:
                if (t.Uhr >= _w.TierWarnung + 0.2f)
                {
                    Wird(t, TierZustand.Greift);
                }
                break;
            case TierZustand.Greift:
                t.Offen = t.Uhr < 0.6f ? t.Uhr / 0.6f : t.Uhr < 2.4f ? 1f : MathF.Max(0, 1f - ((t.Uhr - 2.4f) / 0.6f));
                if (t.Uhr >= 3f)
                {
                    Wird(t, TierZustand.Lauert);
                }
                break;
            case TierZustand.Zurueck:
                t.Offen = MathF.Max(0, t.Offen - (Takt * 4f));
                if (t.Uhr >= _w.TierZurueck)
                {
                    Wird(t, TierZustand.Lauert);
                }
                break;
        }
        (t.X, t.Y) = (hx + GlutSchwung(t, 1f), hy + GlutHoch(t));
        var hoch = GlutHoch(t);
        if (hoch > 0.3f && BootY - hy < hoch + 0.4f + (_w.BootRadius * 0.5f))
        {
            var anteil = Math.Clamp((BootY - hy) / hoch, 0f, 1f);
            if (MathF.Abs(BootX - hx - GlutSchwung(t, anteil)) < 0.45f + (_w.BootRadius * 0.6f))
            {
                BootTreffen(hx, BootY);
            }
        }
    }

    // ---------- Eisenschnecke: rollt am Kabel entlang, nur greifen hilft ----------

    private void Schnecke(Tier t)
    {
        t.X -= _w.SchneckeTempo * Takt;
        t.Y = KabelY(t.X) + 0.55f;
        if (BeruehrtBoot(t.X, t.Y, 0.6f))
        {
            BootTreffen(t.X, t.Y);
        }
    }

    // ---------- Spuckfisch: spuckt Glutblasen im Bogen ----------

    private void Spuckfisch(Tier t)
    {
        (t.X, t.Y) = (t.Meter, KabelY(t.Meter) + t.Hoehe + (0.3f * MathF.Sin(Zeit * 1.1f)));
        var maul = (t.X - 0.7f, t.Y);
        if (t.Uhr >= _w.SpuckTakt && t.X < Rechts - 1f && t.X > BootX + 2.5f && t.Blasen.Count(b => !b.Weg) < 3)
        {
            t.Uhr = 0;
            // gezielt auf das Boot, wo es jetzt ist: wer weiterfaehrt, ist nicht mehr dort
            var ziel = (BootX, BootY);
            t.Blasen.Add(new Glutblase(new Wurf(maul, ziel)));
            Melden(Ereignis.TierWarnt, maul.Item1, maul.Item2, t.Sorte);
        }
        foreach (var b in t.Blasen.Where(b => !b.Weg))
        {
            b.Geflogen += Takt / _w.SpuckFlug;
            var (x, y) = BlasenOrt(b);
            if (BeruehrtBoot(x, y, 0.4f))
            {
                b.Weg = true;
                BootTreffen(x, y);
            }
            else if (b.Geflogen >= 1.25f || y < KabelY(x))
            {
                b.Weg = true;
                Melden(Ereignis.Aufschlag, x, y, "glutblase");
            }
        }
    }

    /// <summary>Ort einer Glutblase; nach dem Ziel fliegt sie noch ein Stueck weiter.</summary>
    public (float X, float Y) BlasenOrt(Glutblase b) => b.Wurf.Ort(b.Geflogen);

    // ---------- Staatsqualle: Kette quer durchs Wasser, Wand mit Luecke ----------

    /// <summary>Oben und unten der Kette.</summary>
    public (float Oben, float Unten) StaatsKette(Tier t) => (Decke - 0.3f, KabelY(t.Meter) + 0.4f);

    /// <summary>Mitte der Luecke, die langsam auf und ab wandert.</summary>
    public float StaatsLuecke(Tier t)
    {
        var (oben, unten) = StaatsKette(t);
        return unten + _w.StaatsLuecke + 0.3f + ((oben - unten - (2 * _w.StaatsLuecke) - 0.6f) * (0.5f + (0.5f * MathF.Sin((Zeit * 0.9f) + t.Meter))));
    }

    /// <summary>Ist an dieser Hoehe ein Glied (keine Luecke, kein Riss)?</summary>
    public bool StaatsGlied(Tier t, float y)
    {
        var (oben, unten) = StaatsKette(t);
        return y <= oben && y >= unten && MathF.Abs(y - StaatsLuecke(t)) > _w.StaatsLuecke && (t.Riss <= 0 || MathF.Abs(y - t.RissY) > _w.StaatsLuecke * 1.3f);
    }

    private void Staatsqualle(Tier t)
    {
        t.Riss = MathF.Max(0, t.Riss - Takt);
        (t.X, t.Y) = (t.Meter, StaatsKette(t).Oben);
        if (MathF.Abs(BootX - t.X) < 0.4f + (_w.BootRadius * 0.6f))
        {
            // getroffen wird, wo ein Glied am Boot ist (Mitte, oben und unten)
            foreach (var dy in new[] { 0f, 0.45f, -0.45f })
            {
                if (StaatsGlied(t, BootY + dy))
                {
                    BootTreffen(t.X, BootY + dy);
                    break;
                }
            }
        }
    }

    // ---------- Muell: verfaengt sich in der Schraube, greifen und mitnehmen ----------

    private void Muell(Tier t)
    {
        if (t.Haengt)
        {
            (t.X, t.Y) = (BootX - 1.25f, BootY - 0.15f);
            return;
        }
        (t.X, t.Y) = (t.Meter - (0.3f * t.Uhr), KabelY(t.Meter) + t.Hoehe + (0.3f * MathF.Sin((Zeit * 0.8f) + t.Meter)));
        if (BeruehrtBoot(t.X, t.Y, 0.55f) && Schutz <= 0)
        {
            t.Haengt = true;
            BootTreffen(t.X, t.Y);
            Melden(Ereignis.TierStupst, t.X, t.Y, t.Sorte);
        }
    }

    // ---------- Kormoran: Blasenspur von oben, dann stoesst er schraeg herab ----------

    private void Kormoran(Tier t)
    {
        switch (t.Zustand)
        {
            case TierZustand.Lauert:
                if (t.Meter < Rechts - 3f)
                {
                    Wird(t, TierZustand.Warnt);
                    (t.X, t.Y) = (t.Meter, Decke + 1.2f);
                    Melden(Ereignis.TierWarnt, t.X, Decke, t.Sorte);
                }
                break;
            case TierZustand.Warnt:
                // die Blasenspur zeigt, wo er hereinkommt; gezielt wird auf das Boot am Ende der Warnung
                (t.ZielX, t.ZielY) = (BootX, BootY);
                if (t.Uhr >= _w.KormoranWarnung)
                {
                    Wird(t, TierZustand.Greift);
                    var (dx, dy) = (t.ZielX - t.X, t.ZielY - t.Y);
                    var lang = MathF.Max(0.1f, MathF.Sqrt((dx * dx) + (dy * dy)));
                    (t.ZielX, t.ZielY) = (dx / lang, dy / lang);
                    Melden(Ereignis.BohrerSaust, t.X, t.Y, t.Sorte);
                }
                break;
            case TierZustand.Greift:
                (t.X, t.Y) = (t.X + (t.ZielX * _w.KormoranTempo * Takt), t.Y + (t.ZielY * _w.KormoranTempo * Takt));
                if (BeruehrtBoot(t.X, t.Y, 0.5f))
                {
                    BootTreffen(t.X, t.Y);
                }
                if (t.Y < KabelY(t.X) + 0.8f || t.Uhr > 2.5f)
                {
                    Wird(t, TierZustand.Weg);
                }
                break;
        }
    }

    // ---------- Wollhandkrabben: ziehen am Kabel entlang und graben es frei ----------

    public (float X, float Y) WollOrt(Tier t, int i)
    {
        var x = t.X + (i * WollAbstand);
        return (x, KabelY(x) + 0.25f);
    }

    private void WollZug(Tier t)
    {
        t.X -= _w.WollTempo * Takt;
        t.Y = KabelY(t.X) + 0.25f;
        t.Graben += Takt;
        if (t.Graben >= _w.WollReisst && t.X > Signal + 1.5f && t.X < Rechts - 1f)
        {
            t.Graben = 0;
            if (Reissen(t.X))
            {
                Melden(Ereignis.KrabbeSchneidet, t.X, t.Y, t.Sorte);
            }
        }
    }

    // ---------- Versunkene Stadt: Krebs im Tongefaess, Rotfeuerfisch, Rochen (ARK-88) ----------

    /// <summary>Krebs: wohnt in einem Tongefaess am Kabel. Faehrt das Boot vorbei, wackelt es, dann laeuft er ihm nach und schneidet unterwegs einmal ins Kabel.</summary>
    private void Krebs(Tier t)
    {
        switch (t.Zustand)
        {
            case TierZustand.Lauert:
                (t.X, t.Y) = (t.Meter, KabelY(t.Meter) + 0.45f);
                if (t.X > Signal && MathF.Abs(BootX - t.X) < 4.5f)
                {
                    Wird(t, TierZustand.Warnt);
                    Melden(Ereignis.TierWarnt, t.X, t.Y, t.Sorte);
                }
                break;
            case TierZustand.Warnt:
                t.Offen = MathF.Min(1f, t.Uhr / _w.TierWarnung);
                if (t.Uhr >= _w.TierWarnung)
                {
                    Wird(t, TierZustand.Greift);
                }
                break;
            case TierZustand.Greift:
                var weg = BootX + 0.8f - t.X;
                t.X = MathF.Min(t.X + (Math.Clamp(weg * 2f, -_w.KrebsTempo, _w.KrebsTempo + Tempo) * Takt), Rechts - 1f);
                t.Y = KabelY(t.X) + 0.45f;
                t.Graben += Takt;
                if (t.Graben >= _w.KrebsSchneidet && t.Graben - Takt < _w.KrebsSchneidet && Reissen(t.X))
                {
                    Melden(Ereignis.KrabbeSchneidet, t.X, t.Y, t.Sorte);
                }
                if (BeruehrtBoot(t.X, t.Y, 0.55f))
                {
                    BootTreffen(t.X, t.Y);
                }
                if (t.X < Signal + 0.6f || t.Uhr > 14f)
                {
                    // das Licht des Signals verjagt ihn, irgendwann hat er auch genug
                    Wird(t, TierZustand.Weg);
                }
                break;
        }
    }

    /// <summary>Halbe Breite des Rotfeuerfischs mit seinen Stacheln.</summary>
    public const float FeuerfischRadius = 0.95f;

    /// <summary>Rotfeuerfisch: steht im Wasser, treibt langsam auf und ab; wer seine Stacheln beruehrt, wird lahm. Ein Schallring verscheucht ihn.</summary>
    private void Feuerfisch(Tier t)
    {
        t.Offen = 1f;
        (t.X, t.Y) = (t.Meter - (0.25f * t.Uhr), KabelY(t.Meter) + t.Hoehe + (1.1f * MathF.Sin((Zeit * 0.7f) + t.Meter)));
        if (BeruehrtBoot(t.X, t.Y, FeuerfischRadius))
        {
            BootTreffen(t.X, t.Y);
        }
    }

    /// <summary>Rochen: liegt im Sand versteckt, nur Augen und Rand sind zu sehen. Kommt das Boot nahe, wirbelt Sand auf, dann steigt er schraeg nach links auf.</summary>
    private void Rochen(Tier t)
    {
        switch (t.Zustand)
        {
            case TierZustand.Lauert:
                (t.X, t.Y) = (t.Meter, KabelY(t.Meter) + 0.1f);
                if (t.X > Signal && t.X - BootX is < 4f and > -3f)
                {
                    Wird(t, TierZustand.Warnt);
                    Melden(Ereignis.TierWarnt, t.X, t.Y, t.Sorte);
                }
                break;
            case TierZustand.Warnt when t.Uhr >= _w.TierWarnung + 0.3f:
                Wird(t, TierZustand.Greift);
                break;
            case TierZustand.Greift:
                t.Offen = MathF.Min(1f, t.Uhr * 2f);
                (t.X, t.Y) = (t.X - (1.6f * Takt), t.Y + (_w.RochenTempo * Takt));
                if (MathF.Abs(t.X - BootX) < 1.3f + (_w.BootRadius * 0.6f) && MathF.Abs(t.Y - BootY) < 0.4f + (_w.BootRadius * 0.6f))
                {
                    BootTreffen(t.X, t.Y);
                }
                if (t.Y > Decke + 2.5f)
                {
                    Wird(t, TierZustand.Weg);
                }
                break;
        }
    }

    // ---------- Schallringe und Greifarm ----------

    /// <summary>Wo ein Schallring dieses Tier trifft (null = gar nicht).</summary>
    private IEnumerable<(float X, float Y)> TierZiele(Tier t)
    {
        switch (t.Sorte)
        {
            case "muraene" or "viperfisch":
                yield return KopfOrt(t);
                if (t.Sorte == "muraene")
                {
                    yield return TierHeim(t);
                }
                break;
            case "kugelfisch" or "robbe" or "spuckfisch" or "krebs" or "feuerfisch" or "rochen":
                yield return (t.X, t.Y);
                break;
            case "hai":
                yield return (t.X - 0.9f, t.Y);
                break;
            case "maehne":
                // auf die Faeden, irgendwo zwischen Glocke und Spitze
                for (var y = MaehneGlocke; y >= MaehneSpitze(t); y -= 0.8f)
                {
                    yield return (t.X, y);
                }
                break;
            case "glutaal":
                yield return (t.Meter, KabelY(t.Meter) + 0.15f + (GlutHoch(t) * 0.6f));
                break;
            case "staatsqualle":
                var (oben, unten) = StaatsKette(t);
                for (var y = unten; y <= oben; y += 0.6f)
                {
                    yield return (t.X, y);
                }
                break;
            case "wollkrabbe":
                for (var i = 0; i < Wollkrabben; i++)
                {
                    yield return WollOrt(t, i);
                }
                break;
        }
    }

    private void TiereRing(Ring r, float radius)
    {
        foreach (var t in _tiere.Where(t => t.Zustand is not (TierZustand.Wartet or TierZustand.Weg)))
        {
            if (t.Sorte == "spuckfisch")
            {
                foreach (var b in t.Blasen.Where(b => !b.Weg))
                {
                    var (bx, by) = BlasenOrt(b);
                    if (Abstand(bx, by, r.X, r.Y) < radius + 0.5f && r.Getroffen.Add(b))
                    {
                        b.Weg = true;
                        Melden(Ereignis.BlasePlatzt, bx, by, "glutblase");
                    }
                }
                continue;
            }
            if (t.Sorte == "schleimaal")
            {
                // sein Schleim schluckt den Ring
                if (Abstand(t.X, t.Y, r.X, r.Y) < radius + 0.7f)
                {
                    r.Weg = _w.RingWeite;
                    Melden(Ereignis.RingGeschluckt, t.X, t.Y, t.Sorte);
                }
                continue;
            }
            if (t.Zustand == TierZustand.Zurueck && t.Sorte != "staatsqualle")
            {
                continue;
            }
            var treffer = TierZiele(t).Where(p => Abstand(p.X, p.Y, r.X, r.Y) < radius + 0.8f).Select(p => ((float X, float Y)?)p).FirstOrDefault();
            if (treffer is not { } p || !r.Getroffen.Add(t))
            {
                continue;
            }
            switch (t.Sorte)
            {
                case "staatsqualle":
                    (t.Riss, t.RissY) = (_w.StaatsRiss, p.Y);
                    if (!t.Bezahlt)
                    {
                        t.Bezahlt = true;
                        Punkte += _w.PunkteGegner;
                    }
                    Melden(Ereignis.TierZurueck, p.X, p.Y, t.Sorte);
                    break;
                case "muraene" or "hai" or "maehne" or "glutaal":
                    Vertreiben(t, TierZustand.Zurueck);
                    break;
                default:
                    Vertreiben(t);
                    break;
            }
        }
    }

    /// <summary>Greifarm: Eisenschnecke zur Seite setzen, Schleimaal abziehen, Muell mitnehmen. Wahr, wenn er etwas gegriffen hat.</summary>
    private bool TierGreifen()
    {
        var (ax, ay) = (BootX + 0.35f, BootY - 1.45f);
        var t = _tiere.Where(t => t is { Zustand: not (TierZustand.Wartet or TierZustand.Weg), Sorte: "eisenschnecke" or "schleimaal" or "muell" }
            && (t.Haengt || Abstand(t.X, t.Y, ax, ay) <= _w.GreifWeite)).MinBy(t => t.Haengt ? 0 : Abstand(t.X, t.Y, ax, ay));
        if (t is null)
        {
            return false;
        }
        t.Haengt = false;
        Vertreiben(t);
        Melden(Ereignis.TierGegriffen, t.X, t.Y, t.Sorte);
        return true;
    }

    /// <summary>Ein Schleimaal haengt ueber diesem Bruch: dort kommt der Greifarm nicht an das Kabel.</summary>
    private bool UnterAal(Bruch b) => _tiere.Any(t => t is { Sorte: "schleimaal", Zustand: not (TierZustand.Wartet or TierZustand.Weg) } && MathF.Abs(t.Meter - b.Meter) < 1.6f)
        || _tiere.Any(t => t is { Sorte: "schleimaal", Zustand: TierZustand.Wartet } && MathF.Abs(t.Meter - b.Meter) < 1.6f);

    /// <summary>Ziele fuer die Zielhilfe des Echolots.</summary>
    private IEnumerable<(float X, float Y)> TierRingziele() =>
        _tiere.Where(t => t.Zustand is not (TierZustand.Wartet or TierZustand.Weg or TierZustand.Zurueck) && t.Sorte is not ("barrakuda" or "kormoran" or "eisenschnecke" or "schleimaal" or "muell" or "spuckfisch" or "staatsqualle" or "maehne"))
            .SelectMany(t => TierZiele(t).Take(1))
            .Concat(_tiere.Where(t => t is { Sorte: "spuckfisch" }).SelectMany(t => t.Blasen.Where(b => !b.Weg).Select(BlasenOrt)))
            .Concat(_tiere.Where(t => t is { Sorte: "maehne", Zustand: TierZustand.Lauert }).Select(t => (t.X, Math.Clamp(BootY, MaehneSpitze(t) + 0.3f, MathF.Max(MaehneSpitze(t) + 0.3f, MaehneGlocke)))))
            .Concat(_tiere.Where(t => t is { Sorte: "staatsqualle", Zustand: TierZustand.Lauert }).Select(t => (t.X, Math.Clamp(BootY, StaatsKette(t).Unten, StaatsKette(t).Oben))));
}
