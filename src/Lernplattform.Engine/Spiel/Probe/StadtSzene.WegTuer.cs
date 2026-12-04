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
