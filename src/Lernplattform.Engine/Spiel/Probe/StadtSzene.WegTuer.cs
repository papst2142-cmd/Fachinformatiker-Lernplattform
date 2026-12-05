using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 1.50.0 (Weisungen P12-592, P12-593, P12-594 Nico 4a, Sammelliste 499): Wege zu den Tueren schwebten. Ursache
/// (Meldung P12-364): der Weg lag als flache Platte auf <see cref="Hoehe.Weg"/> (0,046), fast auf der Oberkante des Sockels
/// (0,052), und das Stueck vor der Tuer reichte ins Haus und deckte den Sockelstreifen zu. Jetzt liegt der Weg an der Tuer auf
/// <see cref="Hoehe.WegTuer"/> (knapp ueber dem Boden, an der Unterkante des Sockels) und steigt gleichmaessig bis zum
/// Gehweg auf die alte Hoehe. Nur Darstellung: Stadt-Daten, Laufraster und Figur bleiben gleich.
/// </summary>
public sealed partial class StadtSzene
{
    /// <summary>Gegenprobe: Wege wie bis A 1.49.0 (flach auf <see cref="Hoehe.Weg"/>), nur Tests, je Ablauf.</summary>
    public static bool WegHochAltFuerTests { get => WegHochAlt.Value; set => WegHochAlt.Value = value; }
    private static readonly AsyncLocal<bool> WegHochAlt = new();

    /// <summary>
    /// So lang liegt der Weg ab dem Tuerpunkt flach am Boden (eine Wegbreite; im Entwurf P12-364 eine halbe, laengs gemessen):
    /// auch ein Weg, der gleich hinter der Tuer abbiegt, liegt vor der Tuer ganz am Boden.
    /// </summary>
    public const float WegFlach = WegBreite;

    /// <summary>Gegenprobe P12-639: Stueck vom Tuerpunkt zur Tuer wie bis A 1.50.0 (gerade, einfarbig), nur Tests, je Ablauf.</summary>
    public static bool WegZurTuerAltFuerTests { get => WegZurTuerAlt.Value; set => WegZurTuerAlt.Value = value; }
    private static readonly AsyncLocal<bool> WegZurTuerAlt = new();

    /// <summary>Wege an den Tueren wie vor A 1.51.0 (eigenes Stueck vom Tuerpunkt zur Tuer statt verlaengertem Weg)?</summary>
    private static bool WegAnschlussAlt => WegZurTuerAlt.Value || Tuerfeld.IstAlt || WegHochAlt.Value;

    /// <summary>
    /// Stueck vom Tuerpunkt (Ende des Wegs aus der Stadt-Datei) bis zur gezeichneten Tuer, wie bis A 1.50.0: ein gerades, einfarbiges
    /// Band. Seit A 1.51.0 (Weisungen P12-639, P12-640) fuehrt stattdessen der Weg selbst bis an die Tuer (<see cref="WegAnTuer"/>):
    /// ein eigenes Stueck laege auf gleicher Hoehe ueber dem Weg und flackerte (Abnahmesatz P12-627, zwei Flaechen an derselben Stelle).
    /// </summary>
    private static void WegZurTuer(List<Teil> teile, Vector2 anfang, Vector2 tuer, Vector2 aussen, Vector3 farbe)
    {
        if (!WegAnschlussAlt || Vector2.Distance(tuer, anfang) <= 0.02f || Vector2.Dot(anfang - tuer, aussen) <= 0)
        {
            return;
        }
        Linie(teile, [(anfang.X, anfang.Y), (tuer.X, tuer.Y)], WegTuerHoehe, WegBreite, farbe);
    }

    /// <summary>
    /// Weisungen P12-639 Punkt 4 und P12-640 (Chat-Funde Talheim, Betriebswerkstatt, Gewerbehof Stufe 1, Filiale Stufe 2): der Weg aus der
    /// Stadt-Datei fuehrt bis an die gezeichnete Tuer und trifft sie gerade und mittig. Er laeuft von der Tuer mindestens
    /// <see cref="WegVorTuer"/> gerade hinaus (Knick K) und trifft dann seinen weiteren Verlauf an der ersten Stelle, die von K aus
    /// hoechstens 45 Grad zur Seite liegt (Tuer seitlich neben Nicos Punkt, Weg biegt dicht vor der Tuer ab); was dazwischen lag,
    /// faellt weg. Ein Band (keine zwei Flaechen uebereinander, Abnahmesatz P12-627); die Hoehen rechnet der Aufrufer neu
    /// (<see cref="WegHoehen"/>). Null = der Weg bleibt, wie er ist: er laeuft schon gerade und mittig von der Tuer bis WegVorTuer
    /// hinaus, oder sein Verlauf erlaubt keinen Anschluss.
    /// </summary>
    public static List<Vector2>? WegAnTuer(IReadOnlyList<Vector2> punkte, Vector2 tuer, Vector2 aussen)
    {
        if (punkte.Count < 2)
        {
            return null;
        }
        var quer = new Vector2(-aussen.Y, aussen.X);
        float Vor(Vector2 q) => Vector2.Dot(q - tuer, aussen);
        float Seit(Vector2 q) => MathF.Abs(Vector2.Dot(q - tuer, quer));
        for (var i = 0; i + 1 < punkte.Count; i++)
        {
            if (Seit(punkte[i]) <= 0.02f && Seit(punkte[i + 1]) <= 0.02f && MathF.Min(Vor(punkte[i]), Vor(punkte[i + 1])) <= 0.02f
                && MathF.Max(Vor(punkte[i]), Vor(punkte[i + 1])) >= WegVorTuer)
            {
                return null;
            }
        }
        var knick = tuer + (aussen * WegVorTuer);
        // Weisung P12-645 Punkt 3 (Nico „Wegecken glaetten“: Kaufhaus Treppenkante, Zweizimmer Knick, Filiale Stufe 2 S-Kurve): nach dem
        // geraden Stueck fuehrt ein glatter Bogen (Bezier, Richtung an beiden Enden wie der Weg) auf Nicos Weg, flach genug
        // (Laenge mindestens 2 mal der seitliche Versatz, mindestens WegVorTuer); vorher zwei harte Knicke im 45-Grad-Kegel
        if (!WegGlattAlt.Value && WegGlatt(punkte, tuer, aussen, knick) is { } glatt)
        {
            return glatt;
        }
        // Abstand in den Kegel vor dem Knick (>= 0: der Punkt liegt hoechstens 45 Grad zur Seite)
        float Kegel(Vector2 q) => Vor(q) - WegVorTuer - Seit(q);
        for (var j = 0; j < punkte.Count; j++)
        {
            var g1 = Kegel(punkte[j]);
            if (g1 < 0)
            {
                continue;
            }
            List<Vector2> neu = [tuer, knick];
            if (j > 0)
            {
                var g0 = Kegel(punkte[j - 1]);
                var x = Vector2.Lerp(punkte[j - 1], punkte[j], -g0 / (g1 - g0));
                if (Vector2.Distance(x, knick) > 0.02f && Vector2.Distance(x, punkte[j]) > 0.02f)
                {
                    neu.Add(x);
                }
            }
            if (Vector2.Distance(punkte[j], knick) > 0.02f)
            {
                neu.Add(punkte[j]);
            }
            neu.AddRange(punkte.Skip(j + 1));
            return neu.Count >= 2 ? neu : null;
        }
        return null;
    }

    /// <summary>Gegenprobe P12-645: Anschluss an Nicos Weg mit zwei harten Knicken im 45-Grad-Kegel (nur Tests, je Ablauf).</summary>
    public static bool WegGlattAltFuerTests { get => WegGlattAlt.Value; set => WegGlattAlt.Value = value; }
    private static readonly AsyncLocal<bool> WegGlattAlt = new();

    /// <summary>
    /// Weisung P12-645 Punkt 3: Tuer, gerades Stueck bis <paramref name="knick"/>, dann ein glatter Bogen bis zur ersten Stelle J von
    /// Nicos Weg, die mindestens max(WegVorTuer, 2 * seitlicher Abstand) hinter dem Knick liegt (Steigung des Bogens hoechstens etwa
    /// 3 zu 4), dann Nicos Weg weiter. Null = keine solche Stelle (der Weg biegt vorher ab).
    /// </summary>
    private static List<Vector2>? WegGlatt(IReadOnlyList<Vector2> punkte, Vector2 tuer, Vector2 aussen, Vector2 knick)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        // Durchgang 0: J auf einem Stueck, das nach aussen laeuft; Durchgang 1 (der Weg biegt vorher zur Seite, z. B. Gewerbehof Stufe 1):
        // J auf dem seitlichen Stueck, so weit seitlich wie hinter dem Knick (Bogen wie ein Viertelkreis)
        for (var durchgang = 0; durchgang < 2; durchgang++)
        {
            for (var i = 0; i + 1 < punkte.Count; i++)
            {
                var (a, b) = (punkte[i], punkte[i + 1]);
                var laenge = Vector2.Distance(a, b);
                if (laenge < 1e-5f)
                {
                    continue;
                }
                var richtung = Vector2.Normalize(b - a);
                var seitlich = Vector2.Dot(richtung, aussen) <= 0.2f;
                // Lauf 1448 (Start-Test Werkzeug, Tuer am Kaufhaus vor das Schaufenster gesetzt): ein Weg mit Kehre bekam beim Runden
                // der Ecken einen Punkt bei z = 11 Mio.; 0,01-Schritte darauf dauerten 34 s je Pruefung. Hoechstens 100 000 Schritte
                // je Stueck (Abstand 0,01 bis 1 km Laenge, also fuer jeden echten Weg wie bisher)
                var schritte = (int)Math.Clamp(MathF.Ceiling(laenge / 0.01f), 1, 100_000);
                for (var k = 1; k <= schritte; k++)
                {
                    var q = Vector2.Lerp(a, b, k / (float)schritte);
                    var vor = Vector2.Dot(q - tuer, aussen) - WegVorTuer;
                    var seit = MathF.Abs(Vector2.Dot(q - tuer, quer));
                    var passt = durchgang == 0
                        ? !seitlich && vor >= MathF.Max(WegVorTuer, 2 * seit)
                        : seitlich && vor >= WegBreite / 2 && seit >= vor;
                    if (passt)
                    {
                        return Bogen(punkte, i, q, richtung, tuer, aussen, knick);
                    }
                }
            }
        }
        return null;
    }

    /// <summary>Tuer, Knick, Bezier-Bogen vom Knick (Richtung aussen) bis q auf dem Stueck i von Nicos Weg (Richtung des Stuecks), Rest des Wegs.</summary>
    private static List<Vector2> Bogen(IReadOnlyList<Vector2> punkte, int i, Vector2 q, Vector2 richtung, Vector2 tuer, Vector2 aussen, Vector2 knick)
    {
        var d = Vector2.Distance(knick, q);
        var (p1, p2) = (knick + (aussen * (d / 3)), q - (richtung * (d / 3)));
        List<Vector2> neu = [tuer, knick];
        const int Teile = 16;
        for (var n = 1; n < Teile; n++)
        {
            var t = n / (float)Teile;
            var u = 1 - t;
            neu.Add((u * u * u * knick) + (3 * u * u * t * p1) + (3 * u * t * t * p2) + (t * t * t * q));
        }
        neu.Add(q);
        if (Vector2.Distance(q, punkte[i + 1]) > 0.02f)
        {
            neu.Add(punkte[i + 1]);
        }
        neu.AddRange(punkte.Skip(i + 2));
        return neu;
    }

    /// <summary>Weisung P12-640: so lang ist das gerade Wegstueck vor jeder Tuer mindestens.</summary>
    public const float WegVorTuer = 0.5f;

    /// <summary>Hoehe des Wegstuecks zwischen Tuerpunkt und Tuer (liegt unter dem Sockel).</summary>
    private static float WegTuerHoehe => WegHochAlt.Value ? Hoehe.Weg : Hoehe.WegTuer;

    /// <summary>
    /// Hoehe der Oberseite je Punkt eines Wegs, der an der Tuer beginnt (<paramref name="punkte"/>[0] = Tuerpunkt): die ersten
    /// <see cref="WegFlach"/> auf <see cref="Hoehe.WegTuer"/>, dann gleichmaessig bis eine halbe Wegbreite vor dem Ende (Gehweg)
    /// auf <see cref="Hoehe.Weg"/>. Null = flach wie bisher (Gegenprobe).
    /// </summary>
    public static List<float>? WegHoehen(IReadOnlyList<Vector2> punkte)
    {
        if (WegHochAlt.Value || punkte.Count < 2)
        {
            return null;
        }
        var s = new List<float>(punkte.Count) { 0 };
        for (var i = 1; i < punkte.Count; i++)
        {
            s.Add(s[^1] + Vector2.Distance(punkte[i - 1], punkte[i]));
        }
        var flach = WegFlach;
        var bis = MathF.Max(s[^1] - (WegBreite / 2), flach + 0.01f);
        return [.. s.Select(x => x <= flach ? Hoehe.WegTuer : Hoehe.WegTuer + ((Hoehe.Weg - Hoehe.WegTuer) * MathF.Min(1, (x - flach) / (bis - flach))))];
    }

    /// <summary>
    /// Weg ohne runde Ecken (Feld <c>radien</c> fehlt, z. B. Paket-Staedte, Weisung P12-595): bisher ein flaches Band je Stueck auf
    /// <see cref="Hoehe.Weg"/>; jetzt ein Streifen mit <see cref="WegHoehen"/>, am Ende zur Strasse um eine halbe Wegbreite
    /// verlaengert wie das Band. Gegenprobe <see cref="WegHochAltFuerTests"/>: wie bisher.
    /// </summary>
    private static void WegOhneRadien(List<Teil> teile, List<Streifen> streifen, List<(float X, float Z)> p, Vector3 farbe)
    {
        var punkte = p.Select(q => new Vector2(q.X, q.Z)).ToList();
        for (var i = punkte.Count - 1; i > 0; i--)
        {
            if (Vector2.DistanceSquared(punkte[i], punkte[i - 1]) < 1e-12f)
            {
                punkte.RemoveAt(i);
            }
        }
        if (WegHochAlt.Value || punkte.Count < 2)
        {
            Linie(teile, p, Hoehe.Weg, WegBreite, farbe);
            return;
        }
        punkte[^1] += Vector2.Normalize(punkte[^1] - punkte[^2]) * (WegBreite / 2);
        streifen.Add(new Streifen(punkte, WegBreite, Hoehe.Weg, Hoehe.Weg, farbe, WegHoehen(punkte)));
    }
}
