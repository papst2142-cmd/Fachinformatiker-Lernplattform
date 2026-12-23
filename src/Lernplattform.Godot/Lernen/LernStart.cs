using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Weisung EE-W1 (gemeinsame Oberflaechen-Probe, Teil Lernen; Plan GU-79 Abschnitt 5, Nico 2a/4a): Startbildschirm
/// "Lernen | Spielen" in Godot, rein 2D, ohne Stadt. "Lernen" oeffnet sofort das Fragen-Lernen (<see cref="FragenLernen"/>) mit
/// dem echten Core; "Spielen" laedt die Stadt wie heute (<c>res://Haupt.tscn</c>). Nur Probe: gestartet mit der Szene
/// <c>res://Lernen/LernStart.tscn</c> auf der Befehlszeile; das Spiel und die App bleiben unveraendert.
/// <para>Schalter nach <c>--</c>: <c>--skala 1|1.5|2</c>, <c>--dunkel</c>, <c>--lernen</c> (selbst "Lernen" tippen), <c>--messen</c> (selbst "Lernen" tippen, drei Fragen
/// beantworten, Zeiten messen, beenden), <c>--aus &lt;datei&gt;</c> (JSON-Zeile anhaengen), <c>--bild &lt;praefix&gt;</c> (Bilder
/// Startbildschirm, Frage, Antwort speichern), <c>--lernstand &lt;db&gt;</c> (Lernstand, Vorgabe die Datei im Datenordner; immer
/// nur eine Kopie wird gelesen, nie geschrieben).</para>
/// </summary>
public partial class LernStart : Control
{
    private static readonly double ProzessStart = (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;
    private readonly Stopwatch _uhr = Stopwatch.StartNew();
    private string[] _args = [];
    private Palette _palette = null!;
    private Theme _thema = null!;

    private string? Wert(string schalter)
    {
        var i = Array.IndexOf(_args, schalter);
        return i >= 0 && i + 1 < _args.Length ? _args[i + 1] : null;
    }

    /// <summary>Millisekunden seit dem Start des Prozesses.</summary>
    private double SeitStart => ProzessStart + _uhr.Elapsed.TotalMilliseconds;

    public override async void _Ready()
    {
        _args = OS.GetCmdlineUserArgs();
        var messen = _args.Contains("--messen");
        if (messen)
        {
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        }
        var skala = double.Parse(Wert("--skala") ?? "1", CultureInfo.InvariantCulture);
        GetWindow().ContentScaleFactor = (float)skala;
        _palette = Farbwelt.Berechne(_args.Contains("--dunkel") ? Farbwelt.Dunkel : Farbwelt.Hell, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund);
        _thema = LernThema.Bauen(_palette);
        Theme = _thema;
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Lerninhalte und Lernstand laden schon im Hintergrund, waehrend der Startbildschirm steht
        var laden = Task.Run(() => LernDaten.Laden(Wert("--lernstand")));
        var start = StartBildschirm(out var lernen, out var spielen);
        AddChild(start);
        await Bild();
        var startbild = SeitStart;
        if (Wert("--bild") is { } praefix)
        {
            Speichern(praefix + "_1_start.png");
        }
        var getippt = new TaskCompletionSource();
        lernen.Pressed += () => getippt.TrySetResult();
        spielen.Pressed += () => GetTree().ChangeSceneToFile("res://Haupt.tscn");
        if (messen || _args.Contains("--lernen"))
        {
            lernen.EmitSignal(BaseButton.SignalName.Pressed);
        }
        await getippt.Task;
        var tipp = SeitStart;
        var daten = await laden;
        var seite = new FragenLernen(daten, _palette);
        start.QueueFree();
        AddChild(seite);
        seite.Starten();
        await Bild();
        var ersteFrage = SeitStart;
        if (Wert("--bild") is { } p2)
        {
            Speichern(p2 + "_2_frage.png");
        }
        if (!messen)
        {
            await HandProben(seite);
            GD.Print("LERNPROBE hand: Startbild " + Ms(startbild) + " ms, erste Frage " + Ms(ersteFrage - tipp) + " ms nach dem Tippen");
            if (_args.Contains("--ende"))
            {
                GetTree().Quit();
            }
            return;
        }
        // drei Fragen beantworten (immer die erste Option), je Schritt bis zum Bild messen
        var schritte = new List<double>();
        for (var i = 0; i < 3; i++)
        {
            var t0 = SeitStart;
            seite.ErsteOptionWaehlenUndEinreichen();
            await Bild();
            schritte.Add(SeitStart - t0);
            if (i == 0 && Wert("--bild") is { } p3)
            {
                Speichern(p3 + "_3_antwort.png");
            }
            t0 = SeitStart;
            seite.Weiter();
            await Bild();
            schritte.Add(SeitStart - t0);
        }
        schritte.Sort();
        var zeile = new Dictionary<string, object>
        {
            ["teil"] = "lernen",
            ["weg"] = "godot",
            ["system"] = OS.GetName(),
            ["grafik"] = RenderingServer.GetVideoAdapterName(),
            ["startbild_ms"] = Ms(startbild),
            ["erste_frage_nach_tipp_ms"] = Ms(ersteFrage - tipp),
            ["start_bis_erste_frage_ms"] = Ms(ersteFrage),
            ["daten_ms"] = Ms(daten.LadenMs),
            ["fragen"] = daten.Fragen,
            ["lernstand"] = daten.Lernstand,
            ["schritt_mittel_ms"] = Ms(schritte.Average()),
            ["schritt_max_ms"] = Ms(schritte[^1]),
            ["knoten"] = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount),
            ["speicher_godot_mb"] = Math.Round(OS.GetStaticMemoryUsage() / 1048576.0, 2),
            ["speicher_verwaltet_mb"] = Math.Round(GC.GetTotalMemory(false) / 1048576.0, 2),
        };
        var text = JsonSerializer.Serialize(zeile);
        GD.Print("LERNPROBE " + text);
        if (Wert("--aus") is { } aus)
        {
            // Lauf 1 der Probe (Windows): ein falscher Pfad warf hier, das Programm endete nie und lief bis zur Zeitgrenze;
            // jetzt endet es sofort mit Rueckgabe 1 und nennt den Pfad
            try
            {
                File.AppendAllText(aus, text + "\n");
            }
            catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
            {
                GD.PrintErr("FEHLER: Ergebnis nicht geschrieben: " + Path.GetFullPath(aus) + ": " + fehler.Message);
                GetTree().Quit(1);
                return;
            }
        }
        GetTree().Quit();
    }

    /// <summary>
    /// Proben fuer die Bilder "von Hand" (ohne Messung): <c>--markieren</c> markiert den Fragetext und kopiert ihn in die
    /// Zwischenablage (Godot fertig: RichTextLabel.SelectAll, Zwischenablage des Systems), <c>--tastatur</c> setzt den Fokus in das
    /// Freitextfeld (am Tablet oeffnet Godot die Bildschirmtastatur selbst). Danach ein Bild <c>_4_hand.png</c>.
    /// </summary>
    private async Task HandProben(FragenLernen seite)
    {
        if (_args.Contains("--markieren"))
        {
            var kopiert = seite.FrageMarkierenUndKopieren();
            GD.Print("LERNPROBE markiert und kopiert: " + kopiert.Length + " Zeichen, Zwischenablage gleich: " + (DisplayServer.ClipboardGet() == kopiert));
        }
        if (_args.Contains("--tastatur"))
        {
            seite.FreitextFokus();
            for (var i = 0; i < 90; i++)
            {
                await Bild();
            }
            GD.Print("LERNPROBE Tastatur: Hoehe " + DisplayServer.VirtualKeyboardGetHeight() + " px");
        }
        await Bild();
        if (Wert("--bild") is { } praefix)
        {
            Speichern(praefix + "_4_hand.png");
        }
    }

    private static double Ms(double ms) => Math.Round(ms, 1);

    private void Speichern(string datei) => GetViewport().GetTexture().GetImage().SavePng(datei);

    private async Task Bild() => await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);

    private Control StartBildschirm(out Button lernen, out Button spielen)
    {
        var flaeche = new PanelContainer();
        flaeche.SetAnchorsPreset(LayoutPreset.FullRect);
        flaeche.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = LernThema.Farbe(_palette, "bg") });
        var mitte = new CenterContainer();
        flaeche.AddChild(mitte);
        var stapel = new VBoxContainer();
        stapel.AddThemeConstantOverride("separation", 24);
        mitte.AddChild(stapel);
        var titel = new Label { Text = "Fachinformatiker Lernplattform", HorizontalAlignment = HorizontalAlignment.Center };
        titel.AddThemeFontSizeOverride("font_size", 30);
        titel.AddThemeFontOverride("font", LernThema.Fett);
        stapel.AddChild(titel);
        var zeile = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        zeile.AddThemeConstantOverride("separation", 24);
        lernen = GrosserKnopf("Lernen", "accent");
        spielen = GrosserKnopf("Spielen", "card_hi");
        zeile.AddChild(lernen);
        zeile.AddChild(spielen);
        stapel.AddChild(zeile);
        lernen.CallDeferred(Control.MethodName.GrabFocus);
        return flaeche;
    }

    private Button GrosserKnopf(string text, string flaeche)
    {
        var k = new Button { Text = text, CustomMinimumSize = new Vector2(240, 120), AccessibilityName = text };
        k.AddThemeFontSizeOverride("font_size", 26);
        k.AddThemeFontOverride("font", LernThema.Fett);
        LernThema.KnopfStil(k, _palette, flaeche, 16);
        return k;
    }
}
