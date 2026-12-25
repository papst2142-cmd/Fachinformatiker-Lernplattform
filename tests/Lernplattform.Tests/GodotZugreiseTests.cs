using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.0 (Weisung GU-45b Punkt 1 = a, Nico: „jede heute erreichbare Paket-Stadt per Zug hin und zurueck“): der Spielkern des
/// Godot-Spiels faehrt mit dem Zug in die Paket-Stadt <c>probe_quests</c> und zurueck. Nach jeder Fahrt oeffnet er den Spielstand
/// neu (wie Haupt nach dem Umsteigen) und spielt in der Stadt, in der die Figur ist (Daten aus der Paket-Datei mit derselben
/// Pruefung wie die App). Fehlt das Paket, spielt er wie die App in Stadt 1 mit „Paket fehlt“ und ohne Schritt. Dazu Uebergabe und
/// Rueckgabe des Fahrplans hin und zurueck. Die Runde im echten Godot-Prozess prueft <c>--zugreise-probe</c> (Bilder an Chat).
/// </summary>
public sealed class GodotZugreiseTests
{
    private const string Kennung = PaketeImRepoTests.ProbeQuests;
    private const string Name = "Probe: Stadt mit Aufträgen";

    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static readonly Lazy<SpielGrundlage.Daten> Grundlage = new(() => SpielGrundlage.Laden(Lesen));

    private static string PaketDatei => Path.Combine(Pfade.Wurzel, "pakete", Kennung, "stadt.fistadt");

    private static SpielGrundlage.Daten? Von(string? k) =>
        k is null ? Grundlage.Value : k == Kennung ? SpielGrundlage.PaketStadt(Lesen, File.ReadAllBytes(PaketDatei), k, Name, Grundlage.Value) : null;

    /// <summary>Weisung GU-45bs (H1): das Arkadeviertel aus <c>pakete/arkadeviertel</c>.</summary>
    private const string Arkade = "arkadeviertel";
    private const string ArkadeName = "Arkadeviertel";

    private static SpielGrundlage.Daten? VonArkade(string? k) =>
        k is null ? Grundlage.Value
        : k == Arkade ? SpielGrundlage.PaketStadt(Lesen, File.ReadAllBytes(Path.Combine(Pfade.Wurzel, "pakete", Arkade, "stadt.fistadt")), k, ArkadeName, Grundlage.Value)
        : null;

    private static void Laufen(SpielAnbindung a)
    {
        var bilder = 0;
        while (a.Takt(1 / 30.0, 0, 0, 0))
        {
            Assert.True(++bilder < 30 * 600, "Weg endet nicht");
        }
    }

    private static readonly IReadOnlyList<FahrplanStadt> Plan = [new(null, ZugTexte.Stadt1, true), new(Kennung, Name, true)];

    private static SpielAnbindung Oeffnen(string ordner, Func<string?, SpielGrundlage.Daten?>? von = null) =>
        SpielAnbindung.Oeffnen(ordner, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren, stadtVon: von);

    private static void FigurAnlegen(string ordner)
    {
        var a = Oeffnen(ordner);
        a.Verwaltung.NeuerLauf(1);
        a.Verwaltung.Ablauf!.Profil("Nico", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } },
            Core.Spiel.Ereignisse.Normal);
        a.Beenden();
    }

    /// <summary>Zum Bahnhof gehen (ueber den Takt wie im Spiel) und mit dem Zug fahren; danach alles geschrieben.</summary>
    private static void Fahren(SpielAnbindung a, string ziel, string name, IReadOnlyList<FahrplanStadt>? plan = null)
    {
        var spiel = a.Spiel!;
        spiel.Fahrplan = () => plan ?? Plan;
        if (!spiel.AmBahnhof)
        {
            Assert.Contains(spiel.GeheZu(Stadt.Bahnhof), new[] { StadtGrund.Ok, StadtGrund.SchonDa });
            var bilder = 0;
            while (a.Takt(1 / 30.0, 0, 0, 0))
            {
                Assert.True(++bilder < 30 * 600, "Weg endet nicht");
            }
        }
        spiel.FahrplanNeu();
        Assert.True(spiel.AmBahnhof);
        Assert.Contains(spiel.Knoepfe, k => k.Aktion == StadtSpiel.AktionZug + ziel);
        Assert.Equal(StadtGrund.Ok, spiel.ZugFahren(ziel, name));
        a.Beenden();
    }

    private static int Fahrten(string ordner)
    {
        using var v = new Lernstand(Path.Combine(ordner, Lernstand.DateiName)).Verbindung();
        using var b = v.CreateCommand();
        b.CommandText = "SELECT COUNT(*) FROM spiel_ereignisse WHERE typ = $t";
        b.Parameters.AddWithValue("$t", Core.Spiel.Ereignisse.ZugGefahren);
        return Convert.ToInt32(b.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    [Fact]
    public void PaketStadt_HinUndZurueck_SpieltJeweilsInDerStadtDerFigur()
    {
        using var ordner = new TempOrdner();
        FigurAnlegen(ordner.Pfad);
        var a = Oeffnen(ordner.Pfad, Von);
        Assert.Null(a.Spiel!.Stadt.Kennung);
        Assert.Same(Grundlage.Value, a.Daten);
        Fahren(a, Kennung, Name);
        Assert.Equal(1, Fahrten(ordner.Pfad));

        // neu geoeffnet (wie Haupt nach dem Umsteigen): gespielt wird in der Paket-Stadt mit ihren Daten
        var dort = Oeffnen(ordner.Pfad, Von);
        Assert.Null(dort.NurAnsehen);
        Assert.Equal(Kennung, dort.Spiel!.Stadt.Kennung);
        Assert.Equal(Kennung, dort.StadtDerFigur);
        Assert.NotSame(Grundlage.Value, dort.Daten);
        Assert.False(dort.Spiel.InAndererStadt);
        Assert.Null(dort.Fehlt);
        Fahren(dort, StadtSpiel.ZugStadt1, ZugTexte.Stadt1);
        Assert.Equal(2, Fahrten(ordner.Pfad));

        // zurueck in Stadt 1
        var zurueck = Oeffnen(ordner.Pfad, Von);
        Assert.Null(zurueck.Spiel!.Stadt.Kennung);
        Assert.Equal(Stadt.Bahnhof, zurueck.Spiel.Jetzt.Ort);
        Assert.Null(zurueck.StadtDerFigur);
        zurueck.Beenden();
        Assert.Equal(2, Fahrten(ordner.Pfad));
    }

    /// <summary>
    /// Weisung GU-45bs (H1, Abnahmesatz 2 und 4): mit dem Zug ins Arkadeviertel, dort in die Arkadehalle (eigener Innenraum mit
    /// den Automaten, Zeile der Halle, kein Laden), wieder hinaus und mit dem Zug zurueck in Stadt 1.
    /// </summary>
    [Fact]
    public void Arkadeviertel_HinHalleBetretenUndZurueck()
    {
        IReadOnlyList<FahrplanStadt> plan = [new(null, ZugTexte.Stadt1, true), new(Arkade, ArkadeName, true)];
        using var ordner = new TempOrdner();
        FigurAnlegen(ordner.Pfad);
        Fahren(Oeffnen(ordner.Pfad, VonArkade), Arkade, ArkadeName, plan);

        var dort = Oeffnen(ordner.Pfad, VonArkade);
        var spiel = dort.Spiel!;
        Assert.Equal(Arkade, spiel.Stadt.Kennung);
        Assert.True(spiel.HatInnenraum(SpielKern.Arkadehalle));
        Assert.False(spiel.HatInnenraum(Stadt.Bahnhof));
        Assert.Equal(StadtGrund.Ok, spiel.GeheZu(SpielKern.Arkadehalle));
        Laufen(dort);
        Assert.True(spiel.KannBetreten, "Ort " + spiel.Jetzt.Ort + ", Zeile " + spiel.Zeile);
        Assert.True(spiel.Betreten());
        Assert.True(spiel.ImInnenraum);
        Assert.Equal(SpielKern.Arkadehalle, spiel.Innen!.Ort);
        // eigener Innenraum: die Spielhalle mit 18 Automaten (Vorlage im Werkzeug), keine Ware, Text der Halle
        var raeume = (List<object?>)spiel.Innen.Gebaeude["raeume"]!;
        Assert.Equal(18, raeume.OfType<PyObjekt>().SelectMany(r => (List<object?>)r["deko"]!).OfType<PyObjekt>().Count(d => Py.Gleich(d["typ"], "automat")));
        Assert.Null(spiel.Innen.WareBei(1.1, 0.6));
        Assert.Contains(Innenraum.ArkadeText, spiel.Zeile, StringComparison.Ordinal);

        Fahren(dort, StadtSpiel.ZugStadt1, ZugTexte.Stadt1, plan);
        var zurueck = Oeffnen(ordner.Pfad, VonArkade);
        Assert.Null(zurueck.Spiel!.Stadt.Kennung);
        Assert.Equal(Stadt.Bahnhof, zurueck.Spiel.Jetzt.Ort);
        zurueck.Beenden();
        Assert.Equal(2, Fahrten(ordner.Pfad));
    }

    [Fact]
    public void PaketFehlt_Stadt1MitHinweis_OhneSchritt_OhneWegNurAnsehen()
    {
        using var ordner = new TempOrdner();
        FigurAnlegen(ordner.Pfad);
        Fahren(Oeffnen(ordner.Pfad, Von), Kennung, Name);

        // Paket hier nicht da (zweites Geraet): Stadt 1, Hinweis und nur „Paket laden“ wie die App, kein Schritt
        var ohne = Oeffnen(ordner.Pfad, k => k is null ? Grundlage.Value : null);
        Assert.Equal((Kennung, Name), ohne.Fehlt);
        Assert.Null(ohne.Spiel!.Stadt.Kennung);
        Assert.True(ohne.Spiel.InAndererStadt);
        Assert.Equal([(StadtSpiel.AktionPaketLaden + Kennung, ZugTexte.PaketLaden)], ohne.Spiel.Knoepfe);
        Assert.Equal(StadtGrund.AndereStadt, ohne.Spiel.GeheZu("moebelhaus"));
        ohne.Beenden();

        // ohne Weg zu den Daten (Proben, Tests wie bisher): nur ansehen mit Grund
        var ansehen = Oeffnen(ordner.Pfad);
        Assert.Null(ansehen.Spiel);
        Assert.Equal(SpielAnbindung.GrundPaketStadt, ansehen.NurAnsehen);
        Assert.Equal(Kennung, ansehen.StadtDerFigur);
        Assert.Equal(1, Fahrten(ordner.Pfad));
    }

    [Fact]
    public void Uebergabe_FahrplanUndPaketStaedte_Rueckgabe_Knopf_HinUndZurueck()
    {
        var u = new Uebergabe("mittel", "2026-12-21", "PC", "1.67.0")
        {
            Fahrplan = [new(null, ZugTexte.Stadt1, true, (StadtSpiel.AktionPaketSuchen, ZugTexte.Suchen)), new(Kennung, Name, true),
                new("probe_fehlt", "Lindenau", false, (StadtSpiel.AktionPaketLaden + "probe_fehlt", "Lindenau: Paket fehlt – Laden"), "Hinweis")],
            PaketStaedte = [new PaketStadtDatei(Kennung, Name, 3, "/a/b/stadt.fistadt")],
            FahrplanZeile = "Lindenau geladen.",
        };
        var zurueck = Uebergabe.Lesen(u.Json())!;
        Assert.Equal(u, zurueck);
        Assert.Equal(u.Fahrplan, zurueck.Fahrplan);
        Assert.Equal(u.PaketStaedte, zurueck.PaketStaedte);
        Assert.Equal("Lindenau geladen.", zurueck.FahrplanZeile);
        // ohne Fahrplan wie bisher (keine Schluessel)
        var leer = new Uebergabe("mittel", "2026-12-21", "PC", "1.67.0");
        Assert.DoesNotContain("fahrplan", leer.Json(), StringComparison.Ordinal);
        Assert.Empty(Uebergabe.Lesen(leer.Json())!.Fahrplan);

        var r = new Rueckgabe("Vulkan", 1, 2, 3, 4, "fahrplan") { FahrplanKnopf = StadtSpiel.AktionPaketLaden + "probe_fehlt" };
        Assert.Equal(StadtSpiel.AktionPaketLaden + "probe_fehlt", Rueckgabe.Lesen(r.Json())!.FahrplanKnopf);
        Assert.Null(Rueckgabe.Lesen(new Rueckgabe("Vulkan", 1, 2, 3, 4, "zurueck").Json())!.FahrplanKnopf);
    }
}
