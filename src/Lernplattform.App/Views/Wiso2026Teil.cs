using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Core.Pruefung.Wiso2026;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>Texte der WiSo-Ansicht im Format 2026 (PC = Handy).</summary>
public static class Wiso2026Texte
{
    public const string Titel = "AP2 · Wirtschafts- und Sozialkunde";
    public const string Hinweise = "Hinweise";
    public const string Aufgaben = "Aufgaben";
    public const string Bogen = "Lösungsbogen";
    public const string Anlage = "Gesetzesauszug";
    public const string Bild = "Bild";
    public const string Verbleibend = "verbleibend";
    public const string Abgeben = "Abgeben";
    public const string Abbrechen = "Abbrechen";
    public const string Fortschritt = "{0} von 30 Aufgaben im Lösungsbogen eingetragen";
    public const string AufgabeTitel = "Aufgabe {0}";
    public const string Zurueck = "← Aufgabe {0}";
    public const string Weiter = "Aufgabe {0} →";
    public const string EintragTitel = "Ihr Eintrag im Lösungsbogen";
    public const string Begriffe = "Begriffe";
    public const string Ergebnis = "Ergebnis (je Kästchen eine Ziffer, das Komma ist vorgedruckt)";
    public const string Auswertung = "Auswertung";
    public const string Richtig = "richtig";
    public const string Falsch = "falsch, richtig wäre";
    public const string Leer = "nicht ausgefüllt, richtig wäre";

    public static readonly string[] HinweisZeilen =
    [
        "30 Aufgaben · 60 Minuten · 100 Punkte. Hilfsmittel: ein einfacher Taschenrechner.",
        "Gewertet wird nur der Lösungsbogen. Tragen Sie je Kästchen eine Ziffer ein.",
        "Eine aus fünf und zwei aus sechs: Sie können die Antwort auch in der Aufgabe antippen, die Ziffer steht dann im Lösungsbogen.",
        "Reihenfolge und Zuordnung: je Kästchen die Ziffer des Schritts bzw. des Begriffs. Rechnung: das Komma ist vorgedruckt.",
        "Eine Aufgabe zählt nur, wenn alle ihre Kästchen stimmen.",
    ];

    public static string Form(WisoForm f) => f switch
    {
        WisoForm.EineAusFuenf => "eine aus fünf",
        WisoForm.ZweiAusSechs => "zwei aus sechs",
        WisoForm.Reihenfolge => "Reihenfolge",
        WisoForm.Zuordnung => "Zuordnung",
        _ => "Rechnung",
    };

    public static string Punkte(int p) => p.ToString(CultureInfo.InvariantCulture) + " Punkte";
}

/// <summary>
/// Teil-Thread L-D: Ansicht WiSo Format 2026 mit Aufgabenheft und Loesungsbogen. Breites Fenster: links die Aufgabe,
/// rechts der ganze Loesungsbogen; schmal: die Aufgabe, darunter ihre Zeile im Loesungsbogen, der ganze Bogen im Reiter.
/// </summary>
public sealed class Wiso2026Teil
{
    public const string ReiterHinweise = "hinweise";
    public const string ReiterAufgaben = "aufgaben";
    public const string ReiterBogen = "bogen";
    public const string ReiterAnlage = "anlage";
    public const string ReiterBild = "bild";

    private readonly StackPanel _koerper;
    private readonly WisoSatz _satz;
    private readonly WisoBogen _bogen;
    private readonly string _fachrichtung;
    private readonly Dictionary<(int, int), List<TextBox>> _kaestchen = new();
    private StackPanel? _inhalt;
    private Pillen? _reiterPillen;
    private TextBlock? _fortschritt;
    private string _reiter = ReiterHinweise;
    private int _aufgabe = 1;

    public Wiso2026Teil(StackPanel koerper, WisoSatz satz, WisoBogen bogen, string fachrichtung)
    {
        _koerper = koerper;
        _satz = satz;
        _bogen = bogen;
        _fachrichtung = fachrichtung;
    }

    public bool Bewertet { get; set; }

    /// <summary>Uebergabe an Thread L: Knopf „Abgeben“ (L wertet, speichert unter <see cref="WisoLader.Art"/> und zeigt die Auswertung).</summary>
    public event Action<WisoBogen>? Abgegeben;

    /// <summary>Knopf „Abbrechen“ (L fragt nach und beendet den Lauf).</summary>
    public event Action? Abgebrochen;

    /// <summary>Jede Aenderung am Bogen (L haelt den Laufzustand mit <see cref="WisoBogen.AlsJson"/> fest).</summary>
    public event Action<WisoBogen>? Geaendert;

    private TextBlock? _uhrText;

    /// <summary>Restzeit anzeigen (L stellt die Uhr jede Sekunde), ohne neu zu zeichnen.</summary>
    public void UhrZeigen(string text)
    {
        Uhr = text;
        if (_uhrText is not null)
        {
            _uhrText.Text = text;
        }
    }

    public string Uhr { get; set; } = "60:00";

    private bool ZweiSpalten => Schrift.Faktor < Schrift.UntereinanderAb && _koerper.Bounds.Width >= EchtFormatTeil.ZweiSpaltenAb * Schrift.Faktor;

    public void Zeigen(string reiter, int aufgabe)
    {
        _reiter = reiter;
        _aufgabe = aufgabe;
        _koerper.Children.Clear();
        var uhr = _uhrText = Schrift.Text(Uhr, "Zahl", FontWeight.Bold, "Pinsel.accent");
        var verbleibend = Schrift.Text(Wiso2026Texte.Verbleibend, "Klein", FontWeight.Normal, "Pinsel.muted");
        verbleibend.VerticalAlignment = VerticalAlignment.Bottom;
        verbleibend.Margin = new Thickness(10, 0, 0, 6);
        _fortschritt = Schrift.Text("", "Klein", FontWeight.Normal, "Pinsel.muted");
        var kopf = new StackPanel { Spacing = 6 };
        if (Bewertet)
        {
            var erreicht = _bogen.Erreicht;
            kopf.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children =
            {
                Schrift.Text(erreicht.ToString(CultureInfo.InvariantCulture), "Zahl", FontWeight.Bold, "Pinsel.accent"),
                Abstand(Schrift.Text("von 100 Punkten · " + Note(erreicht), "Klein", FontWeight.Normal, "Pinsel.muted"), 10, 6),
            } });
            kopf.Children.Add(Schrift.Text(string.Create(CultureInfo.InvariantCulture,
                $"{_satz.Aufgaben.Count(a => _bogen.Richtig(a.Nummer))} von 30 Aufgaben richtig"), "Klein", FontWeight.Normal, "Pinsel.muted"));
        }
        else
        {
            var abgeben = LernTeile.Knopf(Wiso2026Texte.Abgeben, true);
            abgeben.Click += (_, _) => Abgegeben?.Invoke(_bogen);
            var abbrechen = LernTeile.Knopf(Wiso2026Texte.Abbrechen);
            abbrechen.Click += (_, _) => Abgebrochen?.Invoke();
            kopf.Children.Add(new WrapPanel { Children = { new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 16, 8),
                Children = { uhr, verbleibend } }, abgeben, abbrechen } });
            kopf.Children.Add(_fortschritt);
        }
        _koerper.Children.Add(Schrift.KopfKarte(Wiso2026Texte.Titel, _satz.Firma, kopf));
        var reiterListe = new List<(string, string)>
        {
            (ReiterHinweise, Wiso2026Texte.Hinweise), (ReiterAufgaben, Wiso2026Texte.Aufgaben), (ReiterBogen, Bewertet ? Wiso2026Texte.Auswertung : Wiso2026Texte.Bogen),
        };
        if (_satz.Anlagen.Count > 0)
        {
            reiterListe.Add((ReiterAnlage, Wiso2026Texte.Anlage));
        }
        if (_satz.Bild is not null)
        {
            reiterListe.Add((ReiterBild, Wiso2026Texte.Bild));
        }
        _reiterPillen = new Pillen(reiterListe, _reiter, w => Zeigen(w, _aufgabe));
        _koerper.Children.Add(_reiterPillen);
        _inhalt = new StackPanel { Spacing = 14 };
        _koerper.Children.Add(_inhalt);
        Malen();
    }

    private static string Note(int p) => p switch
    {
        >= 92 => "Note 1 (sehr gut)",
        >= 81 => "Note 2 (gut)",
        >= 67 => "Note 3 (befriedigend)",
        >= 50 => "Note 4 (ausreichend)",
        >= 30 => "Note 5 (mangelhaft)",
        _ => "Note 6 (ungenügend)",
    };

    private void Malen()
    {
        _inhalt!.Children.Clear();
        _kaestchen.Clear();
        switch (_reiter)
        {
            case ReiterHinweise:
                var t = new StackPanel { Spacing = 8 };
                foreach (var z in _satz.Ausgangssituation)
                {
                    t.Children.Add(new LernText(z, "Normal", FontWeight.Normal, "Pinsel.text_soft"));
                }
                var h = new StackPanel { Spacing = 6 };
                foreach (var z in Wiso2026Texte.HinweisZeilen)
                {
                    h.Children.Add(new LernText("• " + z, "Normal", FontWeight.Normal, "Pinsel.text_soft"));
                }
                _inhalt.Children.Add(Schrift.KopfKarte(Wiso2026Texte.Hinweise, "Fachrichtung " + _fachrichtung, h));
                _inhalt.Children.Add(Schrift.KopfKarte("Ausgangssituation", _satz.Firma, t));
                break;
            case ReiterAnlage:
                foreach (var a in _satz.Anlagen)
                {
                    var p = new StackPanel { Spacing = 8 };
                    foreach (var z in a.Zeilen)
                    {
                        p.Children.Add(new LernText(z, "Normal", FontWeight.Normal, "Pinsel.text_soft"));
                    }
                    _inhalt.Children.Add(Schrift.KopfKarte(a.Titel, "Anlage", p, "Pinsel.cyan"));
                }
                break;
            case ReiterBild when _satz.Bild is { } bild:
                _inhalt.Children.Add(Schrift.KopfKarte(bild.Titel, Wiso2026Texte.Bild, Wiso2026Bild.Zeichnen(bild), "Pinsel.cyan"));
                break;
            case ReiterBogen:
                _inhalt.Children.Add(BogenKarte(spalten: ZweiSpalten ? 3 : 1));
                break;
            default:
                _inhalt.Children.Add(Nummernleiste());
                var aufgabe = AufgabeTeil();
                if (ZweiSpalten)
                {
                    var spalten = new Grid { ColumnDefinitions = new ColumnDefinitions("13*,14,7*") };
                    var rechts = BogenKarte(spalten: 1);
                    Grid.SetColumn(rechts, 2);
                    spalten.Children.Add(aufgabe);
                    spalten.Children.Add(rechts);
                    _inhalt.Children.Add(spalten);
                }
                else
                {
                    _inhalt.Children.Add(aufgabe);
                }
                break;
        }
        Fortschritt();
    }

    private void Fortschritt()
    {
        if (_fortschritt is not null)
        {
            _fortschritt.Text = string.Format(CultureInfo.InvariantCulture, Wiso2026Texte.Fortschritt, _bogen.AusgefuellteZeilen);
        }
    }

    // -- Nummernleiste: 30 kleine Felder, ausgefuellte gefuellt, die aktuelle mit Rand -------------------------------

    private WrapPanel Nummernleiste()
    {
        var leiste = new WrapPanel();
        foreach (var a in _satz.Aufgaben)
        {
            var nr = a.Nummer;
            var aktiv = nr == _aufgabe;
            var voll = _bogen.Ausgefuellt(nr);
            var feld = new Button
            {
                Content = Schrift.Text(nr.ToString(CultureInfo.InvariantCulture), "Klein", aktiv ? FontWeight.Bold : FontWeight.Normal,
                    aktiv ? "Pinsel.on_accent" : voll ? "Pinsel.text" : "Pinsel.text_dim"),
                Width = 36,
                Height = 32,
                Padding = new Thickness(0),
                Margin = new Thickness(0, 0, 6, 6),
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
            };
            if (Bewertet)
            {
                feld.Farbe(Button.BackgroundProperty, aktiv ? "Verlauf.primary" : "Pinsel.card_alt")
                    .Farbe(Button.BorderBrushProperty, _bogen.Richtig(nr) ? "Pinsel.green" : "Pinsel.red");
            }
            else
            {
                feld.Farbe(Button.BackgroundProperty, aktiv ? "Verlauf.primary" : voll ? "Pinsel.card_hi" : "Pinsel.card_alt")
                    .Farbe(Button.BorderBrushProperty, voll ? "Pinsel.accent" : "Pinsel.border");
            }
            Avalonia.Automation.AutomationProperties.SetName(feld, string.Format(CultureInfo.InvariantCulture, Wiso2026Texte.AufgabeTitel, nr));
            feld.Click += (_, _) => Zeigen(ReiterAufgaben, nr);
            leiste.Children.Add(feld);
        }
        return leiste;
    }

    // -- Aufgabe -------------------------------------------------------------------------------------------------------

    private StackPanel AufgabeTeil()
    {
        var a = _satz.Aufgaben[_aufgabe - 1];
        var spalte = new StackPanel { Spacing = 14 };
        if (a.Situation is { } s)
        {
            var sit = _satz.Situationen[s];
            var p = new StackPanel { Spacing = 6 };
            foreach (var z in sit.Text)
            {
                p.Children.Add(new LernText(z, "Normal", FontWeight.Normal, "Pinsel.text_soft"));
            }
            spalte.Children.Add(Schrift.KopfKarte(sit.Titel, null, p, "Pinsel.cyan"));
        }
        var inhalt = new StackPanel { Spacing = 10 };
        inhalt.Children.Add(Fett(a.Text));
        switch (a.Form)
        {
            case WisoForm.EineAusFuenf:
            case WisoForm.ZweiAusSechs:
                for (var i = 0; i < a.Optionen.Count; i++)
                {
                    inhalt.Children.Add(OptionZeile(a, i + 1));
                }
                break;
            case WisoForm.Reihenfolge:
                for (var i = 0; i < a.Schritte.Count; i++)
                {
                    inhalt.Children.Add(KaestchenZeile(a, i, a.Schritte[i]));
                }
                break;
            case WisoForm.Zuordnung:
                var begriffe = new StackPanel { Spacing = 4 };
                begriffe.Children.Add(LernTeile.Label(Beschriftungen(Wiso2026Texte.Begriffe)));
                for (var i = 0; i < a.Begriffe.Count; i++)
                {
                    begriffe.Children.Add(new LernText((i + 1).ToString(CultureInfo.InvariantCulture) + "  " + a.Begriffe[i], "Normal", FontWeight.Normal, "Pinsel.text"));
                }
                inhalt.Children.Add(Zeile(begriffe));
                for (var i = 0; i < a.Faelle.Count; i++)
                {
                    inhalt.Children.Add(KaestchenZeile(a, i, a.Faelle[i]));
                }
                break;
            default:
                inhalt.Children.Add(LernTeile.Label(Wiso2026Texte.Ergebnis));
                inhalt.Children.Add(BetragKaestchen(a));
                break;
        }
        spalte.Children.Add(Schrift.KopfKarte(string.Format(CultureInfo.InvariantCulture, Wiso2026Texte.AufgabeTitel, a.Nummer),
            Wiso2026Texte.Punkte(a.Punkte) + " · " + Wiso2026Texte.Form(a.Form), inhalt));
        if (!ZweiSpalten)
        {
            spalte.Children.Add(Schrift.KopfKarte(Wiso2026Texte.EintragTitel, string.Format(CultureInfo.InvariantCulture, Wiso2026Texte.AufgabeTitel, a.Nummer),
                BogenZeile(a, mitNummer: false)));
        }
        var nav = new WrapPanel();
        if (a.Nummer > 1)
        {
            var z = LernTeile.Knopf(string.Format(CultureInfo.InvariantCulture, Wiso2026Texte.Zurueck, a.Nummer - 1));
            z.Click += (_, _) => Zeigen(ReiterAufgaben, a.Nummer - 1);
            nav.Children.Add(z);
        }
        if (a.Nummer < _satz.Aufgaben.Count)
        {
            var w = LernTeile.Knopf(string.Format(CultureInfo.InvariantCulture, Wiso2026Texte.Weiter, a.Nummer + 1), true);
            w.Click += (_, _) => Zeigen(ReiterAufgaben, a.Nummer + 1);
            nav.Children.Add(w);
        }
        spalte.Children.Add(nav);
        return spalte;
    }

    private static string Beschriftungen(string t) => t;

    /// <summary>Text mit **fett** markierten Stellen (hervorgehobene Verneinung wie im Heft).</summary>
    private static TextBlock Fett(string text)
    {
        var block = Schrift.Text("", "Normal", FontWeight.Normal, "Pinsel.text");
        block.Inlines ??= [];
        var teile = text.Split("**");
        for (var i = 0; i < teile.Length; i++)
        {
            if (teile[i].Length > 0)
            {
                block.Inlines.Add(new Run(teile[i]) { FontWeight = i % 2 == 1 ? FontWeight.Bold : FontWeight.Normal,
                    TextDecorations = i % 2 == 1 ? TextDecorations.Underline : null });
            }
        }
        return block;
    }

    private Border OptionZeile(WisoAufgabe a, int option)
    {
        var gewaehlt = _bogen.Gewaehlt(a.Nummer, option);
        var ziffer = new Border
        {
            Width = 30, Height = 30, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Top,
            Child = new TextBlock { Text = option.ToString(CultureInfo.InvariantCulture), FontWeight = FontWeight.Bold,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                .Farbe(TextBlock.ForegroundProperty, gewaehlt ? "Pinsel.on_accent" : "Pinsel.text"),
        }.Farbe(Border.BackgroundProperty, gewaehlt ? "Verlauf.primary" : "Pinsel.card").Farbe(Border.BorderBrushProperty, gewaehlt ? "Pinsel.accent" : "Pinsel.border_hi");
        var text = new LernText(a.Optionen[option - 1], "Normal", gewaehlt ? FontWeight.Bold : FontWeight.Normal, "Pinsel.text_soft")
        {
            Margin = new Thickness(12, 4, 0, 0),
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        Grid.SetColumn(text, 1);
        grid.Children.Add(ziffer);
        grid.Children.Add(text);
        var rahmen = new Border
        {
            Child = grid, Padding = new Thickness(10, 8), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(gewaehlt ? 2 : 1),
            Cursor = new Cursor(StandardCursorType.Hand),
        }.Farbe(Border.BackgroundProperty, "Pinsel.card_alt").Farbe(Border.BorderBrushProperty, gewaehlt ? "Pinsel.accent" : "Pinsel.border");
        if (Bewertet)
        {
            var richtig = a.Loesung.Contains(option);
            if (richtig || gewaehlt)
            {
                rahmen.Farbe(Border.BorderBrushProperty, richtig ? "Pinsel.green" : "Pinsel.red");
            }
        }
        else
        {
            rahmen.PointerReleased += (_, _) =>
            {
                _bogen.Waehlen(a.Nummer, option);
                Geaendert?.Invoke(_bogen);
                Zeigen(ReiterAufgaben, a.Nummer);
            };
        }
        return rahmen;
    }

    private Border KaestchenZeile(WisoAufgabe a, int i, string text)
    {
        var buchstabe = ((char)('a' + i)).ToString();
        var t = new LernText(buchstabe + ")  " + text, "Normal", FontWeight.Normal, "Pinsel.text_soft") { Margin = new Thickness(12, 4, 0, 0) };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        var k = Kaestchen(a, i);
        k.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(t, 1);
        grid.Children.Add(k);
        grid.Children.Add(t);
        return Zeile(grid);
    }

    private StackPanel BetragKaestchen(WisoAufgabe a)
    {
        var reihe = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        for (var i = 0; i < a.Kaestchen; i++)
        {
            if (i == a.VorKomma && a.NachKomma > 0)
            {
                reihe.Children.Add(Abstand(Schrift.Text(",", "Gross", FontWeight.Bold, "Pinsel.text"), 0, 0));
            }
            reihe.Children.Add(Kaestchen(a, i));
        }
        reihe.Children.Add(Abstand(Schrift.Text(a.Einheit, "Normal", FontWeight.Bold, "Pinsel.text"), 6, 6));
        return reihe;
    }

    // -- Loesungsbogen -------------------------------------------------------------------------------------------------

    private Border BogenKarte(int spalten)
    {
        var raster = new Grid { ColumnDefinitions = new ColumnDefinitions(string.Join(",28,", Enumerable.Repeat("*", spalten))) };
        var proSpalte = (_satz.Aufgaben.Count + spalten - 1) / spalten;
        for (var s = 0; s < spalten; s++)
        {
            var liste = new StackPanel { Spacing = 4 };
            foreach (var a in _satz.Aufgaben.Skip(s * proSpalte).Take(proSpalte))
            {
                liste.Children.Add(BogenZeile(a, mitNummer: true));
            }
            Grid.SetColumn(liste, s * 2);
            raster.Children.Add(liste);
        }
        return Schrift.KopfKarte(Bewertet ? Wiso2026Texte.Auswertung : Wiso2026Texte.Bogen, "Fachrichtung " + _fachrichtung, raster);
    }

    private Control BogenZeile(WisoAufgabe a, bool mitNummer)
    {
        var aktiv = mitNummer && a.Nummer == _aufgabe && _reiter == ReiterAufgaben;
        var reihe = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        if (mitNummer)
        {
            reihe.Children.Add(new TextBlock { Text = a.Nummer.ToString(CultureInfo.InvariantCulture), Width = 28, FontWeight = FontWeight.Bold,
                VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Right, Margin = new Thickness(0, 0, 8, 0) }
                .Groesse("Klein").Farbe(TextBlock.ForegroundProperty, aktiv ? "Pinsel.accent" : "Pinsel.text_dim"));
        }
        for (var i = 0; i < a.Kaestchen; i++)
        {
            if (a.Form == WisoForm.Rechnung && i == a.VorKomma && a.NachKomma > 0)
            {
                reihe.Children.Add(new TextBlock { Text = ",", FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Bottom }
                    .Farbe(TextBlock.ForegroundProperty, "Pinsel.text"));
            }
            var spalte = new StackPanel { Spacing = 0 };
            if (a.Form is WisoForm.Reihenfolge or WisoForm.Zuordnung)
            {
                spalte.Children.Add(new TextBlock { Text = ((char)('a' + i)).ToString(), HorizontalAlignment = HorizontalAlignment.Center }
                    .Groesse("Winzig").Farbe(TextBlock.ForegroundProperty, "Pinsel.muted"));
            }
            spalte.Children.Add(Kaestchen(a, i, klein: mitNummer));
            reihe.Children.Add(spalte);
        }
        if (a.Form == WisoForm.Rechnung)
        {
            reihe.Children.Add(new TextBlock { Text = a.Einheit, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) }
                .Farbe(TextBlock.ForegroundProperty, "Pinsel.text"));
        }
        Control zeile = reihe;
        if (Bewertet)
        {
            var richtig = _bogen.Richtig(a.Nummer);
            var leer = !_bogen.Ausgefuellt(a.Nummer);
            var soll = a.Form == WisoForm.Rechnung ? a.LoesungBetrag + " " + a.Einheit : string.Join(" ", a.Soll);
            var urteil = Schrift.Text(richtig ? "✓ " + Wiso2026Texte.Richtig + " · " + Wiso2026Texte.Punkte(a.Punkte)
                : "✗ " + (leer ? Wiso2026Texte.Leer : Wiso2026Texte.Falsch) + ": " + soll, "Winzig", FontWeight.Bold, richtig ? "Pinsel.green" : "Pinsel.red");
            urteil.Margin = new Thickness(mitNummer ? 40 : 0, 2, 0, 0);
            zeile = new StackPanel { Children = { reihe, urteil } };
        }
        var rahmen = new Border
        {
            Child = zeile,
            Padding = new Thickness(4, 3),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(aktiv ? 2 : 0),
        };
        if (aktiv)
        {
            rahmen.Farbe(Border.BorderBrushProperty, "Pinsel.accent").Farbe(Border.BackgroundProperty, "Pinsel.card_alt");
        }
        if (mitNummer && !Bewertet)
        {
            rahmen.PointerReleased += (_, e) =>
            {
                if (e.Source is not TextBox)
                {
                    Zeigen(ReiterAufgaben, a.Nummer);
                }
            };
        }
        return rahmen;
    }

    /// <summary>Ein Kaestchen fuer eine Ziffer. Aufgabe und Bogen zeigen dasselbe Feld des <see cref="WisoBogen"/>.</summary>
    private Control Kaestchen(WisoAufgabe a, int i, bool klein = false)
    {
        var wert = _bogen.Zeile(a.Nummer)[i];
        var groesse = klein ? 26.0 : 34.0;
        if (Bewertet)
        {
            var ok = a.Form switch
            {
                WisoForm.ZweiAusSechs => a.Soll.Contains(wert),
                WisoForm.Rechnung => _bogen.Richtig(a.Nummer),
                _ => a.Soll[i] == wert,
            };
            return new Border
            {
                Width = groesse, Height = groesse, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(4),
                Child = new TextBlock { Text = wert, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                    .Farbe(TextBlock.ForegroundProperty, "Pinsel.text"),
            }.Farbe(Border.BackgroundProperty, "Pinsel.card").Farbe(Border.BorderBrushProperty, ok ? "Pinsel.green" : "Pinsel.red");
        }
        var feld = new TextBox
        {
            Text = wert,
            MaxLength = 1,
            Width = groesse,
            Height = groesse,
            MinHeight = 0,
            MinWidth = 0,
            Padding = new Thickness(0),
            FontWeight = FontWeight.Bold,
            TextAlignment = TextAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(1.5),
        }.Farbe(TextBox.BorderBrushProperty, wert.Length > 0 ? "Pinsel.accent" : "Pinsel.border_hi");
        Avalonia.Automation.AutomationProperties.SetName(feld, string.Format(CultureInfo.InvariantCulture, "Aufgabe {0}, Kästchen {1}", a.Nummer, i + 1));
        if (!_kaestchen.TryGetValue((a.Nummer, i), out var gleiche))
        {
            _kaestchen[(a.Nummer, i)] = gleiche = [];
        }
        gleiche.Add(feld);
        feld.TextChanged += (_, _) =>
        {
            _bogen.Setzen(a.Nummer, i, feld.Text ?? "");
            var jetzt = _bogen.Zeile(a.Nummer)[i];
            if ((feld.Text ?? "") != jetzt)
            {
                feld.Text = jetzt;
                return;
            }
            feld.Farbe(TextBox.BorderBrushProperty, jetzt.Length > 0 ? "Pinsel.accent" : "Pinsel.border_hi");
            foreach (var andere in _kaestchen[(a.Nummer, i)].Where(x => x != feld && x.Text != jetzt))
            {
                andere.Text = jetzt;
            }
            Fortschritt();
            Geaendert?.Invoke(_bogen);
        };
        return feld;
    }

    // -- Bausteine -----------------------------------------------------------------------------------------------------

    private static Border Zeile(Control inhalt) => new Border
    {
        Child = inhalt,
        Padding = new Thickness(12, 8),
        CornerRadius = new CornerRadius(12),
        BorderThickness = new Thickness(1),
    }.Farbe(Border.BackgroundProperty, "Pinsel.card_alt").Farbe(Border.BorderBrushProperty, "Pinsel.border");

    private static T Abstand<T>(T element, double links, double unten) where T : Control
    {
        element.Margin = new Thickness(links, 0, 0, unten);
        element.VerticalAlignment = VerticalAlignment.Bottom;
        return element;
    }
}
