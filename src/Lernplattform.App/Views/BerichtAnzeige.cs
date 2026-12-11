using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>
/// A 1.58.3 (Sammelliste 582, Lenovo: Optionen &gt; Diagnose ein Bild 382 ms, davon Layout 382 ms): Anzeige des Problemberichts.
/// Bis A 1.58.2 stand der ganze Bericht (bis etwa 140 000 Zeichen) in einem Nur-Lese-Feld; das erste Layout des Felds legte den
/// ganzen Text mit Umbruch aus (am PC im Container 495 ms statt 90 ms mit leerem Feld). Jetzt steht jede Zeile des Berichts als
/// eigener markierbarer Text in einer Liste, die nur die sichtbaren Zeilen auslegt (wie die Lizenztexte). Gleicher Kasten (Hoehe
/// hoechstens 320, Festbreiten-Schrift, Farben des Felds), Kopieren und Senden nehmen weiter den ganzen Bericht.
/// </summary>
public sealed class BerichtAnzeige : Border
{
    /// <summary>Klasse jeder Zeile (der Start-Test vergleicht ihren Text nicht, er waechst mit den Protokollen).</summary>
    public const string ZeilenKlasse = "problembericht";

    private readonly ItemsControl _zeilen;
    private string _text = "";

    public BerichtAnzeige()
    {
        CornerRadius = new CornerRadius(4);
        BorderThickness = new Thickness(1);
        // Farben wie das bisherige Nur-Lese-Feld in Ruhe (Grund und Rahmen aus dem Thema der Eingabefelder)
        Bind(BackgroundProperty, this.GetResourceObservable("TextControlBackground"));
        Bind(BorderBrushProperty, this.GetResourceObservable("TextControlBorderBrush"));
        _zeilen = new ItemsControl
        {
            Margin = new Thickness(10, 6, 14, 6),
            ItemsPanel = new FuncTemplate<Panel?>(() => new VirtualizingStackPanel()),
            ItemTemplate = new FuncDataTemplate<string>((zeile, _) =>
            {
                var t = new SelectableTextBlock
                {
                    Text = zeile,
                    TextWrapping = TextWrapping.Wrap,
                    FontFamily = Festbreite.Schrift,   // Sammelliste 521: mitgelieferte Schrift statt Systemname "monospace"
                    // markierbar mit der Maus, aber kein Tab-Halt je Zeile (der Bericht hat bis zu ein paar tausend Zeilen)
                    IsTabStop = false,
                }.Farbe(TextBlock.ForegroundProperty, "Pinsel.text");
                // Screenreader (Namenspruefung, Start-Test): eine Zeile liest ihren Text vor (der Peer einer TextBlock-Zeile
                // nimmt immer den Text, AutomationProperties.Name wirkt dort nicht). Eine Zeile ohne Buchstaben und Ziffern
                // (leer oder nur Striche) hat nichts zum Vorlesen oder Markieren und ist darum nicht fokussierbar.
                // Avalonia ruft die Vorlage beim Leeren der Liste auch mit null auf (Start-Test lokal: ArgumentNullException
                // im Fehlerprotokoll, danach Tastaturprobe abgebrochen).
                t.Focusable = zeile is not null && zeile.Any(char.IsLetterOrDigit);
                t.Classes.Add(ZeilenKlasse);
                return t;
            }),
        };
        Child = new ScrollViewer { MaxHeight = 320, Content = _zeilen };
    }

    /// <summary>Der ganze Bericht; die Anzeige teilt ihn in Zeilen (eine leere Zeile bleibt eine Zeile).</summary>
    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            _zeilen.ItemsSource = _text.Replace("\r", "", StringComparison.Ordinal).Split('\n').Select(z => z.Length == 0 ? " " : z).ToArray();
        }
    }
}
