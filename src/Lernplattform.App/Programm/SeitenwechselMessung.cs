using System.Diagnostics;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Lernplattform.Core.Diagnose;

namespace Lernplattform.Programm;

/// <summary>
/// Sammelliste 545 (Weisung L-45): misst jeden Seitenwechsel bis zum ersten Bild der neuen Seite mit seinen Teilen im
/// Oberflaechen-Faden (Seite bauen, alte Seite aus- und neue einhaengen, Aufrufe der Seite, Layout, Bild) und den
/// Speicherbereinigungen, und schreibt sie nach <see cref="SeitenwechselZeiten.DateiName"/> im Datenordner ("Problem melden"
/// zeigt die Datei). Waehrend eines Wechsels zaehlen die Bilder nicht als Scrollen (<see cref="Laeuft"/>), damit Nicos
/// Wechseltest das erste Bild nach dem Wechsel getrennt vom Scrollen zeigt. Nur Messung: aendert keinen Seitenwechsel.
/// </summary>
internal static class SeitenwechselMessung
{
    private sealed class Laufend
    {
        public long Ab;
        public string Von = "", Nach = "", Alt = "";
        public bool Erstes;
        public int Gc0, Gc1, Gc2;
        public long Bytes;
        public TimeSpan Pause;
        public double Bauen, Ersetzen, Aufrufe, Zeige;
        public double? Layout;
        public Layoutable? Ziel;
        // Weisung L-65 (L-30): erster Bildtakt, letztes Layout davor und neu eingehaengte Seite (nur Messung)
        public double? Takt, LayoutLetztes;
        public Avalonia.Visual? Seite;
    }

    private static readonly SeitenwechselZeiten Zeiten = new();
    private static readonly long Start = Stopwatch.GetTimestamp();
    private static Laufend? _laufend;
    private static bool _schreibenGeplant;

    /// <summary>Ein Wechsel ist noch nicht beim ersten Bild angekommen (die Scroll-Messung zaehlt diese Bilder nicht).</summary>
    internal static bool Laeuft => _laufend is not null;

    /// <summary>Zeilen je Zielseite fuer den Start-Test.</summary>
    internal static IReadOnlyList<string> JeSeite() => Zeiten.JeSeite();

    /// <summary>Text der Datei (fuer Tests und den Start-Test).</summary>
    internal static string Text() => Zeiten.Text();

    private static double Ms(long ab) => Stopwatch.GetElapsedTime(ab).TotalMilliseconds;

    /// <summary>Vor dem Zeigen (Oberflaechen-Faden): Zaehler merken. Ein noch laufender Wechsel faellt weg.</summary>
    internal static void Beginn(string von, string nach, bool erstes, string alteSeite)
    {
        Abmelden();
        Vorbauen.Unruhe();   // Weisung L-49: in dieser Zeit nicht vorbauen
        _laufend = new Laufend
        {
            Ab = Stopwatch.GetTimestamp(), Von = von, Nach = nach, Erstes = erstes, Alt = alteSeite,
            Gc0 = GC.CollectionCount(0), Gc1 = GC.CollectionCount(1), Gc2 = GC.CollectionCount(2),
            Bytes = GC.GetAllocatedBytesForCurrentThread(),
            Pause = GC.GetTotalPauseDuration(),   // Weisung L-60: Zeit, in der die Speicherbereinigung alle Faeden anhielt
        };
    }

    /// <summary>
    /// Nach dem Zeigen: Teilschritte aus <c>MainView.Zeige</c> (ms ab dessen Beginn) uebernehmen, dann auf Layout und
    /// erstes Bild warten.
    /// </summary>
    internal static void Gezeigt(TopLevel? top, Layoutable ansicht, IReadOnlyList<(string Name, double Ms)> schritte,
        Avalonia.Visual? seite = null)
    {
        if (_laufend is not { } w)
        {
            return;
        }
        var jetzt = Ms(w.Ab);
        // die Schritte zaehlen ab dem Beginn von Zeige; der Versatz zum Beginn des Wechsels ist der Rest bis jetzt
        var versatz = schritte.Count > 0 ? Math.Max(0, jetzt - schritte[^1].Ms) : 0;
        double Punkt(string name) => schritte.LastOrDefault(s => s.Name == name) is { Name: not null } s ? s.Ms + versatz : jetzt;
        w.Bauen = Punkt("Seite gebaut");
        w.Ersetzen = Math.Max(w.Bauen, Punkt("Seite eingesetzt"));
        w.Aufrufe = Math.Max(w.Ersetzen, Punkt("Seitenaufrufe fertig"));
        w.Zeige = Math.Max(w.Aufrufe, jetzt);
        if (top is null)
        {
            Ende(w, jetzt);
            return;
        }
        w.Ziel = ansicht;
        w.Seite = seite;
        ansicht.LayoutUpdated += BeiLayout;
        top.RequestAnimationFrame(_ =>
        {
            if (ReferenceEquals(_laufend, w))
            {
                w.Takt = Ms(w.Ab);
            }
            top.RequestAnimationFrame(_ =>
            {
                if (ReferenceEquals(_laufend, w))
                {
                    Ende(w, Ms(w.Ab));
                }
            });
        });
    }

    private static void BeiLayout(object? sender, EventArgs e)
    {
        // Weisung L-65: bis zum Bild angemeldet bleiben; das erste Layout bleibt "Layout", jedes nach dem ersten Bildtakt
        // zaehlt als "Layout im Takt"
        if (_laufend is not { } w)
        {
            Abmelden();
            return;
        }
        var jetzt = Ms(w.Ab);
        w.Layout ??= jetzt;
        if (w.Takt is not null)
        {
            w.LayoutLetztes = jetzt;
        }
    }

    private static void Abmelden()
    {
        if (_laufend?.Ziel is { } ziel)
        {
            ziel.LayoutUpdated -= BeiLayout;
            _laufend.Ziel = null;
        }
    }

    private static void Ende(Laufend w, double bild)
    {
        if (w.Ziel is { } ziel)
        {
            ziel.LayoutUpdated -= BeiLayout;
            w.Ziel = null;
        }
        _laufend = null;
        // Weisung L-65: wurde die Seite neu ins Fenster gehaengt (Ersetzen mindestens 20 ms), ihre Elemente zaehlen (nach dem Bild)
        var elemente = !w.Erstes && w.Seite is { } seite && w.Ersetzen - w.Bauen >= 20
            ? Views.SichtbarerBaum.Nachfahren(seite).Count()
            : -1;
        w.Seite = null;
        Zeiten.Neu(new SeitenwechselZeiten.Wechsel(Stopwatch.GetElapsedTime(Start).TotalSeconds, w.Von, w.Nach, w.Erstes,
            w.Bauen, w.Ersetzen, w.Aufrufe, w.Zeige, w.Layout, bild,
            GC.CollectionCount(0) - w.Gc0, GC.CollectionCount(1) - w.Gc1, GC.CollectionCount(2) - w.Gc2,
            GC.GetAllocatedBytesForCurrentThread() - w.Bytes, w.Alt, (GC.GetTotalPauseDuration() - w.Pause).TotalMilliseconds)
        {
            Takt = w.Takt, LayoutLetztes = w.LayoutLetztes, Elemente = elemente,
        });
        if (Zeiten.Kopf.Length == 0)
        {
            Zeiten.Kopf = string.Create(CultureInfo.InvariantCulture, $"{Environment.ProcessorCount} Kerne");
        }
        SchreibenPlanen();
    }

    /// <summary>Datei in einer Sekunde schreiben (hoechstens einmal je Sekunde; der Start-Test wechselt tausendfach). Weisung
    /// L-49: auch nach einer Notiz des Vorbauens, damit sie ohne Seitenwechsel in der Datei steht.</summary>
    internal static void SchreibenPlanen()
    {
        if (_schreibenGeplant)
        {
            return;
        }
        _schreibenGeplant = true;
        DispatcherTimer.RunOnce(Schreiben, TimeSpan.FromSeconds(1));
    }

    private static void Schreiben()
    {
        _schreibenGeplant = false;
        var text = Zeiten.Text();
        // Weisung L-46 Frage 2a: Vorbauen im Leerlauf (hoechstens zwei kurze Zeilen)
        foreach (var z in Vorbauen.Notizen)
        {
            text += z + "\n";
        }
        string pfad;
        try
        {
            pfad = Path.Combine(Core.Daten.Ablage.Datenordner(), SeitenwechselZeiten.DateiName);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return;
        }
        _ = Task.Run(() =>
        {
            try
            {
                File.WriteAllText(pfad, text);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // nur Messung: ohne Datei geht es weiter
            }
        });
    }
}
