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

    private async void StadtOeffnen()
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
        SkalaFuer(fremd: true);   // A 1.68.2: die Stadt wie bisher mit Skala 1
        if (QuerNoetig())
        {
            await QuerAbwarten("stadt");   // A 1.69.1 (EE-39a F9): erst bauen, wenn das Fenster quer ist
        }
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
        var weg = RueckgabeVerarbeiten(r);
        _zurueckAb = Time.GetTicksMsec();
        SkalaFuer(fremd: false);
        ProcessMode = ProcessModeEnum.Inherit;
        Visible = true;
        if (weg is not null)
        {
            // A3: aus der Stadt in den Lernteil, „Zurueck“ dort oeffnet die Stadt wieder
            Callable.From(() => LernWegOeffnen(weg, StadtOeffnen)).CallDeferred();
            return;
        }
        // EE-W62h 11: "Zurueck" aus dem Spiel fuehrt immer zum Home-Bildschirm, auch wenn die Stadt aus dem Lernbereich kam
        HomeZeigen("spiel");
        Callable.From(() => StadtZurueckGezeigt(r)).CallDeferred();
    }

    private static LernWeg? RueckgabeVerarbeiten(Rueckgabe? r)
    {
        var daten = Lernplattform.Core.Daten.Ablage.Datenordner();
        var ergebnis = StadtRueckgabe.Verarbeiten(daten, new Lernplattform.Core.Daten.Einstellungen(daten), r);
        GD.Print("LERNPROBE stadt rueckgabe " + ergebnis.Zeile() + " laden_ms=" + (r is null ? "-" : Rueckgabe.Zahl(r.LadenMs)));
        return ergebnis.LernWeg;
    }

    private Action? _lernZurueck;
    private Button? _lernenKnopf;

    /// <summary>
    /// Eine Engine U5 A3 (Naht mit EE U2, abgestimmt 26.12.): Weg aus der Stadt in den Lernteil („Lernen“ am PC zu Hause oder in
    /// der Firma, Quests „an den PC“, Suchtreffer der Tafel). Heute oeffnet er das vorhandene Lernen (Pruefungstrainer); U2 haengt die
    /// Karten-Seite (Fachbereich, Thema) und die Suche an genau diese Methode. „Zurueck“ dort ruft <paramref name="zurueck"/> auf
    /// (aus der Stadt: die Stadt wieder oeffnen). Signatur und Rueckruf bleiben so.
    /// </summary>
    public void LernWegOeffnen(LernWeg weg, Action? zurueck)
    {
        _lernZurueck = zurueck;
        GD.Print("LERNPROBE lernweg art=" + weg.Art + " fach=" + (weg.Fachbereich ?? "-") + " thema=" + (weg.Thema ?? "-"));
        if (_lernenKnopf is { } k)
        {
            k.EmitSignal(BaseButton.SignalName.Pressed);
        }
        if (StadtProbeRunden() > 0)
        {
            LernWegProbe();
        }
    }

    /// <summary>Probe A3: Lernseite sichtbar abwarten, dann „Zurueck“ (oeffnet die Stadt wieder) oder nach der letzten Runde Ende.</summary>
    private async void LernWegProbe()
    {
        for (var i = 0; i < 600 && !LernenSichtbar; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GD.Print("LERNPROBE lernweg seite_sichtbar=" + LernenSichtbar + " runde=" + StadtImProzess.Runden + " pid=" + OS.GetProcessId());
        if (StadtImProzess.Runden >= StadtProbeRunden())
        {
            StadtProbeEnde();
            return;
        }
        LernWegZurueck();
    }

    /// <summary>„Zurueck“ auf einer Lernseite, die aus der Stadt kam: Rueckruf statt Ende; false = kein solcher Weg offen.</summary>
    private bool LernWegZurueck()
    {
        if (_lernZurueck is not { } z || !LernenSichtbar)
        {
            return false;
        }
        _lernZurueck = null;
        if (_start is not null)
        {
            SeiteZeigen(lernen: false);
        }
        else
        {
            _lernSeite!.Visible = false;
        }
        GD.Print("LERNPROBE lernweg zurueck");
        z();
        return true;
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
        // A 1.68.2 (EE-W49 Punkt 2, werkzeuge/godot/handy_emulator.sh): mit --rueckweg-warten <s> bleibt der Lern-Start nach der
        // letzten Runde so lange stehen (Probe: wieder Hochformat, Leisten, Waechter AUSSPARUNG, Bildschirmfoto), dann das Ende
        if (Wert("--rueckweg-warten") is { } warten)
        {
            await ToSignal(GetTree().CreateTimer(double.Parse(warten, System.Globalization.CultureInfo.InvariantCulture), processAlways: true), SceneTreeTimer.SignalName.Timeout);
            LernGeraet.Pruefen(this, "rueckweg");
            GD.Print("LERNPROBE rueckweg bereit pid=" + OS.GetProcessId());
            await ToSignal(GetTree().CreateTimer(4.0, processAlways: true), SceneTreeTimer.SignalName.Timeout);
        }
        var staedte = GetTree().Root.GetChildren().Count(n => n is GodotSpiel.Haupt);
        GD.Print("LERNPROBE stadt_probe fertig runden=" + StadtImProzess.Runden + " pid=" + OS.GetProcessId() + " staedte_offen=" + staedte
            + " start_sichtbar=" + IsVisibleInTree() + " " + Speicher() + " net_nach_gc_mb=" + GC.GetTotalMemory(true) / 1048576);
        GodotEnde.Beenden(GetTree(), staedte == 0 && IsVisibleInTree() ? 0 : 1);
    }
}
