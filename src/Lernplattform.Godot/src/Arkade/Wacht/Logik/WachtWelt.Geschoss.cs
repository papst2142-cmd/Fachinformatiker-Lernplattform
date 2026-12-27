using System.Numerics;

namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>Ein Bolzen, Pfeil oder Seelengeschoss des Helden im Flug.</summary>
public sealed class WachtGeschoss
{
    public required int Nr { get; init; }
    public Vector2 Ort { get; set; }
    public required Vector2 Richtung { get; init; }
    public required WachtZahlen.GeschossWerte Werte { get; init; }
    internal float Geflogen { get; set; }
}

/// <summary>Waffen, die schiessen (Weisung ARK-81 L8): eine Waffe mit <c>geschoss</c> in <c>wacht_zahlen.json</c> braucht keinen eigenen Code.</summary>
public sealed partial class WachtWelt
{
    private readonly List<WachtGeschoss> _geschosse = [];

    public IReadOnlyList<WachtGeschoss> Geschosse => _geschosse;

    /// <summary>Die Waffe in der Hand des Helden (ohne Fundstueck das Schwert).</summary>
    public WachtZahlen.WaffeWerte Waffe => Z.Waffen[Besitz.Waffenart];

    /// <summary>Nah genug zum Schlagen; mit einem Geschoss muss dazu die Bahn frei sein.</summary>
    private bool InReichweite(Aschling g) => Vector2.Distance(g.Ort, Ort) <= Waffe.Reichweite + g.Radius && (Waffe.Geschoss is not { } s || Raum.FreieLinie(Ort, g.Ort, s.Radius));

    private void Schiessen(WachtZahlen.GeschossWerte s) => _geschosse.Add(new WachtGeschoss { Nr = _naechsteNr++, Ort = Ort, Richtung = _schlagRichtung, Werte = s });

    private void GeschosseSchritt()
    {
        foreach (var s in _geschosse.ToList())
        {
            var weit = s.Werte.Tempo * Takt;
            var nach = s.Ort + (s.Richtung * weit);
            // die ganze Strecke dieses Takts pruefen, sonst floege ein schnelles Geschoss durch einen Gegner hindurch
            bool Trifft(Aschling g) => !g.Unverwundbar && Vector2.Distance(g.Ort, s.Ort + (s.Richtung * Math.Clamp(Vector2.Dot(g.Ort - s.Ort, s.Richtung), 0, weit))) <= g.Radius + s.Werte.Radius;
            if (_gegner.Where(Trifft).MinBy(g => Vector2.DistanceSquared(g.Ort, s.Ort)) is { } getroffen)
            {
                _geschosse.Remove(s);
                Verletzen(getroffen, Waffe.Schaden + Besitz.MehrSchaden, Z.Aschling.Stoss);
                continue;
            }
            s.Geflogen += weit;
            if (s.Geflogen > s.Werte.Weite || !Raum.FreieLinie(s.Ort, nach, s.Werte.Radius)) { _geschosse.Remove(s); continue; }
            s.Ort = nach;
        }
    }
}
