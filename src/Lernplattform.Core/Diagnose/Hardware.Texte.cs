using System.Globalization;

namespace Lernplattform.Core.Diagnose;

/// <summary>
/// Weisung P12-506 (Nicos Testbericht S24 Ultra, Luecken 1-6 im Block „Gerät und Hardware“): Texte aus den Rohwerten, die
/// Android liefert. Alles hier ist reine Rechnung ohne Geraet (Unit-Tests mit festen Werten); die App liest die Rohwerte
/// (<c>GeraetZusatz.cs</c> im Android-Projekt) und gibt sie ueber <see cref="PlattformZusatz"/> weiter.
/// Datenschutz wie P12-499: kein Geraetename, keine Seriennummer, keine Kennung; nur Chip, Zahlen und Zustaende.
/// </summary>
public static partial class Hardware
{
    /// <summary>
    /// Punkt 2: Chip-Text aus Build.SOC_MANUFACTURER, Build.SOC_MODEL (ab Android 12) und Build.HARDWARE,
    /// z. B. „QTI SM8650 (Hardware qcom)“; null, wenn nichts bekannt ist. „unknown“ zaehlt als unbekannt.
    /// </summary>
    public static string? ProzessorText(string? socHersteller, string? socModell, string? hardware)
    {
        static string? Echt(string? s) => string.IsNullOrWhiteSpace(s) || s.Trim().Equals("unknown", StringComparison.OrdinalIgnoreCase) ? null : s.Trim();
        var chip = string.Join(" ", new[] { Echt(socHersteller), Echt(socModell) }.Where(t => t is not null));
        var hw = Echt(hardware);
        if (chip.Length == 0)
        {
            return hw is null ? null : "Hardware " + hw;
        }
        return hw is null ? chip : chip + " (Hardware " + hw + ")";
    }

    /// <summary>
    /// Punkt 2: Zahl der Kerne aus <c>present</c> (z. B. „0-7“ oder „0-3,6-7“) und hoechster Takt je Kern aus
    /// <c>cpu&lt;n&gt;/cpufreq/cpuinfo_max_freq</c> (kHz) unter <paramref name="wurzel"/>. Fehlt etwas: null.
    /// </summary>
    public static (int? Kerne, string? Takt) KerneAusSys(string wurzel)
    {
        var present = Datei(Path.Combine(wurzel, "present"));
        var nummern = present is null ? null : Bereiche(present);
        if (nummern is null || nummern.Count == 0)
        {
            return (null, null);
        }
        var takte = new List<long?>();
        foreach (var n in nummern)
        {
            var text = Datei(Path.Combine(wurzel, "cpu" + n.ToString(CultureInfo.InvariantCulture), "cpufreq", "cpuinfo_max_freq"));
            takte.Add(long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var khz) && khz > 0 ? khz : null);
        }
        return (nummern.Count, TaktText(takte));
    }

    /// <summary>„0-3,6-7“ als Liste der Nummern; null bei unlesbarem Text.</summary>
    public static List<int>? Bereiche(string text)
    {
        var liste = new List<int>();
        foreach (var teil in text.Trim().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var strich = teil.IndexOf('-', StringComparison.Ordinal);
            var von = strich < 0 ? teil : teil[..strich];
            var bis = strich < 0 ? teil : teil[(strich + 1)..];
            if (!int.TryParse(von, NumberStyles.None, CultureInfo.InvariantCulture, out var a)
                || !int.TryParse(bis, NumberStyles.None, CultureInfo.InvariantCulture, out var b) || b < a || b - a > 1023)
            {
                return null;
            }
            for (var i = a; i <= b; i++)
            {
                liste.Add(i);
            }
        }
        return liste;
    }

    /// <summary>Kleinster Takt je Kern (kHz), der als echter Wert gilt: 0,1 GHz (Sammelliste 489).</summary>
    public const long TaktMindestKhz = 100_000;

    /// <summary>
    /// Hoechster Takt je Kern (kHz) als Gruppen, schnellste zuerst: „1× 3,4 GHz, 3× 3,2 GHz, 2× 2,9 GHz, 2× 2,2 GHz“.
    /// Kerne ohne Wert zaehlen als „unbekannt“ (am Ende); ohne einen einzigen Wert null. Sammelliste 489 (Lauf 1380, Emulator
    /// zeigte „2× 0,0 GHz“): ein Takt unter <see cref="TaktMindestKhz"/> (0,1 GHz) ist kein echter Wert und zaehlt als unbekannt.
    /// </summary>
    public static string? TaktText(IReadOnlyList<long?> khzJeKern)
    {
        khzJeKern = [.. khzJeKern.Select(k => k >= TaktMindestKhz ? k : null)];
        if (khzJeKern.All(k => k is null))
        {
            return null;
        }
        var teile = khzJeKern.Where(k => k is not null).Select(k => Zahltext.Komma(k!.Value / 1_000_000.0, 1))
            .GroupBy(t => t).Select(g => (Text: g.Key, Zahl: g.Count(), Wert: double.Parse(g.Key.Replace(',', '.'), CultureInfo.InvariantCulture)))
            .OrderByDescending(g => g.Wert)
            .Select(g => g.Zahl.ToString(CultureInfo.InvariantCulture) + "× " + g.Text + " GHz").ToList();
        var ohne = khzJeKern.Count(k => k is null);
        if (ohne > 0)
        {
            teile.Add(ohne.ToString(CultureInfo.InvariantCulture) + "× " + Unbekannt);
        }
        return string.Join(", ", teile);
    }

    /// <summary>
    /// Punkt 4: Bildschirm aus Bildpunkten, Dichte (dpi; Skalierung = dpi / 160 wie bei Android), Bildwiederholrate aktuell und
    /// hoechste, Schriftfaktor des Systems und Lage, z. B. „1440 × 3120 Bildpunkte, 505 dpi (Skalierung 316 %),
    /// 120 Hz (höchstens 120 Hz), Systemschrift 100 %, hoch“. Werte ≤ 0 zaehlen als unbekannt.
    /// </summary>
    public static string BildschirmText(int breite, int hoehe, int dpi, double hz, double hzHoechstens, double schrift)
    {
        var teile = new List<string>
        {
            breite > 0 && hoehe > 0
                ? string.Create(CultureInfo.InvariantCulture, $"{breite} × {hoehe} Bildpunkte")
                : "Bildpunkte " + Unbekannt,
            dpi > 0
                ? string.Create(CultureInfo.InvariantCulture, $"{dpi} dpi (Skalierung {PyRunden(dpi * 100.0 / 160.0)} %)")
                : "Dichte " + Unbekannt,
            (hz > 0 ? PyRunden(hz).ToString(CultureInfo.InvariantCulture) + " Hz" : "Bildrate " + Unbekannt)
                + (hzHoechstens > 0 ? " (höchstens " + PyRunden(hzHoechstens).ToString(CultureInfo.InvariantCulture) + " Hz)" : ""),
            schrift > 0 ? "Systemschrift " + PyRunden(schrift * 100).ToString(CultureInfo.InvariantCulture) + " %" : "Systemschrift " + Unbekannt,
        };
        if (breite > 0 && hoehe > 0)
        {
            teile.Add(breite >= hoehe ? "quer" : "hoch");
        }
        return string.Join(", ", teile);
    }

    private static long PyRunden(double wert) => Mathe.PythonRunden.Runde(wert);

    /// <summary>
    /// Punkt 6 (fuer das Ruckeln am Tab A8, Sammelliste 473): Energiesparmodus, Waermestufe von Android
    /// (PowerManager.THERMAL_STATUS_*: 0 keine … 6 Abschaltung), Akkustand und ob das Geraet laedt; null = unbekannt.
    /// </summary>
    public static string EnergieText(bool? sparmodus, int? waerme, int? akkuProzent, bool? laedt)
    {
        var teile = new List<string>
        {
            "Energiesparmodus " + (sparmodus is { } s ? (s ? "an" : "aus") : Unbekannt),
            "Wärmestufe " + (waerme is { } w ? WaermeName(w) : Unbekannt),
            "Akku " + (akkuProzent is >= 0 and <= 100 ? akkuProzent.Value.ToString(CultureInfo.InvariantCulture) + " %" : Unbekannt)
                + ", " + (laedt is { } l ? (l ? "lädt" : "lädt nicht") : "Laden " + Unbekannt),
        };
        return string.Join(" · ", teile);
    }

    /// <summary>Name der Waermestufe von Android mit Zahl, z. B. „0 (keine)“.</summary>
    public static string WaermeName(int stufe) => stufe.ToString(CultureInfo.InvariantCulture) + " (" + stufe switch
    {
        0 => "keine",
        1 => "leicht",
        2 => "mäßig",
        3 => "stark",
        4 => "kritisch",
        5 => "Notfall",
        6 => "Abschaltung",
        _ => Unbekannt,
    } + ")";

    /// <summary>
    /// Punkt 5: letzte Grafik aus dem Text von spiel_bilder.log (Kopfzeile „Grafik: … · Bild im Oberflächen-Thread: …“) mit dem
    /// Hinweis „aus früherer Sitzung“; null, wenn die Datei fehlt oder keine Grafik-Zeile hat.
    /// </summary>
    public static string? LetzteGrafik(string? logText)
    {
        if (string.IsNullOrEmpty(logText))
        {
            return null;
        }
        const string anfang = "Grafik: ";
        var zeile = logText.Split('\n').Select(z => z.TrimEnd('\r')).LastOrDefault(z => z.StartsWith(anfang, StringComparison.Ordinal));
        if (zeile is null)
        {
            return null;
        }
        var text = zeile[anfang.Length..];
        var ende = text.IndexOf(" · Bild im Oberflächen-Thread", StringComparison.Ordinal);
        text = (ende >= 0 ? text[..ende] : text).Trim();
        return text.Length == 0 ? null : text + " (aus früherer Sitzung)";
    }
}
