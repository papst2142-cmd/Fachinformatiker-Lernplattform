using System.Globalization;
using Lernplattform.Core.Pruefung.Wiso2026;

namespace Lernplattform.Views;

/// <summary>Texte der WiSo-Ansicht im Format 2026 (PC = Handy).</summary>
public static class Wiso2026Texte
{
    public const string Titel = "AP2 · Wirtschafts- und Sozialkunde";
    public const string Hinweise = "Hinweise";
    public const string Aufgaben = "Aufgaben";
    public const string Bogen = "Lösungsbogen";
    public const string Anlage = "Gesetzesauszug";
    public const string Bild = "Bild";
    public const string Verbleibend = "verbleibend";
    public const string Abgeben = "Abgeben";
    public const string Abbrechen = "Abbrechen";
    public const string Fortschritt = "{0} von 30 Aufgaben im Lösungsbogen eingetragen";
    public const string AufgabeTitel = "Aufgabe {0}";
    public const string Zurueck = "← Aufgabe {0}";
    public const string Weiter = "Aufgabe {0} →";
    public const string EintragTitel = "Ihr Eintrag im Lösungsbogen";
    public const string Begriffe = "Begriffe";
    public const string Ergebnis = "Ergebnis (je Kästchen eine Ziffer, das Komma ist vorgedruckt)";
    public const string Auswertung = "Auswertung";
    public const string Richtig = "richtig";
    public const string Falsch = "falsch, richtig wäre";
    public const string Leer = "nicht ausgefüllt, richtig wäre";

    public static readonly string[] HinweisZeilen =
    [
        "30 Aufgaben · 60 Minuten · 100 Punkte. Hilfsmittel: ein einfacher Taschenrechner.",
        "Gewertet wird nur der Lösungsbogen. Tragen Sie je Kästchen eine Ziffer ein.",
        "Eine aus fünf und zwei aus sechs: Sie können die Antwort auch in der Aufgabe antippen, die Ziffer steht dann im Lösungsbogen.",
        "Reihenfolge und Zuordnung: je Kästchen die Ziffer des Schritts bzw. des Begriffs. Rechnung: das Komma ist vorgedruckt.",
        "Eine Aufgabe zählt nur, wenn alle ihre Kästchen stimmen.",
    ];

    public static string Form(WisoForm f) => f switch
    {
        WisoForm.EineAusFuenf => "eine aus fünf",
        WisoForm.ZweiAusSechs => "zwei aus sechs",
        WisoForm.Reihenfolge => "Reihenfolge",
        WisoForm.Zuordnung => "Zuordnung",
        _ => "Rechnung",
    };

    public static string Punkte(int p) => p.ToString(CultureInfo.InvariantCulture) + " Punkte";
}
