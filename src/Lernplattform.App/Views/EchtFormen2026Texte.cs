using System.Text.RegularExpressions;
using Lernplattform.Core.Pruefung.Echt;

namespace Lernplattform.Views;

/// <summary>
/// Texte der neuen Antwortformen 2026 (Format 7: SQL, Netzplan, Tabellen-Formular, Achsen, Sequenz, Skizze), PC = Handy. Aus
/// <c>EchtFormen2026Teil.cs</c> herausgezogen, damit der Godot-Lernteil dieselben Texte nutzt (verlinkt, nicht kopiert).
/// </summary>
public static class EchtFormen2026Texte
{
    // SQL
    public const string SqlAnweisung = "SQL-Anweisung";
    public const string SqlPlatzhalter = "SELECT …";
    public const string SqlHinweis = "Eine Anweisung. Sie läuft auf einer Kopie der Tabellen aus der Anlage; Ihre Daten ändern sich dabei nie.";
    public const string SqlAusfuehren = "Abfrage ausführen";
    public const string SqlLeer = "Noch keine Anweisung.";
    public const string SqlFehler = "Fehler: ";
    public const string SqlGeaendert = " Zeile(n) geändert.";
    public const string SqlErgebnis = "Ergebnis (";
    public const string SqlErgebnisZeilen = " Zeilen)";

    // gemeinsam
    public const string Rueckgaengig = "Rückgängig";
    public const string Gewaehlt = "Gewählt";
    public const string Art = "Art";
    public const string Text = "Text";
    public const string Name = "Name";
    public const string Vorgegeben = " (vorgegeben)";

    // Netzplan
    public const string NetzplanName = "Ihr Netzplan";
    public const string NetzWaehlen = "Wählen und verschieben";
    public const string NetzPfeil = "Pfeil ziehen";
    public const string NetzKritisch = "Kritischer Pfad";
    public const string NetzHinweisPfeil = "Werkzeug „Pfeil ziehen“: vom Vorgänger zum Nachfolger ziehen oder beide nacheinander antippen. Ein vorhandener Pfeil wird dabei wieder entfernt.";
    public const string NetzHinweisKritisch = "Werkzeug „Kritischer Pfad“: tippen Sie die Vorgänge des kritischen Pfads an (noch einmal antippen nimmt ihn heraus).";
    public const string NetzHinweisWaehlen = "Werkzeug „Wählen und verschieben“: Vorgang antippen = Werte darunter eintragen, Vorgang ziehen = an eine freie Stelle verschieben.";
    public const string VorgangWaehlen = "Vorgang wählen";
    public const string VorgangAntippen = "Tippen Sie einen Vorgang im Bild an, um seine Werte einzutragen.";
    public const string Dauer = "  (Dauer ";
    public const string Vorgaenger = "Vorgänger:";
    public const string KommtNach = " kommt nach ";
    public const string AufKritischemPfad = "liegt auf dem kritischen Pfad";

    // Tabellen-Formular (relational)
    public const string RelHinweis = "Je Tabelle eine Karte: Attribute untereinander, Kästchen PK (Primärschlüssel) und FK (Fremdschlüssel); "
        + "bei FK die Tabelle wählen, auf die er zeigt.";
    public const string TabelleAnfuegen = "Tabelle anfügen";
    public const string SoVersteht = "So versteht das Programm Ihr Modell";
    public const string Tabelle = "Tabelle";
    public const string TabelleName = " Name";
    public const string Tabellenname = "Tabellenname";
    public const string AttributNr = " Attribut ";
    public const string Attribut = "Attribut";
    public const string Pk = "PK";
    public const string Fk = "FK";
    public const string Primaerschluessel = " Primärschlüssel";
    public const string Fremdschluessel = " Fremdschlüssel";
    public const string ZeigtAuf = " zeigt auf Tabelle";
    public const string TabelleWaehlen = "→ Tabelle wählen";
    public const string Weg = "✕";
    public const string Loeschen = " löschen";
    public const string AttributAnfuegen = "Attribut anfügen";
    public const string TabelleLoeschen = "Tabelle löschen";
    public const string RelHinweisVorsatz = "Hinweis: ";
    public const string RelLegende = "Unterstrichen = Primärschlüssel, ↑ = Fremdschlüssel.";

    // Achsen
    public static readonly IReadOnlyDictionary<string, string> ArtName = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["saeulen"] = "Säulen", ["linie"] = "Linie", ["balken"] = "Balken",
    };

    public const string ArtDesDiagramms = "Art des Diagramms";
    public const string BeschriftungX = "Beschriftung x-Achse";
    public const string BeschriftungY = "Beschriftung y-Achse";
    public const string XAchse = "x-Achse";
    public const string YAchse = "y-Achse";
    public const string Wert = " Wert";
    public const string DiagrammName = "Ihr Diagramm";
    public const string SoSiehtAus = "So sieht Ihr Diagramm aus";

    // Sequenz
    public static readonly IReadOnlyList<string> ArtNamen = ["Aufruf (synchron)", "Nachricht (asynchron)", "Antwort", "Erzeugen"];
    public static readonly IReadOnlyList<string> FragmentNamen = ["alt (Verzweigung)", "opt (optional)", "loop (Schleife)"];
    public static readonly IReadOnlyList<string> LebenslinieArten = ["Objekt (Kasten)", "Akteur (Strichmännchen)"];
    public const string SequenzName = "Ihr Sequenzdiagramm";
    public const string SequenzVorgabe = "Die Nachrichten 1 bis ";
    public const string SequenzVorgabeRest = " sind vorgegeben. Ihre Nachrichten kommen in der Reihenfolge von oben nach unten dazu.";
    public const string SeqWaehlen = "Wählen";
    public const string SeqNachricht = "Nachricht ziehen";
    public const string ArtNeueNachricht = "Art der neuen Nachricht";
    public const string SeqFragment = "Fragment aufziehen";
    public const string LebenslinieAnfuegen = "Lebenslinie anfügen";
    public const string SeqHinweisNachricht = "Werkzeug „Nachricht ziehen“: von der Lebenslinie des Absenders zur Lebenslinie des Empfängers ziehen oder beide nacheinander antippen; die Nachricht kommt unten dazu. Art in der Auswahl daneben.";
    public const string SeqHinweisFragment = "Werkzeug „Fragment aufziehen“: von der ersten bis zur letzten Nachricht ziehen, die das Fragment umfasst.";
    public const string SeqHinweisWaehlen = "Werkzeug „Wählen“: Nachricht oder Kopf einer Lebenslinie antippen, Angaben darunter ändern.";
    public const string NeueLebenslinie = ":Neu";
    public const string Nachricht = "Nachricht ";
    public const string Lebenslinie = "Lebenslinie ";
    public const string Fragment = "Fragment";
    public const string NichtsGewaehlt = "nichts gewählt";
    public const string NachrichtAnfuegen = "Nachricht anfügen";
    public const string NachrichtTextName = " Text";
    public const string NachrichtTextPlatzhalter = "Text, z. B. bestaetigung()";
    public const string NachrichtArtName = " Art";
    public const string NachOben = "Nach oben";
    public const string NachUnten = "Nach unten";
    public const string RichtungTauschen = "Richtung tauschen";
    public const string Loeschen2 = "Löschen";
    public const string LebenslinieName = "Lebenslinie Name";
    public const string LebenslinieTypPlatzhalter = ":Objekt oder Akteur";
    public const string LebenslinieArt = "Lebenslinie Art";
    public const string LebenslinieLoeschen = "Lebenslinie löschen";
    public const string FragmentUeber = "Fragment über Nachricht ";
    public const string Bis = " bis ";
    public const string FragmentArt = "Fragment Art";
    public const string FragmentBedingung = "Fragment Bedingung";
    public const string BedingungPlatzhalter = "[Bedingung]";
    public const string OhneSonst = "ohne sonst";
    public const string AbNachricht = "ab Nachricht ";
    public const string SonstTeilAb = "Sonst-Teil ab";
    public const string SonstBedingung = "Sonst-Bedingung";
    public const string SonstPlatzhalter = "[else]";
    public const string Bedingung = "Bedingung";
    public const string SonstTeil = "Sonst-Teil";
    public const string FragmentLoeschen = "Fragment löschen";

    // Skizze
    public const string SkizzeName = "Ihre Skizze";
    public const string SkizzeHinweis = "Skizzieren Sie mit Maus, Stift oder Finger. Beschriftungen dürfen Sie auch darunter schreiben.";
    public const string AllesLoeschen = "Alles löschen";
}

/// <summary>
/// Schreibweise der Pruefung fuer das relationale Modell lesen, je Zeile eine Tabelle <c>Tier(TierNr [PK], Name, HalterNr [FK Tierhalter])</c>
/// (aus <c>EchtRelationalTeil</c> herausgezogen, damit der Godot-Lernteil dieselbe Rechnung nutzt).
/// </summary>
public static partial class EchtRelationalSchreibweise
{
    [GeneratedRegex(@"^\s*([^\s(]+)\s*\((.*)\)\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex TabelleMuster();

    [GeneratedRegex(@"^\s*([^\s\[]+)\s*(?:\[([^\]]*)\])?\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex AttributMuster();

    /// <summary>Zeilen lesen; nicht lesbare Zeilen kommen in <paramref name="fehler"/>.</summary>
    public static IReadOnlyList<EchtRelTabelle> Lesen(string text, List<string> fehler)
    {
        var tabellen = new List<EchtRelTabelle>();
        foreach (var zeile in text.Split('\n').Select(z => z.Trim()).Where(z => z.Length > 0))
        {
            var m = TabelleMuster().Match(zeile);
            if (!m.Success)
            {
                fehler.Add("„" + zeile + "“ ist keine Tabelle (Name(Attribut, …))");
                continue;
            }
            var attribute = new List<EchtRelAttribut>();
            foreach (var teil in Regex.Split(m.Groups[2].Value, @",(?![^\[]*\])").Select(t => t.Trim()).Where(t => t.Length > 0))
            {
                var a = AttributMuster().Match(teil);
                if (!a.Success)
                {
                    fehler.Add("„" + teil + "“ in " + m.Groups[1].Value + " ist kein Attribut");
                    continue;
                }
                var marken = a.Groups[2].Value.Split(',').Select(x => x.Trim()).ToList();
                var fk = marken.FirstOrDefault(x => x.StartsWith("FK", StringComparison.OrdinalIgnoreCase)) is { } f ? f[2..].Trim() : "";
                attribute.Add(new EchtRelAttribut(a.Groups[1].Value, marken.Any(x => x.Equals("PK", StringComparison.OrdinalIgnoreCase)), fk));
            }
            tabellen.Add(new EchtRelTabelle(m.Groups[1].Value, attribute));
        }
        return tabellen;
    }
}
