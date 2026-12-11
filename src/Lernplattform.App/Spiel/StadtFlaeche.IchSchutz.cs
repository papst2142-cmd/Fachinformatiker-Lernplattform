using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>
/// A 1.58.1 (Weisung P12-814 Punkt 2 und P12-815, Sammelliste 575, Nico 19:35 MEZ „Kamera darf nie in Fahrzeuge“, Frage 1 = a
/// „Kamera springt nach hinten“): wie im Godot-Teil (<c>Haupt.KameraSchutz.cs</c>). Liegt das Auge der Ich-Sicht in einem Fahrzeug
/// (Zugwagen, Auto oder Bus des Verkehrs, Festgestalt; nach der Lage in diesem Bild), zeigt das Bild fuer diese Zeit die normale Sicht
/// hinter der Figur (<see cref="Kamera.IchGesperrt"/>), danach wieder die Ich-Sicht. Spielregeln, Bewegung, Verkehr und der Knopf
/// der Ich-Sicht bleiben gleich (sie lesen weiter <see cref="Kamera.IchAnteil"/>). Gegenprobe <see cref="IchSchutzAusFuerTests"/>.
/// </summary>
public sealed partial class StadtFlaeche
{
    private static readonly AsyncLocal<bool> IchSchutzAus = new();

    /// <summary>Gegenprobe der Tests: ohne Schutz (wie bis A 1.58.0).</summary>
    public static bool IchSchutzAusFuerTests { get => IchSchutzAus.Value; set => IchSchutzAus.Value = value; }

    private readonly FahrzeugKasten[] _autoKaesten = new FahrzeugKasten[AutosHoechstens];
    private readonly FahrzeugKasten[] _autoKaestenNeu = new FahrzeugKasten[AutosHoechstens];
    private readonly Dictionary<Netz, FahrzeugKasten> _gestaltKaesten = [];

    /// <summary>Wie viele Bilder der Schutz die Ich-Sicht gesperrt hat (Tests, Probe).</summary>
    public long IchGesperrtBilder { get; private set; }

    /// <summary>Zeigt das Bild die nahe Ich-Sicht (Darstellung: Figur, Decke, Tueren)? Gesperrt = nein.</summary>
    public static bool IchNahBild(Kamera k) => k.IchAnteilBild >= IchSicht.NahAb;

    /// <summary>Kaesten der gezeigten Gestalten in der Reihenfolge von <see cref="FestVerkehr.Lagen"/>.</summary>
    private void GestaltKaesten(IReadOnlyList<FestVerkehr.Gestalt> gestalten, bool fern, FahrzeugKasten[] kaesten, int zahl)
    {
        var n = 0;
        for (var i = 0; i < gestalten.Count && n < zahl; i++)
        {
            var g = gestalten[i];
            var anzahl = fern ? 1 : g.Bilder.Count;
            for (var b = 0; b < anzahl && n < zahl; b++, n++)
            {
                var netz = fern ? g.Fern : g.Bilder[b];
                if (!_gestaltKaesten.TryGetValue(netz, out var k))
                {
                    k = FahrzeugKasten.Von(netz);
                    _gestaltKaesten[netz] = k;
                }
                kaesten[n] = k;
            }
        }
    }

    /// <summary>
    /// Nach den Lagen der Fahrzeuge dieses Bilds: Ich-Sicht sperren, solange ihr Auge in einem Fahrzeug laege. Gibt zurueck, ob sich
    /// die Sperre geaendert hat (dann rechnet <c>DarstellungRechnen</c> Sicht und Auge neu).
    /// </summary>
    private bool IchSchutzRechnen(BildLage l, StadtSpiel spiel, Kamera kam)
    {
        var sperren = !IchSchutzAus.Value && kam.IchAnteil > 0f && !spiel.ImInnenraum && AugeImFahrzeug(l, kam.AugeIch);
        if (sperren)
        {
            IchGesperrtBilder++;
        }
        var neu = sperren != kam.IchGesperrt;
        kam.IchGesperrt = sperren;
        return neu;
    }

    private bool AugeImFahrzeug(BildLage l, Vector3 auge)
    {
        if (l.ZugSzene?.Zug is { } bahn)
        {
            for (var i = 0; i < l.ZugWagen; i++)
            {
                var w = bahn.Wagen[i];
                if (new FahrzeugKasten(w.Min, w.Max).Drin(auge, l.ZugLagen[i]))
                {
                    return true;
                }
            }
        }
        if (!l.Verkehr)
        {
            return false;
        }
        return ImSatz(auge, l.AltLagen, _autoKaesten, l.AltAnzahl) || ImSatz(auge, l.NeuLagen, _autoKaestenNeu, l.NeuAnzahl);
    }

    private static bool ImSatz(Vector3 auge, Matrix4x4[] lagen, FahrzeugKasten[] kaesten, int anzahl)
    {
        for (var i = 0; i < anzahl; i++)
        {
            if (kaesten[i].Drin(auge, lagen[i]))
            {
                return true;
            }
        }
        return false;
    }
}
