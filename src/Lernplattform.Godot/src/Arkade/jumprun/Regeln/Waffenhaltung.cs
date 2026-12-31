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
        (2, false, true) => new(0.027f, 1.425f, 0.17f, 0.198f, 0.212f, 0.358f, 0.232f, (1.389f, 1.367f), (0.525f, 0.369f), 0.01f, 0.015f, 0.056f, 2.557f, (-9.476f, -7.805f, 12.229f), 0.75f, 0.546f, 0.245f),
        (2, false, false) => new(-0.003f, 1.444f, 0.156f, 0.201f, 0.212f, 0.401f, 0.123f, (1.587f, 1.455f), (1.276f, 1.079f), 0.042f, -0.02f, 0.069f, 4, (-17.082f, -7.255f, 20.253f), 0.75f, 0.452f, 0.445f),
        (2, true, true) => new(0.076f, 1.232f, 0.112f, 0.128f, 0.174f, 0.34f, 0.385f, (1.566f, 0.624f), (0.745f, 1.157f), 0.025f, 0.082f, 0.05f, 2.364f, (-11.336f, -15, 5.024f), 0.418f, 0.6f, 0.205f),
        (2, true, false) => new(0.079f, 1.264f, 0.086f, 0.116f, 0.157f, 0.386f, 0.313f, (1.493f, 1.062f), (0.396f, 0.781f), 0.043f, 0.069f, 0.085f, 1.866f, (2.785f, 1.803f, 19.184f), 0.641f, 0.6f, 0.168f),
        (1, false, true) => new(-0.022f, 1.609f, 0.214f, 0.196f, 0.247f, 0.439f, 0.293f, (1.248f, 0.74f), (-1.152f, 2.115f), 0.084f, 0.045f, 0.234f, 2.147f, (-11.146f, -14.654f, 14.814f), 0.731f, 0, 0.028f),
        (1, false, false) => new(-0.031f, 1.602f, 0.16f, 0.198f, 0.226f, 0.387f, 0.149f, (1.19f, 0.494f), (1.018f, 0.461f), 0.088f, -0.009f, 0.26f, 2.746f, (6.652f, -2.369f, 20.229f), 0.75f, 0.102f, 0.147f),
        (1, true, true) => new(0.01f, 1.434f, 0.144f, 0.157f, 0.23f, 0.27f, 0.41f, (1.627f, 1.8f), (0.477f, 3.393f), 0.077f, 0.007f, 0.236f, 2.154f, (-8.059f, -13.663f, -15.575f), 0.95f, 0.42f, 0.398f),
        (1, true, false) => new(0.005f, 1.391f, 0.103f, 0.166f, 0.196f, 0.284f, 0.207f, (1.8f, 0.997f), (-0.014f, 3.351f), 0.145f, 0.053f, 0.198f, 3.212f, (14.736f, 12.25f, 12.436f), 0.913f, 0.212f, 0.273f),
        (_, false, true) => new(0.179f, 1.458f, 0.088f, 0.064f, 0.09f, 0.46f, 0.182f, (-0.2f, 1.074f), (1.256f, 2.156f), 0.024f, -0.02f, 0, 2.193f, (10, 5.805f, -3.264f), 0.078f, 0.384f, -0.1f),
        (_, false, false) => new(0.154f, 1.511f, 0.068f, 0.113f, 0.127f, 0.434f, 0.231f, (0.225f, 0.441f), (0, 0.622f), 0.015f, -0.02f, 0.057f, 4, (10, 8, 7.344f), 0, 0.181f, -0.1f),
        (_, true, true) => new(0.135f, 1.289f, 0.11f, 0.052f, 0.064f, 0.411f, 0.177f, (-0.2f, 1.027f), (1.376f, 1.006f), 0.019f, -0.004f, 0.022f, 2.295f, (5.819f, 5.825f, -5.327f), 0.007f, 0.6f, -0.047f),
        (_, true, false) => new(0.111f, 1.337f, 0.03f, 0.093f, 0.072f, 0.333f, 0.124f, (0.117f, 1.155f), (0.412f, 3.013f), 0.03f, -0.02f, 0.05f, 2.815f, (10, 8, -1.724f), 0, 0.078f, -0.1f),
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
