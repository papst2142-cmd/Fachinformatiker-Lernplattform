using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Lernplattform.Core.Stadtbau;

/// <summary>
/// Welle G5a (A 1.50.0 / S 0.77.0): Regeln fuer <c>stadtdaten.texturen</c> und das Raumfeld <c>bodentextur</c>
/// (<see cref="Texturen"/>), alle rot: kein Objekt; Kennung ist weder ein Ort noch das Modell eines Gebaeudes ohne Ort; Eintrag
/// kein Objekt oder leer; unbekannter Teil (nur wand, dach); Textur gibt es nicht oder passt nicht zum Teil; Bodentextur gibt es
/// nicht. Ohne Feld kein Fund.
/// </summary>
public static partial class StadtbauPruefung
{
    private static void TexturenDaten(StadtFassung fassung, PyObjekt welt, List<StadtbauFund> funde)
    {
        if (Texturen.HatBodenFeld(fassung.Innenraeume) || Texturen.HatBodenFeld(fassung.Stadtdaten))
        {
            BodenTexturen(fassung.Innenraeume, funde);
            BodenTexturen(fassung.Stadtdaten, funde);
        }
        if (!Py.Hat(fassung.Stadtdaten, Texturen.Schluessel))
        {
            return;
        }
        const string Rat = "Textur des Gebäudes über „Textur“ neu wählen oder „Wie vorher“ tippen.";
        if (Get(fassung.Stadtdaten, Texturen.Schluessel) is not PyObjekt alle)
        {
            funde.Add(new StadtbauFund("Die Texturen der Gebäude sind falsch gespeichert.", Rat, true));
            return;
        }
        var kennungen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var quelle in new[] { Get(fassung.Karte, "orte"), Get(fassung.Stadtdaten, "neue_orte") })
        {
            foreach (var o in (quelle as List<object?> ?? []).OfType<PyObjekt>())
            {
                kennungen.Add(Py.Str(o["id"]));
            }
        }
        foreach (var g in ListeOderLeer(welt, "landschaft").OfType<PyObjekt>().Where(t => Py.Gleich(t["typ"], "gebaeude")))
        {
            kennungen.Add(Py.Str(g["modell"]));
        }
        foreach (var (kennung, wert) in alle)
        {
            if (!kennungen.Contains(kennung))
            {
                funde.Add(new StadtbauFund($"Texturen für „{kennung}“: dieses Gebäude gibt es nicht.", Rat, true));
                continue;
            }
            if (wert is not PyObjekt teile || teile.Count == 0)
            {
                funde.Add(new StadtbauFund($"Die Texturen von „{kennung}“ sind falsch gespeichert.", Rat, true));
                continue;
            }
            foreach (var (teil, textur) in teile)
            {
                if (!Texturen.HausTeile.Contains(teil))
                {
                    funde.Add(new StadtbauFund($"Die Texturen von „{kennung}“ nennen einen unbekannten Teil „{teil}“.", Rat, true));
                }
                else if (!Texturen.HausWertGueltig(teil, textur))
                {
                    funde.Add(new StadtbauFund($"Die Textur „{textur}“ für {(teil == "dach" ? "das Dach" : "die Wand")} von „{kennung}“ gibt es nicht.", Rat, true));
                }
            }
        }
    }

    /// <summary>Jedes Feld <c>bodentextur</c> unter <paramref name="wert"/> muss eine Bodentextur nennen.</summary>
    private static void BodenTexturen(object? wert, List<StadtbauFund> funde)
    {
        switch (wert)
        {
            case PyObjekt o:
                foreach (var (k, v) in o)
                {
                    if (k == Texturen.BodenFeld)
                    {
                        if (!Texturen.BodenWertGueltig(v))
                        {
                            funde.Add(new StadtbauFund($"Die Bodentextur „{v}“ von „{Get(o, "name") ?? Get(o, "id")}“ gibt es nicht.",
                                "Im Raum die Textur des Bodens neu wählen.", true));
                        }
                    }
                    else
                    {
                        BodenTexturen(v, funde);
                    }
                }
                break;
            case List<object?> l:
                foreach (var e in l)
                {
                    BodenTexturen(e, funde);
                }
                break;
        }
    }
}
