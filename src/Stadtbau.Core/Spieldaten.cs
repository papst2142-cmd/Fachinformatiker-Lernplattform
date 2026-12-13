using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Stadtbau.Core;

/// <summary>
/// Was das Werkzeug aus dem Spiel braucht, ueber dieselbe Lesefunktion wie das Spiel (eingebettete Dateien der
/// Lernplattform; in Tests die Dateien des Repos): die geltende Fassung von Stadt 1, die Spielinhalte mit ihrer Karte,
/// das Sortiment (geschaefte.json) und die CC0-Modelle. So zeigt das Werkzeug nie andere Zahlen als das Spiel.
/// </summary>
public sealed class Spieldaten
{
    public required StadtFassung Fassung { get; init; }

    public required PyObjekt Inhalt { get; init; }

    public required Geschaefte Geschaefte { get; init; }

    public required GrafikBibliothek? Grafik { get; init; }

    /// <summary>Fest-Deko (festzeiten.json) fuer die 3D-Ansicht, null = ohne.</summary>
    public PyObjekt? Feste { get; init; }

    /// <summary>
    /// Welle A 1.62.0 (P12-883/884): die Ersatzstuecke der Bettmasse (<see cref="BettMasse.Datei"/>); damit bekommen auch
    /// Grundrisse aus aelteren Projekten (bearbeitete Orte und ihr Verlauf) die neuen Betten, wenn der alte Wert passt.
    /// </summary>
    public GrundrisseBreit.Daten Betten { get; init; } = GrundrisseBreit.Daten.Leer;

    /// <summary>Orte mit bearbeitbarem Innenraum (Geschaefte und Schalter).</summary>
    public IReadOnlyList<string> Orte => InnenGrundriss.Orte(Fassung.Innenraeume);

    /// <summary>
    /// Grundlage bis S 0.77.0 (W4b, Weisung P12-228): Fassung 0 von Stadt 1. Projekte darauf bleiben lesbar (sie merken sich ihre
    /// Basis-Nummer, <see cref="Spieldatenvorrat"/>); die Tests des Werkzeugs bauen weiter darauf (feste Zaehlwerte).
    /// </summary>
    public const long FruehereBasis = 0;

    /// <summary>
    /// Spieldaten ueber <paramref name="lesen"/>. S 0.78.0 (Nico 03.12.2026 19:56 MEZ, Weisung P12-612: „sie soll immer die
    /// aktuellste Fassung zum bearbeiten drinnen haben“): ohne <paramref name="basis"/> baut das Werkzeug auf der Fassung von
    /// Stadt 1 auf, die das Spiel zeigt (aktiv.json); mit <paramref name="basis"/> genau auf dieser Fassung (aeltere Projekte).
    /// </summary>
    public static Spieldaten Laden(Func<string, byte[]?> lesen, long? basis = null)
    {
        // Welle A 1.2.0 (Weisung P12-333/334): das Werkzeug liest dieselben breiten Grundrisse wie das Spiel (Werkzeug = Spiel)
        var breit = GrundrisseBreit.Lesen(lesen);
        var fassung = GrundrisseBreit.Fassung(AktiveFassung.LadenNummer(lesen, basis ?? AktiveFassung.AktiveNummer(lesen)), breit);
        var karte = PythonJson.Utf8(PythonJson.Standard(fassung.Karte));
        var daten = Py.Lesen(lesen("inhalte_csharp/spiel/geschaefte.json") ?? throw new FileNotFoundException("geschaefte.json")) as PyObjekt
            ?? throw new InvalidDataException("geschaefte.json ist kein Objekt");
        var inhalt = GrundrisseBreit.Einsetzen(Geschaefte.NeueMoebelEinfuegen(SpielInhalt.Laden(name => name == "orte" ? karte : lesen("inhalte/spiel/" + name + ".json"), null), daten),
            GrundrisseBreit.Inhalt, breit);
        GrafikBibliothek? grafik = null;
        if (lesen("inhalte_csharp/grafik/modelle.bin") is { } bin && lesen("inhalte_csharp/grafik/modelle.json") is { } mj && lesen("inhalte_csharp/grafik/zuordnung.json") is { } zj)
        {
            grafik = GrafikBibliothek.Laden(bin, System.Text.Encoding.UTF8.GetString(mj), System.Text.Encoding.UTF8.GetString(zj));
            // Phase 13 Welle 4a: wie im Spiel dazu die mitgelieferten Stuecke aus dem Katalog (katalog_verbaut.bin)
            if (lesen("inhalte_csharp/grafik/katalog_verbaut.bin") is { } kb && lesen("inhalte_csharp/grafik/katalog_verbaut.json") is { } kj)
            {
                grafik = grafik.Mit(GrafikBibliothek.KatalogLaden(kb, System.Text.Encoding.UTF8.GetString(kj)));
            }
        }
        var feste = lesen("inhalte_csharp/spiel/festzeiten.json") is { } fz ? Py.Lesen(fz) as PyObjekt : null;
        return new Spieldaten { Fassung = fassung, Inhalt = inhalt, Geschaefte = new Geschaefte(inhalt, daten), Grafik = grafik, Feste = feste, Betten = GrundrisseBreit.Lesen(lesen(BettMasse.Datei)) };
    }

    /// <summary>Name eines Orts fuer die Anzeige (Karte der Fassung, sonst die Kennung).</summary>
    public string OrtName(string ort)
    {
        if (Fassung.Stadtdaten["neue_orte"] is List<object?> neue)
        {
            foreach (var o in neue.OfType<PyObjekt>())
            {
                if (Py.Gleich(o["id"], ort) && o["name"] is string n)
                {
                    return n;
                }
            }
        }
        if (Fassung.Karte["orte"] is List<object?> orte)
        {
            foreach (var o in orte.OfType<PyObjekt>())
            {
                if (Py.Gleich(o["id"], ort) && o["name"] is string n)
                {
                    return n;
                }
            }
        }
        return ort;
    }

    /// <summary>Waren, die sich im Innenraum zuordnen lassen (Kennung wie in innenraeume.json "ware", Name).</summary>
    public List<(string Kennung, string Name)> Waren(string ort)
    {
        var liste = new List<(string, string)>();
        if (!Lernplattform.Core.Spiel.Geschaefte.Laeden.Contains(ort))
        {
            return liste;
        }
        var typen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var w in Geschaefte.Waren(ort))
        {
            if (w.Art == Lernplattform.Core.Spiel.Geschaefte.ArtMoebel)
            {
                liste.Add((w.Id, w.Name));
            }
            else if (w.Art == Lernplattform.Core.Spiel.Geschaefte.ArtTeil && typen.Add("teile:" + w.Typ))
            {
                liste.Add(("teile:" + w.Typ, Lernplattform.Core.Spiel.Geschaefte.TypName(w.Typ, Inhalt)));
            }
            else if (w.Art == Kleidung.Art && typen.Add(Kleidung.Art + ":" + w.Typ))
            {
                liste.Add((Kleidung.Art + ":" + w.Typ, Warennamen.Name(Geschaefte, ort, Kleidung.Art + ":" + w.Typ)));
            }
        }
        return liste;
    }
}
