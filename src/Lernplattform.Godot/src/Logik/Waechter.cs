namespace Lernplattform.GodotTeil;

/// <summary>
/// Weisung GP-36 Punkt 4 (E2): Waechter der Grafikweg-Messung auf der Seite der App. Der Godot-Teil schreibt waehrend einer
/// Messung (Stand mit <see cref="GrafikwegStand.MessBeginn"/>) etwa einmal je Sekunde einen Zaehler nach
/// <see cref="Austausch.LebtDatei"/>. Kommt waehrend einer Messung <see cref="Grenze"/> lang kein Fortschritt (der Zaehler
/// aendert sich nicht und die Messung ist nicht fertig), haengt der Weg (Lauf 48108455469: Vulkan im SwiftShader des
/// Emulators zeichnet nach dem Start kein Bild mehr). Dann beendet die App den Godot-Teil, schreibt den Grund nach
/// <see cref="Austausch.WaechterDatei"/> und startet ihn noch einmal; der Godot-Teil findet die offene Messung, traegt den Weg
/// mit diesem Grund als "nicht verfuegbar" ein und spielt mit OpenGL weiter (<see cref="GrafikwegPlan.Planen"/>). So haengt
/// derselbe Weg nie zweimal. Reine Logik ohne Uhr und ohne Dateien (Tests in Lernplattform.Tests).
/// </summary>
public sealed class Waechter
{
    /// <summary>So lange ohne Fortschritt waehrend einer Messung = Haenger (GP-36 Punkt 4, nicht lockern).</summary>
    public static readonly TimeSpan Grenze = TimeSpan.FromSeconds(20);

    private long _letzterZaehler = long.MinValue;
    private TimeSpan _seit;
    private string _messung = "";

    /// <summary>Weg der Messung, die zuletzt haengen blieb ("" = keiner).</summary>
    public string HaengenderWeg { get; private set; } = "";

    /// <summary>
    /// Ein Blick des Waechters (App): <paramref name="grafikweg"/> = Inhalt von grafikweg.json, <paramref name="lebt"/> = Inhalt von
    /// lebt.txt (null ohne Datei), <paramref name="jetzt"/> = fortlaufende Uhr der App. true = Haenger: Godot-Teil beenden.
    /// Die Uhr beginnt neu, sobald eine Messung beginnt (auch fuer den naechsten Weg) und bei jeder Aenderung des Zaehlers.
    /// </summary>
    public bool Pruefen(string? grafikweg, string? lebt, TimeSpan jetzt)
    {
        var zaehler = lebt is null ? -1 : long.TryParse(lebt.Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var z) ? z : -2;
        return Pruefen(GrafikwegStand.Lesen(grafikweg), zaehler, jetzt);
    }

    /// <summary>Derselbe Blick ohne Dateien (Faden im Godot-Teil): Stand im Speicher und Zaehler; legt keinen Speicher an
    /// (laeuft waehrend der Messung, eine Speicherbereinigung verfaelschte sie).</summary>
    public bool Pruefen(GrafikwegStand? stand, long zaehler, TimeSpan jetzt)
    {
        if (stand is not { MessBeginn: true, Laeuft.Length: > 0 })
        {
            _messung = "";
            _letzterZaehler = zaehler;
            _seit = jetzt;
            return false;
        }
        if (stand.Laeuft != _messung || zaehler != _letzterZaehler)
        {
            _messung = stand.Laeuft;
            _letzterZaehler = zaehler;
            _seit = jetzt;
            return false;
        }
        if (jetzt - _seit < Grenze)
        {
            return false;
        }
        HaengenderWeg = stand.Laeuft;
        return true;
    }

    /// <summary>Text fuer waechter.txt und den Bericht.</summary>
    public static string Grund(string weg) =>
        $"Haenger: {GrafikwegStand.Name(weg)} kam waehrend der Messung {Grenze.TotalSeconds:0} s lang nicht weiter (Waechter der App)";
}
