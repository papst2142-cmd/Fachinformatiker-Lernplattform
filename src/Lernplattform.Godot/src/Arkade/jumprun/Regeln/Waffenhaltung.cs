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
        (2, false, true) => new(0.022f, 1.428f, 0.173f, 0.201f, 0.216f, 0.36f, 0.231f, (1.49f, 1.259f), (0.578f, 0.371f), 0.01f, 0.011f, 0.057f, 2.872f, (-9.473f, -8.146f, 13.19f), 0.743f, 0.545f, 0.254f),
        (2, false, false) => new(-0.003f, 1.456f, 0.166f, 0.203f, 0.208f, 0.365f, 0.176f, (1.776f, 1.66f), (1.286f, 0.992f), 0.042f, -0.01f, 0.08f, 3.989f, (-16.666f, -7.773f, 21.29f), 0.75f, 0.471f, 0.407f),
        (2, true, true) => new(0.081f, 1.247f, 0.121f, 0.122f, 0.164f, 0.348f, 0.313f, (1.659f, 0.584f), (0.837f, 1.067f), 0.041f, 0.069f, 0.066f, 1.934f, (-16.398f, -15, 2.691f), 0.479f, 0.6f, 0.166f),
        (2, true, false) => new(0.076f, 1.244f, 0.099f, 0.124f, 0.161f, 0.392f, 0.303f, (1.8f, 1.089f), (0.539f, 0.803f), 0.039f, 0.088f, 0.077f, 1.858f, (2.965f, 4.439f, 19.694f), 0.616f, 0.556f, 0.238f),
        (1, false, true) => new(-0.022f, 1.609f, 0.214f, 0.196f, 0.247f, 0.439f, 0.293f, (1.248f, 0.74f), (-1.152f, 2.115f), 0.084f, 0.045f, 0.234f, 2.147f, (-11.146f, -14.654f, 14.814f), 0.731f, 0, 0.028f),
        (1, false, false) => new(-0.033f, 1.595f, 0.14f, 0.212f, 0.23f, 0.379f, 0.173f, (1.191f, 0.534f), (0.557f, 0.637f), 0.099f, -0.02f, 0.26f, 2.501f, (3.44f, -3.322f, 21.584f), 0.75f, 0.033f, 0.098f),
        (1, true, true) => new(0.013f, 1.431f, 0.155f, 0.147f, 0.2f, 0.275f, 0.397f, (1.672f, 1.752f), (0.668f, 3.286f), 0.097f, 0.012f, 0.234f, 2.055f, (-0.488f, -15, -12.515f), 0.826f, 0.537f, 0.388f),
        (1, true, false) => new(0.005f, 1.388f, 0.106f, 0.167f, 0.182f, 0.279f, 0.199f, (1.631f, 1.129f), (-0.151f, 3.143f), 0.139f, 0.057f, 0.211f, 2.885f, (9.985f, 8.862f, 9.655f), 0.691f, 0.224f, 0.299f),
        (_, false, true) => new(0.183f, 1.435f, 0.102f, 0.089f, 0.095f, 0.436f, 0.176f, (0.124f, 1.019f), (1.125f, 2.445f), 0.017f, -0.017f, 0, 2.821f, (7.423f, 8, -4.631f), 0.198f, 0.212f, -0.1f),
        (_, false, false) => new(0.166f, 1.49f, 0.074f, 0.102f, 0.118f, 0.435f, 0.221f, (0.14f, 0.622f), (0.077f, 0.562f), 0.027f, -0.017f, 0.034f, 3.615f, (10, 8, 7.501f), 0.072f, 0.077f, -0.1f),
        (_, true, true) => new(0.118f, 1.274f, 0.106f, 0.044f, 0.056f, 0.389f, 0.163f, (-0.059f, 1.186f), (1.355f, 1.157f), 0.024f, 0.006f, 0.019f, 1.312f, (8.795f, 5.208f, -2.57f), 0, 0.562f, 0.011f),
        (_, true, false) => new(0.117f, 1.328f, 0.04f, 0.097f, 0.083f, 0.337f, 0.12f, (0.125f, 1.24f), (0.302f, 3.385f), 0.044f, -0.02f, 0.031f, 2.665f, (7.342f, 8, -2.138f), 0, 0.101f, -0.053f),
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
