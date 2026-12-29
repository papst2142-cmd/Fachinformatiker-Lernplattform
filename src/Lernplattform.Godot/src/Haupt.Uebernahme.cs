using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// GP-51 Punkt 2 (Chat: "nie ein leeres Startbild"): beim Neustart fuer die Grafikweg-Messung zeigte das neue Fenster
/// rund 2 s nur das feste Startbild von Godot (Symbol ohne Ring und Zahl), bis der neue Prozess geladen war. Am PC (Windows,
/// Linux) startet der alte Prozess den neuen darum selbst; das alte Fenster bleibt mit Ring und Zahl oben (immer im Vordergrund),
/// das neue entsteht an derselben Stelle darunter. Hat der neue einige Bilder seines Startbilds mit Ring und Zahl gezeichnet,
/// legt er <see cref="UebernommenDatei"/> an; erst dann beendet sich der alte und gibt den Blick auf das neue frei. Klappt das
/// nicht (Prozess startet nicht, keine Meldung nach <see cref="UebernahmeHoechstensMs"/>), gilt der bisherige Weg.
/// Android und kopflos: bisheriger Neustart ueber Godot (Android startet die Activity neu, dort zeigt das Startbild der App).
/// </summary>
public partial class Haupt
{
    public const string UebernahmeSchalter = "--uebernahme";
    public const string UebernommenDatei = "uebernommen.txt";
    public const double UebernahmeHoechstensMs = 15_000;

    /// <summary>Bilder mit fertigem Startbild, bevor der neue Prozess sichtbar wird (Godot zeichnet das erste Bild verzoegert).</summary>
    private const int UebernahmeBilder = 3;

    private double _uebergibtAb = -1;
    private int _uebernahmeBild = -1;

    private static bool UebernahmeMoeglich() =>
        OS.GetName() is "Windows" or "Linux" or "FreeBSD" && DisplayServer.GetName() != "headless";

    /// <summary>
    /// Alter Prozess: neuen Prozess ausserhalb des Bildschirms starten und stehen bleiben, bis er uebernimmt. false = nicht
    /// moeglich, dann den bisherigen Neustart nehmen.
    /// </summary>
    private bool UebergebenStarten(string ordner)
    {
        if (!UebernahmeMoeglich())
        {
            return false;
        }
        try
        {
            File.Delete(Path.Combine(ordner, UebernommenDatei));   // Meldung einer frueheren Uebernahme nie mitzaehlen
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
        // selbst noch nicht sichtbar geworden (Neustart gleich beim Start): der Prozess davor bleibt oben und wartet weiter auf
        // die Meldung; dieser startet nur den naechsten und endet sofort
        var durchreichen = _uebernahmeBild >= 0;
        if (!durchreichen)
        {
            // dieses Fenster bleibt oben, das neue entsteht an derselben Stelle darunter und wird beim Ende dieses Prozesses sichtbar
            DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.AlwaysOnTop, true);
        }
        var motor = OS.GetCmdlineArgs();
        var benutzer = OS.GetCmdlineUserArgs().Where(a => a != UebernahmeSchalter).Append(UebernahmeSchalter);
        var pid = OS.CreateProcess(OS.GetExecutablePath(), [.. motor, "--", .. benutzer]);
        if (pid <= 0)
        {
            GD.PrintErr("UEBERNAHME neuer Prozess startet nicht, bisheriger Neustart");
            return false;
        }
        if (durchreichen)
        {
            GD.Print("UEBERNAHME neuer Prozess " + pid + " gestartet, dieser endet sofort (Fenster davor bleibt oben)");
            GodotEnde.Beenden(GetTree());
            return true;
        }
        GD.Print("UEBERNAHME neuer Prozess " + pid + " gestartet, warte");
        _uebergibtAb = _tafelUhr.Elapsed.TotalMilliseconds;
        return true;
    }

    /// <summary>Alter Prozess, je Bild: true, solange er auf die Uebernahme wartet (dann nichts anderes tun).</summary>
    private bool UebergabeSchritt()
    {
        if (_uebergibtAb < 0)
        {
            return false;
        }
        var fertig = AustauschOrdner() is { } o && File.Exists(Path.Combine(o, UebernommenDatei));
        var zuLange = _tafelUhr.Elapsed.TotalMilliseconds - _uebergibtAb > UebernahmeHoechstensMs;
        if (fertig || zuLange)
        {
            GD.Print("UEBERNAHME " + (fertig ? "fertig" : "ohne Meldung nach 15 s") + ", alter Prozess endet");
            _uebergibtAb = double.MaxValue;
            GodotEnde.Beenden(GetTree());
        }
        return true;
    }

    /// <summary>Neuer Prozess: nach den ersten fertigen Startbild-Bildern die Uebernahme melden.</summary>
    private bool UebernahmeStart()
    {
        if (!Arg(UebernahmeSchalter) || !UebernahmeMoeglich())
        {
            return false;
        }
        _uebernahmeBild = 0;
        return true;
    }

    /// <summary>Neuer Prozess, je Bild nach dem Startbild: nach einigen fertigen Bildern melden.</summary>
    private void UebernahmeSchritt()
    {
        if (_uebernahmeBild < 0 || (_startbild is null && _d is null))
        {
            return;
        }
        if (++_uebernahmeBild < UebernahmeBilder)
        {
            return;
        }
        _uebernahmeBild = -1;
        if (AustauschOrdner() is { } o)
        {
            Austausch.Schreiben(Path.Combine(o, UebernommenDatei), "1");
        }
        GD.Print("UEBERNAHME bereit, alter Prozess darf enden");
    }
}
