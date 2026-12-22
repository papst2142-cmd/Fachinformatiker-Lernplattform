using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// „Quests“ und „Questgeber“ im schmalen Fenster (Entwurf GU-55, 4_Listen_Quests): „Aufgaben“ bzw. „Personen“ zeigt die Liste, „Prüfen“
/// die Funde. Am Tablet steht die Liste neben dem Editor, am Handy fuellt jeweils eines den Platz: erst die Liste, nach dem Antippen
/// der Editor. Im breiten Fenster stehen alle drei Spalten nebeneinander.
/// </summary>
public sealed partial class Hauptansicht
{
    private sealed record SpielSpalten(Grid Raster, Control Liste, Control Editor, Control Pruefen);

    private readonly List<SpielSpalten> _spielSpalten = [];
    private Seite _spielOffen = Seite.Links;

    /// <summary>Handy oder schmaler: es passt nur eine Spalte.</summary>
    private bool Klein => _schmal && Bounds.Width < KleinUnter;

    /// <summary>Steht „Quests“ oder „Questgeber“ da (mit Liste, Editor und Funden)?</summary>
    private bool SpielMitSpalten => QuestSeite is not null;

    private void SpielSpaltenLegen()
    {
        foreach (var s in _spielSpalten)
        {
            s.Liste.IsVisible = !_schmal || _spielOffen == Seite.Links;
            s.Pruefen.IsVisible = !_schmal || _spielOffen == Seite.Rechts;
            s.Editor.IsVisible = !Klein || _spielOffen == Seite.Keine;
            // zwischen den Spalten steht je die halbe Luft; steht eine allein, bekommt sie links den ganzen Rand
            s.Editor.Margin = s.Pruefen.Margin = new Thickness(Klein ? 6 : 0, 0, 0, 0);
            s.Raster.ColumnDefinitions = new ColumnDefinitions(Klein
                ? s.Liste.IsVisible ? "*,0,0" : s.Pruefen.IsVisible ? "0,0,*" : "0,*,0"
                : (s.Liste.IsVisible ? "320" : "0") + ",*," + (s.Pruefen.IsVisible ? "330" : "0"));
        }
    }

    /// <summary>Am Handy macht die Liste dem Editor Platz, sobald etwas gewaehlt ist.</summary>
    private void SpielEditorZeigen()
    {
        if (Klein && _spielOffen != Seite.Keine)
        {
            _spielOffen = Seite.Keine;
            RahmenZeigen();
        }
    }
}
