using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Eine Engine U5 A1 (Weisung GU-45cg, Zuteilung EE-18, Plan GU-109): "Spielen" oeffnet die Stadt im selben Prozess. Der
/// Lern-Start bleibt geladen (Seite und Zustand bleiben), wird nur verborgen und angehalten; die Stadt kommt als eigener Knoten
/// unter die Wurzel und geht beim "Zurueck" wieder frei (<see cref="StadtImProzess"/>). Godot bietet dafuer mehrere Szenen
/// unter der Wurzel (<c>Window.AddChild</c>) und <c>ProcessMode.Disabled</c>; ein eigener Austausch ueber Dateien entfaellt.
/// </summary>
public partial class LernStart
{
    private const string StadtSzene = "res://Haupt.tscn";

    private Button? _spielenKnopf;

    /// <summary>Probe <c>--stadt-runden &lt;n&gt;</c>: n Mal "Spielen" und zurueck im selben Prozess, dann Ende; 0 = keine Probe.</summary>
    private int StadtProbeRunden()
    {
        var i = Array.IndexOf(_args, "--stadt-runden");
        return i >= 0 && i + 1 < _args.Length && int.TryParse(_args[i + 1], out var n) ? n : 0;
    }

    /// <summary>Version der App fuer die Uebergabe (gleich der Versionsnummer aus Directory.Build.props).</summary>
    private static string AppVersionText() =>
        typeof(Lernplattform.Core.Daten.Ablage).Assembly.GetName().Version?.ToString(3) ?? "";

    private void StadtOeffnen()
    {
        var daten = Lernplattform.Core.Daten.Ablage.Datenordner();
        var u = StadtImProzess.UebergabeFuer(LernEinstellungen.Lesen(daten), OS.GetName() == "Android", AppVersionText(), _palette.Farben);
        if (!StadtImProzess.Beginnen(daten, u, StadtZurueck))
        {
            return;   // zweiter Druck, waehrend die Stadt schon offen ist
        }
        Visible = false;
        ProcessMode = ProcessModeEnum.Disabled;
        var stadt = GD.Load<PackedScene>(StadtSzene).Instantiate();
        GetTree().Root.AddChild(stadt);
        GD.Print("LERNPROBE stadt offen runde=" + StadtImProzess.Runden + " pid=" + OS.GetProcessId());
    }

    /// <summary>Die Stadt ist zu und frei: Rueckgabe verarbeiten wie die App (U5 A2), Lern-Start wieder zeigen.</summary>
    private void StadtZurueck(Rueckgabe? r)
    {
        var daten = Lernplattform.Core.Daten.Ablage.Datenordner();
        var ergebnis = StadtRueckgabe.Verarbeiten(daten, new Lernplattform.Core.Daten.Einstellungen(daten), r);
        GD.Print("LERNPROBE stadt rueckgabe " + ergebnis.Zeile() + " laden_ms=" + (r is null ? "-" : Rueckgabe.Zahl(r.LadenMs)));
        ProcessMode = ProcessModeEnum.Inherit;
        Visible = true;
        GD.Print("LERNPROBE stadt zurueck runde=" + StadtImProzess.Runden + " pid=" + OS.GetProcessId() + " grund=" + (r?.Hinweis ?? "keine")
            + " start_sichtbar=" + IsVisibleInTree());
        if (_spielenKnopf is { } k && StadtProbeRunden() > 0)
        {
            if (StadtImProzess.Runden < StadtProbeRunden())
            {
                k.CallDeferred(BaseButton.MethodName.EmitSignal, BaseButton.SignalName.Pressed);
                return;
            }
            Callable.From(StadtProbeEnde).CallDeferred();
        }
    }

    private async void StadtProbeEnde()
    {
        // zwei Bilder warten: die Stadt ist dann wirklich frei (QueueFree am Ende des Bilds)
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var staedte = GetTree().Root.GetChildren().Count(n => n is GodotSpiel.Haupt);
        GD.Print("LERNPROBE stadt_probe fertig runden=" + StadtImProzess.Runden + " pid=" + OS.GetProcessId() + " staedte_offen=" + staedte
            + " start_sichtbar=" + IsVisibleInTree());
        GodotEnde.Beenden(GetTree(), staedte == 0 && IsVisibleInTree() ? 0 : 1);
    }
}
