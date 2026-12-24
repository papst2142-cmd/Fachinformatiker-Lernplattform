using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Lernplattform.Design;

namespace Lernplattform.Views;

/// <summary>
/// A 1.67.4 (Weisung EE-W7, Lenovo-Mess-Release): Eingang zur Probe „Lernen in Godot“ in der Karte „Grafik“ unter der Zeile zum
/// Zeichenweg (nur wo der Godot-Teil vorhanden ist). Die App bleibt der Standard; die Probe liest den Lernstand nur (Kopie) und
/// startet ueber denselben Weg wie das Spiel (<c>MainView.LernProbeAsync</c>, Uebergabe <c>lern_probe</c>).
/// </summary>
public sealed partial class OptionenSeite
{
    private readonly Action? _lernProbe;

    /// <summary>Knopf der Probe "Lernen in Godot" (null ohne Godot-Teil oder ohne aufgebaute Karte).</summary>
    internal Button? LernProbeKnopf { get; private set; }

    private void LernProbeAnhaengen(Panel panel)
    {
        var titel = Abschnitt(Spiel.Godot.GodotOptionen.LernProbeTitel);
        titel.Margin = new Thickness(0, 8, 0, 0);
        panel.Children.Add(titel);
        panel.Children.Add(new LernText(Spiel.Godot.GodotOptionen.LernProbeSatz, "Klein", FontWeight.Normal, "Pinsel.muted"));
        var probe = Schrift.Knopf(Spiel.Godot.GodotOptionen.LernProbeKnopf);
        probe.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
        probe.Margin = new Thickness(0, 4, 0, 0);
        Avalonia.Automation.AutomationProperties.SetName(probe, Spiel.Godot.GodotOptionen.LernProbeTitel);
        probe.Click += (_, _) => _lernProbe?.Invoke();
        LernProbeKnopf = probe;
        panel.Children.Add(probe);
    }
}
