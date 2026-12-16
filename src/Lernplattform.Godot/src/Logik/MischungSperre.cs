// A 1.65.0 (Weisung P12-958 Pflicht, P12-961 Frage 3 = a): Sperrliste der gemischten Kleidung aus dem Bericht der Mischungs-Pruefung
// (figuren/mischung_pruefung.json, Werkzeug-Lauf --mischungen-pruefen). Eine Kombination ist gesperrt, wenn sie eine rote Zeile hat, die
// nicht gedeckt ist. Gedeckt heisst: dieselbe Zeile mit einem ihrer Quell-Outfits (Oberteil, Unterteil oder Schuhe) statt der Kombination
// ist von der befristeten Liste figuren/bekannt_rot.json gedeckt (gleicher Fehler, keine Kennzahl groesser; die Liste waechst nie), bei
// "Fremder Stoff am Bund" (gibt es nur in der Mischungs-Pruefung) von der Zeile des ganzen Quell-Outfits im selben Bericht.
// Der Unit-Test vergleicht das Ergebnis mit Kleidungsteile.Sperrliste (Core).
using System.Text.RegularExpressions;

namespace Lernplattform.GodotTeil;

public static class MischungSperre
{
    public const string Datei = "mischung_pruefung.json";

    /// <summary>Grund fuer den Spieler je Art der roten Zeile (Anfang der Zeile), in dieser Reihenfolge gesucht.</summary>
    public static readonly IReadOnlyList<(string Anfang, string Grund)> Gruende =
    [
        ("Fremder Stoff am Bund", "die Hose sticht am Bund durch"),
        ("Fremde Farbe im Oberteil", "das Unterteil sticht durch das Oberteil"),
        ("Radlerhose sichtbar", "die Radlerhose ist zu sehen"),
        ("Saum gezackt", "ein Saum ist gezackt"),
        ("Haut am Knoechel", "zwischen Hose und Schuh ist Haut zu sehen"),
        ("Haut ", "die Haut passt nicht zur Kleidung"),
        ("Durchblick", "die Kleidung hat ein Loch"),
        ("Fernfassung", "die Figur ist von weitem zu fein"),
        ("Gegenprobe", "die Prüfung wirkt hier nicht"),
    ];

    private static readonly Regex Kombi = new(@" (mann|frau) ([a-z_]+\+[a-z_]+\+[a-z_]+)(?=:| |$)", RegexOptions.CultureInvariant);

    /// <summary>Gesperrte Kombinationen ("koerper kennung") mit Grund (Gruende durch Komma getrennt, Reihenfolge der Zeilen).</summary>
    public static SortedDictionary<string, string> Berechnen(IReadOnlyList<string> rot, IReadOnlyList<string> bekannt)
    {
        var ganz = rot.Where(r => r.StartsWith("Fremder Stoff am Bund ", StringComparison.Ordinal) && !Kombi.IsMatch(BekanntRot.Schluessel(r))).ToList();
        var gruende = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var r in rot)
        {
            var m = Kombi.Match(BekanntRot.Schluessel(r));
            if (!m.Success) { continue; }
            var (k, kl) = (m.Groups[1].Value, m.Groups[2].Value);
            var gedeckt = kl.Split('+').Distinct().Any(quelle =>
            {
                var r2 = r.Replace($"{k} {kl}", $"{k} {quelle}", StringComparison.Ordinal);
                return bekannt.Any(e => BekanntRot.Deckt(e, r2)) || ganz.Any(e => BekanntRot.Deckt(e, r2));
            });
            if (gedeckt) { continue; }
            var grund = Gruende.First(g => r.StartsWith(g.Anfang, StringComparison.Ordinal)).Grund;
            var liste = gruende.TryGetValue($"{k} {kl}", out var l) ? l : gruende[$"{k} {kl}"] = [];
            if (!liste.Contains(grund)) { liste.Add(grund); }
        }
        return new SortedDictionary<string, string>(gruende.ToDictionary(x => x.Key, x => string.Join(", ", x.Value)), StringComparer.Ordinal);
    }
}
