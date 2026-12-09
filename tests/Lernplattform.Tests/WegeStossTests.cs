using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung GP-72 (Nico 09.12.2026: "die ganzen Wege sind nicht vernuenftig aneinander gesnappt ... vom Steg, der ins Wasser geht,
/// der Weg, der dann an die Strasse angrenzt"). Abnahmesatz in eigenen Worten (Engine, gilt fuer altes Spiel, Werkzeug und
/// Godot): wo ein Fussweg am Gehweg einer Strasse endet, liegt zwischen Wegende und Gehweg kein Streifen Schnee oder Gras, auch
/// wenn der Weg den Gehweg nicht ganz rechtwinklig trifft. Gemessen an den gebauten Baendern der Szene (Stadt 1 aktiv, alle
/// Orte): der Bereich bis <see cref="Tiefe"/> hinter dem Wegende ist ganz von Weg oder Gehweg bedeckt. Die Pruefung der fertigen
/// Godot-Stadt (Strich, Spalt, Stufe an allen Stoessen) ist die Start-Test-Zeile "Wege-Stoss" (werkzeuge/godot/starttest.sh).
/// </summary>
public class WegeStossTests
{
    /// <summary>So weit hinter dem Wegende (in Wegrichtung) muss alles bedeckt sein (Nicos Weg vom Steg: Keil bis 0,03 breit).</summary>
    private const float Tiefe = 0.05f;

    private const float Halb = StadtSzene.WegBreite / 2;

    private static byte[]? Lesen(string p) => File.Exists(Path.Combine(Pfade.Wurzel, p)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, p)) : null;

    private static readonly Lazy<StadtFassung> Aktiv = new(() => AktiveFassung.Laden(Lesen));

    private static Stadt NeueStadt() => Aktiv.Value.StadtFuer(Aktiv.Value.MitKarte(SpielInhaltTests.Inhalt));

    private static Spielstand AlleOrte()
    {
        var ablauf = new Spielablauf(SpielInhaltTests.Inhalt);
        ablauf.Profil("Probe", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
        var stand = ablauf.Stand;
        stand.TageFertig = 200;
        stand.Firma = new PyObjekt { { "stufe", 5L }, { "name", "Probe" }, { "tag", 1L } };
        stand.Zweigstelle = new PyObjekt { { "stufe", 1L } };
        return stand;
    }

    /// <summary>Stellen hinter einem Fusswegende am Gehweg, die weder Weg noch Gehweg bedeckt; <paramref name="enden"/>: so viele
    /// Fusswegenden am Gehweg wurden geprueft.</summary>
    public static List<string> Keile(out int enden)
    {
        var stadt = NeueStadt();
        var szene = StadtSzene.Bauen(stadt, AlleOrte(), SpielGrafikTests.Bibliothek.Value);
        var wege = szene.Streifen.Where(s => MathF.Abs(s.Breite - StadtSzene.WegBreite) < 1e-5f && s.Punkte.Count >= 2).ToList();
        var gehwege = szene.Streifen.Where(s => MathF.Abs(s.Unten - StadtSzene.Hoehe.Gehweg) < 1e-5f && s.Breite > StadtSzene.WegBreite).ToList();
        var funde = new List<string>();
        enden = 0;
        foreach (var f in Fusswege.Alle(stadt.Daten))
        {
            foreach (var (ende, davor) in (ReadOnlySpan<(Vector2, Vector2)>)[(f.Punkte[0], f.Punkte[1]), (f.Punkte[^1], f.Punkte[^2])])
            {
                if (szene.Stege.Any(s => Vector2.Distance(s.Enden.A, ende) <= Fusswege.StegNaehe || Vector2.Distance(s.Enden.B, ende) <= Fusswege.StegNaehe)
                    || !gehwege.Any(g => Kurve.Abstand(ende, g.Punkte) <= (g.Breite / 2) + Fusswege.GehwegNaehe))
                {
                    continue;
                }
                enden++;
                var d = Vector2.Normalize(ende - davor);
                var quer = new Vector2(-d.Y, d.X);
                for (var k = 0; k <= 20; k++)
                {
                    for (var s = 1; s <= 5; s++)
                    {
                        var p = ende + (quer * (-Halb + (2 * Halb * k / 20f))) + (d * (Tiefe * s / 5f));
                        if (!wege.Any(w => ImBand(p, w.Punkte, Halb)) && !gehwege.Any(g => ImBand(p, g.Punkte, g.Breite / 2)))
                        {
                            funde.Add(FormattableString.Invariant($"Fussweg-Ende ({ende.X:F2}, {ende.Y:F2}): frei bei ({p.X:F3}, {p.Y:F3})"));
                        }
                    }
                }
            }
        }
        return funde;
    }

    /// <summary>Liegt <paramref name="p"/> im Band um den Linienzug (Abstand zu einem Stueck hoechstens <paramref name="halb"/>,
    /// Fusspunkt innerhalb des Stuecks; die Enden sind gerade abgeschnitten wie die gezeichneten Baender)?</summary>
    private static bool ImBand(Vector2 p, IReadOnlyList<Vector2> linie, float halb)
    {
        for (var i = 0; i + 1 < linie.Count; i++)
        {
            var a = linie[i];
            var r = linie[i + 1] - a;
            var l2 = r.LengthSquared();
            if (l2 < 1e-12f)
            {
                continue;
            }
            var t = Vector2.Dot(p - a, r) / l2;
            if (t >= -1e-4f && t <= 1 + 1e-4f && Vector2.Distance(p, a + (r * Math.Clamp(t, 0f, 1f))) <= halb + 1e-4f)
            {
                return true;
            }
            // Ecke zwischen zwei Stuecken (Gehrung): innerhalb der halben Breite um den Eckpunkt
            if (i > 0 && Vector2.Distance(p, a) <= halb + 1e-4f)
            {
                return true;
            }
        }
        return false;
    }

    [Fact]
    public void FusswegAmGehweg_OhneKeil()
    {
        var funde = Keile(out var enden);
        Assert.True(enden >= 1, "kein Fusswegende am Gehweg in Stadt 1");
        Assert.Empty(funde);
    }

    /// <summary>Gegenprobe: mit den Fusswegen am Gehweg wie bis A 1.55.4 (Ende genau am Rand) findet die Messung den Keil an
    /// Nicos Weg vom Steg (Ende 43,75 / 24,25).</summary>
    [Fact]
    public void Gegenprobe_AmGehwegWieBisher_Keil()
    {
        Fusswege.AnGehwegAltFuerTests = true;
        try
        {
            Assert.Contains(Keile(out _), f => f.StartsWith("Fussweg-Ende (43.75, 24.25)", StringComparison.Ordinal));
        }
        finally
        {
            Fusswege.AnGehwegAltFuerTests = false;
        }
    }
}
