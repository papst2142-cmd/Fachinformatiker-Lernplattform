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
        (2, false, true) => new(0.028f, 1.423f, 0.176f, 0.206f, 0.19f, 0.357f, 0.202f, (1.275f, 1.45f), (0.461f, 0.415f), 0.012f, 0.022f, 0.058f, 2.357f, (-12.27f, -9.852f, 14.026f), 0.7f, 0.525f, 0.262f),
        (2, false, false) => new(-0, 1.457f, 0.189f, 0.184f, 0.191f, 0.41f, 0.112f, (1.496f, 1.636f), (1.09f, 0.935f), 0.026f, -0.02f, 0.064f, 4, (-20, -4.614f, 22), 0.75f, 0.402f, 0.405f),
        (2, true, true) => new(0.08f, 1.243f, 0.113f, 0.131f, 0.153f, 0.341f, 0.428f, (1.258f, 0.593f), (0.539f, 0.855f), 0.029f, 0.08f, 0.055f, 2.219f, (-10.893f, -15, 2.734f), 0.508f, 0.578f, 0.198f),
        (2, true, false) => new(0.057f, 1.27f, 0.103f, 0.128f, 0.157f, 0.399f, 0.316f, (1.45f, 1.033f), (0.407f, 0.824f), 0.041f, 0.07f, 0.079f, 2.203f, (0.738f, -2.186f, 18.166f), 0.696f, 0.6f, 0.145f),
        (1, false, true) => new(-0.03f, 1.596f, 0.201f, 0.197f, 0.242f, 0.443f, 0.336f, (1.121f, 0.648f), (-1.2f, 2.153f), 0.094f, 0.047f, 0.222f, 2.192f, (-11.181f, -15, 13.817f), 0.7f, 0, 0.018f),
        (1, false, false) => new(-0.006f, 1.598f, 0.146f, 0.18f, 0.197f, 0.372f, 0.188f, (1.278f, 0.382f), (0.947f, 0.238f), 0.087f, 0.005f, 0.26f, 1.944f, (-0.275f, 0.431f, 21.654f), 0.735f, 0.07f, 0.073f),
        (1, true, true) => new(0.016f, 1.431f, 0.15f, 0.154f, 0.21f, 0.307f, 0.407f, (1.476f, 1.8f), (0.418f, 3.4f), 0.112f, 0.051f, 0.229f, 2.376f, (-9.004f, -15, -10.105f), 0.95f, 0.514f, 0.376f),
        (1, true, false) => new(-0.008f, 1.393f, 0.106f, 0.169f, 0.191f, 0.298f, 0.242f, (1.8f, 1.144f), (-0.386f, 3.4f), 0.143f, 0.059f, 0.212f, 2.531f, (13.401f, 7.847f, 7.886f), 0.871f, 0.175f, 0.292f),
        (_, false, true) => new(0.234f, 1.456f, 0.103f, 0.061f, 0.055f, 0.39f, 0.194f, (-0.2f, 1.345f), (1.45f, 2.03f), 0.013f, -0.015f, 0.02f, 2.019f, (9.118f, 6.4f, -6.689f), 0.048f, 0.572f, -0.1f),
        (_, false, false) => new(0.219f, 1.507f, 0.091f, 0.1f, 0.11f, 0.454f, 0.272f, (0.124f, 0.381f), (-0.051f, 0.517f), 0.007f, -0.02f, 0.063f, 4, (10, 8, 8), 0, 0.129f, -0.1f),
        (_, true, true) => new(0.14f, 1.319f, 0.067f, 0.04f, 0.114f, 0.416f, 0.199f, (-0.193f, 1.219f), (1.438f, 1.289f), 0.004f, -0.02f, 0.055f, 1.861f, (9.848f, 1.959f, -7.051f), 0, 0.502f, -0.049f),
        (_, true, false) => new(0.186f, 1.353f, 0.033f, 0.109f, 0.088f, 0.334f, 0.134f, (0.472f, 1.16f), (-0.106f, 3.054f), 0.045f, -0.003f, 0.048f, 3.297f, (8.017f, 7.189f, -4.625f), 0.084f, 0.202f, -0.074f),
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
