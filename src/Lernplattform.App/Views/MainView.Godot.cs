using Avalonia;
using Avalonia.Controls;
using Lernplattform.GodotTeil;
using Lernplattform.Spiel.Godot;

namespace Lernplattform.Views;

/// <summary>
/// Phase 1 Schritt 4 (Plan GP-14, Bauplan GP-16 Punkt 5): der Spiel-Knopf zweigt bei "Godot (Test)" ab. Ist in den Optionen
/// "Godot (Test)" gewaehlt und der Godot-Teil auf diesem System vorhanden (<see cref="GodotStart.Verfuegbar"/>), startet
/// jeder Weg ins Spiel (Leiste, Dashboard, Handy-Uebersicht) eine Runde des Godot-Teils statt der bisherigen Spielseite;
/// die App bleibt auf der Seite, von der aus das Spiel gestartet wurde. Ohne Wahl (Vorgabe "bisher") aendert sich nichts.
/// "Knöpfe anordnen" (Optionen) oeffnet seit Luecke L4 Teil 2 (Umstieg Godot) bei "Godot (Test)" den Bearbeiten-Modus im Godot-Teil.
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
    /// Druck, waehrend der Godot-Teil laeuft, startet nichts neu. Scheitert der Start (Datei fehlt, System verweigert) oder laeuft
    /// der Godot-Teil nicht an (keine 3D-Grafik), sagt es ein Hinweis (A 1.67.0, Weisung GU-45b Punkt 2 = a; frueher oeffnete die
    /// App die alte Spielseite); App und Lernteil laufen weiter, der Grund steht im Fehlerprotokoll.
    /// </summary>
    private async Task GodotSpielAsync(bool anordnen = false)
    {
        if (Interlocked.Exchange(ref _godotLaeuft, 1) == 1)
        {
            return;
        }
        var fehler = false;
        try
        {
            var version = typeof(MainView).Assembly.GetName().Version?.ToString(3) ?? "";
            var fahrplanZeile = "";
            Rueckgabe? rueckgabe;
            bool gestartet;
            while (true)
            {
                var uebergabe = GodotStart.UebergabeFuer(Programm.Zustand.Werte, OperatingSystem.IsAndroid(), version).MitRingFarben();
                uebergabe = MitFenster(uebergabe).MitSpielPaketen().MitFahrplan(fahrplanZeile) with { Anordnen = anordnen };
                SpeicherFreigeben();
                (rueckgabe, gestartet) = await GodotStart.RundeImHintergrund(Core.Daten.Ablage.Datenordner(), uebergabe);
                NachDerRunde(Lernplattform.Spiel.SpielStart.Aktiv);
                // A 1.67.0 (GU-45b Punkt 1 = a): Knopf des Fahrplans (Paket laden oder suchen) fuehrt die App aus, dann geht das Spiel
                // gleich weiter (nur auf Knopfdruck des Spielers, nie von allein)
                if (!gestartet || rueckgabe?.FahrplanKnopf is not { } knopf)
                {
                    break;
                }
                fahrplanZeile = await Lernplattform.Spiel.SpielZug.GodotKnopfAsync(knopf) ?? "";
            }
            if (!gestartet)
            {
                // A 1.67.0 (GU-45b Punkt 2 = a): kein Bild moeglich (keine 3D-Grafik); Hinweis, App und Lernteil laufen weiter
                Core.Diagnose.Fehlerprotokoll.Schreiben("Godot-Teil lief nicht an (nach dem Start nichts geschrieben, kein Ende)");
                fehler = true;
            }
            // A 1.67.0 (GU-45b Punkt 4 = a): Belastung des letzten Aufenthalts in der Stadt aus dem Godot-Spiel (Karte „Grafik“)
            if (rueckgabe?.Belastung is { } belastung)
            {
                Core.Spiel.Probe.Belastung.Merken(belastung);
            }
            // Umstieg Godot (GU-02, L9): den Umbau-Hinweis, den das Spiel gezeigt hat, merkt die App wie bisher (nur ueber Einstellungen.Aendern)
            if (rueckgabe?.UmbauGesehen is { } umbau)
            {
                Programm.Zustand.Aendere(w => Core.Spiel.Wohnung.UmbauGesehen(w, umbau));
            }
            // Luecke L4 Teil 2: Ergebnis von „Knöpfe anordnen“ wie die alte Spielseite nur ueber Einstellungen.Aendern merken
            if (rueckgabe?.Knoepfe is { } knoepfe)
            {
                await KnoepfeMerkenAsync(knoepfe);
            }
            // Phase 2 (Wunsch P2-C, Meldung GP-50): Weg aus der Tafel des Godot-Teils in den Lernteil, wie SpielWege der App
            if (rueckgabe?.LernWeg is { } weg)
            {
                await (weg.Treffer is { } treffer ? TrefferOeffnenAsync(treffer, "", ausSpiel: true) : SpielKartenAsync(weg.Fachbereich, weg.Thema));
            }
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
            await Dialog.Zeigen(Core.Texte.SpielProbeTexte.Braucht3DTitel, Core.Texte.SpielProbeTexte.Braucht3D, Dialog.Ok);
        }
    }

    /// <summary>
    /// Luecke L4 Teil 2: das Ergebnis des Bearbeiten-Modus im Godot-Teil speichern (<see cref="AnordnenSitzung.Anwenden"/>) und
    /// sofort gelten lassen. Ein ungueltiger Eintrag steht im Fehlerprotokoll; scheitert das Speichern, sagt es ein Fenster
    /// (nichts geht still verloren, wie die alte Spielseite, die dann offen blieb).
    /// </summary>
    private static async Task KnoepfeMerkenAsync(System.Text.Json.Nodes.JsonObject knoepfe)
    {
        var gueltig = true;
        var ok = Programm.Zustand.Aendere(w => gueltig = AnordnenSitzung.Anwenden(w, knoepfe));
        if (!gueltig)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(new InvalidDataException("Knoepfe anordnen: ungueltiger Eintrag in der Rueckgabe " + knoepfe.ToJsonString()));
        }
        if (ok)
        {
            Core.Spiel.KnopfAnordnung.Uebernehmen(Programm.Zustand.Werte);
        }
        else
        {
            await Dialog.Zeigen(Core.Texte.SpielProbeTexte.KnoepfeAnordnen, Core.Texte.ProjektTexte.SpeichernFehlgeschlagen, Dialog.Ok);
        }
    }

    /// <summary>
    /// GP-50 Fund 5: solange der Godot-Teil laeuft, haelt die App nichts Grosses fest. Eine schon gebaute bisherige Spielseite
    /// (Stadt, Netze, Texturen; die Grafik gibt sie schon beim Verlassen frei) wird verworfen und baut sich bei Bedarf neu;
    /// danach raeumt die Speicherbereinigung einmal ganz auf und verdichtet den Bereich grosser Felder, damit das System
    /// den Speicher zurueckbekommt. Die gezeigte Seite bleibt.
    /// </summary>
    private void SpeicherFreigeben()
    {
        if (AktuelleSeite != Seiten.Spiel)
        {
            _seiten.Remove(Seiten.Spiel);
        }
        GodotStart.SpeicherFreigeben();
    }

    /// <summary>
    /// GP-50 Fund 1: Vollbild und Lage wie die App. Vollbild an = Bildschirm, auf dem die App steht; sonst das App-Fenster.
    /// Koordinaten bezogen auf die linke obere Ecke aller Bildschirme (wie Godot zaehlt). Ohne Fenster (Android) bleibt alles.
    /// </summary>
    private Uebergabe MitFenster(Uebergabe u)
    {
        if (TopLevel.GetTopLevel(this) is not Window fenster || fenster.Screens.All.Count == 0)
        {
            return u;
        }
        var alle = fenster.Screens.All.Select(b => b.Bounds).ToList();
        var ursprung = new PixelPoint(alle.Min(b => b.X), alle.Min(b => b.Y));
        var vollbild = fenster.WindowState == WindowState.FullScreen;
        var rechteck = vollbild && fenster.Screens.ScreenFromWindow(fenster) is { } schirm
            ? schirm.Bounds
            : new PixelRect(fenster.Position, PixelSize.FromSize(fenster.ClientSize, fenster.RenderScaling));
        return u with
        {
            Vollbild = vollbild,
            Fenster = new FensterLage(rechteck.X - ursprung.X, rechteck.Y - ursprung.Y, rechteck.Width, rechteck.Height),
        };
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

    /// <summary>
    /// Phase 2 Welle 1 (GP-44 A3): nach einer Runde den Spielstand der App neu aus lernplattform.db lesen (der Godot-Teil hat
    /// darin weitergespielt); ohne geladene Sitzung nichts. Ein Fehler steht im Fehlerprotokoll, die App laeuft weiter.
    /// </summary>
    private static void NachDerRunde(Lernplattform.Spiel.SpielSitzung? sitzung)
    {
        if (sitzung is null)
        {
            return;
        }
        try
        {
            sitzung.Verwaltung.Neuladen();
            sitzung.Abgleichen();
        }
        catch (Exception e) when (e is Core.Spiel.SpielBelegtAusnahme or Core.Spiel.SpielFehler or IOException or UnauthorizedAccessException or InvalidDataException
            or Microsoft.Data.Sqlite.SqliteException)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben("Spiel nach dem Godot-Teil neu lesen: " + e.GetType().Name + " " + e.Message);
        }
    }
}
