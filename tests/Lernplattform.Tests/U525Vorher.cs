using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Lernplattform.Core.Inhalte;

namespace Lernplattform.Tests;

/// <summary>
/// U525 Einmischen (P12-819 Punkt 3, Plan U525-11 Schritt 7, REGELN "Lerninhalte der Fachrichtungen"): Stand der Lerninhalte VOR dem
/// Einmischen der Uebungsaufgaben 2026. Die Tests aelterer Wellen (Zaehltests, Sicht, Abgleich, Bereinigung, Klausur alter Form) rechnen
/// auf ihm, denn nach dem Einmischen sind die alten AP2-Uebungsaufgaben FIAE/FIDP/FIDV Platzhalter "entfernt" und FISI/AP1-Stellen stehen
/// in entfernt_bisher.json. Die Datei <c>tests/Lerninhalte/echt/szenarien_ap2_vor_u525.json</c> ist bytegleich die Datei vor dem
/// Einmischen (Pruefsumme fest); <see cref="U525VorherTests"/> belegt, dass die heutige Datei genau sie mit den Platzhaltern der
/// Loeschliste ist (sonst nichts geaendert).
/// </summary>
internal static class U525Vorher
{
    public const string Sha256 = "a90edbce7bc67f21d2cdf5464a728e383a285eed2827b406eb4361df7dbcce57";

    public static readonly string Datei = Path.Combine(Pfade.Wurzel, "tests", "Lerninhalte", "echt", "szenarien_ap2_vor_u525.json");

    private static readonly string Lernen = Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen");

    /// <summary>Dateien in inhalte_csharp/lernen, die das Einmischen schreibt (vorher: szenarien_ap2 aus der Testdatei, keine entfernt_bisher).</summary>
    public static byte[]? Lesen(string name) =>
        name == "szenarien_ap2" ? File.ReadAllBytes(Datei)
        : name == Lerninhalte.EntferntBisherDatei ? null
        : Path.Combine(Lernen, name + ".json") is var pfad && File.Exists(pfad) ? File.ReadAllBytes(pfad) : null;

    private static readonly Lazy<string> OrdnerWert = new(() =>
    {
        var ordner = Path.Combine(Path.GetTempPath(), "u525_vorher_" + Environment.ProcessId);
        Directory.CreateDirectory(ordner);
        foreach (var datei in Directory.GetFiles(Lernen, "*.json"))
        {
            var name = Path.GetFileNameWithoutExtension(datei);
            if (Lesen(name) is { } inhalt)
            {
                File.WriteAllBytes(Path.Combine(ordner, name + ".json"), inhalt);
            }
        }
        return ordner;
    });

    /// <summary>Ordner wie inhalte_csharp/lernen im Stand vor dem Einmischen (einmal je Testlauf angelegt).</summary>
    public static string Ordner => OrdnerWert.Value;
}

/// <summary>Belege zu <see cref="U525Vorher"/>.</summary>
public sealed class U525VorherTests
{
    [Fact]
    public void Vorher_Pruefsumme_Und_HeuteGleichVorherMitPlatzhalternDerLoeschliste()
    {
        var vorher = File.ReadAllBytes(U525Vorher.Datei);
        Assert.Equal(U525Vorher.Sha256, Convert.ToHexStringLower(SHA256.HashData(vorher)));
        var alt = JsonNode.Parse(vorher)!.AsArray();
        var heute = JsonNode.Parse(File.ReadAllBytes(Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen", "szenarien_ap2.json")))!.AsArray();
        var platzhalter = LerninhalteTests.GeloeschtListe().Where(LerninhalteTests.IstU525).ToDictionary(g => g.Stelle);
        Assert.True(heute.Count >= alt.Count);
        for (var i = 0; i < heute.Count; i++)
        {
            if (platzhalter.TryGetValue(i, out var g))
            {
                Assert.Equal(new JsonObject { ["fachrichtung"] = g.Fachrichtung, ["entfernt"] = true }.ToJsonString(), heute[i]!.ToJsonString());
                Assert.Equal(g.Fachrichtung, (string?)alt[i]!["fachrichtung"]);
            }
            else if (i < alt.Count)
            {
                Assert.True(JsonNode.DeepEquals(alt[i], heute[i]), "szenarien_ap2 Stelle " + i + " geaendert, ohne Eintrag in der Loeschliste");
            }
        }
        // die Hilfe liest vorher genau diese Datei und keine entfernt_bisher.json
        Assert.Equal(vorher, U525Vorher.Lesen("szenarien_ap2"));
        Assert.Null(U525Vorher.Lesen(Lerninhalte.EntferntBisherDatei));
        Assert.True(File.Exists(Path.Combine(U525Vorher.Ordner, "geloescht.json")));
        Assert.False(File.Exists(Path.Combine(U525Vorher.Ordner, Lerninhalte.EntferntBisherDatei + ".json")));
    }
}
