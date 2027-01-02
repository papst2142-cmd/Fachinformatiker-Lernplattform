using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.58.1 (Weisung P12-814 Punkt 1 (3), Sammelliste 577): die Bedienelemente des Godot-Spiels (Kopfzeile, Hinweis, runde
/// Knoepfe, Handy-Zahl, Anzeige „F: …“) werden nur neu gelegt, wenn sich etwas aendert, das sie zeigen. Vorher legte der Godot-Teil
/// sie jedes Bild neu (Lage, Groesse, Tooltip, Texte; die Hinweiskarte wurde dabei jedes Bild auf 0 und zurueck gesetzt) und legte
/// dafuer jedes Bild Texte und Listen an (~13 KB je Bild im Container). Hier steht, wovon die Bedienelemente abhaengen, ohne neue
/// Objekte je Bild: der Spielstand (Ereignisse, Uhr, Ort), die Stelle der Figur, Knoepfe und Raum des Kerns, Haltung, Hinweis,
/// Auswahl, dazu die Werte der Oberflaeche (<see cref="Rahmen"/>: Bildgroesse, Massstab, Handy offen, Ich-Sicht, Mindestgroessen).
/// Kopfzeile eigen (<see cref="KopfGeaendert"/>), weil sie Bilder/s und Aufrufe zeigt. Ohne Godot (Tests <c>GodotHudStandTests</c>).
/// </summary>
public sealed class HudStand
{
    /// <summary>Werte der Oberflaeche, die die Lage der Bedienelemente bestimmen (Bildpunkte; nur Werte, keine Objekte).</summary>
    public readonly record struct Rahmen(float BildX, float BildY, float Massstab, bool HandyOffen, bool IchMoeglich, bool IchAn,
        float KopfX, float KopfY, float HinweisX, float HinweisY, float NameX, float NameY, float ZahlX, float ZahlY, float FX, float FY,
        float AuswahlX, float AuswahlY, bool HaltungGedrueckt);

    // ---------- Kopfzeile ----------
    private bool _kopfDa;
    private object? _kopfStand, _kopfStadt, _kopfVerlauf;
    private int _kopfAnzahl, _kopfBilder, _kopfAufrufe;
    private long _kopfDreiecke;
    private long _kopfTag;
    private long? _kopfFesteUhr;
    private bool _kopfGrafik;

    /// <summary>
    /// true = die Kopfzeile ist neu zu schreiben: der Spielstand (Tag und Uhr kommen aus seinen Ereignissen), die feste Uhr, die
    /// Bilder/s der Probezeile oder (nur mit der Option „Leistungsanzeige“) die Aufrufe haben sich geaendert. Sonst bleibt der Text.
    /// </summary>
    public bool KopfGeaendert(StadtSpiel spiel, int bilderJeSekunde, int aufrufe, bool mitLeistung, bool mitGrafik, long dreieckeTausend = 0)
    {
        var stand = spiel.Ablauf.Stand;
        var verlauf = stand.Verlauf;
        aufrufe = mitLeistung ? aufrufe : 0;
        dreieckeTausend = mitLeistung ? dreieckeTausend : 0;
        bilderJeSekunde = mitLeistung || mitGrafik ? bilderJeSekunde : 0;
        if (_kopfDa && ReferenceEquals(_kopfStand, stand) && ReferenceEquals(_kopfVerlauf, verlauf) && _kopfAnzahl == verlauf.Count
            && _kopfTag == stand.Tag && ReferenceEquals(_kopfStadt, spiel.Stadt) && _kopfFesteUhr == Tageslicht.FesteUhr
            && _kopfBilder == bilderJeSekunde && _kopfAufrufe == aufrufe && _kopfDreiecke == dreieckeTausend && _kopfGrafik == mitGrafik)
        {
            return false;
        }
        (_kopfDa, _kopfStand, _kopfVerlauf, _kopfAnzahl, _kopfTag, _kopfStadt, _kopfFesteUhr) = (true, stand, verlauf, verlauf.Count, stand.Tag, spiel.Stadt, Tageslicht.FesteUhr);
        (_kopfBilder, _kopfAufrufe, _kopfGrafik, _kopfDreiecke) = (bilderJeSekunde, aufrufe, mitGrafik, dreieckeTausend);
        return true;
    }

    // ---------- Lage aller anderen Teile ----------
    private bool _da;
    private object? _stand, _verlauf, _stadt, _knoepfe, _innen, _platz;
    private string? _ansicht, _zeile, _hinweisText;
    private int _anzahl;
    private long _tag;
    private float _x, _z;
    private bool _geht, _imFreien, _einrichten, _koerperMoeglich, _auswahl, _controller;
    private Koerperhaltung _koerper;
    private HinweisOben.Stufe _hinweisStufe;
    private Rahmen _rahmen;

    /// <summary>Wie oft <see cref="Geaendert"/> true gab (Messung und Tests: nicht je Bild).</summary>
    public long Neu { get; private set; }

    /// <summary>
    /// true = die Bedienelemente sind neu zu legen. Prueft alles, wovon Haupthandlung, Handlungen, Haltungen, Handy-Zahl, Hinweis und
    /// Lagen abhaengen: Spielstand (Ereignisse, Tag; daraus Ort und Uhr), Stadt, Knoepfe und Raum des Kerns, Stelle der Figur (nur
    /// drinnen ohne Gehen: davon haengt allein „Zur Stadt“ am Ausgang ab; Betreten, Warten und Einrichten haengen am Ort des
    /// Spielstands und gibt es nur ohne Gehen), Gehen,
    /// frei in der Stadt, Platz, Einrichten, Haltung, Zeile, Stufe und Text des Hinweises, offene Auswahl, die Eingabe (Controller oder Tastatur, EE-W62h 10) und den
    /// <paramref name="rahmen"/> der Oberflaeche. Legt keine Objekte an.
    /// </summary>
    public bool Geaendert(StadtSpiel spiel, SpielHud hud, in Rahmen rahmen)
    {
        var stand = spiel.Ablauf.Stand;
        var verlauf = stand.Verlauf;
        var innen = spiel.Innen;
        var koerperMoeglich = spiel.KoerperMoeglich;
        var koerper = spiel.Koerper;
        var stufe = hud.HinweisStufe;
        if (_da && ReferenceEquals(_stand, stand) && ReferenceEquals(_verlauf, verlauf) && _anzahl == verlauf.Count && _tag == stand.Tag
            && ReferenceEquals(_stadt, spiel.Stadt) && ReferenceEquals(_knoepfe, spiel.Knoepfe) && ReferenceEquals(_innen, innen)
            && ReferenceEquals(_ansicht, innen?.Ansicht) && ReferenceEquals(_platz, spiel.MeinPlatz) && ReferenceEquals(_zeile, spiel.Zeile)
            && _geht == spiel.Geht && (spiel.Geht || innen is null || (_x == spiel.FigurX && _z == spiel.FigurZ)) && _imFreien == spiel.ImFreien && _einrichten == spiel.Einrichten
            && _koerperMoeglich == koerperMoeglich && _koerper == koerper && _hinweisStufe == stufe
            && ReferenceEquals(_hinweisText, hud.HinweisText) && _auswahl == hud.AuswahlOffen && _rahmen == rahmen && _controller == hud.Controller)
        {
            return false;
        }
        (_da, _stand, _verlauf, _anzahl, _tag, _stadt, _knoepfe, _innen) = (true, stand, verlauf, verlauf.Count, stand.Tag, spiel.Stadt, spiel.Knoepfe, innen);
        (_ansicht, _platz, _zeile, _x, _z, _geht, _imFreien, _einrichten) = (innen?.Ansicht, spiel.MeinPlatz, spiel.Zeile, spiel.FigurX, spiel.FigurZ, spiel.Geht, spiel.ImFreien, spiel.Einrichten);
        (_koerperMoeglich, _koerper, _hinweisStufe, _hinweisText, _auswahl, _rahmen) = (koerperMoeglich, koerper, stufe, hud.HinweisText, hud.AuswahlOffen, rahmen);
        _controller = hud.Controller;
        Neu++;
        return true;
    }

    /// <summary>Beim naechsten Bild sicher neu legen (Ebene neu gebaut, Schalter „Bedienelemente aus“ wieder an).</summary>
    public void Vergessen()
    {
        _da = false;
        _kopfDa = false;
    }
}
