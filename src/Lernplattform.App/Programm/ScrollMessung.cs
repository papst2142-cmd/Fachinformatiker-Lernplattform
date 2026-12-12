using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Rendering.Composition;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Lernplattform.Core.Diagnose;

namespace Lernplattform.Programm;

/// <summary>
/// A 1.53.1 (Weisung P12-696, Nico 07.12.2026: Scrollen im Lernteil hakt auf dem Lenovo TB311FU): misst beim Scrollen die
/// Abstaende der gezeichneten Bilder (ueber <c>RequestAnimationFrame</c>, also so wie der Bildschirm sie bekommt), dazu
/// Speicherbereinigungen und angelegten Speicher je Bild, und schreibt sie nach <see cref="ScrollBildZeiten.DateiName"/> im
/// Datenordner ("Problem melden" zeigt die Datei). Gemessen wird nur waehrend des Scrollens und <see cref="NachlaufSekunden"/>
/// danach; ohne Scrollen kostet es nichts. Nur Messung: es aendert kein Bild und kein Verhalten.
/// A 1.58.4 (Weisung P12-863 Punkt 3, P12-865: Lenovo "hakt richtig", Log im Mittel 16,4 ms): gemessen wird schon ab dem
/// Beruehren in einem scrollbaren Bereich und solange der Finger unten ist (vorher erst ab dem ersten Scroll-Ereignis, das erste
/// Bild hatte keinen Abstand: ein belegter Faden beim Aufsetzen blieb unsichtbar); dazu die Wartezeit jeder Eingabe vom
/// Zeitstempel des Systems bis zur Verarbeitung (<see cref="Core.Diagnose.EingabeRuhe.Wartezeit"/>). Finger unten/oben meldet sie
/// dem Vorbauen (<see cref="Vorbauen.Gedrueckt"/>): ein liegender Finger ist keine Ruhe.
/// </summary>
internal static class ScrollMessung
{
    /// <summary>So lange nach dem letzten Scroll-Ereignis werden noch Bilder gemessen (Ausrollen).</summary>
    public const double NachlaufSekunden = 0.4;

    private static readonly ScrollBildZeiten Zeiten = new();
    private static long _start;
    private static long _letztesScrollen;
    private static long _letztesBild;
    private static bool _laeuft;
    private static string _ort = "";
    private static int _gc0, _gc1, _gc2;
    private static long _bytes;
    private static long _geschrieben = -1;
    private static bool _an;
    private static bool _schreibenGeplant;
    private static double? _layoutMs;
    private static TopLevel? _oben;

    /// <summary>A 1.58.4: so lange nach der letzten Zeiger-Eingabe misst ein liegender Finger noch Bilder (dann ruht er wirklich).</summary>
    public const double FingerSekunden = 5;

    private static long _letzterZeiger;

    /// <summary>Einmal beim Programmstart (Oberflaechen-Faden).</summary>
    public static void Einschalten()
    {
        if (_an)
        {
            return;
        }
        _an = true;
        _start = Stopwatch.GetTimestamp();
        ScrollViewer.ScrollChangedEvent.AddClassHandler<ScrollViewer>((sv, _) => Gescrollt(sv), handledEventsToo: true);
        // A 1.58.4: Zeiger an der Wurzel (Tunnel, auch behandelte), bevor eine Ansicht sie verbraucht
        const Avalonia.Interactivity.RoutingStrategies Tunnel = Avalonia.Interactivity.RoutingStrategies.Tunnel;
        InputElement.PointerPressedEvent.AddClassHandler<TopLevel>((_, e) => Zeiger(e, gedrueckt: true), Tunnel, handledEventsToo: true);
        InputElement.PointerMovedEvent.AddClassHandler<TopLevel>((_, e) => Zeiger(e, gedrueckt: false), Tunnel, handledEventsToo: true);
        InputElement.PointerReleasedEvent.AddClassHandler<TopLevel>((_, e) => Vorbauen.Losgelassen(e.Pointer.Id), Tunnel, handledEventsToo: true);
        // Abbruch durch das System (Touch abgebrochen): Pointer ohne neues Ziel = nicht mehr unten
        InputElement.PointerCaptureLostEvent.AddClassHandler<InputElement>((_, e) =>
        {
            if (e.Pointer.Captured is null)
            {
                Vorbauen.Losgelassen(e.Pointer.Id);
            }
        }, handledEventsToo: true);
    }

    /// <summary>
    /// A 1.58.4: Beruehren (oder Bewegen mit Finger/Taste unten). Misst die Wartezeit der Eingabe und startet die Bild-Messung,
    /// wenn unter dem Zeiger ein sichtbarer scrollbarer Bereich liegt (auch bevor er scrollt).
    /// </summary>
    private static void Zeiger(PointerEventArgs e, bool gedrueckt)
    {
        if (gedrueckt)
        {
            Vorbauen.Gedrueckt(e.Pointer.Id);
        }
        else if (!Vorbauen.ZeigerUnten || e.Pointer.Type == PointerType.Mouse && !e.GetCurrentPoint(null).Properties.IsLeftButtonPressed)
        {
            return;   // Maus ohne Taste: kein Ziehen, keine Wartezeit, die jemand spuert
        }
        if (Vorbauen.ImStueck || (e.Source as Visual)?.FindAncestorOfType<ScrollViewer>(includeSelf: true) is not { IsEffectivelyVisible: true } sv)
        {
            return;
        }
        var ort = Ort(sv);
        var warte = Core.Diagnose.EingabeRuhe.Wartezeit(e.Timestamp, Environment.TickCount64, OperatingSystem.IsAndroid(), OperatingSystem.IsWindows());
        var teile = warte is { } w && w > Core.Diagnose.ScrollBildZeiten.EingabeLangsamAbMs ? OberflaechenArbeit.ArbeitInWartezeit(w) : "";
        Zeiten.Eingabe(Stopwatch.GetElapsedTime(_start).TotalSeconds, warte, ort, teile);
        _letzterZeiger = Stopwatch.GetTimestamp();
        _ort = ort;
        Beginnen(sv);
    }

    private static void Gescrollt(ScrollViewer sv)
    {
        if (Vorbauen.ImStueck || !sv.IsEffectivelyVisible)
        {
            return;   // Weisung L-49: Vorvermessen einer unsichtbaren Seite ist kein Scrollen (auch nicht sein Nachlauf im Layout)
        }
        _letztesScrollen = Stopwatch.GetTimestamp();
        Vorbauen.Unruhe();   // Weisung L-49: in dieser Zeit nicht vorbauen
        _ort = Ort(sv);
        Beginnen(sv);
    }

    /// <summary>Startet die Bild-Messung, falls sie nicht schon laeuft.</summary>
    private static void Beginnen(ScrollViewer sv)
    {
        if (_laeuft || TopLevel.GetTopLevel(sv) is not { } oben)
        {
            return;
        }
        if (Zeiten.Kopf.Length == 0)
        {
            Zeiten.Kopf = string.Create(CultureInfo.InvariantCulture, $"Skalierung {oben.RenderScaling:0.##}, {Environment.ProcessorCount} Kerne");
            Zeiten.Takt = TaktText(oben);
        }
        _laeuft = true;
        _letztesBild = 0;
        _layoutMs = null;
        Zaehlen();
        OberflaechenArbeit.Abholen(false);
        // Weisung L-49: Layout im Bild = Zeit vom Bild-Rueckruf bis zum Ende des Layouts (Avalonia: erst Rueckrufe, dann Layout)
        _oben = oben;
        oben.LayoutUpdated += BeiLayout;
        oben.RequestAnimationFrame(_ => Bild(oben));
    }

    private static void Bild(TopLevel oben)
    {
        var jetzt = Stopwatch.GetTimestamp();
        // Sammelliste 545: Bilder eines Seitenwechsels zaehlen nicht als Scrollen (eigene Zeilen in seitenwechsel.log)
        double? abstand = _letztesBild == 0 || SeitenwechselMessung.Laeuft ? null : Stopwatch.GetElapsedTime(_letztesBild, jetzt).TotalMilliseconds;
        _letztesBild = jetzt;
        var (g0, g1, g2, b) = Zaehlen();
        // Weisung L-49: beim langsamen Bild steht dabei, was seit dem Bild davor im Oberflaechen-Faden lief
        var langsam = abstand > ScrollBildZeiten.LangsamAbMs;
        var arbeit = OberflaechenArbeit.Abholen(langsam);
        var teile = !langsam ? "" : string.Join("; ", new[]
        {
            _layoutMs is { } l ? "Layout " + l.ToString("F0", CultureInfo.InvariantCulture) + " ms" : "", arbeit,
        }.Where(t => t.Length > 0));
        _layoutMs = null;
        Zeiten.Bild(Stopwatch.GetElapsedTime(_start, jetzt).TotalSeconds, abstand, _ort, g0, g1, g2, b, teile);
        // A 1.58.4: weiter messen, solange gescrollt wird (plus Nachlauf) oder der Finger unten ist (bis er FingerSekunden ruht)
        if (Stopwatch.GetElapsedTime(_letztesScrollen, jetzt).TotalSeconds < NachlaufSekunden
            || Stopwatch.GetElapsedTime(_letzterZeiger, jetzt).TotalSeconds < NachlaufSekunden
            || Vorbauen.ZeigerUnten && Stopwatch.GetElapsedTime(_letzterZeiger, jetzt).TotalSeconds < FingerSekunden)
        {
            oben.RequestAnimationFrame(_ => Bild(oben));
            return;
        }
        _laeuft = false;
        oben.LayoutUpdated -= BeiLayout;
        _oben = null;
        Schreiben();
    }

    private static void BeiLayout(object? sender, EventArgs e)
    {
        if (_letztesBild != 0)
        {
            _layoutMs = Stopwatch.GetElapsedTime(_letztesBild).TotalMilliseconds;
        }
    }

    /// <summary>
    /// Weisung L-49: eine benannte Arbeit im Oberflaechen-Faden (von <see cref="OberflaechenArbeit"/>); ab
    /// <see cref="ScrollBildZeiten.ArbeitAbMs"/> steht sie in der Datei, auch ohne Scrollen (hoechstens einmal je Sekunde
    /// geschrieben).
    /// </summary>
    internal static void Arbeit(string name, double ms)
    {
        if (!_an || !Zeiten.Arbeit(Stopwatch.GetElapsedTime(_start).TotalSeconds, name, ms) || _schreibenGeplant)
        {
            return;
        }
        _schreibenGeplant = true;
        DispatcherTimer.RunOnce(() =>
        {
            _schreibenGeplant = false;
            if (!_laeuft)
            {
                Schreiben();
            }
        }, TimeSpan.FromSeconds(1));
    }

    /// <summary>Text der Datei (fuer den Start-Test).</summary>
    internal static string Text() => Zeiten.Text();

    /// <summary>
    /// Weisung L-49 (PC-Scrollen 31 ms): Taktgeber der Bildschleife (Typname aus Avalonia, per Reflexion, weil Avalonia ihn
    /// nicht zeigt) und unter Windows die Bildraten aller Bildschirme und der Takt der Windows-Uhr.
    /// </summary>
    internal static string TaktText(TopLevel oben)
    {
        var teile = new List<string> { "Taktgeber " + Taktgeber(oben) };
        var hwnd = oben.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        foreach (var t in new[] { Hardware.WindowsBildschirmeText(hwnd), Hardware.WindowsUhrText(Hardware.WindowsUhr()) })
        {
            if (t.Length > 0)
            {
                teile.Add(t);
            }
        }
        return string.Join(" · ", teile);
    }

    private static string Taktgeber(TopLevel oben)
    {
        try
        {
            var compositor = ElementComposition.GetElementVisual(oben)?.Compositor;
            const System.Reflection.BindingFlags Alle = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            var schleife = compositor?.GetType().GetProperty("Loop", Alle)?.GetValue(compositor);
            var takt = schleife?.GetType().GetProperty("Timer", Alle)?.GetValue(schleife);
            return takt?.GetType().Name ?? schleife?.GetType().Name ?? "unbekannt";
        }
        catch (Exception e) when (e is System.Reflection.TargetInvocationException or InvalidOperationException or MemberAccessException)
        {
            return "unbekannt";
        }
    }

    /// <summary>Speicherbereinigungen je Stufe und angelegte Bytes (Oberflaechen-Faden) seit dem letzten Aufruf.</summary>
    private static (int, int, int, long) Zaehlen()
    {
        int n0 = GC.CollectionCount(0), n1 = GC.CollectionCount(1), n2 = GC.CollectionCount(2);
        var b = GC.GetAllocatedBytesForCurrentThread();
        var d = (n0 - _gc0, n1 - _gc1, n2 - _gc2, b - _bytes);
        (_gc0, _gc1, _gc2, _bytes) = (n0, n1, n2, b);
        return d;
    }

    /// <summary>Ort = Art der Ansicht, in der gescrollt wird (erstes UserControl ueber der Leiste, sonst das Fenster).</summary>
    private static string Ort(ScrollViewer sv)
    {
        foreach (var v in sv.GetVisualAncestors())
        {
            if (v is UserControl or Window)
            {
                return v.GetType().Name;
            }
        }
        return sv.Name is { Length: > 0 } n ? n : nameof(ScrollViewer);
    }

    private static void Schreiben()
    {
        if (Zeiten.Stand == _geschrieben)
        {
            return;
        }
        _geschrieben = Zeiten.Stand;
        var text = Zeiten.Text();
        string pfad;
        try
        {
            pfad = Path.Combine(Core.Daten.Ablage.Datenordner(), ScrollBildZeiten.DateiName);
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
