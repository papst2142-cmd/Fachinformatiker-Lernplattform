namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.0 (Weisung GU-45 Teil 1, Liste GU-46 Abschnitt B): das alte Spiel der App ist geloescht. Godot-Tests, die seine Quellen
/// als Vorlage lasen (Symbole, Beschriftungen, Aufrufe, Farben der Karte), lesen jetzt eine unveraenderte Kopie vom Stand A 1.66.3
/// (main 2a21c19) unter <c>Testdaten/altes_spiel_A1663/</c> (Endung .txt, damit nichts davon gebaut wird). Gleich streng wie vorher;
/// die Kopie aendert sich nie (Test <see cref="AltesSpielKopieTests"/>).
/// </summary>
internal static class AltesSpiel
{
    public static string Ordner => Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "altes_spiel_A1663");

    /// <summary>Pfad der Kopie zu <paramref name="datei"/> (wie unter src/Lernplattform.App/Spiel/, z. B. "Tafel/Bau.cs").</summary>
    public static string Pfad(string datei) => Path.Combine(Ordner, datei.Replace('/', Path.DirectorySeparatorChar) + ".txt");

    public static string Lesen(string datei) => File.ReadAllText(Pfad(datei));
}

/// <summary>Die Kopie des alten Spiels ist vollstaendig und unveraendert (Pruefsumme ueber alle Dateien in fester Reihenfolge).</summary>
public sealed class AltesSpielKopieTests
{
    [Fact]
    public void Kopie_Vollstaendig_Unveraendert()
    {
        var dateien = Directory.GetFiles(AltesSpiel.Ordner, "*.txt", SearchOption.AllDirectories)
            .Select(d => Path.GetRelativePath(AltesSpiel.Ordner, d).Replace('\\', '/')).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(25, dateien.Count);
        using var sha = System.Security.Cryptography.SHA256.Create();
        var alles = dateien.SelectMany(d => System.Text.Encoding.UTF8.GetBytes(d + "\n")
            .Concat(System.Text.Encoding.UTF8.GetBytes(File.ReadAllText(Path.Combine(AltesSpiel.Ordner, d)).Replace("\r", "", StringComparison.Ordinal)))).ToArray();
        Assert.Equal(Soll, Convert.ToHexStringLower(sha.ComputeHash(alles)));
    }

    private const string Soll = "ea379bf776f3544b507059d9316b46035abdd939f6a5282b97b09791e99dc018";
}
