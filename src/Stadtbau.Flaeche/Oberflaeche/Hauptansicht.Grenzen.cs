using System.Diagnostics;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Welle D2 (Weisung P12-157, Kurzplan P12-97 Punkte b und c, Hinweise P12-156): kleine Anzeige „Grenzen 71 %“ unten rechts im
/// Bild der Stadt (Karte und 3D), ein Tipp zeigt die Zahlen, nach jeder Aenderung im
/// Hintergrund neu gerechnet (<see cref="GrenzenLive"/>, mit eigenem Vorrat: nur Geaendertes wird neu gebaut). Ueber der
/// Grenze roter Fund „Stadt zu teuer“ (Nico 3a). „Wärmekarte“ (Taste W) unter „Anzeigen“, Legende in der Anzeige.
/// </summary>
public sealed partial class Hauptansicht
{
    private const double LeisteBreite = 330;

    private readonly Border _grenzLeiste = new()
    {
        Padding = new Thickness(12, 0),
        CornerRadius = new CornerRadius(10),
        BorderThickness = new Thickness(1),
    };
    private readonly TextBlock _grenzKopf = Schrift.Text(Texte.GrenzenLiveRechnet, "Klein", FontWeight.Bold);
    private readonly ProgressBar _grenzLiveBalken = new() { Minimum = 0, Maximum = 100, Height = 8, MinHeight = 8, Width = 56, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _grenzKurz = Schrift.Text(Texte.Grenzen);
    private readonly TextBlock _grenzGesamt = Schrift.Text("", "Klein");
    private readonly TextBlock _grenzNah = Schrift.Text("", "Klein");

    /// <summary>Welle Grafik G1: Info-Zeile Niedrig/Hoch (geprueft wird gegen Mittel).</summary>
    private readonly TextBlock _grenzStufen = Schrift.Text("", "Klein", FontWeight.Normal, "Pinsel.muted");

    /// <summary>Start-Test: Text der Info-Zeile Niedrig/Hoch.</summary>
    internal string GrenzStufenText => _grenzStufen.Text ?? "";
    private readonly WrapPanel _waermeLegende = new() { IsVisible = false };
    private Button _waermeChip = null!;
    private readonly StadtSzene.Vorrat _grenzVorrat = new();
    private int _grenzStand;
    private StadtbauFund? _grenzFund;
    private List<StadtbauFund> _aussenPruefFunde = [];
    private TaskCompletionSource _grenzenFertig = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Die zuletzt gerechneten Grenzen (null bis zum ersten Ergebnis).</summary>
    public GrenzenLive? GrenzenLiveStand { get; private set; }

    /// <summary>Start-Test: fertig, sobald die Leiste das Ergebnis der letzten Aenderung zeigt.</summary>
    internal Task GrenzenLiveFertig => _grenzenFertig.Task;

    internal Border GrenzLeiste => _grenzLeiste;

    /// <summary>Zahlen und Legende, zu sehen nach einem Tipp auf die Anzeige.</summary>
    private readonly StackPanel _grenzHuelle = new() { Spacing = 4, IsVisible = false, Margin = new Thickness(0, 10, 0, 0) };
    private readonly Button _grenzMessen = Schrift.Knopf(Texte.GrenzenMessen).Vorlese(Texte.GrenzenMessen).Mit(Texte.GrenzenMessenTipp);

    /// <summary>Sind nur Anteil und Balken zu sehen?</summary>
    internal bool GrenzenEingeklappt => !_grenzHuelle.IsVisible;

    /// <summary>Text der Kopfzeile ueber den Zahlen.</summary>
    internal string GrenzKopfText => _grenzKopf.Text ?? "";

    /// <summary>Ist die Anzeige rot (ueber der Grenze)?</summary>
    internal bool GrenzKopfRot { get; private set; }

    /// <summary>Die Zahlen zeigen oder wieder nur Anteil und Balken.</summary>
    internal void GrenzenKlappen(bool zu)
    {
        _grenzHuelle.IsVisible = !zu;
        _grenzLeiste.Width = zu ? double.NaN : LeisteBreite;
        GrenzNameSetzen();
    }

    private void GrenzNameSetzen() =>
        AutomationProperties.SetName(_grenzKlappe, _grenzKurz.Text + ", " + (GrenzenEingeklappt ? Texte.GrenzenAufklappenName : Texte.GrenzenEinklappenName));

    private Button _grenzKlappe = null!;

    /// <summary>Start-Test: der Knopf, der die Zahlen auf- und zuklappt.</summary>
    internal Button GrenzKlappKnopf => _grenzKlappe;

    internal Button WaermeKnopf => _waermeChip;
    internal WrapPanel WaermeLegende => _waermeLegende;

    /// <summary>Die Anzeige und den Eintrag „Wärmekarte“ bauen.</summary>
    private void GrenzLeisteBauen()
    {
        _grenzLiveBalken.Farbe(ProgressBar.ForegroundProperty, "Pinsel.green");
        _waermeLegende.Children.Add(Schrift.Text(Texte.WaermekarteLegende + ":", "Klein", farbe: "Pinsel.muted"));
        for (var i = 0; i < GrenzenLive.WaermeStufen.Length; i++)
        {
            var bis = i + 1 < GrenzenLive.WaermeStufen.Length ? GrenzenLive.WaermeStufen[i + 1] - 1 : (long?)null;
            _waermeLegende.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 4,
                Margin = new Thickness(0, 2, 8, 0),
                Children =
                {
                    new Border { Width = 12, Height = 12, Background = new SolidColorBrush(Color.Parse(GrenzenLive.WaermeFarben[i]), 0.85), VerticalAlignment = VerticalAlignment.Center },
                    Schrift.Text(Texte.WaermekarteStufe(GrenzenLive.WaermeStufen[i], bis), "Klein"),
                },
            });
        }
        var kurz = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { _grenzKurz, _grenzLiveBalken } };
        _grenzKurz.VerticalAlignment = VerticalAlignment.Center;
        _grenzKlappe = new Button
        {
            Content = kurz,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            MinHeight = Schrift.KnopfHoehe - 2,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        }.Mit(Texte.GrenzenLiveTipp);
        _grenzKlappe.Click += (_, _) => GrenzenKlappen(!GrenzenEingeklappt);
        GrenzNameSetzen();
        foreach (var t in new[] { _grenzKopf, _grenzGesamt, _grenzNah, _grenzStufen })
        {
            t.TextWrapping = TextWrapping.Wrap;
        }
        _grenzMessen.Margin = new Thickness(0, 4, 0, 0);
        _grenzMessen.Click += (_, _) => StadtbauApp.Drei?.GrenzenMessen();
        foreach (var c in (Control[])[_grenzKopf, _grenzGesamt, _grenzNah, _grenzStufen, _waermeLegende, _grenzMessen])
        {
            _grenzHuelle.Children.Add(c);
        }
        _grenzLeiste.Child = new StackPanel { Spacing = 4, Children = { _grenzHuelle, _grenzKlappe } };
        _grenzLeiste.Farbe(Border.BackgroundProperty, "Pinsel.card").Farbe(Border.BorderBrushProperty, "Pinsel.border");
        _fuss.RechtsSetzen(_grenzLeiste);

        _waermeChip = Chip(Texte.Waermekarte, Texte.WaermekarteTipp, WaermeUmschalten);
        _werkzeugLeiste.Children.Insert(_werkzeugLeiste.Children.IndexOf(_ebenenHinweis), _waermeChip);
        StadtteileKnopfBauen();
        NamenKnopfBauen();
        PlaetzeKnopfBauen();
        // Sammelliste 379: alle Knoepfe gebaut, jetzt in ihre Menues
        KnopfleisteOrdnen();
    }

    /// <summary>Waermekarte an/aus (Knopf und Taste W, nur „Stadt von oben“).</summary>
    internal void WaermeUmschalten()
    {
        if (_projekt is null || _innen || _geschichteOffen)
        {
            return;
        }
        Karte.WaermeAn = !Karte.WaermeAn;
        _waermeLegende.IsVisible = Karte.WaermeAn;
        if (Karte.WaermeAn)
        {
            GrenzenKlappen(false);
        }
        ChipMarkieren(_waermeChip, Karte.WaermeAn);
        AutomationProperties.SetName(_waermeChip, Karte.WaermeAn ? Texte.Gewaehlt(Texte.Waermekarte) : Texte.Waermekarte);
    }

    /// <summary>Nach jeder Aenderung draussen: im Hintergrund rechnen, der neueste Stand gewinnt.</summary>
    private void GrenzenLiveStarten(StadtFassung fassung, Spieldaten daten)
    {
        var stand = ++_grenzStand;
        if (_grenzenFertig.Task.IsCompleted)
        {
            _grenzenFertig = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }
        _grenzKopf.Text = Texte.GrenzenLiveRechnet;
        var uhr = Stopwatch.StartNew();
        _ = Hintergrund(Task.Run(() => GrenzenLive.Fuer(fassung, daten, _grenzVorrat))).ContinueWith(t => Dispatcher.UIThread.Post(() =>
        {
            if (stand != _grenzStand)
            {
                return;
            }
            if (t.IsFaulted)
            {
                _ordner.FehlerEinmal("Grenzen live", t.Exception);
                GrenzenLiveStand = null;
                _grenzFund = new StadtbauFund("Die Rechnung der Grenzen ist abgebrochen: " + t.Exception?.InnerException?.Message, "Bitte CC Bescheid geben.", true);
            }
            else
            {
                GrenzenLiveStand = t.Result;
                _grenzFund = t.Result.Fund();
            }
            GrenzLeisteZeigen();
            Karte.Waerme = GrenzenLiveStand;
            StadtteileRechnen();
            Messwerte.Reihe("Grenzen live im Hintergrund (Angabe)", uhr.Elapsed.TotalMilliseconds);
            AussenFundeZusammen();
            if (_aussenGeprueft.Task.IsCompleted)
            {
                AussenPruefungZeigen(fertig: true);
            }
            _grenzenFertig.TrySetResult();
        }), TaskScheduler.Default);
    }

    /// <summary>Funde der Pruefung plus „Stadt zu teuer“.</summary>
    private void AussenFundeZusammen() =>
        AussenFunde = _grenzFund is { } f ? GrenzenLive.Zuerst(_aussenPruefFunde, f) : _aussenPruefFunde;

    private void GrenzLeisteZeigen()
    {
        if (GrenzenLiveStand is not { } g)
        {
            _grenzKopf.Text = Texte.GrenzenLive;
            return;
        }
        var (d, a) = g.Teuerstes;
        var anteil = g.Anteil;
        var kopf = Texte.GrenzenLiveKopf(d, a, StadtbauGrenzen.Dreiecke, StadtbauGrenzen.Aufrufe);
        _grenzKopf.Text = Texte.GrenzenLive + ": " + kopf;
        GrenzKopfRot = anteil > 1;
        _grenzKopf.Farbe(TextBlock.ForegroundProperty, GrenzKopfRot ? "Pinsel.red" : "Pinsel.text");
        _grenzKurz.Text = Texte.GrenzenProzent(anteil);
        _grenzKurz.Farbe(TextBlock.ForegroundProperty, GrenzKopfRot ? "Pinsel.red" : "Pinsel.text");
        GrenzNameSetzen();
        _grenzLiveBalken.Value = Math.Min(100, anteil * 100);
        _grenzLiveBalken.Farbe(ProgressBar.ForegroundProperty, anteil > 1 ? "Pinsel.red" : anteil >= GrenzenLive.GelbAb ? "Pinsel.yellow" : "Pinsel.green");
        // Welle S 0.55.0: grosse Karten zeigt das Spiel nur mit Nachladen (nie ganz): teuerster Stadtteil und Netzdaten
        _grenzGesamt.Text = g.Kacheln is not null ? Texte.GrenzenLiveGeladen(g.GeladenBytes / 1048576.0) : Texte.GrenzenLiveGesamt(g.Gesamt.Dreiecke, g.Gesamt.Aufrufe);
        _grenzNah.Text = g.Teuerste is { } tk ? Texte.GrenzenLiveStadtteil(tk.Kachel.Name, tk.Dreiecke, tk.Aufrufe) : Texte.GrenzenLiveNah(g.Nah.Dreiecke, g.Nah.Aufrufe);
        _grenzStufen.Text = g.StufenInfo;
        AutomationProperties.SetName(_grenzLiveBalken, Texte.GrenzenLive + ": " + kopf);
    }

    /// <summary>Start-Test: eine Taste wie vom Fenster (ohne Fokus in einem Textfeld).</summary>
    internal void TasteFuerTests(Key taste) =>
        TasteGedrueckt(this, new KeyEventArgs { Key = taste, KeyModifiers = KeyModifiers.None, RoutedEvent = Control.KeyDownEvent });
}
