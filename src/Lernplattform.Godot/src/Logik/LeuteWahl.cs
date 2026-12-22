using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.62.0 (Weisung P12-861 Schritt E3, B2P-30 F3 = a): Aussehen der Leute als 3D-Figuren, fest aus der Personen-Kennung
/// abgeleitet (gleiche Kennung = immer dieselbe Figur, auf jedem Geraet; die Spielstaende und Fingerabdruecke bleiben unberuehrt,
/// es wird nichts gespeichert). Koerper Mann/Frau je zur Haelfte, Kleidung meist Alltag, etwa 1 von 10 Bauer oder Waldlaeufer.
/// Haut, Frisur, Haarfarbe und Oberteil kommen aus dem Aussehen der Person; fehlt dort etwas, ebenfalls aus der Kennung.
/// Reine Logik ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public static class LeuteWahl
{
    /// <summary>Feste Zahl zur Kennung (FNV-1a, 32 Bit; nie string.GetHashCode, das wechselt je Programmstart).</summary>
    public static uint Zahl(string kennung)
    {
        var h = 2166136261u;
        foreach (var c in kennung)
        {
            h ^= c;
            h *= 16777619u;
        }
        // Lawine, damit benachbarte Kennungen ("p1", "p2") nicht dieselben unteren Stellen haben
        h ^= h >> 16;
        h *= 0x7feb352du;
        h ^= h >> 15;
        return h;
    }

    /// <summary>
    /// Koerper der Personen mit Namen aus den Spiel-Inhalten (Kollegen, Kunden, Serverfarm, Verkaeufer und Schalter), passend zum
    /// Vornamen bzw. zur Rolle; fest je Kennung. Wer hier fehlt (Personen aus Inhaltspaketen, Wartende), bekommt den Koerper aus der
    /// Kennung (<see cref="Zahl"/>, je zur Haelfte).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> BekannteKoerper = new Dictionary<string, string>
    {
        ["arendt"] = Frau, ["aylin"] = Frau, ["brandt"] = Mann, ["brauer"] = Mann, ["frank"] = Mann, ["holm"] = Frau,
        ["horst"] = Mann, ["jonas"] = Mann, ["karin"] = Frau, ["kraus"] = Frau, ["lea"] = Frau, ["lenz"] = Frau,
        ["lina"] = Frau, ["marta"] = Frau, ["mehmet"] = Mann, ["paul"] = Mann, ["petra"] = Frau, ["rainer"] = Mann,
        ["ruppert"] = Mann, ["sabine"] = Frau, ["svenja"] = Frau, ["tim"] = Mann, ["ulla"] = Frau, ["wendt"] = Mann,
        ["yildirim"] = Mann,
    };

    private const string Mann = "mann";
    private const string Frau = "frau";

    /// <summary>Koerper zur Kennung: "mann" oder "frau" (bekannte Personen aus <see cref="BekannteKoerper"/>).</summary>
    public static string Koerper(string kennung) =>
        BekannteKoerper.TryGetValue(kennung, out var k) ? k : (Zahl(kennung) & 1) == 0 ? Mann : Frau;

    /// <summary>Kleidung zur Kennung: 1 von 10 Bauer/Waldlaeufer (je zur Haelfte), sonst Alltag.</summary>
    public static string Kleidung(string kennung)
    {
        var z = Zahl(kennung) >> 1;
        return (z % 10) != 0 ? "alltag" : ((z / 10) & 1) == 0 ? "peasant" : "ranger";
    }

    /// <summary>Aussehen einer Person als 3D-Figur: ihr Aussehen (normalisiert) plus Koerper und Kleidung aus der Kennung.</summary>
    public static PyObjekt Aussehen(PyObjekt? aussehen, string kennung)
    {
        var a = Lernplattform.Core.Spiel.Aussehen.Normalisieren(aussehen ?? Ersatz(kennung));
        Py.Setzen(a, "koerper", Koerper(kennung));
        Py.Setzen(a, "kleidung", Kleidung(kennung));
        // A 1.62.0 (Weisung P12-878): Leute in der Stadt nur natuerliche Haarfarben (die fuenf der Wahl), nie eine freie
        a.RemoveAll(p => p.Key == Lernplattform.Core.Spiel.Haarfarben.Teil);
        return a;
    }

    /// <summary>Kennung der wartenden Figur an einer Haltestelle (eine je Haltestelle, fest aus deren Nummer).</summary>
    public static string WartendKennung(int haltestelle) => "haltestelle:" + haltestelle.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// E3 Wartende (B2P-30 F5 = a, ein Netz je Koerper in Ruhehaltung, Alltag): Koerper und die Stelle der Wahl von Haut, Haarfarbe
    /// und Oberteil in <see cref="Lernplattform.Core.Spiel.Aussehen.Teile"/>, fest aus der Haltestellen-Nummer.
    /// </summary>
    public static (string Koerper, int Haut, int Haar, int Oberteil) Wartend(int haltestelle)
    {
        var k = WartendKennung(haltestelle);
        var a = Ersatz(k);
        int Stelle(string teil) => Lernplattform.Core.Spiel.Aussehen.WahlFuer(teil).ToList().FindIndex(w => Py.Gleich(w.Kennung, Py.Str(a.First(x => x.Key == teil).Value)));
        return (Koerper(k), Stelle("haut"), Stelle("haarfarbe"), Stelle("oberteil"));
    }

    /// <summary>Aussehen ohne Angabe: jedes Teil aus der Kennung (feste Wahl je Teil).</summary>
    public static PyObjekt Ersatz(string kennung)
    {
        var a = new PyObjekt();
        var z = Zahl(kennung);
        var schritt = 0;
        foreach (var (teil, wahl) in Lernplattform.Core.Spiel.Aussehen.Teile)
        {
            var w = (int)((z >> (3 * (schritt++ % 10))) % (uint)wahl.Count);
            a.Add(teil, wahl[w].Kennung);
        }
        return a;
    }
}

/// <summary>
/// A 1.67.1 (Sammelliste 616): das Aussehen der Wartenden zu dem Verkehr, der gerade gezeichnet wird. Der Takt tauscht den Verkehr
/// mitten im Spiel (Festgestalten haben keine Wartenden, die Autos danach schon); die Wahl wird dann neu gerechnet, sonst nie
/// (je Bild keine neuen Objekte). Vorher galt immer die Wahl vom Aufbau der Stadt: Ausnahme in jedem Bild, die Wartenden fehlten.
/// </summary>
public sealed class WartendeWahl
{
    private Verkehr? _von;
    private (string Koerper, int Haut, int Haar, int Oberteil)[] _wahl = [];

    /// <summary>Wahl je Stelle in <see cref="Verkehr.Wartende"/>.</summary>
    public (string Koerper, int Haut, int Haar, int Oberteil)[] Fuer(Verkehr verkehr)
    {
        if (!ReferenceEquals(_von, verkehr))
        {
            _von = verkehr;
            _wahl = [.. verkehr.Wartende.Select(w => LeuteWahl.Wartend(w.Haltestelle))];
        }
        return _wahl;
    }

    /// <summary>Beim Abbau der Stadt: den alten Verkehr nicht festhalten.</summary>
    public void Leeren() => (_von, _wahl) = (null, []);
}
