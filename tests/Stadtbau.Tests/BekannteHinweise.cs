using Lernplattform.Core.Stadtbau;

namespace Stadtbau.Tests;

/// <summary>
/// A 1.52.0 (Weisung P12-684, Nico 06.12.2026 Karte „Ja, genau diesen Hinweis erlauben“): die Bauprüfung findet in Stadt 1 Fassung 0
/// (fest, nie ändern) am Stellwerk die Nische einer zweiten Modelltür (Art e, gelb, nur im Werkzeug lösbar). Tests mit fester Fundliste
/// für Fassung 0 erwarten genau diesen einen gelben Hinweis zusätzlich; jeder andere Fund bleibt rot.
/// </summary>
internal static class BekannteHinweise
{
    public const string StellwerkNische = "Bauprüfung e, „stellwerk#0“: ";

    /// <summary>Die Funde ohne den bekannten Hinweis; prüft, dass er genau einmal und gelb da ist.</summary>
    public static List<StadtbauFund> OhneStellwerkNische(List<StadtbauFund> funde)
    {
        var bekannt = funde.Where(f => f.Text.StartsWith(StellwerkNische, StringComparison.Ordinal)).ToList();
        Assert.True(bekannt.Count == 1 && !bekannt[0].Rot, "bekannter gelber Hinweis Stellwerk (Nische) fehlt oder ist anders: " + string.Join(" | ", funde.Select(f => f.Text)));
        return [.. funde.Where(f => !ReferenceEquals(f, bekannt[0]))];
    }
}
