using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 1.22.0 (V2 „Zug sichtbar“, Nico 4b, Weisung P12-465 „genau in die Scheibe“): Licht am Zug nachts. Es leuchten mit der
/// Leuchtmarke wie Glas an Haeusern, Laternen und Bus (<see cref="Nachtlicht.Marke"/>, keine neue Grenze) nur:
/// <list type="bullet">
/// <item>die Scheiben der Fahrgastraeume (<see cref="IstScheibe"/>): Dreiecke, deren drei Ecken die Farbe des Glases haben (das
/// Paket malt das Glas hellblau, den Rahmen lavendel); so leuchtet die ganze Scheibe und kein Bildpunkt des Rahmens,</item>
/// <item>das Tuerfenster des mittleren Wagens ganz (<see cref="IstTuerfenster"/>: die flache dunkle Flaeche in der Tueroeffnung),</item>
/// <item>die zwei Scheinwerfer vorn am ersten Wagen (Lampenfarbe des Pakets, <see cref="FestVerkehr.IstLichtFarbe"/>).</item>
/// </list>
/// Die Frontscheibe des Fuehrerstands und das Dach bleiben dunkel. Tags sieht der Zug aus wie ohne Licht (der Shader zieht die
/// Marke ab).
/// </summary>
public static class Zuglicht
{
    /// <summary>
    /// Licht am Zug an (Weisung P12-465: erst nach Nicos Bild-OK des neuen Nahbilds; bis dahin zeigt nur das lokale Foto-Werkzeug
    /// das Licht).
    /// </summary>
    public static readonly bool An = false;

    /// <summary>
    /// Scheinwerfer als kleine leuchtende Kaesten vor den Lampen (Fassung B der Zwischenmeldung P12-295, aus der Spielkamera
    /// besser zu sehen); sonst leuchten nur die Lampen des Modells (Fassung A).
    /// </summary>
    public static readonly bool MitKaesten = false;

    /// <summary>Kasten eines Scheinwerfers im Raum des Kopfwagens (links und rechts gespiegelt), vor der Lampe (z 1,05).</summary>
    public static readonly (float X1, float X2, float Y1, float Y2, float Z1, float Z2) Kasten = (0.33f, 0.52f, 0.61f, 0.79f, 1.04f, 1.14f);

    /// <summary>Fassung B: die zwei Kaesten der Scheinwerfer in Lampenfarbe, leuchtend (im Raum des Kopfwagens).</summary>
    public static void Kaesten(Netz netz)
    {
        var farbe = new Vector3(255, 187, 79) / 255f;
        foreach (var seite in new[] { 1f, -1f })
        {
            var (x1, x2) = seite > 0 ? (Kasten.X1, Kasten.X2) : (-Kasten.X2, -Kasten.X1);
            var von = netz.AnzahlEcken;
            netz.Hinzu(new Teil(TeilArt.Quader, x1, Kasten.Y1, Kasten.Z1, x2, Kasten.Y2, Kasten.Z2, farbe));
            netz.Leuchten(von, netz.AnzahlEcken);
        }
    }

    /// <summary>Name des Wagens mit Fuehrerstand und Scheinwerfern.</summary>
    public const string Kopf = "train-electric-city-a";

    /// <summary>Name des mittleren Wagens (mit Tuer).</summary>
    public const string Mitte = "train-electric-city-b";

    /// <summary>Ist Dreieck <paramref name="d"/> eine Scheibe eines Fahrgastraums (Seitenwand, alle Ecken in Glasfarbe)?</summary>
    public static bool IstScheibe(GrafikModell m, int d)
    {
        var n = Normale(m, d);
        if (MathF.Abs(n.X) < 0.9f)
        {
            return false;   // nur Seitenwaende (die Frontscheibe des Fuehrerstands bleibt dunkel)
        }
        for (var k = 0; k < 3; k++)
        {
            var c = m.EckFarbe(d, k) * 255f;
            if (!IstGlasFarbe(c.X, c.Y, c.Z))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Glasfarbe des Pakets (hellblau: deutlich mehr Blau und Gruen als Rot); der lavendelfarbene Rahmen ist es nicht.</summary>
    public static bool IstGlasFarbe(float r, float g, float b) => b >= 220f && b - r >= 60f && g - r >= 20f;

    /// <summary>
    /// Ist Dreieck <paramref name="d"/> das Tuerfenster des mittleren Wagens: flache Flaeche der Seitenwand in der Tueroeffnung
    /// (eingerueckt, |x| 0,51 im Raum des Modells, mittig bis |z| 0,16, Hoehe 0,5 bis 1,12)?
    /// </summary>
    public static bool IstTuerfenster(GrafikModell m, int d)
    {
        if (m.Name != Mitte || MathF.Abs(Normale(m, d).X) < 0.9f)
        {
            return false;
        }
        var e = m.Ecken;
        for (var k = 0; k < 3; k++)
        {
            var i = (d * 9) + (k * 3);
            if (MathF.Abs(MathF.Abs(e[i]) - 0.51f) > 0.005f || MathF.Abs(e[i + 2]) > 0.16f || e[i + 1] < 0.5f || e[i + 1] > 1.12f)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Ist Dreieck <paramref name="d"/> ein Scheinwerfer (Lampenfarbe am Kopfwagen)?</summary>
    public static bool IstScheinwerfer(GrafikModell m, int d) =>
        m.Name == Kopf && FestVerkehr.IstLichtFarbe(m.Farben[d * 3], m.Farben[(d * 3) + 1], m.Farben[(d * 3) + 2]);

    /// <summary>Leuchtet Dreieck <paramref name="d"/> nachts?</summary>
    public static bool Leuchtet(GrafikModell m, int d) => IstScheibe(m, d) || IstTuerfenster(m, d) || IstScheinwerfer(m, d);

    /// <summary>Die Faerbung <paramref name="f"/> (null = Grundfarbe) mit der Leuchtmarke auf allen Ecken der leuchtenden Dreiecke.</summary>
    public static Modellfaerbung Faerbung(GrafikModell m, Modellfaerbung? f)
    {
        var licht = new bool[m.Dreiecke];
        for (var d = 0; d < m.Dreiecke; d++)
        {
            licht[d] = Leuchtet(m, d);
        }
        return (d, grund, oben, hoehe) =>
        {
            var g = f is null ? grund : f(d, grund, oben, hoehe);
            return licht[d] ? g + new Vector3(Nachtlicht.Marke) : g;
        };
    }

    private static Vector3 Normale(GrafikModell m, int d)
    {
        var e = m.Ecken;
        var i = d * 9;
        var a = new Vector3(e[i], e[i + 1], e[i + 2]);
        var n = Vector3.Cross(new Vector3(e[i + 3], e[i + 4], e[i + 5]) - a, new Vector3(e[i + 6], e[i + 7], e[i + 8]) - a);
        return n.LengthSquared() < 1e-20f ? Vector3.Zero : Vector3.Normalize(n);
    }
}
