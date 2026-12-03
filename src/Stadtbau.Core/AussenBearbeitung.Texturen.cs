using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Stadtbau.Core;

/// <summary>
/// Welle G5a (S 0.77.0, Weisung P12-576 c): Texturwahl je Gebaeude in <c>stadtdaten.texturen</c> (<see cref="Texturen"/>),
/// Kennung wie bei den Farben (<see cref="FarbKennung"/>). Wand: eine der 9 Wandtexturen oder „Farbe“ (keine Textur, die Farbe
/// des Hauses zaehlt); Dach: einer der 6 Dachziegel fuer schraege Dachflaechen. Ohne Eintrag gilt die Vorgabe des Spiels.
/// </summary>
public static partial class AussenBearbeitung
{
    /// <summary>Gesetzte Textur eines Teils (wand, dach); null = Vorgabe.</summary>
    public static string? TexturVon(PyObjekt aussen, string kennung, string teil) =>
        Get(Aussen.Stadtdaten(aussen), Texturen.Schluessel) is PyObjekt alle && Get(alle, kennung) is PyObjekt e && Get(e, teil) is string w ? w : null;

    /// <summary>Textur eines Teils setzen (<paramref name="wert"/> null = Vorgabe). Ungueltiger Wert = nichts, false.</summary>
    public static bool TexturSetzen(PyObjekt aussen, string kennung, string teil, string? wert)
    {
        if (!Texturen.HausTeile.Contains(teil) || (wert is not null && !Texturen.HausWertGueltig(teil, wert)))
        {
            return false;
        }
        var sd = Aussen.Stadtdaten(aussen);
        if (Get(sd, Texturen.Schluessel) is not PyObjekt alle)
        {
            if (wert is null)
            {
                return true;
            }
            alle = [];
            Py.Setzen(sd, Texturen.Schluessel, alle);
        }
        if (Get(alle, kennung) is not PyObjekt e)
        {
            if (wert is null)
            {
                return true;
            }
            e = [];
            Py.Setzen(alle, kennung, e);
        }
        if (wert is null)
        {
            e.RemoveAll(x => x.Key == teil);
        }
        else
        {
            Py.Setzen(e, teil, wert);
            // feste Reihenfolge wand, dach (gleiche Wahl = gleicher Text in der Datei)
            e.Sort((a, b) => Array.IndexOf(Texturen.HausTeile, a.Key).CompareTo(Array.IndexOf(Texturen.HausTeile, b.Key)));
        }
        TexturenAufraeumen(sd, alle);
        return true;
    }

    /// <summary>Texturen von Gebaeuden, die es nicht mehr gibt (geloescht), weg (wie <see cref="FarbenAufraeumen"/>).</summary>
    public static void TexturenAufraeumen(PyObjekt aussen)
    {
        var sd = Aussen.Stadtdaten(aussen);
        if (Get(sd, Texturen.Schluessel) is not PyObjekt alle)
        {
            return;
        }
        var da = new HashSet<string>(StringComparer.Ordinal);
        foreach (var quelle in new[] { Get(Aussen.Karte(aussen), "orte"), Get(sd, "neue_orte") })
        {
            foreach (var o in (quelle as List<object?> ?? []).OfType<PyObjekt>())
            {
                da.Add(Py.Str(o["id"]));
            }
        }
        foreach (var g in Aussen.Landschaft(aussen).OfType<PyObjekt>().Where(t => Py.Gleich(t["typ"], "gebaeude")))
        {
            da.Add(Py.Str(g["modell"]));
        }
        if (alle.Any(x => !da.Contains(x.Key)))
        {
            alle.RemoveAll(x => !da.Contains(x.Key));
            TexturenAufraeumen(sd, alle);
        }
    }

    private static void TexturenAufraeumen(PyObjekt sd, PyObjekt alle)
    {
        alle.RemoveAll(x => x.Value is PyObjekt e && e.Count == 0);
        if (alle.Count == 0)
        {
            sd.RemoveAll(x => x.Key == Texturen.Schluessel);
        }
    }
}
