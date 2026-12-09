using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Spiel;
using Lernplattform.Design;
using Lernplattform.Views;
using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// S 0.70.0 (Weisung P12-497, Nico P12-504: Entwurf E497 frei wie gezeigt): Quests der Fachrichtungs-Pakete im Reiter
/// „Quests“. Je Listenzeile die Marke der Fachrichtung (FISI, FIAE, FIDP, FIDV, „alle“ fuer die gemeinsamen Wirtschafts-Quests),
/// Filter „Fachrichtung“ unter „Ort“, Trefferzeile je Fachrichtung; eine Paket-Quest steht im Editor nur zum Lesen (Code mit
/// Zeilennummern, je Luecke Auswahl und richtige Antwort, entsprechend die anderen Formen). Die Pakete laedt das Werkzeug beim
/// ersten Oeffnen des Reiters selbst (P12-321 Antwort 2a), im Hintergrund; was schon im Datenordner liegt, steht sofort da.
/// </summary>
public sealed partial class Hauptansicht
{
    private static readonly HttpClient FrHttp = new() { Timeout = TimeSpan.FromMinutes(10) };

    /// <summary>Gelesene Abschnitte der Pakete (fuer jedes Projekt dieselben).</summary>
    private IReadOnlyList<FachrichtungsSpiel.Abschnitt> _frAbschnitte = [];

    private Task? _frLaden;

    /// <summary>Laden der Pakete (Start-Test wartet darauf); null = noch nicht begonnen.</summary>
    internal Task? FrPaketeLaden => _frLaden;

    /// <summary>Darf das Werkzeug Pakete aus dem Netz laden? Im Start-Test nur aus seiner Testquelle (nie von GitHub).</summary>
    private static bool FrNetzErlaubt =>
        Environment.GetEnvironmentVariable("LERNPLATTFORM_MESSUNG_AUTO") != "1"
        || Environment.GetEnvironmentVariable(PaketQuelle.Umgebung) is { Length: > 0 };

    /// <summary>Abschnitte ans Projekt geben (beim Zeigen des Reiters und nach dem Laden).</summary>
    private void FrAnsProjekt()
    {
        if (_projekt is not null && !ReferenceEquals(_projekt.PaketQuests, _frAbschnitte))
        {
            _projekt.PaketQuests = _frAbschnitte;
        }
    }

    /// <summary>Beim ersten Oeffnen des Reiters: Pakete aus dem Datenordner lesen, dann neue Staende laden.</summary>
    private void FrPaketeStarten()
    {
        if (_frLaden is not null)
        {
            return;
        }
        var wurzel = _ordner.Wurzel;
        var netz = FrNetzErlaubt;
        _frLaden = Task.Run(async () =>
        {
            var ablage = FachrichtungsQuests.Ablage(wurzel);
            var (abschnitte, gruende) = FachrichtungsQuests.Lesen(ablage, FachrichtungsQuests.App);
            await Dispatcher.UIThread.InvokeAsync(() => FrUebernehmen(abschnitte));
            if (!netz)
            {
                FrFehlerMerken(gruende);
                return;
            }
            var verwaltung = new PaketVerwaltung(ablage, () => PaketQuelle.Fuer(FrHttp, z => _ordner.Fehler("Pakete: " + z)), FachrichtungsQuests.App);
            List<string> geladen;
            List<string> neuGruende;
            try
            {
                (geladen, neuGruende) = await FachrichtungsQuests.AktualisierenAsync(verwaltung, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception x) when (x is PaketFehler or IOException or UnauthorizedAccessException or HttpRequestException or TaskCanceledException)
            {
                (geladen, neuGruende) = ([], [x.Message]);
            }
            if (geladen.Count > 0)
            {
                (abschnitte, gruende) = FachrichtungsQuests.Lesen(ablage, FachrichtungsQuests.App);
            }
            var alle = gruende.Concat(neuGruende).ToList();
            FrFehlerMerken(alle);
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                FrUebernehmen(abschnitte);
                if (geladen.Count > 0)
                {
                    Melden(Texte.FrPaketeGeladen(geladen));
                }
                else if (alle.Count > 0)
                {
                    Melden(Texte.FrPaketeFehler(alle));
                }
            });
        });
    }

    private void FrFehlerMerken(List<string> gruende)
    {
        if (gruende.Count > 0)
        {
            _ordner.Fehler(Texte.FrPaketeFehler(gruende));
        }
    }

    /// <summary>Start-Test: Pakete neu lesen und laden (nach dem Setzen der Testquelle); danach auf <see cref="FrPaketeLaden"/> warten.</summary>
    internal void FrPaketeNeuFuerTests()
    {
        _frLaden = null;
        FrPaketeStarten();
    }

    /// <summary>Start-Test: nach dem eigenen Schritt wieder ohne Paket-Quests (die anderen Schritte zaehlen wie vorher).</summary>
    internal void FrPaketeLeerenFuerTests()
    {
        _frAbschnitte = [];
        FrAnsProjekt();
        QuestFilterFachrichtung(null);
    }

    /// <summary>Start-Test: Filter „Fachrichtung“ setzen (null = Alle).</summary>
    internal void QuestFilterFachrichtung(string? fr)
    {
        _questFilterFr.SelectedItem = _questFilterFr.Items.OfType<ComboBoxItem>().FirstOrDefault(i => Equals(i.Tag, fr)) ?? _questFilterFr.Items[0];
    }

    private void FrUebernehmen(List<FachrichtungsSpiel.Abschnitt> abschnitte)
    {
        if (abschnitte.Count == 0 && _frAbschnitte.Count == 0)
        {
            // nichts geladen und nichts da: die Liste bleibt, wie sie ist (kein zweiter Aufbau)
            return;
        }
        _frAbschnitte = abschnitte;
        FrAnsProjekt();
        if (QuestSeite == Texte.Quests)
        {
            QuestListeZeigen();
            QuestEditorZeigen();
        }
    }

    // ---- Liste ---------------------------------------------------------------------------------------------

    /// <summary>Farbe der Marke je Fachrichtung (wie Bild 1 des Entwurfs 485).</summary>
    private static string FrFarbe(string marke) => marke switch
    {
        "ae" => "accent",
        "dpa" => "purple",
        "dv" => "green",
        QuestDaten.AlleFachrichtungen => "muted",
        _ => "cyan",
    };

    /// <summary>Marke einer Fachrichtung (Kuerzel im Rahmen).</summary>
    private static Control FrMarke(string marke)
    {
        var farbe = "Pinsel." + FrFarbe(marke);
        var t = Schrift.Text(marke == QuestDaten.AlleFachrichtungen ? Texte.FrMarkeAlle : FachrichtungsQuests.Kuerzel(marke), "Klein", FontWeight.Bold, farbe: farbe);
        var b = new Border
        {
            Child = t,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8, 2),
            BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Center,
        };
        b.Farbe(Border.BorderBrushProperty, farbe);
        b.Farbe(Border.BackgroundProperty, "Pinsel.card_alt");
        return b;
    }

    /// <summary>Listenzeile einer Quest mit der Marke ihrer Fachrichtung rechts daneben.</summary>
    private static Control QuestZeile(QuestDaten.Quest q, string unter, bool gewaehlt, Action a)
    {
        var zeile = ListenZeile(q.Titel, unter, gewaehlt, a, Texte.TippQuests);
        zeile.Vorlese(q.Titel + ". " + unter + ", " + Texte.FrMarkeName(q.Fachrichtung) + (gewaehlt ? ", gewählt" : ""));
        var marke = FrMarke(q.Fachrichtung);
        Grid.SetColumn(marke, 1);
        return new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 6, Children = { zeile, marke } };
    }

    // ---- Editor (nur lesen) ---------------------------------------------------------------------------------

    private void PaketQuestZeigen(QuestDaten.Quest q)
    {
        var titel = Schrift.Text(q.Titel, "Gross", FontWeight.Bold);
        titel.TextWrapping = TextWrapping.Wrap;
        var marke = FrMarke(q.Fachrichtung);
        Grid.SetColumn(marke, 1);
        _questEditor.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8, Children = { titel, marke } });
        _questEditor.Children.Add(Hinweis(Texte.FrPaketHinweis(q.Fachrichtung)));
        void Lesen(string name, string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }
            var t = Schrift.Text(text, "Klein");
            t.TextWrapping = TextWrapping.Wrap;
            _questEditor.Children.Add(Beschriftet(name, t));
        }
        var d = q.Daten;
        Lesen(Texte.QuestFilterFachrichtung, Texte.FrFilterEintrag(q.Fachrichtung));
        Lesen(Texte.QuestFeldTyp, Texte.QuestTypName(q.Typ));
        var qg = _projekt!.Questgeber().FirstOrDefault(p => p.Id == q.Questgeber);
        Lesen(Texte.QuestFeldQuestgeber, qg is null ? q.Questgeber : (qg.Name.Trim().Length > 0 ? qg.Name : qg.Id) + (qg.Rolle.Length > 0 ? " (" + qg.Rolle + ")" : ""));
        Lesen(Texte.QuestFeldTicket, QuestDaten.Zeilen(SpielDaten.Get(d, "ticket")));
        Lesen(Texte.QuestFeldFrage, QuestDaten.Zeilen(SpielDaten.Get(d, "frage")));
        switch (q.Typ)
        {
            case Aufgabenformen.Luecke:
                var code = SpielDaten.Liste(d["code"]).Select(Py.Str).ToList();
                _questEditor.Children.Add(Beschriftet(Texte.FrFeldCode, CodeRahmen(code)));
                var luecken = SpielDaten.Liste(d["luecken"]).Select(SpielDaten.Objekt).ToList();
                for (var i = 0; i < luecken.Count; i++)
                {
                    var zeile = code.FindIndex(z => Aufgabenformen.Marken(z).Contains(i + 1)) + 1;
                    Lesen(Texte.FrLuecke(i + 1, zeile), Texte.FrAuswahlRichtig(SpielDaten.Liste(luecken[i]["optionen"]).Select(Py.Str), Py.Str(luecken[i]["antwort"])));
                }
                break;
            case Aufgabenformen.Reihenfolge:
                var schritte = SpielDaten.Liste(d["schritte"]).Select(Py.Str).ToList();
                Lesen(Texte.FrSchritte, string.Join("\n", schritte.Select((s, i) => (i + 1).ToString(CultureInfo.InvariantCulture) + ". " + s)));
                Lesen(Texte.FrStartfolge, string.Join("\n", Aufgabenformen.Startfolge(d).Select(i => "· " + schritte[i])));
                break;
            case Aufgabenformen.Markieren:
                _questEditor.Children.Add(Beschriftet(Texte.FrZeilen, CodeRahmen(SpielDaten.Liste(d["zeilen"]).Select(Py.Str).ToList())));
                Lesen(Texte.FrFalscheZeilen, Texte.FrZeilenNummern(SpielDaten.Liste(d["falsch"]).Select(z => (long)z!).Order()));
                break;
            case Aufgabenformen.Tabelle:
                var spalten = SpielDaten.Liste(d["spalten"]).Select(Py.Str).ToList();
                var zeilen = SpielDaten.Liste(d["zeilen"]);
                Lesen(Texte.FrTabelle, string.Join("\n", zeilen.Select(z => string.Join("  |  ", SpielDaten.Liste(z)
                    .Select(c => c is PyObjekt ? "?" : Py.Str(c)))).Prepend(string.Join("  |  ", spalten))));
                foreach (var (z, s, soll, optionen) in Aufgabenformen.Felder(d))
                {
                    Lesen(Texte.FrTabellenFeld(z + 1, spalten[s]), Texte.FrAuswahlRichtig(optionen, soll));
                }
                break;
            case "auswahl":
                var antwort = SpielDaten.Get(d, "antwort") is long n ? n : -1;
                Lesen(Texte.FrAntworten, string.Join("\n", SpielDaten.Liste(SpielDaten.Get(d, "optionen") ?? new List<object?>())
                    .Select((o, i) => (i == antwort ? "✓ " : "· ") + Py.Str(o))));
                break;
            case "zuordnung":
                Lesen(Texte.FrPaare, string.Join("\n", SpielDaten.Liste(SpielDaten.Get(d, "paare") ?? new List<object?>())
                    .Select(p => SpielDaten.Liste(p)).Where(p => p.Count == 2).Select(p => Py.Str(p[0]) + "  →  " + Py.Str(p[1]))));
                break;
        }
        Lesen(Texte.QuestFeldHilfe, QuestDaten.Zeilen(SpielDaten.Get(d, "hilfe")));
        Lesen(Texte.QuestFeldErklaerung, QuestDaten.Zeilen(SpielDaten.Get(d, "erklaerung")));
        Lesen(Texte.QuestFeldAbTag, Texte.GeschichteTag(q.AbTag));
        var belohnung = SpielDaten.Get(d, "belohnung") as PyObjekt;
        long Zahl(string feld) => belohnung is not null && SpielDaten.Get(belohnung, feld) is long l ? l : 0;
        var bonus = _projekt.Daten.Inhalt is { } inhalt && SpielDaten.Get(inhalt, "balancing") is PyObjekt b
            && SpielDaten.Get(b, "bonus_ohne_hilfe") is double x ? x : (double?)null;
        Lesen(Texte.FrBelohnung, Texte.FrBelohnungText(Zahl("geld"), Zahl("reputation"), bonus));
    }

    /// <summary>Code mit Zeilennummern in Festbreitenschrift (Marken der Luecken als [n]), wie im Entwurf.</summary>
    private static Control CodeRahmen(IReadOnlyList<string> code)
    {
        var stapel = new StackPanel { Spacing = 2 };
        for (var i = 0; i < code.Count; i++)
        {
            var t = new TextBlock
            {
                Text = (i + 1).ToString(CultureInfo.InvariantCulture).PadLeft(2) + "  " + Aufgabenformen.Anzeige(code[i]),
                FontFamily = Lernplattform.Views.Festbreite.Schrift,   // Sammelliste 535: mitgelieferte Schrift statt Systemname (Mac-Absturz wie 521)
                TextWrapping = TextWrapping.Wrap,
            };
            t.Farbe(TextBlock.ForegroundProperty, "Pinsel.text");
            stapel.Children.Add(t);
        }
        var rahmen = new Border { Child = stapel, CornerRadius = new CornerRadius(8), Padding = new Thickness(10), BorderThickness = new Thickness(1) };
        rahmen.Farbe(Border.BackgroundProperty, "Pinsel.card_alt");
        rahmen.Farbe(Border.BorderBrushProperty, "Pinsel.border");
        return rahmen;
    }
}
