namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

public enum FallZustand
{
    Wartet,
    Zittert,
    Faellt,
    Weg,
}

/// <summary>
/// Was von oben faellt (Abschnitte 11, 15, 29 und 40): ein Eiszapfen zittert und knackt, ein Container haengt unter einem blinkenden Kranlicht; der Schatten
/// am Grund zeigt, wo es aufschlaegt. Ein Container reisst dort einen Bruch, ein Eiszapfen zerspringt nur. Einen Eiszapfen holt ein Schallring frueher herunter.
/// </summary>
public sealed class Faller(float x, string sorte)
{
    public float X { get; } = x;
    public string Sorte { get; } = sorte;
    public float Y { get; internal set; }
    public float Uhr { get; internal set; }
    public FallZustand Zustand { get; internal set; }
    /// <summary>Gefallen: so lange liegt es schon (nur Anzeige: Splitter, Staub).</summary>
    public float Liegt { get; internal set; }
    public bool Container => Sorte == "container";
}

/// <summary>
/// Eisfinger (Abschnitt 13): weisser Frost waechst fest an der Eisdecke herab, mit der Zeit bis auf den Grund (Weisung ARK-44). Wo er das Kabel beruehrt,
/// vereist ein Bruch; wer ihn beruehrt, wird lahm. Ein Schallring irgendwo auf ihn zerschlaegt ihn ganz, nach einer Pause waechst er von der Decke neu.
/// </summary>
public sealed class Eisfinger(float x)
{
    public float X { get; } = x;
    /// <summary>So weit ist er von der Decke herabgekrochen.</summary>
    public float Laenge { get; internal set; }
    /// <summary>Nach einem Schallring wartet er so lange.</summary>
    public float Pause { get; internal set; }
    /// <summary>Das Signal ist vorbei: er vereist keinen Bruch mehr, steht aber weiter im Weg.</summary>
    public bool Fertig { get; internal set; }
    /// <summary>Hat seit dem letzten Wachsen das Kabel beruehrt (dort vereist einmal ein Bruch).</summary>
    public bool AmKabel { get; internal set; }
}

/// <summary>Treibender Kiel eines Eisbergs (Abschnitt 14): treibt langsamer als das Bild, schleift hinter dem Kabel ueber den Grund und reisst vor sich in seiner Furche Brueche, die man kommen sieht.</summary>
public sealed class Kiel(float meter)
{
    public float Meter { get; } = meter;
    public float X { get; internal set; }
    public bool Da { get; internal set; }
    public bool Weg { get; internal set; }
    /// <summary>Wo er zuletzt einen Bruch gerissen hat.</summary>
    internal float RissBei { get; set; }
    /// <summary>Hier entsteht gleich der naechste Bruch (die Furche laeuft schon darauf zu), NaN = keiner.</summary>
    public float Naechster { get; internal set; } = float.NaN;
}

/// <summary>Bimsbrocken (Abschnitt 18): steigt vom Grund auf und versperrt den Weg; Schallringe zerbroeseln ihn.</summary>
public sealed class Bims(float x, float hoehe)
{
    public float X { get; } = x;
    public float Hoehe { get; } = hoehe;
    /// <summary>So hoch ueber dem Kabel ist er schon gestiegen.</summary>
    public float Hoch { get; internal set; } = -0.6f;
    public int Treffer { get; internal set; }
    public bool Wach { get; internal set; }
    /// <summary>Zerbroeselt seit so vielen Sekunden (nur Anzeige).</summary>
    public float Zerfaellt { get; internal set; }
    public bool Weg => Zerfaellt > 0;
}

/// <summary>Kleiner Lichtfaenger (Abschnitt 23): sein Koeder sieht aus wie ein Bruch, pulsiert aber langsam, pendelt, spruehet keine Funken und sitzt nie am Kabel.</summary>
public sealed class Koeder(float x, float hoehe)
{
    public float X { get; } = x;
    public float Hoehe { get; } = hoehe;
    /// <summary>Hat zugebissen (nur Anzeige: Maul auf).</summary>
    public float Biss { get; internal set; }
    public float Flucht { get; internal set; }
    public bool Weg => Flucht > 0;
}

/// <summary>Sog (Abschnitte 26 bis 28): Sturmwelle zieht im Takt nach oben, die Schraube eines Schiffs zieht zu sich, der Rohrkopf des Saugbaggers auch.</summary>
public sealed class Sog(float meter, float laenge, float kraftX, float kraftY, string sorte, float takt)
{
    public float Meter { get; } = meter;
    public float Laenge { get; } = laenge;
    public float KraftX { get; } = kraftX;
    public float KraftY { get; } = kraftY;
    public string Sorte { get; } = sorte;
    /// <summary>Welle: Lauf durch Ruhe - Warnung - Zug.</summary>
    public float Takt { get; internal set; } = takt;
    public bool Warnt { get; internal set; }
    public bool An { get; internal set; }
    /// <summary>Schraube und Bagger: Ort des Kopfes.</summary>
    public float X { get; internal set; }
    public float Y { get; internal set; }
    public bool Da { get; internal set; }
    public bool Weg { get; internal set; }
    public bool Welle => Sorte == "welle";
}

/// <summary>Neue Gefahren ab Abschnitt 11 (Plan SS-12). Jede kuendigt sich durch Form, Licht, Bewegung oder Ton an, ein Schild gibt es dort nicht.</summary>
public sealed partial class Regeln
{
    private readonly List<Faller> _faller = [];
    private readonly List<Eisfinger> _finger = [];
    private readonly List<Kiel> _kiele = [];
    private readonly List<Bims> _bims = [];
    private readonly List<Koeder> _koeder = [];
    private readonly List<Sog> _soege = [];

    public IReadOnlyList<Faller> Faller => _faller;
    public IReadOnlyList<Eisfinger> Eisfinger => _finger;
    public IReadOnlyList<Kiel> Kiele => _kiele;
    public IReadOnlyList<Bims> AlleBims => _bims;
    public IReadOnlyList<Koeder> AlleKoeder => _koeder;
    public IReadOnlyList<Sog> Soege => _soege;
    /// <summary>So stark zieht ein Sog das Boot gerade.</summary>
    public float SogX { get; private set; }
    public float SogY { get; private set; }

    private bool NeuesVorkommen(Vorkommen v)
    {
        switch (v.Art)
        {
            case "faellt": _faller.Add(new Faller(v.Meter, v.Sorte)); return true;
            case "eisfinger": _finger.Add(new Eisfinger(v.Meter)); return true;
            case "kiel": _kiele.Add(new Kiel(v.Meter)); return true;
            case "bims": _bims.Add(new Bims(v.Meter, v.Hoehe)); return true;
            case "koeder": _koeder.Add(new Koeder(v.Meter, v.Hoehe)); return true;
            case "sog": _soege.Add(new Sog(v.Meter, v.Laenge, v.Kraft[0], v.Kraft[1], v.Sorte, (v.Takt ?? v.Meter) % _w.SogUmlauf)); return true;
            case "boss": _boss = new Boss(v.Meter, v.Sorte); return true;
            case "tier": TierDazu(v); return true;
            default: return StadtVorkommen(v);
        }
    }

    private void NeueBewegen()
    {
        FallerBewegen();
        FingerBewegen();
        KieleBewegen();
        BimsBewegen();
        KoederBewegen();
        StadtBewegen();
        BossBewegen();
        TiereBewegen();
    }

    // ---------- Fallen ----------

    private void FallerBewegen()
    {
        foreach (var f in _faller.Where(f => f.Zustand != FallZustand.Weg))
        {
            f.Uhr += Takt;
            switch (f.Zustand)
            {
                case FallZustand.Wartet when f.X < Rechts - 2.5f:
                    (f.Zustand, f.Uhr, f.Y) = (FallZustand.Zittert, 0, Decke + 1.2f);
                    Melden(Ereignis.FallWarnt, f.X, f.Y, f.Sorte);
                    break;
                case FallZustand.Zittert when f.Uhr >= _w.FallWarnung:
                    FallenLassen(f);
                    break;
                case FallZustand.Faellt:
                    f.Y -= _w.FallTempo * MathF.Min(1f, 0.35f + f.Uhr) * Takt;
                    var breit = f.Container ? _w.ContainerBreite : _w.FallBreite;
                    if (MathF.Abs(f.X - BootX) < breit + (_w.BootRadius * 0.7f) && MathF.Abs(f.Y - BootY) < (f.Container ? 1.3f : 0.9f) + (_w.BootRadius * 0.6f))
                    {
                        BootTreffen(f.X, f.Y);
                    }
                    if (f.Y <= KabelY(f.X) + 0.2f)
                    {
                        (f.Zustand, f.Y) = (FallZustand.Weg, KabelY(f.X));
                        Melden(Ereignis.Aufschlag, f.X, f.Y, f.Sorte);
                        if (f.Container && f.X > Signal + 1f)
                        {
                            Reissen(f.X);
                        }
                    }
                    break;
            }
            if (f.X < Links - 4f)
            {
                f.Zustand = FallZustand.Weg;
            }
        }
        foreach (var f in _faller.Where(f => f.Zustand == FallZustand.Weg && f.Y != 0))
        {
            f.Liegt += Takt;
        }
    }

    private void FallenLassen(Faller f)
    {
        (f.Zustand, f.Uhr) = (FallZustand.Faellt, 0);
        Melden(Ereignis.Faellt, f.X, f.Y, f.Sorte);
    }

    /// <summary>Ein neuer Bruch (von einem Gegner gerissen, darum ohne Punkte beim Flicken), nie zu dicht an einem anderen.</summary>
    private bool Reissen(float x, bool vereist = false)
    {
        // hinter dem Signal waere er sofort vorbei
        if (x < Signal + 1.5f || _brueche.Any(b => !b.Vorbei && MathF.Abs(b.Meter - x) < _w.BruchAbstand) || x > _a.Laenge - 1f)
        {
            return false;
        }
        _brueche.Add(new Bruch(x, true) { Vereist = vereist });
        Melden(Ereignis.NeuerBruch, x, KabelY(x));
        return true;
    }

    // ---------- Eisfinger ----------

    /// <summary>Unterkante der Eisdecke: hier setzt jeder Eisfinger an (die Meereswelt zeichnet die Decke genau hier).</summary>
    public float Eisdecke => Decke + EisdeckeAbstand;

    /// <summary>So weit liegt die Unterkante der Eisdecke ueber <see cref="Decke"/>.</summary>
    public const float EisdeckeAbstand = 2.6f;

    /// <summary>So weit (Meter) reicht das Schiff einer Schiffsschraube vor sie: Rumpf von der Nabe bis zur Spitze des Wulstbugs (Modell <c>rumpf</c>).</summary>
    public const float SchiffBug = 28.5f;

    /// <summary>So weit reicht das Schiff hinter die Nabe (Heckueberhang und Ruder).</summary>
    public const float SchiffHeck = 2.7f;

    /// <summary>Spitze eines Eisfingers.</summary>
    public float FingerSpitze(Eisfinger f) => Eisdecke - f.Laenge;

    /// <summary>
    /// Halbe Breite des Eiszapfens auf Hoehe <paramref name="y"/> (ARK-52): oben an der Decke 1,1 m, nach unten spitz zulaufend.
    /// Genau so breit zeichnet ihn die Meereswelt, und genau so weit macht er das Boot lahm.
    /// </summary>
    public float FingerHalb(Eisfinger f, float y) => ZapfenHalb((Eisdecke - y) / MathF.Max(0.3f, f.Laenge));

    /// <summary>Form des Eiszapfens: halbe Breite bei <paramref name="u"/> = 0 (Decke) bis 1 (Spitze).</summary>
    public static float ZapfenHalb(float u) => 1.1f * (1f - (0.88f * MathF.Pow(Math.Clamp(u, 0f, 1f), 1.8f)));

    /// <summary>Bis hierher waechst ein Eisfinger hoechstens: auf den Grund (der liegt 0,2 unter dem Kabel).</summary>
    public float FingerGrund(Eisfinger f) => KabelY(f.X) - 0.2f;

    private void FingerBewegen()
    {
        foreach (var f in _finger.Where(f => f.X < Rechts - 1f && f.X > Links - 3f))
        {
            // ist das Signal vorbei, kann er keinen Bruch mehr vereisen, bleibt aber stehen und waechst weiter (nur das Echolot bricht ihn)
            f.Fertig |= f.X < Signal + 0.5f;
            f.Pause = MathF.Max(0, f.Pause - Takt);
            f.Laenge = MathF.Min(Eisdecke - FingerGrund(f), f.Laenge + (f.Pause > 0 ? 0 : _w.FingerTempo * Takt));
            var spitze = FingerSpitze(f);
            if (MathF.Abs(f.X - BootX) < FingerHalb(f, BootY) + (_w.BootRadius * 0.6f) && BootY > spitze - (_w.BootRadius * 0.6f))
            {
                BootTreffen(f.X, BootY);
            }
            if (!f.AmKabel && spitze <= KabelY(f.X) + 0.25f)
            {
                // er waechst weiter bis auf den Grund, der Bruch vereist nur einmal
                f.AmKabel = true;
                Melden(Ereignis.Vereist, f.X, KabelY(f.X));
                if (f.X > Signal + 1.5f && !Reissen(f.X, vereist: true))
                {
                    // liegt dort schon ein Bruch, friert er zu
                    foreach (var b in _brueche.Where(b => !b.Vorbei && !b.Geflickt && MathF.Abs(b.Meter - f.X) < _w.BruchAbstand))
                    {
                        b.Vereist = true;
                    }
                }
            }
        }
    }

    // ---------- Kiel ----------

    private void KieleBewegen()
    {
        foreach (var k in _kiele.Where(k => !k.Weg && k.Meter <= Rechts + 2f))
        {
            if (!k.Da)
            {
                (k.Da, k.X, k.RissBei) = (true, Rechts + 3f, Rechts + 3f);
                Melden(Ereignis.KielKommt, k.X, KabelY(k.X));
            }
            // treibt langsamer als das Bild in Fahrtrichtung: er schiebt sich von rechts herein; die Furche laeuft vor ihm her, dort reisst es als Naechstes
            k.X += _w.KielTempo * Takt;
            var stelle = k.RissBei + _w.KielReisst;
            k.Naechster = stelle > Signal + _w.BruchAbstand && stelle - k.X < _w.KielTempo * _w.KielWarnung ? stelle : float.NaN;
            if (k.X >= stelle)
            {
                k.RissBei = stelle;
                if (stelle > Signal + _w.BruchAbstand && stelle < Rechts - 1f)
                {
                    Reissen(stelle);
                }
            }
            if (k.X < Links - 6f)
            {
                k.Weg = true;
            }
        }
    }

    // ---------- Bims ----------

    private void BimsBewegen()
    {
        foreach (var b in _bims)
        {
            if (b.Weg)
            {
                b.Zerfaellt += Takt;
                continue;
            }
            b.Wach = b.Wach || b.X < Rechts + 1f;
            if (!b.Wach || b.X < Links - 3f)
            {
                continue;
            }
            b.Hoch = MathF.Min(b.Hoehe, b.Hoch + (_w.BimsTempo * Takt));
            var (x, y) = BimsOrt(b);
            if (Abstand(x, y, BootX, BootY) < _w.BimsRadius + (_w.BootRadius * 0.8f))
            {
                BootTreffen(x, y);
            }
        }
    }

    public (float X, float Y) BimsOrt(Bims b) => (b.X, KabelY(b.X) + b.Hoch + (b.Hoch >= b.Hoehe ? 0.18f * MathF.Sin((Zeit * 1.1f) + b.X) : 0));

    private void BimsRing(Ring r, float radius)
    {
        foreach (var b in _bims.Where(b => b is { Weg: false, Wach: true }))
        {
            var (x, y) = BimsOrt(b);
            if (Abstand(x, y, r.X, r.Y) < radius + _w.BimsRadius && r.Getroffen.Add(b))
            {
                // ein Ring zerbroeselt nur einen Brocken
                r.Weg = _w.RingWeite;
                b.Treffer++;
                Melden(Ereignis.BimsGetroffen, x, y);
                if (b.Treffer >= _w.BimsTreffer)
                {
                    b.Zerfaellt = Takt;
                    Punkte += _w.PunkteGegner;
                    Melden(Ereignis.GegnerWeg, x, y);
                }
                return;
            }
        }
    }

    // ---------- Koeder ----------

    public (float X, float Y) KoederOrt(Koeder k) => (k.X + (0.55f * MathF.Sin((Zeit * 0.9f) + k.X)), KabelY(k.X) + k.Hoehe + (0.25f * MathF.Sin((Zeit * 0.6f) + (k.X * 0.3f))));

    private void KoederBewegen()
    {
        foreach (var k in _koeder)
        {
            k.Biss = MathF.Max(0, k.Biss - Takt);
            k.Flucht += k.Weg ? Takt : 0;
        }
    }

    /// <summary>Wer mit dem Greifarm nach dem Koeder greift, wird gebissen.</summary>
    private bool KoederGreifen()
    {
        var (ax, ay) = (BootX + 0.35f, BootY - 1.45f);
        foreach (var k in _koeder.Where(k => !k.Weg && MathF.Abs(k.X - BootX) < 6f))
        {
            var (x, y) = KoederOrt(k);
            if (Abstand(x, y, ax, ay) < _w.KoederBiss)
            {
                k.Biss = 0.6f;
                Melden(Ereignis.Biss, x, y);
                BootTreffen(x, y);
                return true;
            }
        }
        return false;
    }

    private void KoederRing(Ring r, float radius)
    {
        foreach (var k in _koeder.Where(k => !k.Weg))
        {
            var (x, y) = KoederOrt(k);
            if (Abstand(x, y, r.X, r.Y) < radius + 0.8f && r.Getroffen.Add(k))
            {
                k.Flucht = Takt;
                Punkte += _w.PunkteGegner;
                Melden(Ereignis.GegnerWeg, x, y);
            }
        }
    }

    // ---------- Sog ----------

    /// <summary>Wie stark ein Sog das Boot jetzt zieht (wird zur Stroemung gezaehlt, angedockt haelt der Greifarm).</summary>
    private void SogSpueren()
    {
        var (sx, sy) = (0f, 0f);
        foreach (var s in _soege.Where(s => !s.Weg))
        {
            if (s.Welle)
            {
                var vorher = s.An || s.Warnt;
                s.Takt = (s.Takt + Takt) % _w.SogUmlauf;
                s.An = s.Takt >= _w.SogUmlauf - _w.SogAn;
                s.Warnt = !s.An && s.Takt >= _w.SogUmlauf - _w.SogAn - _w.SogWarnung;
                var hier = BootX >= s.Meter && BootX <= s.Meter + s.Laenge;
                if (s.Warnt && !vorher && s.Meter < Rechts && s.Meter + s.Laenge > Links)
                {
                    Melden(Ereignis.SogWarnt, MathF.Max(s.Meter, BootX), Decke, s.Sorte);
                }
                if (s.An && hier)
                {
                    (sx, sy) = (sx + s.KraftX, sy + s.KraftY);
                }
                if (s.Meter + s.Laenge < Links - 2f)
                {
                    s.Weg = true;
                }
                continue;
            }
            if (!s.Da)
            {
                if (s.Meter > Rechts + 1f)
                {
                    continue;
                }
                s.Da = true;
                // die Schraube sitzt am Heck eines Schiffs, das Bug voran nach links faehrt: es taucht mit dem Bug rechts ausserhalb des Bildes auf
                (s.X, s.Y) = s.Sorte == "schraube" ? (Rechts + 5f + SchiffBug, Decke + 0.6f) : (Rechts + 2f, KabelY(Rechts + 2f) + 0.9f);
                Melden(Ereignis.SogWarnt, s.X, s.Y, s.Sorte);
            }
            // die Schraube faehrt ueber das Bild, der Bagger kriecht ueber den Grund; nach seiner Strecke ist der Spuk vorbei
            s.X -= (s.Sorte == "schraube" ? _w.SchraubeTempo : _w.BaggerTempo) * Takt;
            s.Y = s.Sorte == "schraube" ? Decke + 0.6f : KabelY(s.X) + 0.9f + (0.3f * MathF.Sin(Zeit * 1.7f));
            s.An = true;
            var (dx, dy) = (s.X - BootX, s.Y - BootY);
            var weit = MathF.Sqrt((dx * dx) + (dy * dy));
            if (weit < _w.SogWeite && weit > 0.05f)
            {
                var zug = MathF.Sqrt((s.KraftX * s.KraftX) + (s.KraftY * s.KraftY)) * (1f - (weit / _w.SogWeite));
                (sx, sy) = (sx + (dx / weit * zug), sy + (dy / weit * zug));
            }
            if (weit < _w.SogBeruehrt + (_w.BootRadius * 0.6f))
            {
                BootTreffen(s.X, s.Y);
            }
            if (s.X < Links - 5f || s.X < s.Meter - s.Laenge)
            {
                s.Weg = true;
            }
        }
        (SogX, SogY) = (sx + StossSpueren(), sy);
    }

    // ---------- Vereiste und schwingende Brueche ----------

    /// <summary>Ein schwingender Bruch steht nie still: hier ist er gerade.</summary>
    public float BruchX(Bruch b) => b.Schwingt && !b.Geflickt ? b.Meter + (0.85f * MathF.Sin((Zeit * 1.9f) + b.Meter)) : b.Meter;

    private void EisRing(Ring r, float radius)
    {
        foreach (var b in _brueche.Where(b => b is { Vereist: true, Vorbei: false }))
        {
            if (Abstand(b.Meter, KabelY(b.Meter) + 0.3f, r.X, r.Y) < radius + 0.9f && r.Getroffen.Add(b))
            {
                b.Vereist = false;
                Melden(Ereignis.EisBricht, b.Meter, KabelY(b.Meter));
            }
        }
        foreach (var f in _faller.Where(f => f is { Zustand: FallZustand.Zittert, Container: false }))
        {
            if (MathF.Abs(f.X - r.X) < radius + 0.6f && r.Y > f.Y - 2.2f - radius && r.Getroffen.Add(f))
            {
                FallenLassen(f);
            }
        }
        foreach (var f in _finger.Where(f => f.Laenge > 0.3f))
        {
            // trifft der Ring ihn irgendwo zwischen Spitze und Decke, zerspringt er ganz; nach der Pause waechst er von der Decke neu
            if (MathF.Abs(f.X - r.X) < radius + 0.6f && r.Y > FingerSpitze(f) - radius - 0.2f && r.Y < Eisdecke && r.Getroffen.Add(f))
            {
                Melden(Ereignis.FingerZurueck, f.X, MathF.Max(FingerSpitze(f), r.Y));
                (f.Laenge, f.Pause, f.AmKabel) = (0, _w.FingerPause, false);
            }
        }
    }

    /// <summary>Ein Ring in einer Gasblasen-Saeule wird mit hinaufgerissen.</summary>
    private void RingLenken(Ring r)
    {
        foreach (var s in _stroemungen.Where(s => s.Lenkt && r.X >= s.Von && r.X <= s.Bis))
        {
            r.X += s.KraftX * 0.6f * Takt;
            r.Y += s.KraftY * 0.6f * Takt;
        }
    }

    /// <summary>Ziele fuer die Zielhilfe des Echolots ab Abschnitt 11.</summary>
    private IEnumerable<(float X, float Y)> NeueRingziele() =>
        _brueche.Where(b => b is { Vereist: true, Vorbei: false } && b.Meter > Signal).Select(b => (b.Meter, KabelY(b.Meter) + 0.3f))
            .Concat(_bims.Where(b => b is { Weg: false, Wach: true }).Select(BimsOrt))
            .Concat(_finger.Where(f => f.Laenge > 0.5f).Select(f => (f.X, Math.Clamp(BootY, FingerSpitze(f) + 0.4f, MathF.Max(FingerSpitze(f) + 0.4f, Eisdecke - 0.5f)))))
            .Concat(_faller.Where(f => f is { Zustand: FallZustand.Zittert, Container: false }).Select(f => (f.X, f.Y - 1.2f)))
            .Concat(StadtRingziele())
            .Concat(BossRingziele())
            .Concat(TierRingziele());
}
