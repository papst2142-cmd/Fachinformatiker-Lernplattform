using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Sammelliste 495 (Weisung P12-519, Nico: „Im Kaufhaus steht der Schneemann verkehrt herum und der Tannenbaum blockiert dort die
/// Regale“). In allen Innenraeumen zu jedem Fest: a) jedes Stueck der Fest-Deko schaut von der naechsten Wand weg in den Raum,
/// b) kein Stueck steht naeher als <see cref="FestDeko.ZugangFrei"/> (Spielraum 0,02) an einem Regal, einer Kleiderstange, einem
/// Tisch, einer Kabine, der Kasse oder einem Schalter, c) der Weg zu jeder Person (Kasse) bleibt frei (dazu
/// <c>FestDekoTests.InnenNurAngehaengtUndAllesErreichbar</c>). Gegenprobe: so wie bis A 1.36.0 (<see cref="FestDeko.AltFuerTests"/>)
/// schaut der Schneemann im Kaufhaus zur Wand und der Baum steht vor dem Schuhregal. Nur Darstellung: Fingerabdruecke pruefen die
/// bestehenden Tests.
/// </summary>
public sealed class FestDekoInnenPlatzTests
{
    private const double Spielraum = 0.02;

    /// <summary>Vektor von der naechsten Wand zum Punkt (Null, wenn er in einer Wand liegt).</summary>
    private static Vector2 VonWand(PyObjekt gebaeude, float x, float z)
    {
        var (v, best) = (Vector2.Zero, double.MaxValue);
        foreach (var (x1, z1, x2, z2) in Wege.Wandstuecke(gebaeude))
        {
            double nx = Math.Clamp(x, x1, x2), nz = Math.Clamp(z, z1, z2);
            var d = ((x - nx) * (x - nx)) + ((z - nz) * (z - nz));
            if (d < best)
            {
                (v, best) = (new Vector2((float)(x - nx), (float)(z - nz)), d);
            }
        }
        return v;
    }

    private static List<string> Funde(Innenraum innen, string name)
    {
        var funde = new List<string>();
        var zugaenge = FestDeko.Zugaenge(innen.Gebaeude);
        foreach (var g in innen.FestGesetzt)
        {
            var wo = string.Create(CultureInfo.InvariantCulture, $"{name}: {g.Name ?? g.Art} bei {g.X:F2}/{g.Z:F2}");
            var wand = VonWand(innen.Gebaeude, g.X, g.Z);
            if (g.Name is not null && wand != Vector2.Zero && Vector2.Dot(FestDeko.InnenBlick(innen.Gebaeude, g.X, g.Z), wand) <= 0)
            {
                funde.Add(wo + " schaut zur Wand");
            }
            if (g.IstHindernis && zugaenge.Select(z => FestDeko.RechteckAbstand((g.X - g.R, g.Z - g.R, g.X + g.R, g.Z + g.R), z)).DefaultIfEmpty(99).Min() is var abstand
                && abstand < FestDeko.ZugangFrei - Spielraum)
            {
                funde.Add(wo + string.Create(CultureInfo.InvariantCulture, $" steht {abstand:F2} vor einer Einrichtung"));
            }
        }
        return funde;
    }

    [Theory]
    [MemberData(nameof(FestDekoTests.Feste), MemberType = typeof(FestDekoTests))]
    public void AlleInnenraeume_SchauenInDenRaum_ZugangFrei(string fest)
    {
        var funde = new List<string>();
        var gesetzt = 0;
        foreach (var (name, ansicht, stand) in FestDekoTests.Innenraeume())
        {
            var innen = FestDekoTests.Bauen(ansicht, stand, fest);
            gesetzt += innen.FestGesetzt.Count;
            funde.AddRange(Funde(innen, name));
        }
        Assert.True(gesetzt > 0, fest + ": keine Fest-Deko gesetzt, die Pruefung waere leer");
        Assert.Empty(funde);
    }

    [Fact]
    public void Kaufhaus_BaumInDerMitteDesEingangs()
    {
        var innen = FestDekoTests.Bauen("geschaeft:kaufhaus", FestDekoTests.NeuerAblauf().Stand, Festzeit.Weihnachten);
        var baum = innen.FestGesetzt.Single(g => g.Name == "xm-christmas_tree_decorated");
        Assert.InRange(baum.Z, 9f, 13f);   // im Eingang (Flur 9 bis 13), nicht mehr im Verkaufsraum
    }

    /// <summary>
    /// Sammelliste 496 (Weisung P12-520, Nico): in keinem Innenraum steht zu irgendeinem Fest ein Schneemann oder eine
    /// Fest-Laterne; Gegenprobe: die uebrige Fest-Deko innen bleibt (Weihnachtsbaum im Kaufhaus, Kuerbisse zu Halloween).
    /// </summary>
    [Fact]
    public void KeinSchneemannKeineLaterneInnen_UebrigeBleibt()
    {
        var funde = new List<string>();
        foreach (var fest in Festzeit.Alle)
        {
            foreach (var (name, ansicht, stand) in FestDekoTests.Innenraeume())
            {
                funde.AddRange(FestDekoTests.Bauen(ansicht, stand, fest).FestGesetzt.Where(g => FestDeko.NurDraussen(g.Name)).Select(g => fest + "/" + name + ": " + g.Name));
            }
        }
        Assert.Empty(funde);
        var stand0 = FestDekoTests.NeuerAblauf().Stand;
        Assert.Contains(FestDekoTests.Bauen("geschaeft:kaufhaus", stand0, Festzeit.Weihnachten).FestGesetzt, g => g.Name == "xm-christmas_tree_decorated");
        Assert.Contains(FestDekoTests.Bauen("geschaeft:kaufhaus", stand0, Festzeit.Halloween).FestGesetzt, g => g.Name == "hw-pumpkin_orange_jackolantern");
        Assert.True(FestDeko.NurDraussen("xm-snowman_A") && FestDeko.NurDraussen("hw-lantern_standing") && !FestDeko.NurDraussen("hw-skull_candle") && !FestDeko.NurDraussen("hw-pumpkin_orange_jackolantern"));
    }

    [Fact]
    public void Gegenprobe_WieBisher_SchneemannZurWand_BaumVorDemRegal()
    {
        FestDeko.AltFuerTests.Value = true;
        try
        {
            var innen = FestDekoTests.Bauen("geschaeft:kaufhaus", FestDekoTests.NeuerAblauf().Stand, Festzeit.Weihnachten);
            var funde = Funde(innen, "kaufhaus");
            Assert.Contains(funde, f => f.Contains("xm-snowman_A", StringComparison.Ordinal) && f.EndsWith("schaut zur Wand", StringComparison.Ordinal));
            Assert.Contains(funde, f => f.Contains("xm-christmas_tree_decorated", StringComparison.Ordinal) && f.Contains("vor einer Einrichtung", StringComparison.Ordinal));
            // die Wohnung hatte Deko, und innen standen Schneemann und Laterne
            Assert.Contains(innen.FestGesetzt, g => g.Name == "xm-lantern_decorated");
            Assert.NotEmpty(FestDekoTests.Bauen("zuhause", FestDekoTests.NeuerAblauf().Stand, Festzeit.Weihnachten).FestGesetzt);
        }
        finally
        {
            FestDeko.AltFuerTests.Value = false;
        }
    }
}
