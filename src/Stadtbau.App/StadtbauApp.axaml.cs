using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Threading;
using Lernplattform.Core.Design;
using Lernplattform.Design;
using Stadtbau.Core;
using Stadtbau.Oberflaeche;

namespace Stadtbau;

/// <summary>
/// Phase 13 Welle 2: Anwendung des Stadtbau-Werkzeugs (PC-Fenster 1440 × 810 oder Tablet-Ansicht). Farben, Schrift und
/// Screenreader-Bausteine wie in der Lernplattform; Fehler gehen nach fehler.log im Ordner des Werkzeugs.
/// </summary>
public partial class StadtbauApp : Application
{
    /// <summary>Ordner des Werkzeugs (Projekte, Sicherungen, Exporte); Vorgabe aus <see cref="Werkzeugordner.Standard"/>.</summary>
    public static Werkzeugordner Ordner { get; set; } = Werkzeugordner.Standard();

    /// <summary>
    /// Patch S 0.5.1 (Weisung P12-35): Ende der App unter Android (setzt MainActivity: Aufgabe schliessen, dann Prozessende,
    /// wie "Programm beenden" der Lernplattform).
    /// </summary>
    public static Action? GeraetBeenden { get; set; }

    /// <summary>Wird nach dem Aufbau gerufen (Start-Test).</summary>
    public static Action<Hauptansicht, Window?>? NachStart { get; set; }

    /// <summary>Patch S 0.5.1: gemerktes Vollbild beim Start anwenden (der Start-Test ruft es fuer den Neustart).</summary>
    public static void VollbildBeimStart() => WerkzeugVollbild.Setzen(WerkzeugEinstellungen.Vollbild(Ordner));

    public override void Initialize()
    {
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            Ordner.Fehler(e.Exception.ToString());
            e.Handled = true;
        };
        // Welle Fehlerpruefung Teil 2 (Sammelliste 430): Fehler beim Bau einer Kachel nach fehler.log des Werkzeugs
        Lernplattform.Core.Spiel.Probe.Nachlader.Fehlerziel = text => Ordner.Fehler(text);
        // A 1.54.0 (Weisung P12-693 Abschnitt 3): fertige Hausnetze mit gleichen Eingaben nicht noch einmal rechnen
        Lernplattform.Core.Spiel.Probe.HausVorrat.An = true;
        // Weisung H-01: fertige Hausnetze von Stadt 1 aus der Vorrat-Datei (eingebettet, gelesen beim ersten Hausbau)
        Lernplattform.Core.Spiel.Probe.HausVorrat.DateiQuelle = () => Lernplattform.Spiel.SpielStart.Lesen(Lernplattform.Core.Stadtbau.AktiveFassung.Ordner + Lernplattform.Core.Spiel.Probe.HausVorratDatei.Datei);
        // Welle Grafik G4b (Weisung P12-636 3a): Zeichenweg wie in der Lernplattform (Automatik ueber die Vulkan-Probe des
        // Werkzeugs, Absturz-Merker im Datenordner des Werkzeugs; ohne Optionen = Automatisch)
        Lernplattform.Spiel.Vulkan.ZeichenwegJetzt.Ordner = Ordner.Wurzel;
        Lernplattform.Spiel.Vulkan.ZeichenwegJetzt.Version = Werkzeug.Anzeige;
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_MESSUNG_AUTO") != "1" && !Avalonia.Controls.Design.IsDesignMode)
        {
            Lernplattform.Spiel.VulkanMessung.ImHintergrund(Ordner.Wurzel, Werkzeug.Anzeige);
        }
        AvaloniaXamlLoader.Load(this);
        Lernplattform.Views.Vorlesen.Einrichten();
        Lernplattform.Views.Fokusrahmen.Einrichten(this);
        FarbenAnwenden.Anwenden(Farbwelt.Berechne(Farbwelt.Hell, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund));
        Schrift.Anwenden(1.0);
    }

    /// <summary>Weisung P12-51: Fenster- und Taskleisten-Symbol des Werkzeugs (eigenes Bild, nicht das der Lernplattform).</summary>
    internal static WindowIcon Symbol()
    {
        using var strom = AssetLoader.Open(new Uri("avares://Stadtbau.App/Assets/icon.ico"));
        return new WindowIcon(strom);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // A 1.52.0 (Weisung P12-688): die Pruefung draussen uebernimmt unveraenderte Haeuser aus dem letzten Lauf
        Lernplattform.Core.Stadtbau.StadtbauPruefung.PruefVorratAn();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var ansicht = new Hauptansicht(Ordner);
            var fenster = new Window
            {
                Title = Werkzeug.Kennzeile,
                Width = 1440,
                Height = 810,
                MinWidth = 900,
                MinHeight = 600,
                Content = ansicht,
                Icon = Symbol(),
            };
            desktop.MainWindow = fenster;
            // Patch S 0.5.1: Knopf "Werkzeug beenden" und Fensterkreuz laufen ueber dieselbe Pruefung (Rueckfrage nur bei
            // einer nicht gespeicherten Aenderung); beim Herunterfahren des Systems oder der App wird nicht gefragt
            var frei = false;
            fenster.Closing += async (_, e) =>
            {
                if (frei || e.CloseReason is WindowCloseReason.ApplicationShutdown or WindowCloseReason.OSShutdown)
                {
                    return;
                }
                e.Cancel = true;
                if (await ansicht.BeendenPruefenAsync())
                {
                    frei = true;
                    fenster.Close();
                }
            };
            ansicht.Schliessen = fenster.Close;
            // Patch S 0.5.1 (Weisung P12-37 Punkt 2): Vollbild vor dem ersten Zeigen, wenn es beim letzten Mal an war
            // S 0.25.1 (Sammelliste 252): vorher auf den gewaehlten Bildschirm (beim Start: Fenster noch nicht gezeigt)
            WerkzeugVollbild.Bildschirme = () => Lernplattform.Spiel.VollbildZiel.Liste(fenster);
            WerkzeugVollbild.Fenster = an =>
            {
                if (an)
                {
                    VollbildBildschirmWahl.Setzen(fenster, Ordner, beimStart: !fenster.IsVisible);
                }
                fenster.WindowState = an ? WindowState.FullScreen : WindowState.Normal;
            };
            VollbildBeimStart();
            NachStart?.Invoke(ansicht, fenster);
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime aktivitaet)
        {
            aktivitaet.MainViewFactory = () =>
            {
                var ansicht = new Hauptansicht(Ordner);
                ansicht.Schliessen = () => _ = ansicht.BeendenAsync(GeraetBeenden);
                VollbildBeimStart();
                NachStart?.Invoke(ansicht, null);
                return ansicht;
            };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime einzeln)
        {
            var ansicht = new Hauptansicht(Ordner);
            einzeln.MainView = ansicht;
            NachStart?.Invoke(ansicht, null);
        }
        base.OnFrameworkInitializationCompleted();
    }
}
