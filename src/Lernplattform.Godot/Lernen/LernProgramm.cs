using Godot;
using Lernplattform.GodotEngine;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen;

/// <summary>
/// U1 Schritt 3 (EE-W31): der Godot-Teil ist das Programm. Er oeffnet den Lernstand und die Einstellungen schreibend ueber denselben
/// Zustand wie die App (<see cref="Zustand"/>, aus <c>Lernplattform.App/Programm</c> mitgebaut): Datenordner aus
/// <c>Ablage.Datenordner()</c>, Lernstand ueber <c>Lernstand</c>/<c>LernstandSchreiber</c>, Einstellungen nur ueber
/// <c>Einstellungen.Aendern</c>. Nur die Mess-Probe aus der alten App (Uebergabe-Ordner) und die Probe mit <c>--lernstand</c>
/// lesen weiter eine Kopie (<see cref="LernDaten.Laden"/>).
/// </summary>
internal static class LernProgramm
{
    /// <summary>true, sobald <see cref="Zustand.Starten"/> lief (einmal je Programmlauf).</summary>
    public static bool Schreibend { get; private set; }

    public static void Starten()
    {
        if (Schreibend)
        {
            return;
        }
        Schreibend = true;
        Zustand.Fehlermeldung = text => Core.Diagnose.Fehlerprotokoll.Schreiben(text);
        Zustand.Starten();
        // wie App.axaml.cs: Leistungsmessung nach dem gespeicherten Schalter (aus = keine Datei)
        Diagnosedienst.Starten(Zustand.Werte);
        if (!OperatingSystem.IsAndroid())
        {
            // U6 (EE-W34): Update am PC ueber Velopack im Godot-Programm (vorher Lernplattform.Desktop/Program.cs)
            Lernplattform.Desktop.Updater.Verbinden();
        }
        else
        {
            HandyVerbinden();
        }
        // wie Programmende.VorDemAbgleich der App: offene Eingaben speichern, dann BeimBeenden (einmal, auf jedem Weg zum Ende)
        GodotEnde.VorDemEnde += Beenden;
        // U5 (GU 69): Entfernen eines Pakets gesperrt, solange die Figur in seiner Stadt ist (wie SpielStart.EntfernenSperre der App)
        PaketDienst.SpielSperre = SpielTeil.Sperre;
        // U4 (EE-W33): Abgleich wie AbgleichDienst der App; Ergebnis auf den Faden der Oberflaeche, in jeder Probe (Schalter nach "--")
        // ohne Netz wie der Start ohne Bedienung der App
        AbgleichDienst.Faden = aktion => Callable.From(aktion).CallDeferred();
        AbgleichDienst.AusFuerProben = ProbeArgumente.Lesen().Length > 0;
        GD.Print("LERNPROGRAMM schreibend datenordner=" + Core.Daten.Ablage.Datenordner() + " sicht=" + Zustand.Sicht);
        // Probe der CI (werkzeuge/godot/sicherung_probe.sh): dieselbe Sicherung wie die App (Zustand.SicherungsProbe), danach Ende
        if (System.Environment.GetEnvironmentVariable("LERNPLATTFORM_SICHERUNG_PROBE") is { Length: > 0 } probe)
        {
            Zustand.SicherungsProbe(probe);
            GD.Print("LERNPROGRAMM sicherungsprobe geschrieben " + probe);
            ProbeFertig = true;
        }
    }

    /// <summary>true nach der Sicherungs-Probe: der Aufrufer beendet das Programm (GodotEnde).</summary>
    public static bool ProbeFertig { get; private set; }

    private static bool _beendet;

    private static void Beenden()
    {
        if (_beendet)
        {
            return;
        }
        _beendet = true;
        try
        {
            // U5 (GU 69): wie Programmende.VorDemAbgleich der App erst Halt und Spielschritte, dann geht der Schreiber zu
            SpielTeil.VorDemEnde();
            // wie Programmende.VorDemAbgleich der App: erst die Messung schreiben, dann den Lernstand schliessen
            Diagnosedienst.Beenden();
            Zustand.Beenden();
            Diagnosedienst.NachDemAbgleich();
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
    }

    private static readonly Lazy<System.Net.Http.HttpClient> HandyNetz = new(() => new System.Net.Http.HttpClient());

    /// <summary>
    /// U6 (EE-W33 Frage 1 = a): Update am Handy in der einen Godot-APK wie <c>MainActivity.UpdateEinrichten</c> der App: Geraet ueber
    /// das Plugin <c>LernUpdate</c>, Quelle <see cref="Core.Update.HandyQuelle"/> mit GitHub und dem Fingerabdruck des Release-Schluessels.
    /// Ohne Plugin (Spender-APK, Emulator-Probe ohne Plugin) bleibt alles leer wie in der Probe-APK der App.
    /// </summary>
    private static void HandyVerbinden()
    {
        Action<int, string?> rueckmeldung = UpdateDienst.HandyRueckmeldung;
#if UPDATEPROBE
        rueckmeldung = (status, meldung) =>
        {
            UpdateProbe.Status(status, meldung);
            UpdateDienst.HandyRueckmeldung(status, meldung);
        };
#endif
        if (HandyGeraet.Holen(rueckmeldung, e => Core.Diagnose.Fehlerprotokoll.Schreiben(e)) is not { } handy)
        {
            GD.Print("LERNPROGRAMM handy-update=aus (kein Plugin " + HandyGeraet.PluginName + ")");
            return;
        }
        var url = Core.Update.GithubSuche.NeuesteUrl;
        var fingerabdruck = Core.Update.HandyPruefung.Fingerabdruck;
#if UPDATEPROBE
        (url, fingerabdruck) = UpdateProbe.Ziel();
#endif
        Lernplattform.Aktualisierung.Aktualisierung.Handy = handy;
        Lernplattform.Aktualisierung.Aktualisierung.Quelle = () => new Core.Update.HandyQuelle(HandyNetz.Value, handy,
            Lernplattform.Aktualisierung.Aktualisierung.Anzeige, url, fingerabdruck);
#if UPDATEPROBE
        UpdateProbe.Starten(handy);
#endif
        GD.Print("LERNPROGRAMM handy-update=an paket=" + handy.EigenesPaket + " code=" + handy.EigenerVersionscode);
    }
}
