using Lernplattform.Core;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotTeil;
using E = Lernplattform.GodotTeil.SpielHudEinrichten;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung GP-73 (Frage 1 = a): die untere Tafel beim Einrichten im Godot-Spiel (<see cref="SpielHudEinrichten"/>). Abnahmesatz:
/// ein Spieler kann zuhause alles einrichten, was die App kann, mit denselben Knoepfen, Texten und Ergebnissen im Spielstand.
/// Beleg: derselbe Ablauf einmal mit den Klicks der App (dieselben Aufrufe wie <c>SpielSeite.TafelBauen</c>) und einmal ueber die
/// Godot-Tafel ergibt dieselben Ereignisse, dasselbe Geld und dieselbe Einrichtung; je Schritt zeigt die Tafel die Knoepfe der App.
/// </summary>
public sealed class GodotP2HudEinrichtenTests
{
    private static StadtSpiel Zuhause()
    {
        var s = SpielHaltungBedienungTests.ZuHause(SpielHaltungBedienungTests.NeuesSpiel());
        Assert.True(s.KannEinrichten);
        return s;
    }

    private static IEnumerable<E.Knopf> Alle(StadtSpiel s) =>
        E.Tafel(s).SelectMany(t => (t.Reihe ?? []).Concat(t.Rechts is { } r ? [r] : [])).Concat(E.OrtKnoepfe(s));

    private static E.Knopf Finde(StadtSpiel s, string aufgabe, string? wert = null) =>
        Alle(s).Single(k => k.Aufgabe == aufgabe && (wert is null || k.Wert == wert));

    /// <summary>Ein Schritt: Godot-Knopf (mit Rueckfrage "Ja") oder der Klick der App bzw. ein Tippen in den Raum (beide gleich, P2-B).</summary>
    private static void Ablauf(StadtSpiel s, bool godot, List<string> protokoll)
    {
        void Knopf(string aufgabe, Action app, string? wert = null)
        {
            var k = Finde(s, aufgabe, wert);
            protokoll.Add(aufgabe + ":" + k.Inhalt + ":" + k.An);
            if (godot)
            {
                _ = E.Rueckfrage(s, k);
                E.Ausfuehren(s, k);
            }
            else
            {
                app();
            }
            protokoll.Add("zeile:" + s.Zeile + " geld:" + s.Ablauf.Stand.Geld + " aus:" + s.Ausgewaehlt + " steht:" + s.AusgewaehltSteht);
        }
        void Tippen(double x, double z) => protokoll.Add("tippen:" + s.GeheZu(x, z) + ":" + s.Ausgewaehlt + ":" + (s.Vorschau is not null));
        Knopf(E.Fertig, s.EinrichtenUmschalten);
        Assert.True(s.Einrichten);
        Tippen(1.0, 1.0);
        Knopf(E.Drehen, () => s.Drehen());
        Knopf(E.Karton, () => s.InDenKarton());
        Knopf(E.Waehlen, () => s.Waehlen("start-matratze"), "start-matratze");
        Tippen(5.0, 3.0);
        Knopf(E.Aufstellen, () => s.Aufstellen());
        if (s.Ausgewaehlt is null)
        {
            Tippen(5.1, 3.1);
        }
        if (s.KannUebernehmen)
        {
            Knopf(E.Uebernehmen, () => s.Uebernehmen());
        }
        s.Waehlen("start-matratze");
        Knopf(E.Verkaufen, () => s.Verkaufen());
        if (E.Tafel(s).Select(t => t.Rechts).FirstOrDefault(k => k is { Aufgabe: E.Umziehen, An: true }) is { } umzug)
        {
            Knopf(E.Umziehen, () => s.Umziehen(umzug.Wert, s.Ablauf.MieteSchalter()), umzug.Wert);
        }
        Knopf(E.Fertig, s.EinrichtenUmschalten);
        Assert.False(s.Einrichten);
    }

    [Fact]
    public void JedeHandlung_GleicheErgebnisseWieDieKlicksDerApp()
    {
        var (app, godot) = (Zuhause(), Zuhause());
        var (pa, pg) = (new List<string>(), new List<string>());
        Ablauf(app, godot: false, pa);
        Ablauf(godot, godot: true, pg);
        Assert.Equal(pa, pg);
        Assert.Equal(app.Ablauf.Stand.Verlauf.Select(e => e.Art), godot.Ablauf.Stand.Verlauf.Select(e => e.Art));
        Assert.Contains(godot.Ablauf.Stand.Verlauf, e => e.Art == Ereignisse.MoebelVerkauft);
        Assert.Equal(app.Ablauf.Stand.Geld, godot.Ablauf.Stand.Geld);
        Assert.Equal(Wohnung.AufgestellteMoebel(app.Ablauf.Stand), Wohnung.AufgestellteMoebel(godot.Ablauf.Stand));
        Assert.Equal(Py.Str(app.Ablauf.Stand.Wohnung), Py.Str(godot.Ablauf.Stand.Wohnung));
    }

    [Fact]
    public void Tafel_TexteUndKnoepfeWieTafelBauenDerApp()
    {
        var s = Zuhause();
        Assert.Empty(E.Tafel(s));
        Assert.Equal(SpielProbeTexte.Einrichten, Finde(s, E.Fertig).Inhalt);
        s.EinrichtenUmschalten();
        Assert.Equal(SpielProbeTexte.Fertig, Finde(s, E.Fertig).Inhalt);
        // nichts gewaehlt: "Im Karton", Karte Wohnung; nie "Zur Stadt" beim Einrichten
        var texte = E.Tafel(s).Where(t => t.Text is not null).Select(t => t.Text!.Inhalt).ToList();
        Assert.Equal(SpielProbeTexte.ImKarton, texte[0]);
        Assert.Contains(Wohnung.WohnungTitel, texte);
        Assert.DoesNotContain(E.OrtKnoepfe(s), k => k.Aufgabe == "zurstadt");
        // gewaehlt (steht schon): Ausgewaehlt, Name, Drehen, Uebernehmen, In den Karton, Zurueckverkaufen mit Rueckfrage wie die App
        s.Waehlen("start-matratze");
        var t0 = E.Tafel(s);
        Assert.Equal(new E.Text(SpielProbeTexte.Ausgewaehlt, "Klein", "Bold", "muted"), t0[0].Text);
        Assert.Equal(s.AusgewaehltName, t0[1].Text!.Inhalt);
        Assert.True(s.KannUebernehmen && s.AusgewaehltSteht && s.Vorschau is null);
        Assert.Equal([E.Drehen, E.Uebernehmen, E.Karton, E.Verkaufen], t0[2].Reihe!.Select(k => k.Aufgabe));
        var verkaufen = t0[2].Reihe!.Single(k => k.Aufgabe == E.Verkaufen);
        Assert.Equal(PyFormat.Prozent(SpielProbeTexte.Zurueckverkaufen, Wohnung.GanzeEuro(s.AusgewaehltRueckkauf!.Value)), verkaufen.Inhalt);
        var frage = E.Rueckfrage(s, verkaufen)!.Value;
        Assert.Equal((SpielProbeTexte.VerkaufenTitel, "Abbrechen", SpielProbeTexte.VerkaufenJa), (frage.Titel, frage.Nein, frage.Ja));
        Assert.Null(E.Rueckfrage(s, t0[2].Reihe![0]));
        // in den Karton: der Karton zeigt das Stueck mit "Aufstellen"
        s.InDenKarton();
        Assert.Contains(E.Tafel(s), t => t.Rechts is { Aufgabe: E.Waehlen, Wert: "start-matratze" } k && k.Inhalt == SpielProbeTexte.Aufstellen);
        Assert.Throws<ArgumentException>(() => E.Ausfuehren(s, new E.Knopf("x", "gibtsnicht")));
    }

    [Fact]
    public void App_RuftDieselbenKernFunktionen()
    {
        // die Klicks der App (Quelle) fuehren genau die Kern-Aufrufe aus, die SpielHudEinrichten.Ausfuehren nutzt
        var app = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "SpielSeite.cs"));
        foreach (var aufruf in new[] { "drehen.Click += (_, _) => spiel.Drehen();", "aufstellen.Click += (_, _) => spiel.Aufstellen();",
            "uebernehmen.Click += (_, _) => spiel.Uebernehmen();", "karton2.Click += (_, _) => spiel.InDenKarton();",
            "aufstellen.Click += (_, _) => spiel.Waehlen(stueck);", "spiel.Verkaufen();", "return spiel.Umziehen(wohnung, miete);",
            "knopf.Click += (_, _) => spiel.Knopf(aktion);", "_einrichten.Click += (_, _) => Spiel?.EinrichtenUmschalten();",
            "_betreten.Click += (_, _) => Spiel?.Betreten();", "_warten.Click += (_, _) => Spiel?.Warten();" })
        {
            Assert.Contains(aufruf, app, StringComparison.Ordinal);
        }
    }
}
