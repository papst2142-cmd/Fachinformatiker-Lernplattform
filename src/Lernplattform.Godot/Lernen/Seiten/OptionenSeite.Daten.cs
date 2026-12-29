using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Gruppe DATEN der Optionen wie die App, Teil 1: Karte "Löschen" (Lerndaten, Historie, Spielstand, Bestenliste; je
/// Abschnitt Titel, Text und roter Verlaufsknopf, Rueckfrage, Loeschablauf mit Fehlermeldung wie die App, danach Abgleich anstossen)
/// und Karte "Datenbank" (nur PC: Pfad nur lesbar in Festbreite). Der Text zum Spielstand nennt den Platz und wird beim Aufklappen
/// gelesen. Abgleich und Sicherung folgen.
/// </summary>
internal sealed partial class OptionenSeite
{
    private LernText? _spielstandText;
    private int _spielstandLauf;

    /// <summary>Proben: wird fertig, wenn der Text zum Spielstand nach dem letzten Anstoss gelesen ist.</summary>
    public Task SpielstandTextGelesen { get; private set; } = Task.CompletedTask;

    /// <summary>Schrift.Gefahrknopf der App: Knopf mit dem waagerechten Verlauf danger, Schrift on_accent.</summary>
    private Button Gefahrknopf(string text)
    {
        var k = AppStil.Knopf(text, true, _p);
        foreach (var alt in k.GetChildren().OfType<Verlauf>().ToList())
        {
            k.RemoveChild(alt);
            alt.QueueFree();
        }
        var verlauf = new Verlauf(_p.Verlaeufe["danger"], waagerecht: true) { ZeigenWenn = () => !k.Disabled };
        k.AddChild(verlauf);
        verlauf.SetAnchorsPreset(LayoutPreset.FullRect);
        verlauf.ShowBehindParent = true;
        return k;
    }

    private Control Loeschen()
    {
        var panel = AppStil.Stapel(6);
        LernText Teil(string titel, string text, Button knopf, bool erster)
        {
            panel.AddChild(erster ? Abschnitt(titel) : MitAbstand(Abschnitt(titel), 14));
            var t = new LernText(text, AppStil.Klein, false, AppStil.F(_p, "text_dim"));
            panel.AddChild(t);
            knopf.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            panel.AddChild(MitAbstand(knopf, 6));
            return t;
        }
        var alles = Gefahrknopf(LoeschenTexte.LerndatenKnopf);
        alles.Pressed += () => _ = LoeschenAsync(LoeschenTexte.LerndatenFrageTitel, LoeschenTexte.LerndatenFrage,
            s => s.AllesLoeschen(), LoeschenTexte.LerndatenErfolgTitel, LoeschenTexte.LerndatenErfolg);
        Teil(LoeschenTexte.Lerndaten, LoeschenTexte.LerndatenText, alles, true);
        var historie = Gefahrknopf(LoeschenTexte.HistorieKnopf);
        historie.Pressed += () => _ = LoeschenAsync(LoeschenTexte.HistorieFrageTitel, LoeschenTexte.HistorieFrage,
            s => s.HistorieLoeschen(), LoeschenTexte.HistorieErfolgTitel, LoeschenTexte.HistorieErfolg);
        Teil(LoeschenTexte.Historie, LoeschenTexte.HistorieText, historie, false);
        var spielstand = Gefahrknopf(LoeschenTexte.SpielstandKnopf);
        spielstand.Pressed += () => _ = SpielstandZuruecksetzenAsync();
        _spielstandText = Teil(LoeschenTexte.Spielstand, "", spielstand, false);
        var bestenliste = Gefahrknopf(LoeschenTexte.BestenlisteKnopf);
        bestenliste.Pressed += () => _ = BestenlisteLoeschenAsync();
        Teil(LoeschenTexte.Bestenliste, LoeschenTexte.BestenlisteText, bestenliste, false);
        return panel;
    }

    /// <summary>reset_help neu lesen (Hintergrund); nur das Ergebnis des letzten Anstosses wird gezeigt.</summary>
    private void SpielstandTextNeu()
    {
        if (_spielstandText is null)
        {
            return;
        }
        var lauf = ++_spielstandLauf;
        SpielstandTextGelesen = LesenAsync();

        async Task LesenAsync()
        {
            var platz = await Task.Run(Lernplattform.Spiel.SpielStart.PlatzAnzeige);
            Callable.From(() =>
            {
                if (lauf == _spielstandLauf && _spielstandText is not null && IsInstanceValid(_spielstandText))
                {
                    _spielstandText.Text = LoeschenTexte.SpielstandText(platz);
                }
            }).CallDeferred();
        }
    }

    private Task<int> Frage(string titel, string text, IReadOnlyList<string> knoepfe) => Dialoge.Zeigen(this, _p, titel, text, knoepfe);

    private async Task SpielstandZuruecksetzenAsync()
    {
        Core.Spiel.Spielschlange.AlleLeeren();   // Weisung P7-17: Spielschritte zuerst fertig schreiben
        var verwaltung = await Task.Run(Lernplattform.Spiel.SpielStart.LoeschVerwaltung);
        if (verwaltung is null)
        {
            await Frage(LoeschenTexte.SpielstandFrageTitel, LoeschenTexte.NichtsGeloescht, [Dialoge.Ok]);
            return;
        }
        string platz;
        try
        {
            verwaltung.Neuladen();
            platz = verwaltung.AktivAnzeige();
        }
        catch (Core.Spiel.SpielFehler)
        {
            platz = "";
        }
        if (await Frage(LoeschenTexte.SpielstandFrageTitel, LoeschenTexte.SpielstandFrage(platz), [TrainerTexte.Ja, TrainerTexte.Nein]) != 0)
        {
            return;
        }
        if (!await SpielLoeschenAsync(LoeschenTexte.SpielstandFrageTitel, verwaltung.Zuruecksetzen))
        {
            return;
        }
        AbgleichDienst.NachDemLernen();
        await Frage(LoeschenTexte.SpielstandErfolgTitel, LoeschenTexte.SpielstandErfolg, [Dialoge.Ok]);
        SpielstandTextNeu();
        SpielZeileNeu();
    }

    private async Task BestenlisteLoeschenAsync()
    {
        if (await Frage(LoeschenTexte.BestenlisteFrageTitel, Core.Spiel.Spielstaende.BestenFrageAlle, [TrainerTexte.Ja, TrainerTexte.Nein]) != 0)
        {
            return;
        }
        Core.Spiel.Spielschlange.AlleLeeren();
        var verwaltung = await Task.Run(Lernplattform.Spiel.SpielStart.LoeschVerwaltung);
        if (verwaltung is null)
        {
            await Frage(LoeschenTexte.BestenlisteFrageTitel, LoeschenTexte.NichtsGeloescht, [Dialoge.Ok]);
            return;
        }
        if (!await SpielLoeschenAsync(LoeschenTexte.BestenlisteFrageTitel, verwaltung.BestenlisteLoeschen))
        {
            return;
        }
        AbgleichDienst.NachDemLernen();
        await Frage(LoeschenTexte.BestenlisteErfolgTitel, LoeschenTexte.MitUhrHinweis(LoeschenTexte.BestenlisteErfolg, Zustand.Schreiber.LetzteUhrkorrektur), [Dialoge.Ok]);
    }

    private async Task<bool> SpielLoeschenAsync(string titel, Func<bool> loeschen)
    {
        bool geloescht;
        IReadOnlyList<string> gesammelt;
        try
        {
            (geloescht, gesammelt) = Loeschablauf.Ausfuehren(loeschen, () => Zustand.Fehlermeldung, e => Zustand.Fehlermeldung = e);
        }
        catch (Core.Spiel.SpielBelegtAusnahme)
        {
            await Frage(titel, AbgleichTexte.Belegt, [Dialoge.Ok]);
            return false;
        }
        catch (Core.Spiel.SpielFehler fehler)
        {
            await Frage(titel, fehler.Message, [Dialoge.Ok]);
            return false;
        }
        catch (Exception fehler)
        {
            Fehlerprotokoll.Schreiben(fehler);
            (geloescht, gesammelt) = (false, []);
        }
        if (!geloescht)
        {
            await Frage(titel, LoeschenTexte.NichtsGeloeschtMit(gesammelt), [Dialoge.Ok]);
        }
        return geloescht;
    }

    private async Task LoeschenAsync(string titel, string frage, Func<LernstandSchreiber, bool> loeschen, string erfolgTitel, string erfolg)
    {
        if (await Frage(titel, frage, [TrainerTexte.Ja, TrainerTexte.Nein]) != 0)
        {
            return;
        }
        Core.Spiel.Spielschlange.AlleLeeren();
        var schreiber = Zustand.Schreiber;
        bool geloescht;
        IReadOnlyList<string> gesammelt;
        try
        {
            (geloescht, gesammelt) = Loeschablauf.Ausfuehren(() => loeschen(schreiber), () => Zustand.Fehlermeldung, e => Zustand.Fehlermeldung = e);
        }
        catch (Exception fehler)
        {
            // Nie einen Systemtext zeigen; Einzelheiten ins Fehlerprotokoll (die Marke entsteht vor dem Schreiben)
            Fehlerprotokoll.Schreiben(fehler);
            (geloescht, gesammelt) = (false, []);
        }
        if (!geloescht)
        {
            await Frage(titel, LoeschenTexte.NichtsGeloeschtMit(gesammelt), [Dialoge.Ok]);
            return;
        }
        AbgleichDienst.NachDemLernen();
        await Frage(erfolgTitel, LoeschenTexte.MitUhrHinweis(erfolg, schreiber.LetzteUhrkorrektur), [Dialoge.Ok]);
    }

    /// <summary>Karte "Datenbank" (nur PC): Pfad der Datenbank nur lesbar, umbrechend, in JetBrains Mono wie Festbreite der App.</summary>
    private Control Datenbank()
    {
        var panel = AppStil.Stapel(8);
        panel.AddChild(AppStil.Text(LoeschenTexte.DatenbankTitel, AppStil.Klein, false, AppStil.F(_p, "text_dim")));
        var pfad = new TextEdit
        {
            Text = Zustand.Lernstand.Pfad, Editable = false, WrapMode = TextEdit.LineWrappingMode.Boundary, ScrollFitContentHeight = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, AccessibilityName = LoeschenTexte.DatenbankTitel,
        };
        var fest = GD.Load<FontFile>("res://schrift/JetBrainsMono-Regular.ttf");
        pfad.AddThemeFontOverride("font", fest);
        pfad.AddThemeFontSizeOverride("font_size", AppStil.G(AppStil.Normal));
        pfad.AddThemeColorOverride("font_readonly_color", AppStil.F(_p, "text"));
        var flaeche = AppStil.Kasten(AppStil.F(_p, "card_alt"), _p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f), 1, 4, 10, 5);
        pfad.AddThemeStyleboxOverride("normal", flaeche);
        pfad.AddThemeStyleboxOverride("read_only", flaeche);
        pfad.AddThemeStyleboxOverride("focus", flaeche);
        panel.AddChild(pfad);
        panel.AddChild(AppStil.Text(LoeschenTexte.DatenbankHinweis, AppStil.Klein, false, AppStil.F(_p, "muted")));
        return panel;
    }
}
