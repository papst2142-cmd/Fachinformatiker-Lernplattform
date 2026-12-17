using Lernplattform.Core.Spiel;
using Lernplattform.GodotTeil;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L1, Sammelliste 595): das Godot-Spiel zeigt Fest und Jahreszeit des Datums wie das alte
/// Spiel der App (Sommer ohne Schnee, Weihnachten nur im Dezember), innen immer Sommer. Gegenprobe: bis A 1.65.0 immer Weihnachten im
/// Winter (<see cref="StadtJahreszeit.AlterWeg"/>).
/// </summary>
public sealed class GodotJahreszeitTests
{
    private static readonly string Godot = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src");

    [Theory]
    [InlineData(1, Jahreszeit.Winter)]
    [InlineData(4, Jahreszeit.Fruehling)]
    [InlineData(7, Jahreszeit.Sommer)]
    [InlineData(10, Jahreszeit.Herbst)]
    [InlineData(12, Jahreszeit.Winter)]
    public void Spiel_NimmtDasDatum(int monat, Jahreszeit soll)
    {
        var tag = new DateOnly(2026, monat, 15);
        var (fest, jz) = StadtJahreszeit.Fuer(StadtJahreszeit.Anlass.Spiel, "ostern", Jahreszeit.Fruehling,
            () => Festzeit.Fuer(tag), () => Jahreszeiten.Fuer(tag));
        Assert.Equal(soll, jz);
        Assert.Equal(Festzeit.Fuer(tag), fest);
        // Gegenprobe: der alte Weg zeigte in jedem Monat Weihnachten im Winter
        if (monat is > 2 and < 12)
        {
            Assert.NotEqual(StadtJahreszeit.AlterWeg, (fest, jz));
        }
    }

    [Fact]
    public void Bilderprobe_UndMesslauf_BleibenFest()
    {
        var sommer = () => Jahreszeit.Sommer;
        Assert.Equal(("halloween", Jahreszeit.Herbst),
            StadtJahreszeit.Fuer(StadtJahreszeit.Anlass.Bilderprobe, "halloween", Jahreszeit.Herbst, () => null, sommer));
        Assert.Equal((Festzeit.Weihnachten, Jahreszeit.Winter),
            StadtJahreszeit.Fuer(StadtJahreszeit.Anlass.Messlauf, "halloween", Jahreszeit.Herbst, () => null, sommer));
    }

    /// <summary>Nummern wie <c>#define JZ</c> im Shader und wie das alte Spiel (StadtFlaeche.Jahreszeitnummer): innen Sommer.</summary>
    [Fact]
    public void ShaderNummer_WieDasAlteSpiel()
    {
        Assert.Equal([0, 1, 2, 3], new[] { Jahreszeit.Fruehling, Jahreszeit.Sommer, Jahreszeit.Herbst, Jahreszeit.Winter }
            .Select(j => StadtJahreszeit.ShaderNummer(j, innen: false)));
        Assert.All(Enum.GetValues<Jahreszeit>(), j => Assert.Equal(1, StadtJahreszeit.ShaderNummer(j, innen: true)));
        var alt = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "StadtFlaeche.Programme.cs"));
        Assert.Contains("!draussen || szene is null || JahreszeitenAusFuerFotos ? 1 : szene.Jahreszeit switch", alt, StringComparison.Ordinal);
    }

    /// <summary>Der Godot-Teil nutzt die Regel: Stadt mit Fest/Jahreszeit des Anlasses, Shader mit der Jahreszeit, Innenraum Sommer.
    /// Gegenprobe: die Zeile bis A 1.65.0 (Bilderprobe-Werte auch im Spiel) steht nicht mehr da.</summary>
    [Fact]
    public void GodotTeil_NutztDieRegel()
    {
        var haupt = File.ReadAllText(Path.Combine(Godot, "Haupt.cs"));
        Assert.Contains("var (fest, jahreszeit) = StadtJahreszeit.Fuer(", haupt, StringComparison.Ordinal);
        Assert.Contains("_shaderJahreszeit = StadtJahreszeit.ShaderNummer(jahreszeit, innen: false);", haupt, StringComparison.Ordinal);
        Assert.DoesNotContain("var jahreszeit = BilderprobeJahreszeit();", haupt, StringComparison.Ordinal);
        var innen = File.ReadAllText(Path.Combine(Godot, "Haupt.Innenraum.cs"));
        Assert.Contains("m.Shader = _innenShader ??= MitJahreszeit(", innen, StringComparison.Ordinal);
        Assert.Contains("innen: true", innen, StringComparison.Ordinal);
        Assert.DoesNotContain("m.Shader = _stadtShader;", innen, StringComparison.Ordinal);
    }
}
