using Avalonia;
using Avalonia.Controls;
using Lernplattform.Design;
using Lernplattform.Views;
using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Knopf „In 3D bauen“ in der Kamera-Karte des Grundrisses. Seit S 0.84.0 oeffnet er das 3D-Fenster (Godot) gleich in diesem Raum
/// (<see cref="GodotAnsicht.ZielInnen"/>); dort wird angesehen und gebaut, nach dem Schliessen steht die Aenderung im Grundriss.
/// </summary>
public sealed partial class Hauptansicht
{
    private readonly ContentControl _innenMitte = new() { Margin = new Thickness(12) };

    /// <summary>Knopf „In 3D bauen“ in der Kamera-Karte des Grundrisses (Start-Test).</summary>
    internal Button? Innen3DKnopf { get; private set; }

    /// <summary>Knopf fuer die Kamera-Karte des Grundrisses und die Mitte (in <see cref="InnenBauen"/>).</summary>
    private Control InnenMitteBauen(Control grundriss, WrapPanel zoom)
    {
        _innenMitte.Content = grundriss;
        var knopf = Schrift.Knopf(Texte.Innen3DKnopf).Vorlese(Texte.Innen3DKnopf).Mit(Texte.Innen3DTipp);
        knopf.Click += (_, _) => Innen3DOeffnen();
        Innen3DKnopf = knopf;
        zoom.Children.Add(knopf);
        return _innenMitte;
    }

    private void Innen3DOeffnen()
    {
        if (_ort is not { } ort)
        {
            return;
        }
        if (Innen3D.Nicht(ort) is { } grund)
        {
            Melden(grund);
            return;
        }
        _ = GodotAnsichtAsync(GodotAnsicht.ZielInnen(ort));
    }
}
