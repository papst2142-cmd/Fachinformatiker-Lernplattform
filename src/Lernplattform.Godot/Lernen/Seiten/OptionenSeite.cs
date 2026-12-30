using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Texte;
using Update = Lernplattform.Aktualisierung.Aktualisierung;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Optionen wie Views/OptionenSeite der App. Bereiche in den Gruppen LERNEN, AUSSEHEN, SPIEL, DATEN, PROGRAMM
/// (<see cref="Optionen.Gruppieren"/>), jede Gruppe und jede Karte zugeklappt (<see cref="Klappkarte"/>); beim Oeffnen einer Gruppe
/// klappen die anderen zu, eine aufgeklappte Karte oeffnet ihre Gruppe. Jede Aenderung wird sofort gespeichert; geht das nicht,
/// erscheint oben "Speichern fehlgeschlagen" (Karte mit rotem Titel). Liste mit Rand 16/4/16/24 und Abstand 14 (screen_list).
/// Die Inhalte der Karten stehen in den Teildateien <c>OptionenSeite.*.cs</c>.
/// </summary>
internal sealed partial class OptionenSeite : ScrollContainer
{
    private static readonly bool Pc = !OperatingSystem.IsAndroid();

    private readonly Palette _p;
    private readonly VBoxContainer _liste;
    private readonly PanelContainer _fehler;
    private readonly List<Klappkarte> _gruppen = [];
    private readonly List<Klappkarte> _klappen = [];
    private readonly Dictionary<string, Klappkarte> _bereiche = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Klappkarte> _gruppeVon = new(StringComparer.Ordinal);
    private bool _alleZugleich;
    private Label? _updateKurz;

    public OptionenSeite(Palette p)
    {
        _p = p;
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = AppStil.F(p, "bg") });
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var (seite, wert) in (ReadOnlySpan<(string, int)>)[("left", 16), ("right", 16), ("top", 4), ("bottom", 24)])
        {
            rand.AddThemeConstantOverride("margin_" + seite, wert);
        }
        _liste = AppStil.Stapel(14);
        _liste.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rand.AddChild(_liste);
        AddChild(rand);
        AppStil.RandNebenLeiste(this, rand);   // A 1.68.3: Scrollleiste ueber dem Rand wie die App

        var fehler = AppStil.Stapel(4);
        fehler.AddChild(AppStil.Text(Optionen.SpeichernFehlgeschlagenTitel, AppStil.Mittel, true, AppStil.F(p, "red")));
        fehler.AddChild(AppStil.Text(Optionen.SpeichernFehlgeschlagen, AppStil.Normal, false, AppStil.F(p, "text")));
        _fehler = AppStil.Karte(fehler, p);
        _fehler.Visible = false;
        _liste.AddChild(_fehler);

        Angezeigt = Geraetetexte.OptionenBereiche(Pc);
        foreach (var (titel, gruppe) in Optionen.Gruppieren(Angezeigt))
        {
            GruppeBauen(titel, gruppe);
        }
        if (Angezeigt.FirstOrDefault(b => !_bereiche.ContainsKey(b.Id)) is { } fehlt)
        {
            throw new InvalidOperationException("Optionen: Bereich ohne Gruppe: " + fehlt.Id);
        }
        UpdatesAnbinden();
    }

    /// <summary>Die angezeigten Bereiche (jeder hat eine Klappkarte).</summary>
    public IReadOnlyList<OptionenBereich> Angezeigt { get; }

    /// <summary>Die Gruppen in Anzeigereihenfolge (Proben).</summary>
    public IReadOnlyList<Klappkarte> GruppenKlappen => _gruppen;

    /// <summary>Klappkarte eines Bereichs (Proben).</summary>
    public Klappkarte? Klappe(string id) => _bereiche.GetValueOrDefault(id);

    private void GruppeBauen(string titel, IReadOnlyList<OptionenBereich> gruppe)
    {
        var karten = AppStil.Stapel(10);
        foreach (var bereich in gruppe)
        {
            karten.AddChild(Bereich(bereich, () => Inhalt(bereich)));
        }
        var gruppenKlappe = Klappkarte.Gruppe(_p, titel, string.Join(" · ", gruppe.Select(b => b.Titel)), karten, Optionen.GruppenFarben[titel]);
        foreach (var bereich in gruppe)
        {
            _gruppeVon[bereich.Id] = gruppenKlappe;
            // eine Karte, die aufklappt (Suche, Hilfe, Rundgang), oeffnet ihre Gruppe, sonst bliebe sie unsichtbar
            _bereiche[bereich.Id].Geklappt += auf =>
            {
                if (auf)
                {
                    gruppenKlappe.Offen = true;
                }
            };
        }
        gruppenKlappe.Geklappt += offen =>
        {
            if (offen && !_alleZugleich)
            {
                foreach (var andere in _gruppen.Where(g => g != gruppenKlappe))
                {
                    andere.Offen = false;
                }
            }
        };
        _gruppen.Add(gruppenKlappe);
        _liste.AddChild(gruppenKlappe);
    }

    /// <summary>Klappkarte eines Bereichs mit Kurzzeile (Updates: mit der Version).</summary>
    private Klappkarte Bereich(OptionenBereich bereich, Func<Control> inhalt)
    {
        var kurz = Optionen.Kurzzeile(bereich);
        if (bereich.Id == Optionen.Updates)
        {
            kurz = Beschriftungen.Einsetzen(kurz, Update.Anzeige.Replace(' ', '\u00A0'));
        }
        var kurzText = AppStil.Text(kurz, AppStil.Winzig, false, AppStil.F(_p, "muted"));
        if (bereich.Id == Optionen.Updates)
        {
            _updateKurz = kurzText;
        }
        var klappe = Klappkarte.Bauen(_p, bereich.Titel, kurzText, inhalt, Optionen.Farbe(bereich.Id));
        klappe.Geklappt += offen =>
        {
            if (offen)
            {
                BeimAufklappen(bereich.Id);
            }
        };
        _klappen.Add(klappe);
        _bereiche[bereich.Id] = klappe;
        return klappe;
    }

    /// <summary>Eine neue Version ist gefunden: ohne Aufklappen in der Kurzzeile der Karte "Updates" sichtbar (accent, fett).</summary>
    private void UpdateVerfuegbar(string version)
    {
        if (_updateKurz is null)
        {
            return;
        }
        _updateKurz.Text = Beschriftungen.Einsetzen(UpdateTexte.Verfuegbar, version);
        _updateKurz.AddThemeColorOverride("font_color", AppStil.F(_p, "accent"));
        AppStil.Schrift(_updateKurz, AppStil.Winzig, true);
    }

    /// <summary>Speichern fehlgeschlagen anzeigen bzw. ausblenden.</summary>
    private bool Ergebnis(bool gespeichert)
    {
        _fehler.Visible = !gespeichert;
        return gespeichert;
    }

    /// <summary>Stelle der Optionen vor einem Neubau (<see cref="Neubau"/>): offene Gruppen, offene Karten, Vorlagen, Bildlauf.</summary>
    public sealed record StelleDaten(bool[] Gruppen, string[] Bereiche, bool Vorlagen, int Bildlauf);

    /// <summary>Die heutige Stelle merken (vor dem Neubau der Oberflaeche).</summary>
    public StelleDaten Stelle() => new(
        [.. _gruppen.Select(g => g.Offen)],
        [.. _bereiche.Where(b => b.Value.Offen).Select(b => b.Key)],
        _vorlagen?.Offen == true,
        ScrollVertical);

    /// <summary>
    /// Nach dem Neubau dieselbe Stelle zeigen: Gruppen und Karten wie vorher auf- bzw. zugeklappt, Vorlagen, Bildlauf (nach dem
    /// Ordnen im naechsten Bild, Godot misst erst dann).
    /// </summary>
    public void StelleSetzen(StelleDaten stelle)
    {
        _alleZugleich = true;   // mehrere Gruppen duerfen hier zugleich offen sein, wie vor dem Neubau
        for (var i = 0; i < Math.Min(stelle.Gruppen.Length, _gruppen.Count); i++)
        {
            _gruppen[i].Offen = stelle.Gruppen[i];
        }
        foreach (var id in stelle.Bereiche)
        {
            if (_bereiche.TryGetValue(id, out var karte))
            {
                karte.Offen = true;
            }
        }
        if (stelle.Vorlagen && _vorlagen is not null)
        {
            _vorlagen.Offen = true;
        }
        _alleZugleich = false;
        _ = BildlaufAsync(stelle.Bildlauf);
    }

    private async Task BildlaufAsync(int y)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        ScrollVertical = y;
    }

    /// <summary>Layoutpruefung: alle Gruppen und Karten zugleich offen.</summary>
    public void AllesAufklappen()
    {
        _alleZugleich = true;
        foreach (var klappe in _gruppen.Concat(_klappen))
        {
            klappe.Offen = true;
        }
    }

    /// <summary>
    /// open_area (Suche): Bereich (und ggf. "Vorlagen") aufklappen und oben (10 Punkte Abstand) zeigen. Nichts wird danach wieder
    /// zugeklappt.
    /// </summary>
    public void OeffneBereich(string id, bool vorlagen)
    {
        if (!_bereiche.TryGetValue(id, out var bereich))
        {
            return;
        }
        Control ziel = bereich;
        if (_gruppeVon.TryGetValue(id, out var gruppe))
        {
            gruppe.Offen = true;
        }
        bereich.Offen = true;
        if (vorlagen && VorlagenOeffnen() is { } v)
        {
            ziel = v;
        }
        _ = NachObenAsync(ziel);
    }

    /// <summary>Nach dem Aufklappen messen (Godot ordnet erst im naechsten Bild), dann oben mit 10 Punkten Abstand zeigen.</summary>
    private async Task NachObenAsync(Control ziel)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var y = ziel.GlobalPosition.Y - _liste.GlobalPosition.Y;
        ScrollVertical = (int)Math.Max(0, y - 10);
    }
}
