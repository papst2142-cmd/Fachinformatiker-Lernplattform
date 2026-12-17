using Lernplattform.GodotTeil;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung GU-07 (Nico 17.12.2026 21:43 MEZ): die Umbau-Karte darf den Kartonstapel nie verdecken (<see cref="UmbauLage"/>). Gemessen wird
/// die Ueberdeckung der Karte mit dem Umriss des Stapels im Bild, in Bildpunkten; sie muss 0 sein. Reihenfolge: darueber, darunter,
/// links, rechts, immer im freien Bereich.
/// </summary>
public sealed class GodotUmbauLageTests
{
    private const double B = 1280, H = 720, FreiOben = 52, FreiUnten = 76;
    private static readonly (double, double) Karte = (278, 86);

    private static BildRechteck KarteBei((double X, double Y) l) => new(l.X, l.Y, Karte.Item1, Karte.Item2);

    private static (BildRechteck Karte, double Schnitt) Setzen(BildRechteck? stapel)
    {
        var k = KarteBei(UmbauLage.Lage(B, H, FreiOben, FreiUnten, Karte, stapel));
        Assert.True(k.Links >= UmbauLage.Rand && k.Rechts <= B - UmbauLage.Rand, $"Karte {k} ausserhalb links/rechts");
        Assert.True(k.Oben >= FreiOben + UmbauLage.Rand && k.Unten <= H - FreiUnten - UmbauLage.Rand, $"Karte {k} ausserhalb des freien Bereichs");
        return (k, stapel is { } s ? k.Schnitt(s) : 0);
    }

    /// <summary>Gemessen im echten Godot-Spiel (Foto-Werkzeug, Umriss = Rechteck um die 8 Ecken des Stapels): erstes Betreten und Gehen im Raum.</summary>
    public static TheoryData<string, double, double, double, double> ImSpiel => new()
    {
        { "1_erstes_betreten", 958, 73, 191, 163 },
        { "beim_gehen", 930, 107, 191, 166 },
        { "links_im_bild", 329, 112, 166, 166 },
        { "mitte_oben", 577, 70, 136, 163 },
        { "ganz_oben_links", 253, 43, 169, 161 },
    };

    [Theory]
    [MemberData(nameof(ImSpiel))]
    public void Gemessen_KeineUeberdeckung(string blick, double l, double o, double b, double h)
    {
        var (karte, schnitt) = Setzen(new BildRechteck(l, o, b, h));
        Assert.True(schnitt == 0, $"{blick}: Karte {karte} ueberdeckt den Stapel um {schnitt} Bildpunkte");
    }

    [Fact]
    public void Reihenfolge_Darueber_Darunter_Links_Rechts()
    {
        // Stapel unten in der Mitte: darueber
        var (k, s) = Setzen(new BildRechteck(560, 480, 160, 140));
        Assert.Equal(0, s);
        Assert.True(k.Unten <= 480, $"darueber erwartet: {k}");
        // Stapel oben: darunter (darueber passt nicht unter die Kopfzeile)
        (k, s) = Setzen(new BildRechteck(560, 60, 160, 140));
        Assert.Equal(0, s);
        Assert.True(k.Oben >= 200, $"darunter erwartet: {k}");
        // Stapel hoch am rechten Rand (weder darueber noch darunter frei): links daneben
        (k, s) = Setzen(new BildRechteck(1000, 70, 200, 560));
        Assert.Equal(0, s);
        Assert.True(k.Rechts <= 1000, $"links erwartet: {k}");
        // Stapel hoch am linken Rand: rechts daneben
        (k, s) = Setzen(new BildRechteck(60, 70, 200, 560));
        Assert.Equal(0, s);
        Assert.True(k.Links >= 260, $"rechts erwartet: {k}");
    }

    [Fact]
    public void StapelNichtImBild_ObenInDerMitte()
    {
        var (k, _) = Setzen(null);
        Assert.Equal((B - Karte.Item1) / 2, k.Links, 6);
        Assert.Equal(FreiOben + UmbauLage.Abstand, k.Oben, 6);
        var (k2, _) = Setzen(new BildRechteck(-400, 100, 200, 200));
        Assert.Equal(k, k2);
    }

    /// <summary>Viele Lagen des Stapels im ganzen Bild (Raster): nie eine Ueberdeckung, solange eine Seite Platz hat.</summary>
    [Fact]
    public void Raster_UeberallOhneUeberdeckung()
    {
        var fehler = new List<string>();
        for (var x = -100.0; x <= B; x += 40)
        {
            for (var y = 0.0; y <= H; y += 40)
            {
                var stapel = new BildRechteck(x, y, 180, 160);
                var (k, s) = Setzen(stapel);
                if (s > 0)
                {
                    fehler.Add($"{stapel} -> {k}: {s}");
                }
            }
        }
        Assert.True(fehler.Count == 0, string.Join("\n", fehler.Take(10)));
    }

    /// <summary>Gegenprobe: die alte Regel (Karte am Punkt 1,6 m ueber der Stapelmitte, an den freien Bereich geklemmt) ueberdeckt im Blick
    /// 1_erstes_betreten den Stapel (Karte gemessen von Chat: 928-1204 / 70-155).</summary>
    [Fact]
    public void Gegenprobe_AlteRegel_Ueberdeckt()
    {
        var stapel = new BildRechteck(958, 73, 191, 163);
        var alt = new BildRechteck(928, 70, 276, 85);
        Assert.True(alt.Schnitt(stapel) > 10_000, $"alte Regel: {alt.Schnitt(stapel)}");
        // alte Rechnung nachgestellt: Punkt 1,6 m ueber der Mitte liegt oben im Bild (1066/108), Karte darueber, dann geklemmt
        var oben = Math.Clamp(108 - 86 - 8, FreiOben + 4, H - FreiUnten - 86 - 4);
        Assert.True(new BildRechteck(1066 - 139, oben, 278, 86).Schnitt(stapel) > 0);
        Assert.Equal(0, Setzen(stapel).Schnitt);
    }
}
