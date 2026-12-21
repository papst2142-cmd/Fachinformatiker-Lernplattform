using Avalonia;
using Avalonia.Media;
using Avalonia.Threading;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Welle S 0.51.0 (Weisung P12-241, Kurzplan P12-131 Punkt 3): „Straße ziehen“ mit Ausstattung. Ist eine Vorlage gewaehlt,
/// zeigt die Vorschau jedes Stueck der Ausstattung gruen (kommt dazu) oder rot (wird ausgelassen); im Hintergrund laeuft die
/// Nachpruefung mit der ganzen Pruefung, ihr Ergebnis ersetzt die Vorschau. Der Schritt nimmt genau diesen Plan
/// (<see cref="Projekt.StrassenzugZiehen"/>), so ist die Vorschau gleich dem Ergebnis.
/// </summary>
public sealed partial class KartenFlaeche
{

    /// <summary>Vorschau der Ausstattung: Baum als Kreis, Zebrastreifen als Streifen, Haltestelle als Quadrat; gruen oder rot.</summary>
    private void ZugZeichnen(DrawingContext ctx)
    {
        if (!ZugAktiv || ZiehAnfang is null || ZiehZiel is null || ZugVorschau is not { Gefunden: true } plan)
        {
            return;
        }
        var rand = new Pen(Pinsel("#111827"), 1);
        foreach (var st in plan.Stuecke)
        {
            var fuellung = Pinsel(st.Frei ? "#34D399" : "#F87171", 0.75);
            var m = P(st.Lage.X, st.Lage.Y);
            switch (st.Teil)
            {
                case ZugTeil.Baum:
                {
                    var r = Math.Max(4, AussenBearbeitung.ReiheBaumRadius * _zoom);
                    ctx.DrawEllipse(fuellung, rand, m, r, r);
                    break;
                }
                case ZugTeil.Zebrastreifen:
                {
                    var r = Math.Max(5, 0.4 * _zoom);
                    ctx.DrawRectangle(fuellung, rand, new Rect(m.X - r, m.Y - r, 2 * r, 2 * r));
                    ctx.DrawLine(new Pen(Brushes.White, Math.Max(1.5, 0.08 * _zoom)), new Point(m.X - r + 2, m.Y), new Point(m.X + r - 2, m.Y));
                    break;
                }
                default:
                {
                    var r = Math.Max(6, 0.5 * _zoom);
                    ctx.DrawRectangle(fuellung, new Pen(Pinsel("#111827"), 2), new Rect(m.X - r, m.Y - r, 2 * r, 2 * r));
                    break;
                }
            }
        }
    }
}
