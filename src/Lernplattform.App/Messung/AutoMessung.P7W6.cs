using Lernplattform.Spiel;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Phase 7, W6 (Weisung P7-11): die Spielansichten ueber der Stadt (Platzwahl, Figur, Uebersicht,
/// Meine Reise, Erfolge, Meilenstein, Ticket-Bretter der 9 Typen, Firma mit 9 Reitern) fuer die
/// Layoutpruefung. Beim ersten Durchgang legt die Tafel im leeren Datenordner des Start-Tests einen
/// Durchgang mit eigener Firma an (nur angehaengte Zeilen). Danach zeigt die Seite wieder die Probe.
/// </summary>
public static partial class AutoMessung
{
    /// <summary>
    /// Welle A 1.0.0 (Sammelliste 357): Werkbank-Ansicht wie mit dem Finger bedienen; Funde nach <c>P7W1AnsichtFehler</c>.
    /// Liefert die Namen der Zustaende, die als eigene Ansicht geprueft werden. Am Ende ist die Belegung wieder leer.
    /// </summary>
    private static IEnumerable<string> WerkbankPruefen(Spiel.Tafel.BauteileBrett b)
    {
        void Fund(string text) => P7W1AnsichtFehler.Add("spiel/werkbank: " + text);
        if (b.Ansicht != Spiel.Tafel.BauAnsicht.Werkbank)
        {
            Fund("startet nicht mit der Werkbank");
        }
        var teil = b.Bereit.FirstOrDefault(t => b.PlatzVon(t) is not null);
        if (teil is null)
        {
            Fund("kein bereitgelegtes Teil mit Steckplatz");
            yield break;
        }
        var platz = b.PlatzVon(teil)!;
        b.TeilAntippen(teil);
        if (b.GewaehltesTeil != Core.Spiel.Py.Str(teil))
        {
            Fund("Teil antippen waehlt es nicht");
        }
        yield return "gewaehlt";
        if (b.Plaetze.FirstOrDefault(p => p != platz) is { } falsch && (b.ZielAntippen(falsch) || b.Meldung is null || b.Belegung.ContainsKey(falsch)))
        {
            Fund("falscher Steckplatz " + falsch + " nimmt das Teil oder meldet nichts");
        }
        if (!b.ZielAntippen(platz) || !Core.Spiel.Py.Gleich(b.Belegung.GetValueOrDefault(platz), teil))
        {
            Fund("richtiger Steckplatz " + platz + " nimmt das Teil nicht");
        }
        yield return "eingesetzt";
        b.TeilAntippen(teil);
        if (!b.Ablegen() || b.Belegung.Count != 0)
        {
            Fund("Ablegen nimmt das Teil nicht heraus");
        }
        b.AnsichtSetzen(Spiel.Tafel.BauAnsicht.Regal);
        yield return "regal";
        b.AnsichtSetzen(Spiel.Tafel.BauAnsicht.Liste);
        yield return "liste";
        b.AnsichtSetzen(Spiel.Tafel.BauAnsicht.Werkbank);
    }

    /// <summary>Die 9 Aufgabentypen (TYPES in fisi_game) fuer je ein Ticket-Brett.</summary>
    private static readonly string[] P7W6Typen =
        ["auswahl", "zuordnung", "bauteile", "bestellung", "rack", "formular", "terminal", "diagnose", "wartung"];

    private static async IAsyncEnumerable<string> P7W6Ansichten(MainView ansicht)
    {
        var seite = await SpielSeiteAsync(ansicht);
        if (seite?.Tafel is not { } tafel)
        {
            P7W1AnsichtFehler.Add("spiel/tafel: Spielansichten nicht gebaut");
            yield break;
        }
        tafel.OhneFenster = true;
        seite.TafelZeigen();
        tafel.ProbePlatzwahl();
        await ansicht.BildFertigAsync();
        yield return "spiel/platzwahl";
        string? fehler = null;
        try
        {
            tafel.ProbeFirmaAnlegen();
        }
        catch (Exception e) when (e is Core.Spiel.SpielFehler or Core.Spiel.SpielBelegtAusnahme or InvalidOperationException)
        {
            fehler = e.Message;
        }
        if (fehler is not null)
        {
            P7W1AnsichtFehler.Add("spiel/firma: Durchgang mit Firma nicht angelegt (" + fehler + ")");
            seite.SpielSetzen(Frisch(seite));
            yield break;
        }
        seite.TafelZeigen();
        tafel.ProbeFigur();
        await ansicht.BildFertigAsync();
        yield return "spiel/figur";
        tafel.ProbeUebersicht();
        await ansicht.BildFertigAsync();
        yield return "spiel/uebersicht";
        foreach (var reiter in new[] { "rueckblick", "erfolge" })
        {
            tafel.ProbeReise(reiter);
            await ansicht.BildFertigAsync();
            yield return "spiel/reise-" + reiter;
        }
        if (tafel.ProbeMeilenstein())
        {
            await ansicht.BildFertigAsync();
            yield return "spiel/meilenstein";
        }
        else
        {
            P7W1AnsichtFehler.Add("spiel/meilenstein: kein Meilenstein freigeschaltet");
        }
        foreach (var typ in P7W6Typen)
        {
            if (!tafel.ProbeTicket(typ))
            {
                P7W1AnsichtFehler.Add("spiel/ticket-" + typ + ": kein Ticket dieses Typs");
                continue;
            }
            await ansicht.BildFertigAsync();
            yield return "spiel/ticket-" + typ;
            if (typ == "bauteile" && tafel.ProbeBrett is Spiel.Tafel.BauteileBrett werkbank)
            {
                // Welle A 1.0.0 (Sammelliste 357): Werkbank (Start), Teil antippen, falsches und richtiges Ziel, Ablegen,
                // Regal und Liste als eigene Ansichten (je mit Layoutpruefung)
                foreach (var schritt in WerkbankPruefen(werkbank))
                {
                    await ansicht.BildFertigAsync();
                    yield return "spiel/ticket-bauteile-" + schritt;
                }
            }
        }
        // A 1.34.0: die neuen Aufgabenformen der Fachrichtungen (Probeaufgaben, frisch und bedient)
        foreach (var name in FormenAnsichten(tafel))
        {
            await ansicht.BildFertigAsync();
            yield return name;
        }
        var reiterListe = Core.Spiel.Betrieb.Reiter(tafel.Sitzung.Stand);
        if (reiterListe.Count != 9)
        {
            P7W1AnsichtFehler.Add("spiel/firma: " + reiterListe.Count + " Reiter statt 9");
        }
        foreach (var (id, _) in reiterListe)
        {
            tafel.ProbeFirma(id);
            await ansicht.BildFertigAsync();
            yield return "spiel/firma-" + id;
        }
        tafel.AllesSchliessen();
        seite.SpielSetzen(Frisch(seite));
        await ansicht.BildFertigAsync();
    }
}
