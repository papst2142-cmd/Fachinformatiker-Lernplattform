namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle G5b (A 1.50.0, Weisung P12-597, Nico 1a): das gebackene Licht der Szene (<see cref="Lichtkarte"/>). Das Spiel nimmt
/// nur das Licht aus der Stadt-Datei (beim Export im Werkzeug gerechnet); eine Datei ohne Licht zeichnet wie bis A 1.49.0.
/// Das Werkzeug rechnet es fuer seine 3D-Ansicht selbst (<see cref="LichtSelbstRechnen"/>, gleiche Rechnung wie beim Export).
/// </summary>
public sealed partial class StadtSzene
{
    private Task<Lichtkarte?>? _licht;
    private readonly object _lichtSperre = new();

    /// <summary>Licht aus der Stadt-Datei (null ohne Abschnitt "licht").</summary>
    public Lichtkarte? GebackenesLicht { get; init; }

    /// <summary>Das Licht der Szene: aus der Datei, oder (Werkzeug) die laufende eigene Rechnung.</summary>
    public Task<Lichtkarte?> LichtRechnen()
    {
        lock (_lichtSperre)
        {
            return _licht ??= Task.FromResult(GebackenesLicht);
        }
    }

    /// <summary>
    /// Werkzeug: das Licht im Hintergrund selbst rechnen (statt aus der Datei); ohne <paramref name="rechnung"/> aus den
    /// Haeusern dieser Szene. Das Werkzeug gibt die Rechnung des Exports mit (Szene ohne Probe-Spielstand), damit die
    /// 3D-Ansicht genau das Licht zeigt, das in die Datei kommt.
    /// </summary>
    public void LichtSelbstRechnen(Func<Lichtkarte?>? rechnung = null)
    {
        lock (_lichtSperre)
        {
            _licht = Task.Run(rechnung ?? (() => Lichtkarte.Rechnen(this)));
        }
    }

    /// <summary>Notschalter und Vergleichsbilder: Umgebung <c>LERNPLATTFORM_LICHT=aus</c> (einmal je Programmlauf gelesen).</summary>
    private static readonly bool LichtAusSchalter = Environment.GetEnvironmentVariable("LERNPLATTFORM_LICHT") == "aus";

    /// <summary>Fuer ein Bild: die fertige Karte, sonst null (die Rechnung laeuft dann im Hintergrund an); aus = null.</summary>
    public Lichtkarte? LichtFuerBild()
    {
        if (Lichtkarte.AusFuerTests || LichtAusSchalter)
        {
            return null;
        }
        var t = LichtRechnen();
        return t.IsCompletedSuccessfully ? t.Result : null;
    }

    /// <summary>
    /// A 1.51.0: Bodenkarte dieser Szene (Laub im Herbst, Tiefe des Wassers), aus dem Bodennetz mit Marken. Dauert je nach Stadt
    /// einige Zehntelsekunden; die Darstellung rechnet sie im Hintergrund und zeichnet bis dahin ohne.
    /// </summary>
    public Bodenkarte? BodenkarteRechnen() => Bodenkarte.Rechnen(this, NetzBauen(false, Instanzplan.Leer), Jahreszeit == Jahreszeit.Herbst);
}
