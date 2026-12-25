using System.Globalization;
using Godot;
using Stadtbau.Core;
using Lernplattform.GodotEngine;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.84.0 (Weisung P12-1008, Werkzeug in Godot auf Android): auf dem Tablet laeuft das Godot-Werkzeug als Activity im Prozess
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
        if (FingerprobeAn && _projekt is { } p)
        {
            // Emulator-Probe B2: Baeume im offenen Projekt beim Ende (danach liest ein neuer Prozess die Datei, --baeume-zaehlen)
            FingerMelden("nachher " + Baeume(p));
        }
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
        if (_endeNachMs == -2 && Wert("--ende-nach") is not null && AustauschOrdner() is not null)
        {
            GD.Print("STADTBAU_GODOT stadt_steht ms=" + jetzt.ToString(CultureInfo.InvariantCulture));
            _endeNachMs = -3;
        }
        if (_endeNachMs == -3 && !RechenprobeFertig())
        {
            return;
        }
        if (_endeNachMs is -2 or -3)
        {
            _endeNachMs = Wert("--ende-nach") is { } s && AustauschOrdner() is not null
                ? jetzt + (double.Parse(s, CultureInfo.InvariantCulture) * 1000)
                : -1;
        }
        if (_endeNachMs > 0 && jetzt >= _endeNachMs)
        {
            _endeNachMs = -1;
            AustauschEnde("ende_nach");
            GodotEnde.Beenden(GetTree());
        }
    }

    /// <summary>
    /// Das Fenster schliessen. Jede Aenderung ist schon gespeichert (<see cref="Projekt.Ungespeichert"/> nur, wenn das scheiterte,
    /// z. B. Platte voll); dann fragt es wie „Werkzeug beenden“, statt die Aenderung still zu verlieren.
    /// </summary>
    private void FensterBeenden(string grund)
    {
        if (_projekt is { Ungespeichert: true } p)
        {
            var frage = new ConfirmationDialog { Title = Texte.BeendenTitel, DialogText = Texte.BeendenFrage, OkButtonText = Texte.SpeichernUndBeenden, CancelButtonText = Texte.Abbrechen };
            frage.AddButton(Texte.OhneSpeichernBeenden, true, "ohne");
            frage.CustomAction += _ => Ende(grund);
            frage.Confirmed += () =>
            {
                try
                {
                    p.Speichern(vonHand: true);
                    Ende(grund);
                }
                catch (Exception f) when (f is IOException or UnauthorizedAccessException)
                {
                    _ordner.Fehler("Speichern beim Beenden: " + f.Message);
                    Melden(Texte.BeendenSpeichernFehler + f.Message);
                }
            };
            Zeigen(frage);
            return;
        }
        Ende(grund);
    }

    private void Ende(string grund)
    {
        AustauschEnde(grund);
        GodotEnde.Beenden(GetTree());
    }

    /// <summary>„Zurück“ am Tablet verlaesst erst den Innenraum oder den Editor (wahr), dann das Fenster.</summary>
    internal bool InnenOderEntwurfVerlassen()
    {
        if (InnenOffen)
        {
            InnenSchliessen();
            return true;
        }
        if (EntwurfOffen)
        {
            EntwurfZurueckFragen();
            return true;
        }
        return false;
    }

    public override void _Notification(int what)
    {
        // als Teil des Werkzeugs entscheidet dessen Fenster
        if (_teil is not null)
        {
            return;
        }
        if (what == NotificationWMGoBackRequest)
        {
            if (!InnenOderEntwurfVerlassen())
            {
                FensterBeenden("zurueck");
            }
        }
        else if (what == NotificationWMCloseRequest)
        {
            FensterBeenden("fenster");
        }
    }
}
