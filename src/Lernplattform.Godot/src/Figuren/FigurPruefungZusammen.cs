// Weisung L-67 M4 (Nico 16.12.2026): die Figurpruefung laeuft in godot_spiel auf 3 Rechnern als Teilpruefungen
// (--figuren-pruefen <teil.json> --teil <abschnitte>, gleiche Pruefungen und Grenzen je Teil). Dieser Schritt setzt aus den
// Teilberichten den vollen Bericht zusammen (bytegleich dem der vollen Pruefung, der Schritt vergleicht ihn mit
// figuren/pruefung.json) und schreibt genau eine FIGUREN-Zeile fuer alle Teile zusammen (gleiche Rechnung mit bekannt_rot.json
// wie FigurPruefung.Abschluss). Rot (Rueckgabe 1) auch, wenn ein Abschnitt in keinem oder in mehr als einem Teil lief, ein Teil
// nur einen Teil der Kleidungen pruefte oder die Teile verschiedene Dateien (Pruefsummen) oder Bewegungen sahen.
//   -- --figuren-zusammen <bericht.json> <teil1.json> <teil2.json> ...
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurPruefungZusammen
{
    // Bloecke ohne eigenen Abschnitt; sie laufen im Teil "kern" (FigurPruefung.KernKoerper)
    private static readonly HashSet<string> Kern = ["figuren", "durchstich", "gegenprobe", "gegenprobe_durchblick"];

    // schreibt FigurPruefung.Abschluss selbst
    private static readonly HashSet<string> Schluss = ["rot_je", "teil", "rot", "rot_ungedeckt", "ergebnis"];

    private sealed record Teil(string Datei, string Kopf, List<(string Name, string Text)> Eintraege, HashSet<string> Abschnitte, List<(string Name, List<string> Rot)> RotJe);

    /// <summary>Oberste Eintraege des Berichts: jede Zeile, die mit einem Anfuehrungszeichen beginnt, beginnt einen Eintrag.</summary>
    internal static (string Kopf, List<(string Name, string Text)> Eintraege) Zerlegen(string text)
    {
        var zeilen = text.Split('\n');
        var kopf = new StringBuilder();
        var liste = new List<(string, StringBuilder)>();
        for (var i = 0; i < zeilen.Length; i++)
        {
            var z = zeilen[i] + (i < zeilen.Length - 1 ? "\n" : "");
            if (z.StartsWith('"')) { liste.Add((z[1..z.IndexOf('"', 1)], new StringBuilder(z))); }
            else if (liste.Count == 0) { kopf.Append(z); }
            else { liste[^1].Item2.Append(z); }
        }
        static string Ohne(string s) => s.EndsWith(",\n", StringComparison.Ordinal) ? s[..^2] : s;
        return (Ohne(kopf.ToString()), [.. liste.Select(x => (x.Item1, Ohne(x.Item2.ToString())))]);
    }

    /// <summary>Die Zeilen eines Eintrags "name":[\n {..},\n {..}] ohne Klammern und Trennkomma.</summary>
    internal static List<string> Zeilen(string eintrag)
    {
        var innen = eintrag[(eintrag.IndexOf('[') + 1)..eintrag.LastIndexOf(']')];
        return [.. innen.Split('\n').Where(z => z.Length > 0).Select(z => z.EndsWith("},", StringComparison.Ordinal) ? z[..^1] : z)];
    }

    private static JsonElement Wert(string eintrag) => JsonDocument.Parse(eintrag[(eintrag.IndexOf(':') + 1)..]).RootElement;

    private static Teil Lesen(string datei)
    {
        var (kopf, eintraege) = Zerlegen(File.ReadAllText(datei));
        var teil = eintraege.FirstOrDefault(x => x.Name == "teil").Text ?? throw new InvalidDataException($"{datei}: kein Teilbericht (Eintrag teil fehlt)");
        var t = Wert(teil).GetString()!.Split(" | ");
        if (t.Length != 2 || t[1] != "alle") { throw new InvalidDataException($"{datei}: Teil prueft nicht alle Kleidungen ({t.Last()})"); }
        var abschnitte = new HashSet<string>(t[0].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), StringComparer.Ordinal);
        var rotJe = Wert(eintraege.First(x => x.Name == "rot_je").Text).EnumerateArray()
            .Select(e => (e[0].GetString()!, e[1].EnumerateArray().Select(r => r.GetString()!).ToList())).ToList();
        return new Teil(datei, kopf, eintraege, abschnitte, rotJe);
    }

    /// <summary>Zu welchem gewaehlten Abschnitt gehoert ein Abschnitt der roten Zeilen bzw. ein Eintrag des Berichts (null = in jedem Teil gleich).</summary>
    private static string? Besitzer(string name, IReadOnlyCollection<string> abschnitte) =>
        name == "kern_2" || Kern.Contains(name) ? "kern" : abschnitte.Contains(name) ? name : null;

    public static bool Ausfuehren(string bericht, IReadOnlyList<string> dateien)
    {
        var teile = dateien.Select(Lesen).ToList();
        var namen = teile[0].RotJe.Select(x => x.Name).ToList();
        var fehler = new List<string>();
        foreach (var t in teile.Where(t => !t.RotJe.Select(x => x.Name).SequenceEqual(namen)))
        {
            fehler.Add($"{t.Datei}: andere Abschnitte ({string.Join(",", t.RotJe.Select(x => x.Name))})");
        }
        var waehlbar = namen.Select(n => Besitzer(n, namen)!).Distinct().ToList();
        foreach (var t in teile)
        {
            foreach (var a in t.Abschnitte.Where(a => !waehlbar.Contains(a))) { fehler.Add($"{t.Datei}: unbekannter Abschnitt {a}"); }
        }
        var wer = new Dictionary<string, Teil>(StringComparer.Ordinal);
        foreach (var a in waehlbar)
        {
            var bei = teile.Where(t => t.Abschnitte.Contains(a)).ToList();
            if (bei.Count != 1) { fehler.Add($"Abschnitt {a} in {bei.Count} Teilen (soll genau 1)"); }
            else { wer[a] = bei[0]; }
        }
        // Eintraege in der Reihenfolge der Teile (ein Eintrag wie naht steht nur im Teil, der ihn waehlte)
        var reihe = new List<string>();
        foreach (var t in teile)
        {
            var vorher = -1;
            foreach (var (n, _) in t.Eintraege)
            {
                var i = reihe.IndexOf(n);
                if (i < 0) { reihe.Insert(vorher + 1, n); i = vorher + 1; }
                vorher = i;
            }
        }
        var sb = new StringBuilder(teile[0].Kopf);
        foreach (var n in reihe.Where(n => !Schluss.Contains(n)))
        {
            var b = Besitzer(n, namen);
            string? text;
            if (n == "durchstich_arm")
            {
                // je Koerper ein Teil: die Zeilen der Teile in der Reihenfolge der Koerper aneinander
                var zeilen = new List<string>();
                foreach (var a in namen.Where(x => x.StartsWith("arm_", StringComparison.Ordinal)))
                {
                    var t0 = wer.GetValueOrDefault(a)?.Eintraege.FirstOrDefault(x => x.Name == n).Text;
                    if (t0 is null) { fehler.Add($"Eintrag {n} fehlt im Teil von {a}"); continue; }
                    zeilen.AddRange(Zeilen(t0));
                }
                text = $"\"{n}\":[" + string.Join(",", zeilen.Select(z => "\n" + z)) + "]";
            }
            else if (b is null)
            {
                var texte = teile.Select(t => t.Eintraege.FirstOrDefault(x => x.Name == n).Text).Distinct().ToList();
                if (texte.Count != 1 || texte[0] is null) { fehler.Add($"Eintrag {n} in den Teilen verschieden oder fehlt (Dateien, Bewegungen)"); }
                text = texte[0];
            }
            else
            {
                text = wer.TryGetValue(b, out var t) ? t.Eintraege.FirstOrDefault(x => x.Name == n).Text : null;
                if (text is null) { fehler.Add($"Eintrag {n} fehlt im Teil von {b}"); }
            }
            if (text is not null) { sb.Append(",\n").Append(text); }
        }
        if (teile.Select(t => t.Kopf).Distinct().Count() != 1) { fehler.Add("Kopf der Teilberichte verschieden"); }
        foreach (var f in fehler) { GD.PrintErr("FIGUREN ZUSAMMEN FEHLER " + f); }
        if (fehler.Count > 0)
        {
            GD.Print($"FIGUREN ROT (Zusammensetzen: {fehler.Count} Fehler)");
            return false;
        }
        // rote Zeilen in der Reihenfolge der vollen Pruefung; wie dort zaehlt die Naht-Pruefung (nach der Rechnung mit der Liste)
        // nicht zu rot_ungedeckt
        var rot = new List<string>();
        foreach (var n in namen)
        {
            var seg = wer[Besitzer(n, namen)!].RotJe.First(x => x.Name == n).Rot;
            rot.AddRange(seg);
        }
        var bekannt = Lernplattform.GodotTeil.BekanntRot.Laden(ProjectSettings.GlobalizePath($"res://{FigurTabelle.Ordner}/" + Lernplattform.GodotTeil.BekanntRot.Datei));
        GD.Print($"FIGURPRUEFUNG zusammen: {teile.Count} Teile ({string.Join(" / ", teile.Select(t => string.Join(",", t.Abschnitte.Order(StringComparer.Ordinal))))})");
        return FigurPruefung.Abschluss(sb, rot, bekannt, null, null, bericht);
    }
}
