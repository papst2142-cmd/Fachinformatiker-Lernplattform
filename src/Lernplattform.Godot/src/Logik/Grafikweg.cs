using System.Globalization;
using System.Text.Json.Nodes;

namespace Lernplattform.GodotTeil;

/// <summary>Messwert eines Grafikwegs: mittlerer Bildabstand und 95 % (ms), Bilder je Sekunde. <c>null</c> im Stand =
/// nicht gemessen; <see cref="NichtVerfuegbar"/> = der Weg lief nicht (Absturz, kein Vulkan, Godot fiel zurueck).</summary>
public sealed record WegWert(double Mitte, double P95, double BilderJeS, string Treiber, bool NichtVerfuegbar = false)
{
    public static WegWert Fehlt(string grund) => new(0, 0, 0, grund, true);

    /// <summary>Welle A 1.58.0 (P12-776 Frage 2 = a): hoechste Dreiecke der 3D-Szene in einem Bild der Messung (0 = nicht gemessen).</summary>
    public long Dreiecke { get; init; }

    /// <summary>Welle A 1.58.0: hoechste Aufrufe der 3D-Szene in einem Bild der Messung (0 = nicht gemessen).</summary>
    public long Aufrufe { get; init; }

    /// <summary>Welle A 1.58.0: GPU-Zeit je Bild, Mitte (ms; 0 = nicht messbar).</summary>
    public double GpuMitte { get; init; }

    /// <summary>Welle A 1.58.0: Teil fuer den Bericht, z. B. " (hoechstens 150 000 Dreiecke, 38 Aufrufe, GPU Mitte 6,2 ms)"; leer ohne Werte.</summary>
    public string Messwerte()
    {
        if (NichtVerfuegbar || (Dreiecke == 0 && Aufrufe == 0 && GpuMitte == 0))
        {
            return "";
        }
        var de = CultureInfo.GetCultureInfo("de-DE");
        var gpu = GpuMitte > 0 ? "GPU Mitte " + GpuMitte.ToString("0.0", de) + " ms" : "GPU nicht messbar";
        return " (hoechstens " + Dreiecke.ToString("N0", de) + " Dreiecke, " + Aufrufe.ToString(de) + " Aufrufe, " + gpu + ")";
    }
}

/// <summary>
/// Weisung GP-32 (Nico 3b, woertlich): Messung des Grafikwegs beim ersten Start schon in Phase 1. Beide Wege werden gemessen
/// (OpenGL = Godot "Compatibility", Vulkan = Godot "Mobile"), der schnellere wird genommen. Das Ergebnis liegt in
/// <c>&lt;Datenordner&gt;/godot/grafikweg.json</c> (nicht in lernplattform.db). Neu gemessen wird nach einem App-Update
/// (andere App-Version), einem Treiber-Update oder auf einem anderen Grafikchip (anderer Treiberstand oder Chipname des laufenden
/// Wegs, je Weg gespeichert) und nach einem Update des Systems (andere Android- oder Windows-Version, <see cref="System"/>).
/// Sonst nie (GP-50 Fund 2, Nico 09.12.2026 05:42/05:43: der Mess-Knopf ist weg, "bei jedem Update ein Messlauf").
/// <para>Absturzfest: vor jeder Messung steht im Stand, welcher Weg gerade gemessen wird (<see cref="Laeuft"/>) und dass die
/// Messung begonnen hat (<see cref="MessBeginn"/>). Findet ein Start das noch vor, ist die Messung abgebrochen (Absturz,
/// Haenger) und der Weg gilt als nicht verfuegbar: nie zweimal haengen. Startet Godot zweimal nicht mit dem verlangten Weg
/// (z. B. kein Vulkan, Godot faellt selbst auf OpenGL zurueck), gilt er ebenso als nicht verfuegbar.</para>
/// <para>A 1.66.3 (Weisung GU-41 Punkt 3, Lenovo 21.12.2026: der erste Start nach dem Update auf A 1.66.2 endete waehrend der
/// OpenGL-Messung ohne Meldung, danach galt OpenGL bis zum naechsten Update als "nicht verfuegbar" und das Spiel lief mit
/// halber Bildrate auf Vulkan): ein einmaliger Abbruch der OpenGL-Messung ohne Grund des Waechters sperrt OpenGL nicht, sie
/// wird genau einmal wiederholt (<see cref="Abbrueche"/>). Ein zweiter Abbruch und jeder Haenger (Grund des Waechters) machen
/// den Weg wie bisher "nicht verfuegbar"; Vulkan wird nie wiederholt (OpenGL ist der Weg, der ueberall laeuft).</para>
/// Reine Logik ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public sealed record GrafikwegStand
{
    public const string OpenGl = "opengl", Vulkan = "vulkan";

    /// <summary>Gewaehlter Weg ("" = noch nicht gemessen).</summary>
    public string Weg { get; init; } = "";

    /// <summary>Weg, der gerade gemessen wird ("" = keine Messung offen).</summary>
    public string Laeuft { get; init; } = "";

    public bool MessBeginn { get; init; }

    public int Neustarts { get; init; }

    /// <summary>A 1.66.3 (GU-41): wie oft die Messung des laufenden Wegs schon abbrach (nur OpenGL wird einmal wiederholt).</summary>
    public int Abbrueche { get; init; }

    public WegWert? WertOpenGl { get; init; }

    public WegWert? WertVulkan { get; init; }

    public string Datum { get; init; } = "";

    public string AppVersion { get; init; } = "";

    /// <summary>GP-50 Fund 2: System und Version, mit denen gemessen wurde (z. B. "Android 16", "Windows 10.0.26300");
    /// "" = unbekannt (Stand von A 1.55.0), dann loest das System allein keine Messung aus.</summary>
    public string System { get; init; } = "";

    public WegWert? Wert(string weg) => weg == OpenGl ? WertOpenGl : WertVulkan;

    public GrafikwegStand MitWert(string weg, WegWert? w) => weg == OpenGl ? this with { WertOpenGl = w } : this with { WertVulkan = w };

    /// <summary>
    /// Sieger: der Weg mit der kuerzeren mittleren Bildzeit; Vulkan nur, wenn er mehr als 5 % schneller ist (sonst OpenGL, das
    /// auf allen Geraeten laeuft). Ist nur ein Weg verfuegbar, dieser; ist keiner verfuegbar, OpenGL.
    /// </summary>
    public static string Sieger(WegWert? openGl, WegWert? vulkan)
    {
        var gOk = openGl is { NichtVerfuegbar: false, Mitte: > 0 };
        var vOk = vulkan is { NichtVerfuegbar: false, Mitte: > 0 };
        if (gOk && vOk)
        {
            return vulkan!.Mitte < openGl!.Mitte * 0.95 ? Vulkan : OpenGl;
        }
        return vOk ? Vulkan : OpenGl;
    }

    public string Json() => Austausch.Text(new JsonObject
    {
        ["format"] = Austausch.Format,
        ["weg"] = Weg,
        ["laeuft"] = Laeuft,
        ["mess_beginn"] = MessBeginn,
        ["neustarts"] = Neustarts,
        ["abbrueche"] = Abbrueche,
        ["opengl"] = WertJson(WertOpenGl),
        ["vulkan"] = WertJson(WertVulkan),
        ["datum"] = Datum,
        ["app_version"] = AppVersion,
        ["system"] = System,
    });

    private static JsonNode? WertJson(WegWert? w) => w is null ? null : new JsonObject
    {
        ["mitte_ms"] = Math.Round(w.Mitte, 3),
        ["p95_ms"] = Math.Round(w.P95, 3),
        ["bilder_je_s"] = Math.Round(w.BilderJeS, 1),
        ["treiber"] = w.Treiber,
        ["nicht_verfuegbar"] = w.NichtVerfuegbar,
        ["dreiecke"] = w.Dreiecke,
        ["aufrufe"] = w.Aufrufe,
        ["gpu_mitte_ms"] = Math.Round(w.GpuMitte, 3),
    };

    /// <summary>Liest den Stand; null bei fehlender oder unlesbarer Datei oder anderem Format (dann wird neu gemessen).</summary>
    public static GrafikwegStand? Lesen(string? text)
    {
        var o = Austausch.Objekt(text);
        if (o is null || Austausch.Zahl(o, "format") != Austausch.Format)
        {
            return null;
        }
        return new GrafikwegStand
        {
            Weg = Austausch.Txt(o, "weg"),
            Laeuft = Austausch.Txt(o, "laeuft"),
            MessBeginn = o["mess_beginn"] is JsonValue b && b.TryGetValue<bool>(out var mb) && mb,
            Neustarts = Austausch.Zahl(o, "neustarts"),
            // A 1.66.3: fehlt in Staenden bis A 1.66.2 (dann 0 = noch kein Abbruch)
            Abbrueche = Austausch.Zahl(o, "abbrueche"),
            WertOpenGl = WertLesen(o["opengl"] as JsonObject),
            WertVulkan = WertLesen(o["vulkan"] as JsonObject),
            Datum = Austausch.Txt(o, "datum"),
            AppVersion = Austausch.Txt(o, "app_version"),
            System = Austausch.Txt(o, "system"),
        };
    }

    private static WegWert? WertLesen(JsonObject? o) => o is null ? null
        : new WegWert(Austausch.Kommazahl(o, "mitte_ms"), Austausch.Kommazahl(o, "p95_ms"), Austausch.Kommazahl(o, "bilder_je_s"),
            Austausch.Txt(o, "treiber"), o["nicht_verfuegbar"] is JsonValue v && v.TryGetValue<bool>(out var n) && n)
        {
            // Welle A 1.58.0: fehlen in Staenden bis A 1.58.0 (dann 0 = nicht gemessen)
            Dreiecke = (long)Austausch.Kommazahl(o, "dreiecke"),
            Aufrufe = (long)Austausch.Kommazahl(o, "aufrufe"),
            GpuMitte = Austausch.Kommazahl(o, "gpu_mitte_ms"),
        };

    /// <summary>Zeile fuer Optionen und Bericht, z. B. "OpenGL, gemessen am 08.12.2026 (OpenGL 55,0, Vulkan 31,2 Bilder je Sekunde)".</summary>
    public string Zeile()
    {
        if (Weg.Length == 0)
        {
            return "noch nicht gemessen (misst beim ersten Start der neuen Darstellung)";
        }
        static bool Zahl(WegWert? w) => w is { NichtVerfuegbar: false };
        static string W(string name, WegWert? w) => w is null ? name + " nicht gemessen"
            : w.NichtVerfuegbar ? name + ": nicht verfügbar"
            : name + " " + w.BilderJeS.ToString("0.0", CultureInfo.GetCultureInfo("de-DE"));
        // "Bilder je Sekunde" steht hinter der letzten Zahl (GP-28: nicht "Vulkan: nicht verfügbar Bilder je Sekunde")
        const string Einheit = " Bilder je Sekunde";
        var gl = W("OpenGL", WertOpenGl) + (Zahl(WertOpenGl) && !Zahl(WertVulkan) ? Einheit : "");
        var vk = W("Vulkan", WertVulkan) + (Zahl(WertVulkan) ? Einheit : "");
        return $"{Name(Weg)}, gemessen am {Datum} ({gl}, {vk})";
    }

    /// <summary>Wie <see cref="Zeile"/>, dazu je nicht verfuegbarem Weg der Grund (GP-36 Punkt 4: "Im Bericht steht der Grund").</summary>
    public string BerichtZeile()
    {
        var z = Zeile();
        foreach (var (name, w) in new[] { ("OpenGL", WertOpenGl), ("Vulkan", WertVulkan) })
        {
            if (w is { NichtVerfuegbar: true })
            {
                z += $"; {name} nicht verfügbar, Grund: {w.Treiber}";
            }
            // Welle A 1.58.0 (P12-776 Frage 2 = a): je Weg hoechste Dreiecke/Aufrufe und GPU-Zeit (Mitte)
            else if (w?.Messwerte() is { Length: > 0 } werte)
            {
                z += $"; {name}{werte}";
            }
        }
        return z;
    }

    public static string Name(string weg) => weg == Vulkan ? "Vulkan" : "OpenGL";
}

/// <summary>Was der Godot-Teil beim Start tun soll.</summary>
public enum GrafikwegTun
{
    /// <summary>Spielen mit dem laufenden Weg.</summary>
    Spielen,

    /// <summary>Den laufenden Weg jetzt messen (Stand vorher schreiben).</summary>
    Messen,

    /// <summary>Mit <see cref="GrafikwegPlan.Weg"/> neu starten (Stand vorher schreiben).</summary>
    Neustart,
}

/// <summary>Plan fuer diesen Start: Tun, Weg und der Stand, der VOR dem Tun geschrieben wird.</summary>
public sealed record GrafikwegPlan(GrafikwegTun Tun, string Weg, GrafikwegStand Stand, string Grund)
{
    /// <summary>Hoechstens so viele Neustarts je Weg, bis Godot ihn wirklich nimmt; danach gilt er als nicht verfuegbar.</summary>
    public const int NeustartsJeWeg = 2;

    /// <summary>A 1.66.3 (GU-41 Punkt 3): so oft darf die OpenGL-Messung ohne Grund des Waechters abbrechen und wird wiederholt.</summary>
    public const int WiederholungenOpenGl = 1;

    /// <summary>Grund im Plan, wenn die abgebrochene OpenGL-Messung wiederholt wird (Bericht: Zeile im Start-Log).</summary>
    public const string GrundWiederholung = "Messung opengl abgebrochen, wird einmal wiederholt";

    /// <summary>
    /// Plan beim Start. <paramref name="aktuell"/> = Weg, mit dem Godot gerade laeuft; <paramref name="treiber"/> = sein
    /// Treiberstand; <paramref name="system"/> = System und Version des Geraets (GP-50 Fund 2); <paramref name="waechter"/> =
    /// Grund aus waechter.txt, wenn der <see cref="Waechter"/> der App die offene Messung als Haenger beendet hat (GP-36);
    /// <paramref name="vulkanGesperrt"/> = Grund aus startweg.txt, wenn die App den Godot-Teil nach einem Absturz beim Start
    /// mit OpenGL neu gestartet hat (<see cref="Startweg"/>, GU-39 Frage 2a): Vulkan gilt dann als nicht verfuegbar und wird nie
    /// gemessen (sonst stuerzte die Messung wieder ab).
    /// </summary>
    public static GrafikwegPlan Planen(GrafikwegStand? stand, string aktuell, string appVersion, string treiber, string system, string datum, string? waechter = null, string? vulkanGesperrt = null)
    {
        var s = stand ?? new GrafikwegStand();
        if (s.Laeuft.Length == 0)
        {
            var grund = s.Weg.Length == 0 ? "noch nicht gemessen"
                : s.AppVersion != appVersion ? "neue App-Version"
                : vulkanGesperrt is not null && s.WertVulkan is not { NichtVerfuegbar: true } ? "Vulkan stuerzt beim Start ab"
                : s.Weg == aktuell && s.Wert(aktuell) is { NichtVerfuegbar: false } w && w.Treiber != treiber ? "neuer Treiber oder anderer Grafikchip"
                : s.System.Length > 0 && s.System != system ? "neue Systemversion"
                : null;
            if (grund is null)
            {
                return s.Weg == aktuell
                    ? new GrafikwegPlan(GrafikwegTun.Spielen, aktuell, s, "gemessen")
                    : new GrafikwegPlan(GrafikwegTun.Neustart, s.Weg, s, "gewaehlter Weg " + s.Weg);
            }
            s = new GrafikwegStand
            {
                Laeuft = GrafikwegStand.OpenGl,
                AppVersion = appVersion,
                System = system,
                Datum = datum,
            };
            return Phase(s, aktuell, treiber, datum, grund, null, vulkanGesperrt);
        }
        return Phase(s, aktuell, treiber, datum, "Messung " + s.Laeuft + " offen", waechter, vulkanGesperrt);
    }

    private static GrafikwegPlan Phase(GrafikwegStand s, string aktuell, string treiber, string datum, string grund, string? waechter, string? vulkanGesperrt)
    {
        while (s.Laeuft.Length > 0)
        {
            var weg = s.Laeuft;
            if (s.MessBeginn && weg == GrafikwegStand.OpenGl && string.IsNullOrWhiteSpace(waechter) && s.Abbrueche < WiederholungenOpenGl)
            {
                // GU-41 Punkt 3: Abbruch ohne Grund des Waechters (Absturz oder vom System beendet) -> OpenGL einmal neu messen
                var nochmal = s with { MessBeginn = false, Neustarts = 0, Abbrueche = s.Abbrueche + 1 };
                return aktuell == weg
                    ? new GrafikwegPlan(GrafikwegTun.Messen, weg, nochmal with { MessBeginn = true }, GrundWiederholung)
                    : new GrafikwegPlan(GrafikwegTun.Neustart, weg, nochmal with { Neustarts = 1 }, GrundWiederholung);
            }
            WegWert? fehlt = weg == GrafikwegStand.Vulkan && vulkanGesperrt is not null ? WegWert.Fehlt(vulkanGesperrt)
                : s.MessBeginn ? WegWert.Fehlt(string.IsNullOrWhiteSpace(waechter) ? "Messung abgebrochen (Absturz oder Haenger)" : waechter.Trim())
                : aktuell != weg && s.Neustarts >= NeustartsJeWeg ? WegWert.Fehlt("Godot startet nicht mit " + GrafikwegStand.Name(weg))
                : null;
            if (fehlt is null)
            {
                return aktuell == weg
                    ? new GrafikwegPlan(GrafikwegTun.Messen, weg, s with { MessBeginn = true }, grund)
                    : new GrafikwegPlan(GrafikwegTun.Neustart, weg, s with { Neustarts = s.Neustarts + 1 }, grund);
            }
            s = Weiter(s.MitWert(weg, fehlt), datum);
        }
        return s.Weg == aktuell
            ? new GrafikwegPlan(GrafikwegTun.Spielen, aktuell, s, grund)
            : new GrafikwegPlan(GrafikwegTun.Neustart, s.Weg, s, grund);
    }

    /// <summary>Nach einem Messwert (oder "nicht verfuegbar"): naechster Weg oder Wahl des Siegers.</summary>
    public static GrafikwegStand Weiter(GrafikwegStand s, string datum) => s.Laeuft == GrafikwegStand.OpenGl
        ? s with { Laeuft = GrafikwegStand.Vulkan, MessBeginn = false, Neustarts = 0, Abbrueche = 0 }
        : s with { Laeuft = "", MessBeginn = false, Neustarts = 0, Abbrueche = 0, Weg = GrafikwegStand.Sieger(s.WertOpenGl, s.WertVulkan), Datum = datum };

    /// <summary>Plan nach der Messung des laufenden Wegs (Stand mit dem Wert schreiben, dann ggf. neu starten).</summary>
    public static GrafikwegPlan NachMessung(GrafikwegStand s, string aktuell, WegWert wert, string datum, string? vulkanGesperrt = null)
    {
        var neu = Weiter(s.MitWert(s.Laeuft, wert), datum);
        if (neu.Laeuft == GrafikwegStand.Vulkan && vulkanGesperrt is not null)
        {
            // GU-39 Frage 2a: Vulkan stuerzte beim Start ab, nicht messen (der Neustart dafuer stuerzte wieder ab)
            neu = Weiter(neu.MitWert(GrafikwegStand.Vulkan, WegWert.Fehlt(vulkanGesperrt)), datum);
        }
        if (neu.Laeuft.Length > 0)
        {
            return new GrafikwegPlan(GrafikwegTun.Neustart, neu.Laeuft, neu with { Neustarts = 1 }, "naechster Weg");
        }
        return neu.Weg == aktuell
            ? new GrafikwegPlan(GrafikwegTun.Spielen, aktuell, neu, "Sieger " + neu.Weg)
            : new GrafikwegPlan(GrafikwegTun.Neustart, neu.Weg, neu, "Sieger " + neu.Weg);
    }
}
