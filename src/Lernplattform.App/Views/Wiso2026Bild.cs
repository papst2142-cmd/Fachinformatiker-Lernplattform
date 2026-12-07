using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Core.Pruefung.Wiso2026;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>
/// Teil-Thread L-D (Weisung L-10 Frage 5 a): das Bild eines WiSo-Satzes, nur aus Formen gezeichnet (keine fremde Grafik).
/// Balken mit Werten und Gruppen, Organigramm mit Linien- und Stabsstellen, Sicherheitszeichen aus Form und Farbe.
/// </summary>
public static class Wiso2026Bild
{
    /// <summary>Feste Farben der Sicherheitszeichen (nach Farbe, nicht nach Farbwelt).</summary>
    private static readonly Dictionary<string, Color> Zeichenfarben = new(StringComparer.Ordinal)
    {
        ["blau"] = Color.Parse("#005387"),
        ["rot"] = Color.Parse("#C1121C"),
        ["gelb"] = Color.Parse("#F9A800"),
        ["gruen"] = Color.Parse("#237F52"),
    };

    private static readonly string[] Gruppenfarben = ["Pinsel.accent", "Pinsel.pink", "Pinsel.cyan"];

    public static Control Zeichnen(WisoBild bild) => bild.Art switch
    {
        WisoBild.ArtBalken => Balken(bild),
        WisoBild.ArtOrganigramm => OrganigrammPassend(bild),
        _ => Zeichen(bild),
    };

    private static string Zahl(double w) => w.ToString("#,##0.##", CultureInfo.GetCultureInfo("de-DE"));

    private static Control Balken(WisoBild bild)
    {
        const double hoehe = 200;
        var groesster = bild.Balken.SelectMany(b => b.Werte).DefaultIfEmpty(1).Max();
        var reihe = new Grid { ColumnDefinitions = new ColumnDefinitions(string.Join(",", bild.Balken.Select(_ => "*"))) };
        for (var i = 0; i < bild.Balken.Count; i++)
        {
            var b = bild.Balken[i];
            var saeulen = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom, Height = hoehe + 24 };
            for (var g = 0; g < b.Werte.Count; g++)
            {
                var w = b.Werte[g];
                var saeule = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Spacing = 2 };
                saeule.Children.Add(new TextBlock { Text = Zahl(w), HorizontalAlignment = HorizontalAlignment.Center }.Groesse("Winzig")
                    .Farbe(TextBlock.ForegroundProperty, "Pinsel.text"));
                saeule.Children.Add(new Border { Width = b.Werte.Count > 1 ? 26 : 40, Height = Math.Max(2, hoehe * w / groesster),
                    CornerRadius = new CornerRadius(4, 4, 0, 0) }.Farbe(Border.BackgroundProperty, Gruppenfarben[g % Gruppenfarben.Length]));
                saeulen.Children.Add(saeule);
            }
            var spalte = new StackPanel { Spacing = 4, Children =
            {
                saeulen,
                new Border { Height = 1 }.Farbe(Border.BackgroundProperty, "Pinsel.border_hi"),
                new TextBlock { Text = b.Name, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }
                    .Groesse("Klein").Farbe(TextBlock.ForegroundProperty, "Pinsel.text_soft"),
            } };
            Grid.SetColumn(spalte, i);
            reihe.Children.Add(spalte);
        }
        var alles = new StackPanel { Spacing = 10 };
        alles.Children.Add(new TextBlock { Text = "Angaben in " + bild.Einheit }.Groesse("Klein").Farbe(TextBlock.ForegroundProperty, "Pinsel.muted"));
        alles.Children.Add(reihe);
        if (bild.Gruppen.Count > 0)
        {
            var legende = new WrapPanel();
            for (var g = 0; g < bild.Gruppen.Count; g++)
            {
                legende.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 0, 16, 0), Children =
                {
                    new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(3) }.Farbe(Border.BackgroundProperty, Gruppenfarben[g % Gruppenfarben.Length]),
                    new TextBlock { Text = bild.Gruppen[g] }.Groesse("Klein").Farbe(TextBlock.ForegroundProperty, "Pinsel.text_soft"),
                } });
            }
            alles.Children.Add(legende);
        }
        return alles;
    }

    private static Border Stelle(string text, bool stab) => new Border
    {
        Padding = new Thickness(10, 6),
        CornerRadius = new CornerRadius(stab ? 14 : 6),
        BorderThickness = new Thickness(stab ? 1.5 : 1.5),
        HorizontalAlignment = HorizontalAlignment.Center,
        Child = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, FontWeight = FontWeight.Bold }
            .Groesse("Klein").Farbe(TextBlock.ForegroundProperty, "Pinsel.text"),
    }.Farbe(Border.BackgroundProperty, "Pinsel.card_alt").Farbe(Border.BorderBrushProperty, stab ? "Pinsel.pink" : "Pinsel.accent");

    private static Border Linie(double breite, double hoehe) => new Border { Width = breite, Height = hoehe, HorizontalAlignment = HorizontalAlignment.Center }
        .Farbe(Border.BackgroundProperty, "Pinsel.border_hi");

    /// <summary>Ab dieser Breite steht das Organigramm in Spalten, schmaler als Baum untereinander (kein Wort wird getrennt).</summary>
    public const double OrganigrammSpaltenAb = 600;

    private static Control OrganigrammPassend(WisoBild bild)
    {
        var breit = Organigramm(bild);
        var schmal = OrganigrammSchmal(bild);
        var huelle = new Panel { Children = { breit, schmal } };
        void Waehlen()
        {
            var w = huelle.Bounds.Width >= OrganigrammSpaltenAb * Schrift.Faktor;
            breit.IsVisible = w;
            schmal.IsVisible = !w;
        }
        huelle.SizeChanged += (_, _) => Waehlen();
        schmal.IsVisible = false;
        return huelle;
    }

    private static Control OrganigrammSchmal(WisoBild bild)
    {
        var spitze = bild.Knoten.Single(k => k.Ueber is null);
        var liste = new StackPanel { Spacing = 6 };
        void Ebene(WisoKnoten k, int tiefe)
        {
            var stelle = Stelle(k.Text, k.Stab);
            stelle.HorizontalAlignment = HorizontalAlignment.Left;
            var zeile = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(tiefe * 22, 0, 0, 0) };
            if (tiefe > 0)
            {
                zeile.Children.Add(new Border { Width = 14, Height = 2, VerticalAlignment = VerticalAlignment.Center }.Farbe(Border.BackgroundProperty, "Pinsel.border_hi"));
            }
            zeile.Children.Add(stelle);
            liste.Children.Add(zeile);
            foreach (var u in bild.Knoten.Where(u => u.Ueber == k.Kennung).OrderBy(u => u.Stab ? 0 : 1))
            {
                Ebene(u, tiefe + 1);
            }
        }
        Ebene(spitze, 0);
        if (bild.Knoten.Any(k => k.Stab))
        {
            liste.Children.Add(Legende());
        }
        return liste;
    }

    private static StackPanel Legende() => new()
    {
        Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 16, 0, 0), Children =
        {
            Stelle(" ", true),
            new TextBlock { Text = "Stabsstelle (berät, gibt keine Weisungen)", VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }
                .Groesse("Klein").Farbe(TextBlock.ForegroundProperty, "Pinsel.text_soft"),
        },
    };

    private static Control Organigramm(WisoBild bild)
    {
        var spitze = bild.Knoten.Single(k => k.Ueber is null);
        var staebe = bild.Knoten.Where(k => k.Stab && k.Ueber == spitze.Kennung).ToList();
        var linie = bild.Knoten.Where(k => !k.Stab && k.Ueber == spitze.Kennung).ToList();
        var alles = new StackPanel { Spacing = 0 };
        // oben: Spitze, rechts daneben ihre Stabsstellen mit waagerechter Linie
        var oben = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,*") };
        var mitte = Stelle(spitze.Text, false);
        Grid.SetColumn(mitte, 1);
        oben.Children.Add(mitte);
        if (staebe.Count > 0)
        {
            var rechts = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            rechts.Children.Add(Linie(28, 2));
            foreach (var s in staebe)
            {
                rechts.Children.Add(Stelle(s.Text, true));
            }
            Grid.SetColumn(rechts, 2);
            oben.Children.Add(rechts);
        }
        alles.Children.Add(oben);
        alles.Children.Add(Linie(2, 18));
        var spalten = new Grid { ColumnDefinitions = new ColumnDefinitions(string.Join(",", linie.Select(_ => "*"))) };
        for (var i = 0; i < linie.Count; i++)
        {
            var k = linie[i];
            var spalte = new StackPanel { Spacing = 0 };
            // waagerechte Verbindung ueber den Spalten: linke Haelfte ausser bei der ersten, rechte ausser bei der letzten
            var quer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), Height = 2 };
            if (i > 0)
            {
                quer.Children.Add(new Border().Farbe(Border.BackgroundProperty, "Pinsel.border_hi"));
            }
            if (i < linie.Count - 1)
            {
                var r = new Border().Farbe(Border.BackgroundProperty, "Pinsel.border_hi");
                Grid.SetColumn(r, 1);
                quer.Children.Add(r);
            }
            spalte.Children.Add(quer);
            spalte.Children.Add(Linie(2, 14));
            spalte.Children.Add(Stelle(k.Text, false));
            foreach (var u in bild.Knoten.Where(u => u.Ueber == k.Kennung))
            {
                spalte.Children.Add(Linie(2, 12));
                spalte.Children.Add(Stelle(u.Text, u.Stab));
            }
            Grid.SetColumn(spalte, i);
            spalten.Children.Add(spalte);
        }
        alles.Children.Add(spalten);
        if (bild.Knoten.Any(k => k.Stab))
        {
            alles.Children.Add(Legende());
        }
        return alles;
    }

    private static Control Zeichen(WisoBild bild)
    {
        var reihe = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var z in bild.Zeichen)
        {
            var farbe = new SolidColorBrush(Zeichenfarben[z.Farbe]);
            var weiss = Brushes.White;
            Control form = z.Form switch
            {
                "kreis" => new Ellipse { Width = 80, Height = 80, Fill = farbe },
                "kreis_balken" => new Canvas { Width = 80, Height = 80, Children =
                {
                    new Ellipse { Width = 80, Height = 80, Fill = weiss, Stroke = farbe, StrokeThickness = 9 },
                    new Line { StartPoint = new Point(16, 16), EndPoint = new Point(64, 64), Stroke = farbe, StrokeThickness = 8 },
                } },
                "dreieck" => new Polygon { Points = [new Point(42, 2), new Point(82, 74), new Point(2, 74)], Fill = farbe, Stroke = Brushes.Black, StrokeThickness = 4,
                    StrokeJoin = PenLineJoin.Round },
                _ => new Rectangle { Width = 80, Height = 80, Fill = farbe, RadiusX = 4, RadiusY = 4 },
            };
            reihe.Children.Add(new StackPanel { Spacing = 8, Margin = new Thickness(14, 6), Children =
            {
                new Border { Width = 90, Height = 90, Child = form, HorizontalAlignment = HorizontalAlignment.Center },
                new TextBlock { Text = "Zeichen " + z.Marke, HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeight.Bold }
                    .Groesse("Klein").Farbe(TextBlock.ForegroundProperty, "Pinsel.text"),
            } });
        }
        return reihe;
    }
}
