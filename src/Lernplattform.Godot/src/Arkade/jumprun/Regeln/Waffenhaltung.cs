namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisung ARK-145 (Nico 30.12.2026): so haelt ein Mensch eine Waffe. Lange Waffen liegen mit dem Schaft in der Schultertasche, der rechte Ellenbogen haengt
/// nach unten, der linke unter dem Vorderschaft; die Pistole halten beide Arme fast gestreckt vor dem Koerper (ARK-146a). Bis dahin lag die Waffe wegen
/// des Helms 30 cm neben der Koerpermitte und damit neben der Schulter; der Arm kreuzte ihr hinteres Ende und musste seitlich hoch ausweichen.
/// Mann und Frau sind verschieden groß, und der Helm braucht Platz: darum je Koerper eigene Maße (gemessen an den Figuren). Maße in Metern, Winkel in Bogenmaß.
/// </summary>
/// <param name="Vorn">Drehpunkt geradeaus so weit vor der Koerpermitte.</param>
/// <param name="Anschlag">Drehpunkt geradeaus so hoch ueber den Fuessen: in Hoehe der Schulter, bei der Pistole etwas hoeher.</param>
/// <param name="Seite">So weit neben der Koerpermitte (zur rechten Hand hin) liegt die Waffe geradeaus.</param>
/// <param name="SeiteHoch">Dasselbe beim Zielen nach oben.</param>
/// <param name="SeiteTief">Dasselbe beim Zielen nach unten.</param>
/// <param name="SeiteSteil">Dasselbe senkrecht nach unten: die Waffe haengt neben dem Koerper.</param>
/// <param name="GedrehtTief">So weit wendet sich der Oberkoerper der Waffe beim Zielen nach unten zu.</param>
/// <param name="Rechts">Rechter Ellenbogen: so weit nach außen und nach vorn, waehrend er einen Meter nach unten zeigt (nur die Richtung zaehlt).</param>
/// <param name="Links">Linker Ellenbogen ebenso.</param>
/// <param name="SinktHoch">So weit sinkt der Drehpunkt beim Zielen senkrecht nach oben, damit der Kolben in der Schultertasche bleibt.</param>
/// <param name="ZurueckTief">So weit nimmt sie die Waffe beim Zielen nach unten zurueck. Liegt der Kolben schon geradeaus ganz an der Schulter, ginge er sonst in die Brust.</param>
/// <param name="VorHoch">So weit rueckt die Waffe beim Zielen senkrecht nach oben nach vorn, damit der Kolben nicht in Brust und Kopf geht.</param>
/// <param name="Kopf">Der Kopf kommt an die Waffe (Grad, ARK-150): so weit beugt sich der Hals nach vorn, so weit nickt der Kopf (nach unten positiv) und so weit neigt er sich geradeaus zu ihr hin.</param>
/// <param name="SchulterVor">So weit (Bogenmaß) geht die linke Schulter mit der Hand mit nach vorn, auch wenn der Arm so schon reicht.</param>
/// <param name="SchulterRechts">Dasselbe rechts. An den Schaft gehoert eine Schulter, die nicht hochgezogen ist: sie geht der Hand am Griff sonst bis neben das Kinn nach.</param>
/// <param name="Seitlich">So weit (Bogenmaß) steht geradeaus die linke Schulter vor: dann reicht der linke Arm gebeugt an den Vorderschaft, ohne vor dem Gesicht zu liegen.</param>
/// <param name="Spaet">Je groeßer, desto spaeter setzen SinktHoch und VorHoch ein: bei 45 Grad soll der Kolben noch in der Schultertasche liegen.</param>
public readonly record struct Waffenhaltung(float Vorn, float Anschlag, float Seite, float SeiteHoch, float SeiteTief, float SeiteSteil, float GedrehtTief, (float Aussen, float Vorn) Rechts, (float Aussen, float Vorn) Links, float SinktHoch = 0, float ZurueckTief = Zielhaltung.ZurueckHoechstens, float VorHoch = 0, float Spaet = Zielhaltung.HinaufSpaet, (float Hals, float Nicken, float Neigen) Kopf = default, float SchulterVor = 0.55f, float SchulterRechts = 0.55f, float Seitlich = 0.17f)
{
    /// <summary>Haltung dieser Figur fuer die Waffe mit dieser Nummer (0 Pistole, 1 Schrotflinte, 2 Maschinengewehr; wie in <c>werte.json</c> und <c>haende.json</c>).</summary>
    public static Waffenhaltung Fuer(bool frau, bool anzug, int waffe) => (waffe, frau, anzug) switch
    {
        (2, false, true) => new(0.016f, 1.425f, 0.179f, 0.199f, 0.206f, 0.349f, 0.239f, (1.439f, 1.215f), (0.534f, 0.353f), 0.011f, 0.011f, 0.059f, 2.918f, (-8.58f, -7.997f, 14.003f), 0.75f, 0.561f, 0.269f),
        (2, false, false) => new(-0.001f, 1.438f, 0.171f, 0.201f, 0.209f, 0.363f, 0.162f, (1.8f, 1.722f), (1.337f, 1.082f), 0.045f, -0.014f, 0.079f, 3.946f, (-17.515f, -7.476f, 20.68f), 0.741f, 0.491f, 0.405f),
        (2, true, true) => new(0.077f, 1.248f, 0.124f, 0.129f, 0.164f, 0.339f, 0.303f, (1.687f, 0.587f), (0.854f, 1.05f), 0.037f, 0.065f, 0.062f, 1.901f, (-15.479f, -14.579f, 1.787f), 0.453f, 0.59f, 0.178f),
        (2, true, false) => new(0.08f, 1.243f, 0.087f, 0.114f, 0.152f, 0.402f, 0.3f, (1.8f, 1.157f), (0.579f, 0.767f), 0.043f, 0.089f, 0.076f, 1.87f, (3.837f, 4.56f, 19.228f), 0.622f, 0.68f, 0.203f),
        (1, false, true) => new(-0.022f, 1.609f, 0.214f, 0.196f, 0.247f, 0.439f, 0.293f, (1.248f, 0.74f), (-1.152f, 2.115f), 0.084f, 0.045f, 0.234f, 2.147f, (-11.146f, -14.654f, 14.814f), 0.731f, 0, 0.028f),
        (1, false, false) => new(-0.032f, 1.599f, 0.168f, 0.202f, 0.228f, 0.354f, 0.234f, (1.116f, 0.323f), (1.098f, 0.146f), 0.09f, -0.02f, 0.26f, 2.288f, (5, -8.245f, 22), 0.8f, 0.137f, 0.116f),
        (1, true, true) => new(0.009f, 1.434f, 0.152f, 0.154f, 0.21f, 0.274f, 0.436f, (1.601f, 1.61f), (0.775f, 3.098f), 0.108f, -0.002f, 0.238f, 2.027f, (-2.3f, -14.738f, -12.912f), 0.906f, 0.467f, 0.404f),
        (1, true, false) => new(-0, 1.387f, 0.102f, 0.167f, 0.186f, 0.275f, 0.207f, (1.613f, 1.161f), (-0.165f, 3.092f), 0.14f, 0.056f, 0.211f, 2.916f, (10.573f, 9.029f, 9.792f), 0.672f, 0.237f, 0.307f),
        (_, false, true) => new(0.199f, 1.49f, 0.092f, 0.093f, 0.104f, 0.436f, 0.188f, (0.35f, 0.983f), (0.493f, 2.386f), 0.011f, -0.02f, 0.007f, 2.69f, (6.943f, -9.604f, -8), 0.35f, 0.259f, -0.249f),
        (_, false, false) => new(0.176f, 1.528f, 0.052f, 0.086f, 0.124f, 0.453f, 0.217f, (0.006f, 0.468f), (-0.144f, 0.548f), 0.033f, -0.011f, 0.014f, 3.903f, (9.508f, -3.072f, 8), 0.333f, 0.071f, -0.35f),
        (_, true, true) => new(0.108f, 1.321f, 0.104f, 0.051f, 0.052f, 0.385f, 0.16f, (0.012f, 1.368f), (0.692f, 1.081f), 0.035f, 0.009f, 0.04f, 1.397f, (10, -6.875f, -3.139f), 0.008f, 0.517f, -0.039f),
        (_, true, false) => new(0.126f, 1.344f, 0.045f, 0.093f, 0.106f, 0.337f, 0.123f, (0.147f, 1.175f), (-0.997f, 3.378f), 0.044f, -0.019f, 0.037f, 2.898f, (10, -4.849f, 1.706f), 0.273f, 0.097f, -0.239f),
    };

    /// <summary>Ganz zugewandt ist die Figur der Waffe ab so viel Grad nach unten; ab <see cref="SteilAb"/> Grad rueckt die Waffe neben den Koerper.</summary>
    private const float UntenGanz = 80, SteilAb = 55, SteilWeit = 35;

    /// <summary>So weit wendet sich der Oberkoerper senkrecht nach unten zu.</summary>
    private const float GedrehtSteil = 0.5f;

    /// <summary>Wie weit (0 bis 1) die Figur nach unten zielt; bei 1 wendet sie sich der Waffe ganz zu.</summary>
    public static float Unten(float hoehe) => MathF.Pow(Math.Clamp(-hoehe * 180 / MathF.PI / UntenGanz, 0, 1), 0.8f);

    /// <summary>So weit neben der Koerpermitte liegt die Waffe in dieser Hoehe der Zielrichtung (0 = geradeaus, nach oben positiv, vom Koerper aus).</summary>
    public float Neben(float hoehe)
    {
        var oben = Zwischen(Seite, SeiteHoch, Math.Clamp(MathF.Sin(hoehe) / 0.9f, 0, 1));
        return Zwischen(oben, Zwischen(SeiteTief, SeiteSteil, Steil(hoehe)), Math.Min(1, 2 * Unten(hoehe)));
    }

    /// <summary>So weit wendet sich der Oberkoerper beim Zielen nach unten hoechstens zu.</summary>
    public float Gedreht(float hoehe) => Zwischen(GedrehtTief, GedrehtSteil, Steil(hoehe));

    private static float Steil(float hoehe) => Math.Clamp(((-hoehe * 180 / MathF.PI) - SteilAb) / SteilWeit, 0, 1);

    private static float Zwischen(float a, float b, float t) => a + ((b - a) * t);
}
