using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 2 Teil P2-D (Weisung GP-59, Kurzplan GP-44 C1/C3, Antwort 2b): Tueren, Betreten, Verlassen, Innenraeume und Auftraege im
/// Godot-Teil. Nicos Ziel: "im Godot-Spiel Gebaeude betreten und verlassen, drinnen herumgehen, Questgeber ansprechen und Auftraege
/// annehmen - mit demselben Spielstand wie im alten Spiel". Beleg je Punkt: dieselbe Handlungsfolge einmal ueber die Steuerung des
/// Godot-Teils (<see cref="HandlungSteuerung"/>, Taste kurz/lang, <see cref="SpielAnbindung.Takt"/> je Bild) und einmal wie die
/// bisherige Spielseite (<see cref="StadtSpiel.Handeln"/> direkt) ergibt dieselben Spielereignisse, dieselbe Lage und dieselben
/// Aufrufe an die Tafel (<see cref="StadtSpiel.Aktion"/>).
/// </summary>
public sealed class GodotP2InnenTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static readonly Lazy<SpielGrundlage.Daten> Grundlage = new(() => SpielGrundlage.Laden(Lesen));

    private static PyObjekt Aussehen() => new() { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } };

    internal static void FigurAnlegen(string ordner)
    {
        var a = SpielAnbindung.Oeffnen(ordner, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        a.Verwaltung.NeuerLauf(1);
        a.Verwaltung.Ablauf!.Profil("Nico", Aussehen(), Core.Spiel.Ereignisse.Normal);
        a.Beenden();
    }

    internal static SpielAnbindung Oeffnen(string ordner) => SpielAnbindung.Oeffnen(ordner, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);

    internal static List<string> Ereignisse(string ordner)
    {
        using var v = new Lernstand(Path.Combine(ordner, Lernstand.DateiName)).Verbindung();
        using var b = v.CreateCommand();
        b.CommandText = "SELECT typ, daten FROM spiel_ereignisse ORDER BY id";
        var liste = new List<string>();
        using var r = b.ExecuteReader();
        while (r.Read())
        {
            liste.Add(r.GetString(0) + "|" + r.GetString(1));
        }
        return liste;
    }

    internal static string Lage(StadtSpiel s) =>
        string.Create(CultureInfo.InvariantCulture, $"{s.Jetzt.Ort} {s.FlaecheId} {s.Kopfzeile} {s.FigurX:0.000} {s.FigurZ:0.000} {s.Zeile}");

    /// <summary>Ein Schritt des Rundgangs: Ort ansteuern, Punkt antippen oder Handlung (Aktion) ausfuehren.</summary>
    internal sealed record Schritt(string Art, string Wert, double X = 0, double Z = 0);

    /// <summary>Gehen bis zum Halt, je Bild wie der Godot-Teil (Takt) oder wie die App (Fortschreiten).</summary>
    internal static void Gehen(Func<bool> bild)
    {
        var bilder = 0;
        while (bild())
        {
            Assert.True(++bilder < 30 * 600, "Weg endet nicht");
        }
    }

    /// <summary>Godot-Weg: den Rundgang ausfuehren und jeden Schritt aufschreiben (Handlungen ueber die Taste).</summary>
    internal static List<Schritt> RundgangGodot(SpielAnbindung a, List<string> aktionen, Func<StadtSpiel, HandlungSteuerung, List<Schritt>, bool> drinnen)
    {
        var spiel = a.Spiel!;
        var h = new HandlungSteuerung(a);
        spiel.Aktion += aktionen.Add;
        var schritte = new List<Schritt>();
        foreach (var ort in spiel.Szene.Orte.Where(o => o.Id != spiel.Jetzt.Ort && spiel.HatInnenraum(o.Id)).Select(o => o.Id).ToList())
        {
            if (spiel.GeheZu(ort) != StadtGrund.Ok)
            {
                continue;
            }
            schritte.Add(new Schritt("ort", ort));
            Gehen(() => a.Takt(1 / 30.0, 0, 0, 0));
            if (h.Haupt is not { Aktion: StadtSpiel.HandlungBetreten })
            {
                continue;
            }
            // Taste kurz = Haupthandlung (Hineingehen)
            h.TasteRunter(10);
            Assert.True(h.TasteHoch(10.1));
            schritte.Add(new Schritt("handlung", StadtSpiel.HandlungBetreten));
            Assert.True(spiel.ImInnenraum);
            if (drinnen(spiel, h, schritte))
            {
                return schritte;
            }
        }
        Assert.Fail("kein offener Ort mit Innenraum erreicht");
        return schritte;
    }

    /// <summary>Drinnen zum Ausgang gehen (Mitte der Tueroeffnung in der Westwand antippen), falls „Zur Stadt“ noch fehlt.</summary>
    internal static void ZumAusgang(StadtSpiel spiel, List<Schritt> liste, Func<bool> bild)
    {
        if (spiel.Handlungen.Any(k => k.Aktion == StadtSpiel.HandlungZurStadt))
        {
            return;
        }
        var (von, bis) = spiel.Innen!.Ausgang!.Value;
        var (x, z) = (0.6f, (von + bis) / 2);
        Assert.True(spiel.GeheZu(x, z));
        liste.Add(new Schritt("tippen", "", x, z));
        Gehen(bild);
    }

    /// <summary>App-Weg: dieselben Schritte wie die bisherige Spielseite (StadtSpiel direkt, Handeln wie HandlungAusfuehren).</summary>
    internal static void RundgangApp(StadtSpiel spiel, IEnumerable<Schritt> schritte)
    {
        foreach (var s in schritte)
        {
            switch (s.Art)
            {
                case "ort":
                    Assert.Equal(StadtGrund.Ok, spiel.GeheZu(s.Wert));
                    break;
                case "tippen":
                    Assert.True(spiel.GeheZu(s.X, s.Z));
                    break;
                default:
                    Assert.True(spiel.Handeln(s.Wert), s.Wert);
                    break;
            }
            Gehen(() => spiel.Fortschreiten(1 / 30.0));
        }
    }

    /// <summary>Die App mit eigener Verwaltung und Schlange wie SpielSitzung.</summary>
    internal static (StadtSpiel Spiel, Spielschlange Schlange) App(string ordner)
    {
        var g = Grundlage.Value;
        var schlange = new Spielschlange();
        var verwaltung = new Spielverwaltung(new LernstandSchreiber(new Lernstand(Path.Combine(ordner, Lernstand.DateiName))), "PC",
            g.Stadt.Inhalt, sperre: Vorgaenge.Sperren, schlange: schlange);
        return (new StadtSpiel(g.Stadt, verwaltung.Ablauf!, g.Grafik, g.Innenraeume, g.Geschaefte, g.Feste), schlange);
    }

    /// <summary>
    /// D1/D2: Hineingehen mit der Taste (kurz), drinnen zum Ausgang gehen, „Zur Stadt“ aus der Auswahl (Taste lang). Gleiche
    /// Ereignisse und Lage wie die bisherige Spielseite; drinnen liefert die Ansicht Boden, Waende und Personen des Kerns.
    /// </summary>
    [Fact]
    public void Betreten_Verlassen_GleicheEreignisseWieBisherigeSpielseite_InnenraumAusDemKern()
    {
        using var godot = new TempOrdner();
        using var app = new TempOrdner();
        FigurAnlegen(godot.Pfad);
        FigurAnlegen(app.Pfad);

        var a = Oeffnen(godot.Pfad);
        var aktionenGodot = new List<string>();
        string? lageDrinnen = null;
        var schritte = RundgangGodot(a, aktionenGodot, (spiel, h, liste) =>
        {
            var ansicht = InnenAnsicht.Fuer(spiel)!;
            Assert.Equal(spiel.FlaecheId, ansicht.Ansicht);
            Assert.NotEmpty(ansicht.Grund().Indizes);
            Assert.Equal(spiel.Innen!.Waende.Count, ansicht.Waende().Count());
            Assert.Equal(spiel.Innen.Personen.Count, ansicht.Personen(spiel.FigurX, spiel.FigurZ).Count);
            // von oben: mindestens eine Wand vor der Kamera halb durchsichtig, in der Ich-Sicht keine
            var durch = new HashSet<InnenWand>();
            var auge = new System.Numerics.Vector3(spiel.Innen.Breite / 2, 12f, spiel.Innen.Tiefe + 10f);
            ansicht.Durchsichtig(auge, spiel.FigurX, spiel.FigurZ, false, durch);
            if (spiel.Innen.Waende.Count > 0)
            {
                Assert.NotEmpty(durch);
            }
            ansicht.Durchsichtig(auge, spiel.FigurX, spiel.FigurZ, true, durch);
            Assert.Empty(durch);
            ZumAusgang(spiel, liste, () => a.Takt(1 / 30.0, 0, 0, 0));
            lageDrinnen = Lage(spiel);
            // drinnen am Eingang: „Zur Stadt“ steht in der Liste; Taste lang = Auswahl, daraus „Zur Stadt“
            Assert.Contains(h.Liste, x => x.Aktion == StadtSpiel.HandlungZurStadt);
            h.TasteRunter(20);
            h.Takt(20 + HandlungKnopf.LangAb + 0.01);
            Assert.True(h.AuswahlOffen);
            Assert.False(h.TasteHoch(20 + HandlungKnopf.LangAb + 0.02));
            Assert.True(h.AuswahlOffen);
            Assert.True(h.Ausfuehren(StadtSpiel.HandlungZurStadt));
            Assert.False(h.AuswahlOffen);
            liste.Add(new Schritt("handlung", StadtSpiel.HandlungZurStadt));
            Assert.False(spiel.ImInnenraum);
            Assert.Null(InnenAnsicht.Fuer(spiel));
            return true;
        });
        var lageGodot = Lage(a.Spiel!);
        a.Beenden();

        var (appSpiel, schlange) = App(app.Pfad);
        var aktionenApp = new List<string>();
        appSpiel.Aktion += aktionenApp.Add;
        string? appDrinnen = null;
        RundgangApp(appSpiel, schritte.TakeWhile(s => s.Wert != StadtSpiel.HandlungZurStadt));
        appDrinnen = Lage(appSpiel);
        RundgangApp(appSpiel, schritte.SkipWhile(s => s.Wert != StadtSpiel.HandlungZurStadt));
        Assert.Equal(lageDrinnen, appDrinnen);
        Assert.Equal(lageGodot, Lage(appSpiel));
        schlange.Leeren();
        Assert.Equal(Ereignisse(app.Pfad), Ereignisse(godot.Pfad));
        Assert.Equal(aktionenApp, aktionenGodot);
        Assert.Equal(0, a.Schreibfehler);

        // neu gelesen (wie die App nach der Runde): derselbe Ort und dieselbe Uhr
        var neu = Oeffnen(godot.Pfad);
        Assert.Equal(lageGodot.Split(' ')[0], neu.Spiel!.Jetzt.Ort);
    }

    /// <summary>
    /// D1: Vor einer Tuer stehen Gruende und Oeffnungszeit als Text des Kerns; die Steuerung zeigt nur, was der Kern sagt
    /// (Anzeige „F: …“ wie die App, ohne Taste nur der Name, ohne Handlung leer).
    /// </summary>
    [Fact]
    public void Anzeige_WieDieApp_TextUndListeAusDemKern()
    {
        using var ordner = new TempOrdner();
        FigurAnlegen(ordner.Pfad);
        var a = Oeffnen(ordner.Pfad);
        var h = new HandlungSteuerung(a);
        var spiel = a.Spiel!;
        Assert.Equal(spiel.Zeile, h.Zeile);
        Assert.Equal(spiel.Handlungen, h.Liste);
        var belegung = new Tastenbelegung();
        if (h.Haupt is { } haupt)
        {
            Assert.Equal(string.Format(CultureInfo.InvariantCulture, Core.Texte.SpielProbeTexte.HandlungTaste, "F", haupt.Name), h.Anzeige(belegung));
        }
        // nur ansehen (ohne Figur): keine Handlung, kein Text, nichts ausgefuehrt
        using var leer = new TempOrdner();
        var ohne = Oeffnen(leer.Pfad);
        var h2 = new HandlungSteuerung(ohne);
        Assert.Empty(h2.Liste);
        Assert.Equal("", h2.Anzeige(belegung));
        h2.TasteRunter(1);
        Assert.False(h2.TasteHoch(1.05));
        Assert.False(h2.Ausfuehren(StadtSpiel.HandlungBetreten));
        a.Beenden();
    }
}
