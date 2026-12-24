using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Godot;

namespace Stadtbau.GodotWerkzeug.Oberflaechenprobe;

/// <summary>
/// Weisung EE-W1 (gemeinsame Oberflaechen-Probe, Teil Werkzeug; Kurzplan GU-73 b): dieselbe Quest-Liste (600 Karten) und derselbe
/// Dialog mit Textfeld einmal mit dem eigenen Baukasten (<see cref="EigenWeg"/>, unveraendert wie im Werkzeug) und einmal mit
/// echten Godot-Controls (<see cref="GodotWeg"/>, gleiche Namen darunter). Nur hinter dem Schalter <c>--oberflaechenprobe</c>;
/// das Werkzeug selbst bleibt unveraendert.
/// <para>Schalter: <c>--weg eigen|godot</c>, <c>--aus &lt;datei&gt;</c> (eine JSON-Zeile je Lauf anhaengen), <c>--karten &lt;n&gt;</c>
/// (Vorgabe 600), <c>--skala 1|1.5|2</c>, <c>--dunkel</c>, <c>--hand</c> (keine Messung, Fenster bleibt offen: von Hand bedienen
/// und Bilder machen), <c>--bild &lt;datei&gt;</c> (nach dem Aufbau ein Bild der Flaeche speichern).</para>
/// Gemessen je Lauf: Aufbau bis erstes Bild, Rollen durch alle Karten (Abstand der Bilder: Mittel, 95 %, hoechster), Speicher
/// (verwaltet und Godot), Knotenzahl, Dialog oeffnen und schliessen bis zum Bild. Senkrechter Abgleich aus (Bilder so schnell es geht),
/// damit die Bildzeit die Arbeit zeigt und nicht den Takt des Bildschirms.
/// </summary>
internal sealed partial class Probe(string[] argumente) : Node
{
    internal const string Schalter = "--oberflaechenprobe";

    private readonly Stopwatch _uhr = Stopwatch.StartNew();
    private IWeg _weg = null!;

    private string? Wert(string schalter)
    {
        var i = Array.IndexOf(argumente, schalter);
        return i >= 0 && i + 1 < argumente.Length ? argumente[i + 1] : null;
    }

    private bool Hat(string schalter) => argumente.Contains(schalter);

    public override async void _Ready()
    {
        var weg = Wert("--weg") ?? "godot";
        var karten = int.Parse(Wert("--karten") ?? "600", CultureInfo.InvariantCulture);
        var skala = double.Parse(Wert("--skala") ?? "1", CultureInfo.InvariantCulture);
        var dunkel = Hat("--dunkel");
        var hand = Hat("--hand");
        if (!hand)
        {
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps = 0;
        }
        var fenster = GetWindow();
        if (fenster.Size.X < 1280)
        {
            fenster.Size = new Vector2I(1440, 810);
        }
        var daten = QuestKarten.Laden(karten);
        _weg = weg == "eigen" ? new EigenWeg() : new GodotWeg();
        await Bild();
        var vorher = Speicher();
        var t0 = _uhr.Elapsed.TotalMilliseconds;
        _weg.Bauen(this, daten, skala, dunkel);
        await Bild();
        var aufbau = _uhr.Elapsed.TotalMilliseconds - t0;
        await Bild();
        if (Wert("--bild") is { } bild)
        {
            await Bild();
            GetViewport().GetTexture().GetImage().SavePng(bild);
        }
        if (hand)
        {
            if (Hat("--dialog"))
            {
                // Dialog mit Textfeld offen lassen (Bild, Markieren, Bildschirmtastatur am Tablet)
                _weg.DialogOeffnen();
                for (var i = 0; i < 90; i++)
                {
                    await Bild();
                }
                if (Wert("--bild") is { } bild2)
                {
                    GetViewport().GetTexture().GetImage().SavePng(bild2.Replace(".png", "_dialog.png"));
                }
                if (Hat("--tippen"))
                {
                    // EE-W5 Punkt 2: echtes Tippen ins Feld von aussen (emulator.sh, adb shell input tap); das Feld ist das zuletzt
                    // eingehaengte sichtbare Textfeld (der Dialog kommt nach der Liste)
                    await TippProbe.Ablauf(this, "OBERFLAECHENPROBE", () => LetztesFeld(GetTree().Root)!, _weg.Tastatur);
                }
                else
                {
                    GD.Print("OBERFLAECHENPROBE Tastatur: Hoehe " + DisplayServer.VirtualKeyboardGetHeight() + " px");
                }
            }
            GD.Print("OBERFLAECHENPROBE hand " + weg + " bereit, Aufbau " + aufbau.ToString("F1", CultureInfo.InvariantCulture) + " ms");
            if (Hat("--ende"))
            {
                GetTree().Quit();
            }
            return;
        }
        // Rollen: je Bild ein Schritt von einem Zehntel der sichtbaren Hoehe, bis unten
        var abstaende = new List<double>();
        var schritt = Math.Max(20, _weg.SichtHoehe / 10);
        var ende = _weg.GesamtHoehe - _weg.SichtHoehe;
        var letzt = _uhr.Elapsed.TotalMilliseconds;
        for (var y = schritt; y <= ende + schritt; y += schritt)
        {
            _weg.Rollen(Math.Min(y, ende));
            await Bild();
            var jetzt = _uhr.Elapsed.TotalMilliseconds;
            abstaende.Add(jetzt - letzt);
            letzt = jetzt;
        }
        var nachher = Speicher();
        var knoten = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount);
        t0 = _uhr.Elapsed.TotalMilliseconds;
        _weg.DialogOeffnen();
        await Bild();
        var dialogAuf = _uhr.Elapsed.TotalMilliseconds - t0;
        t0 = _uhr.Elapsed.TotalMilliseconds;
        _weg.DialogSchliessen();
        await Bild();
        var dialogZu = _uhr.Elapsed.TotalMilliseconds - t0;
        abstaende.Sort();
        var zeile = new Dictionary<string, object>
        {
            ["teil"] = "werkzeug",
            ["weg"] = weg,
            ["system"] = OS.GetName(),
            ["grafik"] = RenderingServer.GetVideoAdapterName(),
            ["karten"] = karten,
            ["aufbau_ms"] = Math.Round(aufbau, 2),
            ["bilder_rollen"] = abstaende.Count,
            ["bild_mittel_ms"] = Math.Round(abstaende.Average(), 3),
            ["bild_95_ms"] = Math.Round(abstaende[(int)Math.Min(abstaende.Count - 1, Math.Ceiling(abstaende.Count * 0.95) - 1)], 3),
            ["bild_max_ms"] = Math.Round(abstaende[^1], 3),
            ["speicher_verwaltet_mb"] = Math.Round((nachher.Verwaltet - vorher.Verwaltet) / 1048576.0, 2),
            ["speicher_godot_mb"] = Math.Round((nachher.Godot - vorher.Godot) / 1048576.0, 2),
            ["knoten"] = knoten,
            ["dialog_auf_ms"] = Math.Round(dialogAuf, 2),
            ["dialog_zu_ms"] = Math.Round(dialogZu, 2),
        };
        var text = JsonSerializer.Serialize(zeile);
        GD.Print("OBERFLAECHENPROBE " + text);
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

    private static (long Verwaltet, long Godot) Speicher()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        return (GC.GetTotalMemory(true), (long)OS.GetStaticMemoryUsage());
    }

    /// <summary>Wartet, bis Godot das naechste Bild fertig gezeichnet hat.</summary>
    private static LineEdit? LetztesFeld(Node n)
    {
        LineEdit? letztes = n is LineEdit l && l.IsVisibleInTree() ? l : null;
        foreach (var kind in n.GetChildren(includeInternal: true))
        {
            letztes = LetztesFeld(kind) ?? letztes;
        }
        return letztes;
    }

    internal async Task Bild() => await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
}

/// <summary>Ein Weg der Probe (eigen oder Godot).</summary>
internal interface IWeg
{
    void Bauen(Node wirt, IReadOnlyList<QuestKarten.Karte> karten, double skala, bool dunkel);

    /// <summary>Sichtbare Hoehe der Liste in Bildpunkten.</summary>
    double SichtHoehe { get; }

    /// <summary>Ganze Hoehe der Liste in Bildpunkten.</summary>
    double GesamtHoehe { get; }

    void Rollen(double y);

    void DialogOeffnen();

    void DialogSchliessen();

    /// <summary>EE-W5 Punkt 2: die Bildschirmtastatur ist offen (Hoehe in Bildpunkten); das Feld soll sichtbar bleiben.</summary>
    void Tastatur(int hoehe);
}
