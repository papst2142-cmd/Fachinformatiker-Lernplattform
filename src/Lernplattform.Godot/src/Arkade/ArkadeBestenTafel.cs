using Godot;
using Lernplattform.GodotTeil;
using FileAccess = Godot.FileAccess;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Weisung ARK-39: die Bestenliste als Tabelle, in allen Arkade-Spielen gleich (Platz, Name, Zeit oder Punkte, Tag). Eigene Zeilen leuchten
/// tuerkis, die gerade erspielte ist dazu markiert; erfundene Plaetze sind hell. Die Schrift kommt vom Spiel (Thema des Elternteils), die
/// Groesse gibt es mit. Ist nur ein Gitter: das Spiel setzt es in seine Tafel (Ergebnis, Einsatzbuch, spaeter der Automat in der Halle).
/// </summary>
public sealed partial class ArkadeBestenTafel : GridContainer
{
    public static readonly Color Eigen = new("2fd6c8"), Erfunden = new("e8ecf4"), Freund = new("ffc861"), Leise = new("9aa3b5");

    public ArkadeBestenTafel()
    {
        Columns = 4;
        AddThemeConstantOverride("h_separation", 28);
        AddThemeConstantOverride("v_separation", 2);
    }

    /// <summary>Alle Texte der Tabelle zeilenweise (fuer die Probe und die Tests der Bilder).</summary>
    public IReadOnlyList<string> Zeilen { get; private set; } = [];

    /// <param name="neu">Platz der gerade erspielten Zeile (1 bis 10), 0 = keine.</param>
    public void Fuellen(ArkadeBestenliste liste, int schrift, int neu = 0)
    {
        foreach (var alt in GetChildren())
        {
            RemoveChild(alt);
            alt.QueueFree();
        }
        List<string> zeilen = [];
        // Punkte-Spiele zeigen die Zeit dazu, sobald eine Zeile eine hat (Weisung ARK-43)
        var mitZeit = liste.Wertung == ArkadeWertung.Punkte && liste.Eintraege.Any(e => e.Zeit > 0);
        Columns = mitZeit ? 5 : 4;
        Zeile(mitZeit ? ["Platz", "Name", "Punkte", "Zeit", "Tag"] : ["Platz", "Name", liste.Wertung == ArkadeWertung.Zeit ? "Zeit" : "Punkte", "Tag"], Leise, false);
        for (var i = 0; i < liste.Eintraege.Count; i++)
        {
            var e = liste.Eintraege[i];
            var farbe = e.Eigen ? Eigen : e.Herkunft.StartsWith(ArkadeBestenliste.FreundVorsilbe, StringComparison.Ordinal) ? Freund : Erfunden;
            var wert = ArkadeBestenliste.Text(e.Wert, liste.Wertung);
            Zeile(mitZeit ? [$"{i + 1}.", e.Name, wert, e.Zeit > 0 ? ArkadeBestenliste.Text(e.Zeit, ArkadeWertung.Zeit) : "", Tag(e.Datum)] : [$"{i + 1}.", e.Name, wert, Tag(e.Datum)], farbe, i + 1 == neu);
        }
        Zeilen = zeilen;

        void Zeile(string[] spalten, Color farbe, bool fett)
        {
            zeilen.Add(string.Join(" | ", spalten));
            for (var s = 0; s < spalten.Length; s++)
            {
                var l = new Label { Text = spalten[s], HorizontalAlignment = s is 0 or 2 || (s == 3 && spalten.Length == 5) ? HorizontalAlignment.Right : HorizontalAlignment.Left };
                l.SizeFlagsHorizontal = s == 1 ? SizeFlags.ExpandFill : SizeFlags.ShrinkBegin;
                l.AddThemeFontSizeOverride("font_size", schrift);
                l.AddThemeColorOverride("font_color", farbe);
                if (fett)
                {
                    l.AddThemeColorOverride("font_outline_color", farbe with { A = 0.45f });
                    l.AddThemeConstantOverride("outline_size", Math.Max(2, schrift / 8));
                }
                AddChild(l);
            }
        }
    }

    /// <summary>Tag als 25.12.2026; erfundene Plaetze haben keinen.</summary>
    private static string Tag(string datum) =>
        DateOnly.TryParseExact(datum, "yyyy-MM-dd", out var d) ? d.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture) : "";

    /// <summary>Heutiges Datum fuer <see cref="ArkadeBestenliste.Eintragen"/>.</summary>
    public static string Heute() => DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Liest den Stand aus dem Speicherort des Spiels (fehlt die Datei: leer).</summary>
    public static ArkadeBestenstand Laden(ArkadeKontext k) =>
        FileAccess.FileExists(k.Speicherort + ArkadeBestenstand.Datei) ? ArkadeBestenstand.Lesen(FileAccess.GetFileAsString(k.Speicherort + ArkadeBestenstand.Datei)) : new();

    /// <summary>Schreibt den Stand sicher (erst daneben, dann tauschen); eine Datei aus einer neueren Fassung bleibt unangetastet.</summary>
    public static bool Speichern(ArkadeKontext k, ArkadeBestenstand stand)
    {
        if (stand.Neuer)
        {
            k.Protokoll?.Invoke("Bestenliste: Datei aus einer neueren Fassung, wird nicht ueberschrieben");
            return false;
        }
        DirAccess.MakeDirRecursiveAbsolute(k.Speicherort);
        var ziel = k.Speicherort + ArkadeBestenstand.Datei;
        using (var f = FileAccess.Open(ziel + ".neu", FileAccess.ModeFlags.Write))
        {
            if (f is null || !f.StoreString(stand.Schreiben()))
            {
                k.Protokoll?.Invoke("Speichern ging nicht: " + ArkadeBestenstand.Datei);
                return false;
            }
        }
        return DirAccess.RenameAbsolute(ziel + ".neu", ziel) == Error.Ok;
    }
}
