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
/// <param name="Spaet">Je groeßer, desto spaeter setzen SinktHoch und VorHoch ein: bei 45 Grad soll der Kolben noch in der Schultertasche liegen.</param>
public readonly record struct Waffenhaltung(float Vorn, float Anschlag, float Seite, float SeiteHoch, float SeiteTief, float SeiteSteil, float GedrehtTief, (float Aussen, float Vorn) Rechts, (float Aussen, float Vorn) Links, float SinktHoch = 0, float ZurueckTief = Zielhaltung.ZurueckHoechstens, float VorHoch = 0, float Spaet = Zielhaltung.HinaufSpaet)
{
    /// <summary>Haltung dieser Figur fuer die Waffe mit dieser Nummer (0 Pistole, 1 Schrotflinte, 2 Maschinengewehr; wie in <c>werte.json</c> und <c>haende.json</c>).</summary>
    public static Waffenhaltung Fuer(bool frau, bool anzug, int waffe) => (waffe, frau, anzug) switch
    {
        (2, false, true) => new(0.064f, 1.39f, 0.212f, 0.225f, 0.257f, 0.32f, 0.319f, (1.103f, 0.534f), (0.6f, 0.3f)),
        (2, false, false) => new(0.062f, 1.384f, 0.218f, 0.245f, 0.256f, 0.331f, 0.35f, (0.725f, 0.315f), (0.6f, 0.3f)),
        (2, true, true) => new(0.112f, 1.195f, 0.151f, 0.122f, 0.163f, 0.355f, 0.366f, (0.9f, 0.6f), (0.6f, 0.3f)),
        (2, true, false) => new(0.09f, 1.184f, 0.11f, 0.127f, 0.19f, 0.357f, 0.362f, (1.26f, 0.25f), (0.6f, 0.3f)),
        (1, false, true) => new(0.014f, 1.464f, 0.171f, 0.232f, 0.281f, 0.435f, 0.441f, (1.009f, 1.204f), (-0.278f, 3.395f), 0.05f, 0.085f, 0.055f),
        (1, false, false) => new(0.018f, 1.438f, 0.211f, 0.247f, 0.275f, 0.4f, 0.313f, (0.485f, 0.664f), (-0.041f, 2.266f), 0.044f, 0.087f, 0.1f),
        (1, true, true) => new(0.033f, 1.379f, 0.098f, 0.172f, 0.18f, 0.315f, 0.306f, (0.802f, 1.151f), (-0.031f, 3.152f), 0.075f, -0.01f, 0.186f),
        (1, true, false) => new(0.037f, 1.322f, 0.155f, 0.165f, 0.199f, 0.225f, 0.446f, (1.28f, 1.389f), (-0.183f, 1.512f), 0.08f, 0.035f, 0.14f, 4),
        (_, false, true) => new(0.037f, 1.467f, 0.129f, 0.118f, 0.342f, 0.4f, 0.378f, (0.598f, 0.382f), (1.165f, 0.442f)),
        (_, false, false) => new(0.11f, 1.425f, 0.123f, 0.106f, 0.33f, 0.34f, 0.34f, (0.4f, -0.184f), (0.817f, 0.6f)),
        (_, true, true) => new(-0.017f, 1.288f, 0.038f, 0.141f, 0.233f, 0.411f, 0.449f, (0.27f, 0.418f), (0.661f, 0.224f)),
        (_, true, false) => new(0.028f, 1.302f, 0.007f, 0.235f, 0.276f, 0.385f, 0.26f, (0.191f, 0.175f), (0.539f, 0.304f)),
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
