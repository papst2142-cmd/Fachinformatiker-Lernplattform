using System.Text.Json.Nodes;

namespace Lernplattform.Core.Pruefung.Echt;

/// <summary>
/// U525 U0 (Weisung P12-754, Nico 10.12.2026 „Ja, so bauen“, Plan U525-01/02): Ladepruefung einer Übungsaufgabe im Format 2026.
/// Eine Übungsaufgabe ist genau eine Prüfungsaufgabe (Nico 2a: 20 bis 30 Punkte, 3 bis 6 Teilaufgaben) mit eigener Firma,
/// Ausgangssituation und Anlagen; sie laeuft wie ein Satz mit einer Aufgabe (ohne Uhr, ohne Zeitfrage, ohne Note).
/// </summary>
public static partial class EchtSaetze
{
    /// <summary>Spannen jeder Übungsaufgabe (Nico 2a): 20 bis 30 Punkte, 3 bis 6 Teilaufgaben, hoechstens 12 Eintraege.</summary>
    public static readonly Spanne SpanneUebung = new(20, 30, 3, 6, 12, 14, 0, 1, 12);

    /// <summary>Eine Übungsaufgabe als Satz mit genau einer Aufgabe (Minuten 0, leere Zeitfrage, Aufbau 2026).</summary>
    internal static EchtSatz UebungSatz(string kennung, string fachrichtung, string bereich, string thema, JsonObject u, int format)
    {
        var firma = Pflicht(u, "firma");
        var ausgang = Zeilen(u["ausgangssituation"], "ausgangssituation");
        var anlagen = new List<EchtAnlage>();
        foreach (var a in u["anlagen"] is null ? [] : Liste(u["anlagen"], "anlagen"))
        {
            anlagen.Add(Anlage(a, format));
        }
        if (anlagen.Select(a => a.Nr).Distinct(StringComparer.Ordinal).Count() != anlagen.Count)
        {
            throw new EchtLadefehler("Anlagen-Nummer doppelt");
        }
        if (u["aufgabe"] is not JsonObject roh)
        {
            throw new EchtLadefehler("\"aufgabe\" fehlt");
        }
        // P12-764: AP1 wie bisher (Spanne null = 24 bis 26 Punkte, Aufbau unveraendert), sonst Spanne der Übungsaufgabe 2026
        var ap1 = bereich == Ap1;
        var aufgabe = Aufgabe(roh, 1, anlagen, format, false, !ap1, ap1 ? null : SpanneUebung);
        var frueher = new HashSet<string>(StringComparer.Ordinal);
        foreach (var teil in aufgabe.Teile)
        {
            if (teil.ErsatzBezug is { } bezug && !frueher.Contains(bezug))
            {
                throw new EchtLadefehler(Wo(1, teil.Nr) + ": der Ersatzwert bezieht sich auf " + bezug + ", das ist kein früherer Teil");
            }
            frueher.Add("1" + teil.Nr);
        }
        var benutzt = aufgabe.Teile.SelectMany(t => t.Anlagen).ToHashSet(StringComparer.Ordinal);
        if (anlagen.FirstOrDefault(a => !benutzt.Contains(a.Nr)) is { } frei)
        {
            throw new EchtLadefehler("Anlage " + frei.Nr + " wird von keiner Teilaufgabe benutzt");
        }
        if (ap1)
        {
            return new EchtSatz(kennung, fachrichtung, bereich, firma, 0, ausgang, [aufgabe], anlagen, new EchtZeitfrage("", []))
            {
                Themen = [thema],
            };
        }
        Regeln2026(SpanneUebung, anlagen, [.. aufgabe.Teile]);
        return new EchtSatz(kennung, fachrichtung, bereich, firma, 0, ausgang, [aufgabe], anlagen, new EchtZeitfrage("", []))
        {
            Aufbau = Aufbau2026,
            Themen = [thema],
        };
    }
}
