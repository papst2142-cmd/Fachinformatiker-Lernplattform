namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisung ARK-134: so haelt die Figur ihre Waffe. Der Kolben liegt an der rechten Schulter, und beim Zielen nach oben lehnt sich der Oberkoerper zurueck;
/// der Drehpunkt der Waffe wandert mit der Schulter. Regeln und Bild rechnen beide hiermit, darum kommt der Schuss genau
/// aus der gezeichneten Muendung. Maße in Metern in der Spielebene: x nach vorn (Blickrichtung), y von den Fuessen nach oben. Die drei Gelenke des
/// Rueckens misst <c>Figur</c> beim Laden an der eigenen Figur (Mann und Frau verschieden groß, eine Regel fuer beide).
/// </summary>
public sealed class Zielhaltung
{
    private readonly (float X, float Y) _unten, _erstes, _zweites, _schulter;
    private readonly bool _starr;
    private readonly float _vorn, _kolben, _sinkt, _zurueck, _vorHoch, _spaet;

    /// <param name="unten">Unterstes Gelenk des Rueckens (steht beim Zielen fest).</param>
    /// <param name="mitte">Mittleres Gelenk, aufrecht gemessen.</param>
    /// <param name="oben">Oberes Gelenk, aufrecht gemessen.</param>
    /// <param name="starr">Gegenprobe: Oberkoerper und Drehpunkt bleiben in jeder Richtung stehen (so lag der Arm vor dem Gesicht).</param>
    /// <param name="anschlag">Hoehe des Drehpunkts geradeaus (<see cref="Waffenhaltung.Anschlag"/>).</param>
    /// <param name="vorn">So weit liegt er geradeaus vor der Koerpermitte.</param>
    /// <param name="kolben">So weit liegt der Kolben unter dem Lauf (<see cref="Waffe.Kolben"/>).</param>
    /// <param name="sinkt">So weit sinkt der Drehpunkt beim Zielen senkrecht nach oben mit der Schulter (<see cref="Waffenhaltung.SinktHoch"/>).</param>
    /// <param name="zurueck">So weit nimmt sie die Waffe nach unten hoechstens zurueck (<see cref="Waffenhaltung.ZurueckTief"/>).</param>
    /// <param name="vorHoch">So weit rueckt der Drehpunkt beim Zielen senkrecht nach oben nach vorn (<see cref="Waffenhaltung.VorHoch"/>).</param>
    /// <param name="spaet">Wie spaet beides einsetzt (<see cref="Waffenhaltung.Spaet"/>).</param>
    public Zielhaltung((float X, float Y) unten, (float X, float Y) mitte, (float X, float Y) oben, bool starr = false, float anschlag = Lauf.Anschlag, float vorn = 0, float kolben = 0, float sinkt = 0, float zurueck = ZurueckHoechstens, float vorHoch = 0, float spaet = HinaufSpaet)
    {
        _starr = starr;
        _vorn = vorn;
        _kolben = kolben;
        _sinkt = sinkt;
        _zurueck = zurueck;
        _vorHoch = vorHoch;
        _spaet = spaet;
        _unten = unten;
        _erstes = (mitte.X - unten.X, mitte.Y - unten.Y);
        _zweites = (oben.X - mitte.X, oben.Y - mitte.Y);
        // geradeaus liegt der Drehpunkt an diesem Platz: daraus der Platz an der Schulter
        var (x, y) = Ruecken(0);
        _schulter = Gedreht((vorn - x, anschlag - y), -Lehnen(0));
    }

    /// <summary>Unterstes Gelenk des Rueckens; steht beim Zielen fest.</summary>
    public (float X, float Y) Unten => _unten;

    /// <summary>
    /// Grad: geradeaus und nach unten leicht vorgebeugt (fester Stand), senkrecht nach oben zurueckgelehnt. Weiter vorbeugen darf er sich nach unten nicht:
    /// dann laege der Drehpunkt vor den Fuessen, und genau darunter gaebe es Punkte, die weder von links noch von rechts zu treffen sind.
    /// </summary>
    public const float Gerade = -14, Hoch = 36;

    /// <summary>So weit (Bogenmaß, nach hinten positiv) lehnt sich der Oberkoerper bei dieser Hoehe der Zielrichtung (0 = geradeaus, nach oben positiv, vom Koerper aus).</summary>
    public float Lehnen(float hoehe)
    {
        var grad = _starr ? 0 : hoehe * 180 / MathF.PI;
        return MathF.PI / 180 * (Gerade + ((Hoch - Gerade) * Sanft((grad - 5) / 80)));
    }

    /// <summary>Drehpunkt der Waffe (Platz des Kolbens an der Schulter): x nach vorn, y ueber den Fuessen.</summary>
    public (float X, float Y) Drehpunkt(float hoehe)
    {
        var (x, y) = Ruecken(hoehe);
        var (sx, sy) = Gedreht(_schulter, Lehnen(hoehe));
        // an der Schulter liegt der Kolben, nicht der Lauf: liegt der Lauf hoeher, dreht er sich um den Kolben. Ohne das ging der tiefe Kolben der
        // Schrotflinte beim Zielen nach unten 7 cm in die Brust und hing nach oben vor der Schulter in der Luft (ARK-148)
        var hinauf = _starr ? 0 : _kolben;
        var (dx, dy) = Gedreht((-Zurueck(hoehe), hinauf), hoehe);
        var hoch = Hinauf(hoehe);
        return (x + sx + dx - UeberDieFuesse(hoehe) + (_vorHoch * hoch), y + sy + dy - hinauf - (_sinkt * hoch));
    }

    /// <summary>
    /// Senkrecht nach unten liegt der Drehpunkt ueber den Fuessen, nie davor: sonst gaebe es unter der Figur einen Streifen, den sie weder mit Blick nach links
    /// noch nach rechts trifft (doppelt so breit, wie die Waffe vor der Koerpermitte liegt). Der Lauf liegt ueber dem Kolben: seine
    /// Linie, nicht der Drehpunkt, geht in jeder steilen Richtung durch die Mitte. Mit dem festen Maß der Senkrechten blieb beim Wechsel der Seite ein Streifen von
    /// 1 mm, und je nach Rundung ging der Schuss dorthin bis 89 cm daneben.
    /// </summary>
    private float UeberDieFuesse(float hoehe)
    {
        // gebraucht wird das nur steil nach unten (ab 50 Grad); weit hinter der Senkrechten, wohin nie jemand zielt, bleibt der Wert klein
        var steil = Math.Max(-MathF.Sin(hoehe), MathF.Sin(FuesseAb * MathF.PI / 180));
        return _starr ? 0 : Math.Max(0, _vorn + (_kolben / steil)) * Sanft(((-hoehe * 180 / MathF.PI) - FuesseAb) / (FuesseGanz - FuesseAb));
    }

    /// <summary>
    /// Beim Zielen nach oben hebt sich der linke Arm, und das Schultergelenk rechts bleibt tiefer als ein Punkt, der starr mit dem Ruecken zuruecklehnt: der
    /// Kolben der Schrotflinte rutschte sonst bis 10 cm aus der Schultertasche nach oben, und der linke Ellenbogen kam ueber die Schulter (ARK-148).
    /// Liegt der Kolben geradeaus dicht an der Schulter, braucht er steil nach oben etwas mehr Platz nach vorn, sonst geht er in Brust und Kopf.
    /// Ergebnis: 0 geradeaus und nach unten, 1 senkrecht nach oben.
    /// </summary>
    private float Hinauf(float hoehe) => _starr || hoehe <= 0 ? 0 : MathF.Pow(MathF.Sin(Math.Min(hoehe, MathF.PI / 2)), _spaet);

    /// <summary>So spaet setzen das Sinken und das Vorruecken ein, wenn die Figur nichts anderes braucht (<see cref="Waffenhaltung.Spaet"/>).</summary>
    public const float HinaufSpaet = 1.4f;

    private const float FuesseAb = 50, FuesseGanz = 80;

    /// <summary>
    /// So weit (Meter) nimmt die Figur die Waffe zurueck, wenn sie nach unten zielt: Haende und Kolben kommen hoeher, vor die Brust. Ohne das reichte der
    /// linke Arm nicht bis zum Vorderschaft (die Hand rutschte bis zu 15 cm nach hinten und steckte in der Waffe) und ging durch den Bauch (ARK-143).
    /// Der Lauf bleibt dabei auf seiner Linie.
    /// </summary>
    private float Zurueck(float hoehe) => _starr ? 0 : _zurueck * Math.Clamp(-hoehe * 180 / MathF.PI / ZurueckGanz, 0, 1);

    /// <summary>
    /// Ab so viel Grad nach unten hat sie die Waffe ganz zurueckgenommen, und so viel (Meter), wenn ihre Haltung nichts anderes sagt. Weniger, und der rechte Arm reicht nicht bis an die
    /// Pistole; mehr, und beide Handgelenke knicken.
    /// </summary>
    public const float ZurueckGanz = 50, ZurueckHoechstens = 0.08f;

    /// <summary>Oberes Gelenk des Rueckens: jedes der drei Gelenke dreht um ein Drittel weiter.</summary>
    public (float X, float Y) Ruecken(float hoehe)
    {
        var lehnen = Lehnen(hoehe);
        var (ax, ay) = Gedreht(_erstes, lehnen / 3);
        var (bx, by) = Gedreht(_zweites, lehnen * 2 / 3);
        return (_unten.X + ax + bx, _unten.Y + ay + by);
    }

    private static (float X, float Y) Gedreht((float X, float Y) p, float zurueck)
    {
        var (s, c) = MathF.SinCos(zurueck);
        return ((p.X * c) - (p.Y * s), (p.X * s) + (p.Y * c));
    }

    private static float Sanft(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - (2 * t));
    }
}
