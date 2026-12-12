using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Dashboard;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>
/// A 0.12.2 (Weisung P6-16, Frage 3 A): Kalender "Lerntage" wie CalendarPanel am Handy: Pfeile fuer
/// Vor- und Folgemonat (Kreis 34, card_alt, Symbol accent), Monatsname mittig (15 fett), Wochentage
/// (11, Sa/So accent2), Tage als Kreise 28 in Zellen 32 (Lerntag purple gefuellt mit sidebar-farbener
/// fetter Zahl, heute Ring 2 accent, Wochenende accent2, sonst text_dim). Blaettern liest nur
/// (<see cref="DashboardWerte.Monat"/>), schreibt nichts.
/// </summary>
public sealed class LerntageKalender : StackPanel
{
    private DashboardKalender _monat;
    private readonly TextBlock _titel = Schrift.Pt("", 15, FontWeight.Bold);
    /// <summary>A 1.60.0 (B3): Tage als ein gezeichnetes Element (vorher Raster mit Rahmen, Kreis und Zahl je Tag).</summary>
    private readonly LerntageRaster _tage = new();

    public LerntageKalender(DashboardKalender monat)
    {
        _monat = monat;
        Spacing = 6;
        _titel.TextAlignment = TextAlignment.Center;
        _titel.VerticalAlignment = VerticalAlignment.Center;
        var kopf = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        var zurueck = Pfeil("CHEVRON_LEFT", KalenderBlaettern.Zurueck, -1);
        var weiter = Pfeil("CHEVRON_RIGHT", KalenderBlaettern.Weiter, 1);
        Grid.SetColumn(_titel, 1);
        Grid.SetColumn(weiter, 2);
        kopf.Children.Add(zurueck);
        kopf.Children.Add(_titel);
        kopf.Children.Add(weiter);
        Children.Add(kopf);
        Children.Add(_tage);
        Zeigen();
    }

    /// <summary>Dauer des letzten Blaetterns bis die Tage gesetzt sind (Millisekunden).</summary>
    public double LetzteDauer { get; private set; }

    public DashboardKalender Monat => _monat;

    /// <summary>Blaettert um einen Monat vor oder zurueck (liest die Lerntage im Hintergrund).</summary>
    public async Task BlaetternAsync(int schritt)
    {
        var uhr = Stopwatch.StartNew();
        var (jahr, monat) = KalenderBlaettern.Verschieben(_monat.Jahr, _monat.Monat, schritt);
        var pfad = Path.Combine(Ablage.Datenordner(), Lernstand.DateiName);
        _monat = await Task.Run(() => DashboardWerte.Monat(pfad, jahr, monat));
        Zeigen();
        LetzteDauer = uhr.Elapsed.TotalMilliseconds;
    }

    private Button Pfeil(string symbol, string name, int schritt)
    {
        var knopf = new Button
        {
            Content = Symbole.Block(symbol, 18, "Pinsel.accent"),
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(999),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        }.Breite(34).Farbe(Button.BackgroundProperty, "Pinsel.card_alt");
        knopf.Bind(Layoutable.HeightProperty, knopf.GetResourceObservable("Schrift.Normal", v => v is double d ? 34 * d / Schrift.Grundgroessen["Normal"] : 34));
        ToolTip.SetTip(knopf, name);
        Avalonia.Automation.AutomationProperties.SetName(knopf, name);
        knopf.Click += async (_, _) => await BlaetternAsync(schritt);
        return knopf;
    }

    private void Zeigen()
    {
        _titel.Text = _monat.Titel;
        _tage.Setzen(_monat);
    }

    /// <summary>Das gezeichnete Raster der Tage (fuer Tests und Vorlesen).</summary>
    public LerntageRaster Raster => _tage;
}
