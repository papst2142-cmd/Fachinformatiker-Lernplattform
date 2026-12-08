using System.Globalization;
using System.Text;
using Godot;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// GP-09: jeder Messlauf und jede Kostenmessung kommt sofort in eine eigene Datei im Benutzerordner der Probe
/// (user://laeufe/), mit Zeit, Renderer, Variante und allen Schaltern; die Dateien bleiben ueber einen Renderer-Wechsel
/// und einen Neustart erhalten. "Bericht senden" schickt alle Laeufe seit dem letzten Senden, neuester zuerst, mit einer
/// Kurztabelle oben. GP-11: waehrend einer Messung nur ein fester Hinweis mit Restzeit, jede Anzeige ist einklappbar.
/// </summary>
public partial class Haupt
{
    private const string LaeufeOrdner = "user://laeufe";
    private const string GesendetDatei = "user://laeufe/gesendet_bis.txt";
    private const string TabellenKopf = "Zeit | Renderer | Variante, Stufe | Art | schlechteste Bilder/s | Bilder/s aus 95 % | hoechster Bildabstand | Halbtakt-Bilder | GPU Mitte / 95 % | 3D Dreiecke / Aufrufe (hoechste) | wie Stufe der Lernplattform | Anzeige waehrend Messung";

    private bool _anzeigeVorMessung = true;
    private readonly SortedSet<string> _offenGesehen = new(StringComparer.Ordinal);
    private int _restSek = -1;
    private DateTime _laufStart;

    // GP-27 Takt: die Argumente aendern sich waehrend des Laufs nicht; einmal holen (vorher je Abfrage neue Felder, mehrmals je Bild)
    private static string[]? _alleArgs;

    private static string[] AlleArgs() => _alleArgs ??= OS.GetCmdlineUserArgs().Concat(OS.GetCmdlineArgs()).ToArray();

    private static bool Arg(string s) => AlleArgs().Contains(s);

    /// <summary>Abschnittsdauer: Messlauf 7,5 s, Kostenfall 5 s; mit --kurz (Emulator-Probe GP-09) je 1 s.</summary>
    private double Dauer => Arg("--kurz") ? 1000 : _kostenlauf ? KostenMs : AbschnittMs;

    private void AnzeigeUmschalten()
    {
        if (_messlauf)
        {
            return;
        }
        _anzeige.Visible = !_anzeige.Visible;
        _status.Visible = _anzeige.Visible;
    }

    /// <summary>Fester Hinweis, der Text aendert sich hoechstens einmal je Sekunde (nur die Restzeit).</summary>
    private void HinweisSetzen(double jetzt)
    {
        var anzahl = _kostenlauf ? KostenFaelle.Length : 8;
        var rest = _abschnitt < 0
            ? EinschwingenMs - (jetzt - _abschnittAb) + (anzahl * Dauer)
            : ((anzahl - _abschnitt) * Dauer) - (jetzt - _abschnittAb);
        var sek = (int)Math.Ceiling(Math.Max(0, rest) / 1000.0);
        if (sek != _restSek)
        {
            _restSek = sek;
            Ereignis(TaktEreignis.Restzeit);
            _status.Text = string.Create(CultureInfo.InvariantCulture, $"{(_kostenlauf ? "Kostenmessung" : "Messlauf")} läuft, nicht berühren - noch {sek} s");
        }
    }

    private string AnzeigeText() => _offenGesehen.Count == 0
        ? "keine offen (nur fester Hinweis mit Restzeit)"
        : "OFFEN: " + string.Join(", ", _offenGesehen);

    /// <summary>GP-10 Punkt 4: welche Stufe der Lernplattform dieselbe Arbeit erlaubt (Grenzen der Engine:
    /// Niedrig 125 000 / 32, Mittel 160 000 / 40, Hoch 200 000 / 48).</summary>
    public static string WieStufe(long dreiecke, long aufrufe) => aufrufe <= 0
        ? (dreiecke <= 125_000 ? "Niedrig" : dreiecke <= 160_000 ? "Mittel" : dreiecke <= 200_000 ? "Hoch" : "ueber Hoch") + " (nur nach Dreiecken, Aufrufe nicht messbar)"
        : dreiecke <= 125_000 && aufrufe <= 32 ? "Niedrig (bis 125 000 / 32)"
        : dreiecke <= 160_000 && aufrufe <= 40 ? "Mittel (bis 160 000 / 40)"
        : dreiecke <= 200_000 && aufrufe <= 48 ? "Hoch (bis 200 000 / 48)"
        : "ueber Hoch (mehr als 200 000 / 48)";

    private string TabellenZeile(IReadOnlyList<Messung.Ergebnis> alle)
    {
        var gpu = alle.Any(e => e.GpuMitte > 0)
            ? string.Create(CultureInfo.InvariantCulture, $"{alle.Max(e => e.GpuMitte):0.00} / {alle.Max(e => e.GpuP95):0.00} ms")
            : "nicht messbar";
        var d = alle.Max(e => e.Dreiecke);
        var a = alle.Max(e => e.Aufrufe);
        return string.Create(CultureInfo.InvariantCulture,
            $"{_laufStart:HH:mm:ss} | {Renderer()} | {Grafik.VariantenNamen[_g.Variante].Split(' ')[0]} {Grafik.StufenNamen[_g.Stufe]} | {(_kostenlauf ? "Kosten" : _tor1Lauf ? "Messlauf Tor 1 (niedrig bei 100 %)" : _messOrt.StartsWith("Kaufhaus", StringComparison.Ordinal) ? "Messlauf Kaufhaus" : "Messlauf")}{(Arg("--kurz") ? " (kurz)" : "")} | {alle.Min(e => e.BilderJeS):0.0} | {alle.Min(e => e.P95 > 0 ? 1000 / e.P95 : 0):0.0} | {alle.Max(e => e.Hoechst):0.0} ms | {alle.Sum(e => e.Halbtakt)} | {gpu} | {d} / {(a > 0 ? a.ToString(CultureInfo.InvariantCulture) : "nicht messbar")} | {WieStufe(d, a)} | {(_offenGesehen.Count == 0 ? "keine" : string.Join(", ", _offenGesehen))}");
    }

    /// <summary>Speichert den Lauf als eigene Datei: erste Zeile "TABELLE\t" + Kurzzeile, danach der volle Text.</summary>
    private string LaufSpeichern(string text)
    {
        DirAccess.MakeDirRecursiveAbsolute(LaeufeOrdner);
        var alle = _kostenlauf ? _kosten : _ergebnisse;
        var stempel = _laufStart.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
        var pfad = $"{LaeufeOrdner}/{stempel}_{(_kostenlauf ? "kosten" : "messlauf")}.md";
        using (var f = Godot.FileAccess.Open(pfad, Godot.FileAccess.ModeFlags.Write))
        {
            f.StoreString("TABELLE\t" + (alle.Count > 0 ? TabellenZeile(alle) : "ohne Ergebnis") + "\n" + text);
        }
        // wie bisher: letzter Lauf zusaetzlich als bericht_godotprobe.md
        using (var f = Godot.FileAccess.Open("user://bericht_godotprobe.md", Godot.FileAccess.ModeFlags.Write))
        {
            f.StoreString(text);
        }
        return ProjectSettings.GlobalizePath(pfad);
    }

    private static string GesendetBis() =>
        Godot.FileAccess.FileExists(GesendetDatei) ? Godot.FileAccess.GetFileAsString(GesendetDatei).Trim() : "";

    /// <summary>Gespeicherte Laeufe, die noch nicht gesendet sind, neuester zuerst (Name beginnt mit dem Zeitstempel).</summary>
    private static List<string> LaeufeOffen()
    {
        var bis = GesendetBis();
        var namen = DirAccess.GetFilesAt(LaeufeOrdner);
        return namen.Where(n => n.EndsWith(".md", StringComparison.Ordinal) && string.CompareOrdinal(n, bis) > 0)
            .OrderByDescending(n => n, StringComparer.Ordinal).ToList();
    }

    private static void GesendetMerken(string neuester)
    {
        if (neuester.Length == 0)
        {
            return;
        }
        using var f = Godot.FileAccess.Open(GesendetDatei, Godot.FileAccess.ModeFlags.Write);
        f.StoreString(neuester);
    }

    /// <summary>Bericht aus allen offenen Laeufen (neuester zuerst, Kurztabelle oben); ohne gespeicherten Lauf der Stand
    /// jetzt. Rueckgabe: Text und Name des neuesten Laufs (fuer "gesendet bis").</summary>
    private (string Text, string Neuester) BerichtAlle()
    {
        var offen = LaeufeOffen();
        if (offen.Count == 0)
        {
            return ("Keine gespeicherten Läufe seit dem letzten Senden; Stand jetzt:\n" + BerichtText(), "");
        }
        var s = new StringBuilder();
        s.Append("Godot-Probe Stadt 1 - Bericht mit allen Laeufen seit dem letzten Senden (").Append(offen.Count).Append(", neuester zuerst)\n");
        s.Append("Gesendet: ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append('\n');
        s.Append("Geraet: ").Append(OS.GetModelName()).Append(", Grafikchip: ").Append(RenderingServer.GetVideoAdapterName()).Append('\n');
        s.Append("\nKurztabelle (je Lauf; GPU hoechste Mitte / hoechste 95 %; 3D ohne Bedienelemente):\n");
        s.Append(TabellenKopf).Append('\n');
        var texte = new List<(string Name, string Text)>();
        foreach (var n in offen)
        {
            var inhalt = Godot.FileAccess.GetFileAsString($"{LaeufeOrdner}/{n}");
            var zeilenEnde = inhalt.IndexOf('\n', StringComparison.Ordinal);
            var kopf = zeilenEnde > 0 ? inhalt[..zeilenEnde] : inhalt;
            s.Append(kopf.StartsWith("TABELLE\t", StringComparison.Ordinal) ? kopf["TABELLE\t".Length..] : n).Append('\n');
            texte.Add((n, zeilenEnde > 0 ? inhalt[(zeilenEnde + 1)..] : ""));
        }
        var k = 1;
        foreach (var (name, text) in texte)
        {
            s.Append("\n=== Lauf ").Append(k++).Append(" von ").Append(texte.Count).Append(": ").Append(name).Append(" ===\n").Append(text);
        }
        return (s.ToString(), offen[0]);
    }

    /// <summary>Schreibt den Renderer fuer den naechsten Start (user://renderer.cfg); Rueckgabe: neuer Renderer.</summary>
    private static string RendererFuerNaechstenStart()
    {
        var neu = RenderingServer.GetCurrentRenderingMethod() == "mobile" ? "gl_compatibility" : "mobile";
        var cfg = new ConfigFile();
        cfg.Load("user://renderer.cfg");
        cfg.SetValue("rendering", "renderer/rendering_method", neu);
        cfg.SetValue("rendering", "renderer/rendering_method.mobile", neu);
        cfg.Save("user://renderer.cfg");
        return neu;
    }

    /// <summary>Messlauf aus der Startzeile (CI, Emulator-Probe GP-09): danach ggf. Renderer wechseln, Gesamtbericht als
    /// Datei schreiben (ohne Senden), ende.txt fuer die Android-Activity, beenden.</summary>
    private void MesslaufBeendetAusStartzeile()
    {
        if (!Arg("--messlauf"))
        {
            return;
        }
        if (Arg("--renderer-danach"))
        {
            GD.Print("GPBERICHT renderer_naechster_start " + RendererFuerNaechstenStart());
        }
        if (Arg("--bericht-datei"))
        {
            var (text, _) = BerichtAlle();
            using (var f = Godot.FileAccess.Open("user://bericht_alle.md", Godot.FileAccess.ModeFlags.Write))
            {
                f.StoreString(text);
            }
            GD.Print("GPBERICHT bericht laeufe=" + LaeufeOffen().Count + " datei=" + ProjectSettings.GlobalizePath("user://bericht_alle.md"));
            foreach (var z in text.Split('\n').Where(z => z.Contains(" | ", StringComparison.Ordinal) || z.StartsWith("=== Lauf", StringComparison.Ordinal) || z.StartsWith("Renderer: ", StringComparison.Ordinal)))
            {
                GD.Print("GPBERICHT zeile " + z);
            }
        }
        if (Arg("--ende-datei"))
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(OS.GetUserDataDir(), "ende.txt"), "messlauf");
        }
        GD.Print(_letzterBericht);
        GetTree().Quit();
    }
}
