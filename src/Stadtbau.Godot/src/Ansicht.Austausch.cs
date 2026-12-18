using System.Globalization;
using Godot;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.83.1 (Weisung P12-1008, Werkzeug in Godot auf Android): auf dem Tablet laeuft das Godot-Werkzeug als Activity im Prozess
/// ":ansicht" der Werkzeug-APK. Die App wartet dort nicht auf ein Prozessende, sondern auf <see cref="GodotAnsicht.EndeDatei"/> im
/// Ordner nach <see cref="GodotAnsicht.AustauschSchalter"/>: die Zurueck-Taste des Tablets und das Schliessen des Fensters schreiben
/// sie, dann endet das Godot-Werkzeug (wie das Godot-Spiel, <c>Haupt.Austausch.cs</c>). Ohne den Schalter (PC) aendert sich nichts.
/// Nur Emulator-Probe: <c>--ende-nach &lt;s&gt;</c> beendet s Sekunden nach dem Aufbau der Stadt wie die Zurueck-Taste.
/// </summary>
public partial class Ansicht
{
    private bool _endeGeschrieben;
    private double _endeNachMs = -2;

    /// <summary>Austausch-Ordner aus der Befehlszeile oder null (PC).</summary>
    private static string? AustauschOrdner() => Wert(GodotAnsicht.AustauschSchalter);

    /// <summary>ende.txt schreiben (einmal je Start); die Projektdatei hat "Projekt speichern" vorher selbst geschrieben.</summary>
    private void AustauschEnde(string grund)
    {
        if (_endeGeschrieben || AustauschOrdner() is not { } ordner)
        {
            return;
        }
        _endeGeschrieben = true;
        try
        {
            GodotAnsicht.EndeSchreiben(ordner, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            GD.Print("STADTBAU_GODOT ende grund=" + grund);
        }
        catch (Exception f) when (f is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr("STADTBAU_GODOT ende_fehler " + f.Message);
        }
    }

    /// <summary>Emulator-Probe: <c>--ende-nach &lt;s&gt;</c> ab dem Aufbau der Stadt (nur mit Austausch-Ordner).</summary>
    private void EndeNachPruefen()
    {
        var jetzt = Time.GetTicksMsec();
        if (_endeNachMs == -2)
        {
            _endeNachMs = Wert("--ende-nach") is { } s && AustauschOrdner() is not null
                ? jetzt + (double.Parse(s, CultureInfo.InvariantCulture) * 1000)
                : -1;
            if (_endeNachMs > 0)
            {
                GD.Print("STADTBAU_GODOT stadt_steht ms=" + jetzt.ToString(CultureInfo.InvariantCulture));
            }
        }
        if (_endeNachMs > 0 && jetzt >= _endeNachMs)
        {
            _endeNachMs = -1;
            AustauschEnde("ende_nach");
            GetTree().Quit();
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMGoBackRequest)
        {
            AustauschEnde("zurueck");
            GetTree().Quit();
        }
        else if (what == NotificationWMCloseRequest)
        {
            AustauschEnde("fenster");
        }
    }
}
