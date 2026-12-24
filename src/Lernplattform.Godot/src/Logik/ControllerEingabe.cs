using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Patch 2a (Sammelliste 631, Weisungen GU-45aw/45ax): der Controller als gleichwertige Eingabe neben Finger und Tastatur. Hier steht
/// ohne Godot, was der Godot-Teil (Haupt.Controller.cs) braucht: die Godot-Nummern der Knoepfe und Achsen, die Namen der Godot-Aktionen
/// (eine Aktion je Aufgabe, Name = Aufgabe der <see cref="Tastenbelegung"/> bzw. <see cref="Controllerbelegung"/>), welche Knoepfe Godots
/// eigene Oberflaechen-Aktionen (<c>ui_*</c>) bekommen, das Wiederholen gehaltener Kamera-Knoepfe (wie eine gehaltene Taste) und die
/// Kanten (gedrueckt/losgelassen) aus Knoepfen und Abzuegen.
/// </summary>
public static class ControllerEingabe
{
    /// <summary>Godot <c>JoyButton</c> (Zahl) zur Kennung in <see cref="Controllerbelegung.Knoepfe"/>.</summary>
    public static readonly IReadOnlyDictionary<int, string> GodotKnopf = new Dictionary<int, string>
    {
        [0] = "A",
        [1] = "B",
        [2] = "X",
        [3] = "Y",
        [4] = "Back",
        [6] = "Start",
        [7] = "LS",
        [8] = "RS",
        [9] = "LB",
        [10] = "RB",
        [11] = "Hoch",
        [12] = "Runter",
        [13] = "Links",
        [14] = "Rechts",
    };

    /// <summary>Godot <c>JoyAxis</c> der Abzuege (LT, RT): sie sind bei Godot Achsen von 0 bis 1, kein Knopf.</summary>
    public const int AchseAbzugLinks = 4;

    public const int AchseAbzugRechts = 5;

    /// <summary>Godot <c>JoyAxis</c> der Sticks.</summary>
    public const int AchseLinksX = 0, AchseLinksY = 1, AchseRechtsX = 2, AchseRechtsY = 3;

    /// <summary>Ab diesem Ausschlag gilt ein Abzug als gedrueckt (und beim Belegen ein Stick als bewegt).</summary>
    public const float AbzugAb = 0.5f;

    /// <summary>Totzone der Sticks (darunter keine Bewegung; Godots uebliche Totzone ist 0,5 fuer Oberflaeche, fuers Gehen zu grob).</summary>
    public const float Totzone = 0.2f;

    /// <summary>Godot <c>JoyButton</c>-Zahl zur Kennung oder null (die Abzuege sind Achsen: <see cref="AbzugAchse"/>).</summary>
    public static int? GodotNummer(string knopf) => GodotKnopf.FirstOrDefault(p => p.Value == knopf) is { Value: not null } p ? p.Key : null;

    /// <summary>Achse eines Abzugs (LT, RT) oder null.</summary>
    public static int? AbzugAchse(string knopf) => knopf switch { "LT" => AchseAbzugLinks, "RT" => AchseAbzugRechts, _ => null };

    /// <summary>Kennung eines Abzugs zur Achse oder null.</summary>
    public static string? AbzugVonAchse(int achse) => achse switch { AchseAbzugLinks => "LT", AchseAbzugRechts => "RT", _ => null };

    // ---------- Namen der Godot-Aktionen ----------

    /// <summary>Godot-Aktionen der Sticks: Gehen (der Stick nach <see cref="Controllerbelegung.StickGehen"/>) und Kamera (der andere).</summary>
    public const string StickGehVor = "stick_geh_vor", StickGehZurueck = "stick_geh_zurueck", StickGehLinks = "stick_geh_links", StickGehRechts = "stick_geh_rechts";

    public const string StickKameraHoch = "stick_kamera_hoch", StickKameraRunter = "stick_kamera_runter", StickKameraLinks = "stick_kamera_links", StickKameraRechts = "stick_kamera_rechts";

    /// <summary>Alle eigenen Aktionen: eine je Aufgabe (Name = Aufgabe) und die acht Stick-Richtungen.</summary>
    public static IEnumerable<string> AlleAktionen =>
        Controllerbelegung.Aufgaben.Select(a => a.Id)
            .Concat([StickGehVor, StickGehZurueck, StickGehLinks, StickGehRechts, StickKameraHoch, StickKameraRunter, StickKameraLinks, StickKameraRechts]);

    /// <summary>
    /// Godots Oberflaechen-Aktionen, die einen Knopf aus der Belegung bekommen (Godot hat ab Werk nur Steuerkreuz und linken Stick fuer
    /// <c>ui_up/down/left/right</c>): bestaetigen = Knopf von „Handeln“, zurueck = Knopf von „Zurück“, naechstes/voriges Feld = Knoepfe
    /// von „rechts drehen“/„links drehen“ (die Schultern). So geht jede Godot-Oberflaeche (Tafel, Handy, spaeter der Lernteil) mit dem
    /// Controller, wie der Spieler ihn belegt hat.
    /// </summary>
    public static readonly IReadOnlyList<(string Ui, string Aufgabe)> UiAktionen =
    [
        ("ui_accept", Tastenbelegung.Handeln),
        ("ui_cancel", Controllerbelegung.Zurueck),
        ("ui_focus_next", Tastenbelegung.DrehRechts),
        ("ui_focus_prev", Tastenbelegung.DrehLinks),
    ];

    // ---------- Wiederholen gehaltener Knoepfe ----------

    /// <summary>
    /// Aufgaben, die wie eine gehaltene Taste wiederholen (die Tastatur wiederholt sie ueber das System): Kamera schieben, drehen,
    /// zoomen, neigen. Alle anderen (Handeln, Springen, Ich-Sicht ...) wirken einmal je Druck.
    /// </summary>
    public static readonly IReadOnlySet<string> Wiederholend = new HashSet<string>(StringComparer.Ordinal)
    {
        Tastenbelegung.Links, Tastenbelegung.Rechts, Tastenbelegung.Hoch, Tastenbelegung.Runter, Tastenbelegung.DrehLinks,
        Tastenbelegung.DrehRechts, Tastenbelegung.Naeher, Tastenbelegung.Weiter, Tastenbelegung.Steiler, Tastenbelegung.Flacher,
    };

    /// <summary>Erste Wiederholung nach (s) und Abstand danach (s), wie die uebliche Tastenwiederholung.</summary>
    public const double WiederholenAb = 0.4, WiederholenAlle = 1.0 / 25;
}

/// <summary>
/// Kanten und Wiederholung der Controller-Aufgaben: der Godot-Teil meldet je Ereignis, ob eine Aufgabe gerade gehalten ist
/// (<see cref="Setzen"/>), und je Bild die Zeit (<see cref="Takt"/>). Ein Abzug meldet bei jeder Bewegung, ein Knopf je Druck; hier wird
/// daraus genau ein „gedrueckt“ und ein „losgelassen“. Fokusverlust und abgezogener Controller lassen alles los (<see cref="AlleLos"/>):
/// danach gilt ein noch gehaltener Knopf erst nach neuem Druck (nichts bleibt haengen, nichts loest von allein aus).
/// </summary>
public sealed class ControllerKanten
{
    private readonly Dictionary<string, double> _gehalten = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _naechste = new(StringComparer.Ordinal);
    private readonly HashSet<string> _gesperrt = new(StringComparer.Ordinal);

    /// <summary>Gerade gehaltene Aufgaben.</summary>
    public IReadOnlyCollection<string> Gehalten => _gehalten.Keys;

    /// <summary>Seit wann (s) die Aufgabe gehalten ist, null = nicht gehalten (nur lesen, fuer die Eingabe-Probe).</summary>
    public double? GehaltenSeit(string aufgabe) => _gehalten.TryGetValue(aufgabe, out var seit) ? seit : null;

    /// <summary>
    /// Zustand einer Aufgabe zur Zeit <paramref name="t"/> (s). Rueckgabe: true = eben gedrueckt, false = eben losgelassen, null = keine
    /// Aenderung. <paramref name="stetig"/> = ein Abzug (meldet sich bei jeder Bewegung neu): nach <see cref="AlleLos"/> gilt er erst
    /// wieder, wenn er einmal los war. Ein Knopf meldet nur Wechsel: sein naechster Druck ist immer ein neuer Druck.
    /// </summary>
    public bool? Setzen(string aufgabe, bool an, double t, bool stetig = false)
    {
        if (_gesperrt.Contains(aufgabe))
        {
            if (stetig && an)
            {
                return null;
            }
            _gesperrt.Remove(aufgabe);
            if (!an)
            {
                return null;
            }
        }
        if (an == _gehalten.ContainsKey(aufgabe))
        {
            return null;
        }
        if (an)
        {
            _gehalten[aufgabe] = t;
            _naechste[aufgabe] = t + ControllerEingabe.WiederholenAb;
        }
        else
        {
            _gehalten.Remove(aufgabe);
            _naechste.Remove(aufgabe);
        }
        return an;
    }

    /// <summary>
    /// Wiederholungen bis zur Zeit <paramref name="t"/> (nur <see cref="ControllerEingabe.Wiederholend"/>): je faellige Wiederholung ein
    /// Eintrag, auch mehrere je Bild, damit das Tempo nicht vom Bildtakt abhaengt (wie die Tastenwiederholung des Systems).
    /// </summary>
    public List<string> Takt(double t)
    {
        var faellig = new List<string>();
        foreach (var aufgabe in _gehalten.Keys.ToList())
        {
            if (!ControllerEingabe.Wiederholend.Contains(aufgabe))
            {
                continue;
            }
            var naechste = _naechste[aufgabe];
            while (naechste <= t)
            {
                faellig.Add(aufgabe);
                naechste += ControllerEingabe.WiederholenAlle;
            }
            _naechste[aufgabe] = naechste;
        }
        return faellig;
    }

    /// <summary>Alles los (Fokus weg, Controller abgezogen); gehaltene Knoepfe und Abzuege wirken erst nach neuem Druck wieder.</summary>
    public List<string> AlleLos()
    {
        var war = _gehalten.Keys.ToList();
        foreach (var aufgabe in war)
        {
            _gesperrt.Add(aufgabe);
        }
        _gehalten.Clear();
        _naechste.Clear();
        return war;
    }
}
