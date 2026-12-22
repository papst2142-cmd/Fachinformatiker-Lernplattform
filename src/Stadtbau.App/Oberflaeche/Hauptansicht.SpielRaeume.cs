using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Design;
using Lernplattform.Messung;
using Lernplattform.Spiel;
using Lernplattform.Views;
using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Welle S 0.60.0 (Weisung P12-337, Nico Antwort 1a aus P12-207): Ansicht „Räume des Spiels“. Links die Wahl des Raums (jede
/// Wohnung, Buero der Bitweiche, eigene Firma auf jeder Stufe, Serverfarm, Zweigstelle, Kunden), in der Mitte der Grundriss
/// (2D) oder der Raum in 3D, rechts die Masse. Alles kommt aus denselben Daten und demselben Bau wie im Spiel
/// (<see cref="SpielRaeume"/>, breite Grundrisse); nur ansehen. Der Knopf „Räume des Spiels ansehen“ steht links in den
/// Innenraeumen unter der Wahl des Orts.
/// </summary>
public sealed partial class Hauptansicht
{
    /// <summary>Grundriss des offenen Spiel-Raums (eigene Flaeche, gesperrt).</summary>
    internal GrundrissFlaeche SpielRaumFlaeche { get; } = new();

    private Control? _spielRaumAnsicht;
    /// <summary>Liste der Raeume (Gruppen-Ueberschrift, dann je Raum ein Knopf mit Umbruch; eine Auswahlliste schnitt lange Namen ab).</summary>
    private readonly StackPanel _spielRaumWahl = new() { Spacing = 4 };
    private readonly Dictionary<string, RadioButton> _spielRaumKnoepfe = [];
    private readonly ContentControl _spielRaumMitte = new() { Margin = new Thickness(12) };
    private readonly StackPanel _spielRaumMasse = new() { Spacing = 4 };
    private Control? _spielRaum2DMitte;
    private bool _spielRaumWahlFuellt;
    private string? _spielRaumOffen;

    /// <summary>Knopf „Räume des Spiels ansehen“ in den Innenraeumen (Start-Test).</summary>
    internal Button? SpielRaeumeKnopf { get; private set; }

    /// <summary>Knoepfe „In 3D ansehen“ und „Zurück zum Grundriss“ der Ansicht (Start-Test).</summary>
    internal Button? SpielRaum3DKnopf { get; private set; }

    /// <summary>Zeigt die Mitte gerade die Ansicht „Räume des Spiels“?</summary>
    internal bool ZeigtSpielRaeume => _spielRaumAnsicht is not null && ReferenceEquals(_inhalt.Content, _spielRaumAnsicht);

    /// <summary>Schluessel des offenen Spiel-Raums (null = keiner).</summary>
    internal string? SpielRaumOffen => _spielRaumOffen;

    /// <summary>Knopf fuer die linke Spalte der Innenraeume.</summary>
    private Button SpielRaeumeKnopfBauen()
    {
        var k = Schrift.Knopf(Texte.SpielRaeumeKnopf).Vorlese(Texte.SpielRaeumeKnopf).Mit(Texte.SpielRaeumeKnopfTipp);
        k.HorizontalAlignment = HorizontalAlignment.Stretch;
        k.Click += (_, _) => SpielRaeumeZeigen(null);
        SpielRaeumeKnopf = k;
        return k;
    }

    /// <summary>Ansicht „Räume des Spiels“ zeigen und den Raum <paramref name="schluessel"/> (null = der zuletzt offene, sonst der erste) oeffnen.</summary>
    internal void SpielRaeumeZeigen(string? schluessel)
    {
        if (_projekt is null || _daten is null)
        {
            return;
        }
        var liste = _projekt.SpielRaeumeListe();
        if (liste.Count == 0)
        {
            return;
        }
        _spielRaumAnsicht ??= SpielRaeumeBauen();
        _spielRaumWahlFuellt = true;
        _spielRaumWahl.Children.Clear();
        _spielRaumKnoepfe.Clear();
        string? gruppe = null;
        foreach (var r in liste)
        {
            if (r.Gruppe != gruppe)
            {
                gruppe = r.Gruppe;
                var kopf = Schrift.Text(gruppe, "Klein", FontWeight.Bold);
                kopf.Margin = new Thickness(0, 6, 0, 0);
                _spielRaumWahl.Children.Add(kopf);
            }
            var name = Schrift.Text(r.Name, "Klein");
            name.TextWrapping = TextWrapping.Wrap;
            var knopf = new RadioButton { Content = name, GroupName = "spielraeume", Tag = r.Schluessel }.Vorlese(r.Gruppe + ": " + r.Name);
            var raum = r.Schluessel;
            knopf.IsCheckedChanged += (_, _) =>
            {
                if (!_spielRaumWahlFuellt && knopf.IsChecked == true && raum != _spielRaumOffen)
                {
                    SpielRaumOeffnen(raum);
                }
            };
            _spielRaumKnoepfe[raum] = knopf;
            _spielRaumWahl.Children.Add(knopf);
        }
        _spielRaumWahlFuellt = false;
        _innen = true;
        _geschichteOffen = false;
        _inhalt.Content = _spielRaumAnsicht;
        var ziel = schluessel ?? _spielRaumOffen;
        SpielRaumOeffnen(ziel is not null && liste.Any(r => r.Schluessel == ziel) ? ziel : liste[0].Schluessel);
        KnoepfeFreigeben();
    }

    /// <summary>Einen Raum des Spiels oeffnen (Grundriss und, wenn an, 3D).</summary>
    internal void SpielRaumOeffnen(string schluessel)
    {
        if (_projekt is null || !SpielRaeume.Ist(schluessel))
        {
            return;
        }
        _spielRaumOffen = schluessel;
        _spielRaumWahlFuellt = true;
        foreach (var (s, k) in _spielRaumKnoepfe)
        {
            k.IsChecked = s == schluessel;
        }
        _spielRaumWahlFuellt = false;
        SpielRaumFlaeche.Zeigen(_projekt, schluessel);
        SpielRaumMasseZeigen(schluessel);
        // Welle S 0.64.0 (Weisung P12-381): Karte „Raum ändern“ und Fundliste
        SpielRaumAendernZeigen();
        Melden(Texte.SpielRaumGeoeffnet(_projekt.SpielRaumName(schluessel), _projekt.SpielRaumInBearbeitung(schluessel)));
    }

    /// <summary>Masse des Raums wie im Spiel (nach jeder Aenderung neu).</summary>
    private void SpielRaumMasseZeigen(string schluessel)
    {
        _spielRaumMasse.Children.Clear();
        if (_projekt?.SpielRaum(schluessel) is { } innen)
        {
            foreach (var zeile in SpielRaeume.Masse(innen.Gebaeude))
            {
                var t = Schrift.Text(zeile, "Klein");
                t.TextWrapping = TextWrapping.Wrap;
                _spielRaumMasse.Children.Add(t);
            }
        }
        else
        {
            _spielRaumMasse.Children.Add(Hinweis(Texte.SpielRaumFehlt));
        }
    }

    private Control SpielRaeumeBauen()
    {
        var zurueck = Schrift.Knopf(Texte.SpielRaeumeZurueck).Vorlese(Texte.SpielRaeumeZurueck).Mit(Texte.SpielRaeumeZurueckTipp);
        zurueck.HorizontalAlignment = HorizontalAlignment.Stretch;
        zurueck.Click += (_, _) => ReiterZeigen(true);
        var links = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                Schrift.Text(Texte.SpielRaeumeTitel, "Mittel", FontWeight.Bold),
                Hinweis(Texte.SpielRaeumeErklaerung),
                zurueck,
                _spielRaumWahl,
            },
        };
        var linksRollen = new ScrollViewer { Content = Schrift.Karte(links), Margin = new Thickness(12, 12, 0, 12) };

        // Mitte 2D: der gesperrte Grundriss mit Kamera-Karte (Zoom, ganzer Raum, In 3D ansehen)
        SpielRaumFlaeche.Vorlese(Texte.SpielRaumGrundriss);
        Button Klein(string text, string name, string tipp, Action a)
        {
            var k = Schrift.Knopf(text).Vorlese(name).Mit(tipp);
            k.Click += (_, _) => a();
            return k;
        }
        var drei = Klein(Texte.SpielRaum3DKnopf, Texte.SpielRaum3DKnopf, Texte.SpielRaum3DTipp, () => _ = GodotAnsichtAsync(_spielRaumOffen is { } r ? GodotAnsicht.ZielInnen(r) : null));
        SpielRaum3DKnopf = drei;
        var karte2D = Kamerakarte.Bauen(new WrapPanel
        {
            Children =
            {
                Klein("+", Texte.Vergroessern, Texte.ZoomTipp, SpielRaumFlaeche.Vergroessern),
                Klein("−", Texte.Verkleinern, Texte.ZoomTipp, SpielRaumFlaeche.Verkleinern),
                Klein(Texte.GanzenRaumZeigen, Texte.GanzenRaumZeigen, Texte.GanzenRaumZeigenTipp, SpielRaumFlaeche.Einpassen),
                drei,
            },
        });
        karte2D.MaxWidth = 440;
        var rahmen2D = new Border { Child = SpielRaumFlaeche, CornerRadius = new CornerRadius(12), ClipToBounds = true, BorderThickness = new Thickness(1) }
            .Farbe(Border.BorderBrushProperty, "Pinsel.border");
        _spielRaum2DMitte = Kamerakarte.Ueber(rahmen2D, karte2D, h => SpielRaumFlaeche.UntenFrei = h);

        var rechts = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                Schrift.Karte(new StackPanel { Spacing = 6, Children = { Schrift.Text(Texte.SpielRaumMasse, "Mittel", FontWeight.Bold), _spielRaumMasse } }),
            },
        };
        // Welle S 0.64.0: Karten „Raum ändern“ und Fundliste oben
        rechts.Children.InsertRange(0, SpielRaumAendernKarten());
        var rechtsRollen = new ScrollViewer { Content = new Border { Child = rechts, Padding = new Thickness(0, 0, Dialog.RandFuerLeiste, 0) }, Margin = new Thickness(0, 12, 12, 12) };

        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("260,*,340") };
        g.Children.Add(linksRollen);
        Grid.SetColumn(_spielRaumMitte, 1);
        g.Children.Add(_spielRaumMitte);
        Grid.SetColumn(rechtsRollen, 2);
        g.Children.Add(rechtsRollen);
        return g;
    }

}
