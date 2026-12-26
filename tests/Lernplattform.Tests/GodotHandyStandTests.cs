using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using M = Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.10 (Weisung GU-45bv Punkt 9): das Spiel-Handy bleibt gebaut und baut einen Teil nur neu, wenn sich sein Stand
/// (<see cref="HandyStand"/>) geaendert hat. Gleicher Stand muss gleiches Bild heissen: jede sichtbare Eigenschaft, auch tief in
/// den Kindern und der Platz im Raster, aendert den Stand; ein Baustein mit Zustand ausserhalb seiner Eigenschaften ist nie gleich.
/// </summary>
public sealed class GodotHandyStandTests
{
    private static M.Control Kasten(string titel, string text, string art = "primary", bool aktiv = true)
    {
        var stapel = new M.StackPanel { Spacing = 4 };
        stapel.Children.Add(new M.TextBlock { Text = titel, Groesse = 16, Fett = true });
        stapel.Children.Add(new M.TextBlock { Text = text, Groesse = 12, Farbe = "muted" });
        stapel.Children.Add(new M.Button { Text = "Hingehen", Art = art, IsEnabled = aktiv, Klick = () => { } });
        return new M.Border { Child = stapel, Background = "card", CornerRadius = 12, Padding = new M.Thickness(10) };
    }

    [Fact]
    public void GleicherInhalt_GleicherStand_AuchMitAnderenAktionen()
    {
        Assert.Equal(HandyStand.Von(Kasten("Auftrag", "Bring das Paket")), HandyStand.Von(Kasten("Auftrag", "Bring das Paket")));
    }

    /// <summary>Gegenprobe: jede sichtbare Aenderung (Text tief im Kind, Art des Knopfs, gesperrt, Farbe) gibt einen anderen Stand.</summary>
    [Fact]
    public void JedeSichtbareAenderung_AndererStand()
    {
        var grund = HandyStand.Von(Kasten("Auftrag", "Bring das Paket"));
        Assert.NotEqual(grund, HandyStand.Von(Kasten("Auftrag", "Bring das Paket.")));
        Assert.NotEqual(grund, HandyStand.Von(Kasten("Auftrag 2", "Bring das Paket")));
        Assert.NotEqual(grund, HandyStand.Von(Kasten("Auftrag", "Bring das Paket", art: "ghost")));
        Assert.NotEqual(grund, HandyStand.Von(Kasten("Auftrag", "Bring das Paket", aktiv: false)));
        var anders = (M.Border)Kasten("Auftrag", "Bring das Paket");
        anders.Background = "card_alt";
        Assert.NotEqual(grund, HandyStand.Von(anders));
        var verborgen = (M.Border)Kasten("Auftrag", "Bring das Paket");
        ((M.StackPanel)verborgen.Child!).Children[1].IsVisible = false;
        Assert.NotEqual(grund, HandyStand.Von(verborgen));
    }

    [Fact]
    public void PlatzImRaster_GehoertZumStand()
    {
        static M.Grid Raster(int spalte)
        {
            var g = new M.Grid();
            var t = new M.TextBlock { Text = "x" };
            g.Children.Add(t);
            M.Grid.SetColumn(t, spalte);
            return g;
        }
        Assert.Equal(HandyStand.Von(Raster(1)), HandyStand.Von(Raster(1)));
        Assert.NotEqual(HandyStand.Von(Raster(0)), HandyStand.Von(Raster(1)));
    }

    /// <summary>Figur-Bild: das Aussehen (Python-Objekt) zaehlt mit jedem Eintrag; gleiches Aussehen = gleicher Stand.</summary>
    [Fact]
    public void Figur_AussehenZaehlt()
    {
        static Lernplattform.Core.Daten.PyObjekt Aussehen(string haar) => new() { new("haar", haar), new("groesse", 1.8) };
        Assert.Equal(HandyStand.Von(new M.Avatar(Aussehen("braun"))), HandyStand.Von(new M.Avatar(Aussehen("braun"))));
        Assert.NotEqual(HandyStand.Von(new M.Avatar(Aussehen("braun"))), HandyStand.Von(new M.Avatar(Aussehen("blond"))));
    }

    /// <summary>Ein Wert unbekannter Art (etwa ein beliebiges Objekt in Tag) laesst sich nicht vergleichen: nie gleich.</summary>
    [Fact]
    public void UnbekannterWert_NieGleich()
    {
        var t = new M.TextBlock { Text = "x", Tag = new object() };
        Assert.NotEqual(HandyStand.Von(t), HandyStand.Von(t));
        Assert.StartsWith("#neu", HandyStand.NieGleich(), StringComparison.Ordinal);
    }

    [Fact]
    public void Kartenformen_JederWertZaehlt()
    {
        var f = new KarteModell.Form(KarteModell.Art.Linie, [new Vector2(1, 2), new Vector2(3, 4)], null, KarteModell.Gleis, 2f);
        Assert.Equal(HandyStand.Von([f]), HandyStand.Von([f with { Punkte = [new Vector2(1, 2), new Vector2(3, 4)] }]));
        Assert.NotEqual(HandyStand.Von([f]), HandyStand.Von([f with { Punkte = [new Vector2(1, 2), new Vector2(3, 4.1f)] }]));
        Assert.NotEqual(HandyStand.Von([f]), HandyStand.Von([f with { Breite = 3f }]));
        Assert.NotEqual(HandyStand.Von([f]), HandyStand.Von([f with { Rand = KarteModell.Wasser }]));
    }

    /// <summary>
    /// Die Karte teilt sich in Stadt (Stand des eigenen Bilds) und Ring „Du“: die letzten <see cref="KarteModell.DuAnzahl"/> Formen der
    /// Zeichnung sind genau <see cref="KarteModell.DuFormen"/>; der Stand der Stadt haengt nicht an der Stelle der Figur.
    /// </summary>
    [Fact]
    public void Karte_DuIstEigeneEbene()
    {
        using var ordner = new TempOrdner();
        var spiel = GodotP2KameraTests.SpielMitFigur(ordner.Pfad).Spiel!;
        var m = new KarteModell(spiel, Questlog.Offen(spiel));
        var alle = m.Zeichnung(436f, 1f);
        var du = m.DuFormen(436f, 1f);
        Assert.Equal(KarteModell.DuAnzahl, du.Count);
        Assert.Equal(HandyStand.Von(du), HandyStand.Von(alle.Skip(alle.Count - KarteModell.DuAnzahl)));
        var stadt = alle.Take(alle.Count - KarteModell.DuAnzahl).ToList();
        Assert.DoesNotContain(stadt, f => f.Punkte.Contains(du[0].Punkte[0]) && f.Rand == du[0].Rand);
        // dieselbe Stadt ein zweites Mal: gleicher Stand
        var nochmal = new KarteModell(spiel, Questlog.Offen(spiel)).Zeichnung(436f, 1f);
        Assert.Equal(HandyStand.Von(stadt), HandyStand.Von(nochmal.Take(nochmal.Count - KarteModell.DuAnzahl)));
    }

    /// <summary>
    /// A 1.67.10 (Fund Teil 59/60): Godot zeichnet ein CanvasItem mit Deckkraft unter 0,007 gar nicht. Der Vorbau des Handys zeichnet
    /// darum voll deckend, solange Startbild oder schwarzes Bild des Zugwechsels davor liegen, sonst durchsichtig (kein Aufblitzen);
    /// die Gegenprobe ist immer durchsichtig.
    /// </summary>
    [Fact]
    public void Vorbau_ZeichnetNurHinterDeckenderEbeneVoll()
    {
        Assert.True(HandyStand.VorbauDeckend(startbildVorn: true, zugDeckeSichtbar: false, gegenprobeDurchsichtig: false));
        Assert.True(HandyStand.VorbauDeckend(false, true, false));
        Assert.False(HandyStand.VorbauDeckend(false, false, false));
        Assert.False(HandyStand.VorbauDeckend(true, true, gegenprobeDurchsichtig: true));
        Assert.Equal(0.007f, HandyStand.GodotZeichnetNichtUnter);
    }

    /// <summary>Die Deckkraft des Vorbaus kommt nur aus <see cref="HandyStand.VorbauDeckend"/>, nie fest durchsichtig (Quelle).</summary>
    [Fact]
    public void Vorbau_DeckkraftNurUeberDieRegel()
    {
        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Haupt.SpielHud.cs"));
        Assert.DoesNotContain("f.Modulate = Colors.Transparent", quelle, StringComparison.Ordinal);
        Assert.Equal(2, quelle.Split("f.Modulate = HudVorbauDeckkraft();").Length - 1);
        Assert.Contains("HandyStand.VorbauDeckend(StartbildVorn,", quelle, StringComparison.Ordinal);
    }
}
