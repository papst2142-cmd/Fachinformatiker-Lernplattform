using System.Globalization;
using System.Text;

namespace Lernplattform.Core.Diagnose;

/// <summary>
/// Sammelliste 545 (Weisung L-45, Nicos Wechseltest A 1.55.1 am Lenovo TB311FU: langsamstes Bild je Seitenwechsel 92-351 ms):
/// Zeit jedes Seitenwechsels bis zum ersten Bild der neuen Seite, getrennt vom Scrollen, mit seinen Teilen im
/// Oberflaechen-Faden (Seite bauen, alte Seite aus- und neue einhaengen, Aufrufe der Seite, Rest bis Layout und Bild) und den
/// Speicherbereinigungen. Fuer den Problembericht (Datei <see cref="DateiName"/>) und den Start-Test (<see cref="JeSeite"/>).
/// Nur Messung: aendert keinen Seitenwechsel. Ohne Oberflaeche: die App liefert die Zeiten.
/// </summary>
public sealed class SeitenwechselZeiten
{
    public const string DateiName = "seitenwechsel.log";
    public const int DateiMax = 12 * 1024;

    /// <summary>So viele letzte Wechsel stehen einzeln in der Datei.</summary>
    public const int LetzteHoechstens = 40;

    /// <summary>
    /// Ein Seitenwechsel. Zeiten in ms ab Beginn des Wechsels: <see cref="Bauen"/> = neue Seite angelegt (0 bei gebauter Seite),
    /// <see cref="Ersetzen"/> = alte Seite aus dem Fenster, neue hinein, <see cref="Aufrufe"/> = Aufrufe der Seite beim Zeigen
    /// (z. B. Dashboard neu rechnen), <see cref="Zeige"/> = Ende des ganzen Zeigens, <see cref="Layout"/> = erstes fertiges Layout
    /// danach (null = keins gemeldet), <see cref="Bild"/> = erstes Bild mit der neuen Seite.
    /// </summary>
    public sealed record Wechsel(double Zeit, string Von, string Nach, bool Erstes, double Bauen, double Ersetzen, double Aufrufe,
        double Zeige, double? Layout, double Bild, int Gc0, int Gc1, int Gc2, long Bytes, string AlteSeite = "", double GcPause = -1)
    {
        /// <summary>
        /// Weisung L-65 (L-30): Zeitpunkt des ersten Bildtakts nach dem Zeigen (ms ab Beginn, null = nicht gemessen). Zwischen
        /// ihm und <see cref="Bild"/> liegt ein ganzes Bild: Layout im Takt und das Zeichnen.
        /// </summary>
        public double? Takt { get; init; }

        /// <summary>Weisung L-65: Ende des letzten Layouts vor dem Bild (ms ab Beginn, null = keins nach dem ersten Takt).</summary>
        public double? LayoutLetztes { get; init; }

        /// <summary>Weisung L-65: Elemente der neuen Seite im Fenster, wenn sie neu eingehaengt wurde (sonst -1).</summary>
        public int Elemente { get; init; } = -1;
    }

    private readonly List<Wechsel> _letzte = [];
    private readonly Dictionary<string, (Wechsel? Erstes, Wechsel? Langsamster, int Anzahl, double Summe)> _jeSeite =
        new(StringComparer.Ordinal);
    private readonly List<string> _reihenfolge = [];

    /// <summary>Kopfzeile (Geraet); von der App gesetzt.</summary>
    public string Kopf { get; set; } = "";

    /// <summary>Wechsel seit dem Start.</summary>
    public long Gesamt { get; private set; }

    public void Neu(Wechsel w)
    {
        Gesamt++;
        _letzte.Add(w);
        if (_letzte.Count > LetzteHoechstens)
        {
            _letzte.RemoveAt(0);
        }
        if (!_jeSeite.TryGetValue(w.Nach, out var s))
        {
            _reihenfolge.Add(w.Nach);
            s = (null, null, 0, 0);
        }
        if (w.Erstes)
        {
            s.Erstes ??= w;
        }
        else
        {
            if (s.Langsamster is null || w.Bild > s.Langsamster.Bild)
            {
                s.Langsamster = w;
            }
            s.Anzahl++;
            s.Summe += w.Bild;
        }
        _jeSeite[w.Nach] = s;
    }

    private static string Ms(double ms) => ms.ToString("F0", CultureInfo.InvariantCulture);

    /// <summary>Teile eines Wechsels in einer Zeile (Dauer je Teil, nicht Zeitpunkte).</summary>
    public static string Teile(Wechsel w)
    {
        var rest = w.Zeige - w.Aufrufe;
        var layout = w.Layout is { } l && l >= w.Zeige ? " + Layout " + Ms(l - w.Zeige) : "";
        var bisBild = w.Bild - (w.Layout is { } l2 && l2 >= w.Zeige ? l2 : w.Zeige);
        var alt = w.AlteSeite.Length > 0 ? " (alte Seite " + w.AlteSeite + ")" : "";
        // Weisung L-65 (L-30): "bis Bild" aufgeteilt in Warten auf den ersten Bildtakt, Layout in diesem Takt und Zeichnen
        var takt = "";
        // (ab Ende des Zeigens; die drei Teile ergeben zusammen Layout + bis Bild)
        if (w.Takt is { } t && t >= w.Zeige && t <= w.Bild)
        {
            var layoutEnde = w.LayoutLetztes is { } le && le >= t && le <= w.Bild ? le : t;
            takt = string.Create(CultureInfo.InvariantCulture,
                $" (ab Zeigen: Takt {Ms(t - w.Zeige)}, Layout im Takt {Ms(layoutEnde - t)}, Zeichnen {Ms(w.Bild - layoutEnde)})");
        }
        var elemente = w.Elemente >= 0 ? string.Create(CultureInfo.InvariantCulture, $", eingehaengt {w.Elemente} Elemente") : "";
        return string.Create(CultureInfo.InvariantCulture,
            $"Bauen {Ms(w.Bauen)} + Ersetzen {Ms(w.Ersetzen - w.Bauen)}{alt}{elemente} + Aufrufe {Ms(w.Aufrufe - w.Ersetzen)} + Rest {Ms(rest)}{layout} + bis Bild {Ms(bisBild)}{takt}; GC {w.Gc0}/{w.Gc1}/{w.Gc2}, {w.Bytes / 1024} KB{(w.GcPause >= 0 ? ", Pause " + Ms(w.GcPause) + " ms" : "")}");
    }

    /// <summary>Eine Zeile je Zielseite: erstes Oeffnen und langsamster Wechsel zur schon gebauten Seite (Start-Test).</summary>
    public IReadOnlyList<string> JeSeite()
    {
        var zeilen = new List<string>();
        foreach (var seite in _reihenfolge)
        {
            var s = _jeSeite[seite];
            var teile = new List<string>();
            if (s.Erstes is { } e)
            {
                teile.Add("erstes Oeffnen " + Ms(e.Bild) + " ms (" + Teile(e) + ")");
            }
            if (s.Langsamster is { } g)
            {
                teile.Add(string.Create(CultureInfo.InvariantCulture,
                    $"gebaut {s.Anzahl}x, Mittel {Ms(s.Summe / s.Anzahl)} ms, hoechstens {Ms(g.Bild)} ms von {g.Von} ({Teile(g)})"));
            }
            zeilen.Add("Seitenwechsel nach " + seite + ": " + string.Join("; ", teile));
        }
        return zeilen;
    }

    /// <summary>Der ganze Text fuer die Datei; hoechstens <see cref="DateiMax"/> Bytes (aelteste Einzelwechsel fallen weg).</summary>
    public string Text()
    {
        var kopf = new List<string>
        {
            "Seitenwechsel bis zum ersten Bild der neuen Seite (getrennt vom Scrollen; ms; Teile im Oberflaechen-Faden; GC = Speicherbereinigungen Stufe 0/1/2)",
        };
        if (Kopf.Length > 0)
        {
            kopf.Add(Kopf);
        }
        kopf.Add(string.Create(CultureInfo.InvariantCulture, $"Wechsel gesamt: {Gesamt}"));
        var jeSeite = JeSeite().ToList();
        var letzte = _letzte.Select(w => string.Create(CultureInfo.InvariantCulture,
            $"  {TimeSpan.FromSeconds(Math.Floor(w.Zeit)).ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture)} {w.Von} -> {w.Nach}{(w.Erstes ? " (erstes Oeffnen)" : "")}: {Ms(w.Bild)} ms ({Teile(w)})")).ToList();
        string Zusammen() => string.Join("\n", kopf.Concat(jeSeite).Append("Letzte Wechsel:").Concat(letzte)) + "\n";
        var text = Zusammen();
        while (letzte.Count > 0 && Encoding.UTF8.GetByteCount(text) > DateiMax)
        {
            letzte.RemoveAt(0);
            text = Zusammen();
        }
        // A 1.67.2 (Weisung GU-45am Punkt 2): passt es dann noch nicht, ganze Zeilen und eine Hinweiszeile statt der ersten
        // DateiMax / 4 Zeichen mitten im Wort (bis A 1.67.1 fehlte dann ohne Hinweis alles danach)
        return Encoding.UTF8.GetByteCount(text) <= DateiMax ? text : Spiel.Probe.BildZeiten.AnZeilenGekuerzt(text, DateiMax);
    }
}
