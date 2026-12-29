using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Karte "Spiel" der Gruppe SPIEL wie OptionenSeite.Spiel der App: oben die Zeile zum Platz und Schwierigkeitsgrad
/// (fett, text_soft; beim Aufklappen im Hintergrund gelesen, nur das Ergebnis des letzten Anstosses zaehlt), darunter WOHNUNGEN mit
/// "Einmalzahlung" / "Miete" (Zustand.Aendere, Wohnung.MieteSetzen) und der Erklaertext mit der Kaution aus balancing.json. Die
/// Zeile liest <c>SpielStart.OptionenZeile</c> der App (per Compile Include im Godot-Teil, gleiche eingebettete Inhalte).
/// </summary>
internal sealed partial class OptionenSeite
{
    private readonly List<CheckBox> _miete = [];
    private LernText? _spielZeile;
    private int _spielZeileLauf;

    /// <summary>Proben: wird fertig, wenn die Zeile nach dem letzten Anstoss gelesen ist.</summary>
    public Task SpielZeileGelesen { get; private set; } = Task.CompletedTask;

    /// <summary>Proben: die angezeigte Zeile zum Platz und Schwierigkeitsgrad (null ohne Karte).</summary>
    public string? SpielZeile => _spielZeile?.Text;

    private Control SpielKarte()
    {
        var panel = AppStil.Stapel(6);
        _spielZeile = new LernText("", AppStil.Normal, true, AppStil.F(_p, "text_soft"));
        panel.AddChild(_spielZeile);
        var titel = new MarginContainer();
        titel.AddThemeConstantOverride("margin_top", 4);
        titel.AddChild(Abschnitt(Wohnung.MieteTitel));
        panel.AddChild(titel);
        var aktuell = Wohnung.MieteGewaehlt(Zustand.Werte) ? "miete" : "einmal";
        var reihe = AppStil.Umbruch(0, 0);
        var gruppe = new ButtonGroup { AllowUnpress = false };
        foreach (var (id, text) in Wohnung.MieteWahl)
        {
            var wahl = OptionenTeile.Auswahl(_p, text, gruppe, id == aktuell);
            wahl.SetMeta("wert", id);
            wahl.Toggled += an =>
            {
                if (_setzen || !an)
                {
                    return;
                }
                if (!Ergebnis(Zustand.Aendere(werte => Wohnung.MieteSetzen(werte, id == "miete"))))
                {
                    Zuruecksetzen(_miete, Wohnung.MieteGewaehlt(Zustand.Werte) ? "miete" : "einmal");
                }
            };
            _miete.Add(wahl);
            reihe.AddChild(OptionenTeile.MitRand(wahl));
        }
        panel.AddChild(reihe);
        panel.AddChild(new LernText(Wohnung.MieteHilfe(Lernplattform.Spiel.SpielStart.Balancing()), AppStil.Winzig, false, AppStil.F(_p, "muted")));
        return panel;     // die Zeile oben liest erst das Aufklappen (alle Karten starten zugeklappt)
    }

    /// <summary>Zeile zum Platz und Schwierigkeitsgrad neu lesen (Hintergrund); nur das Ergebnis des letzten Anstosses wird gezeigt.</summary>
    private void SpielZeileNeu()
    {
        if (_spielZeile is null)
        {
            return;
        }
        var lauf = ++_spielZeileLauf;
        SpielZeileGelesen = LesenAsync();

        async Task LesenAsync()
        {
            var zeile = await Task.Run(Lernplattform.Spiel.SpielStart.OptionenZeile);
            Callable.From(() =>
            {
                if (lauf == _spielZeileLauf && _spielZeile is not null && IsInstanceValid(_spielZeile))
                {
                    _spielZeile.Text = zeile;
                }
            }).CallDeferred();
        }
    }
}
