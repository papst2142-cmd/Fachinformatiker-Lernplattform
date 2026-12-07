namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// B-08 Punkt 1 (B3, Lenovo TB311FU Mali-G52): Teil eines Netzes fuer den Pixel-Shader. Bis A 1.53.x lief jedes Netz mit EINEM
/// Pixel-Shader, der den Code aller Materialien traegt (Baeume, Wasser, Wiese, Fenster); eine Mobil-Grafikkarte plant Register und
/// Befehle fuer den laengsten Weg, auch wenn ein Haus nie einen Baum zeichnet. Jetzt gibt es je Teil ein eigenes Programm, das nur den
/// Code seiner Materialien enthaelt; welches ein Netz nimmt, steht nach seinen eigenen Farbmarken fest (<see cref="ShaderTeile.Fuer"/>).
/// </summary>
public enum ShaderTeil
{
    /// <summary>Alles (wie bisher).</summary>
    Voll = 0,

    /// <summary>Ohne Baum- und Fenster-Code (Boden, Strassen, Wasser, Wiese).</summary>
    Boden = 1,

    /// <summary>Ohne Baum- und Boden-Code (Haeuser: Waende, Daecher, Fenster).</summary>
    Haus = 2,

    /// <summary>Ohne Boden- und Fenster-Code (Tannen und Laubbaeume).</summary>
    Baum = 3,
}

/// <summary>
/// B-08 (B3): Wahl des Teilprogramms je Netz. Bildgleich nach Bauart: ein Teil laesst nur Code weg, dessen Bedingung fuer KEINEN
/// Bildpunkt des Netzes wahr werden kann. Dafuer zaehlt jede Materialmarke, die die Grafikkarte zwischen den Ecken eines Dreiecks
/// rechnen kann (die Farbe wird ueber das Dreieck gemischt: alle Marken zwischen kleinster und groesster Ecke, mit Rand), und jede
/// Marke, in die der Shader sie umsetzt (Wasser zu Eis, Wiese zu Fruehling/Schnee, Dach zu Schnee). Passt kein Teil, nimmt das Netz
/// das volle Programm.
/// </summary>
public static class ShaderTeile
{
    /// <summary>Zahl der Programme je Art (voll und drei Teile).</summary>
    public const int Zahl = 4;

    /// <summary>Marken der Fenster im Pixel-Shader (<c>mat == 41</c> Fenster b, <c>mat == 40</c> Glas).</summary>
    public const int Fenster = 41, Glas = 40;

    [Flags]
    public enum Merkmal
    {
        Keins = 0,
        Baum = 1,
        Boden = 2,
        Fenster = 4,
    }

    /// <summary>Die Schalter im Pixel-Shader (vor <c>#define JZ</c>), die den Code eines Teils weglassen.</summary>
    public static string Schalter(ShaderTeil teil) => teil switch
    {
        ShaderTeil.Boden => "#define OHNE_BAUM 1\n#define OHNE_FENSTER 1\n",
        ShaderTeil.Haus => "#define OHNE_BAUM 1\n#define OHNE_BODEN 1\n",
        ShaderTeil.Baum => "#define OHNE_BODEN 1\n#define OHNE_FENSTER 1\n",
        _ => "",
    };

    /// <summary>Welche Merkmale ein Teil weglaesst.</summary>
    public static Merkmal Ohne(ShaderTeil teil) => teil switch
    {
        ShaderTeil.Boden => Merkmal.Baum | Merkmal.Fenster,
        ShaderTeil.Haus => Merkmal.Baum | Merkmal.Boden,
        ShaderTeil.Baum => Merkmal.Boden | Merkmal.Fenster,
        _ => Merkmal.Keins,
    };

    /// <summary>Der kleinste Teil, der keinen gebrauchten Code weglaesst (Haus vor Boden vor Baum), sonst voll.</summary>
    public static ShaderTeil AusMerkmalen(Merkmal m)
    {
        foreach (var t in (ReadOnlySpan<ShaderTeil>)[ShaderTeil.Haus, ShaderTeil.Boden, ShaderTeil.Baum])
        {
            if ((m & Ohne(t)) == 0)
            {
                return t;
            }
        }
        return ShaderTeil.Voll;
    }

    private static readonly Lazy<Merkmal[]> Tabelle = new(TabelleBauen);

    /// <summary>Hoechste Materialmarke mit eigenem Eintrag; alles darueber zaehlt wie "alles" (voll).</summary>
    private const int TabelleBis = 127;

    private static Merkmal[] TabelleBauen()
    {
        var wasser = Texturen.Wasser;
        var dachMarke = Texturen.Dach;
        var gras = Texturen.Schicht("acg_Grass004");
        var gehweg = Texturen.Schicht("acg_PavingStones081");
        var strasse = Texturen.Schicht("ph_clean_asphalt");
        var ziegel = Enumerable.Range(0, Texturen.Alle.Count).Where(i => Texturen.Alle[i].Art == "ziegel").ToList();
        bool IstDach(int x) => x == Texturen.Bitumen || x == dachMarke || (ziegel.Count > 0 && x >= ziegel.Min() && x <= ziegel.Max());
        bool IstBaum(int x) => (x >= Tannenersatz.Nadel && x <= Tannenersatz.Nadel + 3) || (x >= Laubersatz.Blatt && x <= Laubersatz.BlattFransen + 7);
        var t = new Merkmal[TabelleBis + 2];
        for (var mat = -1; mat <= TabelleBis; mat++)
        {
            var m = Merkmal.Keins;
            // vor der Umsetzung: Wasser-Block, Wiese-Block, Boden-Zusaetze nach "basis" (Herbst, Fruehling, Winter)
            if (mat == wasser || mat == gras || mat == gehweg || mat == strasse)
            {
                m |= Merkmal.Boden;
            }
            // nach der Umsetzung (alle Jahreszeiten): Baum- und Fenster-Bloecke pruefen die umgesetzte Marke
            var nach = new List<int> { mat };
            if (mat == wasser)
            {
                nach.AddRange([Texturen.Jahreszeitschichten.Eis, -1]);
            }
            if (mat == gras)
            {
                nach.AddRange([Texturen.Jahreszeitschichten.WieseFruehling, Texturen.Jahreszeitschichten.SchneeBoden]);
            }
            if (mat == dachMarke)
            {
                nach.Add(-1);
            }
            if (IstDach(mat))
            {
                nach.Add(Texturen.Jahreszeitschichten.SchneeDach);
            }
            foreach (var x in nach)
            {
                if (IstBaum(x))
                {
                    m |= Merkmal.Baum;
                }
                if (x is Fenster or Glas)
                {
                    m |= Merkmal.Fenster;
                }
            }
            t[mat + 1] = m;
        }
        return t;
    }

    /// <summary>Merkmale einer Materialmarke (wie im Pixel-Shader: -1 = keine Marke).</summary>
    public static Merkmal MerkmalVon(int mat) =>
        mat < -1 || mat > TabelleBis ? Merkmal.Baum | Merkmal.Boden | Merkmal.Fenster : Tabelle.Value[mat + 1];

    /// <summary>Marke wie im Pixel-Shader: <c>if (roh.g &gt; 15.5) { m = floor(roh.g / 16.0); mat = int(m) - 1; }</c>.</summary>
    public static int MarkeVon(float gruen) => gruen > 15.5f ? (int)MathF.Floor(gruen / 16f) - 1 : -1;

    /// <summary>
    /// Teil eines Netzes aus seinen Ecken (je <paramref name="schritt"/> Zahlen: Ort, Normale, Farbe) und Dreiecken. Jedes Dreieck
    /// zaehlt alle Marken zwischen seiner kleinsten und groessten Ecke (mit 0,01 Rand fuer die Rechengenauigkeit der Grafikkarte);
    /// eine zweite Marke auf Blau (Uferrand) ist Boden.
    /// </summary>
    public static ShaderTeil Fuer(ReadOnlySpan<float> ecken, ReadOnlySpan<uint> indizes, int schritt)
    {
        var m = Merkmal.Keins;
        const Merkmal alle = Merkmal.Baum | Merkmal.Boden | Merkmal.Fenster;
        for (var i = 0; i + 2 < indizes.Length && m != alle; i += 3)
        {
            m |= Dreieck(ecken, indizes[i], indizes[i + 1], indizes[i + 2], schritt);
        }
        return AusMerkmalen(m);
    }

    /// <summary>Merkmale eines Dreiecks (Farbmarken der drei Ecken, mit dem Bereich dazwischen).</summary>
    public static Merkmal Dreieck(ReadOnlySpan<float> ecken, uint i0, uint i1, uint i2, int schritt)
    {
        const Merkmal alle = Merkmal.Baum | Merkmal.Boden | Merkmal.Fenster;
        var m = Merkmal.Keins;
        var g0 = ecken[((int)i0 * schritt) + 7];
        var g1 = ecken[((int)i1 * schritt) + 7];
        var g2 = ecken[((int)i2 * schritt) + 7];
        var b0 = ecken[((int)i0 * schritt) + 8];
        var b1 = ecken[((int)i1 * schritt) + 8];
        var b2 = ecken[((int)i2 * schritt) + 8];
        if (float.IsNaN(g0) || float.IsNaN(g1) || float.IsNaN(g2))
        {
            return alle;
        }
        if (MathF.Max(b0, MathF.Max(b1, b2)) > 15.4f)
        {
            m |= Merkmal.Boden;
        }
        var von = MarkeVon(MathF.Min(g0, MathF.Min(g1, g2)) - 0.01f);
        var bis = MarkeVon(MathF.Max(g0, MathF.Max(g1, g2)) + 0.01f);
        for (var mat = von; mat <= bis && m != alle; mat++)
        {
            m |= MerkmalVon(mat);
        }
        return m;
    }

    /// <summary>
    /// B-08 (1a, Kacheln teilen): Gruppe 1 = Dreieck braucht nur den Baum-Teil (Merkmal genau Baum), sonst 0. Fuer
    /// <see cref="Netz.NachZellenOrdnen(float, Netz.Gruppenwahl?)"/> der Kachelnetze.
    /// </summary>
    public const string GegenprobeKacheln = "B08B3K";

    /// <summary>Gruppe je Dreieck (siehe oben).</summary>
    public static int BaumGruppe(ReadOnlySpan<float> ecken, uint a, uint b, uint c) =>
        Dreieck(ecken, a, b, c, Netz.Zahlen) == Merkmal.Baum ? 1 : 0;
}
