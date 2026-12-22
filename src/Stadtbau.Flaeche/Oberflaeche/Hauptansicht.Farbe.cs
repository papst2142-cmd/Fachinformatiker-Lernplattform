using Lernplattform.Core.Spiel.Probe;
using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// S 0.31.0 (Sammelliste 264, Weisung P12-130 Frage 3 = c; Tuer-Farben Nico 10.11.2026): Knopf „Farbe“ unter
/// „Ausgewähltes Stück“ an jedem Gebaeude (Ort, Gebaeude ohne Ort, eigenes Gebaeude). Er klappt die
/// <see cref="FarbWahl"/> auf; jede Wahl ist ein Schritt im Verlauf, die Vorschau in 2D und 3D folgt sofort.
/// </summary>
public sealed partial class Hauptansicht
{
    private bool _farbeOffen;

    /// <summary>Start-Test: die offene Farbwahl (null = zu).</summary>
    internal FarbWahl? Farbwahl { get; private set; }

    /// <summary>Start-Test: Knopf „Farbe“ (null = kein Gebaeude gewaehlt).</summary>
    internal Button? FarbeKnopf { get; private set; }

    private void FarbeTeil(AussenStelle s)
    {
        Farbwahl = null;
        FarbeKnopf = null;
        if (_projekt is null || AussenBearbeitung.FarbKennung(_projekt.AussenStand, s) is not { } kennung)
        {
            return;
        }
        var ab = _aussenAuswahl.Children.Count;
        var stand = _projekt.AussenStand;
        foreach (var teil in Gebaeudefarben.AlleSchluessel)
        {
            _aussenAuswahl.Children.Add(FarbeZeile(teil, AussenBearbeitung.FarbeVon(stand, kennung, teil), _projekt.NurLesen, wert => FarbeSetzen(kennung, teil, wert), AussenAuswahlZeigen));
        }
        var vorher = Schrift.Knopf(Texte.FarbeWieVorher).Vorlese(Texte.FarbeWieVorher).Mit(Texte.FarbeWieVorherTipp);
        vorher.IsEnabled = !_projekt.NurLesen && Gebaeudefarben.AlleSchluessel.Any(t => AussenBearbeitung.FarbeVon(stand, kennung, t) is not null);
        vorher.Click += (_, _) => FarbenWieVorher(kennung);
        _aussenAuswahl.Children.Add(vorher);
        if (_farbeOffen && !_projekt.NurLesen)
        {
            Farbwahl = new FarbWahl(
                teil => AussenBearbeitung.FarbeVon(_projekt.AussenStand, kennung, teil),
                (teil, wert) => FarbeSetzen(kennung, teil, wert), mitTeilen: false);
            _aussenAuswahl.Children.Add(Farbwahl.Ansicht);
        }
        AuswahlGruppe("farben", Texte.GruppeFarben, ab, offen: true);
    }

    /// <summary>Drei Farben je Teil gleich in der Karte (Entwurf GU-55); alle anderen hinter „Mehr“.</summary>
    private static string[] KurzeFarben(string teil) => teil switch
    {
        "fassade" => ["#F2EFE8", "#E3CFA0", "#8FB4D6"],
        "dach" => ["#4A4E54", "#A8452E", "#3E6B48"],
        "rahmen" => ["#F2EFE8", "#7A5236", "#4A4E54"],
        _ => ["weiss", "braun", "blau"],
    };

    /// <summary>Eine Zeile der Karte „Farben“: Teil, drei Farbfelder, „Mehr“. Eine andere gewaehlte Farbe steht im dritten Feld.</summary>
    private Grid FarbeZeile(string teil, string? jetzt, bool gesperrt, Action<string?> setzen, Action neuZeigen)
    {
        var name = Gebaeudefarben.TeilName(teil);
        var tuer = teil == Gebaeudefarben.TuerSchluessel;
        var werte = KurzeFarben(teil);
        if (jetzt is not null && !werte.Contains(jetzt, StringComparer.OrdinalIgnoreCase))
        {
            werte[2] = jetzt;
        }
        // mit dem Finger steht der Name ueber den Feldern: jedes Feld ist dann breit genug zum Tippen
        var finger = Schrift.Finger;
        var zeile = finger
            ? new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,Auto"), RowDefinitions = new RowDefinitions("Auto,Auto"), ColumnSpacing = 6, RowSpacing = 4 }
            : new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,Auto,Auto"), ColumnSpacing = 4 };
        var titel = Schrift.Text(name, "Klein", FontWeight.Bold);
        titel.VerticalAlignment = VerticalAlignment.Center;
        titel.TextWrapping = TextWrapping.NoWrap;
        if (finger)
        {
            Grid.SetColumnSpan(titel, 4);
        }
        zeile.Children.Add(titel);
        for (var i = 0; i < werte.Length; i++)
        {
            var wert = werte[i];
            var gewaehlt = string.Equals(jetzt, wert, StringComparison.OrdinalIgnoreCase);
            var farbe = tuer ? Gebaeudefarben.TuerVarianten.FirstOrDefault(v => v.Id == wert) is { Wert: { } v1 } ? v1 : wert : wert;
            var farbname = (tuer ? Gebaeudefarben.TuerName(wert) : Gebaeudefarben.Feste.FirstOrDefault(f => string.Equals(f.Wert, wert, StringComparison.OrdinalIgnoreCase)).Name) ?? wert;
            var feld = new Button
            {
                Content = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Background = new SolidColorBrush(Color.Parse(farbe)),
                    BorderThickness = new Thickness(1),
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch,
                }.Farbe(Border.BorderBrushProperty, "Pinsel.field_border"),
                Width = finger ? double.NaN : 36,
                HorizontalAlignment = finger ? HorizontalAlignment.Stretch : HorizontalAlignment.Left,
                Height = Button.Bedienhoehe,
                Padding = new Thickness(gewaehlt ? 1 : 3),
                Margin = new Thickness(0),
                CornerRadius = new CornerRadius(9),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(gewaehlt ? 3 : 1),
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch,
                IsEnabled = !gesperrt,
            }.Farbe(Button.BorderBrushProperty, gewaehlt ? "Pinsel.accent" : "Pinsel.card")
                .Vorlese(name + " " + farbname + (gewaehlt ? ", gewählt" : "")).Mit(name + ": " + farbname);
            feld.Click += (_, _) => setzen(wert);
            Grid.SetColumn(feld, finger ? i : i + 1);
            Grid.SetRow(feld, finger ? 1 : 0);
            zeile.Children.Add(feld);
        }
        var offen = _farbeOffen && FarbWahl.Teil == teil;
        var mehr = Schrift.Knopf(Texte.FarbeMehr + (offen ? " ▴" : " ▾"), betont: offen).Vorlese(name + ": " + Texte.FarbeMehr).Mit(Texte.FarbeMehrTipp(name));
        mehr.Margin = new Thickness(0);
        mehr.Padding = new Thickness(8, mehr.Padding.Top);
        mehr.IsEnabled = !gesperrt;
        mehr.Click += (_, _) =>
        {
            _farbeOffen = !offen;
            FarbWahl.Teil = teil;
            neuZeigen();
        };
        if (teil == Gebaeudefarben.Teile[0])
        {
            FarbeKnopf = mehr;
        }
        Grid.SetColumn(mehr, finger ? 3 : 4);
        Grid.SetRow(mehr, finger ? 1 : 0);
        zeile.Children.Add(mehr);
        return zeile;
    }

    /// <summary>Alle Farben dieses Gebaeudes wieder wie vorher (ein Schritt im Verlauf).</summary>
    public void FarbenWieVorher(string kennung)
    {
        if (_projekt is null || _projekt.NurLesen)
        {
            return;
        }
        var gewaehlt = Karte.Auswahl;
        _projekt.AussenAendern(Texte.FarbeWieVorher, aa =>
        {
            foreach (var teil in Gebaeudefarben.AlleSchluessel)
            {
                if (AussenBearbeitung.FarbeVon(aa, kennung, teil) is not null)
                {
                    AussenBearbeitung.FarbeSetzen(aa, kennung, teil, null);
                }
            }
        });
        if (gewaehlt is not null && AussenBearbeitung.Gueltig(_projekt.AussenStand, gewaehlt))
        {
            Karte.Waehlen(gewaehlt);
        }
    }

    /// <summary>Farbe eines Teils setzen (ein Schritt; auch fuer den Start-Test).</summary>
    public void FarbeSetzen(string kennung, string teil, string? wert)
    {
        if (_projekt is null || _projekt.NurLesen)
        {
            return;
        }
        var gewaehlt = Karte.Auswahl;
        _projekt.AussenAendern(Texte.FarbeSchritt(Gebaeudefarben.TeilName(teil)), aa => AussenBearbeitung.FarbeSetzen(aa, kennung, teil, wert));
        if (gewaehlt is not null && AussenBearbeitung.Gueltig(_projekt.AussenStand, gewaehlt))
        {
            Karte.Waehlen(gewaehlt);
        }
    }
}
