using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Eine Engine U5 A1 (Weisung GU-45cg, Zuteilung EE-18, Plan GU-109): die Stadt laeuft in der einen App im selben Prozess wie
/// der Lernteil. Der Lern-Start oeffnet sie mit <see cref="Beginnen"/> (Uebergabe im Speicher statt <c>uebergabe.json</c>),
/// die Stadt gibt beim "Zurueck" ihre <see cref="Rueckgabe"/> mit <see cref="Beenden"/> an den Lern-Start zurueck (statt
/// <c>rueckgabe.json</c> und Programmende). Ohne Godot, damit die Regeln in den Tests stehen.
/// <para>Der Datei-Austausch der alten App (<see cref="Austausch"/>) bleibt unveraendert, bis U6 sie abloest (EE-W23).</para>
/// </summary>
public static class StadtImProzess
{
    private static Action<Rueckgabe?>? _zurueck;

    /// <summary>true, solange eine Stadt im selben Prozess offen ist (zwischen <see cref="Beginnen"/> und <see cref="Beenden"/>).</summary>
    public static bool Aktiv { get; private set; }

    /// <summary>Austausch-Ordner der Stadt (<c>&lt;Daten&gt;/godot</c>, wie aus der App: grafikweg.json, Berichte); null = keine Stadt.</summary>
    public static string? Ordner { get; private set; }

    /// <summary>Uebergabe dieser Runde (im Speicher); null = keine Stadt.</summary>
    public static Uebergabe? Uebergabe { get; private set; }

    /// <summary>Wie oft in diesem Prozess eine Stadt begonnen wurde (Probe: zwei Wechsel, ein Prozess).</summary>
    public static int Runden { get; private set; }

    /// <summary>
    /// U5 A3: Platz der Figur, als die Stadt in den Lernteil ging („Lernen“, Quest „an den PC“, Suchtreffer); die naechste Stadt
    /// stellt die Figur dorthin zurueck und leert ihn. null = kein Platz gemerkt (Start, „Zurueck“).
    /// </summary>
    public static Lernplattform.Core.Spiel.Probe.StadtSpiel.FigurPlatz? Platz { get; set; }

    /// <summary>
    /// Uebergabe wie die App sie fuer eine Runde baut (<c>GodotStart.UebergabeFuer</c> und <c>MitRingFarben</c>): Stufe und bei
    /// „Eigene“ die Werte aus <paramref name="werte"/> (einstellungen.json), Datum aus <see cref="Festzeit"/>, Geraet, Version,
    /// Ringfarben der Farbwelt. Fehlt die Datei (<paramref name="werte"/> null), gelten die Vorgaben wie in der App ohne Datei.
    /// </summary>
    public static Uebergabe UebergabeFuer(JsonObject? werte, bool handy, string appVersion, IReadOnlyDictionary<string, string> farben)
    {
        var w = werte ?? [];
        var stufe = Grafikstufen.Lesen(w) switch
        {
            Grafikstufe.Niedrig => "niedrig",
            Grafikstufe.Hoch => "hoch",
            _ => "mittel",
        };
        return new Uebergabe(stufe, Festzeit.Datum().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), handy ? "Handy" : "PC", appVersion)
        {
            Werte = Grafikstufen.Lesen(w) == Grafikstufe.Eigene ? Grafikstufen.EigeneLesen(w) : null,
            RingA = Uebergabe.Farbe(farben.GetValueOrDefault("accent", "")),
            RingB = Uebergabe.Farbe(farben.GetValueOrDefault("accent2", "")),
            RingGrund = Uebergabe.Farbe(farben.GetValueOrDefault("ring_bg", "")),
        };
    }

    /// <summary>Beginnt eine Runde der Stadt im selben Prozess. Eine zweite, waehrend eine laeuft, beginnt nichts (false).</summary>
    public static bool Beginnen(string datenordner, Uebergabe uebergabe, Action<Rueckgabe?> zurueck)
    {
        if (Aktiv)
        {
            return false;
        }
        Ordner = Austausch.Ordner(datenordner);
        Directory.CreateDirectory(Ordner);
        Uebergabe = uebergabe;
        _zurueck = zurueck;
        Aktiv = true;
        Runden++;
        return true;
    }

    /// <summary>
    /// Ende der Runde: gibt die Rueckgabe an den Lern-Start (genau einmal je Runde). false = keine Stadt im selben Prozess offen
    /// (dann endet die Stadt wie bisher ueber Datei-Austausch bzw. Programmende).
    /// </summary>
    public static bool Beenden(Rueckgabe? rueckgabe)
    {
        if (!Aktiv)
        {
            return false;
        }
        var zurueck = _zurueck;
        _zurueck = null;
        Aktiv = false;
        Ordner = null;
        Uebergabe = null;
        zurueck?.Invoke(rueckgabe);
        return true;
    }
}
