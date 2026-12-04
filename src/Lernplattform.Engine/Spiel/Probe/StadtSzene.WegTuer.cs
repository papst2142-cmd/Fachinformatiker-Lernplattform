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

    /// <summary>
    /// Stueck vom Tuerpunkt (Ende des Wegs aus der Stadt-Datei) bis zur gezeichneten Tuer. Liegt die Tuer seitlich neben dem
    /// Tuerpunkt (A 1.51.0: Tuer ganz auf der Wand, Weisung P12-639 Punkt 4), biegt der Weg wie die anderen Wege (gleicher
    /// Belag) und trifft die Tuer gerade und mittig; sonst wie bisher ein gerades Stueck. Weisung P12-640 (Chat-Fund Talheim,
    /// Betriebswerkstatt: Tuer mit Stufe im Gras, der Weg fuehrt daran vorbei): vor jeder Tuer liegt ein gerades Stueck von
    /// mindestens <see cref="WegVorTuer"/>, auch wenn der Tuerpunkt dicht an der Wand liegt.
    /// </summary>
    private static void WegZurTuer(List<Teil> teile, List<Streifen> streifen, Vector2 anfang, Vector2 tuer, Vector2 aussen, Vector3 farbe)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        var vor = Vector2.Dot(anfang - tuer, aussen);
        var seitlich = MathF.Abs(Vector2.Dot(anfang - tuer, quer));
        if (Tuerfeld.IstAlt)
        {
            // wie vor P12-640: nur, wenn der Tuerpunkt vor der Tuer liegt
            if (Vector2.Distance(tuer, anfang) <= 0.02f || vor <= 0)
            {
                return;
            }
        }
        else if (vor < WegVorTuer && !WegZurTuerAlt.Value)
        {
            // gerades Stueck vor der Tuer; liegt der Tuerpunkt daneben, fuehrt ein Stueck laengs der Wand zu ihm. Als Streifen wie der
            // Weg selbst (Bildpruefung P12-640 Runde 3: das Band blieb ohne Pflaster-Textur und lag als hellgraue Platte vor der Stufe)
            var gerade = tuer + (aussen * WegVorTuer);
            // steigt von der Tuer bis zum Ende auf die Hoehe der Wege (sonst lag es auf leicht ansteigendem Gelaende unter dem Gras,
            // Bildpruefung Runde 4: Talheim)
            streifen.Add(new Streifen([tuer, gerade], WegBreite, WegTuerHoehe, WegTuerHoehe, farbe, WegHochAlt.Value ? null : [WegTuerHoehe + 0.003f, Hoehe.Weg + 0.003f]));
            if (seitlich > 0.02f)
            {
                var an = tuer + (aussen * MathF.Max(vor, WegBreite / 2));
                streifen.Add(new Streifen([an, anfang + (aussen * MathF.Max(0f, (WegBreite / 2) - vor))], WegBreite, WegTuerHoehe, WegTuerHoehe, farbe));
            }
            return;
        }
        if (WegZurTuerAlt.Value || seitlich <= 0.02f || vor <= 0.02f)
        {
            if (WegZurTuerAlt.Value || Tuerfeld.IstAlt)
            {
                Linie(teile, [(anfang.X, anfang.Y), (tuer.X, tuer.Y)], WegTuerHoehe, WegBreite, farbe);
            }
            else
            {
                streifen.Add(new Streifen([anfang, tuer], WegBreite, WegTuerHoehe, WegTuerHoehe, farbe));
            }
            return;
        }
        // P12-640: das gerade Stueck vor der Tuer ist mindestens WegVorTuer lang (vorher die Haelfte, ab 0,02)
        var knick = tuer + (aussen * (WegZurTuerAlt.Value || Tuerfeld.IstAlt ? MathF.Min(vor * 0.5f, WegBreite) : MathF.Min(MathF.Max(vor * 0.5f, WegVorTuer), vor)));
        streifen.Add(new Streifen([tuer, knick, anfang], WegBreite, WegTuerHoehe, WegTuerHoehe, farbe));
    }

    /// <summary>
    /// Bildpruefung P12-640 Runde 3: Wegstuecke zur Tuer sind jetzt Streifen (gepflastert wie der Weg); die Tuer eines fein gedrehten
    /// Hauses entsteht im Rahmen des Hauses, darum werden die neuen Streifen ab <paramref name="von"/> sofort in die Welt gedreht
    /// (Teile dreht <see cref="FeinDrehen"/> spaeter; Fund Test: Birkenhain ohne Weg vor der Tuer).
    /// </summary>
    private static void StreifenDrehen(List<Streifen> streifen, int von, Hausdrehung.Feinlage lage)
    {
        if (!lage.Aktiv)
        {
            return;
        }
        for (var i = von; i < streifen.Count; i++)
        {
            streifen[i] = streifen[i] with { Punkte = [.. streifen[i].Punkte.Select(lage.Punkt)] };
        }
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
