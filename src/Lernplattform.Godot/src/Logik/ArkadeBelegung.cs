using System.Text.RegularExpressions;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Weisung ARK-2: welche Aufgaben ein Arkade-Spiel bekommt und womit sie ab Werk ausgeloest werden. Die Namen sind die der
/// Tastenbelegung und (ab Patch 2a) der Controllerbelegung; neu sind nur die Arkade-Aufgaben. Mehrere Aufgaben teilen sich Tasten:
/// jedes Spiel fragt nur seine eigenen ab. Eigene Belegungen des Spielers kommen
/// ueber <c>ArkadeKontext.Tasten</c>; was die Stadt schon als Godot-Aktion fuer den Controller eingerichtet hat, bleibt unveraendert.
/// Ohne Godot, damit die Tests die Vorgaben gegen die Tastenbelegung pruefen.
/// </summary>
public static class ArkadeBelegung
{
    public const string Links = "geh_links", Rechts = "geh_rechts", Hoch = "geh_vor", Runter = "geh_zurueck";
    public const string Springen = "springen", Handeln = "handeln", Zurueck = "zurueck";
    public const string Schiessen = "arkade_schiessen", Waffe = "arkade_waffe", Pause = "arkade_pause", Ausweichen = "arkade_ausweichen";
    public const string Kraft1 = "arkade_kraft1", Kraft2 = "arkade_kraft2", Kraft3 = "arkade_kraft3", Laterne = "arkade_laterne";
    public const string Stehen = "arkade_stehen", Ausruestung = "arkade_ausruestung", Kraefte = "arkade_kraefte", Karte = "arkade_karte";
    public const string ZielLinks = "arkade_ziel_links", ZielRechts = "arkade_ziel_rechts", ZielHoch = "arkade_ziel_hoch", ZielRunter = "arkade_ziel_runter";

    /// <summary>Strategie-Spiele (Weisung ARK-86, Wunsch aus AEB-23): Kamera naeher und weiter, naechste Welle rufen, Spieltempo umschalten.</summary>
    public const string ZoomRein = "arkade_zoom_rein", ZoomRaus = "arkade_zoom_raus", Welle = "arkade_welle", Tempo = "arkade_tempo";

    /// <summary>Nur fuer Schilder: „zielen“ ist keine Aktion, die Maus zielt mit ihrem Ort.</summary>
    public const string MausZielen = "maus_zielen";

    /// <summary>Stick, der geht (Namen wie Patch 2a, <c>ControllerEingabe</c>).</summary>
    public const string StickLinks = "stick_geh_links", StickRechts = "stick_geh_rechts", StickHoch = "stick_geh_vor", StickRunter = "stick_geh_zurueck";

    /// <summary>Aufgabe, Tasten (Namen wie die Tastenbelegung), Knopf des Controllers (Namen wie Patch 2a, "" = keiner).</summary>
    public static readonly IReadOnlyList<(string Id, string[] Tasten, string Knopf)> Aufgaben =
    [
        (Links, ["A"], ""),
        (Rechts, ["D"], ""),
        (Hoch, ["W"], ""),
        (Runter, ["S"], ""),
        (Springen, ["Space"], "X"),
        (Handeln, ["F"], "A"),
        (Zurueck, ["Escape"], "B"),
        (Schiessen, ["J"], "RT"),
        (Waffe, ["K"], "RB"),
        (Pause, ["Escape"], "Start"),
        (Ausweichen, ["Space"], "LT"),
        (Kraft1, ["Q"], "RB"),
        (Kraft2, ["E"], "LB"),
        (Kraft3, ["R"], "Y"),
        (Laterne, ["F"], "X"),
        (Stehen, ["LeftShift"], ""),
        (Ausruestung, ["I"], ""),
        (Kraefte, ["K"], ""),
        (Karte, ["Tab"], "Back"),
        (ZielLinks, ["Left"], ""),
        (ZielRechts, ["Right"], ""),
        (ZielHoch, ["Up"], ""),
        (ZielRunter, ["Down"], ""),
        (ZoomRein, ["OemPlus"], "Steuerkreuz hoch"),
        (ZoomRaus, ["OemMinus"], "Steuerkreuz runter"),
        (Welle, ["F"], "Y"),
        (Tempo, ["Tab"], "Back"),
    ];

    /// <summary>Stick-Richtungen: Aktion, Godot <c>JoyAxis</c> (Zahl), Vorzeichen. Der linke Stick geht, der rechte zielt.</summary>
    public static readonly IReadOnlyList<(string Id, int Achse, int Richtung)> Sticks =
    [
        (StickLinks, 0, -1), (StickRechts, 0, 1), (StickHoch, 1, -1), (StickRunter, 1, 1),
        (ZielLinks, 2, -1), (ZielRechts, 2, 1), (ZielHoch, 3, -1), (ZielRunter, 3, 1),
    ];

    /// <summary>Aufgaben, die es nur in den Arkade-Spielen gibt (noch nicht in den Optionen belegbar).</summary>
    public static bool NurArkade(string aufgabe) => aufgabe.StartsWith("arkade_", StringComparison.Ordinal);

    /// <summary>
    /// Findet Tasten und Knoepfe, die in derselben Lage zwei verschiedene Dinge tun, z. B. „F: Licht und Rutschen“. Loesen zwei Aufgaben
    /// dasselbe aus (Pause und Zurueck schliessen beide das Menue), ist das kein Fund. Leere Liste = jede Taste hat nur eine Aufgabe.
    /// </summary>
    public static List<string> Doppelt(IEnumerable<(string Was, IEnumerable<string> Womit)> lage) =>
        [.. lage.SelectMany(l => l.Womit.Where(w => w.Length > 0).Select(w => (l.Was, Womit: w)))
            .GroupBy(p => p.Womit, p => p.Was)
            .Select(g => (g.Key, Was: g.Distinct().ToList()))
            .Where(g => g.Was.Count > 1)
            .Select(g => $"{g.Key}: {string.Join(" und ", g.Was)}")];

    /// <summary>
    /// Nennt ein eingeblendeter Text eine Taste oder einen Knopf? Nico 24.12.2026: Steuerungshinweise stehen nur auf Tafeln in der Spielwelt
    /// und in der Pause. <paramref name="namen"/> = so, wie die Tafeln sie nennen; gesucht wird das ganze Wort.
    /// </summary>
    public static bool NenntTaste(string text, IEnumerable<string> namen) =>
        namen.Any(n => n.Length > 0 && Regex.IsMatch(text, $@"(?<!\w){Regex.Escape(n)}(?!\w)", RegexOptions.CultureInvariant));

    /// <summary>Godot <c>JoyButton</c> (Zahl) zum Knopfnamen; das Steuerkreuz auch mit vollem Namen, weil „Hoch“ allein ein gewoehnliches Wort ist (<see cref="NenntTaste"/>).</summary>
    public static int? Knopfnummer(string knopf) => knopf switch
    {
        "A" => 0, "B" => 1, "X" => 2, "Y" => 3, "Back" => 4, "Start" => 6, "LS" => 7, "RS" => 8, "LB" => 9, "RB" => 10,
        "Hoch" or "Steuerkreuz hoch" => 11, "Runter" or "Steuerkreuz runter" => 12, "Links" => 13, "Rechts" => 14, _ => null,
    };

    /// <summary>Knopfname zu Godots <c>JoyButton</c> (Umkehrung von <see cref="Knopfnummer"/>).</summary>
    public static string? Knopfname(int nummer) =>
        new[] { "A", "B", "X", "Y", "Back", "Start", "LS", "RS", "LB", "RB", "Hoch", "Runter", "Links", "Rechts" }.FirstOrDefault(n => Knopfnummer(n) == nummer);

    /// <summary>Godot <c>JoyAxis</c> der Abzuege.</summary>
    public static int? Abzug(string knopf) => knopf switch { "LT" => 4, "RT" => 5, _ => null };

    /// <summary>Name einer Taste der Tastenbelegung (Avalonia) so, wie Godot sie nennt.</summary>
    public static string GodotTaste(string taste) => taste switch
    {
        "OemPlus" => "Plus",
        "OemMinus" => "Minus",
        "OemComma" => "Comma",
        "OemPeriod" => "Period",
        "Add" => "Kp Add",
        "Subtract" => "Kp Subtract",
        "Multiply" => "Kp Multiply",
        "Divide" => "Kp Divide",
        "Decimal" => "Kp Period",
        "Back" => "Backspace",
        "Return" => "Enter",
        // Godot kennt links und rechts nur als eine Taste
        "LeftShift" or "RightShift" => "Shift",
        "LeftCtrl" or "RightCtrl" => "Ctrl",
        _ when taste.Length == 2 && taste[0] == 'D' && char.IsAsciiDigit(taste[1]) => taste[1..],
        _ when taste.StartsWith("NumPad", StringComparison.Ordinal) => "Kp " + taste["NumPad".Length..],
        _ => taste,
    };

    /// <summary>Unter diesem Ausschlag steht der Stick still (wie Patch 2a).</summary>
    public const float Totzone = 0.2f;

    /// <summary>Stick-Wert ohne Totzone, danach wieder stufenlos von 0 bis 1.</summary>
    public static float OhneTotzone(float wert)
    {
        var betrag = Math.Abs(wert);
        return betrag <= Totzone ? 0 : Math.Sign(wert) * Math.Min(1, (betrag - Totzone) / (1 - Totzone));
    }

    /// <summary>Ab diesem Ausschlag (nach der Totzone) hat ein Zielstick eine Richtung; darunter federt er nur zurueck.</summary>
    public const float ZieltAb = 0.25f;

    /// <summary>Ab diesem Ausschlag (nach der Totzone) ist der Zielstick auf dem Bildschirm „gezogen“ und schießt auch.</summary>
    public const float GezogenAb = 0.5f;

    /// <summary>
    /// Zielstick (Weisung ARK-86): die Totzone gilt fuer den ganzen Ausschlag, nicht je Achse. Je Achse schluckte sie die kleinere Achse und bog
    /// jede Richtung nahe an waagerecht und senkrecht um bis zu 11 Grad; so bleibt die Richtung genau die des Daumens. Laenge 0 bis 1.
    /// </summary>
    public static (float X, float Y) StickOhneTotzone(float x, float y)
    {
        var lang = MathF.Sqrt((x * x) + (y * y));
        var neu = OhneTotzone(lang);
        return neu <= 0 ? (0, 0) : (x / lang * neu, y / lang * neu);
    }

    /// <summary>
    /// Ist das ein echter Controller? Am PC nur Geraete, die Godot kennt (sonst zaehlt auch Fremdes mit Achsen). Android meldet selbst nur
    /// Gamepads; ein dort unbekanntes Modell bekommt von Godot die Standard-Belegung und gilt trotzdem als „nicht bekannt“ (ARK-86a).
    /// </summary>
    public static bool EchtesGamepad(bool bekannt, bool android) => bekannt || android;
}
