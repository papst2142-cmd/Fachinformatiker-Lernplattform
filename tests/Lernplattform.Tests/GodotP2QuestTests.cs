using System.Globalization;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotTeil;
using static Lernplattform.Tests.GodotP2InnenTests;
using T = Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 2 Teil P2-D (Weisung GP-59, Kurzplan GP-44 C3): Questgeber ansprechen, Auftrag annehmen und Questlog im Godot-Teil wie im
/// alten Spiel. „Auftrag annehmen“ ist eine Handlung des Kerns; das Ticket selbst oeffnet die Tafel (in der App
/// <c>SpielTafel.AktionAusfuehren</c>, im Godot-Teil Teil P2-C) ueber <see cref="StadtSpiel.Aktion"/>. Belegt wird: gleiche Aufrufe und
/// gleiche Ereignisse wie die bisherige Spielseite; das Questlog zeigt dieselben Eintraege und Texte wie die App.
/// </summary>
public sealed class GodotP2QuestTests
{
    /// <summary>Drinnen: eine Person mit Auftrag antippen, hingehen, „Auftrag annehmen“; ohne Person mit Auftrag wieder hinaus.</summary>
    private static bool AuftragAnnehmen(StadtSpiel spiel, HandlungSteuerung h, List<Schritt> liste, SpielAnbindung a)
    {
        var innen = spiel.Innen!;
        foreach (var p in innen.Personen.Where(p => p.Auftrag))
        {
            var sitz = innen.Sitz(p);
            var (x, z) = sitz is { } s ? (s.X, s.Z) : (p.X, p.Z);
            // hingehen; steht eine Raumtuer zu, erst oeffnen (Handlung wie im alten Spiel), dann weiter
            for (var versuch = 0; versuch < 4; versuch++)
            {
                if (!spiel.GeheZu(x, z))
                {
                    break;
                }
                liste.Add(new Schritt("tippen", "", x, z));
                Gehen(() => a.Takt(1 / 30.0, 0, 0, 0));
                if (h.Liste.FirstOrDefault(k => k.Aktion == StadtSpiel.AktionTuerAuf) is not { Aktion: { } auf })
                {
                    break;
                }
                Assert.True(h.Ausfuehren(auf));
                liste.Add(new Schritt("handlung", auf));
            }
            if (h.Liste.FirstOrDefault(k => k.Aktion.StartsWith("auftrag:", StringComparison.Ordinal)) is { Aktion: { } auftrag })
            {
                Assert.True(h.Ausfuehren(auftrag));
                liste.Add(new Schritt("handlung", auftrag));
                return true;
            }
        }
        // zurueck zum Ausgang und hinaus
        ZumAusgang(spiel, liste, () => a.Takt(1 / 30.0, 0, 0, 0));
        Assert.True(h.Ausfuehren(StadtSpiel.HandlungZurStadt));
        liste.Add(new Schritt("handlung", StadtSpiel.HandlungZurStadt));
        return false;
    }

    [Fact]
    public void AuftragAnnehmen_GleicherAufrufAnDieTafel_GleicheEreignisseWieBisherigeSpielseite()
    {
        using var godot = new TempOrdner();
        using var app = new TempOrdner();
        FigurAnlegen(godot.Pfad);
        FigurAnlegen(app.Pfad);

        var a = Oeffnen(godot.Pfad);
        var aktionenGodot = new List<string>();
        var schritte = RundgangGodot(a, aktionenGodot, (s, h, l) => AuftragAnnehmen(s, h, l, a));
        Assert.Contains(aktionenGodot, x => x.StartsWith("auftrag:", StringComparison.Ordinal));
        var lageGodot = Lage(a.Spiel!);
        a.Beenden();

        var (appSpiel, schlange) = App(app.Pfad);
        var aktionenApp = new List<string>();
        appSpiel.Aktion += aktionenApp.Add;
        RundgangApp(appSpiel, schritte);
        Assert.Equal(lageGodot, Lage(appSpiel));
        schlange.Leeren();
        Assert.Equal(aktionenApp, aktionenGodot);
        Assert.Equal(Ereignisse(app.Pfad), Ereignisse(godot.Pfad));
    }

    /// <summary>Questlog: dieselben Eintraege und Texte wie die App; „Hingehen“ geht den Weg des Kerns wie die App.</summary>
    [Fact]
    public void Questlog_WieDieApp_HingehenGleicheEreignisse()
    {
        using var godot = new TempOrdner();
        using var app = new TempOrdner();
        FigurAnlegen(godot.Pfad);
        FigurAnlegen(app.Pfad);

        var a = Oeffnen(godot.Pfad);
        var spiel = a.Spiel!;
        var q = new QuestAnzeige(a);
        Assert.True(q.Oeffnen());
        var offen = Questlog.Offen(spiel);
        Assert.Equal(Questlog.ZahlOffen(spiel), q.ZahlOffen);
        Assert.Equal((string.Format(CultureInfo.InvariantCulture, QuestlogTexte.Offen, offen.Count),
            string.Format(CultureInfo.InvariantCulture, QuestlogTexte.Erledigt, Questlog.ZahlErledigte(spiel))), q.Reiter());
        var karten = q.Karten();
        Assert.Equal(offen.Select(e => e.Id), karten.Select(k => k.Id));
        Assert.Equal(Questlog.LeerText(spiel, false), q.LeerText);
        foreach (var (e, k) in offen.Zip(karten))
        {
            Assert.Equal(e.Titel, k.Zeilen[0].Text);
            Assert.Contains(k.Zeilen, z => z.Text == string.Format(CultureInfo.InvariantCulture, QuestlogTexte.Von, e.Questgeber));
            Assert.Contains(k.Zeilen, z => z.Text == string.Format(CultureInfo.InvariantCulture, QuestlogTexte.Wo, e.OrtText));
            Assert.Equal(e.Ziel, k.Ziel);
        }
        q.ReiterWaehlen(true);
        Assert.Equal(Questlog.Erledigte(spiel).Select(e => e.Id), q.Karten().Select(k => k.Id));
        Assert.Equal(Questlog.LeerText(spiel, true), q.LeerText);

        // GP-60: Reiter im Spiel-Handy von P2-C2 als Bausteine der Tafel: je Auftrag eine Karte mit allen Zeilen der App,
        // „Hingehen“ nur mit Ziel und mit diesem Ziel; ohne Eintraege der Leertext der App
        var gegangen = new List<string>();
        var inhalt = q.Reiterinhalt(false, gegangen.Add);
        Assert.Equal(offen.Count == 0 ? 1 : offen.Count, inhalt.Count);
        foreach (var (k, teil) in karten.Zip(inhalt))
        {
            var texte = T.Baum.Texte(teil).ToList();
            Assert.Equal([.. k.Zeilen.Select(z => z.Text), .. k.Ziel is null ? Array.Empty<string>() : [QuestlogTexte.Hingehen]], texte);
            var hin = T.Baum.Knopf(T.Baum.Alle(teil), QuestlogTexte.Hingehen);
            Assert.Equal(k.Ziel is not null, hin is not null);
            // GP-68 Fund C11: Knopf und Karte so gross wie die App (Schrift.Knopf: Hoehe 46, Rand 0/0/8/8; Karte Innenabstand 12)
            if (hin is not null)
            {
                Assert.Equal((46.0, "primary", new T.Thickness(0, 0, 8, 8)), (hin.Hoehe, hin.Art, hin.Margin));
            }
            Assert.Equal(new T.Thickness(12), Assert.IsType<T.Border>(teil).Padding);
            hin?.Klick!();
        }
        Assert.Equal(karten.Where(k => k.Ziel is not null).Select(k => k.Ziel!), gegangen);
        var erledigtInhalt = q.Reiterinhalt(true, gegangen.Add);
        Assert.True(q.ErledigtGewaehlt);
        if (Questlog.Erledigte(spiel).Count == 0)
        {
            Assert.Equal([Questlog.LeerText(spiel, true)], T.Baum.Texte(Assert.Single(erledigtInhalt)));
        }

        // Hingehen: zum Ziel des ersten Auftrags, sonst zu einem anderen Ort (derselbe Weg des Kerns)
        var ziel = karten.Select(k => k.Ziel).FirstOrDefault(z => z is not null && z != spiel.Jetzt.Ort)
            ?? spiel.Szene.Orte.First(o => o.Id != spiel.Jetzt.Ort && spiel.HatInnenraum(o.Id)).Id;
        Assert.Equal(StadtGrund.Ok, q.Hingehen(ziel));
        Assert.False(q.Offen);
        Gehen(() => a.Takt(1 / 30.0, 0, 0, 0));
        var lageGodot = Lage(spiel);
        a.Beenden();

        var (appSpiel, schlange) = App(app.Pfad);
        Assert.Equal(StadtGrund.Ok, appSpiel.GeheZu(ziel));
        Gehen(() => appSpiel.Fortschreiten(1 / 30.0));
        Assert.Equal(lageGodot, Lage(appSpiel));
        schlange.Leeren();
        Assert.Equal(Ereignisse(app.Pfad), Ereignisse(godot.Pfad));

        // nur ansehen: kein Questlog, keine Zahl
        using var leer = new TempOrdner();
        var ohne = new QuestAnzeige(Oeffnen(leer.Pfad));
        Assert.False(ohne.Oeffnen());
        Assert.Equal(0, ohne.ZahlOffen);
        Assert.Empty(ohne.Karten());
    }
}
