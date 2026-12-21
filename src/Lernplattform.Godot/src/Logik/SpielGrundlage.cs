using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 2 Welle 1 (Weisungen GP-57/GP-58, Kurzplan GP-44 Punkt A1): das Rezept, nach dem App und Godot-Teil die Spielinhalte
/// und die Stadt bauen, an EINER Stelle. Die App (<c>SpielStart</c>) und der Godot-Teil (<c>SpielAnbindung</c>) rufen dieselben
/// Methoden; damit spielt der Godot-Teil mit genau denselben Inhalten, Orten, Quests und Moebeln wie das bisherige Spiel
/// (gleiche Ereignisse, gleiche Fingerabdruecke). Ohne Godot und ohne Avalonia (die Datei wird in App, Godot-Teil und Tests
/// eingebunden). Alle Quelldateien liest <c>lesen</c> aus dem jeweiligen Programm (eingebettet, gleiche Namen).
/// </summary>
public static class SpielGrundlage
{
    private static byte[] Muss(Func<string, byte[]?> lesen, string pfad) => lesen(pfad) ?? throw new FileNotFoundException(pfad);

    /// <summary>
    /// Spielinhalt zur Stadt-Fassung (wie bisher <c>SpielStart.InhaltLaden</c>): Karte (orte) aus der Fassung, Spieldaten aus
    /// <c>inhalte/spiel/</c>, Projektarbeiten <paramref name="projekte"/> (null = ohne Lernteil), neue Moebel aus
    /// geschaefte.json, breite Grundrisse und die im Werkzeug geaenderten Raeume.
    /// </summary>
    public static PyObjekt Inhalt(Func<string, byte[]?> lesen, StadtFassung fassung, GrundrisseBreit.Daten breit, object? projekte)
    {
        var karte = PythonJson.Utf8(PythonJson.Standard(fassung.Karte));
        var inhalt = SpielInhalt.Laden(name => name == "orte" ? karte : lesen("inhalte/spiel/" + name + ".json"), projekte);
        // Phase 12 Welle 1: die Moebel nur der C#-Linie (geschaefte.json moebel_neu, z. B. die vier Kleiderschraenke)
        // Welle A 1.2.0 (Weisung P12-334): breite Grundrisse als Daten, Spiel-Kern und Innenraum lesen genau diese
        var mitMoebeln = Geschaefte.NeueMoebelEinfuegen(inhalt, Py.Lesen(Muss(lesen, "inhalte_csharp/spiel/geschaefte.json")) as PyObjekt);
        // Welle A 1.10.0 (Weisungen P12-380 bis P12-382): die im Werkzeug geaenderten Raeume des Spiels nach den breiten Grundrissen
        return SpielRaumErsatz.Inhalt(GrundrisseBreit.Einsetzen(mitMoebeln, GrundrisseBreit.Inhalt, breit), fassung);
    }

    /// <summary>Die breiten Grundrisse als Daten (wie <c>SpielStart.Breit</c>).</summary>
    public static GrundrisseBreit.Daten Breit(Func<string, byte[]?> lesen) => GrundrisseBreit.Lesen(lesen);

    /// <summary>
    /// Die geltende Stadt-Fassung (aktiv.json) mit breiten Grundrissen und geaenderten Raeumen (wie <c>SpielStart.Fassung</c>,
    /// ohne die Pruefung der verbauten Katalog-Stuecke, die macht die App und der Bau).
    /// </summary>
    public static StadtFassung Fassung(Func<string, byte[]?> lesen, GrundrisseBreit.Daten breit) =>
        SpielRaumErsatz.Fassung(GrundrisseBreit.Fassung(AktiveFassung.Laden(lesen), breit));

    /// <summary>
    /// Die Lerninhalte des Spiels, wie die App sie dem Spiel gibt, wenn das Paket lernen_si fehlt (<c>Zustand.SpielInhalte</c>:
    /// die ganze Kopie der bisherigen Inhalte aus dem Programm; mit Paket sind es dieselben Eintraege, "Spiel wie heute").
    /// </summary>
    public static Lerninhalte Lernen(Func<string, byte[]?> lesen) =>
        Lerninhalte.Laden(n => lesen("inhalte/" + n + ".json") ?? throw new FileNotFoundException("inhalte/" + n + ".json fehlt im Programm"));

    /// <summary>Die Vorlagen der Firmenprojekte (inhalte/projektarbeiten.json) als Spieldaten (wie <c>Zustand.SpielVorlagen</c>).</summary>
    public static List<object?> Projekte(Func<string, byte[]?> lesen) =>
        Lerninhalte.LadeListe(Muss(lesen, "inhalte/projektarbeiten.json"), "projektarbeiten").Select(p => Py.AusKnoten(p)).ToList();

    /// <summary>Alles, was eine Spielsitzung ausser dem Spielstand braucht.</summary>
    public sealed record Daten(StadtFassung Fassung, Stadt Stadt, PyObjekt Innenraeume, Lerninhalte Lernen, PyObjekt? Geschaefte,
        PyObjekt? Feste, GrafikBibliothek? Grafik);

    /// <summary>
    /// A 1.67.0 (Weisung GU-45b Punkt 1 = a, Zugreise im Godot-Spiel): Stadt und Innenraeume aus der Stadt-Datei eines geladenen
    /// Pakets, mit derselben Pruefung wie die App (<c>SpielStart.AusPaketDatei</c>: Format, Pruefsumme, verbaute Stuecke, keine
    /// geaenderten Raeume des Spiels, breite Grundrisse) und als Paket-Stadt <paramref name="kennung"/> zu Stadt 1 (<c>AlsPaket</c>).
    /// Alles andere (Lerninhalte, Geschaefte, Feste, Grafik) wie <paramref name="haupt"/>. Ein Fehler ist eine Ausnahme mit Grund.
    /// </summary>
    public static Daten PaketStadt(Func<string, byte[]?> lesen, byte[] datei, string kennung, string name, Daten haupt)
    {
        var gelesen = StadtFassung.Lesen(datei);
        if (SpielRaumErsatz.Hat(gelesen.Stadtdaten))
        {
            throw new StadtbauFehler(["Räume des Spiels lassen sich nur in Stadt 1 ändern."]);
        }
        var funde = StadtbauPruefung.Verbaut(gelesen, haupt.Grafik);
        if (funde.Count > 0)
        {
            throw new StadtbauFehler(funde);
        }
        var breit = Breit(lesen);
        var fassung = GrundrisseBreit.Fassung(gelesen, breit);
        var inhalt = Inhalt(lesen, fassung, breit, Projekte(lesen));
        var stadt = fassung.StadtFuer(inhalt);
        stadt.AlsPaket(kennung, name, haupt.Stadt);
        return haupt with { Fassung = fassung, Stadt = stadt, Innenraeume = fassung.Innenraeume };
    }

    /// <summary>Godot-Teil: alle Teile in einem Zug (Grafik wie die App aus modelle.bin und dem Katalog der verbauten Stuecke).</summary>
    public static Daten Laden(Func<string, byte[]?> lesen)
    {
        var breit = Breit(lesen);
        var fassung = Fassung(lesen, breit);
        var lernen = Lernen(lesen);
        var inhalt = Inhalt(lesen, fassung, breit, Projekte(lesen));
        var stadt = fassung.StadtFuer(inhalt);
        var grafik = GrafikBibliothek.Laden(Muss(lesen, "inhalte_csharp/grafik/modelle.bin"),
                Encoding.UTF8.GetString(Muss(lesen, "inhalte_csharp/grafik/modelle.json")),
                Encoding.UTF8.GetString(Muss(lesen, "inhalte_csharp/grafik/zuordnung.json")))
            .Mit(GrafikBibliothek.KatalogLaden(Muss(lesen, "inhalte_csharp/grafik/katalog_verbaut.bin"),
                Encoding.UTF8.GetString(Muss(lesen, "inhalte_csharp/grafik/katalog_verbaut.json"))));
        return new Daten(fassung, stadt, fassung.Innenraeume, lernen,
            Py.Lesen(Muss(lesen, "inhalte_csharp/spiel/geschaefte.json")) as PyObjekt,
            Py.Lesen(Muss(lesen, "inhalte_csharp/spiel/festzeiten.json")) as PyObjekt, grafik);
    }
}
