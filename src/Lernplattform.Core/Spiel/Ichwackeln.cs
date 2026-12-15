using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;

namespace Lernplattform.Core.Spiel;

/// <summary>
/// A 1.64.0 (Weisung P12-913 Punkt 1, Wunsch Nico: „In der Ich-Sicht wackelt die Kamera mit dem Laufen, das möchte ich in den
/// Einstellungen ausschalten können“): Schalter „Kamera wackelt in der Ich-Sicht beim Laufen“ in der Karte „Steuerung“ (PC und
/// Handy gleich). Vorgabe an (wie A 1.63.0). Aus: das Auge der Ich-Sicht bleibt beim Gehen, Joggen und Rennen ruhig auf der Hoehe
/// der Ruhehaltung (Blickrichtung folgt weiter der Steuerung, die Figur dreht weiter als Ganzes). Gespeichert wird nur „aus“
/// (Vorgabe = kein Eintrag, alte einstellungen.json ohne den Wert = an) ueber <see cref="Einstellungen.Aendern"/>; ein kaputter
/// Wert gilt als Vorgabe (an).
/// </summary>
public static class Ichwackeln
{
    /// <summary>Schluessel in einstellungen.json: nur ein echtes <c>true</c> = ruhig (Wackeln aus).</summary>
    public const string Schluessel = "ich_kamera_ruhig";

    private static readonly AsyncLocal<bool?> TestWert = new();

    private static bool _ruhig;

    /// <summary>Wackeln aus: Kamera der Ich-Sicht ruhig (setzt die Oberflaeche beim Start und nach jeder Aenderung).</summary>
    public static bool Ruhig
    {
        get => TestWert.Value ?? _ruhig;
        set => _ruhig = value;
    }

    /// <summary>Nur fuer Tests (Sammelliste 307: AsyncLocal, wirkt nur im eigenen Ablauf, nie prozessweit).</summary>
    internal static IDisposable FuerTests(bool ruhig)
    {
        var vorher = TestWert.Value;
        TestWert.Value = ruhig;
        return new Zurueck(() => TestWert.Value = vorher);
    }

    /// <summary>Schalter an = Kamera wackelt (Vorgabe); aus einstellungen.json.</summary>
    public static bool WackeltAn(JsonObject werte) =>
        !(werte[Schluessel] is JsonValue v && v.TryGetValue<bool>(out var ruhig) && ruhig);

    /// <summary>In einer Aenderung setzen (an = Vorgabe: Eintrag entfernen).</summary>
    public static void Wert(JsonObject werte, bool wackeltAn)
    {
        if (wackeltAn)
        {
            werte.Remove(Schluessel);
        }
        else
        {
            werte[Schluessel] = true;
        }
    }

    /// <summary>Wert aus einstellungen.json uebernehmen (Programmstart, Start des Godot-Spiels).</summary>
    public static void Uebernehmen(JsonObject werte) => Ruhig = !WackeltAn(werte);

    private sealed class Zurueck(Action aktion) : IDisposable
    {
        public void Dispose() => aktion();
    }
}
