using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.21.0 „3D ohne Kopie“ (Weisung P12-459, Nico 1a 2a): Buchfuehrung des Rings aus 3 festen Bildern und die Regeln fuer
/// den alten Weg. Das echte Zeichnen pruefen der Start-Test (<c>AutoMessung.Ausgabe3DAsync</c>: 120 Bilder ohne neue Textur und
/// ohne Kopie, Gegenproben alter Weg und Fehler beim Bildschirm) und der Pixelvergleich alt/neu.
/// </summary>
public class GlFlaecheRingTests
{
    private static Bildring.Bild Bild(int platz, nint zaun = 0) => new(platz, 100 + platz, 1920, 1200, 1, zaun);

    /// <summary>Fester Ring aus 3 Bildern.</summary>
    [Fact]
    public void Ring_DreiBilder() => Assert.Equal(3, Bildring.Zahl);

    /// <summary>
    /// Viele Bilder im Wechsel (der Bildschirm uebernimmt jedes): nie wird ein Platz beschrieben, den der Bildschirm noch liest,
    /// und jedes Beschreiben eines vorher gezeigten Platzes wartet auf dessen Zaun.
    /// </summary>
    [Fact]
    public void Ring_NieInGelesenesBild()
    {
        var r = new Bildring();
        nint naechsterZaun = 1;
        var gezeigt = -1;
        var gewartet = 0;
        for (var i = 0; i < 300; i++)
        {
            var (platz, zaun) = r.Waehlen();
            Assert.InRange(platz, 0, Bildring.Zahl - 1);
            Assert.NotEqual(gezeigt, platz);
            Assert.Equal("frei", r.LageText(platz));
            if (i >= Bildring.Zahl)
            {
                Assert.NotEqual(0, zaun);
                gewartet++;
            }
            r.Senden(Bild(platz, 1000 + i));
            var (bild, neu) = r.Uebernehmen(() => naechsterZaun++);
            Assert.True(neu);
            Assert.Equal(platz, bild!.Value.Platz);
            gezeigt = platz;
        }
        Assert.True(gewartet > 290);
    }

    /// <summary>Der Bildschirm ist langsamer: nie gezeigte Bilder werden sofort frei (Zaun weggeworfen), das gezeigte bleibt gesperrt.</summary>
    [Fact]
    public void Ring_BildschirmLangsamer_UebersprungeneFrei()
    {
        var r = new Bildring();
        var (p0, _) = r.Waehlen();
        r.Senden(Bild(p0, 11));
        var (b0, _) = r.Uebernehmen(() => 90);
        Assert.Equal(p0, b0!.Value.Platz);
        // drei Bilder hintereinander ohne Bildschirm dazwischen: das gezeigte Bild p0 wird nie beschrieben
        var benutzt = new List<int>();
        for (var i = 0; i < 3; i++)
        {
            var (p, _) = r.Waehlen();
            Assert.NotEqual(p0, p);
            benutzt.Add(p);
            r.Senden(Bild(p, 20 + i));
        }
        Assert.Equal(2, benutzt.Distinct().Count());
        var weg = r.Wegwerfen();
        Assert.Equal([20, 21], weg.Select(z => (int)z).OrderBy(z => z));
        var (b, neu) = r.Uebernehmen(() => 91);
        Assert.True(neu);
        Assert.Equal(benutzt[^1], b!.Value.Platz);
        Assert.Equal("frei", r.LageText(p0));
        // ohne neues Bild bleibt das gezeigte stehen (kein neuer Zaun)
        var (gleich, neu2) = r.Uebernehmen(() => throw new InvalidOperationException("kein Zaun ohne neues Bild"));
        Assert.False(neu2);
        Assert.Equal(b, gleich);
    }

    /// <summary>Beim Abbau kommen alle offenen Zaeune heraus (keiner bleibt liegen).</summary>
    [Fact]
    public void Ring_Abbau_AlleZaeune()
    {
        var r = new Bildring();
        nint z = 50;
        for (var i = 0; i < 4; i++)
        {
            var (p, _) = r.Waehlen();
            r.Senden(Bild(p, 10 + i));
            if (i < 3)
            {
                r.Uebernehmen(() => z++);
            }
        }
        var alle = r.AlleZaeune().Select(x => (int)x).OrderBy(x => x).ToArray();
        // Freigabe-Zaun 51 (Platz 1; den Zaun 50 von Platz 0 bekam das vierte Zeichnen) und der Zaun des letzten, nie gezeigten Bilds
        Assert.Equal([13, 51], alle);
        Assert.Empty(r.AlleZaeune());
    }

    /// <summary>Ein Fehler beim Bildschirm wird gemeldet (der erste bleibt); die Flaeche wechselt dann fuer die Sitzung auf den alten Weg.</summary>
    [Fact]
    public void Ring_FehlerGemeldet()
    {
        var r = new Bildring();
        Assert.Null(r.Fehler);
        r.FehlerMelden("eins");
        r.FehlerMelden("zwei");
        Assert.Equal("eins", r.Fehler);
    }

    /// <summary>Nico 2a: alter Weg, wo Avalonia keine Texturen teilt oder Zaun-Befehle fehlen; sonst Ring.</summary>
    [Fact]
    public void Wahl_AlterWegNurWennNoetig()
    {
        Assert.Null(Ausgabewahl.OhneTeilen(true, true));
        Assert.Contains("teilt keine Texturen", Ausgabewahl.OhneTeilen(false, false), StringComparison.Ordinal);
        Assert.Contains("geteilten Kontext", Ausgabewahl.OhneTeilen(true, false), StringComparison.Ordinal);
        // Tab A8: OpenGL ES 3.2; Windows ANGLE: ES 3.0; Linux/Mac: OpenGL 3.2 und neuer
        Assert.Null(Ausgabewahl.OhneZaun(true, 3, 2, true));
        Assert.Null(Ausgabewahl.OhneZaun(true, 3, 0, true));
        Assert.Null(Ausgabewahl.OhneZaun(false, 3, 2, true));
        Assert.Null(Ausgabewahl.OhneZaun(false, 4, 6, true));
        Assert.NotNull(Ausgabewahl.OhneZaun(true, 2, 0, true));
        Assert.NotNull(Ausgabewahl.OhneZaun(false, 3, 1, true));
        Assert.NotNull(Ausgabewahl.OhneZaun(false, 2, 1, true));
        Assert.Contains("fehlen", Ausgabewahl.OhneZaun(true, 3, 2, false), StringComparison.Ordinal);
    }

    /// <summary>Lauf 1306: alter Weg nur unter Windows (ANGLE ohne geteilten Kontext) und macOS erwartet; Linux/Android nie, Notschalter nie.</summary>
    [Fact]
    public void Erwartet_AlterWegNurWindowsUndMac()
    {
        var ohneKontext = Ausgabewahl.OhneTeilen(true, false)!;
        var ohneTeilen = Ausgabewahl.OhneTeilen(false, false)!;
        Assert.True(Ausgabewahl.AlterWegErwartet(ohneKontext, windows: true, macos: false));
        Assert.False(Ausgabewahl.AlterWegErwartet(ohneTeilen, windows: true, macos: false));
        Assert.True(Ausgabewahl.AlterWegErwartet(ohneTeilen, windows: false, macos: true));
        Assert.True(Ausgabewahl.AlterWegErwartet(ohneKontext, windows: false, macos: true));
        // Linux und Android: immer Ring
        Assert.False(Ausgabewahl.AlterWegErwartet(ohneKontext, windows: false, macos: false));
        Assert.False(Ausgabewahl.AlterWegErwartet(ohneTeilen, windows: false, macos: false));
        // Notschalter, Zaun oder Fehler sind nirgends erwartet
        foreach (var grund in new[] { "Notschalter LERNPLATTFORM_3D_KOPIE=1", Ausgabewahl.OhneZaun(true, 2, 0, true)!, "Fehler beim Bildschirm: x", "" })
        {
            Assert.False(Ausgabewahl.AlterWegErwartet(grund, windows: true, macos: true));
        }
    }
}
