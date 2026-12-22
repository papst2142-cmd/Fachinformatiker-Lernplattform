namespace Stadtbau.Core;

/// <summary>Kopfzeile, Knoepfe unten im Bild und schmales Fenster (S 0.84.0).</summary>
public static partial class Texte
{
    public const string BereichStadt = "Stadt";
    public const string BereichStadtTipp = "Zeigt die Stadt: Straßen, Häuser, Bäume und Laternen setzen, verschieben und löschen, auf der Karte oder in 3D.";
    public const string BereichTipp = "Wechselt zwischen Stadt, Innenräumen, „Gebäude entwerfen“ und Spiel.";
    public const string EntwerfenKurz = "Entwerfen";
    public const string InnenraeumeKurz = "Räume";
    public const string AlsKarte = "Karte";
    public const string AlsKarteTipp = "Zeigt die Stadt von oben.";
    public const string AlsGrundriss = "Grundriss";
    public const string StartFehler = "Das Werkzeug lässt sich nicht starten.";
    public const string StadtteilHier = "Stadtteil hier";
    public const string StadtteilHierTipp = "Nennt unten den Stadtteil in der Mitte des Bilds (T).";
    public const string AlsGrundrissTipp = "Zeigt den Raum von oben.";
    public const string Als3D = "3D";
    public const string Als3DTipp = "Zeigt dieselbe Stelle in 3D, so wie das Spiel sie zeichnet. Bauen geht dort genauso.";
    public const string Beenden = "Beenden";
    public const string GespeichertKurz = "gespeichert ✓";
    public const string MenueTipp = "Projekt, Einstellungen und Beenden.";
    public const string LeisteStueckeTipp = "Klappt links alles zum Setzen auf und zu.";
    public const string LeisteAuswahlTipp = "Klappt rechts das ausgewählte Stück und die Prüfung auf und zu.";
    public const string KlappAufgaben = "Aufgaben";
    public const string KlappPersonen = "Personen";
    public const string KlappPruefen = "Prüfen";
    public const string KlappListeTipp = "Klappt die Liste auf und zu.";
    public const string KlappPruefenTipp = "Klappt die Funde der Prüfung auf und zu.";
    public const string GanzeStadtKurz = "Ganze Stadt";
    public const string GanzerRaumKurz = "Ganzer Raum";
    public const string LeisteWaehlenTipp = "Ein Stück wählen, mehrere zusammen wählen (U), Kopiertes einfügen, Maßband (L), Notiz (N), Plätze (P) und Stadtteil-Namen (B).";
    public const string Anzeigen3DTipp = "Kamera steiler oder flacher und die Erklärung zur 3D-Ansicht.";
    public const string VorschauTipp = "Tag oder Nacht, Jahreszeit und Fest, wie sie das Spiel zeigt. Ändert nichts am Projekt.";
    public const string GrenzenMessenTipp = "Misst einmal die ganze Stadt, so wie sie in 3D gezeichnet wird (Nacht, Winter, Weihnachten).";

    public const string GruppeLage = "Lage und Maße";
    public const string GruppeFarben = "Farben";
    public const string GruppeAussehen = "Aussehen";
    public const string GruppeTuer = "Tür";
    public const string GruppeName = "Name und Spielort";
    public const string GruppeVorlage = "Blueprint und Innenraum";
    public const string GruppeWeitere = "Kopieren";
    public const string FarbeMehr = "Mehr";
    public static string FarbeMehrTipp(string teil) => teil + ": alle festen Farben und eine eigene Farbe mit drei Reglern.";

    public const string EntwurfAnzeigenTipp = "Kamera drehen und kippen, Raster und Nacht.";
    public const string EntwurfFarbenTipp = "Gilt für das ganze Gebäude; jeder Ton behält seine Helligkeit.";

    /// <summary>Ebene im Umschalter unten im Bild.</summary>
    public static string EbeneKurz(int ebene) => ebene >= Lernplattform.Core.Stadtbau.Bauteile.Ebenen - 1 ? "Dach" : Entwurf.EbeneName(ebene);

    public static string EntwurfPruefungTitel(int rot, int gelb) =>
        rot > 0 ? "Prüfen – " + rot.ToString(De) + " rot" : gelb > 0 ? "Prüfen – " + gelb.ToString(De) + " gelb" : "Prüfen – alles in Ordnung";

    /// <summary>Kleine Anzeige unten rechts.</summary>
    public static string GrenzenProzent(double anteil) => "Grenzen " + (anteil * 100).ToString("0", De) + " %";
}
