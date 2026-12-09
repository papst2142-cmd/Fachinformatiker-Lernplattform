using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace Lernplattform.Views;

/// <summary>
/// Sammelliste 543/545 (Weisung L-45): gebaute Seiten bleiben im Fenster und werden beim Seitenwechsel nur unsichtbar
/// geschaltet (das Aus- und Einhaengen grosser Seiten belegte den Oberflaechen-Faden, z. B. 89-329 ms beim Verlassen der
/// Optionen). Teile, die bisher beim Einhaengen etwas starteten und beim Aushaengen stoppten (Takt der Grafik-Anzeige,
/// Abonnements, Hinweis gezeigt), melden sich ueber <see cref="Beobachten"/> an: "an" laeuft, sobald das Element im Fenster
/// ist UND seine Seite sichtbar ist, "aus", sobald eins davon endet. So bleibt ihr Verhalten wie beim Aus- und Einhaengen.
/// </summary>
internal static class SeitenSicht
{
    private static readonly ConditionalWeakTable<Control, object> Seiten = new();

    /// <summary>
    /// Vor einem Wechsel der Farbwelt oder Schriftstufe (von <c>FarbenAnwenden</c> und <c>Schrift</c> gerufen): <c>MainView</c>
    /// haengt dann die unsichtbaren Seiten aus, damit der Wechsel nur die gezeigte Seite neu einfaerbt bzw. neu misst (sonst
    /// kostet jeder Wechsel so viel, wie Seiten gebaut sind). Sie kommen beim naechsten Zeigen wieder in den Stapel.
    /// </summary>
    internal static event Action? VorRessourcenwechsel;

    internal static void RessourcenwechselMelden() => VorRessourcenwechsel?.Invoke();

    /// <summary>Eine Seite wurde gezeigt (true) oder versteckt (false); nur <c>MainView</c> meldet.</summary>
    private static event Action<Control, bool>? Gewechselt;

    /// <summary>Kennzeichnet ein Element als Seite des Seitenstapels (von <c>MainView</c> beim ersten Einsetzen).</summary>
    internal static void AlsSeite(Control seite) => Seiten.AddOrUpdate(seite, true);

    internal static bool IstSeite(Control c) => Seiten.TryGetValue(c, out _);

    /// <summary>Meldet, dass <paramref name="seite"/> gezeigt oder versteckt wurde.</summary>
    internal static void Melden(Control seite, bool sichtbar) => Gewechselt?.Invoke(seite, sichtbar);

    /// <summary>Die Seite, in der <paramref name="element"/> steht (null = in keiner Seite des Stapels).</summary>
    internal static Control? SeiteVon(Control element)
    {
        if (IstSeite(element))
        {
            return element;
        }
        foreach (var v in element.GetVisualAncestors())
        {
            if (v is Control c && IstSeite(c))
            {
                return c;
            }
        }
        return null;
    }

    /// <summary>
    /// Wie <c>AttachedToVisualTree</c>/<c>DetachedFromVisualTree</c>, aber auch beim Zeigen und Verstecken der Seite:
    /// <paramref name="an"/> laeuft, wenn das Element im Fenster und seine Seite sichtbar ist; <paramref name="aus"/>, wenn
    /// eins davon endet. Jeder Aufruf hoechstens einmal je Wechsel.
    /// </summary>
    internal static void Beobachten(Control element, Action an, Action? aus = null)
    {
        var drin = false;
        Control? seite = null;
        void Setzen(bool soll)
        {
            if (soll && !drin)
            {
                drin = true;
                an();
            }
            else if (!soll && drin)
            {
                drin = false;
                aus?.Invoke();
            }
        }
        void BeiWechsel(Control s, bool sichtbar)
        {
            if (ReferenceEquals(s, seite))
            {
                Setzen(sichtbar);
            }
        }
        element.AttachedToVisualTree += (_, _) =>
        {
            seite = SeiteVon(element);
            Gewechselt -= BeiWechsel;
            Gewechselt += BeiWechsel;
            Setzen(seite?.IsVisible ?? true);
        };
        element.DetachedFromVisualTree += (_, _) =>
        {
            Gewechselt -= BeiWechsel;
            Setzen(false);
            seite = null;
        };
    }
}
