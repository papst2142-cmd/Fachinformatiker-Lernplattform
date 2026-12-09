using Lernplattform.Core.Daten;
using Lernplattform.Core.Lernen;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung L-46 Frage 3a: Notizblock und Fortschritt rechnen beim erneuten Zeigen nur neu, wenn sich der
/// Lernstand geaendert hat. Der Stempel muss jede gespeicherte Aenderung sehen (auch schnell hintereinander
/// und bei gleicher Dateilaenge) und darf sich durch blosses Lesen nicht aendern.
/// </summary>
public sealed class LernstandStempelTests
{
    private static bool Karte(Lernstand lernstand, string frage, int richtig) =>
        lernstand.Schreiben("INSERT INTO card_events (timestamp, category, question, mode, correct, uid) VALUES ($t, $c, $q, $m, $k, $u)",
            ("$t", "2026-12-09 10:00:00"), ("$c", "Netzwerk & Protokolle"), ("$q", frage), ("$m", "karte"), ("$k", richtig), ("$u", Guid.NewGuid().ToString()));

    [Fact]
    public void Lesen_AendertDenStempelNicht()
    {
        using var ordner = new TempOrdner();
        var pfad = Path.Combine(ordner.Pfad, Lernstand.DateiName);
        var lernstand = new Lernstand(pfad);
        Assert.True(Karte(lernstand, "Frage 1?", 1));
        var vorher = LernstandStempel.Lesen(pfad);
        _ = Antwortbuch.Lesen(lernstand);
        _ = lernstand.Abfragen("SELECT count(*) FROM card_events");
        Assert.Equal(vorher, LernstandStempel.Lesen(pfad));
    }

    [Fact]
    public void JedesSpeichern_GibtNeuenStempel_AuchSchnellHintereinander()
    {
        using var ordner = new TempOrdner();
        var pfad = Path.Combine(ordner.Pfad, Lernstand.DateiName);
        var lernstand = new Lernstand(pfad);
        var gesehen = new HashSet<LernstandStempel> { LernstandStempel.Lesen(pfad) };
        for (var i = 0; i < 20; i++)
        {
            Assert.True(Karte(lernstand, $"Frage {i}?", i % 2));
            Assert.True(gesehen.Add(LernstandStempel.Lesen(pfad)), $"Speichern {i} ohne neuen Stempel");
        }
    }

    [Fact]
    public void AenderungOhneNeueZeile_GibtNeuenStempel()
    {
        // gleiche Dateilaenge, gleiche Zeilenzahl: nur der Aenderungszaehler im Kopf zeigt es
        using var ordner = new TempOrdner();
        var pfad = Path.Combine(ordner.Pfad, Lernstand.DateiName);
        var lernstand = new Lernstand(pfad);
        Assert.True(Karte(lernstand, "Frage?", 0));
        var vorher = LernstandStempel.Lesen(pfad);
        Assert.True(lernstand.Schreiben("UPDATE card_events SET correct = 1"));
        var nachher = LernstandStempel.Lesen(pfad);
        Assert.Equal(vorher.Laenge, nachher.Laenge);
        Assert.NotEqual(vorher.Zaehler, nachher.Zaehler);
        Assert.NotEqual(vorher, nachher);
    }

    [Fact]
    public void FehlendeDatei_IstNieGleich()
    {
        using var ordner = new TempOrdner();
        var pfad = Path.Combine(ordner.Pfad, "fehlt.db");
        Assert.NotEqual(LernstandStempel.Lesen(pfad), LernstandStempel.Lesen(pfad));
    }

    [Fact]
    public void Seiten_RechnenNurBeiNeuemStand_Quelltext()
    {
        // Unit-Tests uebersetzen die App nicht: die Seiten muessen den Stempel vor dem Lesen nehmen und vergleichen
        var wurzel = Pfade.Wurzel;
        var notiz = File.ReadAllText(Path.Combine(wurzel, "src/Lernplattform.App/Views/NotizblockSeite.cs"));
        Assert.Contains("LernstandStempel.Lesen(Zustand.Lernstand.Pfad)", notiz);
        Assert.Contains("if (stand == _stand)", notiz);
        var fortschritt = File.ReadAllText(Path.Combine(wurzel, "src/Lernplattform.App/Views/FortschrittSeite.cs"));
        Assert.Contains("LernstandStempel.Lesen(Pfad), Zustand.Werte, DateOnly.FromDateTime(DateTime.Now)", fortschritt);
        Assert.Contains("_stand = Stand();   // vor dem Lesen", fortschritt);
        var haupt = File.ReadAllText(Path.Combine(wurzel, "src/Lernplattform.App/Views/MainView.axaml.cs"));
        Assert.Contains("fortschritt.Gezeigt();", haupt);
    }
}
