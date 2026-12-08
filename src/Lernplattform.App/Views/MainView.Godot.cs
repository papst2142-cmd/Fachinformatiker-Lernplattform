using Lernplattform.Spiel.Godot;

namespace Lernplattform.Views;

/// <summary>
/// Phase 1 Schritt 4 (Plan GP-14, Bauplan GP-16 Punkt 5): der Spiel-Knopf zweigt bei "Godot (Test)" ab. Ist in den Optionen
/// "Godot (Test)" gewaehlt und der Godot-Teil auf diesem System vorhanden (<see cref="GodotStart.Verfuegbar"/>), startet
/// jeder Weg ins Spiel (Leiste, Dashboard, Handy-Uebersicht) eine Runde des Godot-Teils statt der bisherigen Spielseite;
/// die App bleibt auf der Seite, von der aus das Spiel gestartet wurde. Ohne Wahl (Vorgabe "bisher") aendert sich nichts.
/// "Knöpfe anordnen" (Optionen) bleibt in der bisherigen Darstellung: der Godot-Teil hat in Phase 1 keine Knopf-Anordnung.
/// </summary>
public partial class MainView
{
    private int _godotLaeuft;

    /// <summary>Gesetzt, solange ein Weg ausdruecklich die bisherige Spielseite braucht ("Knöpfe anordnen").</summary>
    private bool _spielOhneGodot;

    /// <summary>true = dieser Wechsel zur Spielseite geht an den Godot-Teil.</summary>
    private bool GodotStatt(string id) =>
        id == Seiten.Spiel && AktuelleSeite != Seiten.Spiel && !_spielOhneGodot
        && GodotStart.StattSpielseite(Programm.Zustand.Werte);

    /// <summary>
    /// Eine Runde des Godot-Teils (Uebergabe mit Stufe, Datum, Geraet, Version und den Ringfarben der Farbwelt). Ein zweiter
    /// Druck, waehrend der Godot-Teil laeuft, startet nichts neu. Scheitert der Start (Datei fehlt, System verweigert), oeffnet
    /// die App die bisherige Spielseite, damit der Spiel-Knopf nie tot ist; der Grund steht im Fehlerprotokoll.
    /// </summary>
    private async Task GodotSpielAsync()
    {
        if (Interlocked.Exchange(ref _godotLaeuft, 1) == 1)
        {
            return;
        }
        var fehler = false;
        try
        {
            var version = typeof(MainView).Assembly.GetName().Version?.ToString(3) ?? "";
            var uebergabe = GodotStart.UebergabeFuer(Programm.Zustand.Werte, OperatingSystem.IsAndroid(), version).MitRingFarben();
            await GodotStart.Runde(Core.Daten.Ablage.Datenordner(), uebergabe);
        }
        catch (Exception e)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(e);
            fehler = true;
        }
        finally
        {
            Interlocked.Exchange(ref _godotLaeuft, 0);
        }
        if (fehler)
        {
            await OhneGodotAsync(() => ZeigeAsync(Seiten.Spiel));
        }
    }

    /// <summary>Fuehrt <paramref name="weg"/> mit der bisherigen Spielseite aus, auch wenn "Godot (Test)" gewaehlt ist.</summary>
    private async Task OhneGodotAsync(Func<Task> weg)
    {
        _spielOhneGodot = true;
        try
        {
            await weg();
        }
        finally
        {
            _spielOhneGodot = false;
        }
    }
}
