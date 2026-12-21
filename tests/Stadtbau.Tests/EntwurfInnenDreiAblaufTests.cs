using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Xunit;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.83.0 Schritt 2/3 (Weisung P12-999/1007): die Auswertung von Maus und Finger im Editor „Gebäude entwerfen“
/// (<see cref="EntwurfDreiAblauf"/>) und im Innenraum in 3D (<see cref="InnenDreiAblauf"/>) steht ohne Oberflaeche in Stadtbau.Core
/// (alte Avalonia-Ansicht und Godot-Werkzeug rufen dieselbe). Je Geste: derselbe Entwurf bzw. Grundriss wie der Schritt ueber
/// <see cref="EntwurfAblauf"/> bzw. <see cref="InnenAblauf"/> an der Stelle unter dem Bildpunkt (bytegleich), Gegenprobe mit anderer
/// Stelle; Kamera-Gesten aendern nichts. Dazu der Waechter, dass die alten Ebenen keine Gesten mehr selbst auswerten (mit Gegenprobe).
/// </summary>
public class EntwurfInnenDreiAblaufTests
{
    private const string Tuer = Bauteile.Praefix + "building-door";

    private const float Breite = 800, Hoehe = 600;

    // ---- Entwurf --------------------------------------------------------------------------------------------------------------

    private sealed class EntwurfBild : IEntwurfBild
    {
        public Kamera? Kamera { get; } = new(EntwurfAnsicht3D.Groesse / 2f, EntwurfAnsicht3D.Groesse / 2f, 14);

        public float Breite => EntwurfInnenDreiAblaufTests.Breite;

        public float Hoehe => EntwurfInnenDreiAblaufTests.Hoehe;

        public IReadOnlyList<StadtbauFund> Funde => [];

        public int Bilder { get; private set; }

        public List<string> Meldungen { get; } = [];

        public void AnfordernBild() => Bilder++;

        public void NeuZeichnen()
        {
        }

        public void Melden(string text) => Meldungen.Add(text);
    }

    private static (EntwurfDreiAblauf Drei, EntwurfBild Bild) NeuEntwurf()
    {
        var b = new EntwurfBild();
        return (new EntwurfDreiAblauf(new EntwurfAblauf(new Entwurf()), b), b);
    }

    private static string Text(Entwurf e) => PythonJson.Text(e.Daten(), true);

    private static void Klick(EntwurfDreiAblauf d, double x, double y)
    {
        d.Bewegen(1, x, y, maus: true);
        d.Druecken(new DreiAblauf.Druck(1, x, y, Maus: true));
        d.Loslassen(1);
    }

    [Fact]
    public void Entwurf_Klick_GleichDemSchrittAmFeld()
    {
        var (d, _) = NeuEntwurf();
        d.Ablauf.TeilSetzen(Tuer);
        var feld = d.FeldAn(new Punkt(400, 300));
        Assert.NotNull(feld);
        Klick(d, 400, 300);
        Assert.Single(d.Ablauf.Entwurf.Teile);
        var soll = new EntwurfAblauf(new Entwurf());
        soll.TeilSetzen(Tuer);
        soll.SetzenAn(feld.Value.X, feld.Value.Y);
        Assert.Equal(Text(soll.Entwurf), Text(d.Ablauf.Entwurf));
        // Gegenprobe: an einem anderen Feld gesetzt ist es ein anderer Entwurf
        var anders = new EntwurfAblauf(new Entwurf());
        anders.TeilSetzen(Tuer);
        anders.SetzenAn(feld.Value.X + 1, feld.Value.Y);
        Assert.NotEqual(Text(anders.Entwurf), Text(d.Ablauf.Entwurf));
    }

    [Fact]
    public void Entwurf_KameraGesten_AendernDenEntwurfNicht()
    {
        var (d, bild) = NeuEntwurf();
        var vorher = Text(d.Ablauf.Entwurf);
        var k = bild.Kamera!;
        var (drehung, abstand) = (k.Drehung, k.Abstand);
        d.Druecken(new DreiAblauf.Druck(1, 400, 300, Maus: true, Links: false, Rechts: true));
        d.Bewegen(1, 470, 320, maus: true);
        d.Loslassen(1);
        d.Rad(2);
        Assert.NotEqual(drehung, k.Drehung);
        Assert.NotEqual(abstand, k.Abstand);
        Assert.True(bild.Bilder > 0);
        Assert.Equal(vorher, Text(d.Ablauf.Entwurf));
        // Gegenprobe: ein Klick mit gewaehltem Teil aendert ihn
        d.Ablauf.TeilSetzen(Tuer);
        Klick(d, 400, 300);
        Assert.NotEqual(vorher, Text(d.Ablauf.Entwurf));
    }

    // ---- Innenraum ------------------------------------------------------------------------------------------------------------

    private const string Ort = "elektromarkt";

    private sealed class InnenBild : IInnenBild
    {
        public Kamera? Kamera { get; } = new(6, 5, 16);

        public float Breite => EntwurfInnenDreiAblaufTests.Breite;

        public float Hoehe => EntwurfInnenDreiAblaufTests.Hoehe;

        public Innenraum? Innen => null;

        public int Bilder { get; private set; }

        public void AnfordernBild() => Bilder++;

        public void NeuZeichnen()
        {
        }

        public void FigurTippen(double x, double y) => throw new InvalidOperationException("keine Figur");
    }

    private static Projekt Markt() => Projekt.Neu("Innen drei", Daten.Spiel, Daten.NeueAblage(), Ort);

    private static string Innen(Projekt p) => PythonJson.Text(p.Grundriss(Ort), sortiert: true);

    private static (InnenDreiAblauf Drei, InnenBild Bild, Projekt Projekt) NeuInnen()
    {
        var p = Markt();
        var g = new InnenAblauf();
        g.Zeigen(p, Ort);
        var b = new InnenBild();
        return (new InnenDreiAblauf(g, b), b, p);
    }

    /// <summary>Erster Bildpunkt (Raster 12), unter dem der Boden in einem Raum liegt und das Setzen ueber den Grundriss gelingt.</summary>
    private static (Punkt Bildpunkt, System.Numerics.Vector2 Boden) FreieStelle(InnenBild b, string typ)
    {
        for (var y = 60.0; y < Hoehe - 60; y += 12)
        {
            for (var x = 80.0; x < Breite - 80; x += 12)
            {
                if (b.Kamera!.Boden((float)x, (float)y, Breite, Hoehe) is not { } boden)
                {
                    continue;
                }
                var probe = Markt();
                var g = new InnenAblauf();
                g.Zeigen(probe, Ort);
                g.SetzenTyp = typ;
                if (Bearbeitung.BereichBei(probe.Grundriss(Ort), boden.X, boden.Y) is not null && g.SetzenAn(boden.X, boden.Y) is not null)
                {
                    return (new Punkt(x, y), boden);
                }
            }
        }
        throw new InvalidOperationException("keine freie Stelle im Bild");
    }

    [Fact]
    public void Innen_Klick_GleichDemSchrittAmBoden()
    {
        var (d, bild, p) = NeuInnen();
        var (punkt, boden) = FreieStelle(bild, "pflanze");
        d.Grund.SetzenTyp = "pflanze";
        d.Druecken(new DreiAblauf.Druck(1, punkt.X, punkt.Y, Maus: true));
        d.Loslassen(1);
        Assert.NotNull(d.Grund.Auswahl);
        var soll = Markt();
        var g = new InnenAblauf();
        g.Zeigen(soll, Ort);
        g.SetzenTyp = "pflanze";
        g.SetzenAn(boden.X, boden.Y);
        Assert.Equal(Innen(soll), Innen(p));
        // Gegenprobe: ohne Klick ist es der alte Grundriss
        Assert.NotEqual(Innen(Markt()), Innen(p));
    }

    [Fact]
    public void Innen_KameraGesten_AendernDenRaumNicht()
    {
        var (d, bild, p) = NeuInnen();
        var vorher = Innen(p);
        var k = bild.Kamera!;
        var (drehung, abstand) = (k.Drehung, k.Abstand);
        d.Druecken(new DreiAblauf.Druck(1, 400, 300, Maus: true, Links: false, Rechts: true));
        d.Bewegen(1, 470, 320, maus: true);
        d.Loslassen(1);
        d.Rad(2);
        Assert.NotEqual(drehung, k.Drehung);
        Assert.NotEqual(abstand, k.Abstand);
        Assert.True(bild.Bilder > 0);
        Assert.Equal(vorher, Innen(p));
        // Gegenprobe: ein Klick mit gewaehltem Stueck aendert ihn
        var (punkt, _) = FreieStelle(bild, "pflanze");
        d.Grund.SetzenTyp = "pflanze";
        d.Druecken(new DreiAblauf.Druck(1, punkt.X, punkt.Y, Maus: true));
        d.Loslassen(1);
        Assert.NotEqual(vorher, Innen(p));
    }

    // ---- Waechter: die alten Ebenen werten keine Gesten mehr selbst aus ----------------------------------------------------------

    [Fact]
    public void EntwurfUndInnenEbene_WertenKeineGestenSelbstAus()
    {
        var ordner = Path.Combine(Daten.Wurzel, "src", "Stadtbau.App", "Oberflaeche");
        foreach (var f in new[] { "EntwurfBedienung.cs", "InnenDreiBedienung.cs" })
        {
            var zeilen = File.ReadAllLines(Path.Combine(ordner, f)).Where(z => !z.TrimStart().StartsWith("//", StringComparison.Ordinal));
            Assert.Empty(zeilen.Where(z => DreiAblaufTests.Selbst.IsMatch(z)).Select(z => f + ": " + z.Trim()));
        }
        // Gegenprobe: eine Zeile, die die Geste selbst auswertet, erkennt der Waechter; das Weiterreichen nicht
        Assert.Matches(DreiAblaufTests.Selbst, "        Anwenden(_geste.Druecken(e.Pointer.Id, p.X, p.Y, true));");
        Assert.DoesNotMatch(DreiAblaufTests.Selbst, "        Ablauf.Loslassen(e.Pointer.Id);");
    }
}
