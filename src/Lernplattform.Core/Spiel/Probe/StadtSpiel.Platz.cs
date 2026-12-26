namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Eine Engine U5 A3 (Plan GU-109, Nico GU-45ch): aus der Stadt in den Lernteil und danach zurueck an denselben Platz. Der Spielstand
/// kennt nur den Ort (Wohnung, Firma); beim Oeffnen steht die Figur dort am Eingang (Probe 26.12.: nach dem Gehen 39.41/21.93,
/// wieder geoeffnet 37.40/28.63). Im selben Prozess merkt sich die Stadt darum den Platz und stellt die Figur dorthin zurueck.
/// Nichts wird geschrieben (kein Ereignis, keine Spielzeit), wie beim Neustart auf einer Etage (<see cref="EtageNachNeustart"/>).
/// </summary>
public sealed partial class StadtSpiel
{
    /// <summary>Ein Platz der Figur: Ort im Spielstand, Flaeche (Stadt oder Ansicht des Innenraums), Lage und Blick (im Typ der
    /// Stadt, wie die Spielanbindung in Lernplattform.Core; <c>EngineGrenzenTests</c>).</summary>
    public sealed record FigurPlatz(string Ort, string Flaeche, float X, float Z, float Richtung);

    /// <summary>Der jetzige Platz der Figur.</summary>
    public FigurPlatz PlatzJetzt() => new(Jetzt.Ort, FlaecheId, FigurX, FigurZ, FigurRichtung);

    /// <summary>
    /// Die Figur an <paramref name="p"/> zurueckstellen, wenn der Spielstand noch denselben Ort nennt. Im Innenraum des Orts wird er
    /// betreten wie beim Neustart; eine andere Etage als die, auf der die Figur jetzt steht, wird nicht gesucht (false, Figur bleibt).
    /// </summary>
    public bool PlatzWiederherstellen(FigurPlatz p)
    {
        if (p.Ort != Jetzt.Ort)
        {
            return false;
        }
        if (p.Flaeche != FlaecheId && !ImInnenraum && Szene.Ort(Jetzt.Ort)?.Ansicht == p.Flaeche && !BetretenOhneMessung())
        {
            return false;
        }
        if (p.Flaeche != FlaecheId)
        {
            return false;
        }
        WegLeeren();
        FigurX = p.X;
        FigurZ = p.Z;
        FigurRichtung = p.Richtung;
        Geaendert?.Invoke();
        return true;
    }
}
