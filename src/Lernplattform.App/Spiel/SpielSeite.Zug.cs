using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Design;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle A 1.22.0 (V2 „Zug sichtbar“, Weisung P12-463, Entwurf P12-293 mit Nicos Bild-OK): waehrend der Szene am Bahnhof liegt eine
/// Ebene ueber allem. Sie faengt jedes Tippen und Klicken ab (kein Schritt, E1 in Meldung P12-294) und zeigt beim Ab- und
/// Aufblenden das dunkle Bild mit den zwei Zeilen in der Mitte („Fahrt nach …“ und die Dauer bzw. „Ankunft in …“) und dem Balken
/// (<see cref="StadtSpiel.ZugBlende"/>). Esc und die Zurueck-Taste tun waehrend der Szene nichts (Nico 5b: kein Ueberspringen).
/// </summary>
public sealed partial class SpielSeite
{
    /// <summary>Breite des Balkens beim Ab- und Aufblenden (wie im Entwurf).</summary>
    public const double ZugBalkenBreite = 320;

    private Border? _zugEbene;
    private TextBlock? _zugOben;
    private TextBlock? _zugUnten;
    private Border? _zugBalken;
    private Border? _zugBalkenFuellung;

    /// <summary>Die Ebene der Szene (Start-Test: sichtbar, Deckung, Texte).</summary>
    internal Border? ZugEbene => _zugEbene;

    /// <inheritdoc cref="ZugEbene"/>
    internal TextBlock? ZugOben => _zugOben;

    /// <inheritdoc cref="ZugEbene"/>
    internal TextBlock? ZugUnten => _zugUnten;

    /// <inheritdoc cref="ZugEbene"/>
    internal Border? ZugBalkenFuellung => _zugBalkenFuellung;

    private void ZugEbeneAnlegen()
    {
        var hell = new SolidColorBrush(Color.FromRgb(245, 240, 250));
        _zugOben = new TextBlock { Foreground = hell, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
        _zugUnten = new TextBlock { Foreground = hell, HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
        _zugOben.Groesse("Titel");
        _zugUnten.Groesse("Normal");
        _zugBalkenFuellung = new Border { Background = new SolidColorBrush(Color.FromRgb(34, 211, 238)), CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
        _zugBalken = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(70, 60, 90)),
            CornerRadius = new CornerRadius(4),
            Width = ZugBalkenBreite,
            Height = 8,
            Margin = new Thickness(0, 14, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = _zugBalkenFuellung,
        };
        var mitte = new StackPanel
        {
            Spacing = 6,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _zugOben, _zugUnten, _zugBalken },
        };
        _zugEbene = new Border
        {
            // durchsichtig, aber trifft (faengt Tippen und Klicken ab); beim Blenden schwarz mit der Deckung der Szene
            Background = Brushes.Transparent,
            Child = mitte,
            IsVisible = false,
            ZIndex = 1000,
        };
        Grid.SetRowSpan(_zugEbene, 10);
        Grid.SetColumnSpan(_zugEbene, 10);
        Children.Add(_zugEbene);
    }

    /// <summary>Je Bild: Ebene zeigen, solange die Szene laeuft, mit Deckung, Texten und Balken.</summary>
    private void ZugEbeneSetzen()
    {
        if (_zugEbene is null || _zugOben is null || _zugUnten is null || _zugBalkenFuellung is null || _zugBalken is null)
        {
            return;
        }
        var aktiv = Spiel is { ZugszeneAktiv: true };
        _zugEbene.IsVisible = aktiv;
        if (!aktiv)
        {
            return;
        }
        if (Spiel?.ZugBlende is { } b)
        {
            _zugEbene.Background = new SolidColorBrush(Colors.Black, b.Deckung);
            _zugOben.Text = b.Oben;
            _zugUnten.Text = b.Unten;
            _zugUnten.IsVisible = b.Unten.Length > 0;
            _zugBalkenFuellung.Width = ZugBalkenBreite * Math.Clamp(b.Balken, 0, 1);
            _zugBalken.IsVisible = true;
            // die Schrift wird mit dem Bild dunkel bzw. hell (wie im Entwurf: voll lesbar, sobald es dunkel ist)
            ((Control)_zugEbene.Child!).Opacity = Math.Clamp(b.Deckung * 1.6, 0, 1);
        }
        else
        {
            _zugEbene.Background = Brushes.Transparent;
            _zugOben.Text = "";
            _zugUnten.Text = "";
            _zugUnten.IsVisible = false;
            _zugBalken.IsVisible = false;
        }
    }
}
