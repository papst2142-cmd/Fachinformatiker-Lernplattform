using System.Globalization;
using System.Text.RegularExpressions;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Core.Stadtbau;

/// <summary>
/// Phase 13 Welle 1 (Weisung P12-16): die gemeinsame Pruefung einer Stadt-Fassung fuer Spiel, CI, Einbau und spaeter das
/// Werkzeug (Plan Abschnitt 4). Jeder Fund ist ein Satz in einfachen Worten; ein Fund sperrt den Einbau und den Export.
/// Welle 1: <see cref="Format"/> (Aufbau, Formatnummer, Felder, Pruefsumme) und <see cref="Inhalt"/> (die Stadt laesst
/// sich laden, jeder Ort hat einen Zugang, Laternen und Beete liegen auf der Karte, jeder Ort mit Grundriss hat ihn).
/// Die Regeln der Darstellung (Tueren auf der Wand, Erreichbarkeit, Abstaende) pruefen bis Welle 2 die Tests des Spiels;
/// sie ziehen mit dem Werkzeug hierher um.
/// </summary>
public static partial class StadtbauPruefung
{
    [GeneratedRegex("^[a-z][a-z0-9_]{0,31}$")]
    private static partial Regex StadtIdMuster();

    [GeneratedRegex("^sha256:[0-9a-f]{64}$")]
    private static partial Regex PruefsummeMuster();

    /// <summary>Aufbau der Datei (ohne Spielinhalte): leer = in Ordnung.</summary>
    public static List<string> Format(object? roh)
    {
        var funde = new List<string>();
        if (roh is not PyObjekt d)
        {
            funde.Add("Die Datei enthält kein Objekt.");
            return funde;
        }
        foreach (var (k, _) in d)
        {
            if (!StadtFassung.Felder.Contains(k) && !StadtFassung.FelderWahl.Contains(k))
            {
                funde.Add($"Unbekanntes Feld „{k}“.");
            }
        }
        foreach (var k in StadtFassung.Felder)
        {
            if (!d.Any(p => p.Key == k))
            {
                funde.Add($"Feld „{k}“ fehlt.");
            }
        }
        if (funde.Count > 0)
        {
            return funde;
        }
        if (d["format"] is not string f || f != StadtFassung.Format)
        {
            funde.Add("Das ist keine Stadt-Datei (Feld „format“ ist nicht „fistadt“).");
        }
        if (!Py.IstNurInt(d["formatversion"]))
        {
            funde.Add("Feld „formatversion“ ist keine ganze Zahl.");
        }
        else if (Py.Int(d["formatversion"]) > StadtFassung.FormatVersion)
        {
            funde.Add(string.Create(CultureInfo.InvariantCulture, $"Die Datei stammt aus einer neueren Fassung des Formats ({Py.Int(d["formatversion"])}); dieses Programm kennt nur {StadtFassung.FormatVersion}."));
        }
        else if (Py.Int(d["formatversion"]) < 1)
        {
            funde.Add("Feld „formatversion“ ist kleiner als 1.");
        }
        else if (d["stadtdaten"] is PyObjekt sdFormat && Py.Int(d["formatversion"]) != StadtFassung.FormatFuer(sdFormat, d["karte"] as PyObjekt, d["innenraeume"], d.Any(p => p.Key == "licht")))
        {
            // Welle E4: Formatnummer 2 genau dann, wenn eine Quest einen Arbeitsort hat (sonst laese ein aelteres Programm
            // den Arbeitsort still nicht oder lehnte eine Datei ohne Arbeitsort ab)
            funde.Add(string.Create(CultureInfo.InvariantCulture, $"Feld „formatversion“ ist {Py.Int(d["formatversion"])}, passt aber nicht zum Inhalt (neue Tür-Farbe 9, Nenner der Uhr 8, Senke 7, sonst Texturwahl oder Licht 6, sonst geänderte Räume des Spiels 5, sonst Paket-Stadt 4, sonst Karte groesser als 64 oder mit Stadtteil-Namen 3, sonst mit Arbeitsort einer Quest 2, sonst 1)."));
        }
        if (d["stadt"] is not PyObjekt stadt)
        {
            funde.Add("Feld „stadt“ ist kein Objekt.");
        }
        else
        {
            foreach (var (k, _) in stadt)
            {
                if (!StadtFassung.StadtFelder.Contains(k))
                {
                    funde.Add($"Unbekanntes Feld „stadt.{k}“.");
                }
            }
            if (stadt["id"] is not string id || !StadtIdMuster().IsMatch(id))
            {
                funde.Add("„stadt.id“ fehlt oder ist nicht aus Kleinbuchstaben, Ziffern und _ (höchstens 32 Zeichen).");
            }
            else
            {
                // Welle A 0.89.0 / S 0.57.0 (Weisung P12-297 W3-1): Abschnitt "paket" einer Paket-Stadt
                funde.AddRange(StadtPaket.Fehler(d["stadtdaten"] as PyObjekt, id));
            }
            // Welle A 1.10.0 / S 0.64.0: geaenderte Raeume des Spiels (Aufbau der Ersatzstuecke; nur in Stadt 1, nie in einer Paket-Stadt)
            if (d["stadtdaten"] is PyObjekt sdRaeume && Py.Hat(sdRaeume, SpielRaumErsatz.Abschnitt))
            {
                funde.AddRange(SpielRaumErsatz.Format(sdRaeume[SpielRaumErsatz.Abschnitt]));
                if (StadtPaket.Hat(sdRaeume))
                {
                    funde.Add("Eine Paket-Stadt kann keine Räume des Spiels ändern (Abschnitt „" + SpielRaumErsatz.Abschnitt + "“).");
                }
            }
            if (!Py.IstNurInt(stadt["fassung"]) || Py.Int(stadt["fassung"]) < 0)
            {
                funde.Add("„stadt.fassung“ ist keine ganze Zahl ab 0.");
            }
            if (!stadt.Any(p => p.Key == "basis") || (stadt["basis"] is not null && (!Py.IstNurInt(stadt["basis"]) || Py.Int(stadt["basis"]) < 0)))
            {
                funde.Add("„stadt.basis“ fehlt oder ist weder leer noch eine ganze Zahl ab 0.");
            }
        }
        foreach (var k in new[] { "werkzeug", "erstellt", "nachricht" })
        {
            if (d[k] is not string)
            {
                funde.Add($"Feld „{k}“ ist kein Text.");
            }
        }
        if (d["nachricht"] is string n && n.Length > 2000)
        {
            funde.Add("Die Nachricht ist länger als 2000 Zeichen.");
        }
        foreach (var k in new[] { "karte", "stadtdaten", "innenraeume" })
        {
            if (d[k] is not PyObjekt)
            {
                funde.Add($"Feld „{k}“ ist kein Objekt.");
            }
        }
        if (d["karte"] is PyObjekt karte)
        {
            if (karte["welt"] is not PyObjekt welt || !IstZahl(welt["breite"]) || !IstZahl(welt["hoehe"]) || Py.F(welt["breite"]) <= 0 || Py.F(welt["hoehe"]) <= 0)
            {
                funde.Add("„karte.welt“ braucht Breite und Höhe größer als 0.");
            }
            if (karte["orte"] is not List<object?>)
            {
                funde.Add("„karte.orte“ ist keine Liste.");
            }
        }
        Punkte(d["laternen"], "laternen", 3, funde);
        Punkte(d["beete"], "beete", 2, funde);
        // Welle G5b (Weisung P12-597): gebackenes Licht, wenn vorhanden, muss sich ganz lesen lassen
        if (d.Any(p => p.Key == "licht") && Lichtkarte.Lesen(d["licht"]).Fund is { } lichtFund)
        {
            funde.Add(lichtFund);
        }
        if (d["pruefsumme"] is not string summe || !PruefsummeMuster().IsMatch(summe))
        {
            funde.Add("Feld „pruefsumme“ fehlt oder hat nicht die Form sha256:<64 Zeichen>.");
        }
        else if (funde.Count == 0)
        {
            var ohne = new PyObjekt();
            foreach (var (k, v) in d)
            {
                if (k != "pruefsumme")
                {
                    ohne.Add(k, v);
                }
            }
            if (StadtFassung.Pruefsumme(ohne) != summe)
            {
                funde.Add("Die Prüfsumme stimmt nicht: Die Datei wurde nach dem Speichern verändert oder ist beschädigt.");
            }
        }
        return funde;
    }

    private static bool IstZahl(object? w) => w is long or int or double;

    private static void Punkte(object? wert, string name, int laenge, List<string> funde)
    {
        if (wert is not List<object?> liste)
        {
            funde.Add($"Feld „{name}“ ist keine Liste.");
            return;
        }
        for (var i = 0; i < liste.Count; i++)
        {
            var ok = liste[i] is List<object?> p && p.Count == laenge && IstZahl(p[0]) && IstZahl(p[1]) && (laenge == 2 || p[2] is bool);
            if (!ok)
            {
                funde.Add(string.Create(CultureInfo.InvariantCulture, $"„{name}“ Nr. {i + 1} hat nicht die Form [x, z{(laenge == 3 ? ", doppelt" : "")}]."));
            }
        }
    }

    /// <summary>
    /// Inhalt einer gelesenen Fassung zusammen mit den Spielinhalten (<paramref name="inhalt"/>, Abschnitt "orte" wird durch
    /// die Karte der Fassung ersetzt): leer = in Ordnung.
    /// </summary>
    public static List<string> Inhalt(StadtFassung fassung, PyObjekt inhalt)
    {
        // Welle Q2 (Weisung P12-190): die Quest-Ebene mit denselben Regeln wie beim Laden des Spiels
        var funde = Questebene.Pruefen(fassung.MitKarte(inhalt), fassung.Stadtdaten, fassung.Innenraeume);
        IStadtSicht stadt;
        try
        {
            stadt = SpielKern.Regeln.Stadt(fassung, fassung.MitKarte(inhalt), nachsichtig: true);
        }
        catch (Exception fehler) when (fehler is InvalidDataException or IOException or KeyNotFoundException or InvalidCastException or FormatException or OverflowException or SpielFehler)
        {
            funde.Add("Die Stadt lässt sich nicht laden (" + fehler.GetType().Name + ").");
            return funde;
        }
        // S 0.21.0 (selbst gefunden): die Ladepruefung des Spiels fuer die Karte (dieselbe wie beim Start, SpielInhalt.Laden).
        // Vorher kam z. B. ein Ort, dessen Modell nur in stadtdaten.neue_modelle lag, gruen durch den Export, und das Spiel
        // haette die Stadt nicht geladen („unbekanntes Modell“). Nur fuer Stadt 1: nur sie laedt das Spiel ueber diese Pruefung
        // (eine neue leere Stadt hat die Kundenorte der Stadt 1 nicht und kommt erst mit Beta 1 ins Spiel).
        foreach (var f in fassung.StadtId == AktiveFassung.Stadt1 ? SpielKern.Regeln.WeltPruefen(fassung.MitKarte(inhalt)) : [])
        {
            funde.Add("Das Spiel lädt die Karte nicht: " + f);
        }
        // Welle A 1.10.0 / S 0.64.0: geaenderte Raeume des Spiels nur in Stadt 1, jedes Stueck muss zum Stand des Spiels passen
        if (SpielRaumErsatz.Hat(fassung.Stadtdaten))
        {
            if (fassung.StadtId != AktiveFassung.Stadt1)
            {
                funde.Add("Räume des Spiels lassen sich nur in Stadt 1 ändern.");
            }
            else
            {
                funde.AddRange(SpielRaumErsatz.Unpassend(SpielRaumErsatz.Lesen(fassung.Stadtdaten), inhalt, fassung.Innenraeume)
                    .Select(r => $"Raum des Spiels „{r}“: die Änderung passt nicht mehr zum Stand des Spiels."));
            }
        }
        var welt = SpielDaten.Objekt(fassung.Karte["welt"]);
        var (breite, hoehe) = (Py.F(welt["breite"]), Py.F(welt["hoehe"]));
        foreach (var regel in stadt.Regeln)
        {
            var id = Py.Str(regel["id"]);
            if (!stadt.Zugaenge.Any(p => p.Key == id))
            {
                funde.Add($"Ort „{id}“ hat keinen Zugang (Tür und Fußweg).");
            }
        }
        var nr = 0;
        foreach (var (x, z, _) in fassung.Laternen)
        {
            nr++;
            if (x < 0 || z < 0 || x > breite || z > hoehe)
            {
                funde.Add(string.Create(CultureInfo.InvariantCulture, $"Laterne Nr. {nr} liegt außerhalb der Karte ({x:0.##}; {z:0.##})."));
            }
        }
        nr = 0;
        foreach (var b in fassung.Beete)
        {
            nr++;
            if (b.X < 0 || b.Y < 0 || b.X > breite || b.Y > hoehe)
            {
                funde.Add(string.Create(CultureInfo.InvariantCulture, $"Beet Nr. {nr} liegt außerhalb der Karte ({b.X:0.##}; {b.Y:0.##})."));
            }
        }
        foreach (var (ort, gebaeude) in fassung.Innenraeume)
        {
            if (ort.StartsWith('_') || ort.StartsWith("zusatz", StringComparison.Ordinal))
            {
                continue;
            }
            if (gebaeude is not PyObjekt g || g["gebaeude"] is not PyObjekt)
            {
                funde.Add($"Innenraum „{ort}“ hat keinen Grundriss.");
            }
        }
        return funde;
    }
    /// <summary>
    /// Phase 13 Welle 4a (Weisung P12-28 Punkt 1): Ladepruefung der Stuecke aus dem Katalog des Stadtbau-Werkzeugs. Jeder
    /// Verweis einer Fassung (innen eine Einrichtung mit Typ "cc0:paket/name" in allen Abschnitten, draussen jeder Eintrag
    /// von stadtdaten.katalog) braucht sein Modell in <paramref name="grafik"/> (im Spiel: mitgeliefert in
    /// <c>katalog_verbaut.bin</c>). Fehlt es, ist das ein Fund, nie ein stilles Weglassen. Dazu der Aufbau der Eintraege
    /// draussen. Leer = in Ordnung.
    /// </summary>
    public static List<string> Verbaut(StadtFassung fassung, GrafikBibliothek? grafik)
    {
        var funde = new List<string>();
        var innen = new SortedSet<string>(StringComparer.Ordinal);
        KatalogVerweise(fassung.Innenraeume, innen);
        foreach (var typ in innen)
        {
            if (grafik?.Modell(typ) is null)
            {
                funde.Add($"Innen: das Stück „{typ}“ ist im Spiel nicht mitgeliefert (katalog_verbaut.bin).");
            }
        }
        try
        {
            foreach (var k in Katalogstueck.AusStadtdaten(fassung.Stadtdaten))
            {
                if (grafik?.Modell(k.Typ) is null)
                {
                    funde.Add($"Draußen: das Stück „{k.Typ}“ ist im Spiel nicht mitgeliefert (katalog_verbaut.bin).");
                }
                if (!(k.W > 0 && k.T > 0))
                {
                    funde.Add($"Draußen: das Stück „{k.Typ}“ hat keine Größe.");
                }
            }
        }
        catch (InvalidDataException fehler)
        {
            funde.Add("Draußen: " + fehler.Message);
        }
        // Phase 13 Welle 5 (Weisung P12-73): Etagen und Uebergaenge der Innenraeume (ohne Etagen kein Fund, Fassung 0 unveraendert)
        funde.AddRange(EtagenAlle(fassung.Innenraeume, grafik));
        // Welle A 0.70.0 (Weisung P12-220): Verknuepfung Bahnsteig → Bahnhof lesbar (ohne Feld kein Fund, Fassung 0 unveraendert)
        var ortIds = SpielDaten.ListeOderLeer(fassung.Karte, "orte").Concat(SpielDaten.ListeOderLeer(fassung.Stadtdaten, "neue_orte")).OfType<PyObjekt>()
            .Select(o => Py.Str(o["id"])).ToHashSet(StringComparer.Ordinal);
        foreach (var g in SpielDaten.ListeOderLeer(SpielDaten.Objekt(fassung.Karte["welt"]), "landschaft").OfType<PyObjekt>().Where(g => Py.Hat(g, Bahnsteig.BahnhofFeld)))
        {
            if (g[Bahnsteig.BahnhofFeld] is not string b || !ortIds.Contains(b))
            {
                funde.Add($"Bahnsteig „{Py.Str(g["modell"])}“: verknüpft mit einem unbekannten Bahnhof.");
            }
        }
        // Welle A 0.66.0 (Weisung P12-192): Gelaende lesbar (ohne Abschnitt kein Fund, Fassung 0 unveraendert); nie still weglassen
        if (fassung.Stadtdaten is PyObjekt sd && Py.Hat(sd, Spiel.Probe.Gelaende.Abschnitt))
        {
            var fehler = new List<(string Text, System.Numerics.Vector2? Stelle)>();
            Spiel.Probe.Gelaende.Lesen(sd, fehler);
            funde.AddRange(fehler.Select(f => "Gelände: " + f.Text));
        }
        return funde;
    }

    /// <summary>Alle Typen "cc0:..." unter <paramref name="knoten"/> (jedes Objekt mit Feld "typ", auch in Zusaetzen).</summary>
    public static void KatalogVerweise(object? knoten, ISet<string> menge)
    {
        switch (knoten)
        {
            case PyObjekt o:
                foreach (var (schluessel, wert) in o)
                {
                    if (schluessel == "typ" && wert is string t && Katalogstueck.IstTyp(t))
                    {
                        menge.Add(t);
                    }
                    KatalogVerweise(wert, menge);
                }
                break;
            case List<object?> liste:
                foreach (var wert in liste)
                {
                    KatalogVerweise(wert, menge);
                }
                break;
        }
    }
}
