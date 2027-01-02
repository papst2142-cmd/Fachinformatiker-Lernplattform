using System.Globalization;
using Godot;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotLernen;

/// <summary>
/// A 1.69.1 (Fehler-Patch, Meldung EE-39a F4 und F6, Weisung EE-W62g 2/EE-W62i): Messwerte der ganzen App aus Godot.
/// <list type="bullet">
/// <item>Messdateien des Lernteils: <see cref="ScrollBildZeiten.DateiName"/> (Bildzeiten beim Scrollen) und
/// <see cref="SeitenwechselZeiten.DateiName"/> (jeder Seitenwechsel bis zum ersten Bild) schrieb bis A 1.69.0 nur die alte App
/// (<c>ScrollMessung.cs</c>, <c>Vorbauen.cs</c>); "Bericht senden" zeigte darum alte Werte. Jetzt schreibt sie das Godot-Programm
/// mit denselben Rechnungen der Core (kein zweiter Nachbau), Kopfzeile "Godot-Programm".</item>
/// <item>Messanzeige: mit der Option "Leistungsanzeige" steht in Lernteil und Arkade oben rechts dieselbe Zeile wie im Spiel
/// (<see cref="Leistungsanzeige.Zeile"/>: Bilder/s, Dreiecke, Aufrufe), alle Werte aus Godots <c>RenderingServer</c>
/// (<c>TotalPrimitivesInFrame</c>, <c>TotalDrawCallsInFrame</c>) und dazu die Bildzeit der CPU. In der Stadt zeigt die Kopfzeile
/// der Stadt dieselben Werte (bis A 1.69.0 dort Dreiecke fest 0, <c>Haupt.SpielHud.cs</c>).</item>
/// </list>
/// Nur Messung: nichts davon aendert ein Bild, geschrieben wird hoechstens alle <see cref="SchreibenSekunden"/> s in einem eigenen
/// Faden. Gegenprobe <c>--lernmessung-aus</c> (Stand bis A 1.69.0: keine Datei aus Godot) muss die Probe als rot erkennen.
/// </summary>
internal static class LernMessung
{
    public const string Gegenprobe = "--lernmessung-aus";

    /// <summary>So oft hoechstens werden die Messdateien geschrieben.</summary>
    public const double SchreibenSekunden = 5;

    /// <summary>Ein Bild gilt als "beim Scrollen", wenn so kurz davor gewischt, gezogen oder am Rad gedreht wurde.</summary>
    public const double ScrollNachSekunden = 0.3;

    private static readonly ScrollBildZeiten Scroll = new();
    private static readonly SeitenwechselZeiten Wechsel = new();
    private static readonly System.Diagnostics.Stopwatch Uhr = System.Diagnostics.Stopwatch.StartNew();
    private static double _letzteEingabe = double.NegativeInfinity, _letztesBild = -1, _geschriebenUm;
    private static long _scrollGeschrieben = -1, _wechselGeschrieben = -1;
    private static int _gc0, _gc1, _gc2;
    private static long _bytes;
    private static bool? _aus;
    private static Label? _anzeige;
    private static double _anzeigeTakt = -1, _optionTakt = -1;
    private static bool _optionAn;

    private static bool Aus => _aus ??= ProbeArgumente.Lesen().Contains(Gegenprobe) || OS.GetCmdlineArgs().Contains(Gegenprobe);

    /// <summary>Jede Eingabe der Lernplattform (aus <c>LernStart._Input</c>): Wischen, Ziehen, Rad und Gesten zaehlen als Scrollen.</summary>
    public static void Eingabe(InputEvent e)
    {
        if (e is InputEventScreenDrag or InputEventPanGesture
            || (e is InputEventMouseButton { Pressed: true } m && m.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown or MouseButton.WheelLeft or MouseButton.WheelRight)
            || (e is InputEventMouseMotion mm && (mm.ButtonMask & MouseButtonMask.Left) != 0))
        {
            _letzteEingabe = Uhr.Elapsed.TotalSeconds;
        }
    }

    /// <summary>Je Bild der Lernplattform (aus <c>LernStart._Process</c>); <paramref name="wurzel"/> = der Lern-Start.</summary>
    public static void Bild(Control wurzel, string ort)
    {
        var jetzt = Uhr.Elapsed.TotalSeconds;
        AnzeigeTakt(wurzel, jetzt);
        if (Aus)
        {
            return;
        }
        var (g0, g1, g2, b) = (GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2), GC.GetAllocatedBytesForCurrentThread());
        double? abstand = _letztesBild >= 0 && jetzt - _letzteEingabe <= ScrollNachSekunden ? (jetzt - _letztesBild) * 1000 : null;
        if (Scroll.Kopf.Length == 0)
        {
            Scroll.Kopf = Kopf();
        }
        Scroll.Bild(jetzt, abstand, ort, g0 - _gc0, g1 - _gc1, g2 - _gc2, _letztesBild >= 0 ? b - _bytes : 0);
        (_gc0, _gc1, _gc2, _bytes, _letztesBild) = (g0, g1, g2, b, jetzt);
        if (jetzt - _geschriebenUm >= SchreibenSekunden)
        {
            _geschriebenUm = jetzt;
            Schreiben();
        }
    }

    /// <summary>
    /// Ein Seitenwechsel des Lernteils (aus <c>Seiten.Zeige</c>): <paramref name="zeigeMs"/> = Seite gebaut und eingesetzt,
    /// <paramref name="bildMs"/> = erstes gezeichnetes Bild danach (Godot <c>FramePostDraw</c>).
    /// </summary>
    public static void Seite(string von, string nach, bool erstes, double bauenMs, double zeigeMs, double bildMs, int aufrufe)
    {
        if (Aus)
        {
            return;
        }
        if (Wechsel.Kopf.Length == 0)
        {
            Wechsel.Kopf = Kopf();
        }
        Wechsel.Neu(new SeitenwechselZeiten.Wechsel(Uhr.Elapsed.TotalSeconds, von, nach, erstes, bauenMs, zeigeMs, aufrufe, zeigeMs, null, bildMs,
            GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2), GC.GetAllocatedBytesForCurrentThread()));
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"LERNMESSUNG seite {von}>{nach} erstes={(erstes ? "ja" : "nein")} zeige={zeigeMs:0.0} bild={bildMs:0.0} aufrufe={aufrufe}"));
        Schreiben();
    }

    private static string Kopf()
    {
        var f = DisplayServer.ScreenGetSize();
        return string.Create(CultureInfo.InvariantCulture,
            $"Godot-Programm {Update()}, {OS.GetName()}, Bildschirm {f.X}x{f.Y} {DisplayServer.ScreenGetRefreshRate():0} Hz, {System.Environment.ProcessorCount} Kerne, Grafik {RenderingServer.GetVideoAdapterName()}");
    }

    private static string Update() => Lernplattform.Aktualisierung.Aktualisierung.Anzeige;

    /// <summary>Beide Dateien schreiben, wenn sich etwas bewegt hat (eigener Faden, wie die alte App).</summary>
    private static void Schreiben()
    {
        var scroll = Scroll.Gesamt != _scrollGeschrieben ? Scroll.Text() : null;
        var wechsel = Wechsel.Gesamt != _wechselGeschrieben ? Wechsel.Text() : null;
        if (scroll is null && wechsel is null)
        {
            return;
        }
        (_scrollGeschrieben, _wechselGeschrieben) = (Scroll.Gesamt, Wechsel.Gesamt);
        string ordner;
        try
        {
            ordner = Core.Daten.Ablage.Datenordner();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return;
        }
        _ = Task.Run(() =>
        {
            try
            {
                if (scroll is not null)
                {
                    File.WriteAllText(Path.Combine(ordner, ScrollBildZeiten.DateiName), scroll);
                }
                if (wechsel is not null)
                {
                    File.WriteAllText(Path.Combine(ordner, SeitenwechselZeiten.DateiName), wechsel);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // nur Messung: ohne Datei geht es weiter
            }
        });
    }

    /// <summary>Messanzeige oben rechts (nur mit der Option "Leistungsanzeige"), zweimal je Sekunde neu.</summary>
    private static void AnzeigeTakt(Control wurzel, double jetzt)
    {
        if (jetzt - _optionTakt >= 2 || _optionTakt < 0)
        {
            _optionTakt = jetzt;
            try
            {
                _optionAn = LernEinstellungen.Lesen(Core.Daten.Ablage.Datenordner()) is { } w && Leistungsanzeige.Lesen(w);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                _optionAn = false;
            }
        }
        if (!_optionAn)
        {
            if (_anzeige is not null && GodotObject.IsInstanceValid(_anzeige))
            {
                _anzeige.Visible = false;
            }
            return;
        }
        if (_anzeige is null || !GodotObject.IsInstanceValid(_anzeige))
        {
            _anzeige = new Label { MouseFilter = Control.MouseFilterEnum.Ignore, ZIndex = 100, HorizontalAlignment = HorizontalAlignment.Right };
            _anzeige.SetAnchorsPreset(Control.LayoutPreset.TopRight);
            _anzeige.GrowHorizontal = Control.GrowDirection.Begin;
            _anzeige.AddThemeFontSizeOverride("font_size", 12);
            _anzeige.AddThemeColorOverride("font_color", new Color(0.6f, 0.62f, 0.68f));
            _anzeige.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.8f));
            _anzeige.AddThemeConstantOverride("outline_size", 3);
            wurzel.AddChild(_anzeige);
        }
        _anzeige.Visible = true;
        wurzel.MoveChild(_anzeige, -1);
        if (jetzt - _anzeigeTakt < 0.5 && _anzeigeTakt >= 0)
        {
            return;
        }
        _anzeigeTakt = jetzt;
        _anzeige.Text = Zeile(wurzel);
    }

    /// <summary>Die Zeile der Messanzeige mit den Werten, die Godot fuer das letzte Bild meldet.</summary>
    internal static string Zeile(Node knoten)
    {
        var bilder = Mathf.RoundToInt(Engine.GetFramesPerSecond());
        var dreiecke = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
        var aufrufe = (int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        var cpu = RenderingServer.ViewportGetMeasuredRenderTimeCpu(knoten.GetViewport().GetViewportRid());
        return Leistungsanzeige.Zeile(bilder, dreiecke, aufrufe) + string.Create(CultureInfo.InvariantCulture, $" · Bildzeit {cpu:0.0} ms");
    }
}
