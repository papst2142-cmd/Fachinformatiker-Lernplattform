using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Kopfzeile und Spalten: links Stuecke, rechts Auswahl und Pruefung, dazwischen das Bild (Karte, Grundriss oder 3D). Im schmalen
/// Fenster (Tablet, Handy) liegen die Spalten ueber dem Bild und klappen mit „Stücke“ und „Auswahl“ auf; Bereich, Projekt und
/// Einstellungen stehen dann in Menues.
/// </summary>
public sealed partial class Hauptansicht
{
    /// <summary>Darunter liegen die Spalten ueber dem Bild.</summary>
    internal const double SchmalUnter = 1240;

    /// <summary>Darunter stehen Name und Speicherstand untereinander und „Menü“ nur als Zeichen.</summary>
    internal const double KleinUnter = 1000;

    /// <summary>Darunter (Handy) hat die Kopfzeile zwei Reihen: oben Menue, Bereich, Name, Pfeile, unten Spalten und Karte/3D.</summary>
    internal const double HandyUnter = 620;

    /// <summary>Darunter steht der Bereich kurz („Entwerfen“, „Räume“), damit Name und Speicherstand Platz haben.</summary>
    internal const double KurzUnter = 720;

    private const double SpalteLinks = 276, SpalteRechts = 296;

    private enum Seite
    {
        Keine,
        Links,
        Rechts,
    }

    /// <summary>Eine Ansicht mit linker Spalte, Bild und rechter Spalte.</summary>
    private sealed record Spalten(Grid Raster, Border Links, Fussleiste Fuss, Border Rechts);

    private readonly List<Spalten> _spalten = [];
    private bool _schmal, _leisteSchmal, _handy;
    private Seite _offeneSeite;
    private Button _menueKnopf = null!, _stueckeKnopf = null!, _auswahlKnopf = null!, _bereichKnopf = null!, _zweiD = null!;
    private Border _bereichRahmen = null!, _artRahmen = null!;
    private StackPanel _kopfRechts = null!, _titelStapel = null!, _kopfLinks = null!;
    private Panel _kopfEnde = null!;
    private Control _pfeile = null!;
    private Grid _kopfZeile = null!, _kopfZwei = null!;
    private readonly StackPanel _allesMenue = new() { Spacing = 0 }, _bereichMenue = new() { Spacing = 2 };

    /// <summary>Liegen die Spalten ueber dem Bild?</summary>
    internal bool Schmal => _schmal;

    /// <summary>Start-Test: „Karte“ oder „Grundriss“ neben „3D“.</summary>
    internal Button ZweiDKnopf => _zweiD;

    /// <summary>Start-Test: die Knoepfe, die im schmalen Fenster die Spalten aufklappen.</summary>
    internal (Button Stuecke, Button Auswahl) SpaltenKnoepfe => (_stueckeKnopf, _auswahlKnopf);

    private Grid SpaltenBauen(Grid raster, Control links, Fussleiste fuss, Control rechts)
    {
        static Border Rahmen(Control inhalt, Thickness rand)
        {
            inhalt.Margin = new Thickness(0);
            return new Border { Child = inhalt, Padding = rand };
        }
        var s = new Spalten(raster, Rahmen(links, new Thickness(12, 12, 0, 12)), fuss, Rahmen(rechts, new Thickness(0, 12, 0, 12)));
        fuss.Raster.Margin = new Thickness(12);
        raster.Children.Add(fuss.Raster);
        raster.Children.Add(s.Links);
        raster.Children.Add(s.Rechts);
        _spalten.Add(s);
        SpalteLegen(s);
        return raster;
    }

    private void SpalteLegen(Spalten s)
    {
        s.Raster.ColumnDefinitions = new ColumnDefinitions(_schmal ? "*" : FormattableString.Invariant($"{SpalteLinks},*,{SpalteRechts}"));
        Grid.SetColumn(s.Fuss.Raster, _schmal ? 0 : 1);
        Grid.SetColumn(s.Rechts, _schmal ? 0 : 2);
        s.Fuss.Raster.Margin = new Thickness(_schmal ? 0 : 12);
        foreach (var (b, seite, breite) in new[] { (s.Links, Seite.Links, SpalteLinks + 24), (s.Rechts, Seite.Rechts, SpalteRechts + 12) })
        {
            var links = seite == Seite.Links;
            b.IsVisible = !_schmal || _offeneSeite == seite;
            b.Width = _schmal ? breite : double.NaN;
            b.HorizontalAlignment = !_schmal ? HorizontalAlignment.Stretch : links ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            b.Padding = links ? new Thickness(12, 12, _schmal ? 12 : 0, 12) : new Thickness(_schmal ? 12 : 0, 12, 12, 12);
            b.BoxShadow = _schmal ? BoxShadows.Parse("0 0 16 0 #50000000") : default;
            if (_schmal)
            {
                b.Farbe(Border.BackgroundProperty, "Pinsel.bg");
            }
            else
            {
                b.Background = null;
            }
        }
        s.Fuss.Frei(_schmal && _offeneSeite == Seite.Links ? SpalteLinks + 24 : 0, _schmal && _offeneSeite == Seite.Rechts ? SpalteRechts + 12 : 0);
        s.Fuss.Verstecken(_schmal && _offeneSeite != Seite.Keine && Bounds.Width < HandyUnter);
    }

    /// <summary>Spalte im schmalen Fenster auf- oder zuklappen (ein zweiter Tipp klappt sie zu, es ist nur eine offen).</summary>
    private void SeiteUmschalten(Seite seite)
    {
        if (SpielMitSpalten)
        {
            _spielOffen = _spielOffen == seite ? Seite.Keine : seite;
            RahmenZeigen();
            return;
        }
        _offeneSeite = _offeneSeite == seite ? Seite.Keine : seite;
        SpaltenLegen();
    }

    /// <summary>Ein Stueck ist gewaehlt oder es soll etwas im Bild getippt werden: das Bild ist wieder frei.</summary>
    private void SeiteZu()
    {
        if (_schmal && _offeneSeite != Seite.Keine)
        {
            _offeneSeite = Seite.Keine;
            SpaltenLegen();
        }
    }

    private void SpaltenLegen()
    {
        _leisteSchmal = _schmal && _offeneSeite != Seite.Keine && Bounds.Width < KleinUnter;
        foreach (var s in _spalten)
        {
            SpalteLegen(s);
        }
        LeisteZeigen();
        RahmenZeigen();
    }

    /// <summary>Breite des Fensters geaendert: Spalten daneben oder darueber, Kopfzeile lang oder kurz.</summary>
    private void BreiteGeaendert()
    {
        var schmal = Bounds.Width < SchmalUnter;
        if (schmal != _schmal)
        {
            _schmal = schmal;
            _offeneSeite = Seite.Keine;
            MenueZu();
        }
        SpaltenLegen();
    }

    // ---- Kopfzeile ------------------------------------------------------------------------------------

    /// <summary>Knoepfe nebeneinander ohne Luft in einem Rahmen (Bereich, Karte|3D).</summary>
    private static Border Umschalter(params Button[] knoepfe)
    {
        var reihe = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var k in knoepfe)
        {
            // die aeusseren Knoepfe folgen der Rundung des Rahmens
            const double Ecke = Schrift.Rundung - 1;
            var (erster, letzter) = (k == knoepfe[0], k == knoepfe[^1]);
            k.CornerRadius = new CornerRadius(erster ? Ecke : 0, letzter ? Ecke : 0, letzter ? Ecke : 0, erster ? Ecke : 0);
            k.BorderThickness = new Thickness(0);
            k.Margin = new Thickness(0);
            if (reihe.Children.Count > 0)
            {
                reihe.Children.Add(new Border { Width = 1 }.Farbe(Border.BackgroundProperty, "Pinsel.border_hi"));
            }
            reihe.Children.Add(k);
        }
        return new Border
        {
            Child = reihe,
            CornerRadius = new CornerRadius(Schrift.Rundung),
            BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Center,
        }.Farbe(Border.BorderBrushProperty, "Pinsel.border_hi").Farbe(Border.BackgroundProperty, "Pinsel.card_alt");
    }

    private static Button KopfKnopf(string text, string name, string tipp, Action aktion)
    {
        var k = Schrift.Knopf(text).Vorlese(name).Mit(tipp);
        k.Margin = new Thickness(0);
        k.Click += (_, _) => aktion();
        return k;
    }

    private Border KopfzeileBauen(Border bereich, Control pfeile, Button projekt, Button einstellungen)
    {
        _bereichRahmen = bereich;
        _menueKnopf = KopfKnopf("☰ " + Texte.KlappMenue, Texte.KlappMenue, Texte.MenueTipp, () => KopfMenue(_menueKnopf, _allesMenue));
        _stueckeKnopf = KopfKnopf(Texte.KlappStuecke, Texte.KlappStuecke, Texte.LeisteStueckeTipp, () => SeiteUmschalten(Seite.Links));
        _auswahlKnopf = KopfKnopf(Texte.KlappAuswahl, Texte.KlappAuswahl, Texte.LeisteAuswahlTipp, () => SeiteUmschalten(Seite.Rechts));
        _bereichKnopf = KopfKnopf(Texte.BereichStadt + " ▾", Texte.BereichStadt, Texte.BereichTipp, () => KopfMenue(_bereichKnopf, _bereichMenue));
        _zweiD = KopfKnopf(Texte.AlsKarte, Texte.AlsKarte, Texte.AlsKarteTipp, ZweiDZeigen);
        _artRahmen = Umschalter(_zweiD, _kopf[Texte.Ansicht3D]);
        _kopf[Texte.KlappMenue] = _menueKnopf;
        _kopf[Texte.BereichTipp] = _bereichKnopf;
        _pfeile = pfeile;
        _kopfLinks = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        _titelStapel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center, Children = { _titel, _speicherStand, _paketZeile } };
        _kopfRechts = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { projekt, einstellungen, _beenden } };
        _kopfZeile = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 12 };
        _kopfZeile.Children.Add(_kopfLinks);
        Grid.SetColumn(_titelStapel, 1);
        _kopfZeile.Children.Add(_titelStapel);
        _kopfEnde = new Panel();
        Grid.SetColumn(_kopfEnde, 2);
        _kopfZeile.Children.Add(_kopfEnde);
        _kopfZwei = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 8 };
        KopfReihenLegen();
        return new Border { Padding = new Thickness(12, 8), Child = new StackPanel { Spacing = 8, Children = { _kopfZeile, _kopfZwei } }, BorderThickness = new Thickness(0, 0, 0, 1) }
            .Farbe(Border.BackgroundProperty, "Pinsel.card").Farbe(Border.BorderBrushProperty, "Pinsel.border");
    }

    /// <summary>Verteilt die Knoepfe der Kopfzeile auf eine Reihe oder (Handy) auf zwei; es sind immer dieselben Knoepfe.</summary>
    private void KopfReihenLegen()
    {
        _kopfLinks.Children.Clear();
        _kopfEnde.Children.Clear();
        _kopfZwei.Children.Clear();
        Control[] links = _handy ? [_menueKnopf, _bereichRahmen, _bereichKnopf]
            : [_menueKnopf, _stueckeKnopf, _bereichRahmen, _bereichKnopf, _artRahmen, _spielRahmen, _pfeile];
        foreach (var c in links)
        {
            _kopfLinks.Children.Add(c);
        }
        _kopfEnde.Children.Add(_kopfRechts);
        _kopfEnde.Children.Add(_handy ? _pfeile : _auswahlKnopf);
        _kopfZwei.IsVisible = _handy;
        Control[] zwei = _handy ? [_stueckeKnopf, _artRahmen, _spielRahmen, _auswahlKnopf] : [];
        foreach (var c in zwei)
        {
            Grid.SetColumn(c, c == _stueckeKnopf ? 0 : c == _auswahlKnopf ? 2 : 1);
            _kopfZwei.Children.Add(c);
        }
        _artRahmen.HorizontalAlignment = _spielRahmen.HorizontalAlignment = _handy ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
    }

    /// <summary>Menue der Kopfzeile auf oder zu; „Menü“ und Bereich werden dafuer gefuellt.</summary>
    private void KopfMenue(Button anker, StackPanel menue)
    {
        if (_menueEbene.IsVisible && _menueAnker == anker)
        {
            MenueZu();
            return;
        }
        if (menue == _allesMenue)
        {
            if (_menueKarte.Child is ScrollViewer vorher)
            {
                vorher.Content = null;
            }
            _menueKarte.Child = null;
            _allesMenue.Children.Clear();
            _allesMenue.Children.Add(_projektMenue);
            _allesMenue.Children.Add(Trenner());
            _allesMenue.Children.Add(_einstellungenMenue);
            _allesMenue.Children.Add(Trenner());
            _allesMenue.Children.Add(MenueZeile(Texte.Beenden, Texte.KopfTipps[Texte.WerkzeugBeenden], BeendenKnopf, false));
        }
        else
        {
            _bereichMenue.Children.Clear();
            // am Handy ist in der Kopfzeile kein Platz fuer die drei Seiten von „Spiel“, dort stehen sie hier
            foreach (var name in (string[])[Texte.Draufsicht, Texte.Innenraeume, Texte.GebaeudeEntwerfen, .. Klein ? SpielSeiten : [Texte.SpielMenue]])
            {
                var z = MenueZeile(BereichName(name), Texte.KopfTipps[name], () => BereichOeffnen(name), name == BereichJetzt || (_geschichteOffen && name == SpielSeiteJetzt));
                z.IsEnabled = _kopf[name].IsEnabled;
                _bereichMenue.Children.Add(z);
            }
        }
        MenueZeigen(anker, menue);
    }

    private Button MenueZeile(string text, string tipp, Action aktion, bool an)
    {
        var k = Fussleiste.AlsEintrag(Schrift.Knopf(text, betont: an).Vorlese(an ? Texte.Gewaehlt(text) : text).Mit(tipp));
        if (!an)
        {
            k.Background = Brushes.Transparent;
            k.BorderThickness = new Thickness(0);
        }
        k.MinHeight = EintragHoehe;
        k.Click += (_, _) =>
        {
            MenueZu();
            aktion();
        };
        return k;
    }

    private void BereichOeffnen(string name)
    {
        if (name == Texte.SpielMenue)
        {
            SpielOeffnen();
        }
        else
        {
            ReiterGedrueckt(name);
        }
    }

    private static string BereichName(string name) => name == Texte.Draufsicht ? Texte.BereichStadt : name;

    /// <summary>Der Bereich, den das Fenster zeigt (Schluessel der Kopfzeile).</summary>
    private string BereichJetzt => ZeigtEntwurf ? Texte.GebaeudeEntwerfen : _geschichteOffen ? Texte.SpielMenue : _innen ? Texte.Innenraeume : Texte.Draufsicht;

    /// <summary>Die offene Seite unter „Spiel“.</summary>
    private string SpielSeiteJetzt => _seite ?? Texte.Spielgeschichte;

    /// <summary>Kopfzeile nach Bereich, Karte oder 3D und Breite des Fensters.</summary>
    private void RahmenZeigen()
    {
        if (_kopfZeile is null)
        {
            return;
        }
        var bereich = _projekt is null && !ZeigtEntwurf ? "" : BereichJetzt;
        var bild = _projekt is not null && (bereich == Texte.Draufsicht || bereich == Texte.Innenraeume);
        var klein = Klein;
        var bereichName = BereichName(bereich.Length == 0 ? Texte.Draufsicht : klein && bereich == Texte.SpielMenue ? SpielSeiteJetzt : bereich);
        var handy = _schmal && Bounds.Width < HandyUnter;
        if (handy != _handy)
        {
            _handy = handy;
            MenueZu();
            KopfReihenLegen();
        }
        // Handy quer: die Hoehe ist knapp, im Innenraum stehen die Knoepfe darum neben dem Raum
        foreach (var fuss in _innenFuss)
        {
            fuss.Seitlich = klein && Bounds.Width > Bounds.Height;
        }
        _grenzBalken.IsVisible = !(klein && Bounds.Width > Bounds.Height);
        _bereichRahmen.IsVisible = !_schmal;
        _bereichKnopf.IsVisible = _schmal && _projekt is not null;
        _bereichKnopf.Content = Schrift.Text((Bounds.Width >= KurzUnter ? bereichName : bereich == Texte.GebaeudeEntwerfen ? Texte.EntwerfenKurz : bereich == Texte.Innenraeume ? Texte.InnenraeumeKurz : bereichName) + " ▾", gewicht: FontWeight.SemiBold);
        AutomationProperties.SetName(_bereichKnopf, bereichName);
        _menueKnopf.IsVisible = _schmal;
        ((TextBlock)_menueKnopf.Content!).Text = klein ? "☰" : "☰ " + Texte.KlappMenue;
        _stueckeKnopf.IsVisible = _auswahlKnopf.IsVisible = _schmal && (bild || ZeigtEntwurf || SpielMitSpalten);
        SpaltenKnopfBeschriften(_stueckeKnopf, !SpielMitSpalten ? Texte.KlappStuecke : _seite == Texte.Quests ? Texte.KlappAufgaben : Texte.KlappPersonen,
            SpielMitSpalten ? Texte.KlappListeTipp : Texte.LeisteStueckeTipp);
        SpaltenKnopfBeschriften(_auswahlKnopf, SpielMitSpalten ? Texte.KlappPruefen : Texte.KlappAuswahl, SpielMitSpalten ? Texte.KlappPruefenTipp : Texte.LeisteAuswahlTipp);
        SpielSpaltenLegen();
        EntwurfRahmenZeigen();
        _kopfRechts.IsVisible = !_schmal;
        var offen = SpielMitSpalten ? _spielOffen : _offeneSeite;
        ChipFarbe(_stueckeKnopf, offen == Seite.Links);
        ChipFarbe(_auswahlKnopf, offen == Seite.Rechts);
        _artRahmen.IsVisible = bild;
        if (!ZeigtDrei && !ZeigtEntwurf && _status.Text == Texte.Ansicht3DBaut)
        {
            _status.Text = "";
        }
        _spielRahmen.IsVisible = _projekt is not null && bereich == Texte.SpielMenue && !klein;
        _kopfZwei.IsVisible = _handy && (_stueckeKnopf.IsVisible || _artRahmen.IsVisible || _spielRahmen.IsVisible);
        ((TextBlock)_zweiD.Content!).Text = _innen ? Texte.AlsGrundriss : Texte.AlsKarte;
        AutomationProperties.SetName(_zweiD, (_innen ? Texte.AlsGrundriss : Texte.AlsKarte) + (ZeigtDrei ? "" : ", " + Texte.SetzenGewaehlt));
        ReiterFarbe(_zweiD, !ZeigtDrei);
        _kopfZeile.ColumnSpacing = _handy ? 8 : 12;
        _titelStapel.Orientation = klein ? Orientation.Vertical : Orientation.Horizontal;
        _titelStapel.Spacing = klein ? 0 : 8;
        _titelStapel.HorizontalAlignment = _schmal ? HorizontalAlignment.Center : HorizontalAlignment.Right;
    }

    private static void SpaltenKnopfBeschriften(Button k, string text, string tipp)
    {
        if (k.Content is TextBlock t && t.Text != text)
        {
            t.Text = text;
            k.Vorlese(text).Mit(tipp);
        }
    }

    private static void ReiterFarbe(Button k, bool an)
    {
        if (an)
        {
            k.Farbe(Button.BackgroundProperty, "VerlaufW.primary");
        }
        else
        {
            k.Background = Brushes.Transparent;
        }
        (k.Content as TextBlock)?.Farbe(TextBlock.ForegroundProperty, an ? "Pinsel.on_accent" : "Pinsel.text");
    }
}
