using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Eine Engine U5 A1 (Weisung GU-45cg/45ch, Zuteilung EE-18, Plan GU-109): "Spielen" oeffnet die Stadt im selben Prozess. Der
/// Lern-Start bleibt geladen (Seite und Zustand bleiben), wird nur verborgen und angehalten; die Stadt kommt als eigener Knoten
/// unter die Wurzel und geht beim "Zurueck" wieder frei (<see cref="StadtImProzess"/>). Godot bietet dafuer mehrere Szenen
/// unter der Wurzel (<c>Window.AddChild</c>) und <c>ProcessMode.Disabled</c>; ein eigener Austausch ueber Dateien entfaellt.
/// <para>Gegenprobe GU-45ch Frage 2 (nur Probe, <c>--stadt-wechsel tauschen</c>): ganze Szene tauschen
/// (<c>ChangeSceneToPacked</c>, Rueckweg laedt den Lern-Start neu), zum Messen beider Wege.</para>
/// </summary>
public partial class LernStart
{
    private const string StadtSzene = "res://Haupt.tscn";
    private const string LernSzene = "res://Lernen/LernStart.tscn";

    private Button? _spielenKnopf;

    /// <summary>Probe <c>--stadt-runden &lt;n&gt;</c>: n Mal "Spielen" und zurueck im selben Prozess, dann Ende; 0 = keine Probe.</summary>
    private int StadtProbeRunden()
    {
        var i = Array.IndexOf(_args, "--stadt-runden");
        return i >= 0 && i + 1 < _args.Length && int.TryParse(_args[i + 1], out var n) ? n : 0;
    }

    /// <summary>Gegenprobe: ganze Szene tauschen statt Lern-Start behalten (nur mit <c>--stadt-wechsel tauschen</c>).</summary>
    private bool StadtTauschen() => Array.IndexOf(_args, "--stadt-wechsel") is var i and >= 0 && i + 1 < _args.Length && _args[i + 1] == "tauschen";

    /// <summary>Version der App fuer die Uebergabe (gleich der Versionsnummer aus Directory.Build.props).</summary>
    private static string AppVersionText() =>
        typeof(Lernplattform.Core.Daten.Ablage).Assembly.GetName().Version?.ToString(3) ?? "";

    private static ulong _zurueckAb;

    private void StadtOeffnen()
    {
        var daten = Lernplattform.Core.Daten.Ablage.Datenordner();
        var u = StadtImProzess.UebergabeFuer(LernEinstellungen.Lesen(daten), OS.GetName() == "Android", AppVersionText(), _palette.Farben);
        var tauschen = StadtTauschen();
        var baum = GetTree();
        if (!StadtImProzess.Beginnen(daten, u, tauschen ? r => StadtZurueckGetauscht(baum, r) : StadtZurueck))
        {
            return;   // zweiter Druck, waehrend die Stadt schon offen ist
        }
        GD.Print("LERNPROBE stadt offen runde=" + StadtImProzess.Runden + " pid=" + OS.GetProcessId() + " ms=" + Time.GetTicksMsec()
            + " weg=" + (tauschen ? "tauschen" : "behalten") + " " + Speicher());
        var szene = GD.Load<PackedScene>(StadtSzene);
        if (tauschen)
        {
            baum.ChangeSceneToPacked(szene);
            return;
        }
        Visible = false;
        ProcessMode = ProcessModeEnum.Disabled;
        baum.Root.AddChild(szene.Instantiate());
    }

    /// <summary>Speicher des Prozesses (Godot statisch, verwaltet .NET, belegt laut System) fuer die Probezeilen.</summary>
    private static string Speicher()
    {
        var rss = "-";
        try
        {
            if (File.Exists("/proc/self/statm"))
            {
                rss = (long.Parse(File.ReadAllText("/proc/self/statm").Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture) * 4096 / 1048576).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }
        catch (IOException)
        {
        }
        return $"speicher_godot_mb={OS.GetStaticMemoryUsage() / 1048576} speicher_net_mb={GC.GetTotalMemory(false) / 1048576} rss_mb={rss}";
    }

    /// <summary>Die Stadt ist zu und frei: Rueckgabe verarbeiten wie die App (U5 A2), Lern-Start wieder zeigen.</summary>
    private void StadtZurueck(Rueckgabe? r)
    {
        RueckgabeVerarbeiten(r);
        _zurueckAb = Time.GetTicksMsec();
        ProcessMode = ProcessModeEnum.Inherit;
        Visible = true;
        Callable.From(() => StadtZurueckGezeigt(r)).CallDeferred();
    }

    private static void RueckgabeVerarbeiten(Rueckgabe? r)
    {
        var daten = Lernplattform.Core.Daten.Ablage.Datenordner();
        var ergebnis = StadtRueckgabe.Verarbeiten(daten, new Lernplattform.Core.Daten.Einstellungen(daten), r);
        GD.Print("LERNPROBE stadt rueckgabe " + ergebnis.Zeile() + " laden_ms=" + (r is null ? "-" : Rueckgabe.Zahl(r.LadenMs)));
    }

    /// <summary>Gegenprobe "tauschen": der Lern-Start ist frei; Rueckgabe verarbeiten und ihn neu laden (Probe zaehlt im neuen weiter).</summary>
    private static void StadtZurueckGetauscht(SceneTree baum, Rueckgabe? r)
    {
        RueckgabeVerarbeiten(r);
        _zurueckAb = Time.GetTicksMsec();
        baum.CallDeferred(SceneTree.MethodName.ChangeSceneToFile, LernSzene);
    }

    /// <summary>Nach dem ersten gezeichneten Bild des Lern-Starts: Zeit seit "Zurueck", dann die Probe weiter.</summary>
    private async void StadtZurueckGezeigt(Rueckgabe? r)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GD.Print("LERNPROBE stadt zurueck runde=" + StadtImProzess.Runden + " pid=" + OS.GetProcessId() + " grund=" + (r?.Hinweis ?? "keine")
            + " start_sichtbar=" + IsVisibleInTree() + " zurueck_ms=" + (Time.GetTicksMsec() - _zurueckAb) + " " + Speicher());
        StadtProbeWeiter();
    }

    /// <summary>Gegenprobe "tauschen": der neue Lern-Start meldet sein erstes Bild nach dem Rueckweg und spielt weiter.</summary>
    private bool StadtProbeNachTausch()
    {
        if (_zurueckAb == 0 || !StadtTauschen() || StadtImProzess.Runden == 0)
        {
            return false;
        }
        GD.Print("LERNPROBE stadt zurueck runde=" + StadtImProzess.Runden + " pid=" + OS.GetProcessId() + " grund=getauscht"
            + " start_sichtbar=" + IsVisibleInTree() + " zurueck_ms=" + (Time.GetTicksMsec() - _zurueckAb) + " " + Speicher());
        StadtProbeWeiter();
        return true;
    }

    private void StadtProbeWeiter()
    {
        if (_spielenKnopf is not { } k || StadtProbeRunden() <= 0)
        {
            return;
        }
        if (StadtImProzess.Runden < StadtProbeRunden())
        {
            k.CallDeferred(BaseButton.MethodName.EmitSignal, BaseButton.SignalName.Pressed);
            return;
        }
        Callable.From(StadtProbeEnde).CallDeferred();
    }

    private async void StadtProbeEnde()
    {
        // zwei Bilder warten: die Stadt ist dann wirklich frei (QueueFree am Ende des Bilds)
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var staedte = GetTree().Root.GetChildren().Count(n => n is GodotSpiel.Haupt);
        GD.Print("LERNPROBE stadt_probe fertig runden=" + StadtImProzess.Runden + " pid=" + OS.GetProcessId() + " staedte_offen=" + staedte
            + " start_sichtbar=" + IsVisibleInTree() + " " + Speicher() + " net_nach_gc_mb=" + GC.GetTotalMemory(true) / 1048576);
        GodotEnde.Beenden(GetTree(), staedte == 0 && IsVisibleInTree() ? 0 : 1);
    }
}
